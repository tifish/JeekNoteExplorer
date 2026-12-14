using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using JeekTools;
using Microsoft.Extensions.Logging;
using NPinyin;
using ZLogger;

namespace JeekNoteExplorer;

class Document
{
    private static readonly ILogger Log = LogManager.CreateLogger(nameof(Document));

    public int Id { get; set; }

    private static int _idCounter = 0;

    public Document()
    {
        Id = Interlocked.Increment(ref _idCounter);
    }

    private string? _initials;
    public string Name { get; init; } = "";
    public string FullPath { get; set; } = "";
    public string AssetsPath => Path.ChangeExtension(FullPath, ".assets");
    public bool HasAssets { get; set; }

    public Folder? Parent { get; set; }
    public virtual bool IsFile => true;
    public bool IsFolder => !IsFile;

    public bool MatchFilter(List<string> filters)
    {
        if (filters.Count == 0)
            return true;

        if (IsDirectMatch(filters))
            return true;

        var pinyinName = _initials ??= Pinyin.GetInitials(Name);
        return filters.All(filter =>
            pinyinName.Contains(filter, StringComparison.InvariantCultureIgnoreCase)
        );
    }

    public bool IsDirectMatch(IReadOnlyList<string> filters)
    {
        for (var i = 0; i < filters.Count; i++)
        {
            if (!Name.Contains(filters[i], StringComparison.InvariantCultureIgnoreCase))
                return false;
        }
        return true;
    }

    public bool IsPinyinMatch(IReadOnlyList<string> filters)
    {
        if (filters.Count == 0 || IsDirectMatch(filters))
            return false;

        var pinyinName = _initials ??= Pinyin.GetInitials(Name);
        for (var i = 0; i < filters.Count; i++)
        {
            if (!pinyinName.Contains(filters[i], StringComparison.InvariantCultureIgnoreCase))
                return false;
        }
        return true;
    }

    public List<(int Start, int Length)> GetMatchRanges(IReadOnlyList<string> filters)
    {
        var result = new List<(int Start, int Length)>();
        if (filters.Count == 0 || string.IsNullOrEmpty(Name))
            return result;

        var intervals = new List<(int Start, int End)>();
        for (var i = 0; i < filters.Count; i++)
        {
            var term = filters[i];
            if (string.IsNullOrEmpty(term))
                continue;
            var pos = 0;
            while (pos < Name.Length)
            {
                var idx = Name.IndexOf(term, pos, StringComparison.InvariantCultureIgnoreCase);
                if (idx < 0)
                    break;
                intervals.Add((idx, idx + term.Length));
                pos = idx + term.Length;
            }
        }

        if (intervals.Count == 0)
            return result;

        intervals.Sort((a, b) => a.Start != b.Start ? a.Start.CompareTo(b.Start) : a.End.CompareTo(b.End));
        var curStart = intervals[0].Start;
        var curEnd = intervals[0].End;
        for (var i = 1; i < intervals.Count; i++)
        {
            var (start, end) = intervals[i];
            if (start <= curEnd)
            {
                if (end > curEnd) curEnd = end;
            }
            else
            {
                result.Add((curStart, curEnd - curStart));
                curStart = start;
                curEnd = end;
            }
        }
        result.Add((curStart, curEnd - curStart));
        return result;
    }

    public bool OpenFile()
    {
        if (!IsFile || !File.Exists(FullPath))
            return false;
        try
        {
            Process.Start(new ProcessStartInfo(FullPath) { UseShellExecute = true });
            return true;
        }
        catch (Win32Exception ex)
        {
            Log.ZLogError(ex, $"Could not open {FullPath}");
            MainWindow.Instance?.SetStatus(ex.Message);
            return false;
        }
    }

    // Several files can have the same basename. Their shared assets must stay in place.
    private bool OwnsAssets()
    {
        if (!Directory.Exists(AssetsPath))
            return false;
        return !SharesAssets(FullPath);
    }

    internal static bool SharesAssets(string notePath)
    {
        var stem = Path.GetFileNameWithoutExtension(notePath);
        return Directory.EnumerateFiles(Path.GetDirectoryName(notePath)!).Any(path =>
            !string.Equals(path, notePath, StringComparison.OrdinalIgnoreCase)
            && string.Equals(Path.GetFileNameWithoutExtension(path), stem, StringComparison.OrdinalIgnoreCase));
    }

