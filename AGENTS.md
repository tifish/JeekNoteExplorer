# AGENTS.md

- JeekNoteExplorer is a lightweight Windows note explorer.

## Build and Release

- Use .NET 10 and Visual Studio C++ x64 build tools with a Windows SDK. Run `Run.cmd Debug` for the JIT build in `Bin`.
- Run `Publish.cmd` for both Native AOT executables and the install archive in `artifacts`. Keep tracked note templates in `Bin/NewFiles`.
- Keep Avalonia bindings compiled, serialize settings through `SettingsJson`, and compile object graph registration only under `#if DEBUG`.

## MCP

- Connect via `bin\JeekNoteExplorerMcp.exe --surface debug` for Debug verification.
- The product contract exposes `get_status`, `show_window`, and `search_notes` (relative names only).
- Debug object roots: `MainForm` or `MainWindow`, `SettingsWindow` when open, `Settings`, and `RootFolder`. `screenshot` captures the open settings dialog or main window.
- Use a temporary notes directory for file operation tests and restart without saving test settings.
