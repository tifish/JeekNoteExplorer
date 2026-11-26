@echo off
setlocal
set "JNE_RUNTIME_SCRIPT=%~dp0dotnet-install.ps1"
echo Installing .NET 10 Desktop Runtime...
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; $root=if($env:ProgramW6432){$env:ProgramW6432}else{$env:ProgramFiles}; $quote=[char]34; $script=$quote+$env:JNE_RUNTIME_SCRIPT+$quote; $dir=$quote+(Join-Path $root 'dotnet')+$quote; $p=Start-Process powershell.exe -Verb RunAs -Wait -PassThru -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-File',$script,'-Channel','10.0','-Runtime','windowsdesktop','-Architecture','x64','-InstallDir',$dir; exit $p.ExitCode"
if errorlevel 1 exit /b 1

start "" "%~dp0JeekNoteExplorer.exe"
