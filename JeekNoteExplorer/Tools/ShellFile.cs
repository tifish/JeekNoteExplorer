using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Jeek.Avalonia.Localization;
using JeekTools;
using Microsoft.Extensions.Logging;
using ZLogger;

namespace JeekNoteExplorer;

internal static unsafe partial class ShellFile
{
    private static readonly ILogger Log = LogManager.CreateLogger(nameof(ShellFile));

    internal const uint DropEffectCopy = 1;
    internal const uint DropEffectMove = 2;
    internal const string NotePairFormat = "JeekNoteExplorer.NoteWithAssets";

    internal sealed record FileDropData(string[] Files, uint? DropEffect = null, byte[]? NotePair = null, bool InvalidDropEffect = false);

    private const uint FileDrop = 15;
    private static readonly uint DropEffectFormat = RegisterClipboardFormatW("Preferred DropEffect");
    private static readonly uint NotePairClipboardFormat = RegisterClipboardFormatW(NotePairFormat);
    private static nint Owner => MainWindow.Instance?.TryGetPlatformHandle()?.Handle ?? 0;

    internal static void SetClipboard(FileDropData data)
    {
        if (OpenClipboard(Owner) == 0) throw new Win32Exception();
        try
        {
            if (EmptyClipboard() == 0) throw new Win32Exception();
            // DROPFILES header followed by a double-NUL terminated UTF-16 list.
            var joined = string.Join('\0', data.Files) + "\0\0";
            var dropBytes = new byte[20 + joined.Length * 2];
            dropBytes[0] = 20;
            dropBytes[16] = 1;
            System.Text.Encoding.Unicode.GetBytes(joined, dropBytes.AsSpan(20));
            SetData(FileDrop, dropBytes);
            if (data.DropEffect is uint effect)
                SetData(DropEffectFormat, BitConverter.GetBytes(effect));
            if (data.NotePair is { Length: > 0 } notePair)
                SetData(NotePairClipboardFormat, notePair);
        }
        finally { CloseClipboard(); }
    }

    private static void SetData(uint format, byte[] data)
    {
        var handle = GlobalAlloc(2, (nuint)data.Length);
        if (handle == 0) throw new Win32Exception();
        try
        {
            var ptr = GlobalLock(handle);
            if (ptr == 0) throw new Win32Exception();
            try { Marshal.Copy(data, 0, ptr, data.Length); }
            finally { GlobalUnlock(handle); }
            if (SetClipboardData(format, handle) == 0) throw new Win32Exception();
            handle = 0; // Clipboard owns it now.
        }
        finally { if (handle != 0) GlobalFree(handle); }
    }

    private static FileDropData? ReadClipboard()
    {
        if (OpenClipboard(Owner) == 0) throw new Win32Exception();
        try
        {
            var drop = GetClipboardData(FileDrop);
            if (drop == 0) return null;
            var paths = new List<string>();
            var count = DragQueryFileW(drop, uint.MaxValue, null, 0);
            for (uint i = 0; i < count; i++)
            {
                var length = DragQueryFileW(drop, i, null, 0);
                var buffer = new char[length + 1];
                fixed (char* p = buffer)
                    if (DragQueryFileW(drop, i, p, length + 1) > 0)
                        paths.Add(new string(p));
            }
            if (paths.Count == 0) return null;

            uint? dropEffect = null;
            var invalidDropEffect = false;
            var effectHandle = GetClipboardData(DropEffectFormat);
            if (effectHandle != 0)
            {
                var size = GlobalSize(effectHandle);
                if (size < sizeof(uint))
                    invalidDropEffect = true;
                else
                {
                    var ptr = GlobalLock(effectHandle);
                    if (ptr != 0)
                    {
                        try { dropEffect = (uint)Marshal.ReadInt32(ptr); }
                        finally { GlobalUnlock(effectHandle); }
                    }
                }
            }

            byte[]? notePair = null;
            var pairHandle = GetClipboardData(NotePairClipboardFormat);
            if (pairHandle != 0)
            {
                var size = GlobalSize(pairHandle);
                var ptr = GlobalLock(pairHandle);
                if (ptr != 0)
                {
                    try
                    {
                        notePair = new byte[(int)Math.Min(size, 16)];
                        if (notePair.Length > 0)
                            Marshal.Copy(ptr, notePair, 0, notePair.Length);
                    }
                    finally { GlobalUnlock(pairHandle); }
                }
            }

            return new FileDropData([.. paths], dropEffect, notePair, invalidDropEffect);
        }
        finally { CloseClipboard(); }
    }

    public static void Paste(string destinationPath)
    {
        Paste(ReadClipboard(), destinationPath);
    }

