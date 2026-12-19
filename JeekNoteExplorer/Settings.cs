global using static JeekNoteExplorer.SettingsSingletonContainer;
using System.Globalization;
using System.Text.Json.Serialization;
using Avalonia.Input;
using Avalonia.Threading;
using Jeek.Avalonia.Localization;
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
    public string SelectedNotePath { get; set; } = "";
}

/// <summary>
///     Roaming user preferences, stored in the Config folder of the active storage mode
///     (AppData / portable / custom).
/// </summary>
class RoamingSettings
{
    public bool CheckAtStartup { get; set; } = true;
    public bool AutoUpdate { get; set; } = true;
    public int UpdateHours { get; set; } = 24;
    public string WakeUpKey { get; set; } = "Alt+`";
    public string Language { get; set; } = "";
}

/// <summary>
///     Merged settings model plus the storage service: loading, saving with a three-way
///     merge (multiple instances never lose each other's changes), storage-mode switching,
///     and a watcher that reloads roaming settings changed outside the app.
/// </summary>
class AppSettings
{
    public static readonly string ExePath = Environment.ProcessPath!;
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

    public string SelectedNotePath { get; set; } = "";

    public bool CheckAtStartup { get; set; } = true;
    public bool AutoUpdate { get; set; } = true;
    public int UpdateHours { get; set; } = 24;
    public string WakeUpKey { get; set; } = "Alt+`";
    public string Language { get; set; } = "";

