using JeekNoteExplorer;
using JeekTools.Mcp;

// Pin both surfaces to this folder. Never fall back to another installation.
var surface = "product";
var launch = false;
for (int i = 0; i < args.Length; i++)
{
    var value = i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal) ? args[i + 1] : null;
    switch (args[i])
    {
        case "--surface" when value is not null:
            surface = value.ToLowerInvariant();
            i++;
            break;
        case "--launch":
            launch = true;
            break;
        case "--no-launch":
            launch = false;
            break;
        default:
            Console.Error.WriteLine($"Unknown option or missing value: {args[i]}");
            return 2;
    }
}
if (surface is not ("debug" or "product"))
{
    Console.Error.WriteLine($"Unknown surface '{surface}'; expected 'debug' or 'product'.");
    return 2;
}
var debug = surface == "debug";
await McpStdioAdapter.RunAsync(new McpAdapterOptions(
    new("JeekNoteExplorer", "Jeek Note", "jeek-note-explorer-" + surface),
    debug ? DebugMcpContract.BuildToolList : ProductMcpContract.BuildToolList,
    [McpPipeNames.For(surface)], launch,
    Path.Combine(AppContext.BaseDirectory, "JeekNoteExplorer.exe")));
return 0;
