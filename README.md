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