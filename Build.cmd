@echo off
setlocal
if /i "%~1"=="Release" goto release
if not "%~1"=="" if /i not "%~1"=="Debug" exit /b 2
dotnet build "%~dp0JeekNoteExplorer\JeekNoteExplorer.csproj" -c Debug
exit /b %errorlevel%
:release
set "PATH=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer;%PATH%"
dotnet publish "%~dp0JeekNoteExplorer\JeekNoteExplorer.csproj" -c Release
exit /b %errorlevel%