    public static string ResolveEffectiveLanguage(string? language)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            var ui = CultureInfo.CurrentUICulture.Name;
            if (string.IsNullOrEmpty(ui))
                ui = CultureInfo.CurrentCulture.Name;
            return ui.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? "zh" : "en";
        }
        return language.Trim();
    }

    public static void ApplyLanguage(string? language)
    {
        var target = ResolveEffectiveLanguage(language);
        if (!Localizer.Languages.Contains(target, StringComparer.OrdinalIgnoreCase))
            target = Localizer.FallbackLanguage;
        Localizer.Language = target;
    }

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

    private static string MachineSettingsPath
    {
        get
        {
#if DEBUG
            var overridePath = Environment.GetEnvironmentVariable("JEEKNOTE_DEBUG_MACHINE_SETTINGS");
            if (!string.IsNullOrWhiteSpace(overridePath))
                return Path.GetFullPath(overridePath);
#endif
            return Storage.MachineSettingsPath;
        }
    }

    public static string SavedNoteFolder => _baseMachine.NoteFolder;

    public static bool IsPortable => Storage.IsPortable;

    public static StorageLocation EffectiveStorageLocation =>
        Storage.ResolveEffectiveLocation(Settings.StorageLocation);

    public static string RoamingConfigDir =>
        Storage.ResolveConfigRoot(EffectiveStorageLocation, Settings.CustomStoragePath);

    public static string RoamingSettingsPath =>
        Storage.ResolveSettingsPath(EffectiveStorageLocation, Settings.CustomStoragePath);

    public static string NormalizeRelativePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return "";
        var normalized = path.Trim()
            .Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar)
            .TrimEnd(Path.DirectorySeparatorChar);
        if (normalized.Length == 0 || normalized == "." || Path.IsPathRooted(normalized))
            return "";
        var segments = normalized.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0 || segments.Any(s => s is "." or ".."))
            return "";
        return string.Join(Path.DirectorySeparatorChar, segments);
    }

    public static void Load()
    {
        var machinePath = MachineSettingsPath;
        var hasMachineOverride = !string.Equals(machinePath, Storage.MachineSettingsPath, StringComparison.OrdinalIgnoreCase);
        if (!JsonSettingsFile.TryLoad(machinePath, SettingsJson.Default.MachineSettings, out MachineSettings machine) && !hasMachineOverride)
            JsonSettingsFile.TryLoad(LegacySettingsPath, SettingsJson.Default.MachineSettings, out machine);
        Normalize(machine);

        var roamingPath = Storage.ResolveSettingsPath(
            Storage.ResolveEffectiveLocation(machine.StorageLocation),
            machine.CustomStoragePath);
        if (!JsonSettingsFile.TryLoad(roamingPath, SettingsJson.Default.RoamingSettings, out RoamingSettings roaming))
            JsonSettingsFile.TryLoad(LegacySettingsPath, SettingsJson.Default.RoamingSettings, out roaming);
        Normalize(roaming);

        Settings = Merge(machine, roaming);
        _baseMachine = JsonSettingsFile.Clone(machine, SettingsJson.Default.MachineSettings);
        _baseRoaming = JsonSettingsFile.Clone(roaming, SettingsJson.Default.RoamingSettings);
        _lastRoamingPath = roamingPath;

        // First run after the storage upgrade: persist the adopted legacy values.
        if (!hasMachineOverride && (!File.Exists(machinePath) || !File.Exists(roamingPath)))
            Save();
    }

    public static bool Save()
    {
        var machinePath = MachineSettingsPath;
        var machine = ToMachine(Settings);
        var roaming = ToRoaming(Settings);

        if (JsonSettingsFile.TryMergeAndWrite(
                machinePath, _baseMachine, machine, Normalize,
                forceAllLocal: false, SettingsJson.Default.MachineSettings, out var mergedMachine))
        {
            _baseMachine = JsonSettingsFile.Clone(mergedMachine, SettingsJson.Default.MachineSettings);
        }
        else
        {
            Log.ZLogError($"Failed to save {machinePath}");
            return false;
        }

        var roamingPath = Storage.ResolveSettingsPath(
            Storage.ResolveEffectiveLocation(mergedMachine.StorageLocation),
            mergedMachine.CustomStoragePath);
        var roamingPathChanged = !string.Equals(roamingPath, _lastRoamingPath, StringComparison.OrdinalIgnoreCase);

        if (JsonSettingsFile.TryMergeAndWrite(
                roamingPath, _baseRoaming, roaming, Normalize,
                forceAllLocal: roamingPathChanged && !File.Exists(roamingPath), SettingsJson.Default.RoamingSettings, out var mergedRoaming))
        {
            _baseRoaming = JsonSettingsFile.Clone(mergedRoaming, SettingsJson.Default.RoamingSettings);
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

    public static bool SaveSelectedNotePath(string? relativePath)
    {
        var normalized = NormalizeRelativePath(relativePath);
        Settings.SelectedNotePath = normalized;

        var machinePath = MachineSettingsPath;
        if (string.Equals(_baseMachine.SelectedNotePath, normalized, StringComparison.Ordinal)
            && File.Exists(machinePath))
            return true;

        var local = JsonSettingsFile.Clone(_baseMachine, SettingsJson.Default.MachineSettings);
        local.SelectedNotePath = normalized;
        if (!JsonSettingsFile.TryMergeAndWrite(
                machinePath, _baseMachine, local, Normalize,
                forceAllLocal: false, SettingsJson.Default.MachineSettings, out var mergedMachine))
        {
            Log.ZLogError($"Failed to save selected note path to {machinePath}");
            return false;
        }

        _baseMachine = JsonSettingsFile.Clone(mergedMachine, SettingsJson.Default.MachineSettings);
        Settings.SelectedNotePath = mergedMachine.SelectedNotePath;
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
            error = Localizer.Get(LocKeys.ErrorCustomFolderNotSpecified);
            return false;
        }

        var oldRoot = RoamingConfigDir;
        var newRoot = Storage.ResolveConfigRoot(newLocation, customPath);

        try
        {
            if (!Path.IsPathFullyQualified(newRoot)
                || string.Equals(Path.GetFullPath(newRoot), Path.GetFullPath(Storage.LocalConfigDir), StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException(Localizer.Get(LocKeys.ErrorSeparateConfigFolder));
            if (newLocation != StorageLocation.ProgramDirectory && string.Equals(
                    Path.GetFullPath(newRoot), Path.GetFullPath(Storage.ProgramConfigDir), StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException(Localizer.Get(LocKeys.ErrorPortableConfigFolder));
            if (IsPortable && newLocation != StorageLocation.ProgramDirectory && !moveFiles)
                throw new IOException(Localizer.Get(LocKeys.ErrorMoveToLeavePortable));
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
            SelectedNotePath = machine.SelectedNotePath,
            WakeUpKey = roaming.WakeUpKey,
            UpdateHours = roaming.UpdateHours,
            CheckAtStartup = roaming.CheckAtStartup,
            AutoUpdate = roaming.AutoUpdate,
            Language = roaming.Language,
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
        SelectedNotePath = settings.SelectedNotePath,
    };

    private static RoamingSettings ToRoaming(AppSettings settings) => new()
    {
        WakeUpKey = settings.WakeUpKey,
        UpdateHours = settings.UpdateHours,
        CheckAtStartup = settings.CheckAtStartup,
        AutoUpdate = settings.AutoUpdate,
        Language = settings.Language,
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
        settings.SelectedNotePath = NormalizeRelativePath(settings.SelectedNotePath);
    }

    private static void Normalize(RoamingSettings settings)
    {
        if (Hotkey.Parse(settings.WakeUpKey ?? "").KeyCode == Key.None)
            settings.WakeUpKey = "Alt+`";
        settings.Language = settings.Language?.Trim() ?? "";
    }

    private static void ApplyMerged(MachineSettings machine, RoamingSettings roaming)
    {
        var oldWakeUpKey = Settings.WakeUpKey;
        var oldLanguage = Settings.Language;

        Settings.StorageLocation = machine.StorageLocation;
        Settings.CustomStoragePath = machine.CustomStoragePath;
        Settings.NoteFolder = machine.NoteFolder;
        Settings.SelectedNotePath = machine.SelectedNotePath;
        Settings.WakeUpKey = roaming.WakeUpKey;
        Settings.UpdateHours = roaming.UpdateHours;
        Settings.CheckAtStartup = roaming.CheckAtStartup;
        Settings.AutoUpdate = roaming.AutoUpdate;
        Settings.Language = roaming.Language;

        if (Settings.WakeUpKey != oldWakeUpKey)
            MainWindow.Instance?.RegisterWakeUpHotkey(Settings.WakeUpKey);
        if (!string.Equals(Settings.Language, oldLanguage, StringComparison.OrdinalIgnoreCase))
            ApplyLanguage(Settings.Language);
    }

    #endregion

    #region Roaming config watcher

    private static FileSystemWatcher? _roamingWatcher;
    private static readonly DispatcherTimer ReloadTimer = new() { Interval = TimeSpan.FromSeconds(10) };

    static AppSettings() => ReloadTimer.Tick += (_, _) =>
    {
        ReloadTimer.Stop();
        var path = RoamingSettingsPath;
        if (!JsonSettingsFile.TryLoad(path, SettingsJson.Default.RoamingSettings, out RoamingSettings roaming))
            return;
        Normalize(roaming);
        if (JsonSettingsFile.Serialize(roaming, SettingsJson.Default.RoamingSettings)
            == JsonSettingsFile.Serialize(_baseRoaming, SettingsJson.Default.RoamingSettings))
            return;
        Log.ZLogInformation($"Reloading changed roaming settings from {path}");
        _baseRoaming = JsonSettingsFile.Clone(roaming, SettingsJson.Default.RoamingSettings);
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
        Dispatcher.UIThread.Post(() =>
        {
            if (sender != _roamingWatcher)
                return;
            ReloadTimer.Stop();
            ReloadTimer.Start();
        });
    }

    #endregion
}

static class SettingsSingletonContainer
{
    public static AppSettings Settings { get; set; } = new();
}

[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(MachineSettings))]
[JsonSerializable(typeof(RoamingSettings))]
partial class SettingsJson : JsonSerializerContext;
