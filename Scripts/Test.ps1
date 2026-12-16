[CmdletBinding()]
param([string]$SqlServer)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$previous = $env:EDUMANAGER_TEST_SQLSERVER
Push-Location $root
try {
    if ($SqlServer) { $env:EDUMANAGER_TEST_SQLSERVER = $SqlServer }
    dotnet test EduManager.sln -m:1 -nr:false -c Release --logger 'trx;LogFileName=EduManager.trx' --results-directory TestResults
    if ($LASTEXITCODE -ne 0) { throw "Tests failed ($LASTEXITCODE)." }
} finally {
    $env:EDUMANAGER_TEST_SQLSERVER = $previous
    Pop-Location
}
