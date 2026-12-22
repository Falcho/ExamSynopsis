# Wiki history: klassediagram og filnavne (udkast)

Navnene følger [ERD.md](ERD.md). Tabeller og kolonner beskrives der; her beskrives C#-koden og filerne.

## Klassediagram

```mermaid
classDiagram
    direction TB

    class IPageHistoryService {
        <<interface>>
        +CreatePageAsync(title, content, userId, atUtc) Task~int~
        +EditPageAsync(pageId, content, userId, atUtc) Task
        +GetPageAtAsync(pageId, atUtc) Task~PageVersion?~
    }
    class AuditedPageService {
        -WikiDbContext db
    }
    class VersionedPageService {
        -WikiDbContext db
    }
    class PageVersion {
        <<record>>
        +string Content
        +int EditedBy
        +DateTime EditedAtUtc
    }
    class WikiDbContext {
        +DbSet~User~ Users
        +DbSet~AuditedPage~ AuditedPages
        +DbSet~PageAuditEntry~ PageAuditEntries
        +DbSet~VersionedPage~ VersionedPages
        +DbSet~PageRevision~ PageRevisions
        #OnModelCreating(modelBuilder) void
    }
    class User {
        +int Id
        +string Name
    }
    class AuditedPage {
        +int Id
        +string Title
        +string Content
        +int UpdatedBy
        +DateTime UpdatedAtUtc
        +List~PageAuditEntry~ AuditEntries
    }
    class PageAuditEntry {
        +int Id
        +int PageId
        +string Operation
        +string? OldContent
        +int ChangedBy
        +DateTime ChangedAtUtc
    }
    class VersionedPage {
        +int Id
        +string Title
        +List~PageRevision~ Revisions
    }
    class PageRevision {
        +int PageId
        +int RevisionNumber
        +string Content
        +int CreatedBy
        +DateTime CreatedAtUtc
    }

    IPageHistoryService <|.. AuditedPageService
    IPageHistoryService <|.. VersionedPageService
    IPageHistoryService ..> PageVersion : returnerer
    AuditedPageService --> WikiDbContext
    VersionedPageService --> WikiDbContext
    WikiDbContext ..> User
    WikiDbContext ..> AuditedPage
    WikiDbContext ..> VersionedPage
    AuditedPage "1" --> "*" PageAuditEntry : AuditEntries
    VersionedPage "1" --> "*" PageRevision : Revisions
```

`UpdatedBy`, `ChangedBy` og `CreatedBy` indeholder et `User.Id`. Databasen håndhæver det med fremmednøgler; vi har ingen `User`-property på klasserne, fordi vi ikke bruger den.

## Filer

Én klasse pr. fil, og filen hedder det samme som klassen.

```text
ExamSynopsis/                        (repoets rod)
├── compose.yaml                     PostgreSQL
├── database/postgres/
│   ├── 001_schema.sql               de fem tabeller
│   ├── 002_functions.sql            triggere og get_..._at-funktioner
│   └── 003_seed.sql                 brugerne Anna, Bo og Carla
├── docs/
│   ├── ERD.md
│   └── Klassediagram.md
└── ExamSynopsis/                    (C#-projektet)
    ├── Program.cs                   opsætning og eksemplet fra synopsis
    ├── Models/
    │   ├── User.cs
    │   ├── AuditedPage.cs
    │   ├── PageAuditEntry.cs
    │   ├── VersionedPage.cs
    │   └── PageRevision.cs
    ├── Data/
    │   └── WikiDbContext.cs
    └── Services/
        ├── IPageHistoryService.cs
        ├── PageVersion.cs
        ├── AuditedPageService.cs
        └── VersionedPageService.cs
```

Namespaces følger mapperne: `ExamSynopsis.Models`, `ExamSynopsis.Data` og `ExamSynopsis.Services`.

## Hvad metoderne gør

| Metode            | `AuditedPageService` (A)                                    | `VersionedPageService` (B)                        |
| ----------------- | ----------------------------------------------------------- | ------------------------------------------------- |
| `CreatePageAsync` | Indsætter `AuditedPage`; triggeren skriver logposten        | Indsætter `VersionedPage` og `PageRevision` nr. 1 |
| `EditPageAsync`   | Opdaterer `AuditedPage`; triggeren gemmer det gamle indhold | Indsætter `PageRevision` med højeste nummer + 1   |
| `GetPageAtAsync`  | Kalder `get_audited_page_at`                                | Kalder `get_versioned_page_at`                    |

`GetPageAtAsync` returnerer `null`, hvis siden ikke fandtes på tidspunktet.

C#-koden skriver aldrig selv til `PageAuditEntries`. Det gør triggeren `log_page_change()`.

## Regler, vi skal huske

- **Id'er:** Alle `Id` er `int` og tildeles af databasen. Sæt dem aldrig selv i C#; `CreatePageAsync` returnerer sidens nye id.
- **Revisionsnummer:** `RevisionNumber` er ikke auto-increment. `VersionedPageService` sætter det til sidens højeste nummer + 1.
- **Tid:** Alle `DateTime` skal være UTC (`DateTimeKind.Utc`), ellers afviser Npgsql dem til `timestamptz`.
- **Kolonnenavne:** `WikiDbContext` oversætter `PascalCase` til `snake_case`, f.eks. `UpdatedAtUtc` til `updated_at_utc`.
- **Databasefunktioner:** Resultatet læses med `SqlQuery<PageVersion>`, og kolonnerne skal have alias, der matcher C#:

```sql
select content as "Content", edited_by as "EditedBy", edited_at_utc as "EditedAtUtc"
from get_audited_page_at(...)
```

- **Navne:** Async-metoder slutter på `Async`, og tidspunkter slutter på `AtUtc`.
