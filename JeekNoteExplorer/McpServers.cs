using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Input.TextInput;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using JeekTools;
using JeekTools.Mcp;
using JeekTools.Update;

namespace JeekNoteExplorer;

internal static partial class McpServers
{
    private static async Task<T> OnUi<T>(Func<T> work)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var cancellation = timeout.Token;
        Dispatcher.UIThread.Post(() =>
        {
            if (cancellation.IsCancellationRequested)
                return;
            try { completion.SetResult(work()); }
            catch (Exception ex) { completion.SetException(ex); }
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

    public static List<McpHost> Start(MainWindow window)
    {
        var product = new McpHost(new McpHostOptions
        {
            ServerName = "jeek-note-explorer-product", ServerTitle = "Jeek Note",
            PipeName = McpPipeNames.For("product"), DefaultPort = 0, RegisterStandardTools = false,
            GetVersion = () => UpdateVersion.ReadEntryAssemblyMajor().ToString(),
            UiInvoker = OnUi<object?>, ToolListProvider = ProductMcpContract.BuildToolList,
        });
        product.AddTool("get_status", async _ => await OnUi(() =>
            McpHost.ToolText(new JsonObject
            {
                ["visible"] = window.IsVisible,
                ["configured"] = Settings.NoteFolder.Length > 0,
            }.ToJsonString())));
        product.AddTool("show_window", async _ => await OnUi(() =>
        {
            window.ShowApp();
            return McpHost.ToolText("shown");
        }));
        product.AddTool("search_notes", async args => await OnUi(() =>
        {
            var query = args["query"]?.GetValue<string>() ?? "";
            if (query.Length > 256) return McpHost.ToolText("Query too long.", true);
            var filters = query.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
            var paths = new JsonArray();
            Search(RootFolder.Root);
            return McpHost.ToolText(paths.ToJsonString());

            void Search(Folder folder)
            {
                foreach (var doc in folder.SubFolders.Concat(folder.Files))
                {
                    if (paths.Count >= 100) break;
                    if (doc is Folder child) Search(child);
                    else if (doc.MatchFilter(filters))
                        paths.Add((JsonNode?)JsonValue.Create(Path.GetRelativePath(RootFolder.Root.FullPath, doc.FullPath)));
                }
            }
        }));
        product.Start();
        List<McpHost> hosts = [product];
#if DEBUG
        hosts.Add(StartDebug(window));
#endif
        return hosts;
    }

#if DEBUG
    private static McpHost StartDebug(MainWindow window)
    {
        var graph = new ObjectGraph(new ObjectGraphOptions
        {
            ResolveRoot = name => name switch
            {
                "MainForm" or "MainWindow" => window,
                "SettingsWindow" => window.SettingsDialog ?? throw new InvalidOperationException("Settings closed"),
                "Settings" => Settings,
                "RootFolder" => RootFolder.Root,
                _ => throw new ArgumentException(name),
            },
            RootNamesHelp = DebugMcpContract.PathHelp,
            FindNamedChild = (parent, name) => (parent as Visual)?.GetVisualDescendants()
                .OfType<Control>().FirstOrDefault(c => c.Name == name),
        });
        var host = new McpHost(new McpHostOptions
        {
            ServerName = "jeek-note-explorer-debug", ServerTitle = "Jeek Note Debug",
            PipeName = McpPipeNames.For("debug"), DefaultPort = 0,
            UiInvoker = OnUi<object?>, ToolListProvider = DebugMcpContract.BuildToolList,
            Describe = () => $"PID {Environment.ProcessId}, visible={window.IsVisible}, rows={window.RowCount}\n"
                + DebugMcpContract.PathHelp,
        });
        host.RegisterObjectGraphTools(graph);
        host.AddTool("control_tree", async args => await OnUi(() =>
        {
            var root = (Visual)graph.Resolve(args["path"]?.GetValue<string>() ?? "MainForm")!;
            var depth = Math.Clamp(args["max_depth"]?.GetValue<int>() ?? 12, 1, 60);
            var text = new StringBuilder();
            int count = 0;
            Visit(root, 0);
            return McpHost.ToolText(text.ToString());

            void Visit(Visual visual, int level)
            {
                if (++count > 2000) return;
                text.Append(' ', level * 2).Append(visual.GetType().Name);
                if (visual is Control { Name: not null } c) text.Append(" #").Append(c.Name);
                text.Append(' ').Append(visual.Bounds);
                if (!visual.IsVisible) text.Append(" hidden");
                if (visual is TextBlock block) text.Append(' ').Append(block.Text ?? block.Inlines?.Text);
                if (visual is TextBox box) text.Append(' ').Append(box.Text);
                text.AppendLine();
                if (level < depth)
                    foreach (var child in visual.GetVisualChildren()) Visit(child, level + 1);
            }
        }));
        host.AddTool("get_tree_state", async _ => await OnUi(() =>
            McpHost.ToolText(window.DebugGetTreeState().ToJsonString())));
        host.AddTool("select_note", async args => await OnUi(() =>
        {
            var path = args["path"]?.GetValue<string>() ?? "";
            var expandAncestors = args["expand_ancestors"]?.GetValue<bool>() ?? true;
            return McpHost.ToolText(window.DebugSelectNote(path, expandAncestors).ToJsonString());
        }));
        host.AddTool("exit_app", async _ => await OnUi(() =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                    desktop.Shutdown();
            }, DispatcherPriority.Background);
            return McpHost.ToolText("exiting");
        }));
        host.AddTool("probe_file_drop", async _ => McpHost.ToolText(await OnUi(ProbeFileDrop)));
        host.AddTool("probe_updates", async args => McpHost.ToolText(await MainWindow.ProbeUpdates(
            args["source"]?.GetValue<string>(), args["download"]?.GetValue<bool>() ?? false)));
        host.AddTool("get_input_state", async _ => McpHost.ToolText((await OnUi(() => BuildInputState(window))).ToJsonString()));
        host.AddTool("dispatch_input", async args => McpHost.ToolText((await DispatchInputAsync(window, args)).ToJsonString()));
        host.AddTool("screenshot", async _ => await OnUi(() =>
        {
            Window target = window.SettingsDialog?.OwnedWindows.LastOrDefault(w => w.IsVisible)
                ?? (Window?)window.SettingsDialog
                ?? window.OwnedWindows.LastOrDefault(w => w.IsVisible)
                ?? window;
            var scale = target.RenderScaling;
            var size = PixelSize.FromSize(target.Bounds.Size, scale);
            using var bitmap = new RenderTargetBitmap(size, new Vector(96 * scale, 96 * scale));
            bitmap.Render(target);
            using var stream = new MemoryStream();
            bitmap.Save(stream, new PngBitmapEncoderOptions());
            return new JsonObject { ["content"] = new JsonArray(new JsonObject
            {
                ["type"] = "image", ["mimeType"] = "image/png",
                ["data"] = Convert.ToBase64String(stream.ToArray()),
            }) };
        }));
        host.Start();
        return host;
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
            string? error = null;
            ShellFile.Paste(new ShellFile.FileDropData([source]), dest, message => error = message);
            var copied = Path.Combine(dest, "folder", "note.txt");
            if (error != null || !File.Exists(note) || File.ReadAllText(copied) != "probe")
                throw new IOException(error ?? "Directory copy failed.");

