-- Create the four missing prayer-plan RPCs and set their execution privileges.
-- If any signature already exists, the transaction fails without replacing it.
begin;

create function public.manual_plan_has_khatmah_links(
    p_schedule_id bigint, p_day_id numeric, p_prayer_id numeric,
    p_rakah_id numeric, p_recitation_id numeric)
returns boolean
language plpgsql
security definer
set search_path = ''
as $function$
begin
    if auth.uid() is null or p_day_id is null or p_prayer_id is null
       or ((p_rakah_id is null) <> (p_recitation_id is null))
       or not exists (
           select 1 from public.schedule s
           where s.schedule_id = p_schedule_id and s.imam_id = auth.uid()
       ) then
        raise exception 'Schedule access denied' using errcode = '42501';
    end if;

    return (p_rakah_id is null and exists (
        select 1 from public.khatmah_rakah_link l
        where (l.schedule_id, l.day_id, l.prayer_id) =
              (p_schedule_id, p_day_id, p_prayer_id)
    )) or exists (
        select 1 from public.khatmah_recitation_link l
        where (l.schedule_id, l.day_id, l.prayer_id) =
              (p_schedule_id, p_day_id, p_prayer_id)
          and (p_rakah_id is null or
               (l.rakah_id, l.recitation_id) = (p_rakah_id, p_recitation_id))
    );
end
$function$;

revoke all on function public.manual_plan_has_khatmah_links(bigint, numeric, numeric, numeric, numeric) from public, anon;
grant execute on function public.manual_plan_has_khatmah_links(bigint, numeric, numeric, numeric, numeric) to authenticated;

create function public.save_continuous_prayer_plan(p_plan jsonb)
returns void
language plpgsql
security invoker
set search_path = ''
as $function$
declare
    plan_prayer public.prayer%rowtype;
    baseline record;
    saved_rows jsonb;
    change jsonb;
    original public.recitation%rowtype;
    affected integer;
    is_delete boolean;
    starts_chain boolean;
    new_range public.recitation%rowtype;
    remote_prayer record;
