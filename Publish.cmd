@echo off
setlocal
call "%~dp0Build.cmd" Release
if errorlevel 1 exit /b 1
tar.exe -a -cf "%~dp0artifacts\JeekNoteExplorer-win-x64.zip" -C "%~dp0artifacts\publish" JeekNoteExplorer.exe JeekNoteExplorerMcp.exe av_libglesv2.dll libHarfBuzzSharp.dll libSkiaSharp.dll NewFiles Data
exit /b %errorlevel%
