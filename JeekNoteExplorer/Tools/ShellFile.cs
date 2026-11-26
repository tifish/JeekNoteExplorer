using System.Diagnostics;
using Microsoft.VisualBasic.FileIO;

public static class ShellFile
{
    public static void Copy(params string[] paths) => SetClipboardFiles(paths, DragDropEffects.Copy);

    public static void Cut(params string[] paths) => SetClipboardFiles(paths, DragDropEffects.Move);

    private static void SetClipboardFiles(string[] paths, DragDropEffects effect)
    {
        var data = new DataObject(DataFormats.FileDrop, paths);
        data.SetData("Preferred DropEffect", new MemoryStream(BitConverter.GetBytes((int)effect)));
        Clipboard.SetDataObject(data, copy: true);
    }

    public static void Paste(string destinationPath)
    {
        Paste(Clipboard.GetDataObject(), destinationPath);
    }

    internal static void Paste(IDataObject? data, string destinationPath)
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

        foreach (var file in files)
        {
            try
            {
                PasteFile(file, destinationPath, cut);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                MessageBox.Show($"Could not paste {file}.\n\n{ex.Message}", "File operation failed",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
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
