using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.Win32.Input;
using Jeek.Avalonia.Localization;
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
            _hotkeyErrorKey = null;
            UpdateStatus();
            return true;
        }
        var hotkey = Hotkey.Parse(text);
        var name = hotkey.ToString();
        if (_hotkeyId != 0 && _registeredHotkey == name)
        {
            _hotkeyErrorKey = null;
            UpdateStatus();
            return true;
        }
        var key = (uint)KeyInterop.VirtualKeyFromKey(hotkey.KeyCode);
        if (hotkey.KeyCode == Key.None || key == 0)
        {
            _hotkeyErrorKey = text;
            UpdateStatus();
            return false;
        }
        var id = _hotkeyId == 1 ? 2 : 1;
        if (_hwnd == 0 || RegisterHotKey(_hwnd, id, hotkey.Modifiers | 0x4000, key) == 0)
        {
            var error = new Win32Exception(Marshal.GetLastWin32Error());
            Log.ZLogWarning(error, $"Could not register hotkey {name}");
            _hotkeyErrorKey = name;
            UpdateStatus();
            return false;
        }
        if (_hotkeyId != 0) UnregisterHotKey(_hwnd, _hotkeyId);
        _hotkeyErrorKey = null;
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
    private Task _updateCheck = Task.CompletedTask;
    private bool _manualCheck;
    private static readonly string Local = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JeekNoteExplorer");
    private static readonly string Stage = Path.Combine(Local, "Update");
    private static readonly string Pending = Path.Combine(Stage, "pending.txt");
    private static readonly IReadOnlyList<UpdateSource> Sources = UpdateSources.ForGitHubAndCnb(
        "tifish/JeekNoteExplorer", "tifish-dev/JeekNoteExplorer", "latest", "latest.json", "JeekNoteExplorer-win-x64.zip");
    private readonly AppUpdateClient _updates = CreateUpdateClient(Sources, Stage, Path.Combine(Local, "update-source.json"));

    private static AppUpdateClient CreateUpdateClient(IReadOnlyList<UpdateSource> sources, string stage,
        string? cachePath = null) => new(new UpdateOptions
    {
        Sources = sources,
        AppExeName = "JeekNoteExplorer.exe",
        StagingRoot = stage,
        PreferredSourceCachePath = cachePath,
        UserAgent = $"JeekNoteExplorer/{UpdateVersion.ReadEntryAssemblyMajor()}",
        ManifestTimeout = TimeSpan.FromSeconds(8),
        ManifestRetryDelays = [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(3)],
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
                _ = CheckUpdatesAsync(false);
        };
        _timer.Start();
        if (Settings.CheckAtStartup) _ = CheckUpdatesAsync(false);
    }

    internal Task CheckUpdatesAsync(bool manual)
    {
        // A manual check during startup should wait for the same request and show its result.
        if (!_updateCheck.IsCompleted)
        {
            _manualCheck |= manual;
            return _updateCheck;
        }
        _manualCheck = manual;
        return _updateCheck = RunUpdateCheckAsync();
    }

    private async Task RunUpdateCheckAsync()
    {
        _lastCheck = DateTime.UtcNow;
        try
        {
            if (_updates.IsDevVersion)
            {
                if (_manualCheck) await Dialog.Ask(SettingsDialog ?? (Window)this,
                    Localizer.Get(LocKeys.UpdatesDevDisabled), Localizer.Get(LocKeys.Ok), null,
                    title: Localizer.Get(LocKeys.UpdatesDialogTitle), kind: DialogKind.Info);
                return;
            }
            var check = await _updates.CheckAsync();
            if (check == null)
            {
                if (_manualCheck) await Dialog.Ask(SettingsDialog ?? (Window)this,
                    Localizer.Get(LocKeys.UpdatesUpToDateMessage), Localizer.Get(LocKeys.Ok), null,
                    title: Localizer.Get(LocKeys.UpdatesUpToDateTitle), kind: DialogKind.Info);
                return;
            }
            var exe = await PrepareUpdate(check);
            if (!_manualCheck && Settings.AutoUpdate)
            {
                if (SettingsDialog != null) return;
            }
            else
            {
                ShowApp();
                if (await Dialog.Ask(SettingsDialog ?? (Window)this,
                    Localizer.Get(LocKeys.UpdatesAvailableMessage, check.Manifest.DisplayVersion),
                    Localizer.Get(LocKeys.UpdatesRestart), Localizer.Get(LocKeys.UpdatesLater),
                    title: Localizer.Get(LocKeys.UpdatesAvailableTitle), kind: DialogKind.Info) != true) return;
            }
            SyncSelectedNotePathToSettings();
            AppSettings.Save();
            _updates.LaunchApplyUpdate(exe, AppContext.BaseDirectory);
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                desktop.Shutdown();
        }
        catch (Exception ex)
        {
            var reason = ex is HttpRequestException ? ex.Message : ex.GetType().Name;
            Log.ZLogWarning($"Update check failed: {reason}");
            SetStatus(ex.Message, StatusLevel.Error);
            if (_manualCheck) await Dialog.Ask(SettingsDialog ?? (Window)this, ex.Message, Localizer.Get(LocKeys.Ok), null,
                title: Localizer.Get(LocKeys.UpdatesFailedTitle), kind: DialogKind.Warning);
        }
    }

    private async Task<string> PrepareUpdate(UpdateCheckResult check)
    {
        var release = check.Manifest;
        ValidateManifest(release);

        // Reuse a deferred package only while its release and staged files are unchanged.
        var directory = Path.Combine(Stage, "new");
        var exe = Path.Combine(directory, "JeekNoteExplorer.exe");
        var identity = $"{release.Version}\n{release.Sha256}\n";
        if (File.Exists(Pending) && File.Exists(exe) &&
            await File.ReadAllTextAsync(Pending) == identity + await Fingerprint(directory))
            return exe;

        await StagePackage(_updates, check, directory);
        await File.WriteAllTextAsync(Pending, identity + await Fingerprint(directory));
        return exe;
    }

    private static void ValidateManifest(ReleaseManifest release)
    {
        if (release.Sha256 is not { Length: 64 } hash || !hash.All(Uri.IsHexDigit)
            || release.FileName != "JeekNoteExplorer-win-x64.zip")
            throw new InvalidDataException(Localizer.Get(LocKeys.ErrorInvalidUpdateManifest));
    }

    private static async Task<string> StagePackage(AppUpdateClient client, UpdateCheckResult check, string directory)
    {
        var (_, source) = await client.DownloadAndStageAsync(check);
        if (!File.Exists(Path.Combine(directory, "JeekNoteExplorer.exe")) ||
            !File.Exists(Path.Combine(directory, "JeekNoteExplorerMcp.exe")))
            throw new InvalidDataException(Localizer.Get(LocKeys.ErrorIncompleteUpdatePackage));
        return source.Name;
    }

#if DEBUG
    internal static async Task<string> ProbeUpdates(string? source, bool download)
    {
        var sources = Sources.Where(s => source == null || s.Name.Equals(source, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (sources.Length == 0) throw new ArgumentException("Expected CNB or GitHub.");
        var stage = Directory.CreateTempSubdirectory("JeekNote-update-").FullName;
        try
        {
            var client = CreateUpdateClient(sources, stage);
            var (manifest, winner) = await client.FetchManifestAsync();
            ValidateManifest(manifest);
            var result = $"{winner.Name} v{manifest.Version}";
            if (!download) return result;
            var packageSource = await StagePackage(client, new(manifest, winner, sources), Path.Combine(stage, "new"));
            return $"{result}, verified and staged from {packageSource}";
        }
        finally
        {
            if (Directory.Exists(stage)) Directory.Delete(stage, recursive: true);
        }
    }
#endif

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
        Localizer.LanguageChanged -= OnLanguageChanged;
        _timer.Stop();
        if (_hotkeyId != 0 && _hwnd != 0) UnregisterHotKey(_hwnd, _hotkeyId);
        _hotkeyId = 0;
    }
}
