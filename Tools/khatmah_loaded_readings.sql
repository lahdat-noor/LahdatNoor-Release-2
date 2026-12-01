-- Install the missing loaded-khatmah RPCs as the database owner.
-- An existing function signature aborts this transaction without replacing it.
begin;

alter table public.recitation add column if not exists khatmah_chain_part uuid;

create function public.khatmah_patch_loaded_readings(p_plan jsonb)
returns void
language plpgsql
security definer
set search_path = ''
as $function$
declare
    caller uuid := auth.uid();
    schedule_key bigint := (p_plan->>'schedule_id')::bigint;
    item jsonb;
    expected public.recitation%rowtype;
    actual public.recitation%rowtype;
    owner_id uuid;
    part_id uuid;
    member_order integer;
    changed_prayer record;
    baseline record;
    persisted jsonb;
    snapshot jsonb;
begin
    if caller is null or schedule_key is null
       or jsonb_typeof(p_plan->'changes') is distinct from 'array' then
        raise exception 'INVALID_KHATMAH_PATCH';
    end if;

    -- Match the owner locks used by the existing edit/delete functions.
    perform 1 from public.khatmah_plan p
    where p.imam_id = caller and p.status = 'active'
      and (
          exists (
              select 1 from jsonb_array_elements(p_plan->'changes') c
              where c->'row'->>'chain_id' = 'khatmah:' || p.khatmah_id::text
          ) or exists (
              select 1
              from jsonb_populate_recordset(null::public.recitation, p_plan->'independent_additions') a
              join public.khatmah_rakah_link l using (schedule_id, day_id, prayer_id, rakah_id)
              where l.khatmah_id = p.khatmah_id and a.schedule_id = schedule_key
          )
      )
    order by p.khatmah_id for update;

    for baseline in select key, value from jsonb_each(p_plan->'baselines') loop
        select coalesce(jsonb_agg(to_jsonb(r) order by r.day_id, r.prayer_id, r.rakah_id, r.recitation_id), '[]')
        into persisted
        from public.recitation r
        join public.khatmah_recitation_link l using (schedule_id, day_id, prayer_id, rakah_id, recitation_id)
        join public.khatmah_plan p on p.khatmah_id = l.khatmah_id
        where p.imam_id = caller and p.status = 'active'
          and r.chain_order > 0
          and r.chain_id = 'khatmah:' || p.khatmah_id::text
          and r.chain_id || coalesce('/' || replace(r.khatmah_chain_part::text, '-', ''), '') = baseline.key;
        select coalesce(jsonb_agg(to_jsonb(r) order by r.day_id, r.prayer_id, r.rakah_id, r.recitation_id), '[]')
        into snapshot
        from jsonb_populate_recordset(null::public.recitation, baseline.value) r;
        if persisted is distinct from snapshot then
            raise exception 'KHATMAH_SEGMENT_CHANGED' using errcode = '40001';
        end if;
    end loop;

    for item in select value from jsonb_array_elements(p_plan->'changes') loop
        expected := jsonb_populate_record(null::public.recitation, item->'row');
        -- A loaded khatmah can span monthly schedules. Authorize each row
        -- by its actual schedule and owner link, even outside the open month.
        if expected.chain_id is null or expected.chain_id not like 'khatmah:%'
           or not exists (
               select 1 from public.khatmah_recitation_link l
               join public.khatmah_plan p on p.khatmah_id = l.khatmah_id
               join public.schedule s on s.schedule_id = l.schedule_id
               where (l.schedule_id, l.day_id, l.prayer_id, l.rakah_id, l.recitation_id) =
                     (expected.schedule_id, expected.day_id, expected.prayer_id, expected.rakah_id, expected.recitation_id)
                 and s.imam_id = caller and p.imam_id = caller and p.status = 'active'
                 and expected.chain_id = 'khatmah:' || p.khatmah_id::text
           ) then
            raise exception 'KHATMAH_ACCESS_DENIED' using errcode = '42501',
                detail = 'The requested reading does not match an active khatmah link on a schedule owned by the caller.';
        end if;

        select r.* into actual from public.recitation r
        where (r.schedule_id, r.day_id, r.prayer_id, r.rakah_id, r.recitation_id) =
              (expected.schedule_id, expected.day_id, expected.prayer_id, expected.rakah_id, expected.recitation_id)
        for update;
        if not found or actual.chain_id is distinct from expected.chain_id
           or coalesce(actual.chain_order, 0) is distinct from coalesce(expected.chain_order, 0)
           or actual.khatmah_chain_part is distinct from expected.khatmah_chain_part
           or (actual.surah_id, actual.start_ayah, actual.end_ayah)
              is distinct from (expected.surah_id, expected.start_ayah, expected.end_ayah) then
            raise exception 'KHATMAH_READING_CHANGED' using errcode = '40001';
        end if;

        owner_id := substring(expected.chain_id from 9)::uuid;
        if coalesce((item->>'delete')::boolean, false) then
            delete from public.khatmah_recitation_link l
            where l.khatmah_id = owner_id
              and (l.schedule_id, l.day_id, l.prayer_id, l.rakah_id, l.recitation_id) =
                  (expected.schedule_id, expected.day_id, expected.prayer_id, expected.rakah_id, expected.recitation_id);
            delete from public.recitation r
            where (r.schedule_id, r.day_id, r.prayer_id, r.rakah_id, r.recitation_id) =
                  (expected.schedule_id, expected.day_id, expected.prayer_id, expected.rakah_id, expected.recitation_id);
        else
            part_id := (item->>'part')::uuid;
            member_order := (item->>'order')::integer;
            if (part_id is not null and member_order is null) or member_order <= 0
               or coalesce((item->>'surah')::numeric, 0) not between 1 and 114
               or coalesce((item->>'start')::numeric, 0) < 1
               or coalesce((item->>'end')::numeric, 0) < coalesce((item->>'start')::numeric, 1) then
                raise exception 'INVALID_KHATMAH_READING_DATA';
            end if;

            update public.recitation r
            set chain_order = member_order, khatmah_chain_part = part_id,
                surah_id = (item->>'surah')::numeric, start_ayah = (item->>'start')::numeric,
                end_ayah = (item->>'end')::numeric
            where (r.schedule_id, r.day_id, r.prayer_id, r.rakah_id, r.recitation_id) =
                  (expected.schedule_id, expected.day_id, expected.prayer_id, expected.rakah_id, expected.recitation_id);
        end if;

        update public.khatmah_plan
        set settings = jsonb_set(settings, '{readingsEdited}', 'true'::jsonb, true)
        where khatmah_id = owner_id;
    end loop;

    for expected in
        select * from jsonb_populate_recordset(null::public.recitation, p_plan->'independent_additions')
    loop
        if expected.schedule_id is distinct from schedule_key
           or coalesce(expected.recitation_id, 0) < 1
           or coalesce(expected.surah_id, 0) not between 1 and 114
           or coalesce(expected.start_ayah, 0) < 1
           or coalesce(expected.end_ayah, 0) < expected.start_ayah
           or not exists (
               select 1 from public.khatmah_rakah_link l
               join public.khatmah_plan p on p.khatmah_id = l.khatmah_id
               where (l.schedule_id, l.day_id, l.prayer_id, l.rakah_id) =
                     (expected.schedule_id, expected.day_id, expected.prayer_id, expected.rakah_id)
                 and p.imam_id = caller and p.status = 'active'
           ) then
            raise exception 'INDEPENDENT_READING_TARGET_NOT_ALLOWED';
        end if;

        insert into public.recitation (
            schedule_id, day_id, prayer_id, rakah_id, recitation_id,
            surah_id, start_ayah, end_ayah, chain_id, chain_order, khatmah_chain_part
        ) values (
            expected.schedule_id, expected.day_id, expected.prayer_id, expected.rakah_id, expected.recitation_id,
            expected.surah_id, expected.start_ayah, expected.end_ayah, null, null, null
        );
    end loop;

    for changed_prayer in
        select (c->'row'->>'schedule_id')::bigint as schedule_id,
               (c->'row'->>'day_id')::numeric as day_id,
               (c->'row'->>'prayer_id')::numeric as prayer_id
        from jsonb_array_elements(p_plan->'changes') c
        union
        select a.schedule_id, a.day_id, a.prayer_id
        from jsonb_populate_recordset(null::public.recitation, p_plan->'independent_additions') a
    loop
        perform public.khatmah_refresh_completion(changed_prayer.schedule_id, changed_prayer.day_id, changed_prayer.prayer_id);
    end loop;
