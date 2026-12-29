# Concurrency tests

The tests in `ExamSynopsis.Tests/ConcurrentEditTests.cs` answer one question:
**what happens if two people save the same wiki page at the same time?**

Each test starts with a fresh `wiki_test` database. Bo and Carla both base their edits on Anna's version of the page.

## Run the tests

```powershell
docker compose up -d
dotnet test ExamSynopsis.Tests
```

The tests use their own database, so your normal data is not affected.

## Test 1: Model A (audit table)

`ModelA_LastSaveWins_ButLogKeepsOverwrittenText`

1. **Setup:** Anna creates the page. Bo and Carla both open it.
2. **Action:** Bo corrects the opening hours, Carla adds a section, and both save at once.
3. **Checks:**
   - Neither save fails.
   - The log has 3 entries: one `INSERT` (Anna) and two `UPDATE` (Bo and Carla).
   - The overwritten text can be found in `old_content`.

**Result:** One person can overwrite another without warning, but the lost text is still in the log.

## Test 2: Model B (append-only revisions)

`ModelB_SameRevisionNumber_OnlyOneIsSaved`

1. **Setup:** Anna creates the page as revision 1.
2. **Action:** Bo and Carla have both seen revision 1, so both try to save revision 2.
3. **Checks:**
   - Exactly one save succeeds. The other is rejected as a duplicate.
   - There are 2 revisions in total.

**Result:** The composite key (`page_id`, `revision_number`) stops two people from creating the same revision.

## Caveat for model B

Model B only rejects a save if both people ask for the **same revision number**. That depends on how the number is chosen:

|                                | The test                    | `sql/append-page-revision.sql`   |
| ------------------------------ | --------------------------- | -------------------------------- |
| Next number                    | The revision you opened + 1 | The highest number right now + 1 |
| Bo gets                        | 2                           | 2                                |
| Carla gets                     | 2, rejected                 | Waits for Bo, then gets 3, saved |
| Is Carla told about Bo's edit? | Yes, she gets an error      | No                               |

With the script, Carla's text becomes the current page, but it is based on Anna's version. Bo's correction is therefore missing from the page, although it is still saved as revision 2.

## Conclusion

- **Model A** does not prevent overwriting, but a lost edit can be found in the log.
- **Model B** guarantees unique revision numbers. It only warns about a conflict if the new number is based on the revision the user opened.

## Possible improvement: prevent overwrites in model A

This is **not implemented**. Model A could reject outdated saves with a `version` column on `audited_pages`:

```sql
ALTER TABLE audited_pages ADD COLUMN version integer NOT NULL DEFAULT 1;
```

A save then only goes through if the page still has the version the user opened:

```sql
UPDATE audited_pages
SET content = :content,
    updated_by = :user_id,
    updated_at_utc = :at_utc,
    version = version + 1
WHERE id = :page_id
  AND version = :opened_version;
```

| Step                       | Version in the database | Result                                  |
| -------------------------- | ----------------------- | --------------------------------------- |
| Bo and Carla open the page | 1                       |                                         |
| Bo saves with version 1    | 2                       | Saved                                   |
| Carla saves with version 1 | 2                       | 0 rows updated, so her save is rejected |

The application must treat "0 rows updated" as a conflict and ask Carla to reload the page. No log entry is written for the rejected save, because the trigger only runs for rows that are actually updated.

This is called **optimistic concurrency**: the page is not locked while someone is editing, but the version is checked when they save.

We left it out because the project is about history and reconstruction, and the current behaviour shows the difference between the two models more clearly.
