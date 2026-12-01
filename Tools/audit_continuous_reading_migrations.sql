-- Read-only. Export results before deployment, then repeat after each stage.
with expected(stage, signature, names) as (values
    (1, 'public.save_continuous_prayer_plan(jsonb)', array['p_plan']),
    (1, 'public.save_continuous_prayer_plan_v2(jsonb)', array['p_plan']),
    (1, 'public.read_manual_continuous_chain(text)', array['p_chain_id']),
    (1, 'public.clear_open_prayer_readings(jsonb)', array['p_plan']),
    (1, 'public.manual_plan_has_khatmah_links(bigint,numeric,numeric,numeric,numeric)',
        array['p_schedule_id','p_day_id','p_prayer_id','p_rakah_id','p_recitation_id']),
    (2, 'public.khatmah_patch_loaded_readings(jsonb)', array['p_plan']),
    (2, 'public.khatmah_patch_loaded_readings_v2(jsonb)', array['p_plan']),
    (2, 'public.khatmah_delete_scoped(uuid)', array['p_khatmah_id']),
    (2, 'public.khatmah_has_linked_rakahs(bigint,numeric,numeric)', array['p_schedule_id','p_day_id','p_prayer_id']),
    (2, 'public.read_khatmah_continuous_chain(uuid)', array['p_khatmah_id']),
    (0, 'public.khatmah_refresh_completion(bigint,numeric,numeric)', null),
    (0, 'public.khatmah_delete(uuid)', null)
)
select e.stage, e.signature, p.oid is not null as exists_in_catalog,
       p.proargnames as argument_names, p.proargnames = e.names as arguments_match,
       pg_get_function_result(p.oid) as result_type,
       pg_get_userbyid(p.proowner) as owner, p.prosecdef as security_definer,
       has_schema_privilege('authenticated', 'public', 'USAGE') as authenticated_schema_usage,
       has_function_privilege('authenticated', p.oid, 'EXECUTE') as authenticated_execute,
       has_function_privilege('anon', p.oid, 'EXECUTE') as anon_execute,
       p.proacl as stored_acl,
       coalesce(p.proacl, acldefault('f', p.proowner)) as acl_with_defaults,
       pg_get_functiondef(p.oid) as definition
from expected e
left join pg_proc p on p.oid = to_regprocedure(e.signature)
order by e.stage, e.signature;

select c.relname, pg_get_userbyid(c.relowner) as owner, c.relacl,
       c.relrowsecurity, c.relforcerowsecurity,
       (select jsonb_agg(to_jsonb(p)) from pg_policies p
        where p.schemaname = 'public' and p.tablename = c.relname) as policies,
       (select jsonb_agg(jsonb_build_object('name', a.attname,
                'type', format_type(a.atttypid, a.atttypmod), 'not_null', a.attnotnull,
                'default', pg_get_expr(d.adbin, d.adrelid), 'acl', a.attacl) order by a.attnum)
        from pg_attribute a left join pg_attrdef d on d.adrelid = a.attrelid and d.adnum = a.attnum
        where a.attrelid = c.oid and a.attnum > 0 and not a.attisdropped) as columns,
       (select jsonb_agg(pg_get_constraintdef(k.oid)) from pg_constraint k
        where k.conrelid = c.oid or k.confrelid = c.oid) as constraints,
       (select jsonb_agg(pg_get_triggerdef(t.oid)) from pg_trigger t
        where t.tgrelid = c.oid and not t.tgisinternal) as triggers
from pg_class c join pg_namespace n on n.oid = c.relnamespace
where n.nspname = 'public' and c.relname in ('schedule','prayer','Rak''a','recitation',
      'khatmah_plan','khatmah_recitation_link','khatmah_rakah_link','khatmah_prayer_backup')
order by c.relname;

select v.relation, v.privilege,
       has_table_privilege('authenticated', to_regclass(v.relation), v.privilege) as allowed
from (values
    ('public.schedule', 'SELECT'),
    ('public.prayer', 'SELECT'), ('public.prayer', 'INSERT'), ('public.prayer', 'UPDATE'),
    ('public."Rak''a"', 'SELECT'), ('public."Rak''a"', 'INSERT'),
    ('public."Rak''a"', 'UPDATE'), ('public."Rak''a"', 'DELETE'),
    ('public.recitation', 'SELECT'), ('public.recitation', 'INSERT'),
    ('public.recitation', 'UPDATE'), ('public.recitation', 'DELETE')
) as v(relation, privilege)
order by v.relation, v.privilege;

select evtname, evtevent, evtenabled, evttags, evtfoid::regprocedure as handler
from pg_event_trigger
where evtenabled <> 'D'
order by evtname;