    public bool DeleteInFileSystem()
    {
        try
        {
            var paths = IsFile && OwnsAssets() ? new[] { FullPath, AssetsPath } : new[] { FullPath };
            return ShellFile.Recycle(paths);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception e)
        {
            Log.ZLogError(e, $"Delete file failed: {FullPath}");
            MainWindow.Instance?.SetStatus(e.Message);
            return false;
        }
    }

    public static bool IsValidName(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            || name.EndsWith('.') || name.EndsWith(' '))
            return false;
        // Windows also reserves device names when followed by a file extension.
        var stem = name.Split('.', 2)[0].TrimEnd(' ').ToUpperInvariant();
        if (stem is "CON" or "PRN" or "AUX" or "NUL" or "CONIN$" or "CONOUT$")
            return false;
        return !(stem.Length == 4 && stem[..3] is ("COM" or "LPT") && "123456789¹²³".Contains(stem[3]));
    }

    public bool RenameInFileSystem(string newName)
    {
        if (!IsValidName(newName))
            return false;
        if (newName == Name)
            return true;

        var newPath = Path.Combine(Path.GetDirectoryName(FullPath)!, newName);
        try
        {
            if (IsFolder)
            {
                Directory.Move(FullPath, newPath);
                return true;
            }

            // Move the note first: a destination collision must leave both its contents
            // and its companion directory untouched.
            var newAssets = Path.ChangeExtension(newPath, ".assets");
            var moveAssets = AssetsPath != newAssets && Directory.Exists(AssetsPath);
            if (moveAssets && !OwnsAssets())
                throw new IOException("Another note shares this assets directory.");
            File.Move(FullPath, newPath);
            var assetsMoved = false;
            try
            {
                if (moveAssets)
                {
                    Directory.Move(AssetsPath, newAssets);
                    assetsMoved = true;
                    if (Path.GetExtension(FullPath).Equals(".md", StringComparison.OrdinalIgnoreCase))
                        RenameAssetReferences(newPath, Path.GetFileName(AssetsPath), Path.GetFileName(newAssets));
                }
            }
            catch
            {
                try
                {
                    if (assetsMoved)
                        Directory.Move(newAssets, AssetsPath);
                }
                finally
                {
                    File.Move(newPath, FullPath);
                }
                throw;
            }

            return true;
        }
        catch (Exception ex)
        {
            Log.ZLogError(ex, $"Failed to rename {FullPath} to {newName}");
            return false;
        }
    }

    private static void RenameAssetReferences(string path, string oldName, string newName)
    {
        string content;
        Encoding encoding;
        using (var reader = new StreamReader(path, new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: true))
        {
            content = reader.ReadToEnd();
            encoding = reader.CurrentEncoding;
        }
        if (content.Contains(oldName, StringComparison.Ordinal))
        {
            var bytes = encoding.GetBytes(content.Replace(oldName, newName));
            SharedDataFile.WriteAllBytesAtomic(path, [.. encoding.GetPreamble(), .. bytes]);
        }
    }

    internal ShellFile.FileDropData CreateFileDrop(bool cut)
    {
        var withAssets = IsFile && Directory.Exists(AssetsPath);
        string[] paths = withAssets ? [FullPath, AssetsPath] : [FullPath];
        // Explorer supports one effect for the entire drop. Keep shared source assets
        // when pasting there; our own paste can move just the note.
        var shellMove = cut && (!withAssets || !SharesAssets(FullPath));
        var effect = shellMove ? ShellFile.DropEffectMove : ShellFile.DropEffectCopy;
        byte[]? notePair = withAssets ? [cut ? (byte)1 : (byte)0] : null;
        return new ShellFile.FileDropData(paths, effect, notePair);
    }

    public void CopyToClipboard() => ShellFile.SetClipboard(CreateFileDrop(false));
    public void CutToClipboard() => ShellFile.SetClipboard(CreateFileDrop(true));

    public void PasteFromClipboard()
    {
        ShellFile.Paste(IsFolder ? FullPath : Parent!.FullPath);
    }
}
