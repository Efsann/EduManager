[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$output = Join-Path $root 'artifacts'
$published = Join-Path $output 'EduManager-2.0-win-x64'
New-Item -ItemType Directory -Path $output -Force | Out-Null
Add-Type -AssemblyName System.IO.Compression.FileSystem

function New-ProjectArchive {
    param([string]$Target, [string]$Base, [System.IO.FileInfo[]]$Files)
    $temporary = $Target + '.' + [Guid]::NewGuid().ToString('N') + '.tmp'
    try {
        $zip = [IO.Compression.ZipFile]::Open($temporary, [IO.Compression.ZipArchiveMode]::Create)
        try {
            foreach ($file in $Files) {
                $entry = $file.FullName.Substring($Base.Length + 1).Replace('\', '/')
                [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $file.FullName, $entry,
                    [IO.Compression.CompressionLevel]::Optimal) | Out-Null
            }
        } finally {
            $zip.Dispose()
        }
        Move-Item -LiteralPath $temporary -Destination $Target -Force
    } finally {
        if (Test-Path -LiteralPath $temporary) { Remove-Item -LiteralPath $temporary }
    }
}

$source = foreach ($name in 'EduManager.Entities','EduManager.DataAccess','EduManager.Business','EduManager.UI',
    'EduManager.Tests','Database','Docs','Scripts') {
    Get-ChildItem -LiteralPath (Join-Path $root $name) -Recurse -File |
        Where-Object { $_.DirectoryName -notmatch '(^|[\\/])(bin|obj|TestResults)([\\/]|$)' -and
            $_.Name -notmatch '(^\.|\.user$|\.local\.json$|preferences\.json$|\.(bak|mdf|ldf|db)$)' }
}
$source += foreach ($name in 'EduManager.sln','global.json','Directory.Build.props','.gitignore','README.md','INSTALLATION.md','PROGRESS.md','Start-EduManager.cmd','Demo.cmd') {
    Get-Item -LiteralPath (Join-Path $root $name) -Force
}
New-ProjectArchive (Join-Path $output 'EduManager-Source.zip') $root $source

if (Test-Path -LiteralPath (Join-Path $published 'EduManager.UI.exe') -PathType Leaf) {
    $files = Get-ChildItem -LiteralPath $published -Recurse -File |
        Where-Object { $_.Extension -notin '.pdb','.bak','.mdf','.ldf','.db','.user','.tmp','.trx' -and $_.Name -notin 'preferences.json','demo-2.json' }
    New-ProjectArchive (Join-Path $output 'EduManager-Windows-x64.zip') $published $files
}
