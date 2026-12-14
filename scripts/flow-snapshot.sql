-- Run with PostgreSQL 18 psql -X -w -qAt -f scripts/flow-snapshot.sql.
-- Stop writers first. Capture once before the dump and again before starting the restored application.
\set ON_ERROR_STOP on
\encoding UTF8
BEGIN ISOLATION LEVEL REPEATABLE READ READ ONLY;
SET LOCAL search_path = pg_catalog;
SET LOCAL row_security = off;
SET LOCAL TIME ZONE 'UTC';
SET LOCAL DateStyle = 'ISO, YMD';
SET LOCAL IntervalStyle = 'iso_8601';
SET LOCAL extra_float_digits = 3;
SET LOCAL bytea_output = 'hex';
SET LOCAL lock_timeout = '5s';
SET LOCAL statement_timeout = '10min';

SELECT 'flow-snapshot-v1';
-- Inventory every ordinary user table. ONLY counts inherited rows once, in their physical tables.
-- Bytea ordering is independent of collation. Preserve duplicate rows and bound each aggregate
-- to a block of 1024 digests before hashing the ordered block digests for the table.
SELECT format($statement$
  WITH ordered AS (
    SELECT digest, (row_number() OVER (ORDER BY digest) - 1) / 1024 AS block_no
    FROM (
      SELECT sha256(convert_to(to_jsonb(r)::text, 'UTF8')) AS digest
      FROM ONLY %I.%I AS r
    ) rows_to_hash
  ), blocks AS (
    SELECT block_no, count(*) AS n, sha256(string_agg(digest, ''::bytea ORDER BY digest)) AS digest
    FROM ordered GROUP BY block_no
  )
  SELECT json_build_array(%L, %L, coalesce(sum(n), 0), %L,
    encode(sha256(coalesce(string_agg(digest, ''::bytea ORDER BY block_no), ''::bytea)), 'hex'))
  FROM blocks
$statement$, n.nspname, c.relname, n.nspname, c.relname,
  (SELECT encode(sha256(convert_to(coalesce(jsonb_agg(
    jsonb_build_array(a.attname, format_type(a.atttypid, a.atttypmod), a.attnotnull)
    ORDER BY a.attnum)::text, '[]'), 'UTF8')), 'hex')
   FROM pg_attribute a WHERE a.attrelid = c.oid AND a.attnum > 0 AND NOT a.attisdropped))
FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
WHERE c.relkind = 'r' AND n.nspname !~ '^pg_' AND n.nspname <> 'information_schema'
ORDER BY n.nspname COLLATE "C", c.relname COLLATE "C"
\gexec
COMMIT;
SELECT 'flow-snapshot-complete';
