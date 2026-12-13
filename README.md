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

Run in PowerShell:

```powershell
irm https://raw.githubusercontent.com/tifish/JeekNoteExplorer/main/install.ps1 | iex
```

The installer verifies the latest Windows x64 ZIP against its SHA-256 manifest,
installs under `%LOCALAPPDATA%\Programs\JeekNoteExplorer`, creates a Start
Menu shortcut and starts the app. Native AOT releases include the runtime.
Quit from the tray before removing the folder and shortcut.

## Using Jeek Note

- Choose a notes folder and record a global shortcut in Settings (`Ctrl+Alt+S`).
- Type in the list to filter by name or Chinese pinyin initials. Clear **Filter all**
  to search siblings of the item selected before filtering.
- Use arrows and Page Up/Down to navigate. Enter opens a file or enters a folder.
  Escape clears the filter, then hides the window. Closing also hides it.
- Use `Ctrl+N` for a file, `F7` for a folder, `F2` to rename, and Delete to recycle.
  Enter confirms inline edits. Escape cancels. Markdown renames update matching
  asset directories and references.
- Use `Ctrl+C/X/V` for file operations, the context menu to locate an item in Explorer,
  and `F5` or `Ctrl+R` to rescan.

Machine settings stay under `%LOCALAPPDATA%\JeekNoteExplorer\Config`.
Roaming preferences live under `%APPDATA%\JeekNoteExplorer\Config`, the
executable's `Config` folder, or a custom base directory's `Config` folder.
External changes reload after ten quiet seconds.

## Build

Clone with submodules. Install the .NET 10 SDK, the Visual Studio Desktop
development with C++ workload and a Windows SDK.

```cmd
git clone --recurse-submodules https://github.com/tifish/JeekNoteExplorer.git
cd JeekNoteExplorer
Build.cmd Debug
Run.cmd Debug
Build.cmd Release
Publish.cmd
```

Debug builds use JIT in `Bin`. Release publishes the Avalonia application and
stdio adapter as native executables in `artifacts/publish`. `Publish.cmd` writes
`artifacts/JeekNoteExplorer-win-x64.zip`. The build script adds the Visual Studio
Installer folder to PATH for Native AOT tool discovery.

With a Debug instance running, execute `.\Test-Smoke.ps1` in PowerShell to check
file watching, filtering, rename and clipboard operations against temporary notes.

## MCP

Run the adapter beside the executable. Both surfaces use folder-specific named pipes.

- `JeekNoteExplorerMcp.exe --surface product` exposes `get_status`, `show_window`
  and `search_notes` with an optional `query`. Results contain up to 100 relative
  paths. Add `--launch` to start the application on demand.
- `Bin\JeekNoteExplorerMcp.exe --surface debug` requires the Debug application.
  It provides object inspection, invocation, the Avalonia visual tree, PNG
  screenshots and log access. Reserve this surface for local development.

## Updates

CI publishes the main branch commit count as the assembly major version and
uploads the package before `latest.json` on the fixed GitHub `latest` release.
An optional `CNB_TOKEN` enables mirroring to `tifish-dev/JeekNoteExplorer`.

Settings offers manual, startup and periodic checks. Official releases verify
and stage updates before asking to restart. Choosing Later retains the package.
The staged executable replaces the old files and restarts the app. Development
builds use version zero and skip updates.
