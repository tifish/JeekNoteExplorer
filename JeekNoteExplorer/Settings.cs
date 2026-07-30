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
            return key?.GetValue(AppName) as string == ExePath;
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunRegistryKey);
            if (value)
                key.SetValue(AppName, ExePath);
            else if (key.GetValue(AppName) != null)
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

    public static void Save()
    {
        var machine = ToMachine(Settings);
        var roaming = ToRoaming(Settings);
        var roamingPath = Storage.ResolveSettingsPath(
            Storage.ResolveEffectiveLocation(machine.StorageLocation),
            machine.CustomStoragePath);
        var roamingPathChanged = !string.Equals(roamingPath, _lastRoamingPath, StringComparison.OrdinalIgnoreCase);

        if (JsonSettingsFile.TryMergeAndWrite(
                Storage.MachineSettingsPath, _baseMachine, machine, Normalize,
                forceAllLocal: false, out var mergedMachine))
        {
            _baseMachine = JsonSettingsFile.Clone(mergedMachine);
        }
        else
        {
            Log.ZLogError($"Failed to save {Storage.MachineSettingsPath}");
        }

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
        }

        ApplyMerged(mergedMachine, mergedRoaming);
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
        Save();
        StartRoamingWatcher();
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
        if (string.IsNullOrWhiteSpace(settings.WakeUpKey))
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
    private static System.Threading.Timer? _reloadTimer;
    private static readonly HashSet<string> _changedFiles = new(StringComparer.OrdinalIgnoreCase);

    // Portable and custom configs can be edited outside the app (synced folders, editors):
    // reload after the directory has been quiet for 10 seconds.
    private static readonly TimeSpan ReloadDelay = TimeSpan.FromSeconds(10);

    public static void StartRoamingWatcher()
    {
        _roamingWatcher?.Dispose();
        _roamingWatcher = null;

        var dir = RoamingConfigDir;
        try
        {
            Directory.CreateDirectory(dir);
            _roamingWatcher = new FileSystemWatcher(dir)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size,
            };
            _roamingWatcher.Created += OnRoamingFileChanged;
            _roamingWatcher.Changed += OnRoamingFileChanged;
            _roamingWatcher.Renamed += OnRoamingFileChanged;
            _roamingWatcher.EnableRaisingEvents = true;
        }
        catch (Exception ex)
        {
            Log.ZLogWarning(ex, $"Could not watch roaming config folder {dir}");
        }
    }

    private static void OnRoamingFileChanged(object sender, FileSystemEventArgs e)
    {
        lock (_changedFiles)
        {
            _changedFiles.Add(e.FullPath);
            _reloadTimer ??= new System.Threading.Timer(_ => OnReloadTimerFired());
            // Reset on every event: reload only after the folder has settled down.
            _reloadTimer.Change(ReloadDelay, Timeout.InfiniteTimeSpan);
        }
    }

    private static void OnReloadTimerFired()
    {
        string[] changed;
        lock (_changedFiles)
        {
            changed = [.. _changedFiles];
            _changedFiles.Clear();
        }

        if (changed.Length == 0)
            return;

        var form = MainForm.Instance;
        if (form == null || !form.IsHandleCreated)
            return;

        form.BeginInvoke(() => ReloadChangedFiles(changed));
    }

    // Only the files that actually changed are reloaded.
    private static void ReloadChangedFiles(IEnumerable<string> changedFiles)
    {
        var settingsPath = RoamingSettingsPath;
        foreach (var file in changedFiles)
        {
            if (!string.Equals(Path.GetFullPath(file), Path.GetFullPath(settingsPath),
                    StringComparison.OrdinalIgnoreCase))
                continue;

            if (!JsonSettingsFile.TryLoad(settingsPath, out RoamingSettings roaming))
                continue;
            Normalize(roaming);
            if (JsonSettingsFile.Serialize(roaming) == JsonSettingsFile.Serialize(_baseRoaming))
                continue;

            Log.ZLogInformation($"Reloading changed roaming settings from {settingsPath}");
            _baseRoaming = JsonSettingsFile.Clone(roaming);
            ApplyMerged(ToMachine(Settings), roaming);
        }
    }

    #endregion
}

static class SettingsSingletonContainer
{
    public static AppSettings Settings { get; set; } = new();
}
