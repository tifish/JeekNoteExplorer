# JeekNoteExplorer

English | [简体中文](README.zh.md)

A fast, keyboard-first **Windows note explorer**: watches your notes folder, displays notes in a filterable tree with Chinese Pinyin support, wakes from the system tray on a global hotkey (default ``Alt+` ``), and handles companion `.assets` folders automatically on copy, move, and rename.

**Download**: [Windows Installer (install.cmd)](https://github.com/tifish/JeekNoteExplorer/releases/download/latest/install.cmd) | [Windows Portable (zip)](https://github.com/tifish/JeekNoteExplorer/releases/download/latest/JeekNoteExplorer-win-x64.zip)

## Key Features

### Instant Tree Filtering & Keyboard Navigation
- **Summon from Anywhere**: Lives in the system tray and pops up on a customizable global hotkey (default ``Alt+` ``); press `Esc` to clear the filter or hide.
- **Name & Pinyin Filtering**: Type to filter across the whole tree by filename or Chinese Pinyin initials; clear **Filter all** to scope search to siblings of the current item.
- **Full Keyboard Control**: Navigate with arrow keys and Page Up/Down, `Enter` to open files or enter folders, `Ctrl+N` for new note, `F7` for new folder, `F2` to rename, `Delete` to recycle, `Ctrl+C/X/V` for clipboard operations, and `F5` / `Ctrl+R` to rescan.

### Smart Markdown Asset Handling & Templates
- **Companion Asset Folders**: Copying a note automatically includes its sibling `<basename>.assets` folder; cutting moves both when owned exclusively (or moves the note and copies shared assets if another file shares the basename). Renaming a Markdown file updates its matching asset folder and internal references.
- **Clean Tree View**: Skips dot-prefixed entries and companion `.assets` / `_files` folders, and shows directory links without traversing their targets.
- **New-File Templates**: Seed newly created notes from customizable files in `NewFiles/` (e.g. `.md`, `.txt`).

### Portable Native AOT, Dual-Mirror Updates & Native MCP
- **Zero Runtime Setup**: Compiled with Avalonia + Native AOT — no .NET installation required, with default, portable (`Config/` next to the executable), and custom config folder modes.
- **Auto-Update**: Checks and stages updates from dual mirrors (Tencent CNB / GitHub) with SHA-256 verification and silent self-replacement.
- **Built-in MCP Interface**: Ships with `JeekNoteExplorerMcp.exe` (`--surface product`) over Windows named pipes exposing `get_status`, `show_window`, and `search_notes`.

## Development & License

Requires the .NET 10 SDK, Visual Studio Desktop development with C++ workload, and a Windows SDK.

```cmd
git clone --recurse-submodules https://github.com/tifish/JeekNoteExplorer.git
cd JeekNoteExplorer
Run.cmd Debug
Publish.cmd
```

License: [Apache-2.0](LICENSE)
