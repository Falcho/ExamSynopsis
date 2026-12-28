-- Compare an audited edit (when the trigger is installed) with an append-only revision.
\set title 'Issue #17 demo'
\set original 'The wiki opens at 15:00.'
\set edited 'The wiki opens at 16:00.'

BEGIN;
SET LOCAL TIME ZONE 'UTC';

SELECT EXISTS (
    SELECT 1
    FROM pg_trigger t
    JOIN pg_proc f ON f.oid = t.tgfoid
    WHERE t.tgrelid = 'audited_pages'::regclass
      AND f.proname = 'log_page_change'
      AND NOT t.tgisinternal
      AND t.tgenabled IN ('O', 'A')
      AND (t.tgtype & 17) = 17 -- Row-level UPDATE
) AS audit_installed,
to_regprocedure('get_audited_page_at(integer,timestamp with time zone)') IS NOT NULL
AND to_regprocedure('get_versioned_page_at(integer,timestamp with time zone)') IS NOT NULL
    AS lookups_installed \gset

SELECT now() AS start_at, now() + interval '1 second' AS edit_at \gset

INSERT INTO users (name) VALUES ('Issue #17 demo author')
RETURNING id AS author_id \gset
INSERT INTO users (name) VALUES ('Issue #17 demo editor')
RETURNING id AS editor_id \gset

\if :audit_installed
    INSERT INTO audited_pages (title, content, updated_by, updated_at_utc)
    VALUES (:'title', :'original', :author_id, :'start_at')
    RETURNING id AS audit_id \gset
\else
    \echo 'A skipped: no enabled row-level UPDATE trigger calling log_page_change() on audited_pages.'
\endif

INSERT INTO versioned_pages (title) VALUES (:'title')
RETURNING id AS versioned_id \gset

INSERT INTO page_revisions (page_id, revision_number, content, created_by, created_at_utc)
VALUES (:versioned_id, 1, :'original', :author_id, :'start_at');

-- Display identical columns for both models, before and after the edit.
\if :audit_installed
    SELECT 'A before' AS stage, id AS page_id, title, content,
           updated_by AS editor_id, updated_at_utc AS edited_at_utc
    FROM audited_pages WHERE id = :audit_id;
\endif
SELECT 'B before' AS stage, p.id AS page_id, p.title, r.content,
       r.created_by AS editor_id, r.created_at_utc AS edited_at_utc
FROM versioned_pages p JOIN page_revisions r ON r.page_id = p.id
WHERE p.id = :versioned_id AND r.revision_number = 1;

\if :audit_installed
    UPDATE audited_pages
    SET content = :'edited', updated_by = :editor_id, updated_at_utc = :'edit_at'
    WHERE id = :audit_id;

    SELECT 'A after' AS stage, id AS page_id, title, content,
           updated_by AS editor_id, updated_at_utc AS edited_at_utc
    FROM audited_pages WHERE id = :audit_id;

    SELECT id, page_id, operation, old_content, changed_by, changed_at_utc
    FROM page_audit_entries WHERE page_id = :audit_id ORDER BY id;

    SELECT count(*) = 1 AS audit_ok
    FROM page_audit_entries
    WHERE page_id = :audit_id AND operation = 'UPDATE'
      AND old_content = :'original' AND changed_by = :editor_id
      AND changed_at_utc = :'edit_at' \gset
    \if :audit_ok
    \else
        \echo 'A failed verification; rolling back.'
        ROLLBACK;
        SELECT 1 / 0 WHERE true;
    \endif
\endif

INSERT INTO page_revisions (page_id, revision_number, content, created_by, created_at_utc)
SELECT :versioned_id, max(revision_number) + 1, :'edited', :editor_id, :'edit_at'
FROM page_revisions WHERE page_id = :versioned_id;

SELECT 'B after' AS stage, p.id AS page_id, p.title, r.content,
       r.created_by AS editor_id, r.created_at_utc AS edited_at_utc
FROM versioned_pages p JOIN page_revisions r ON r.page_id = p.id
WHERE p.id = :versioned_id ORDER BY r.revision_number DESC LIMIT 1;

SELECT page_id, revision_number, content, created_by, created_at_utc
FROM page_revisions WHERE page_id = :versioned_id ORDER BY revision_number;

SELECT count(*) = 2 AND count(*) FILTER (WHERE
    (revision_number = 1 AND content = :'original' AND created_by = :author_id AND created_at_utc = :'start_at')
    OR (revision_number = 2 AND content = :'edited' AND created_by = :editor_id AND created_at_utc = :'edit_at')
) = 2 AS revisions_ok FROM page_revisions WHERE page_id = :versioned_id \gset
\if :revisions_ok
\else
    \echo 'B failed verification; rolling back.'
    ROLLBACK;
    SELECT 1 / 0 WHERE true;
\endif

\if :audit_installed
    \if :lookups_installed
        SELECT 'A' AS model, a.* FROM get_audited_page_at(:audit_id, :'edit_at'::timestamptz) a
        UNION ALL
        SELECT 'B' AS model, b.* FROM get_versioned_page_at(:versioned_id, :'edit_at'::timestamptz) b;

        SELECT count(*) = 2 AND count(*) FILTER (
            WHERE content = :'edited' AND edited_by = :editor_id AND edited_at_utc = :'edit_at'
        ) = 2 AND count(DISTINCT model) = 2 AS lookups_ok
        FROM (
            SELECT 'A' AS model, a.* FROM get_audited_page_at(:audit_id, :'edit_at'::timestamptz) a
            UNION ALL
            SELECT 'B' AS model, b.* FROM get_versioned_page_at(:versioned_id, :'edit_at'::timestamptz) b
        ) versions \gset
        \if :lookups_ok
        \else
            \echo 'Point-in-time lookup comparison failed; rolling back.'
            ROLLBACK;
            SELECT 1 / 0 WHERE true;
        \endif
    \else
        \echo 'Point-in-time comparison skipped: both lookup functions are required.'
    \endif
\else
    \echo 'Point-in-time comparison skipped: no audited demo page.'
\endif

COMMIT;
