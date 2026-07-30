@echo off
setlocal

taskkill /f /im JeekNoteExplorer.exe >nul 2>nul
dotnet build "%~dp0JeekNoteExplorer\JeekNoteExplorer.csproj" --configuration Release
if errorlevel 1 (
    echo Build failed.
    pause
    exit /b
)

rem The MCP stdio adapter is published single-file so NetBeauty leaves it alone.
dotnet publish "%~dp0JeekNoteExplorerMcp\JeekNoteExplorerMcp.csproj" -c Release -o "%~dp0Bin"
if errorlevel 1 (
    echo Publish failed.
    pause
    exit /b
)

if not exist PublishDirectory.txt (
    echo Please create a file named PublishDirectory.txt and write the target directory path in it.
    pause
    exit /b
)

set /p targetDir=<PublishDirectory.txt

rd /s /q "%~dp0bin\Logs"
del /s /q "%targetDir%\*.*"
xcopy /e /y bin "%targetDir%\" &&^
cd /d "%targetDir%" &&^
start "" JeekNoteExplorer.exe ||^
pause

endlocal
