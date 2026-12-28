# Runs the page history demo against the isolated PostgreSQL test database.

$repoRoot = Split-Path -Parent $PSScriptRoot
$sqlFile = Join-Path $repoRoot 'sql/edit-demo-pages.sql'

Push-Location $repoRoot
try {
    Get-Content -Raw -LiteralPath $sqlFile -ErrorAction Stop |
        docker compose exec -T db psql -X -v ON_ERROR_STOP=1 -P pager=off -U wiki -d wiki_issue17_test
    if ($LASTEXITCODE -ne 0) {
        throw 'Page history demo failed.'
    }
}
finally {
    Pop-Location
}
