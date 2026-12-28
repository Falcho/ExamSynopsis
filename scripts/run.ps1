<#
Runs a PowerShell script in this directory by file name.
#>

param(
    [Parameter(Mandatory = $true, Position = 0)]
    [string]$FileName,

    [Parameter(ValueFromRemainingArguments = $true)]
    [string[]]$Arguments
)

$scriptName = [System.IO.Path]::GetFileName($FileName)
if ([string]::IsNullOrWhiteSpace([System.IO.Path]::GetExtension($scriptName))) {
    $scriptName += '.ps1'
}

$scriptPath = Join-Path $PSScriptRoot $scriptName
if (-not (Test-Path -LiteralPath $scriptPath -PathType Leaf)) {
    throw "Scriptet blev ikke fundet: $scriptName"
}

if ($null -eq $Arguments -or $Arguments.Count -eq 0) {
    & $scriptPath
}
else {
    & $scriptPath @Arguments
}
exit $LASTEXITCODE
