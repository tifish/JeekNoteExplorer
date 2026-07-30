@echo off
rem Builds then launches JeekNoteExplorer. Usage: Run.cmd [Debug|Release]
setlocal
set "CONFIG=%~1"
if "%CONFIG%"=="" set "CONFIG=Debug"

rem Stop only the copy built from this directory; leave other instances running.
set "APP_EXE=%~dp0Bin\JeekNoteExplorer.exe"
powershell.exe -NoProfile -Command "$target=[IO.Path]::GetFullPath($env:APP_EXE); foreach($process in (Get-CimInstance Win32_Process -Filter 'Name=''JeekNoteExplorer.exe''')) { if($process.ExecutablePath -and [IO.Path]::GetFullPath($process.ExecutablePath) -eq $target) { Stop-Process -Id $process.ProcessId -Force } }"

echo Building (%CONFIG%)...
dotnet build "%~dp0JeekNoteExplorer\JeekNoteExplorer.csproj" -c %CONFIG%
if errorlevel 1 (
    echo.
    echo Build FAILED.
    pause
    exit /b 1
)

rem The MCP stdio adapter is published single-file so NetBeauty leaves it alone.
dotnet publish "%~dp0JeekNoteExplorerMcp\JeekNoteExplorerMcp.csproj" -c %CONFIG% -o "%~dp0Bin"
if errorlevel 1 (
    echo.
    echo Build FAILED.
    pause
    exit /b 1
)

echo Starting application...
start "" "%APP_EXE%"
exit /b 0
