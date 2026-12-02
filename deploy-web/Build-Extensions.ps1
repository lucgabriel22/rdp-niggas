$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem

$output = Join-Path $PSScriptRoot 'guac-home/extensions'
New-Item -ItemType Directory -Path $output -Force | Out-Null

foreach ($extension in @(
    @{ Folder = 'monitors'; Archive = 'espaco-monitors.jar' },
    @{ Folder = 'extension'; Archive = 'espaco-privacy.jar' },
    @{ Folder = 'shortcuts'; Archive = 'espaco-shortcuts.jar' }
)) {
    $source = Join-Path $PSScriptRoot $extension.Folder
    $archive = Join-Path $output $extension.Archive
    $temporary = "$archive.new"
    if (Test-Path -LiteralPath $temporary) { Remove-Item -LiteralPath $temporary }
    [IO.Compression.ZipFile]::CreateFromDirectory($source, $temporary)
    Move-Item -LiteralPath $temporary -Destination $archive -Force
    Write-Output $archive
}
