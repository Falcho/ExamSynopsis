-- Sammenligner lagring og historiske opslag i model A og B med identiske data.
-- Kør KUN i databasen wiki_measure: scriptet tømmer alle tabeller først.
\set ON_ERROR_STOP on
\pset pager off

DO $$
BEGIN
    IF current_database() <> 'wiki_measure' THEN
        RAISE EXCEPTION 'Forkert database: %. Brug wiki_measure.', current_database();
    END IF;
END $$;

TRUNCATE page_audit_entries, page_revisions, audited_pages, versioned_pages, users
    RESTART IDENTITY CASCADE;
DROP INDEX IF EXISTS ix_measure_audit_page_time;

INSERT INTO users (name) VALUES ('Anna'), ('Bo'), ('Carla');

\echo '1. Opretter 100 sider med 100 versioner i begge modeller (ca. 1,5 KB tekst pr. version)'
DO $$
DECLARE
    v_text text;
    v_time timestamptz;
    v_user int;
BEGIN
    PERFORM setseed(0.42);
    FOR v IN 1..100 LOOP
        v_time := timestamptz '2026-01-01 00:00+00' + v * interval '1 hour';
        v_user := 1 + (v - 1) % 3;
        FOR p IN 1..100 LOOP
            SELECT string_agg(md5(random()::text), '') INTO v_text FROM generate_series(1, 47);
            IF v = 1 THEN
                INSERT INTO audited_pages (title, content, updated_by, updated_at_utc)
                VALUES ('Side ' || p, v_text, v_user, v_time);
                INSERT INTO versioned_pages (title) VALUES ('Side ' || p);
            ELSE
                UPDATE audited_pages
                SET content = v_text, updated_by = v_user, updated_at_utc = v_time
                WHERE id = p;
            END IF;
            INSERT INTO page_revisions (page_id, revision_number, content, created_by, created_at_utc)
            VALUES (p, v, v_text, v_user, v_time);
        END LOOP;
    END LOOP;
END $$;

-- Fjerner døde rækker efter UPDATE, så vi kun måler de gemte data
VACUUM FULL ANALYZE audited_pages;
VACUUM FULL ANALYZE page_audit_entries;
VACUUM FULL ANALYZE versioned_pages;
VACUUM FULL ANALYZE page_revisions;

\echo '2. Giver modellerne samme svar? (0 forskelle = ja)'
SELECT count(*) AS opslag,
       count(*) FILTER (WHERE (a.content, a.edited_by, a.edited_at_utc)
                IS DISTINCT FROM (b.content, b.edited_by, b.edited_at_utc)) AS forskelle
FROM generate_series(1, 100) AS p(id)
CROSS JOIN generate_series(timestamptz '2026-01-01 00:30+00',
                           timestamptz '2026-01-05 05:30+00', interval '1 hour') AS t(at)
LEFT JOIN LATERAL get_audited_page_at(p.id, t.at) a ON true
LEFT JOIN LATERAL get_versioned_page_at(p.id, t.at) b ON true;

\echo '3. Lagringsforbrug'
SELECT model, tabel, raekker,
       pg_size_pretty(pg_table_size(tabel::regclass))   AS data,
       pg_size_pretty(pg_indexes_size(tabel::regclass)) AS indekser,
       pg_size_pretty(pg_total_relation_size(tabel::regclass)) AS i_alt
FROM (VALUES
    ('A', 'audited_pages',      (SELECT count(*) FROM audited_pages)),
    ('A', 'page_audit_entries', (SELECT count(*) FROM page_audit_entries)),
    ('B', 'versioned_pages',    (SELECT count(*) FROM versioned_pages)),
    ('B', 'page_revisions',     (SELECT count(*) FROM page_revisions))
) AS x(model, tabel, raekker);

SELECT 'A' AS model, pg_size_pretty(pg_total_relation_size('audited_pages')
                                  + pg_total_relation_size('page_audit_entries')) AS i_alt
UNION ALL
SELECT 'B', pg_size_pretty(pg_total_relation_size('versioned_pages')
                         + pg_total_relation_size('page_revisions'));

\echo '4. Execution plan, model A (kun indeks paa page_id)'
EXPLAIN (ANALYZE, BUFFERS, COSTS OFF)
SELECT * FROM get_audited_page_at(50, '2026-01-03 02:30+00');

\echo '5. Execution plan, model B'
EXPLAIN (ANALYZE, BUFFERS, COSTS OFF)
SELECT * FROM get_versioned_page_at(50, '2026-01-03 02:30+00');

\echo '6. Execution plan, model A med indeks paa (page_id, changed_at_utc)'
CREATE INDEX ix_measure_audit_page_time ON page_audit_entries (page_id, changed_at_utc);
ANALYZE page_audit_entries;
EXPLAIN (ANALYZE, BUFFERS, COSTS OFF)
SELECT * FROM get_audited_page_at(50, '2026-01-03 02:30+00');
