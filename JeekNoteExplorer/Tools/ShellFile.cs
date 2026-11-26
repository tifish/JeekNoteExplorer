using System.Diagnostics;
using JeekNoteExplorer;
using Microsoft.VisualBasic.FileIO;

public static class ShellFile
{
    internal const string NotePairFormat = "JeekNoteExplorer.NoteWithAssets";

    public static void Paste(string destinationPath)
    {
        Paste(Clipboard.GetDataObject(), destinationPath);
    }

    internal static void Paste(IDataObject? data, string destinationPath, Action<string>? reportError = null)
    {
        if (data?.GetData(DataFormats.FileDrop) is not string[] files)
            return;

        var effect = DragDropEffects.Copy;
        if (data.GetData("Preferred DropEffect") is MemoryStream stream)
        {
            var bytes = stream.ToArray();
            if (bytes.Length < sizeof(int))
                return;
            effect = (DragDropEffects)BitConverter.ToInt32(bytes);
        }
        var cut = effect.HasFlag(DragDropEffects.Move);
        if (!cut && !effect.HasFlag(DragDropEffects.Copy))
            return;

        var notePair = data.GetDataPresent(NotePairFormat, false);
        foreach (var file in files)
        {
            try
            {
                if (notePair)
                {
                    var noteEffect = (data.GetData(NotePairFormat, false) as MemoryStream)?.ToArray();
                    if (noteEffect is not [0 or 1, ..] || files.Length != 2
                        || !string.Equals(files[1], Path.ChangeExtension(file, ".assets"), StringComparison.OrdinalIgnoreCase))
                        throw new IOException("The clipboard does not contain a complete note and assets pair.");
                    NoteFileTransfer.Paste(file, destinationPath, noteEffect[0] == 1);
                    return;
                }
                PasteFile(file, destinationPath, cut);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or TimeoutException)
            {
                if (reportError != null)
                    reportError(ex.Message);
                else
                    MessageBox.Show($"{file}\n\n{ex.Message}", "File operation failed",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                if (notePair)
                    return;
            }
        }
    }

    private static void PasteFile(string source, string destinationPath, bool cut)
    {
        var dest = Path.Combine(destinationPath, Path.GetFileName(source));
        if (File.Exists(dest) || Directory.Exists(dest))
            throw new IOException($"The destination already exists: {dest}");
        if (Directory.Exists(source))
        {
            if (cut)
                FileSystem.MoveDirectory(source, dest, UIOption.OnlyErrorDialogs, UICancelOption.ThrowException);
            else
                FileSystem.CopyDirectory(source, dest, UIOption.OnlyErrorDialogs, UICancelOption.ThrowException);
        }
        else if (cut)
            FileSystem.MoveFile(source, dest, UIOption.OnlyErrorDialogs, UICancelOption.ThrowException);
        else
            FileSystem.CopyFile(source, dest, UIOption.OnlyErrorDialogs, UICancelOption.ThrowException);
    }

    public static void Explore(string fullPath)
    {
        var start = new ProcessStartInfo("explorer.exe") { UseShellExecute = true };
        if (File.Exists(fullPath))
            start.Arguments = $"/select,\"{fullPath}\"";
        else
            start.ArgumentList.Add(fullPath);
        Process.Start(start);
    }
}
