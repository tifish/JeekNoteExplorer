@echo off
rem Builds then launches JeekNoteExplorer. Usage: Run.cmd [Debug|Release]
setlocal
set "CONFIG=%~1"
if "%CONFIG%"=="" set "CONFIG=Debug"

rem Stop only the copy built from this directory; leave other instances running.
set "APP_EXE=%~dp0Bin\JeekNoteExplorer.exe"
powershell.exe -NoProfile -Command "$target=[IO.Path]::GetFullPath($env:APP_EXE); foreach($process in (Get-CimInstance Win32_Process -Filter 'Name=''JeekNoteExplorer.exe''')) { if($process.ExecutablePath -and [IO.Path]::GetFullPath($process.ExecutablePath) -eq $target) { $running=Get-Process -Id $process.ProcessId -ErrorAction SilentlyContinue; if($running -and $running.Path -eq $target) { $running.Kill(); $running.WaitForExit() } } }"

call "%~dp0Build.cmd" "%CONFIG%"
if errorlevel 1 exit /b 1

echo Starting application...
start "" "%APP_EXE%"
exit /b 0
