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
        Tool("probe_file_drop", "Test file, folder and note/asset copy and cut, including conflicts and shared assets, with temporary files.", new()),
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