end
$function$;

create function public.khatmah_delete_scoped(p_khatmah_id uuid)
returns jsonb
language plpgsql
security definer
set search_path = ''
as $function$
declare
    plan public.khatmah_plan%rowtype;
    affected record;
    needs_scoped_delete boolean;
begin
    select * into plan from public.khatmah_plan p
    where p.khatmah_id = p_khatmah_id and p.imam_id = auth.uid() and p.status = 'active'
    for update;
    if not found then
        raise exception 'KHATMAH_NOT_FOUND_OR_UNAUTHORIZED';
    end if;
    perform pg_catalog.pg_advisory_xact_lock(plan.mosque_id);

    -- Use legacy restoration only if every main row is positively owned and
    -- the backup cannot restore someone else's linked readings.
    select exists (
        select 1 from public.khatmah_prayer_backup b
        where b.khatmah_id = p_khatmah_id
          and (
            not b.prayer_existed
            or exists (
                select 1 from public.khatmah_rakah_link l
                where (l.schedule_id, l.day_id, l.prayer_id) = (b.schedule_id, b.day_id, b.prayer_id)
                  and l.khatmah_id <> p_khatmah_id
            ) or exists (
                select 1 from public.khatmah_recitation_link l
                where (l.schedule_id, l.day_id, l.prayer_id) = (b.schedule_id, b.day_id, b.prayer_id)
                  and l.khatmah_id <> p_khatmah_id
            ) or not exists (
                select 1 from public.khatmah_rakah_link l
                where (l.schedule_id, l.day_id, l.prayer_id) = (b.schedule_id, b.day_id, b.prayer_id)
                  and l.khatmah_id = p_khatmah_id
            ) or
            exists (
                select 1 from public."Rak'a" r
                where (r.schedule_id, r.day_id, r.prayer_id) = (b.schedule_id, b.day_id, b.prayer_id)
                  and r.rakah_section = 'main'
                  and not exists (
                      select 1 from public.khatmah_rakah_link l
                      where l.khatmah_id = p_khatmah_id
                        and (l.schedule_id, l.day_id, l.prayer_id, l.rakah_id) =
                            (r.schedule_id, r.day_id, r.prayer_id, r.rakah_id)
                  )
            ) or exists (
                select 1 from public.recitation c
                join public."Rak'a" r using (schedule_id, day_id, prayer_id, rakah_id)
                where (c.schedule_id, c.day_id, c.prayer_id) = (b.schedule_id, b.day_id, b.prayer_id)
                  and r.rakah_section = 'main'
                  and not exists (
                      select 1 from public.khatmah_recitation_link l
                      where l.khatmah_id = p_khatmah_id
                        and (l.schedule_id, l.day_id, l.prayer_id, l.rakah_id, l.recitation_id) =
                            (c.schedule_id, c.day_id, c.prayer_id, c.rakah_id, c.recitation_id)
                  )
            ) or exists (
                select 1 from jsonb_array_elements(b.recitations_snapshot) snapshot
                where snapshot->>'chain_id' like 'khatmah:%'
            )
          )
    ) into needs_scoped_delete;

    if not needs_scoped_delete and exists (
        select 1 from public.khatmah_prayer_backup b where b.khatmah_id = p_khatmah_id
    ) and not exists (
        select 1 from public.khatmah_rakah_link l where l.khatmah_id = p_khatmah_id
          and not exists (
              select 1 from public.khatmah_prayer_backup b where b.khatmah_id = p_khatmah_id
              and (b.schedule_id, b.day_id, b.prayer_id) = (l.schedule_id, l.day_id, l.prayer_id)
          )
    ) and not exists (
        select 1 from public.khatmah_recitation_link l where l.khatmah_id = p_khatmah_id
          and not exists (
              select 1 from public.khatmah_prayer_backup b where b.khatmah_id = p_khatmah_id
              and (b.schedule_id, b.day_id, b.prayer_id) = (l.schedule_id, l.day_id, l.prayer_id)
          )
    ) then
        return public.khatmah_delete(p_khatmah_id);
    end if;

    -- Shared prayers are kept intact. Remove only rows proven by owner links.
    for affected in
        select l.schedule_id, l.day_id, l.prayer_id, l.rakah_id, l.recitation_id
        from public.khatmah_recitation_link l where l.khatmah_id = p_khatmah_id
    loop
        delete from public.khatmah_recitation_link l
        where l.khatmah_id = p_khatmah_id
          and (l.schedule_id, l.day_id, l.prayer_id, l.rakah_id, l.recitation_id) =
              (affected.schedule_id, affected.day_id, affected.prayer_id, affected.rakah_id, affected.recitation_id);
        delete from public.recitation r
        where (r.schedule_id, r.day_id, r.prayer_id, r.rakah_id, r.recitation_id) =
              (affected.schedule_id, affected.day_id, affected.prayer_id, affected.rakah_id, affected.recitation_id);
        perform public.khatmah_refresh_completion(affected.schedule_id, affected.day_id, affected.prayer_id);
    end loop;

    delete from public.khatmah_rakah_link where khatmah_id = p_khatmah_id;
    update public.khatmah_plan set status = 'cancelled' where khatmah_id = p_khatmah_id;
    return jsonb_build_object('success', true, 'khatmahId', p_khatmah_id, 'restoredPrayers', 0);
