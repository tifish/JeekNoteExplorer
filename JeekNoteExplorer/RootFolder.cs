using Avalonia.Threading;
using JeekTools;
using Microsoft.Extensions.Logging;
using ZLogger;

namespace JeekNoteExplorer;

static class RootFolder
{
    private static readonly ILogger Log = LogManager.CreateLogger(nameof(RootFolder));
    public static Folder Root { get; } = new();
    public static event EventHandler? Changed;

    private static FileSystemWatcher? _watcher;
    private static readonly HashSet<string> PendingPaths = new(StringComparer.OrdinalIgnoreCase);
    private static readonly DispatcherTimer RefreshTimer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private static bool _rescan;
    private static readonly EnumerationOptions ScanOptions = new() { AttributesToSkip = 0, IgnoreInaccessible = true };

    static RootFolder() => RefreshTimer.Tick += ApplyChanges;

    public static void Refresh()
    {
        Stop();
        Root.SubFolders.Clear();
        Root.Files.Clear();
        if (Directory.Exists(Root.FullPath))
        {
            try
            {
                // Subscribe before scanning so changes during the scan are reconciled afterwards.
                _watcher = new FileSystemWatcher(Path.GetFullPath(Root.FullPath))
                {
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName,
                    IncludeSubdirectories = true,
                };
                _watcher.Created += OnPathChanged;
                _watcher.Deleted += OnPathChanged;
                _watcher.Renamed += OnPathChanged;
                _watcher.Error += OnWatcherError;
                _watcher.EnableRaisingEvents = true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Log.ZLogWarning(ex, $"Could not watch {Root.FullPath}");
                Stop();
            }

            ReadChildren(Root);
        }

        Changed?.Invoke(null, EventArgs.Empty);
    }

    public static void Stop()
    {
        _watcher?.Dispose();
        _watcher = null;
        RefreshTimer.Stop();
        PendingPaths.Clear();
        _rescan = false;
    }

    private static void OnWatcherError(object sender, ErrorEventArgs e)
    {
        var exception = e.GetException();
        Dispatcher.UIThread.Post(() =>
        {
            if (sender != _watcher)
                return;
            Log.ZLogWarning(exception, $"Rescanning {Root.FullPath} after watcher error");
            _rescan = true;
            RefreshTimer.Start();
        });
    }

    private static void OnPathChanged(object sender, FileSystemEventArgs e)
    {
        var oldPath = e is RenamedEventArgs renamed ? renamed.OldFullPath : null;
        var fullPath = e.FullPath;
        Dispatcher.UIThread.Post(() =>
        {
            if (sender != _watcher)
                return;
            if (oldPath != null && ShouldTrack(Path.GetFileName(oldPath)))
                PendingPaths.Add(oldPath);
            if (ShouldTrack(Path.GetFileName(fullPath)))
                PendingPaths.Add(fullPath);
            if (PendingPaths.Count > 0)
                RefreshTimer.Start();
        });
    }

    private static void ApplyChanges(object? sender, EventArgs e)
    {
        if (MainWindow.Instance?.IsEditingNode == true)
            return;
        RefreshTimer.Stop();
        if (_rescan)
        {
            Refresh();
            return;
        }

        var changed = false;
        foreach (var group in PendingPaths.GroupBy(Path.GetDirectoryName, StringComparer.OrdinalIgnoreCase))
        {
            if (group.Key != null && FindPath(group.Key) is Folder folder && !folder.IsDirectoryLink)
            {
                ReadChildren(folder, group.Select(p => Path.GetFileName(p)).ToHashSet(StringComparer.OrdinalIgnoreCase));
                changed = true;
            }
        }
        PendingPaths.Clear();
        if (changed)
            Changed?.Invoke(null, EventArgs.Empty);
    }

    public static Document? FindPath(string fullPath)
    {
        if (string.IsNullOrEmpty(fullPath) || string.IsNullOrEmpty(Root.FullPath))
            return null;
        var relativePath = Path.GetRelativePath(Root.FullPath, fullPath);
        if (relativePath == ".")
            return Root;
        if (Path.IsPathRooted(relativePath) || relativePath == ".."
            || relativePath.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            return null;

        Document? current = Root;
        foreach (var name in relativePath.Split(Path.DirectorySeparatorChar))
        {
            if (current is not Folder folder)
                return null;
            current = folder.SubFolders.Find(d => name.Equals(d.Name, StringComparison.OrdinalIgnoreCase))
                ?? folder.Files.Find(d => name.Equals(d.Name, StringComparison.OrdinalIgnoreCase));
        }
        return current;
    }

    private static void ReadChildren(Folder folder, HashSet<string>? changedNames = null)
    {
        FileSystemInfo[] entries;
        try
        {
            entries = new DirectoryInfo(folder.FullPath).GetFileSystemInfos("*", ScanOptions);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.ZLogWarning(ex, $"Could not enumerate {folder.FullPath}");
            return;
        }

        var assetDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in entries)
        {
            if (entry is DirectoryInfo && IsAssetsDir(entry.Name))
                assetDirs.Add(entry.Name);
        }

        if (changedNames != null)
        {
            folder.SubFolders.RemoveAll(d => changedNames.Contains(d.Name));
            folder.Files.RemoveAll(d => changedNames.Contains(d.Name));
        }

        foreach (var entry in entries)
        {
            if (IsIgnored(entry.Name) || (changedNames != null && !changedNames.Contains(entry.Name)))
                continue;
            if (entry is DirectoryInfo)
            {
                var child = new Folder
                {
                    Name = entry.Name, FullPath = entry.FullName, Parent = folder,
                    IsDirectoryLink = entry.Attributes.HasFlag(FileAttributes.ReparsePoint),
                };
                folder.SubFolders.Add(child);
                if (!child.IsDirectoryLink)
                    ReadChildren(child);
            }
            else
            {
                folder.Files.Add(new Document
                {
                    Name = entry.Name, FullPath = entry.FullName, Parent = folder,
                    HasAssets = assetDirs.Contains(Path.ChangeExtension(entry.Name, ".assets")),
                });
            }
        }
        if (changedNames != null)
        {
            foreach (var file in folder.Files)
                file.HasAssets = assetDirs.Contains(Path.ChangeExtension(file.Name, ".assets"));
        }
        folder.SortSubFolders();
        folder.SortFiles();
    }

    private static bool IsAssetsDir(string name) =>
        name.EndsWith(".assets", StringComparison.OrdinalIgnoreCase);

    private static bool ShouldTrack(string name) =>
        !IsIgnored(name) || IsAssetsDir(name);

    private static bool IsIgnored(string name) =>
        name.StartsWith('.') || IsAssetsDir(name)
        || name.EndsWith("_files", StringComparison.OrdinalIgnoreCase);
}