    internal static void Paste(FileDropData? data, string destinationPath, Action<string>? reportError = null)
    {
        if (data is not { Files.Length: > 0 } || data.InvalidDropEffect)
            return;

        var effect = data.DropEffect ?? DropEffectCopy;
        var cut = (effect & DropEffectMove) != 0;
        if (!cut && (effect & DropEffectCopy) == 0)
            return;

        var notePair = data.NotePair != null;
        foreach (var file in data.Files)
        {
            try
            {
                if (notePair)
                {
                    if (data.NotePair is not [0 or 1, ..] || data.Files.Length != 2
                        || !string.Equals(data.Files[1], Path.ChangeExtension(file, ".assets"), StringComparison.OrdinalIgnoreCase))
                        throw new IOException(Localizer.Get(LocKeys.ErrorIncompleteClipboardPair));
                    NoteFileTransfer.Paste(file, destinationPath, data.NotePair[0] == 1);
                    return;
                }
                PasteFile(file, destinationPath, cut, suppressUi: reportError != null);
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
                {
                    Log.ZLogError(ex, $"Could not paste {file}");
                    MainWindow.Instance?.SetStatus(ex.Message);
                }
                if (notePair)
                    return;
            }
        }
    }

    private static void PasteFile(string source, string destinationPath, bool cut, bool suppressUi)
    {
        source = Path.GetFullPath(source);
        destinationPath = Path.GetFullPath(destinationPath);
        var dest = Path.Combine(destinationPath, Path.GetFileName(source));
        if (Path.Exists(dest))
            throw new IOException(Localizer.Get(LocKeys.ErrorDestAlreadyExists, dest));
        Operate(cut ? FO_MOVE : FO_COPY, [source], destinationPath, suppressUi);
    }

    private const uint FO_MOVE = 1;
    private const uint FO_COPY = 2;
    private const uint FO_DELETE = 3;
    private const ushort FOF_SILENT = 0x0004;
    private const ushort FOF_NOCONFIRMATION = 0x0010;
    private const ushort FOF_ALLOWUNDO = 0x0040;
    private const ushort FOF_NOERRORUI = 0x0400;

    public static bool Recycle(string[] paths) => Operate(FO_DELETE, paths, null, suppressUi: false);

    private static bool Operate(uint operation, IEnumerable<string> paths, string? destination, bool suppressUi)
    {
        var fullPaths = paths.Select(Path.GetFullPath);
        var fullDest = destination == null ? null : Path.GetFullPath(destination);
        fixed (char* from = string.Join('\0', fullPaths) + "\0\0")
        fixed (char* to = fullDest == null ? null : fullDest + "\0\0")
        {
            ushort flags = FOF_ALLOWUNDO;
            if (operation == FO_DELETE) flags |= FOF_NOCONFIRMATION;
            if (suppressUi) flags |= FOF_SILENT | FOF_NOCONFIRMATION | FOF_NOERRORUI;
            var request = new FileOperation
            {
                Owner = suppressUi ? 0 : Owner,
                Operation = operation,
                From = from,
                To = to,
                Flags = flags,
            };
            int error = SHFileOperationW(&request);
            if (request.Aborted != 0) return false;
            if (error != 0) throw new IOException(Localizer.Get(LocKeys.ErrorShellOperationFailed, error));
            return true;
        }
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

    [StructLayout(LayoutKind.Sequential)]
    private struct FileOperation
    {
        public nint Owner;
        public uint Operation;
        public char* From;
        public char* To;
        public ushort Flags;
        public int Aborted;
        public nint Mappings, ProgressTitle;
    }

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("shell32")] private static partial int SHFileOperationW(FileOperation* op);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("shell32")] private static partial uint DragQueryFileW(nint drop, uint index, char* name, uint size);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32", StringMarshalling = StringMarshalling.Utf16)] private static partial uint RegisterClipboardFormatW(string name);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32", SetLastError = true)] private static partial int OpenClipboard(nint owner);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32")] private static partial int CloseClipboard();
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32", SetLastError = true)] private static partial int EmptyClipboard();
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32", SetLastError = true)] private static partial nint SetClipboardData(uint format, nint handle);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32")] private static partial nint GetClipboardData(uint format);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("kernel32", SetLastError = true)] private static partial nint GlobalAlloc(uint flags, nuint size);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("kernel32", SetLastError = true)] private static partial nint GlobalLock(nint handle);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("kernel32")] private static partial int GlobalUnlock(nint handle);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("kernel32")] private static partial nint GlobalFree(nint handle);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("kernel32")] private static partial nuint GlobalSize(nint handle);
}
