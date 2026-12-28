<#
Runs the SQL queries and writes each result to its own Markdown section.
#>

param(
    [string]$QueryFile = (Join-Path $PSScriptRoot '../sql/queries.sql'),
    [string]$OutputFile = (Join-Path $PSScriptRoot '../results.md')
)

$queries = [regex]::Matches(
    (Get-Content -Raw $QueryFile),
    '(?ms)^\s*--\s*(?<title>[^\r\n]+)\s*\r?\n(?<query>.*?;)'
)

if ($queries.Count -eq 0) {
    throw "Fandt ingen SQL-forespørgsler med en overskrift i $QueryFile"
}

$markdown = [System.Collections.Generic.List[string]]::new()
$index = 0

Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    foreach ($match in $queries) {
        $index++
        $title = $match.Groups['title'].Value.Trim()
        $query = $match.Groups['query'].Value.Trim()

        $result = ($query | & docker compose exec -T db psql -U wiki -d wiki 2>&1 | Out-String).TrimEnd()
        if ($LASTEXITCODE -ne 0) {
            throw "Forespørgsel $index fejlede: $title"
        }

        $markdown.Add("## $title")
        $markdown.Add('')
        $markdown.Add('```text')
        $markdown.Add($result)
        $markdown.Add('```')
        $markdown.Add('')
    }
}
finally {
    Pop-Location
}

$markdown | Set-Content -Encoding utf8 $OutputFile
Write-Host "Skrev $index resultat(er) til $OutputFile"
