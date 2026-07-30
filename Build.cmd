@echo off
rem Builds JeekNoteExplorer. Usage: Build.cmd [Debug|Release]
setlocal
set "CONFIG=%~1"
if "%CONFIG%"=="" set "CONFIG=Debug"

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

echo.
echo Build succeeded -^> "%~dp0Bin"
