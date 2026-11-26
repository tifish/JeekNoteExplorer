# JeekNoteExplorer

A fast note explorer for x64 Windows. It watches a notes folder, shows notes in a
filterable tree, and pops up from the tray with a global hotkey (default ``Alt+` ``).

## Features

- Global wake-up hotkey, tray icon, type-to-filter tree with pinyin support.
- Create / rename / delete / copy / cut / paste notes right in the tree.
- Copying a note includes its sibling `<basename>.assets` folder. Cutting moves both
  when the note owns the assets. If another file has the same basename, pasting in
  JeekNoteExplorer moves the note and copies the shared assets. Explorer receives a
  copy of both in that case. Pasting in the tree requires both destination names to be free.
- The tree skips dot-prefixed names, companion folders ending in `.assets` or `_files`,
  and displays directory links without traversing their targets.
- New-file templates: files in `NewFiles` (e.g. `.md`) seed newly created notes.
- Portable mode: keep settings in a `Config` folder next to the executable,
  switchable from the Settings dialog (default / portable / custom folder).

## Install

The installer requires a published GitHub release with an asset named
`JeekNoteExplorer.zip`. Until that asset is available, follow the build instructions
below and run `Run.cmd`.

To install a published release, run in PowerShell:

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
Publish.cmd                 # release build into the folder in PublishDirectory.txt
```

Requires the .NET 10 SDK. Clone with submodules:

```
git clone --recurse-submodules https://github.com/tifish/JeekNoteExplorer.git
```

With a Debug instance running, execute `.\Test-Smoke.ps1` in PowerShell to check
file watching, filtering, rename and clipboard operations against temporary notes.
