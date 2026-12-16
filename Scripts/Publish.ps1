[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$published = Join-Path $root 'artifacts/EduManager-2.0-win-x64'
Push-Location $root
try {
    dotnet publish EduManager.UI -c Release -r win-x64 --self-contained true -o $published -m:1 -nr:false -p:DebugType=None -p:DebugSymbols=false
    if ($LASTEXITCODE -ne 0) { throw "Publish failed ($LASTEXITCODE)." }
    foreach ($name in 'Start-EduManager.cmd','Demo.cmd','INSTALLATION.md','README.md') {
        Copy-Item -LiteralPath (Join-Path $root $name) -Destination $published -Force
    }
    Copy-Item -LiteralPath (Join-Path $root 'Docs') -Destination $published -Recurse -Force
    Copy-Item -LiteralPath (Join-Path $root 'Database') -Destination $published -Recurse -Force
} finally {
    Pop-Location
}
