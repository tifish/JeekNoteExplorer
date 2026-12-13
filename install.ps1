# JeekNoteExplorer one-click installer.
# Usage:
#   irm https://raw.githubusercontent.com/tifish/JeekNoteExplorer/main/install.ps1 | iex
$OutputEncoding = [Text.UTF8Encoding]::new($false)
$ErrorActionPreference = "Stop"
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$AppName = "JeekNoteExplorer"
$ZipName = "$AppName-win-x64.zip"
$InstallDir = Join-Path $env:LOCALAPPDATA "Programs\$AppName"
$ShortcutPath = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\$AppName.lnk"

$Mirrors = @(
    "https://cnb.cool/tifish-dev/$AppName/-/releases/download/latest",
    "https://github.com/tifish/$AppName/releases/download/latest"
)

# Abandon a mirror whose average speed over the last 10 seconds stays below
# 0.5 MB/s (after a short grace period), unless it is the last mirror.
$MinimumBytesPerSecond = 512KB
$SpeedWindowSeconds = 10
$GraceSeconds = 5

function Receive-ReleasePackage {
    param(
        [string]$Url,
        [string]$Destination,
        [bool]$EnforceMinimumSpeed
    )

    $request = [System.Net.HttpWebRequest]::Create($Url)
    $request.Timeout = 30000
    $request.ReadWriteTimeout = 30000
    $request.AllowAutoRedirect = $true

    $response = $null
    $stream = $null
    $file = $null
    try {
        $response = $request.GetResponse()
        $stream = $response.GetResponseStream()
        $file = [System.IO.File]::Create($Destination)

        $buffer = New-Object byte[] 65536
        $total = [long]0
        $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
        # Sliding window of (seconds, totalBytes) samples for the speed check.
        $samples = New-Object System.Collections.Generic.Queue[object]
        $lastReport = 0.0

        while (($read = $stream.Read($buffer, 0, $buffer.Length)) -gt 0) {
            $file.Write($buffer, 0, $read)
            $total += $read
            $now = $stopwatch.Elapsed.TotalSeconds

            $samples.Enqueue(@($now, $total))
            while ($samples.Count -gt 0 -and $samples.Peek()[0] -lt $now - $SpeedWindowSeconds) {
                $null = $samples.Dequeue()
            }

            if ($now - $lastReport -ge 1) {
                $lastReport = $now
                $mb = $total / 1MB
                Write-Host ("`r  Downloaded {0:0.0} MB..." -f $mb) -NoNewline

                if ($EnforceMinimumSpeed -and $now -gt $GraceSeconds -and $samples.Count -gt 1) {
                    $oldest = $samples.Peek()
                    $windowSeconds = $now - $oldest[0]
                    if ($windowSeconds -ge $SpeedWindowSeconds - 1) {
                        $speed = ($total - $oldest[1]) / $windowSeconds
                        if ($speed -lt $MinimumBytesPerSecond) {
                            throw ("download speed {0:0.00} MB/s stayed below 0.5 MB/s" -f ($speed / 1MB))
                        }
                    }
                }
            }
        }
        Write-Host ""
    }
    finally {
        if ($file) { $file.Dispose() }
        if ($stream) { $stream.Dispose() }
        if ($response) { $response.Dispose() }
    }
}

$tempRoot = (New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) "$AppName-install-$([Guid]::NewGuid().ToString('N'))")).FullName
try {
    $zipPath = Join-Path $tempRoot $ZipName
    $candidates = foreach ($base in $Mirrors) {
        try {
            $manifest = Invoke-RestMethod -Uri "$base/latest.json" -TimeoutSec 8
            if ($manifest.file -eq $ZipName -and $manifest.sha256 -match '^[a-fA-F0-9]{64}$') {
                [pscustomobject]@{ Base = $base; Version = [int]$manifest.version; Hash = $manifest.sha256 }
            }
        } catch { Write-Warning $_.Exception.Message }
    }
    $ordered = @($candidates | Sort-Object Version -Descending)
    $stage = $null
    $verified = $false
    for ($i = 0; $i -lt $ordered.Count; $i++) {
        try {
            $url = "$($ordered[$i].Base)/$ZipName"
            Write-Host "Downloading $url"
            Receive-ReleasePackage -Url $url -Destination $zipPath -EnforceMinimumSpeed ($i -lt $ordered.Count - 1)
            if ((Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash -ne $ordered[0].Hash) {
                throw 'Package hash mismatch.'
            }
            $stage = Join-Path $tempRoot "package-$i"
            Expand-Archive -LiteralPath $zipPath -DestinationPath $stage
            foreach ($name in @("$AppName.exe", "$($AppName)Mcp.exe")) {
                if (-not (Test-Path -LiteralPath (Join-Path $stage $name) -PathType Leaf)) {
                    throw "Package is missing $name."
                }
            }
            $verified = $true
            break
        } catch {
            Write-Warning $_.Exception.Message
            if (Test-Path -LiteralPath $zipPath) {
                Remove-Item -LiteralPath $zipPath -Force
            }
        }
    }
    if (-not $verified) { throw 'Could not download and verify the latest release.' }

    foreach ($name in @("$AppName.exe", "$($AppName)Mcp.exe")) {
        $target = [IO.Path]::GetFullPath((Join-Path $InstallDir $name))
        Get-Process -Name ([IO.Path]::GetFileNameWithoutExtension($name)) -ErrorAction SilentlyContinue | ForEach-Object {
            $exePath = $null
            try { $exePath = $_.Path } catch {}
            if ($exePath -and ([IO.Path]::GetFullPath($exePath) -eq $target)) {
                Write-Host "Stopping running instance (PID $($_.Id))..."
                Stop-Process -InputObject $_ -Force
                $_.WaitForExit()
            }
        }
    }
    & robocopy.exe $stage $InstallDir /E /XD Config Logs NewFiles /R:2 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Installation failed ($LASTEXITCODE)." }
    $templateDir = Join-Path $stage 'NewFiles'
    if (Test-Path -LiteralPath $templateDir) {
        & robocopy.exe $templateDir (Join-Path $InstallDir 'NewFiles') /E /XC /XN /XO /R:2 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
        if ($LASTEXITCODE -ge 8) { throw "Cannot install note templates ($LASTEXITCODE)." }
    }

    $shell = New-Object -ComObject WScript.Shell
    $shortcut = $shell.CreateShortcut($ShortcutPath)
    $shortcut.TargetPath = Join-Path $InstallDir "$AppName.exe"
    $shortcut.WorkingDirectory = $InstallDir
    $shortcut.Save()
    Start-Process -FilePath $shortcut.TargetPath -WorkingDirectory $InstallDir
} finally {
    if ((Split-Path -Path $tempRoot -Parent) -eq [IO.Path]::GetTempPath().TrimEnd('\')) {
        Remove-Item -LiteralPath $tempRoot -Force -Recurse
    }
}
