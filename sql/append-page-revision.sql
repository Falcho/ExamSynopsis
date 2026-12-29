-- Append one revision to an existing page using psql input variables.
-- Required variables: page_id, editor_id, content, edited_at_utc.
\set ON_ERROR_STOP on

BEGIN ISOLATION LEVEL READ COMMITTED;

-- Lock the parent first. \gset aborts if the page does not exist.
SELECT id AS locked_page_id
FROM versioned_pages
WHERE id = :'page_id'::integer
FOR UPDATE \gset

-- Use a separate statement so its snapshot includes the previous writer's commit.
INSERT INTO page_revisions (page_id, revision_number, content, created_by, created_at_utc)
SELECT :locked_page_id, coalesce(max(revision_number), 0) + 1,
       :'content', :'editor_id'::integer, :'edited_at_utc'::timestamptz
FROM page_revisions
WHERE page_id = :locked_page_id
RETURNING page_id, revision_number, content, created_by, created_at_utc;

COMMIT;
