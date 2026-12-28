# Exam Synopsis: Who changed the wiki page?

Kræver Docker Desktop, .NET 10 og `dotnet-ef`.

## Start
```
docker compose up -d
dotnet ef database update --project ExamSynopsis
```

## Nulstil (sletter alle lokale data)
```
docker compose down -v
```
Kør derefter Start igen.

## Forbindelse
`localhost:5434`. Database, bruger og adgangskode er `wiki`.

## Kør scripts
Start databasen først:
```powershell
docker compose up -d
```

Kør derefter et PowerShell-script fra projektets rodmappe:
```powershell
.\run export-results
```

Filendelsen `.ps1` er valgfri:
```powershell
.\run export-results.ps1
```

Kør `.\run` uden argumenter for at se eksempler.

### Demonstrér begge typer sidehistorik (#17)

Efter **Start**: Opret testdatabasen én gang, og kopiér kun schemaet fra den
lokale database. Ingen data kopieres. Spring opsætningen over, hvis testdatabasen
allerede er oprettet og har schemaet.

```powershell
docker compose exec -T db createdb -U wiki wiki_issue17_test
if ($LASTEXITCODE -ne 0) { throw 'Testdatabasen kunne ikke oprettes.' }
$schema = docker compose exec -T db pg_dump -U wiki --schema-only -d wiki
if ($LASTEXITCODE -ne 0) { throw 'Schemaet kunne ikke læses.' }
$schema | docker compose exec -T db psql -X -v ON_ERROR_STOP=1 -U wiki -d wiki_issue17_test
if ($LASTEXITCODE -ne 0) { throw 'Schemaet kunne ikke indlæses.' }
```

Kør derefter demoen fra projektets rod:

```powershell
.\run edit-demo-pages
```

Demoen opretter nye testdata i `wiki_issue17_test` og viser side-ID, indhold,
redaktør og tidspunkt før og efter redigeringen. Eksisterende sider ændres ikke.

- **A – Auditlog:** Kører kun, hvis triggeren på `audited_pages` kalder
  `log_page_change()`. Triggeren gemmer det gamle indhold. Uden triggeren
  springes A over; demoen skriver ikke selv auditposter.
- **B – Revisioner:** Det nye indhold gemmes som revision 2, og revision 1 bevares.

[SQL-demoen](sql/edit-demo-pages.sql) viser også de gemte historikrækker og
sammenligner opslag på samme tidspunkt, hvis begge opslagsfunktioner findes.
