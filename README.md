# JeekNoteExplorer

A fast note explorer for Windows. It watches a notes folder, shows every file in a
filterable tree, and pops up from the tray with a global hotkey (default ``Alt+` ``).

## Features

- Global wake-up hotkey, tray icon, type-to-filter tree with pinyin support.
- Create / rename / delete / copy / cut / paste notes right in the tree.
- New-file templates: files in `NewFiles` (e.g. `.md`) seed newly created notes.
- Portable mode: keep settings in a `Config` folder next to the executable,
  switchable from the Settings dialog (default / portable / custom folder).

## Install

Run in PowerShell:

```powershell
irm https://raw.githubusercontent.com/tifish/JeekNoteExplorer/main/install.ps1 | iex
```

Mirror for mainland China:

```powershell
irm https://ghfast.top/https://raw.githubusercontent.com/tifish/JeekNoteExplorer/main/install.ps1 | iex
```

The installer downloads the latest release, installs to
`%LOCALAPPDATA%\Programs\JeekNoteExplorer`, creates a Start Menu shortcut, and
starts the app. It writes no registry keys; to uninstall, quit the app and delete
the install folder and the shortcut. If the .NET 10 Desktop runtime is missing,
the bundled `Setup.cmd` installs it automatically.

## Build

```
Build.cmd [Debug|Release]   # build into Bin
Run.cmd [Debug|Release]     # build and launch
Publish.cmd                 # release build and copy to the publish directory
```

Requires the .NET 10 SDK. Clone with submodules:

```
git clone --recurse-submodules https://github.com/tifish/JeekNoteExplorer.git
```
