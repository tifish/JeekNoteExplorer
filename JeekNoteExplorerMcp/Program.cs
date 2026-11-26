using System.Diagnostics;
using System.IO.Pipes;
using System.Text;
using System.Text.Json.Nodes;
using JeekNoteExplorer;

// JeekNoteExplorer MCP stdio adapter.
//
// An agent launches this executable as an ordinary stdio MCP server; it forwards JSON-RPC
// to the running app over a named pipe. Nothing here knows about ports, so the client
// config never goes stale:
//
//   { "command": "D:\\...\\Bin\\JeekNoteExplorerMcp.exe", "args": ["--surface", "debug"] }
//
// The adapter lives beside the app, so it derives the same instance id from its own folder
// and talks to the instance it shipped with — parallel Debug worktrees stay separate.

AdapterOptions options;
try
{
    options = AdapterOptions.Parse(args);
}
catch (ArgumentException ex)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

using var stdin = new StreamReader(Console.OpenStandardInput(), AdapterText.Utf8);
await using var stdout = new StreamWriter(Console.OpenStandardOutput(), AdapterText.Utf8) { AutoFlush = true };

using var connection = new PipeConnection(options);

while (await stdin.ReadLineAsync().ConfigureAwait(false) is { } line)
{
    if (string.IsNullOrWhiteSpace(line))
        continue;

    JsonNode? message;
    try
    {
        message = JsonNode.Parse(line);
    }
    catch (Exception ex)
    {
        await stdout.WriteLineAsync(
            AdapterText.RpcError(null, -32700, $"Parse error: {ex.Message}").ToJsonString()).ConfigureAwait(false);
        continue;
    }

    JsonNode? response;
    if (message is JsonArray { Count: > 0 } batch)
    {
        var replies = new JsonArray();
        foreach (var item in batch)
            if (await HandleAsync(item).ConfigureAwait(false) is { } reply)
                replies.Add(reply);
        response = replies.Count > 0 ? replies : null;
    }
    else
    {
        response = await HandleAsync(message).ConfigureAwait(false);
    }
    if (response != null)
        await stdout.WriteLineAsync(response.ToJsonString()).ConfigureAwait(false);
}

return 0;

async Task<JsonNode?> HandleAsync(JsonNode? message)
{
    if (message is not JsonObject request || request["method"] is not JsonValue methodValue
        || !methodValue.TryGetValue<string>(out var method))
        return AdapterText.RpcError(null, -32600, "Invalid request");
    var id = request["id"]?.DeepClone();
    var mayLaunch = options.AutoLaunch && method == "tools/call";
    try
    {
        var response = await connection.SendAsync(request, id != null, mayLaunch).ConfigureAwait(false);
        return response == null ? null : JsonNode.Parse(response);
    }
    catch (Exception ex)
    {
        if (id == null)
            return null;
        if (ex is DeliveryException)
            return AdapterText.RpcError(id, -32603, ex.Message);
        return OfflineResponse(method, id, request["params"] as JsonObject, ex.Message);
    }
}

// The app is unreachable. Keep the session usable instead of failing the handshake: the
// client stays connected, and only real tool calls report why nothing happened.
JsonNode OfflineResponse(string? method, JsonNode? id, JsonObject? parameters, string reason) => method switch
{
    "initialize" => AdapterText.RpcResult(id, new JsonObject
    {
        ["protocolVersion"] = parameters?["protocolVersion"]?.ToString() switch
        {
            "2024-11-05" => "2024-11-05",
            "2025-03-26" => "2025-03-26",
            _ => "2025-06-18",
        },
        ["capabilities"] = new JsonObject { ["tools"] = new JsonObject() },
        ["serverInfo"] = new JsonObject
        {
            ["name"] = "jeek-note-explorer-debug",
            ["title"] = "JeekNoteExplorer",
            ["version"] = "1",
        },
    }),
    "ping" => AdapterText.RpcResult(id, new JsonObject()),
    "tools/list" => AdapterText.RpcResult(id, new JsonObject { ["tools"] = DebugMcpContract.BuildToolList() }),
    "tools/call" => AdapterText.RpcResult(id, new JsonObject
    {
        ["content"] = new JsonArray(new JsonObject
        {
            ["type"] = "text",
            ["text"] = $"JeekNoteExplorer is not reachable on \\\\.\\pipe\\{options.PipeName}. "
                       + $"Start the app (a Debug build) and retry. Details: {reason}",
        }),
        ["isError"] = true,
    }),
    _ => AdapterText.RpcError(id, -32601, $"Method not available while JeekNoteExplorer is closed: {method}"),
};

/// <summary>JSON-RPC helpers and the encoding shared by both ends of the adapter.</summary>
internal static class AdapterText
{
    internal static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    internal static JsonObject RpcResult(JsonNode? id, JsonNode result) =>
        new() { ["jsonrpc"] = "2.0", ["id"] = id, ["result"] = result };

    internal static JsonObject RpcError(JsonNode? id, int code, string message) =>
        new() { ["jsonrpc"] = "2.0", ["id"] = id, ["error"] = new JsonObject { ["code"] = code, ["message"] = message } };
}

