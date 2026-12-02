\set ON_ERROR_STOP on
SET timezone = 'UTC';
SET datestyle = 'ISO, YMD';
SET extra_float_digits = 3;
SET bytea_output = 'hex';
SET standard_conforming_strings = on;
SET search_path = pg_catalog;
CREATE FUNCTION pg_temp.recovery_state() RETURNS jsonb LANGUAGE plpgsql AS $$
DECLARE r record; rows_count bigint; content_hash text; value jsonb;
        tables_state jsonb := '[]'; sequences_state jsonb := '[]';
BEGIN
  FOR r IN
    SELECT n.nspname, c.relname, c.relkind
    FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
    WHERE n.nspname !~ '^pg_' AND n.nspname <> 'information_schema'
      AND c.relkind IN ('r', 'p', 'm')
    ORDER BY n.nspname COLLATE "C", c.relname COLLATE "C"
  LOOP
    EXECUTE format(
      'SELECT count(*), md5(coalesce(string_agg(md5(rowjson), '''' ORDER BY rowjson COLLATE "C"), '''')) FROM (SELECT to_jsonb(t)::text AS rowjson FROM %I.%I t) s',
      r.nspname, r.relname) INTO rows_count, content_hash;
    tables_state := tables_state || jsonb_build_array(jsonb_build_object(
      'schema', r.nspname, 'table', r.relname, 'kind', r.relkind,
      'count', rows_count::text, 'md5', content_hash));
  END LOOP;
  FOR r IN
    SELECT n.nspname, c.relname FROM pg_class c
    JOIN pg_namespace n ON n.oid = c.relnamespace
    WHERE c.relkind = 'S' AND n.nspname !~ '^pg_'
    ORDER BY n.nspname COLLATE "C", c.relname COLLATE "C"
  LOOP
    EXECUTE format('SELECT jsonb_build_object(''last_value'', last_value::text, ''is_called'', is_called) FROM %I.%I',
      r.nspname, r.relname) INTO value;
    sequences_state := sequences_state || jsonb_build_array(
      value || jsonb_build_object('schema', r.nspname, 'sequence', r.relname));
  END LOOP;
  RETURN jsonb_build_object('tables', tables_state, 'sequences', sequences_state,
    'constraints', (
      SELECT coalesce(jsonb_agg(jsonb_build_object(
        'schema', n.nspname, 'table', c.relname, 'name', con.conname,
        'validated', con.convalidated, 'definition', pg_get_constraintdef(con.oid, false))
        ORDER BY n.nspname COLLATE "C", c.relname COLLATE "C", con.conname COLLATE "C"), '[]')
      FROM pg_constraint con JOIN pg_class c ON c.oid = con.conrelid
      JOIN pg_namespace n ON n.oid = c.relnamespace
      WHERE n.nspname !~ '^pg_' AND n.nspname <> 'information_schema'),
    'database', (
      SELECT jsonb_build_object('name', d.datname, 'owner', pg_get_userbyid(d.datdba),
        'encoding', pg_encoding_to_char(d.encoding), 'collate', d.datcollate,
        'ctype', d.datctype, 'locale_provider', d.datlocprovider,
        'icu_locale', d.daticulocale, 'connection_limit', d.datconnlimit,
        'allow_connections', d.datallowconn, 'acl',
        (SELECT coalesce(jsonb_agg(a::text ORDER BY a::text COLLATE "C"), '[]')
         FROM unnest(d.datacl) a))
      FROM pg_database d WHERE d.datname = current_database()));
END $$;
SELECT pg_temp.recovery_state()::text;
