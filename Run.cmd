@echo off
setlocal DisableDelayedExpansion
set "__PS_SELF=%~f0"
set "__PS_ARGC=0"
:__ps_arg_loop
if [%1]==[] goto :__ps_arg_done
set "__PS_CUR=%~1"
call set "__PS_ARG_%%__PS_ARGC%%=%%__PS_CUR%%"
set /a __PS_ARGC+=1
shift
goto :__ps_arg_loop
:__ps_arg_done
set "__PS_CUR="
set "__PS_SLASH_C=0"
setlocal EnableDelayedExpansion
set "_CMD=!cmdcmdline:"=!"
if /i not "!_CMD!"=="!_CMD:/c =!" (endlocal & set "__PS_SLASH_C=1") else (endlocal)
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -Command "$s=[IO.File]::ReadAllText($env:__PS_SELF,[Text.Encoding]::UTF8) -split '(?m)^#<<<PS_START>>>\r?\n',2; if($s.Count -lt 2){[Console]::Error.WriteLine('Missing #<<<PS_START>>> marker'); exit 1}; & ([scriptblock]::Create($s[1]))"
set "EXIT_CODE=%errorlevel%"
exit /b %EXIT_CODE%
#<<<PS_START>>>
# ==============================================================================
# Windows CMD + PowerShell 5.1 单文件混合脚本标准模板
# 编码: UTF-8 无 BOM | 换行: CRLF | 上方 CMD 引导段保持纯 ASCII 且勿随意修改
# ==============================================================================
$ErrorActionPreference = 'Stop'
$OutputEncoding = [Text.UTF8Encoding]::new($false)

$ScriptPath = [IO.Path]::GetFullPath($env:__PS_SELF)
$ScriptDir = [IO.Path]::GetDirectoryName($ScriptPath)
$IsSlashC = ($env:__PS_SLASH_C -eq '1')
$argc = 0
[void][int]::TryParse($env:__PS_ARGC, [ref]$argc)

$argList = New-Object System.Collections.Generic.List[string]
for ($i = 0; $i -lt $argc; $i++) {
    $envName = "__PS_ARG_$i"
    $val = [Environment]::GetEnvironmentVariable($envName, 'Process')
    if ($null -eq $val) { $val = '' }
    $argList.Add($val)
    [Environment]::SetEnvironmentVariable($envName, $null, 'Process')
}
[Environment]::SetEnvironmentVariable('__PS_SELF', $null, 'Process')
[Environment]::SetEnvironmentVariable('__PS_ARGC', $null, 'Process')
[Environment]::SetEnvironmentVariable('__PS_SLASH_C', $null, 'Process')
$ScriptArgs = $argList.ToArray()

function Test-DoubleClickLaunch {
    if (-not $IsSlashC) { return $false }
    if ([Console]::IsInputRedirected -or [Console]::IsOutputRedirected) { return $false }
    try {
        if (-not ('Win32.ConsoleHelper' -as [type])) {
            Add-Type -Namespace Win32 -Name ConsoleHelper -MemberDefinition @'
[DllImport("kernel32.dll", SetLastError = true)]
public static extern uint GetConsoleProcessList(uint[] processList, uint processCount);
'@
        }
        $pids = New-Object uint32[] 16
        $count = [Win32.ConsoleHelper]::GetConsoleProcessList($pids, [uint32]$pids.Length)
        return ($count -gt 0 -and $count -le 2)
    } catch {
        return $false
    }
}

function Invoke-Main {
    param(
        [string[]]$Arguments
    )

    $config = 'Debug'
    $output = 'Bin'
    if ($Arguments.Count -gt 0) {
        if ($Arguments[0] -eq 'Release') {
            $config = 'Release'
            $output = 'artifacts\publish'
        } elseif ($Arguments[0] -ne 'Debug') { throw 'Expected Debug or Release.' }
    }
    $dir = Join-Path $ScriptDir $output
    $exe = [IO.Path]::GetFullPath((Join-Path $dir 'JeekNoteExplorer.exe'))
    Get-Process -Name JeekNoteExplorer -ErrorAction SilentlyContinue | ForEach-Object {
        $procPath = $null
        try { $procPath = $_.Path } catch {}
        if ($procPath -and ([IO.Path]::GetFullPath($procPath) -eq $exe)) {
            $_.Kill()
            $_.WaitForExit()
        }
    }
    & (Join-Path $ScriptDir 'Build.cmd') $config
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    Start-Process -FilePath $exe -WorkingDirectory $dir
}

$script:ExitCode = 0
try {
    Invoke-Main -Arguments $ScriptArgs
} catch {
    [Console]::Error.WriteLine($_.Exception.Message)
    if ($script:ExitCode -eq 0) { $script:ExitCode = 1 }
} finally {
    if (Test-DoubleClickLaunch) {
        Write-Host ''
        if ($script:ExitCode -ne 0) {
            Write-Host "执行失败 (退出码 $script:ExitCode)，请查看上方信息。" -ForegroundColor Red
        }
        Write-Host '按任意键退出...' -NoNewline
        [void][Console]::ReadKey($true)
    }
}

exit $script:ExitCode
