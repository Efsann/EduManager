[CmdletBinding()]
param([switch]$SchemaOnly)
$ErrorActionPreference = 'Stop'
$server = '(localdb)\MSSQLLocalDB'
$name = 'SchoolDB_Demo2'
$schema = Join-Path $PSScriptRoot 'SchoolDB.sql'
$demo = Join-Path (Split-Path -Parent $PSScriptRoot) 'Demo.cmd'
if (-not (Get-Command sqlcmd -ErrorAction SilentlyContinue)) { throw 'sqlcmd is required for this optional script. Alternatively, run Demo.cmd directly.' }
$exists = & sqlcmd -S $server -E -b -d master -h -1 -W -Q "SET NOCOUNT ON; SELECT IIF(DB_ID(N'$name') IS NULL,0,1);"
if ($LASTEXITCODE -ne 0) { throw 'Cannot query LocalDB.' }
if (($exists -join '').Trim() -ne '0') { throw 'Database already exists. No changes made. Run Demo.cmd to reconnect.' }
$tmp = [IO.Path]::GetTempFileName()
try {
    $sql = [IO.File]::ReadAllText($schema).Replace('SchoolDB', $name)
    [IO.File]::WriteAllText($tmp, $sql, [Text.UTF8Encoding]::new($true))
    & sqlcmd -S $server -E -b -i $tmp -f 65001
    if ($LASTEXITCODE -ne 0) { throw 'Schema initialization failed.' }
    & sqlcmd -S $server -E -b -d $name -Q "SET NOCOUNT ON; SELECT MigrationId FROM dbo.__EFMigrationsHistory; SELECT COUNT(*) AS InitialAccounts FROM dbo.Users;"
    if ($LASTEXITCODE -ne 0) { throw 'Schema validation failed.' }
} finally {
    Remove-Item -LiteralPath $tmp -Force
}
if (-not $SchemaOnly) {
    Write-Host 'Select Open demo database and confirm. EduManager will initialize the demo data and accounts.'
    & $demo
}
