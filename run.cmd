@echo off
rem Runs a PowerShell script from the project's scripts folder.
setlocal
if "%~1"=="" (
    echo Usage: .\run script-name
    echo Examples: .\run edit-demo-pages   or   .\run export-results
    exit /b 0
)

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\run.ps1" %*
exit /b %errorlevel%
