param([string]$Destination, [switch]$NoLaunch)
$ErrorActionPreference = 'Stop'

if (-not $Destination) {
    $Destination = (Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'PublishDirectory.txt')).Trim()
}
if ($Destination -notmatch '^(?:[A-Za-z]:[\\/]|\\\\[^\\]+\\[^\\]+)') {
    throw 'Specify an absolute publish directory.'
}
$target = [IO.Path]::GetFullPath($Destination).TrimEnd('\')
$repo = [IO.Path]::GetFullPath($PSScriptRoot).TrimEnd('\')
if ($target -eq [IO.Path]::GetPathRoot($target).TrimEnd('\') -or $target -eq $repo -or
    $target.StartsWith("$repo\", 'OrdinalIgnoreCase') -or $repo.StartsWith("$target\", 'OrdinalIgnoreCase')) {
    throw 'Choose a publish directory separate from the repository and drive root.'
}

# Build into a fresh folder. Bin can contain a running Debug app and local user settings.
$stage = (New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid()))).FullName
try {
    dotnet build (Join-Path $repo 'JeekNoteExplorer\JeekNoteExplorer.csproj') -c Release "-p:AppOutputDirectory=$stage"
    if ($LASTEXITCODE -ne 0) { throw 'Release build failed.' }
    dotnet publish (Join-Path $repo 'JeekNoteExplorerMcp\JeekNoteExplorerMcp.csproj') -c Release -o $stage
    if ($LASTEXITCODE -ne 0) { throw 'Adapter publish failed.' }
    Copy-Item -LiteralPath (Join-Path $repo 'Bin\Setup.cmd'), (Join-Path $repo 'Bin\dotnet-install.ps1') -Destination $stage

    $exe = Join-Path $target 'JeekNoteExplorer.exe'
    Get-Process -Name JeekNoteExplorer -ErrorAction SilentlyContinue | Where-Object Path -eq $exe | ForEach-Object {
        $_.Kill()
        $_.WaitForExit()
    }
    robocopy $stage $target /E /R:2 /W:1 /NFL /NDL /NJH /NJS /NP
    if ($LASTEXITCODE -ge 8) { throw "Publish copy failed ($LASTEXITCODE)." }
    robocopy (Join-Path $repo 'Bin\NewFiles') (Join-Path $target 'NewFiles') /E /XC /XN /XO /R:2 /W:1 /NFL /NDL /NJH /NJS /NP
    if ($LASTEXITCODE -ge 8) { throw "Template copy failed ($LASTEXITCODE)." }
    if (-not $NoLaunch) { Start-Process -FilePath $exe -WorkingDirectory $target }
} finally {
    Remove-Item -LiteralPath $stage -Recurse -Force
}