            ShellFile.Paste(new ShellFile.FileDropData([copied], ShellFile.DropEffectMove), dest, message => error = message);
            if (error != null || File.Exists(copied) || File.ReadAllText(Path.Combine(dest, "note.txt")) != "probe")
                throw new IOException(error ?? "File move failed.");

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

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("imm32.dll")]
    private static partial nint ImmGetContext(nint hwnd);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("imm32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ImmReleaseContext(nint hwnd, nint himc);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("imm32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ImmGetOpenStatus(nint himc);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("imm32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ImmSetOpenStatus(nint himc, [MarshalAs(UnmanagedType.Bool)] bool open);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll")]
    private static partial nint GetKeyboardLayout(uint threadId);

    private static TextInputMethodClient? QueryActiveImClient(MainWindow window, out IInputElement? focused)
    {
        focused = window.FocusManager?.GetFocusedElement();
        if (focused is not InputElement element)
            return null;
        if (!InputMethod.GetIsInputMethodEnabled(element))
            return null;
        var args = new TextInputMethodClientRequestedEventArgs
        {
            RoutedEvent = InputElement.TextInputMethodClientRequestedEvent,
        };
        element.RaiseEvent(args);
        return args.Client;
    }

    private static JsonObject BuildInputState(MainWindow window)
    {
        var client = QueryActiveImClient(window, out var focused);
        var hwnd = window.TryGetPlatformHandle()?.Handle ?? 0;
        nint himc = 0;
        bool? imeOpen = null;
        if (hwnd != 0)
        {
            himc = ImmGetContext(hwnd);
            if (himc != 0)
            {
                try { imeOpen = ImmGetOpenStatus(himc); }
                finally { ImmReleaseContext(hwnd, himc); }
            }
        }

        JsonObject? windowCursorRect = null;
        if (client != null && focused is Visual focusedVisual && focusedVisual.TransformToVisual(window) is { } toWindow)
        {
            var rect = client.CursorRectangle.TransformToAABB(toWindow);
            windowCursorRect = new JsonObject
            {
                ["x"] = Math.Round(rect.X, 1),
                ["y"] = Math.Round(rect.Y, 1),
                ["width"] = Math.Round(rect.Width, 1),
                ["height"] = Math.Round(rect.Height, 1),
            };
        }

        JsonObject? filterBounds = null;
        if (window.DebugFilterBox.TransformToVisual(window) is { } filterToWindow)
        {
            var rect = new Rect(window.DebugFilterBox.Bounds.Size).TransformToAABB(filterToWindow);
            filterBounds = new JsonObject
            {
                ["x"] = Math.Round(rect.X, 1),
                ["y"] = Math.Round(rect.Y, 1),
                ["width"] = Math.Round(rect.Width, 1),
                ["height"] = Math.Round(rect.Height, 1),
            };
        }

        var focusedLabel = focused switch
        {
            Control { Name: not null } c => $"{c.GetType().Name}#{c.Name}",
            not null => focused.GetType().Name,
            _ => null,
        };

        return new JsonObject
        {
            ["focusedControl"] = focusedLabel,
            ["filterHasFocus"] = window.DebugFilterBox.IsKeyboardFocusWithin,
            ["treeHasFocus"] = window.DebugTree.IsKeyboardFocusWithin,
            ["emptyStateVisible"] = window.DebugEmptyStatePanel.IsVisible,
            ["emptyStateHasFocus"] = window.DebugEmptyStatePanel.IsKeyboardFocusWithin,
            ["isEditingNode"] = window.IsEditingNode,
            ["editorHasFocus"] = window.DebugInlineEditor?.IsKeyboardFocusWithin ?? false,
            ["filterText"] = window.DebugFilterBox.Text ?? "",
            ["filterCaretIndex"] = window.DebugFilterBox.CaretIndex,
            ["filterPreeditText"] = window.DebugFilterPreeditText,
            ["filterPlaceholderText"] = window.DebugFilterBox.PlaceholderText ?? "",
            ["isFilterComposing"] = window.DebugIsFilterComposing,
            ["rowCount"] = window.RowCount,
            ["matchCount"] = window.DebugMatchCount,
            ["selectedName"] = window.DebugSelectedName,
            ["selectedPath"] = window.DebugSelectedPath,
            ["hwnd"] = $"0x{hwnd:X}",
            ["himc"] = $"0x{himc:X}",
            ["imeEnabled"] = himc != 0,
            ["imeOpen"] = imeOpen,
            ["keyboardLayout"] = $"0x{GetKeyboardLayout(0):X}",
            ["imClientType"] = client?.GetType().Name,
            ["imSupportsPreedit"] = client?.SupportsPreedit,
            ["imCursorRectInWindow"] = windowCursorRect,
            ["filterBoundsInWindow"] = filterBounds,
        };
    }

    private static Task FlushUiAsync() =>
        Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background).GetTask();

    private static async Task<JsonObject> DispatchInputAsync(MainWindow window, JsonObject args)
    {
        var action = args["action"]?.GetValue<string>()
            ?? throw new ArgumentException("Missing action.");

        switch (action)
        {
            case "focus_tree":
            {
                var (succeeded, changed) = await OnUi(() =>
                {
                    var before = window.FocusManager?.GetFocusedElement();
                    window.DebugFocusTree();
                    var after = window.FocusManager?.GetFocusedElement();
                    return (window.DebugTree.IsKeyboardFocusWithin, !ReferenceEquals(before, after));
                }).ConfigureAwait(false);
                await FlushUiAsync().ConfigureAwait(false);
                var state = await OnUi(() => BuildInputState(window)).ConfigureAwait(false);
                state["focusSucceeded"] = succeeded;
                state["focusChanged"] = changed;
                return state;
            }

            case "focus_filter":
            {
                var (succeeded, changed) = await OnUi(() =>
                {
                    var before = window.FocusManager?.GetFocusedElement();
                    var ok = window.DebugFilterBox.Focus();
                    var after = window.FocusManager?.GetFocusedElement();
                    return (ok || window.DebugFilterBox.IsKeyboardFocusWithin, !ReferenceEquals(before, after));
                }).ConfigureAwait(false);
                await FlushUiAsync().ConfigureAwait(false);
                var state = await OnUi(() => BuildInputState(window)).ConfigureAwait(false);
                state["focusSucceeded"] = succeeded;
                state["focusChanged"] = changed;
                return state;
            }

            case "focus_window":
            {
                var (succeeded, changed) = await OnUi(() =>
                {
                    var before = window.FocusManager?.GetFocusedElement();
                    window.Activate();
                    var ok = window.Focusable && window.Focus();
                    if (!ok)
                    {
                        window.DebugFocusTree();
                        ok = window.DebugTree.IsKeyboardFocusWithin;
                    }
                    var after = window.FocusManager?.GetFocusedElement();
                    return (ok, !ReferenceEquals(before, after));
                }).ConfigureAwait(false);
                await FlushUiAsync().ConfigureAwait(false);
                var state = await OnUi(() => BuildInputState(window)).ConfigureAwait(false);
                state["focusSucceeded"] = succeeded;
                state["focusChanged"] = changed;
                return state;
            }

            case "clear_focus":
            {
                var (succeeded, changed) = await OnUi(() =>
                {
                    var before = window.FocusManager?.GetFocusedElement();
                    window.FocusManager?.Focus(null);
                    var after = window.FocusManager?.GetFocusedElement();
                    return (after == null, !ReferenceEquals(before, after));
                }).ConfigureAwait(false);
                await FlushUiAsync().ConfigureAwait(false);
                var state = await OnUi(() => BuildInputState(window)).ConfigureAwait(false);
                state["focusSucceeded"] = succeeded;
                state["focusChanged"] = changed;
                return state;
            }

            case "set_ime_open":
            {
                var open = args["value"]?.GetValue<bool>() ?? true;
                var ok = await OnUi(() =>
                {
                    var hwnd = window.TryGetPlatformHandle()?.Handle ?? 0;
                    var himc = hwnd != 0 ? ImmGetContext(hwnd) : 0;
                    if (himc == 0) return false;
                    try { return ImmSetOpenStatus(himc, open); }
                    finally { ImmReleaseContext(hwnd, himc); }
                }).ConfigureAwait(false);
                await FlushUiAsync().ConfigureAwait(false);
                var state = await OnUi(() => BuildInputState(window)).ConfigureAwait(false);
                state["setImeOpenSucceeded"] = ok;
                return state;
            }

            case "ime_composition":
            {
                var preedit = args["preedit"]?.GetValue<string>();
                var commit = args["commit"]?.GetValue<string>();
                var cursorPos = args["cursorPos"]?.GetValue<int>();

                await OnUi(() =>
                {
                    var client = QueryActiveImClient(window, out _)
                        ?? throw new InvalidOperationException("No active TextInputMethodClient for the focused control.");
                    client.SetPreeditText(preedit, cursorPos ?? preedit?.Length);
                    return 0;
                }).ConfigureAwait(false);
                await FlushUiAsync().ConfigureAwait(false);
                var during = await OnUi(() => BuildInputState(window)).ConfigureAwait(false);

                if (commit != null)
                {
                    await OnUi(() =>
                    {
                        var client = QueryActiveImClient(window, out var focused);
                        client?.SetPreeditText(null, null);
                        if (focused is InputElement target)
                        {
                            target.RaiseEvent(new TextInputEventArgs
                            {
                                RoutedEvent = InputElement.TextInputEvent,
                                Text = commit,
                            });
                        }
                        return 0;
                    }).ConfigureAwait(false);
                    await FlushUiAsync().ConfigureAwait(false);
                }

                var after = await OnUi(() => BuildInputState(window)).ConfigureAwait(false);
                return new JsonObject
                {
                    ["during"] = during,
                    ["after"] = after,
                };
            }

            case "text_input":
            {
                var text = args["text"]?.GetValue<string>() ?? "";
                var handled = await OnUi(() =>
                {
                    var target = window.FocusManager?.GetFocusedElement() as InputElement ?? window;
                    var ev = new TextInputEventArgs
                    {
                        RoutedEvent = InputElement.TextInputEvent,
                        Text = text,
                    };
                    target.RaiseEvent(ev);
                    return ev.Handled;
                }).ConfigureAwait(false);
                await FlushUiAsync().ConfigureAwait(false);
                var state = await OnUi(() => BuildInputState(window)).ConfigureAwait(false);
                state["handled"] = handled;
                return state;
            }

            case "key_down":
            {
                var keyName = args["key"]?.GetValue<string>()
                    ?? throw new ArgumentException("Missing key.");
                var key = Enum.Parse<Key>(keyName, ignoreCase: true);
                var modText = args["modifiers"]?.GetValue<string>();
                var modifiers = KeyModifiers.None;
                if (!string.IsNullOrWhiteSpace(modText))
                {
                    foreach (var part in modText.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                        modifiers |= Enum.Parse<KeyModifiers>(part, ignoreCase: true);
                }
                var handled = await OnUi(() =>
                {
                    var target = window.FocusManager?.GetFocusedElement() as InputElement ?? window;
                    var ev = new KeyEventArgs
                    {
                        RoutedEvent = InputElement.KeyDownEvent,
                        Key = key,
                        KeyModifiers = modifiers,
                    };
                    target.RaiseEvent(ev);
                    return ev.Handled;
                }).ConfigureAwait(false);
                await FlushUiAsync().ConfigureAwait(false);
                var state = await OnUi(() => BuildInputState(window)).ConfigureAwait(false);
                state["handled"] = handled;
                return state;
            }

            default:
                throw new ArgumentException($"Unknown action: {action}");
        }
    }
#endif
}
