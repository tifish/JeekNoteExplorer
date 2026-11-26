using System.Drawing.Imaging;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using JeekTools;
using Microsoft.Extensions.Logging;
using ZLogger;

namespace JeekNoteExplorer;

/// <summary>
/// App-specific configuration over the generic <see cref="McpHost"/> in JeekTools:
/// object-graph roots (MainForm/Settings/RootFolder), '#Name' control lookup, and the
/// WinForms tools (control_tree, screenshot). Compiled into all configurations so Debug
/// and Release behave identically, but the listener only starts in Debug builds. Agents
/// reach it through <c>Bin\JeekNoteExplorerMcp.exe --surface debug</c>, which forwards
/// stdio to this instance's named pipe.
/// </summary>
static class DebugMcpServer
{
    private static readonly ILogger Log = LogManager.CreateLogger(nameof(DebugMcpServer));

    // Runtime gate instead of #if DEBUG around the whole file: the code compiles in
    // every configuration, only Debug builds actually listen.
    private static readonly bool ListeningEnabled =
#if DEBUG
        true;
#else
        false;
#endif

    private static readonly string PipeName = McpPipeNames.Debug(
        ListeningEnabled ? McpPipeNames.InstanceId(AppContext.BaseDirectory) : null);

    private static readonly string DiscoveryPath =
        Path.Combine(AppContext.BaseDirectory, "debug-mcp.json");

    private static readonly ObjectGraph Graph = new(new ObjectGraphOptions
    {
        ResolveRoot = ResolveRoot,
        RootNamesHelp = "MainForm, Settings, RootFolder",
        FindNamedChild = (target, name) => target is Control control
            ? control.Controls.Find(name, searchAllChildren: true).FirstOrDefault()
            : throw new InvalidOperationException(
                $"'#{name}' requires a Control; {target.GetType().Name} is not one."),
    });

    private static readonly McpHost Host = CreateHost();

    public static void Start()
    {
        Host.Start();

        if (Host.PipeName.Length == 0)
            return;
        Log.ZLogInformation($@"Debug MCP listening on \\.\pipe\{Host.PipeName}");
        WriteDiscovery();
    }

    public static void Stop()
    {
        Host.Stop();
        DeleteOwnedDiscovery();
    }

    private static McpHost CreateHost()
    {
        var host = new McpHost(new McpHostOptions
        {
            ServerName = "jeek-note-explorer-debug",
            ServerTitle = "JeekNoteExplorer Debug Server",
            Graph = Graph,
            GetVersion = () => Application.ProductVersion,
            Enabled = ListeningEnabled,
            PipeName = PipeName,
            DefaultPort = 0,
            UiInvoker = OnUiAsync,
            Describe = BuildDescribeText,
            ToolListProvider = DebugMcpContract.BuildToolList,
        });

        host.AddTool("control_tree", ControlTreeAsync);
        host.AddTool("probe_file_drop", async _ => McpHost.ToolText((string)(await OnUiAsync(ProbeFileDrop))!));
        host.AddTool("screenshot", _ => ScreenshotAsync());
        return host;
    }

    private static object ResolveRoot(string name) => name switch
    {
        "MainForm" => MainForm.Instance
                      ?? throw new InvalidOperationException("MainForm is not created yet."),
        "Settings" => Settings,
        "RootFolder" => RootFolder.Root,
        _ => throw new InvalidOperationException(
            $"Unknown root '{name}'. Available roots: MainForm, Settings, RootFolder."),
    };

    private static async Task<object?> OnUiAsync(Func<object?> func)
    {
        var form = MainForm.Instance;
        if (form == null || !form.IsHandleCreated)
            throw new InvalidOperationException("MainForm is not created yet.");

        var completion = new TaskCompletionSource<object?>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var cancellation = timeout.Token;
        form.BeginInvoke(() =>
        {
            if (cancellation.IsCancellationRequested)
                return;
            try
            {
                completion.SetResult(func());
            }
            catch (Exception ex)
            {
                completion.SetException(ex);
            }
        });
        try
        {
            return await completion.Task.WaitAsync(cancellation).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            throw new TimeoutException("Timed out waiting for the UI thread.");
        }
    }

