# Wiki history: ERD og fælles navne (udkast)

**Problemstilling:** Who changed the wiki page? Vi sammenligner en audit-tabel med en append-only revisionsmodel og viser, hvordan databasen genskaber en side på et valgt tidspunkt.

Begge modeller ligger i samme PostgreSQL-database og får de samme redigeringer, så resultaterne kan sammenlignes direkte.

## ERD

```mermaid
erDiagram
    users ||--o{ audited_pages : last_updated
    users ||--o{ page_audit_entries : changed
    audited_pages ||--o{ page_audit_entries : logs
    users ||--o{ page_revisions : created
    versioned_pages ||--o{ page_revisions : has

    users {
        int id PK "auto-increment"
        text name
    }
    audited_pages {
        int id PK "auto-increment"
        text title
        text content "nuværende indhold"
        int updated_by FK
        timestamptz updated_at_utc
    }
    page_audit_entries {
        int id PK "auto-increment"
        int page_id FK
        text operation "INSERT eller UPDATE"
        text old_content "null ved INSERT"
        int changed_by FK
        timestamptz changed_at_utc
    }
    versioned_pages {
        int id PK "auto-increment"
        text title
    }
    page_revisions {
        int page_id PK, FK "(composite)"
        int revision_number PK "(composite)"
        text content "hele indholdet"
        int created_by FK
        timestamptz created_at_utc
    }
```

## De to modeller

| | A: Audit-tabel | B: Append-only revisioner |
|---|---|---|
| Tabeller | `audited_pages`, `page_audit_entries` | `versioned_pages`, `page_revisions` |
| En redigering | `UPDATE` af siden; en trigger gemmer det gamle indhold | `INSERT` af en ny revision |
| Nuværende side | Står direkte i `audited_pages` | Revisionen med højeste `revision_number` |
| Side på tidspunkt T | `old_content` fra første ændring **efter** T; findes den ikke, bruges det nuværende indhold | Seneste revision **til og med** T |
| Hvem skrev den? | `changed_by` i seneste logpost til og med T | `created_by` på samme revision |

Findes siden endnu ikke på tidspunkt T, returneres ingen række.

## Fælles navne

Databasen bruger `snake_case` og C# bruger `PascalCase`.

| Tabel | C#-klasse |
|---|---|
| `users` | `User` |
| `audited_pages` | `AuditedPage` |
| `page_audit_entries` | `PageAuditEntry` |
| `versioned_pages` | `VersionedPage` |
| `page_revisions` | `PageRevision` |

| Databasefunktion | Formål |
|---|---|
| `log_page_change()` | Triggerfunktion: skriver til `page_audit_entries` ved insert og update |
| `reject_history_change()` | Triggerfunktion: afviser update og delete i de to historiktabeller |
| `get_audited_page_at(p_page_id, p_at_utc)` | Genskaber en side med model A |
| `get_versioned_page_at(p_page_id, p_at_utc)` | Genskaber en side med model B |

De to `get_..._at`-funktioner returnerer samme kolonner: `content`, `edited_by`, `edited_at_utc`.

| C# | Navn |
|---|---|
| DbContext | `WikiDbContext` |
| Interface | `IPageHistoryService` |
| Implementeringer | `AuditedPageService`, `VersionedPageService` |
| Resultat | `PageVersion(string Content, int EditedBy, DateTime EditedAtUtc)` |

Metoder i `IPageHistoryService`:

```csharp
Task<int> CreatePageAsync(string title, string content, int userId, DateTime atUtc);
Task EditPageAsync(int pageId, string content, int userId, DateTime atUtc);
Task<PageVersion?> GetPageAtAsync(int pageId, DateTime atUtc);
```

`CreatePageAsync` returnerer det id, som databasen har givet siden.

## Eksempel til synopsis

| Tid (UTC) | Bruger | Indhold |
|---|---|---|
| 10:00 | Anna | Åbner kl. 15 |
| 12:00 | Bo | Åbner kl. 16 |
| 14:00 | Carla | Åbner kl. 16 i kantinen |

Spørgsmålet "Hvordan så siden ud kl. 13:00?" skal give Bos version i begge modeller. Test også kl. 09:00 (ingen side) og præcis kl. 12:00 (Bos version).

## Antagelser og afgrænsning

- Alle `id`-kolonner er `int generated always as identity`, så databasen tildeler dem. Der kan være huller i rækken, f.eks. efter en fejlet `INSERT`.
- `revision_number` er ikke auto-increment. Det starter ved 1 for hver side og tælles op af `VersionedPageService`.
- Den samme side kan have forskelligt id i de to modeller. Brug det id, som `CreatePageAsync` returnerer.
- Kun `content` har historik. `title` ændres ikke.
- Hver revision gemmer hele teksten, ikke en diff.
- Tidspunktet sendes med fra C#, så eksemplerne kan gentages. Redigeringer af samme side skal komme i tidsrækkefølge; det håndhæver databasen ikke.
- Sletning af sider, login, rettigheder og brugerflade er uden for projektet.
- Triggere beskytter mod almindelige `UPDATE` og `DELETE`, men ikke mod en databaseejer, der slår dem fra.

## Kobling til faget

| Uge | Emne | Hvor i projektet |
|---|---|---|
| W35 | Relationel modellering | ERD og nøgler |
| W36 | Constraints | Fremmednøgler, `CHECK` og primærnøglen (`page_id`, `revision_number`) |
| W37 | SQL programmability | Triggere og de to `get_..._at`-funktioner |
| W43 | Database design optimization | Hvilke værdier skal være aktuelle, og hvilke skal bevares? |
| W44 | Query optimization | Muligt indeks på `page_audit_entries(page_id, changed_at_utc)` |
| W45 | Transactions | To samtidige redigeringer: samme `revision_number` afvises i model B, mens model A kan overskrive uden advarsel |
