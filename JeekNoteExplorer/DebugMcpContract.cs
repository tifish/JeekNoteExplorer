using System.Text.Json.Nodes;

namespace JeekNoteExplorer;

/// <summary>
/// Tool schemas of the Debug MCP surface. Every tool is registered in two places: the
/// handler on the host (JeekTools built-ins plus <see cref="McpServers"/> additions)
/// and its schema here — a tool missing from this list is invisible to clients.
/// </summary>
public static class DebugMcpContract
{
    public const string PathHelp =
        "Paths start from a root: MainForm (the main window), SettingsWindow (when open), Settings (the merged app settings), " +
        "or RootFolder (the note tree root). Segments: '.Member' reads a property or field " +
        "(non-public included), '[0]' indexes a list, '[\"key\"]' indexes a dictionary, and " +
        "'#Name' finds a named control below the current control. " +
        "Examples: RootFolder.SubFolders[0].Name, MainForm.#filterTextBox.Text";

    public static JsonArray BuildToolList() => new(
        Tool("describe", "Overview of the running app: instance, windows, roots, path syntax, and log file. Start here.", new()),
        Tool("get_value", "Read a value from the app's object graph. " + PathHelp,
            new() { ["path"] = Prop("string", "Object path to read."), ["depth"] = Prop("integer", "Nested expansion depth, 0-5 (default 1).") }, ["path"]),
        Tool("set_value", "Write a property, field, or list element on the UI thread. " + PathHelp,
            new() { ["path"] = Prop("string", "Object path to write."), ["value"] = new JsonObject { ["description"] = "New JSON value; {$path: ...} passes a live object." } }, ["path", "value"]),
        Tool("invoke", "Call a method on the UI thread. " + PathHelp,
            new() { ["path"] = Prop("string", "Object path ending with a method."), ["args"] = new JsonObject { ["type"] = "array", ["description"] = "JSON arguments." }, ["depth"] = Prop("integer", "Return expansion depth, 0-5 (default 1).") }, ["path"]),
        Tool("list_members", "List properties, fields, and methods at a path. " + PathHelp,
            new() { ["path"] = Prop("string", "Object path to inspect.") }, ["path"]),
        Tool("control_tree", "Dump the Avalonia control tree below a control.",
            new() { ["path"] = Prop("string", "Starting Control path (default MainForm)."), ["max_depth"] = Prop("integer", "Maximum depth (default 12).") }),
        Tool("get_tree_state", "Read the current note tree state: selected item, expanded folders, scroll viewport, and visible rows.", new()),
        Tool("select_note", "Select a note or folder by path relative to NoteFolder (or empty string to clear selection).",
            new()
            {
                ["path"] = Prop("string", "Relative path under NoteFolder, or empty string to clear selection."),
                ["expand_ancestors"] = Prop("boolean", "Expand ancestor folders so the item is visible (default true)."),
            }, ["path"]),
        Tool("exit_app", "Request graceful application shutdown to test close/exit persistence.", new()),
        Tool("probe_file_drop", "Test file, folder and note/asset copy and cut, including conflicts and shared assets, with temporary files.", new()),
        Tool("probe_updates", "Check release metadata and optionally verify the package in a temporary directory without installing.",
            new()
            {
                ["source"] = Prop("string", "CNB or GitHub. Omit to use both sources with automatic fallback."),
                ["download"] = Prop("boolean", "Download, verify and extract the package (default false)."),
            }),
        Tool("get_input_state", "Inspect focus, search filter, IME composition/preedit state, and Win32 IMM32 context on the main window.", new()),
        Tool("dispatch_input", "Drive focus, Win32 IME open state, IME composition/commit, text input, or key events on the main window for testing.",
            new()
            {
                ["action"] = Prop("string", "One of: focus_tree, focus_filter, focus_window (activates main window and focuses the non-filter host), clear_focus, set_ime_open, ime_composition, text_input, key_down."),
                ["value"] = Prop("boolean", "Boolean value for set_ime_open."),
                ["preedit"] = Prop("string", "Preedit composition string for ime_composition (null to clear)."),
                ["commit"] = Prop("string", "Committed text to raise via TextInputEvent after preedit (optional)."),
                ["cursorPos"] = Prop("integer", "Optional preedit cursor index."),
                ["text"] = Prop("string", "Text for text_input."),
                ["key"] = Prop("string", "Avalonia Key enum name for key_down."),
                ["modifiers"] = Prop("string", "Comma-separated KeyModifiers names for key_down."),
            }, ["action"]),
        Tool("screenshot", "Render the open settings dialog or main window to PNG.", new()),
        Tool("read_logs", "Read the current app log tail.",
            new() { ["lines"] = Prop("integer", "Lines, 1-2000 (default 200)."), ["filter"] = Prop("string", "Case-insensitive filter.") }));

    private static JsonObject Tool(string name, string description, JsonObject properties, string[]? required = null)
    {
        var schema = new JsonObject { ["type"] = "object", ["properties"] = properties };
        if (required is { Length: > 0 })
            schema["required"] = new JsonArray(required.Select(JsonNode (r) => r).ToArray());
        return new JsonObject { ["name"] = name, ["description"] = description, ["inputSchema"] = schema };
    }

    private static JsonObject Prop(string type, string description) =>
        new() { ["type"] = type, ["description"] = description };
}