begin
    plan_prayer := jsonb_populate_record(null::public.prayer, p_plan);
    if auth.uid() is null or plan_prayer.schedule_id is null or plan_prayer.day_id is null
       or plan_prayer.prayer_id is null then
        raise exception 'Missing authenticated plan context';
    end if;

    -- Verify ownership even when table RLS is disabled.
    if not exists (
        select 1 from public.schedule s
        where s.schedule_id = plan_prayer.schedule_id and s.imam_id = auth.uid()
    ) then
        raise exception 'Schedule access denied' using errcode = '42501';
    end if;

    -- Serialize manual-plan RPC calls from the same imam.
    perform pg_catalog.pg_advisory_xact_lock(
        pg_catalog.hashtextextended('continuous:' || auth.uid()::text, 0));

    -- Protect every loaded reading in the current prayer, including rows
    -- outside the chain being edited. The versioned entry point requires this.
    if jsonb_typeof(p_plan->'expected_readings') is distinct from 'array' then
        raise exception 'Missing prayer reading snapshot';
    end if;

    -- Compare the version Unity opened before applying any changes.
    perform 1 from public.recitation r
    where (r.schedule_id, r.day_id, r.prayer_id) =
          (plan_prayer.schedule_id, plan_prayer.day_id, plan_prayer.prayer_id)
    for update;

    select coalesce(jsonb_agg(jsonb_build_object(
        'rakah_id', r.rakah_id, 'recitation_id', r.recitation_id,
        'surah_id', nullif(r.surah_id, 0), 'start_ayah', nullif(r.start_ayah, 0),
        'end_ayah', nullif(r.end_ayah, 0), 'chain_id', nullif(r.chain_id, ''),
        'chain_order', nullif(r.chain_order, 0)
    ) order by r.rakah_id, r.recitation_id), '[]'::jsonb)
    into saved_rows
    from public.recitation r
    where (r.schedule_id, r.day_id, r.prayer_id) =
          (plan_prayer.schedule_id, plan_prayer.day_id, plan_prayer.prayer_id);

    if saved_rows is distinct from (
        select coalesce(jsonb_agg(value order by
            (value->>'rakah_id')::numeric, (value->>'recitation_id')::numeric), '[]'::jsonb)
        from jsonb_array_elements(p_plan->'expected_readings')
    ) then
        raise exception 'Prayer readings changed after loading' using errcode = '40001';
    end if;

    for baseline in select key, value from jsonb_each(p_plan->'baselines') loop
        if baseline.key like 'khatmah:%' then
            raise exception 'Khatmah chain requires its linked save path';
        end if;

        perform 1 from public.recitation r
        where r.chain_id = baseline.key and exists (
            select 1 from public.schedule s where s.schedule_id = r.schedule_id and s.imam_id = auth.uid())
        for update;

        select coalesce(jsonb_agg(to_jsonb(r) order by r.chain_order), '[]'::jsonb)
        into saved_rows
        from (
            select schedule_id, day_id, prayer_id, rakah_id, recitation_id,
                   surah_id, start_ayah, end_ayah, chain_id, chain_order
            from public.recitation
            where chain_id = baseline.key and exists (
                select 1 from public.schedule s
                where s.schedule_id = public.recitation.schedule_id and s.imam_id = auth.uid())
        ) r;

        if saved_rows <> baseline.value then
            raise exception 'Chain was modified after review' using errcode = '40001';
        end if;
    end loop;

    if public.manual_plan_has_khatmah_links(
        plan_prayer.schedule_id, plan_prayer.day_id, plan_prayer.prayer_id, null, null
    ) or exists (
        select 1 from public.recitation r
        where r.schedule_id = plan_prayer.schedule_id and r.day_id = plan_prayer.day_id
          and r.prayer_id = plan_prayer.prayer_id and r.chain_id like 'khatmah:%'
    ) or exists (
        select 1 from jsonb_array_elements(p_plan->'readings') item
        where item->>'chain_id' like 'khatmah:%'
    ) then
        raise exception 'Khatmah prayer requires its linked save path';
    end if;

    if coalesce((p_plan->>'clear_readings_only')::boolean, false) then
        delete from public.recitation r
        where (r.schedule_id, r.day_id, r.prayer_id) =
              (plan_prayer.schedule_id, plan_prayer.day_id, plan_prayer.prayer_id);

        if exists (
            select 1 from public.recitation r
            where (r.schedule_id, r.day_id, r.prayer_id) =
                  (plan_prayer.schedule_id, plan_prayer.day_id, plan_prayer.prayer_id)
        ) then
            raise exception 'Prayer readings were not cleared';
        end if;

        update public.prayer p
        set completion_percentage = 0
        where (p.schedule_id, p.day_id, p.prayer_id) =
              (plan_prayer.schedule_id, plan_prayer.day_id, plan_prayer.prayer_id);
        return;
    end if;

    if jsonb_typeof(p_plan->'rakahs') is distinct from 'array'
       or jsonb_array_length(p_plan->'rakahs') = 0
       or jsonb_typeof(p_plan->'readings') is distinct from 'array' then
        raise exception 'Missing prayer plan rows';
    end if;

    if exists (
        select 1 from jsonb_populate_recordset(null::public.recitation, p_plan->'readings') r
        where not exists (
            select 1 from jsonb_populate_recordset(null::public."Rak'a", p_plan->'rakahs') k
            where k.rakah_id = r.rakah_id
        )
    ) then
        raise exception 'Reading does not belong to a submitted rakah';
    end if;

    insert into public.prayer as p
        (schedule_id, day_id, prayer_id, prayer_type, prayer_time, iqama_time,
         completion_percentage, tasleem_count)
    values
        (plan_prayer.schedule_id, plan_prayer.day_id, plan_prayer.prayer_id, plan_prayer.prayer_type,
         plan_prayer.prayer_time, plan_prayer.iqama_time, plan_prayer.completion_percentage,
         plan_prayer.tasleem_count)
    on conflict (schedule_id, day_id, prayer_id) do update
    set completion_percentage = excluded.completion_percentage,
        prayer_time = case when p.prayer_type in ('Taraweeh', 'Qiyam')
                               and coalesce((p_plan->>'update_night_prayer_time')::boolean, false)
                           then excluded.prayer_time else p.prayer_time end,
        tasleem_count = case when p.prayer_type in ('Taraweeh', 'Qiyam')
                             then excluded.tasleem_count else p.tasleem_count end;

    for change in
        select value from jsonb_array_elements(p_plan->'remote_changes')
        order by (value->'row'->>'chain_order')::integer desc
    loop
        original := jsonb_populate_record(null::public.recitation, change->'row');
        is_delete := coalesce((change->>'delete')::boolean, false);
        starts_chain := coalesce((change->>'start_chain')::boolean, false);
        if not exists (
               select 1 from public.schedule s where s.schedule_id = original.schedule_id and s.imam_id = auth.uid())
           or original.schedule_id is distinct from plan_prayer.schedule_id
           or (original.schedule_id, original.day_id, original.prayer_id) =
              (plan_prayer.schedule_id, plan_prayer.day_id, plan_prayer.prayer_id)
           or original.chain_id like 'khatmah:%'
           or (starts_chain and (is_delete or nullif(original.chain_id, '') is not null
               or coalesce((change->>'chain_order')::integer, 0) <> 1
               or not exists (
                   select 1 from jsonb_array_elements(p_plan->'readings') r
                   where r->>'chain_id' = change->>'chain_id' and (r->>'chain_order')::integer = 2)))
           or (not is_delete and (
               change->>'chain_id' is null or change->>'chain_id' like 'khatmah:%'
               or coalesce((change->>'chain_order')::integer, 0) <= 0))
           or (not starts_chain and not coalesce(
               (p_plan->'baselines'->original.chain_id) @> jsonb_build_array(change->'row'), false)) then
            raise exception 'Invalid remote chain change';
        end if;

        if public.manual_plan_has_khatmah_links(
            original.schedule_id, original.day_id, original.prayer_id,
            original.rakah_id, original.recitation_id
        ) then
            raise exception 'Khatmah reading requires its linked save path';
        end if;

        new_range := jsonb_populate_record(
            null::public.recitation,
            case when jsonb_typeof(change->'range') = 'object' then change->'range' end);
        if jsonb_typeof(change->'range') = 'object' and (
            is_delete or coalesce(new_range.surah_id, 0) not between 1 and 114
            or coalesce(new_range.start_ayah, 0) < 1
            or coalesce(new_range.end_ayah, 0) < new_range.start_ayah
        ) then
            raise exception 'Invalid remote reading range';
        end if;

        if is_delete then
            delete from public.recitation r
            where (r.schedule_id, r.day_id, r.prayer_id, r.rakah_id, r.recitation_id) =
                  (original.schedule_id, original.day_id, original.prayer_id, original.rakah_id, original.recitation_id)
              and nullif(r.chain_id, '') is not distinct from nullif(original.chain_id, '')
          and coalesce(r.chain_order, 0) = coalesce(original.chain_order, 0)
          and (r.surah_id, r.start_ayah, r.end_ayah) =
              (original.surah_id, original.start_ayah, original.end_ayah);
        else
        update public.recitation r
        set chain_id = change->>'chain_id', chain_order = (change->>'chain_order')::integer,
            surah_id = coalesce(new_range.surah_id, r.surah_id),
            start_ayah = coalesce(new_range.start_ayah, r.start_ayah),
            end_ayah = coalesce(new_range.end_ayah, r.end_ayah)
        where (r.schedule_id, r.day_id, r.prayer_id, r.rakah_id, r.recitation_id) =
              (original.schedule_id, original.day_id, original.prayer_id, original.rakah_id, original.recitation_id)
          and nullif(r.chain_id, '') is not distinct from nullif(original.chain_id, '')
          and coalesce(r.chain_order, 0) = coalesce(original.chain_order, 0)
          and (r.surah_id, r.start_ayah, r.end_ayah) =
              (original.surah_id, original.start_ayah, original.end_ayah);
        end if;
        get diagnostics affected = row_count;
        if affected <> 1 then
            raise exception 'Remote reading changed or cannot be updated' using errcode = '40001';
        end if;
    end loop;

    for remote_prayer in
        select distinct (value->'row'->>'schedule_id')::bigint as schedule_id,
                        (value->'row'->>'day_id')::numeric as day_id,
                        (value->'row'->>'prayer_id')::numeric as prayer_id
        from jsonb_array_elements(p_plan->'remote_changes')
        where coalesce((value->>'delete')::boolean, false)
    loop
        update public.prayer p
        set completion_percentage = coalesce(round(100.0 * (
            select count(*) from public."Rak'a" k
            where (k.schedule_id, k.day_id, k.prayer_id) = (p.schedule_id, p.day_id, p.prayer_id)
              and k.rakah_section = 'main'
              and (p.prayer_type in ('Taraweeh', 'Qiyam') or k.rakah_number in (1, 2))
              and exists (
                  select 1 from public.recitation r
                  where (r.schedule_id, r.day_id, r.prayer_id, r.rakah_id) =
                        (k.schedule_id, k.day_id, k.prayer_id, k.rakah_id)
              )
        ) / nullif(case when p.prayer_type in ('Taraweeh', 'Qiyam')
                        then coalesce(p.tasleem_count, 0) * 2 else 2 end, 0))::integer, 0)
        where (p.schedule_id, p.day_id, p.prayer_id) =
              (remote_prayer.schedule_id, remote_prayer.day_id, remote_prayer.prayer_id);
    end loop;

    insert into public."Rak'a" as existing (schedule_id, day_id, prayer_id, rakah_id, rakah_number, tasleem_number, rakah_section)
    select plan_prayer.schedule_id, plan_prayer.day_id, plan_prayer.prayer_id,
           k.rakah_id, k.rakah_number, k.tasleem_number, k.rakah_section
    from jsonb_populate_recordset(null::public."Rak'a", p_plan->'rakahs') k
    on conflict (schedule_id, day_id, prayer_id, rakah_id) do update
    set rakah_number = excluded.rakah_number, tasleem_number = excluded.tasleem_number,
        rakah_section = excluded.rakah_section
    where (existing.rakah_number, existing.tasleem_number, existing.rakah_section)
          is distinct from (excluded.rakah_number, excluded.tasleem_number, excluded.rakah_section);

    insert into public.recitation as existing (schedule_id, day_id, prayer_id, rakah_id, recitation_id,
                                   surah_id, start_ayah, end_ayah, chain_id, chain_order)
    select plan_prayer.schedule_id, plan_prayer.day_id, plan_prayer.prayer_id, r.rakah_id, r.recitation_id,
           r.surah_id, r.start_ayah, r.end_ayah, r.chain_id, r.chain_order
    from jsonb_populate_recordset(null::public.recitation, p_plan->'readings') r
    on conflict (schedule_id, day_id, prayer_id, rakah_id, recitation_id) do update
    set surah_id = excluded.surah_id, start_ayah = excluded.start_ayah, end_ayah = excluded.end_ayah,
        chain_id = excluded.chain_id, chain_order = excluded.chain_order
    where (existing.surah_id, existing.start_ayah, existing.end_ayah, existing.chain_id, existing.chain_order)
          is distinct from (excluded.surah_id, excluded.start_ayah, excluded.end_ayah,
                            excluded.chain_id, excluded.chain_order);

    delete from public.recitation r
    where (r.schedule_id, r.day_id, r.prayer_id) =
          (plan_prayer.schedule_id, plan_prayer.day_id, plan_prayer.prayer_id)
      and not exists (
          select 1 from jsonb_populate_recordset(null::public.recitation, p_plan->'readings') wanted
          where (wanted.rakah_id, wanted.recitation_id) = (r.rakah_id, r.recitation_id)
      );

    delete from public."Rak'a" k
    where (k.schedule_id, k.day_id, k.prayer_id) =
          (plan_prayer.schedule_id, plan_prayer.day_id, plan_prayer.prayer_id)
      and not exists (
          select 1 from jsonb_populate_recordset(null::public."Rak'a", p_plan->'rakahs') wanted
          where wanted.rakah_id = k.rakah_id
      );