end
$function$;

revoke all on function public.khatmah_patch_loaded_readings(jsonb) from public, anon;
revoke all on function public.khatmah_delete_scoped(uuid) from public, anon;
grant execute on function public.khatmah_patch_loaded_readings(jsonb) to authenticated;
grant execute on function public.khatmah_delete_scoped(uuid) to authenticated;

-- Protect a khatmah prayer even after its last linked recitation was removed.
create function public.khatmah_has_linked_rakahs(
    p_schedule_id bigint, p_day_id numeric, p_prayer_id numeric)
returns boolean
language sql
security definer
set search_path = ''
as $function$
    select exists (
        select 1 from public.khatmah_rakah_link l
        join public.khatmah_plan p on p.khatmah_id = l.khatmah_id
        where (l.schedule_id, l.day_id, l.prayer_id) = (p_schedule_id, p_day_id, p_prayer_id)
          and p.imam_id = auth.uid() and p.status = 'active'
    );
$function$;

revoke all on function public.khatmah_has_linked_rakahs(bigint, numeric, numeric) from public, anon;
grant execute on function public.khatmah_has_linked_rakahs(bigint, numeric, numeric) to authenticated;

-- Older deployments fail explicitly instead of dropping independent additions.
create function public.khatmah_patch_loaded_readings_v2(p_plan jsonb)
returns void
language sql
security invoker
set search_path = ''
as $function$
    select public.khatmah_patch_loaded_readings(p_plan);
$function$;

revoke all on function public.khatmah_patch_loaded_readings_v2(jsonb) from public, anon;
grant execute on function public.khatmah_patch_loaded_readings_v2(jsonb) to authenticated;

create function public.read_khatmah_continuous_chain(p_khatmah_id uuid)
returns setof public.recitation
language sql
security definer
set search_path = ''
as $function$
    select r.* from public.recitation r
    join public.khatmah_recitation_link l using (schedule_id, day_id, prayer_id, rakah_id, recitation_id)
    join public.khatmah_plan p on p.khatmah_id = l.khatmah_id
    where p.khatmah_id = p_khatmah_id and p.imam_id = auth.uid() and p.status = 'active'
      and r.chain_order > 0
    order by r.chain_order, r.schedule_id, r.day_id, r.prayer_id, r.rakah_id, r.recitation_id;
$function$;

revoke all on function public.read_khatmah_continuous_chain(uuid) from public, anon;
grant execute on function public.read_khatmah_continuous_chain(uuid) to authenticated;

notify pgrst, 'reload schema';
commit;
