using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.Win32.Input;
using JeekTools;
using JeekTools.Update;
using Microsoft.Extensions.Logging;
using ZLogger;

namespace JeekNoteExplorer;

sealed partial class MainWindow
{
    private static readonly ILogger Log = LogManager.CreateLogger(nameof(MainWindow));

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32", SetLastError = true)] private static partial int RegisterHotKey(nint hwnd, int id, uint modifiers, uint key);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32")] private static partial int UnregisterHotKey(nint hwnd, int id);
    private string? _registeredHotkey;
    private int _hotkeyId;
    private nint _hwnd;

    internal string? RegisteredWakeUpHotkey => _hotkeyId == 0 ? null : _registeredHotkey;

    public bool RegisterWakeUpHotkey(string? text)
    {
        _hwnd = this.TryGetPlatformHandle()?.Handle ?? _hwnd;
        if (string.IsNullOrWhiteSpace(text))
        {
            if (_hotkeyId != 0 && _hwnd != 0) UnregisterHotKey(_hwnd, _hotkeyId);
            _hotkeyId = 0;
            _registeredHotkey = null;
            _hotkeyError = null;
            UpdateStatus();
            return true;
        }
        var hotkey = Hotkey.Parse(text);
        var name = hotkey.ToString();
        if (_hotkeyId != 0 && _registeredHotkey == name)
        {
            _hotkeyError = null;
            UpdateStatus();
            return true;
        }
        var key = (uint)KeyInterop.VirtualKeyFromKey(hotkey.KeyCode);
        if (hotkey.KeyCode == Key.None || key == 0)
        {
            _hotkeyError = $"Shortcut unavailable: {text}";
            UpdateStatus();
            return false;
        }
        var id = _hotkeyId == 1 ? 2 : 1;
        if (_hwnd == 0 || RegisterHotKey(_hwnd, id, hotkey.Modifiers | 0x4000, key) == 0)
        {
            var error = new Win32Exception(Marshal.GetLastWin32Error());
            Log.ZLogWarning(error, $"Could not register hotkey {name}");
            _hotkeyError = $"Shortcut unavailable: {name}";
            UpdateStatus();
            return false;
        }
        if (_hotkeyId != 0) UnregisterHotKey(_hwnd, _hotkeyId);
        _hotkeyError = null;
        _hotkeyId = id;
        _registeredHotkey = name;
        UpdateStatus();
        return true;
    }

    private nint WndProc(nint hwnd, uint message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == 0x0312 && _hotkeyId != 0 && wParam == _hotkeyId)
        {
            handled = true;
            ShowApp();
        }
        return 0;
    }

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMinutes(1) };
    private DateTime _lastCheck = DateTime.UtcNow;
    private bool _checking;
    private static readonly string Local = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JeekNoteExplorer");
    private static readonly string Stage = Path.Combine(Local, "Update");
    private static readonly string Pending = Path.Combine(Stage, "pending.txt");
    private readonly AppUpdateClient _updates = new(new UpdateOptions
    {
        Sources = UpdateSources.ForGitHubAndCnb("tifish/JeekNoteExplorer", "tifish-dev/JeekNoteExplorer",
            "latest", "latest.json", "JeekNoteExplorer-win-x64.zip"),
        AppExeName = "JeekNoteExplorer.exe",
        StagingRoot = Stage,
        PreferredSourceCachePath = Path.Combine(Local, "update-source.json"),
        UserAgent = $"JeekNoteExplorer/{UpdateVersion.ReadEntryAssemblyMajor()}",
#if DEBUG
        Disabled = true,
#endif
    });

    private void StartUpdates()
    {
        if (_updates.IsDevVersion) return;
        try
        {
            if (!File.Exists(Pending) || !int.TryParse(File.ReadLines(Pending).FirstOrDefault(), out var pending)
                || pending <= _updates.CurrentVersion)
                _updates.CleanUp(AppContext.BaseDirectory);
        }
        catch (Exception ex) { _status.Text = ex.Message; }
        _timer.Tick += (_, _) =>
        {
            if (Settings.UpdateHours > 0 && (DateTime.UtcNow - _lastCheck).TotalHours >= Settings.UpdateHours)
                CheckUpdates(false);
        };
        _timer.Start();
        if (Settings.CheckAtStartup) CheckUpdates(false);
    }

    public async void CheckUpdates(bool manual) => await CheckUpdatesAsync(manual);

    internal async Task CheckUpdatesAsync(bool manual)
    {
        if (_checking) return;
        _checking = true;
        _lastCheck = DateTime.UtcNow;
        try
        {
            if (_updates.IsDevVersion)
            {
                if (manual) await Dialog.Ask(SettingsDialog ?? (Window)this,
                    "Updates are disabled for development builds.", "OK", null,
                    title: "Updates", kind: DialogKind.Info);
                return;
            }
            var check = await _updates.CheckAsync();
            if (check == null)
            {
                if (manual) await Dialog.Ask(SettingsDialog ?? (Window)this,
                    "Jeek Note is up to date.", "OK", null,
                    title: "Up to Date", kind: DialogKind.Info);
                return;
            }
            var exe = await PrepareUpdate(check);
            ShowApp();
            if (await Dialog.Ask(SettingsDialog ?? (Window)this,
                $"Install {check.Manifest.DisplayVersion} and restart Jeek Note?", "Restart", "Later",
                title: "Update Available", kind: DialogKind.Info) != true) return;
            SyncSelectedNotePathToSettings();
            AppSettings.Save();
            _updates.LaunchApplyUpdate(exe, AppContext.BaseDirectory);
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                desktop.Shutdown();
        }
        catch (Exception ex)
        {
            SetStatus(ex.Message, StatusLevel.Error);
            if (manual) await Dialog.Ask(SettingsDialog ?? (Window)this, ex.Message, "OK", null,
                title: "Update Failed", kind: DialogKind.Warning);
        }
        finally { _checking = false; }
    }

    private async Task<string> PrepareUpdate(UpdateCheckResult check)
    {
        var release = check.Manifest;
        if (release.Sha256 is not { Length: 64 } hash || release.FileName != "JeekNoteExplorer-win-x64.zip")
            throw new InvalidDataException("Invalid update manifest.");

        // Reuse a deferred package only while its release and staged files are unchanged.
        var directory = Path.Combine(Stage, "new");
        var exe = Path.Combine(directory, "JeekNoteExplorer.exe");
        var identity = $"{release.Version}\n{hash}\n";
        if (File.Exists(Pending) && File.Exists(exe) &&
            await File.ReadAllTextAsync(Pending) == identity + await Fingerprint(directory))
            return exe;

        await _updates.DownloadAndStageAsync(check);
        if (!File.Exists(exe) || !File.Exists(Path.Combine(directory, "JeekNoteExplorerMcp.exe")))
            throw new InvalidDataException("Incomplete update package.");
        await File.WriteAllTextAsync(Pending, identity + await Fingerprint(directory));
        return exe;
    }

    private static async Task<string> Fingerprint(string directory)
    {
        var files = new List<string>();
        foreach (var file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            await using var stream = File.OpenRead(file);
            var hash = await SHA256.HashDataAsync(stream).ConfigureAwait(false);
            files.Add(Path.GetRelativePath(directory, file) + " " + Convert.ToHexString(hash));
        }
        return string.Join('\n', files);
    }

    public void Stop()
    {
        _timer.Stop();
        if (_hotkeyId != 0 && _hwnd != 0) UnregisterHotKey(_hwnd, _hotkeyId);
        _hotkeyId = 0;
    }
}
