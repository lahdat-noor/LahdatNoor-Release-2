-- Run only for stages successfully installed from the matching create-only files.
-- Run only the applicable transaction if deployment stopped after stage 1.
-- Retains khatmah_chain_part, including any values written after rollout.

-- Stage 2
begin;
drop function public.khatmah_patch_loaded_readings_v2(jsonb);
drop function public.read_khatmah_continuous_chain(uuid);
drop function public.khatmah_has_linked_rakahs(bigint, numeric, numeric);
drop function public.khatmah_delete_scoped(uuid);
drop function public.khatmah_patch_loaded_readings(jsonb);
notify pgrst, 'reload schema';
commit;

-- Stage 1
begin;
drop function public.clear_open_prayer_readings(jsonb);
drop function public.read_manual_continuous_chain(text);
drop function public.save_continuous_prayer_plan_v2(jsonb);
drop function public.save_continuous_prayer_plan(jsonb);
drop function if exists public.manual_plan_has_khatmah_links(bigint, numeric, numeric, numeric, numeric);
notify pgrst, 'reload schema';
commit;
