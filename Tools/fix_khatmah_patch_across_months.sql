-- Allow linked readings of the same imam to span monthly schedules.
-- Deployment changes a function definition only.
begin;

create or replace function public.khatmah_patch_loaded_readings(p_plan jsonb)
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
    deleted_chain text;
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
        set settings = case
            when expected.khatmah_chain_part is not null or coalesce(expected.chain_order, 0) = 0
                 or (not coalesce((item->>'delete')::boolean, false)
                     and (part_id is not null or member_order is null))
            then jsonb_set(jsonb_set(settings, '{readingsEdited}', 'true'::jsonb, true),
                '{readingsSplit}', 'true'::jsonb, true)
            else jsonb_set(settings, '{readingsEdited}', 'true'::jsonb, true)
        end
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

    for deleted_chain in
        select value from jsonb_array_elements_text(p_plan->'whole_khatmah_chains_to_delete')
    loop
        -- Cancel only a complete owner chain removed through the whole-chain action.
        update public.khatmah_plan p set status = 'cancelled'
        where p.imam_id = caller and p.status = 'active'
          and deleted_chain = 'khatmah:' || p.khatmah_id::text
          and coalesce(p.settings->'readingsSplit', 'false'::jsonb) <> 'true'::jsonb
          and exists (
              select 1 from jsonb_array_elements(p_plan->'changes') c
              where c->'row'->>'chain_id' = deleted_chain
                and c->'row'->>'khatmah_chain_part' is null
                and c->>'delete' = 'true'
          )
          and not exists (
              select 1 from public.khatmah_recitation_link l where l.khatmah_id = p.khatmah_id
          )
        returning p.khatmah_id into owner_id;

        if found then
            delete from public.khatmah_rakah_link l where l.khatmah_id = owner_id;
        end if;
    end loop;
end
$function$;

notify pgrst, 'reload schema';
commit;