/// <summary>Command line of the adapter.</summary>
internal sealed record AdapterOptions(string PipeName, bool AutoLaunch, string AppPath)
{
    public static AdapterOptions Parse(string[] args)
    {
        string? pipe = null;
        string? instance = null;
        string? appPath = null;
        var launch = false;

        for (var i = 0; i < args.Length; i++)
        {
            var value = i + 1 < args.Length && !args[i + 1].StartsWith("--") ? args[i + 1] : null;
            switch (args[i])
            {
                case "--surface" when value is not null:
                    // Only the debug surface exists; the argument is accepted for
                    // config compatibility with the AGENTS.md convention.
                    if (!value.Equals("debug", StringComparison.OrdinalIgnoreCase))
                        throw new ArgumentException($"Unknown surface '{value}'; only 'debug' is available.");

                    i++;
                    break;
                case "--pipe" when value is not null:
                    pipe = value;
                    i++;
                    break;
                case "--instance" when value is not null:
                    instance = value;
                    i++;
                    break;
                case "--app" when value is not null:
                    appPath = value;
                    i++;
                    break;
                case "--launch":
                    launch = true;
                    break;
                case "--no-launch":
                    launch = false;
                    break;
                default:
                    throw new ArgumentException($"Unknown option or missing value: {args[i]}");
            }
        }

        var baseDirectory = AppContext.BaseDirectory;
        appPath ??= Path.Combine(baseDirectory, "JeekNoteExplorer.exe");
        pipe ??= McpPipeNames.Debug(instance ?? McpPipeNames.InstanceId(baseDirectory));

        return new AdapterOptions(pipe, launch, appPath);
    }
}

internal sealed class DeliveryException(Exception inner) : IOException(
    "The connection failed after dispatch began. The result is unknown. Check app state before retrying.", inner);

/// <summary>Lazily connected, self-healing named pipe client.</summary>
internal sealed class PipeConnection(AdapterOptions options) : IDisposable
{
    private NamedPipeClientStream? _pipe;
    private StreamReader? _reader;
    private StreamWriter? _writer;

    /// <summary>
    /// Forwards one message and returns the matching response line, or null when the
    /// message was a notification. Once writing begins, a lost reply cannot safely be replayed.
    /// </summary>
    public async Task<string?> SendAsync(JsonNode message, bool expectsResponse, bool mayLaunch)
    {
        var (reader, writer) = await ConnectAsync(mayLaunch).ConfigureAwait(false);
        try
        {
            await writer.WriteLineAsync(message.ToJsonString()).ConfigureAwait(false);
            if (!expectsResponse)
                return null;
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(90));
            while (await reader.ReadLineAsync(timeout.Token).ConfigureAwait(false) is { } line)
            {
                if (JsonNode.Parse(line) is JsonObject reply && JsonNode.DeepEquals(reply["id"], message["id"]))
                    return line;
            }
            throw new EndOfStreamException();
        }
        catch (Exception ex)
        {
            Reset();
            throw new DeliveryException(ex);
        }
    }

    private async Task<(StreamReader Reader, StreamWriter Writer)> ConnectAsync(bool mayLaunch)
    {
        if (_reader is { } reader && _writer is { } writer && _pipe?.IsConnected == true)
            return (reader, writer);

        Reset();

        try
        {
            await OpenAsync(500).ConfigureAwait(false);
        }
        catch (Exception) when (mayLaunch)
        {
            LaunchApp();
            // The GUI has to start and register the pipe.
            await OpenAsync(30000).ConfigureAwait(false);
        }

        return (_reader!, _writer!);
    }

    private async Task OpenAsync(int timeoutMilliseconds)
    {
        var pipe = new NamedPipeClientStream(
            ".", options.PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        try
        {
            await pipe.ConnectAsync(timeoutMilliseconds).ConfigureAwait(false);
        }
        catch (Exception)
        {
            await pipe.DisposeAsync().ConfigureAwait(false);
            throw;
        }

        _pipe = pipe;
        _reader = new StreamReader(pipe, AdapterText.Utf8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
        _writer = new StreamWriter(pipe, AdapterText.Utf8, leaveOpen: true) { AutoFlush = true };
    }

    private void LaunchApp()
    {
        if (!File.Exists(options.AppPath))
            throw new FileNotFoundException("JeekNoteExplorer executable not found.", options.AppPath);

        Process.Start(new ProcessStartInfo
        {
            FileName = options.AppPath,
            WorkingDirectory = Path.GetDirectoryName(options.AppPath) ?? Environment.CurrentDirectory,
            UseShellExecute = true,
        });
    }

    private void Reset()
    {
        try { _reader?.Dispose(); } catch { /* torn down */ }
        try { _writer?.Dispose(); } catch { /* torn down */ }
        try { _pipe?.Dispose(); } catch { /* torn down */ }
        _reader = null;
        _writer = null;
        _pipe = null;
    }

    public void Dispose() => Reset();
}
