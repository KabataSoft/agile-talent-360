\set ON_ERROR_STOP on
SET search_path = pg_catalog;
DO $$
DECLARE r record; identities integer := 0; businesses integer := 0;
BEGIN
  IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'metabase_reader'
    AND NOT rolsuper AND NOT rolcreaterole AND NOT rolcreatedb AND NOT rolbypassrls
    AND NOT rolreplication) OR has_schema_privilege('metabase_reader', 'public', 'CREATE') THEN
    RAISE EXCEPTION 'reader role unsafe';
  END IF;
  FOR r IN SELECT schemaname, tablename FROM pg_tables
    WHERE schemaname = 'public'
  LOOP
    IF r.tablename LIKE 'AspNet%' THEN
      identities := identities + 1;
      IF has_table_privilege('metabase_reader', format('%I.%I', r.schemaname, r.tablename),
        'SELECT,INSERT,UPDATE,DELETE,TRUNCATE,REFERENCES,TRIGGER')
        OR has_any_column_privilege('metabase_reader', format('%I.%I', r.schemaname, r.tablename),
          'SELECT,INSERT,UPDATE,REFERENCES') THEN
        RAISE EXCEPTION 'identity access';
      END IF;
    ELSE
      businesses := businesses + 1;
      IF NOT has_table_privilege('metabase_reader', format('%I.%I', r.schemaname, r.tablename), 'SELECT')
        OR has_table_privilege('metabase_reader', format('%I.%I', r.schemaname, r.tablename),
          'INSERT,UPDATE,DELETE,TRUNCATE,REFERENCES,TRIGGER')
        OR has_any_column_privilege('metabase_reader', format('%I.%I', r.schemaname, r.tablename),
          'INSERT,UPDATE,REFERENCES') THEN
        RAISE EXCEPTION 'business privileges';
      END IF;
    END IF;
  END LOOP;
  IF identities <> 7 OR businesses = 0 THEN RAISE EXCEPTION 'missing tables'; END IF;
END $$;
SET ROLE metabase_reader;
DO $$
DECLARE r record;
BEGIN
  FOR r IN SELECT schemaname, tablename FROM pg_tables WHERE schemaname = 'public'
  LOOP
    IF r.tablename LIKE 'AspNet%' THEN
      BEGIN
        EXECUTE format('SELECT 1 FROM %I.%I LIMIT 1', r.schemaname, r.tablename);
        RAISE EXCEPTION 'identity select unexpectedly allowed';
      EXCEPTION WHEN insufficient_privilege THEN NULL;
      END;
    ELSE
      EXECUTE format('SELECT 1 FROM %I.%I LIMIT 1', r.schemaname, r.tablename);
      BEGIN
        EXECUTE format('DELETE FROM %I.%I WHERE false', r.schemaname, r.tablename);
        RAISE EXCEPTION 'business write unexpectedly allowed';
      EXCEPTION WHEN insufficient_privilege OR read_only_sql_transaction THEN NULL;
      END;
    END IF;
  END LOOP;
END $$;
RESET ROLE;
