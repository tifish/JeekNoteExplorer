using System.Text.Json.Nodes;

namespace JeekNoteExplorer;

internal static class ProductMcpContract
{
    public static JsonArray BuildToolList() => new(
        Tool("get_status", "Read window visibility and whether a notes folder is configured."),
        Tool("show_window", "Bring the notes window to the foreground."),
        Tool("search_notes", "Search note names and pinyin initials. Returns up to 100 relative paths.",
            new JsonObject { ["query"] = new JsonObject { ["type"] = "string" } }));

    private static JsonObject Tool(string name, string description, JsonObject? properties = null) =>
        new()
        {
            ["name"] = name, ["description"] = description,
            ["inputSchema"] = new JsonObject
            {
                ["type"] = "object", ["properties"] = properties ?? new JsonObject(),
                ["additionalProperties"] = false,
            },
        };
}
