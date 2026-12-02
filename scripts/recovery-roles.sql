\set ON_ERROR_STOP on
SET timezone = 'UTC';
SET standard_conforming_strings = on;
SET search_path = pg_catalog;
SELECT jsonb_build_object(
  'roles', (SELECT coalesce(jsonb_agg(jsonb_build_object(
    'name', rolname, 'super', rolsuper, 'inherit', rolinherit,
    'create_role', rolcreaterole, 'create_db', rolcreatedb,
    'login', rolcanlogin, 'replication', rolreplication,
    'limit', rolconnlimit, 'password_md5', md5(rolpassword),
    'valid_until', rolvaliduntil::text, 'bypass_rls', rolbypassrls,
    'config', (SELECT setconfig FROM pg_db_role_setting
      WHERE setrole = a.oid AND setdatabase = 0)) ORDER BY rolname COLLATE "C"), '[]')
    FROM pg_authid a WHERE rolname <> :'bootstrap'),
  'memberships', (SELECT coalesce(jsonb_agg(jsonb_build_object(
    'role', r.rolname, 'member', m.rolname, 'grantor',
    CASE WHEN r.rolname LIKE 'pg\_%' ESCAPE '\' AND m.rolname LIKE 'pg\_%' ESCAPE '\'
      AND g.rolname = :'init_owner' THEN '<initdb-owner>' ELSE g.rolname END,
    'admin', a.admin_option, 'inherit', a.inherit_option, 'set', a.set_option)
    ORDER BY r.rolname COLLATE "C", m.rolname COLLATE "C", g.rolname COLLATE "C"), '[]')
    FROM pg_auth_members a JOIN pg_roles r ON r.oid = a.roleid
    JOIN pg_roles m ON m.oid = a.member JOIN pg_roles g ON g.oid = a.grantor
    WHERE r.rolname <> :'bootstrap' AND m.rolname <> :'bootstrap'),
  'settings', (SELECT coalesce(jsonb_agg(jsonb_build_object(
    'role', coalesce(r.rolname, ''), 'database', coalesce(d.datname, ''),
    'config', s.setconfig)
    ORDER BY coalesce(r.rolname, '') COLLATE "C", coalesce(d.datname, '') COLLATE "C"), '[]')
    FROM pg_db_role_setting s LEFT JOIN pg_roles r ON r.oid = s.setrole
    LEFT JOIN pg_database d ON d.oid = s.setdatabase
    WHERE coalesce(r.rolname, '') <> :'bootstrap')
)::text;
