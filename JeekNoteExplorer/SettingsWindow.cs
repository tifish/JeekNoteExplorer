using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using JeekTools;
using JeekTools.Update;
using static JeekNoteExplorer.MainWindow;

namespace JeekNoteExplorer;

sealed class SettingsWindow : Window
{
    private readonly MainWindow _owner;
    private readonly string _initialWakeUpKey = Hotkey.Parse(Settings.WakeUpKey).ToString();
    private readonly TextBox _notes = new() { Name = "noteFolder", Text = Settings.NoteFolder };
    private readonly HotkeyInputBox _hotkey = new() { Name = "wakeUpKey", Text = Settings.WakeUpKey };
    private readonly ComboBox _mode = new()
    {
        Name = "storageMode", ItemsSource = new[] { "Default", "Portable", "Custom" },
        SelectedIndex = (int)AppSettings.EffectiveStorageLocation,
    };
    private readonly TextBox _custom = new() { Name = "customFolder", Text = Settings.CustomStoragePath };
    private readonly CheckBox _startup = new() { Content = "Start with Windows", IsChecked = Settings.StartWithSystem };
    private readonly CheckBox _updates = new() { Content = "Check at startup", IsChecked = Settings.CheckAtStartup };
    private static readonly int[] Intervals = [0, 6, 24, 168];
    private readonly ComboBox _period = new()
    {
        ItemsSource = new[] { "Never", "Every 6 hours", "Daily", "Weekly" },
        SelectedIndex = Math.Max(0, Array.IndexOf(Intervals, Settings.UpdateHours)),
    };
    private readonly TextBlock _error = new() { TextWrapping = TextWrapping.Wrap };

    public SettingsWindow(MainWindow owner)
    {
        _owner = owner;
        Title = "Jeek Note · Settings";
        Icon = owner.Icon;
        Width = 510;
        MinWidth = 420;
        MaxHeight = 690;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var custom = FolderPicker(_custom);
        custom.IsVisible = _mode.SelectedIndex == 2;
        _mode.SelectionChanged += (_, _) => custom.IsVisible = _mode.SelectedIndex == 2;
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right,
            Children = { ButtonFor("Cancel", Close), ButtonFor("Save", SaveSettings) },
        };
        Content = new ScrollViewer
        {
            Content = new StackPanel
            {
                Margin = new(20), Spacing = 8,
                Children =
                {
                    new TextBlock { Text = "Notes folder" }, FolderPicker(_notes),
                    new TextBlock { Text = "Global shortcut" }, _hotkey, _startup,
                    new TextBlock { Text = "Configuration storage" }, _mode, custom,
                    new TextBlock { Text = AppSettings.RoamingConfigDir, TextWrapping = TextWrapping.Wrap },
                    new Separator(),
                    new TextBlock { Text = $"Jeek Note · v{UpdateVersion.ReadEntryAssemblyMajor()}" },
                    _updates, _period, ButtonFor("Check for updates", () => owner.CheckUpdates(true)), _error, buttons,
                },
            },
        };
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
    }

    private Grid FolderPicker(TextBox box)
    {
        var browse = ButtonFor("Browse…", async () =>
        {
            try
            {
                var paths = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions());
                if (paths.FirstOrDefault()?.TryGetLocalPath() is { } path) box.Text = path;
            }
            catch (Exception ex) { _error.Text = ex.Message; }
        });
        Grid.SetColumn(browse, 1);
        return new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 8, Children = { box, browse } };
    }

    private async void SaveSettings()
    {
        var previousRegistration = _owner.RegisteredWakeUpHotkey;
        var previousKey = Settings.WakeUpKey;
        var hotkeyChanged = false;

        void RestoreHotkey()
        {
            if (!hotkeyChanged) return;
            Settings.WakeUpKey = previousKey;
            _owner.RegisterWakeUpHotkey(previousRegistration);
            hotkeyChanged = false;
        }

        try
        {
            var notes = _notes.Text?.Trim() ?? "";
            if (notes.Length != 0 && (!Path.IsPathFullyQualified(notes) || !Directory.Exists(notes)))
                throw new IOException("Choose an existing notes folder.");
            var mode = (StorageLocation)_mode.SelectedIndex;
            var custom = _custom.Text?.Trim();
            if (mode == StorageLocation.CustomDirectory && (string.IsNullOrEmpty(custom) || !Path.IsPathFullyQualified(custom)))
                throw new IOException("Choose a custom storage folder.");

            var hotkey = Hotkey.Parse(_hotkey.Text ?? "");
            var hotkeyText = hotkey.ToString();
            hotkeyChanged = hotkeyText != _initialWakeUpKey;
            if (hotkey.KeyCode == Key.None || (hotkeyChanged && !_owner.RegisterWakeUpHotkey(hotkeyText)))
                throw new IOException("Choose an available shortcut with a main key.");

            if (mode != AppSettings.EffectiveStorageLocation ||
                (mode == StorageLocation.CustomDirectory
                 && !string.Equals(custom ?? "", Settings.CustomStoragePath ?? "", StringComparison.OrdinalIgnoreCase)))
            {
                var portable = AppSettings.IsPortable;
                var move = await Dialog.Ask(this, portable
                    ? "Leaving portable mode requires moving Config. Replace conflicting files at the destination?"
                    : "Move Config and replace conflicting files? Choose Keep to leave the current folder in place.",
                    "Move", portable ? "Cancel" : "Keep");
                if (move == null || (portable && move != true))
                {
                    RestoreHotkey();
                    return;
                }
                if (!AppSettings.ChangeStorageLocation(mode, custom, move.Value, out var error))
                    throw new IOException(error);
            }

            Settings.NoteFolder = notes;
            if (hotkeyChanged) Settings.WakeUpKey = hotkeyText;
            Settings.UpdateHours = Intervals[_period.SelectedIndex];
            Settings.CheckAtStartup = _updates.IsChecked == true;
            if (Settings.StartWithSystem != (_startup.IsChecked == true))
                Settings.StartWithSystem = _startup.IsChecked == true;
            if (!AppSettings.Save())
                throw new IOException("Could not save settings. See the application log for details.");
            Close();
        }
        catch (Exception ex)
        {
            RestoreHotkey();
            _error.Text = ex.Message;
        }
    }
}

static class Dialog
{
    public static Task<bool?> Ask(Window owner, string message, string yes, string? no = "Cancel")
    {
        var dialog = new Window
        {
            Title = "Jeek Note", Width = 400, SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, CanResize = false,
        };
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right,
        };
        if (!string.IsNullOrEmpty(no)) buttons.Children.Add(ButtonFor(no, () => dialog.Close(false)));
        buttons.Children.Add(ButtonFor(yes, () => dialog.Close(true)));
        dialog.Content = new StackPanel
        {
            Margin = new(20), Spacing = 16,
            Children =
            {
                new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
                buttons,
            },
        };
        return dialog.ShowDialog<bool?>(owner);
    }
}
