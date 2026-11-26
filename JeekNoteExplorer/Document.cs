using System.Diagnostics;
using System.Text;
using JeekTools;
using Microsoft.Extensions.Logging;
using Microsoft.VisualBasic.FileIO;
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
        Id = _idCounter++;
    }

    public string Name { get; init; } = "";

    public string FullPath { get; set; } = "";
    public string AssetsPath => Path.ChangeExtension(FullPath, ".assets");

    public Folder? Parent { get; set; }
    public virtual bool IsFile => true;
    public bool IsFolder => !IsFile;

    public Folder ToFolder()
    {
        return (Folder)this;
    }

    private string? _pinyinName;

    public bool MatchFilter(List<string> filters)
    {
        if (filters.Count == 0)
            return true;

        if (
            filters.All(filter =>
                Name.Contains(filter, StringComparison.InvariantCultureIgnoreCase)
            )
        )
            return true;

        _pinyinName ??= Pinyin.GetInitials(Name);
        return filters.All(filter =>
            _pinyinName.Contains(filter, StringComparison.InvariantCultureIgnoreCase)
        );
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
        catch (System.ComponentModel.Win32Exception ex)
        {
            Log.ZLogError(ex, $"Could not open {FullPath}");
            MessageBox.Show(ex.Message, "Open note", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
            if (IsFile)
            {
                var deleteAssets = OwnsAssets();
                FileSystem.DeleteFile(
                    FullPath,
                    UIOption.AllDialogs,
                    RecycleOption.SendToRecycleBin, UICancelOption.ThrowException
                );
                if (deleteAssets && Directory.Exists(AssetsPath))
                    FileSystem.DeleteDirectory(
                        AssetsPath,
                        UIOption.AllDialogs,
                        RecycleOption.SendToRecycleBin, UICancelOption.ThrowException
                    );
            }
            else
            {
                FileSystem.DeleteDirectory(
                    FullPath,
                    UIOption.AllDialogs,
                    RecycleOption.SendToRecycleBin, UICancelOption.ThrowException
                );
            }

            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception e)
        {
            Log.ZLogError(e, $"Delete file failed: {FullPath}");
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

    internal DataObject CreateFileDrop(bool cut)
    {
        var withAssets = IsFile && Directory.Exists(AssetsPath);
        string[] paths = withAssets ? [FullPath, AssetsPath] : [FullPath];
        // Explorer supports one effect for the entire drop. Keep shared source assets
        // when pasting there; our own paste can move just the note.
        var shellMove = cut && (!withAssets || !SharesAssets(FullPath));
        var data = new DataObject(DataFormats.FileDrop, paths);
        var effect = shellMove ? DragDropEffects.Move : DragDropEffects.Copy;
        data.SetData("Preferred DropEffect", new MemoryStream(BitConverter.GetBytes((int)effect)));
        if (withAssets)
            data.SetData(ShellFile.NotePairFormat, new MemoryStream([cut ? (byte)1 : (byte)0]));
        return data;
    }

    public void CopyToClipboard() => Clipboard.SetDataObject(CreateFileDrop(false), copy: true);
    public void CutToClipboard() => Clipboard.SetDataObject(CreateFileDrop(true), copy: true);

    public void PasteFromClipboard()
    {
        ShellFile.Paste(IsFolder ? FullPath : Parent!.FullPath);
    }
}