end
$function$;

revoke all on function public.save_continuous_prayer_plan(jsonb) from public, anon;
grant execute on function public.save_continuous_prayer_plan(jsonb) to authenticated;

-- Versioned entry point. An older server must reject remote range edits rather
-- than silently applying just the membership changes.
create function public.save_continuous_prayer_plan_v2(p_plan jsonb)
returns void
language sql
security invoker
set search_path = ''
as $function$
    select public.save_continuous_prayer_plan(p_plan);
$function$;

revoke all on function public.save_continuous_prayer_plan_v2(jsonb) from public, anon;
grant execute on function public.save_continuous_prayer_plan_v2(jsonb) to authenticated;

create function public.read_manual_continuous_chain(p_chain_id text)
returns setof public.recitation
language sql
security invoker
set search_path = ''
as $function$
    select r.* from public.recitation r
    join public.schedule s on s.schedule_id = r.schedule_id
    where s.imam_id = auth.uid() and r.chain_id = p_chain_id and r.chain_id not like 'khatmah:%'
    order by r.chain_order, r.schedule_id, r.day_id, r.prayer_id, r.rakah_id, r.recitation_id;
$function$;

revoke all on function public.read_manual_continuous_chain(text) from public, anon;
grant execute on function public.read_manual_continuous_chain(text) to authenticated;

-- Distinct RPC prevents an older deployment from treating the clear as a full plan rewrite.
create function public.clear_open_prayer_readings(p_plan jsonb)
returns void
language sql
security invoker
set search_path = ''
as $function$
    select public.save_continuous_prayer_plan(p_plan || '{"clear_readings_only":true,"baselines":{}}'::jsonb);
$function$;

revoke all on function public.clear_open_prayer_readings(jsonb) from public, anon;
grant execute on function public.clear_open_prayer_readings(jsonb) to authenticated;

notify pgrst, 'reload schema';
commit;