    private static string BuildDescribeText()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"JeekNoteExplorer debug MCP server (version {Application.ProductVersion}).");
        sb.AppendLine($"ProcessId: {Environment.ProcessId}");
        sb.AppendLine($"ExecutableDirectory: {AppContext.BaseDirectory}");
        sb.AppendLine($@"Pipe: \\.\pipe\{Host.PipeName}");
        sb.AppendLine($"Log file: {LogManager.CurrentRollingLogFile}");
        sb.AppendLine($"NoteFolder: {Settings.NoteFolder}");
        sb.AppendLine($"RoamingSettingsPath: {AppSettings.RoamingSettingsPath}");
        sb.AppendLine();
        sb.AppendLine("Roots for object paths:");
        sb.AppendLine("- MainForm: the main window (tree, filter box, tray icon)");
        sb.AppendLine("- Settings: the merged AppSettings singleton");
        sb.AppendLine("- RootFolder: the note tree root Folder");
        sb.AppendLine();
        sb.AppendLine(DebugMcpContract.PathHelp);
        sb.AppendLine();

        sb.AppendLine($"Open forms ({Application.OpenForms.Count}):");
        foreach (Form form in Application.OpenForms)
        {
            sb.AppendLine(
                $"- {form.GetType().Name} \"{form.Text}\" Visible={form.Visible} " +
                $"State={form.WindowState} ClientSize={form.ClientSize.Width}x{form.ClientSize.Height}");
        }

        return sb.ToString();
    }

    #region WinForms tools

    private const int MaxControlNodes = 2000;

    private static async Task<JsonObject> ControlTreeAsync(JsonObject args)
    {
        var path = args["path"]?.GetValue<string>() ?? "MainForm";
        var maxDepth = Math.Max(1, args["max_depth"]?.GetValue<int>() ?? 12);

        var text = await OnUiAsync(() =>
        {
            if (Graph.Resolve(path) is not Control root)
                throw new InvalidOperationException($"'{path}' is not a Control.");

            var sb = new StringBuilder();
            var count = 0;
            AppendControl(sb, root, 0, maxDepth, ref count);
            if (count >= MaxControlNodes)
                sb.AppendLine($"… truncated at {MaxControlNodes} nodes.");
            return sb.ToString();
        });

        return McpHost.ToolText((string)text!);
    }

    private static void AppendControl(
        StringBuilder sb, Control control, int depth, int maxDepth, ref int count)
    {
        if (count >= MaxControlNodes)
            return;
        count++;

        sb.Append(' ', depth * 2).Append(control.GetType().Name);
        if (!string.IsNullOrEmpty(control.Name))
            sb.Append(" #").Append(control.Name);
        var bounds = control.Bounds;
        sb.Append($" [{bounds.X},{bounds.Y} {bounds.Width}x{bounds.Height}]");
        if (!control.Visible)
            sb.Append(" HIDDEN");
        if (!control.Enabled)
            sb.Append(" DISABLED");
        if (control.Focused)
            sb.Append(" FOCUSED");

        switch (control)
        {
            case TreeView treeView:
                sb.Append($" Nodes={treeView.GetNodeCount(includeSubTrees: true)}")
                    .Append($" Selected=\"{treeView.SelectedNode?.Text ?? ""}\"");
                break;
            default:
                if (control.Text.Length > 0)
                    sb.Append($" Text=\"{ObjectGraph.Truncate(control.Text, 80)}\"");
                break;
        }

        sb.AppendLine();

        if (depth >= maxDepth)
        {
            if (control.Controls.Count > 0)
                sb.Append(' ', (depth + 1) * 2).AppendLine("…");
            return;
        }

        foreach (Control child in control.Controls)
            AppendControl(sb, child, depth + 1, maxDepth, ref count);
    }

    private static string ProbeFileDrop()
    {
        var root = Directory.CreateTempSubdirectory("JeekNoteExplorer-");
        try
        {
            var dest = root.CreateSubdirectory("destination").FullName;
            var source = root.CreateSubdirectory("folder").FullName;
            var note = Path.Combine(source, "note.txt");
            File.WriteAllText(note, "probe");
            var data = new DataObject(DataFormats.FileDrop, new[] { source });
            ShellFile.Paste(data, dest);
            var copied = Path.Combine(dest, "folder", "note.txt");
            if (!File.Exists(note) || File.ReadAllText(copied) != "probe")
                throw new IOException("Directory copy failed.");

            data = new DataObject(DataFormats.FileDrop, new[] { copied });
            using var move = new MemoryStream(BitConverter.GetBytes((int)DragDropEffects.Move));
            data.SetData("Preferred DropEffect", move);
            ShellFile.Paste(data, dest);
            if (File.Exists(copied) || File.ReadAllText(Path.Combine(dest, "note.txt")) != "probe")
                throw new IOException("File move failed.");

            ProbeNotePaste(root, root.CreateSubdirectory("note-target").FullName);
            var crossVolume = !string.Equals(Path.GetPathRoot(root.FullName), Path.GetPathRoot(AppContext.BaseDirectory),
                StringComparison.OrdinalIgnoreCase);
            if (crossVolume)
            {
                var target = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, $".paste-test-{Guid.NewGuid():N}"));
                try { ProbeNotePaste(root, target.FullName); }
                finally { target.Delete(recursive: true); }
            }
            return $"File, folder and note/asset paste checks passed. Cross-volume tested: {crossVolume}.";
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    private static void ProbeNotePaste(DirectoryInfo root, string target)
    {
        var source = root.CreateSubdirectory(Guid.NewGuid().ToString("N"));
        var note = new Document { Name = "example.md", FullPath = Path.Combine(source.FullName, "example.md") };
        var targetNote = Path.Combine(target, note.Name);
        var targetAssets = Path.ChangeExtension(targetNote, ".assets");
        var text = "![image](example.assets/nested/image.png)";
        File.WriteAllText(note.FullPath, text);
        Directory.CreateDirectory(Path.Combine(note.AssetsPath, "nested"));
        var image = Path.Combine("nested", "image.png");
        File.WriteAllBytes(Path.Combine(note.AssetsPath, image), [1, 2, 3]);

        void Paste(bool cut, bool expectFailure = false)
        {
            string? error = null;
            ShellFile.Paste(note.CreateFileDrop(cut), target, message => error = message);
            if ((error != null) != expectFailure)
                throw new IOException(error ?? "Expected the paste to fail.");
        }
        void CheckTarget()
        {
            if (File.ReadAllText(targetNote) != text || !File.ReadAllBytes(Path.Combine(targetAssets, image)).SequenceEqual(new byte[] { 1, 2, 3 }))
                throw new IOException("Pasted note or attachment changed.");
        }

        Directory.CreateDirectory(targetAssets);
        Paste(cut: true, expectFailure: true);
        if (File.Exists(targetNote) || !File.Exists(note.FullPath) || !Directory.Exists(note.AssetsPath))
            throw new IOException("An assets collision changed the source or created a partial note.");
        Directory.Delete(targetAssets);
        File.WriteAllText(targetNote, "existing note");
        Paste(cut: false, expectFailure: true);
        if (File.ReadAllText(targetNote) != "existing note" || Directory.Exists(targetAssets))
            throw new IOException("A note collision overwrote the destination or imported partial assets.");
        File.Delete(targetNote);
        using (File.Open(note.FullPath, FileMode.Open, FileAccess.Read, FileShare.None))
            Paste(cut: true, expectFailure: true);
        if (Path.Exists(targetAssets) || Path.Exists(targetNote) || !File.Exists(Path.Combine(note.AssetsPath, image)))
            throw new IOException("A failed cut did not restore the source assets.");

        Paste(cut: false);
        CheckTarget();
        File.Delete(targetNote);
        Directory.Delete(targetAssets, recursive: true);
        var sibling = Path.ChangeExtension(note.FullPath, ".txt");
        File.WriteAllText(sibling, text);
        Paste(cut: true);
        CheckTarget();
        if (File.Exists(note.FullPath) || !File.Exists(sibling) || !File.Exists(Path.Combine(note.AssetsPath, image)))
            throw new IOException("A shared cut did not preserve the other note's assets.");
        File.Delete(sibling);
        File.Move(targetNote, note.FullPath);
        Directory.Delete(targetAssets, recursive: true);
        File.SetAttributes(Path.Combine(note.AssetsPath, image), FileAttributes.ReadOnly);
        Paste(cut: true);
        CheckTarget();
        File.SetAttributes(Path.Combine(targetAssets, image), FileAttributes.Normal);
        if (File.Exists(note.FullPath) || Directory.Exists(note.AssetsPath))
            throw new IOException("An exclusive cut left source entries.");
    }

    private static async Task<JsonObject> ScreenshotAsync()
    {
        var result = await OnUiAsync(() =>
        {
            var form = MainForm.Instance
                       ?? throw new InvalidOperationException("MainForm is not created yet.");
            using var bitmap = new Bitmap(Math.Max(1, form.Width), Math.Max(1, form.Height));
            form.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
            using var stream = new MemoryStream();
            bitmap.Save(stream, ImageFormat.Png);
            return (stream.ToArray(), bitmap.Width, bitmap.Height);
        });

        var (bytes, width, height) = ((byte[], int, int))result!;
        return new JsonObject
        {
            ["content"] = new JsonArray(
                new JsonObject { ["type"] = "text", ["text"] = $"Main window screenshot, {width}x{height}px." },
                new JsonObject
                {
                    ["type"] = "image",
                    ["data"] = Convert.ToBase64String(bytes),
                    ["mimeType"] = "image/png",
                }),
        };
    }

    #endregion

    #region Discovery

    // For manual troubleshooting only; the adapter derives the pipe name by itself.
    private sealed class Discovery
    {
        public string PipeName { get; set; } = "";
        public int ProcessId { get; set; }
        public string ExecutablePath { get; set; } = "";
    }

    private static void WriteDiscovery()
    {
        try
        {
            SharedDataFile.WriteAllTextAtomic(DiscoveryPath, JsonSerializer.Serialize(
                new Discovery
                {
                    PipeName = Host.PipeName,
                    ProcessId = Environment.ProcessId,
                    ExecutablePath = Environment.ProcessPath ?? "",
                },
                new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            Log.ZLogWarning(ex, $"Could not write Debug MCP discovery file");
        }
    }

    private static void DeleteOwnedDiscovery()
    {
        try
        {
            if (!File.Exists(DiscoveryPath))
                return;
            var discovery = JsonSerializer.Deserialize<Discovery>(File.ReadAllText(DiscoveryPath));
            if (discovery?.ProcessId == Environment.ProcessId)
                File.Delete(DiscoveryPath);
        }
        catch
        {
            // Best-effort cleanup.
        }
    }

    #endregion
}
