[CmdletBinding()]
param([ValidateSet('Debug', 'Release')][string]$Configuration = 'Release', [switch]$Published)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    if ($Published) {
        $application = Join-Path $root 'artifacts/EduManager-2.0-win-x64/EduManager.UI.exe'
        if (-not (Test-Path -LiteralPath $application -PathType Leaf)) { throw 'Run Scripts/Publish.ps1 first.' }
        & $application
    } else {
        dotnet run --project EduManager.UI --configuration $Configuration
        if ($LASTEXITCODE -ne 0) { throw "Application launch failed ($LASTEXITCODE)." }
    }
} finally {
    Pop-Location
}
