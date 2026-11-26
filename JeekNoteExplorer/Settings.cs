global using static JeekNoteExplorer.SettingsSingletonContainer;
using JeekTools;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using ZLogger;

namespace JeekNoteExplorer;

/// <summary>
///     Machine-bound settings, always stored under %LocalAppData%\JeekNoteExplorer\Config.
/// </summary>
class MachineSettings
{
    public StorageLocation StorageLocation { get; set; } = StorageLocation.UserDirectory;
    public string? CustomStoragePath { get; set; }
    public string NoteFolder { get; set; } = "";
}

/// <summary>
///     Roaming user preferences, stored in the Config folder of the active storage mode
///     (AppData / portable / custom).
/// </summary>
class RoamingSettings
{
    public string WakeUpKey { get; set; } = "Alt+`";
}

/// <summary>
///     Merged settings model plus the storage service: loading, saving with a three-way
///     merge (multiple instances never lose each other's changes), storage-mode switching,
///     and a watcher that reloads roaming settings changed outside the app.
/// </summary>
class AppSettings
{
    public static readonly string ExePath = Application.ExecutablePath;
    public static readonly string AppName = Path.GetFileNameWithoutExtension(ExePath);
    public static readonly string ExeDirectory = Path.GetDirectoryName(ExePath)!;
    public static readonly string NewFilesDirectory = Path.Combine(ExeDirectory, "NewFiles");

    private string _noteFolder = "";

    public string NoteFolder
    {
        get => _noteFolder;
        set
        {
            if (_noteFolder == value)
                return;

            _noteFolder = value;
            RootFolder.Root.FullPath = value;
            RootFolder.Refresh();
        }
    }

    public StorageLocation StorageLocation { get; set; } = StorageLocation.UserDirectory;

    public string? CustomStoragePath { get; set; }

    public string WakeUpKey { get; set; } = "Alt+`";

    private const string RunRegistryKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";

