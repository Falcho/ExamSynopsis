-- 1. Anna opretter siden
INSERT INTO audited_pages (title, content, updated_by, updated_at_utc)
VALUES ('Transaktion A', 'Åbner kl. 15', 
        (SELECT min(id) FROM users WHERE name = 'Anna'), '2026-12-28 10:00+00');

-- 2. Bo redigerer, men fortryder
BEGIN;

UPDATE audited_pages
SET content = 'Åbner kl. 16',
    updated_by = (SELECT min(id) FROM users WHERE name = 'Bo'),
    updated_at_utc = '2026-12-28 12:00+00'
WHERE title = 'Transaktion A';

-- Inde i transaktionen: ny tekst og 2 logposter
SELECT content FROM audited_pages WHERE title = 'Transaktion A';
SELECT e.operation, e.old_content, u.name
FROM page_audit_entries e
JOIN audited_pages p ON p.id = e.page_id 
JOIN users u ON u.id = e.changed_by
WHERE p.title = 'Transaktion A' ORDER BY e.id;

ROLLBACK;


-- 3. Efter rollback: gammel tekst og 1 logpost
SELECT content FROM audited_pages WHERE title = 'Transaktion A';
SELECT e.operation, e.old_content, u.name
FROM page_audit_entries e 
JOIN audited_pages p ON p.id = e.page_id
JOIN users u ON u.id = e.changed_by
WHERE p.title = 'Transaktion A' ORDER BY e.id;