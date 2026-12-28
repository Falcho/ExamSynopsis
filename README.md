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
.\scripts\run.ps1 export-results
```

Filendelsen `.ps1` er valgfri:
```powershell
.\scripts\run.ps1 export-results.ps1
```