    // Registry-backed and intentionally absent from MachineSettings/RoamingSettings,
    // so it is never serialized to disk.
    public bool StartWithSystem
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunRegistryKey);
            var command = key?.GetValue(AppName) as string;
            return string.Equals(command?.Trim('"'), ExePath, StringComparison.OrdinalIgnoreCase);
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunRegistryKey);
            if (value)
                key.SetValue(AppName, $"\"{ExePath}\"");
            else if (StartWithSystem)
                key.DeleteValue(AppName);
        }
    }

    #region Storage service

    private static readonly ILogger Log = LogManager.CreateLogger(nameof(AppSettings));

    private static readonly SettingsStorage Storage = new(AppName);

    // Settings file from before the split storage scheme, adopted once on first run.
    private static readonly string LegacySettingsPath = Path.Combine(Storage.LocalDir, "Settings.json");

    private static MachineSettings _baseMachine = new();
    private static RoamingSettings _baseRoaming = new();
    private static string _lastRoamingPath = "";

    public static bool IsPortable => Storage.IsPortable;

    public static StorageLocation EffectiveStorageLocation =>
        Storage.ResolveEffectiveLocation(Settings.StorageLocation);

    public static string RoamingConfigDir =>
        Storage.ResolveConfigRoot(EffectiveStorageLocation, Settings.CustomStoragePath);

    public static string RoamingSettingsPath =>
        Storage.ResolveSettingsPath(EffectiveStorageLocation, Settings.CustomStoragePath);

    public static void Load()
    {
        if (!JsonSettingsFile.TryLoad(Storage.MachineSettingsPath, out MachineSettings machine))
            JsonSettingsFile.TryLoad(LegacySettingsPath, out machine);
        Normalize(machine);

        var roamingPath = Storage.ResolveSettingsPath(
            Storage.ResolveEffectiveLocation(machine.StorageLocation),
            machine.CustomStoragePath);
        if (!JsonSettingsFile.TryLoad(roamingPath, out RoamingSettings roaming))
            JsonSettingsFile.TryLoad(LegacySettingsPath, out roaming);
        Normalize(roaming);

        Settings = Merge(machine, roaming);
        _baseMachine = JsonSettingsFile.Clone(machine);
        _baseRoaming = JsonSettingsFile.Clone(roaming);
        _lastRoamingPath = roamingPath;

        // First run after the storage upgrade: persist the adopted legacy values.
        if (!File.Exists(Storage.MachineSettingsPath) || !File.Exists(roamingPath))
            Save();
    }

    public static bool Save()
    {
        var machine = ToMachine(Settings);
        var roaming = ToRoaming(Settings);
        if (JsonSettingsFile.TryMergeAndWrite(
                Storage.MachineSettingsPath, _baseMachine, machine, Normalize,
                forceAllLocal: false, out var mergedMachine))
        {
            _baseMachine = JsonSettingsFile.Clone(mergedMachine);
        }
        else
        {
            Log.ZLogError($"Failed to save {Storage.MachineSettingsPath}");
            return false;
        }

        var roamingPath = Storage.ResolveSettingsPath(
            Storage.ResolveEffectiveLocation(mergedMachine.StorageLocation), mergedMachine.CustomStoragePath);
        var roamingPathChanged = !string.Equals(roamingPath, _lastRoamingPath, StringComparison.OrdinalIgnoreCase);
        if (JsonSettingsFile.TryMergeAndWrite(
                roamingPath, _baseRoaming, roaming, Normalize,
                forceAllLocal: roamingPathChanged && !File.Exists(roamingPath), out var mergedRoaming))
        {
            _baseRoaming = JsonSettingsFile.Clone(mergedRoaming);
            _lastRoamingPath = roamingPath;
        }
        else
        {
            Log.ZLogError($"Failed to save {roamingPath}");
            return false;
        }

        ApplyMerged(mergedMachine, mergedRoaming);
        if (roamingPathChanged)
            StartRoamingWatcher();
        return true;
    }

    /// <summary>
    ///     Switches the roaming storage mode. <paramref name="moveFiles"/> moves the whole
    ///     Config folder to the new location; leaving portable mode requires it, otherwise
    ///     the executable-side Config folder would force portable mode again on next start.
    /// </summary>
    public static bool ChangeStorageLocation(
        StorageLocation newLocation, string? customPath, bool moveFiles, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(customPath))
            customPath = null;
        if (newLocation == StorageLocation.CustomDirectory && customPath == null)
        {
            error = "Custom folder is not specified.";
            return false;
        }

        var oldRoot = RoamingConfigDir;
        var newRoot = Storage.ResolveConfigRoot(newLocation, customPath);

        try
        {
            if (!Path.IsPathFullyQualified(newRoot)
                || string.Equals(Path.GetFullPath(newRoot), Storage.LocalConfigDir, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Choose an absolute folder separate from machine settings.");
            if (newLocation != StorageLocation.ProgramDirectory && string.Equals(
                    Path.GetFullPath(newRoot), Storage.ProgramConfigDir, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("The Config folder beside the executable uses portable mode.");
            if (!string.Equals(
                    Path.GetFullPath(oldRoot), Path.GetFullPath(newRoot),
                    StringComparison.OrdinalIgnoreCase))
            {
                if (moveFiles)
                    SettingsStorage.MoveConfigRoot(oldRoot, newRoot);
                else
                    Directory.CreateDirectory(newRoot);
            }
        }
        catch (Exception ex)
        {
            Log.ZLogError(ex, $"Failed to move Config from {oldRoot} to {newRoot}");
            error = ex.Message;
            return false;
        }

        Settings.StorageLocation = newLocation;
        Settings.CustomStoragePath = customPath;
        return true;
    }

    private static AppSettings Merge(MachineSettings machine, RoamingSettings roaming)
    {
        var settings = new AppSettings
        {
            StorageLocation = machine.StorageLocation,
            CustomStoragePath = machine.CustomStoragePath,
            WakeUpKey = roaming.WakeUpKey,
        };
        // Raw write: applying the note folder (RootFolder refresh) is the caller's call.
        settings._noteFolder = machine.NoteFolder;
        return settings;
    }

    private static MachineSettings ToMachine(AppSettings settings) => new()
    {
        StorageLocation = settings.StorageLocation,
        CustomStoragePath = settings.CustomStoragePath,
        NoteFolder = settings.NoteFolder,
    };

    private static RoamingSettings ToRoaming(AppSettings settings) => new()
    {
        WakeUpKey = settings.WakeUpKey,
    };

    private static void Normalize(MachineSettings settings)
    {
        settings.StorageLocation = Storage.NormalizeLocation(settings.StorageLocation);
        if (string.IsNullOrWhiteSpace(settings.CustomStoragePath))
            settings.CustomStoragePath = null;
        if (settings.StorageLocation == StorageLocation.CustomDirectory && settings.CustomStoragePath == null)
            settings.StorageLocation = StorageLocation.UserDirectory;
        if (settings.StorageLocation == StorageLocation.ProgramDirectory && !Storage.ProgramConfigRootExists())
            settings.StorageLocation = StorageLocation.UserDirectory;
        settings.NoteFolder = settings.NoteFolder?.Trim() ?? "";
    }

    private static void Normalize(RoamingSettings settings)
    {
        if (Hotkey.Parse(settings.WakeUpKey ?? "").KeyCode == Keys.None)
            settings.WakeUpKey = "Alt+`";
    }

    private static void ApplyMerged(MachineSettings machine, RoamingSettings roaming)
    {
        var oldWakeUpKey = Settings.WakeUpKey;

        Settings.StorageLocation = machine.StorageLocation;
        Settings.CustomStoragePath = machine.CustomStoragePath;
        Settings.NoteFolder = machine.NoteFolder;
        Settings.WakeUpKey = roaming.WakeUpKey;

        if (Settings.WakeUpKey != oldWakeUpKey)
            MainForm.Instance?.RegisterWakeUpHotkey(Hotkey.Parse(Settings.WakeUpKey));
    }

    #endregion

    #region Roaming config watcher

    private static FileSystemWatcher? _roamingWatcher;
    private static readonly System.Windows.Forms.Timer ReloadTimer = new() { Interval = 10000 };

    static AppSettings() => ReloadTimer.Tick += (_, _) =>
    {
        ReloadTimer.Stop();
        var path = RoamingSettingsPath;
        if (!JsonSettingsFile.TryLoad(path, out RoamingSettings roaming))
            return;
        Normalize(roaming);
        if (roaming.WakeUpKey == _baseRoaming.WakeUpKey)
            return;
        Log.ZLogInformation($"Reloading changed roaming settings from {path}");
        _baseRoaming = JsonSettingsFile.Clone(roaming);
        ApplyMerged(ToMachine(Settings), roaming);
    };

    public static void StopRoamingWatcher()
    {
        _roamingWatcher?.Dispose();
        _roamingWatcher = null;
        ReloadTimer.Stop();
    }

    public static void StartRoamingWatcher()
    {
        StopRoamingWatcher();
        var path = RoamingSettingsPath;
        try
        {
            var dir = Path.GetDirectoryName(path)!;
            Directory.CreateDirectory(dir);
            _roamingWatcher = new FileSystemWatcher(dir, Path.GetFileName(path))
            {
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size,
                SynchronizingObject = MainForm.Instance,
            };
            _roamingWatcher.Created += OnRoamingFileChanged;
            _roamingWatcher.Changed += OnRoamingFileChanged;
            _roamingWatcher.Renamed += OnRoamingFileChanged;
            _roamingWatcher.EnableRaisingEvents = true;
        }
        catch (Exception ex)
        {
            Log.ZLogWarning(ex, $"Could not watch roaming settings {path}");
        }
    }

    private static void OnRoamingFileChanged(object sender, FileSystemEventArgs e)
    {
        if (sender != _roamingWatcher)
            return;
        ReloadTimer.Stop();
        ReloadTimer.Start();
    }

    #endregion
}

static class SettingsSingletonContainer
{
    public static AppSettings Settings { get; set; } = new();
}
