using JeekTools;

namespace JeekNoteExplorer;

internal static class NoteFileTransfer
{
    internal static void Paste(string source, string destinationDirectory, bool cut)
    {
        source = Path.GetFullPath(source);
        var target = Path.Combine(Path.GetFullPath(destinationDirectory), Path.GetFileName(source));
        var assets = Path.ChangeExtension(source, ".assets");
        var targetAssets = Path.ChangeExtension(target, ".assets");
        using var lease = SharedDataFile.AcquireMany(assets, targetAssets);

        if (!File.Exists(source) || !Directory.Exists(assets))
            throw new IOException("The source note or its assets directory is missing.");
        if (Path.Exists(target) || Path.Exists(targetAssets))
            throw new IOException("The destination already contains the note or its assets directory.");
        if (target.StartsWith(assets + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new IOException("A note cannot be pasted inside its own assets directory.");

        var moveAssets = cut && !Document.SharesAssets(source);
        if (moveAssets && string.Equals(Path.GetPathRoot(source), Path.GetPathRoot(target),
                StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                Directory.Move(assets, targetAssets);
            }
            catch (IOException ex) when ((ex.HResult & 0xffff) == 17) // ERROR_NOT_SAME_DEVICE (volume mount point)
            {
                CopyAcrossDirectories(source, target, assets, targetAssets, cut, moveAssets);
                return;
            }
            try
            {
                File.Move(source, target);
            }
            catch
            {
                Directory.Move(targetAssets, assets);
                throw;
            }
            return;
        }

        CopyAcrossDirectories(source, target, assets, targetAssets, cut, moveAssets);
    }

    private static void CopyAcrossDirectories(string source, string target, string assets,
        string targetAssets, bool cut, bool moveAssets)
    {
        var workName = $".JeekNoteExplorer-{Guid.NewGuid():N}";
        var staging = Path.Combine(Path.GetDirectoryName(target)!, workName);
        // On a cross-volume cut, reserve the original tree until both destination
        // entries are complete. A new folder at the old path must never be deleted.
        var reserved = moveAssets ? Path.Combine(Path.GetDirectoryName(source)!, workName + ".assets") : null;
        if (reserved != null)
            Directory.Move(assets, reserved);
        try
        {
            Directory.CreateDirectory(staging);
            try
            {
                CopyContents(new DirectoryInfo(reserved ?? assets), staging, workName);
                Directory.Move(staging, targetAssets);
                try
                {
                    if (cut)
                        File.Move(source, target);
                    else
                        SharedDataFile.CopyAtomic(source, target);
                }
                catch
                {
                    Directory.Move(targetAssets, staging);
                    throw;
                }
            }
            finally
            {
                if (Directory.Exists(staging))
                    DeleteWorkingTree(new DirectoryInfo(staging));
            }
        }
        catch
        {
            if (reserved != null)
                Directory.Move(reserved, assets);
            throw;
        }

        if (reserved != null)
        {
            try
            {
                // Windows cross-volume moves can leave the original file behind
                // when it was copied successfully but could not be deleted.
                if (File.Exists(source) || Document.SharesAssets(source))
                {
                    Directory.Move(reserved, assets);
                    if (File.Exists(source))
                        throw new IOException($"The destination is complete, but the source note could not be removed: {source}");
                }
                else
                    DeleteWorkingTree(new DirectoryInfo(reserved));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new IOException($"The destination is complete. Source cleanup failed: {ex.Message}", ex);
            }
        }
    }

    private static void DeleteWorkingTree(DirectoryInfo folder)
    {
        foreach (var entry in folder.EnumerateFileSystemInfos())
        {
            if (entry is DirectoryInfo child && !entry.Attributes.HasFlag(FileAttributes.ReparsePoint))
                DeleteWorkingTree(child);
            else
            {
                if (entry.Attributes.HasFlag(FileAttributes.ReadOnly))
                    entry.Attributes &= ~FileAttributes.ReadOnly;
                entry.Delete();
            }
        }
        folder.Delete();
    }

    private static void CopyContents(DirectoryInfo source, string target, string workName)
    {
        // Refuse linked trees rather than copying unrelated targets or following a cycle.
        if (source.Attributes.HasFlag(FileAttributes.ReparsePoint) || source.Name == workName)
            throw new IOException($"Cannot copy linked or nested assets at {source.FullName}.");
        foreach (var entry in source.EnumerateFileSystemInfos())
        {
            var destination = Path.Combine(target, entry.Name);
            if (entry is DirectoryInfo folder)
            {
                Directory.CreateDirectory(destination);
                CopyContents(folder, destination, workName);
            }
            else if (entry.Attributes.HasFlag(FileAttributes.ReparsePoint))
                throw new IOException($"Cannot copy a linked asset at {entry.FullName}.");
            else
                File.Copy(entry.FullName, destination);
        }
    }
}
