using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Jeek.Avalonia.Localization;
using JeekTools;
using JeekTools.Update;

namespace JeekNoteExplorer;

internal enum DialogKind
{
    Info,
    Warning,
    Danger,
}

sealed class SettingsWindow : Window
{
    private static readonly string[] LanguageCodes = ["", "en", "zh"];
    private static readonly int[] Intervals = [0, 6, 24, 168];

    private readonly MainWindow _owner;
    private readonly string _initialWakeUpKey = Hotkey.Parse(Settings.WakeUpKey).ToString();
    private bool _updatingLocalization;
    private bool _saved;
    private bool _isCheckingUpdates;

    private readonly TextBox _notes = new()
    {
        Name = "noteFolder",
        Text = Settings.NoteFolder,
        CornerRadius = new CornerRadius(6),
    };
    private readonly ComboBox _language = new()
    {
        Name = "languageComboBox",
        HorizontalAlignment = HorizontalAlignment.Stretch,
        CornerRadius = new CornerRadius(6),
    };
    private readonly HotkeyInputBox _hotkey = new()
    {
        Name = "wakeUpKey",
        Text = Settings.WakeUpKey,
    };
    private readonly ComboBox _mode = new()
    {
        Name = "storageMode",
        HorizontalAlignment = HorizontalAlignment.Stretch,
        CornerRadius = new CornerRadius(6),
    };
    private readonly TextBox _custom = new()
    {
        Name = "customFolder",
        Text = Settings.CustomStoragePath,
        CornerRadius = new CornerRadius(6),
    };
    private readonly CheckBox _startup = new()
    {
        IsChecked = Settings.StartWithSystem,
    };
    private readonly CheckBox _updates = new()
    {
        IsChecked = Settings.CheckAtStartup,
    };
    private readonly CheckBox _autoUpdate = new()
    {
        Name = "autoUpdateCheckBox",
        IsChecked = Settings.AutoUpdate,
    };
    private readonly ComboBox _period = new()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch,
        CornerRadius = new CornerRadius(6),
    };
    private readonly Border _errorBanner = new()
    {
        Name = "settingsErrorBanner",
        IsVisible = false,
        Margin = new Thickness(16, 0, 16, 8),
    };
    private readonly TextBlock _error = new()
    {
        TextWrapping = TextWrapping.Wrap,
        FontSize = 12.5,
        VerticalAlignment = VerticalAlignment.Center,
    };
    private readonly PathIcon _hotkeyHintIcon = new()
    {
        Width = 12,
        Height = 12,
        VerticalAlignment = VerticalAlignment.Center,
        IsVisible = false,
    };
    private readonly TextBlock _hotkeyHint = new()
    {
        FontSize = 11.5,
        TextWrapping = TextWrapping.Wrap,
        VerticalAlignment = VerticalAlignment.Center,
    };
    private readonly Button _checkUpdatesButton;
    private readonly TextBlock _checkUpdatesLabel;
    private readonly TextBlock _notesCardTitle;
    private readonly TextBlock _notesLabel;
    private readonly Button _notesBrowseButton;
    private readonly TextBlock _startupCaption;
    private readonly TextBlock _languageLabel;
    private readonly TextBlock _shortcutCardTitle;
    private readonly TextBlock _wakeUpLabel;
    private readonly TextBlock _storageCardTitle;
    private readonly TextBlock _storageModeLabel;
    private readonly TextBlock _customFolderLabel;
    private readonly Button _customBrowseButton;
    private readonly Button _openConfigBtn;
    private readonly TextBlock _configDirCaption;
    private readonly TextBlock _updatesCardTitle;
    private readonly TextBlock _periodLabel;
    private readonly Button _cancelBtn;
    private readonly Button _saveBtn;

    public SettingsWindow(MainWindow owner)
    {
        _owner = owner;
        Icon = owner.Icon;
        Width = 520;
        MinWidth = 440;
        MaxHeight = 760;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        AppTheme.ApplyWindowChrome(this);
        _notes.Classes.Add("field-input");
        _language.Classes.Add("field-input");
        _hotkey.Classes.Add("field-input");
        _custom.Classes.Add("field-input");
        _mode.Classes.Add("field-input");
        _period.Classes.Add("field-input");

        // Card 1: Notes & Startup
        _notesLabel = MakeFieldLabel();
        var notesPicker = FolderPicker(_notes, out _notesBrowseButton);
        _startupCaption = MakeMutedText();
        _startupCaption.Margin = new Thickness(28, -4, 0, 0);
        _languageLabel = MakeFieldLabel();
        var notesCard = MakeCard(
            Icons.FolderOpen, out _notesCardTitle,
            _notesLabel,
            notesPicker,
            MakeDivider(),
            _startup,
            _startupCaption,
            MakeDivider(),
            _languageLabel,
            _language);

        // Card 2: Global Shortcut
        var hotkeyHintRow = new Grid
        {
            ColumnDefinitions = new("Auto,*"),
            ColumnSpacing = 6,
            Children = { _hotkeyHintIcon },
        };
        Grid.SetColumn(_hotkeyHint, 1);
        hotkeyHintRow.Children.Add(_hotkeyHint);
        _hotkey.TextChanged += (_, _) => UpdateHotkeyHint();

        _wakeUpLabel = MakeFieldLabel();
        var shortcutCard = MakeCard(
            Icons.Keyboard, out _shortcutCardTitle,
            _wakeUpLabel,
            _hotkey,
            hotkeyHintRow);

        // Card 3: Configuration Storage
        _storageModeLabel = MakeFieldLabel();
        _customFolderLabel = MakeFieldLabel();
        var customPicker = FolderPicker(_custom, out _customBrowseButton);
        var customPanel = new StackPanel
        {
            Spacing = 6,
            IsVisible = AppSettings.EffectiveStorageLocation == StorageLocation.CustomDirectory,
            Children = { _customFolderLabel, customPicker },
        };
        _mode.SelectionChanged += (_, _) =>
        {
            if (!_updatingLocalization)
                customPanel.IsVisible = _mode.SelectedIndex == 2;
        };

        _openConfigBtn = new Button
        {
            Name = "openConfigDirButton",
            Focusable = false,
            Content = Icons.Create(Icons.OpenExplorer, 14, AppTheme.TextSecondaryBrush),
            VerticalAlignment = VerticalAlignment.Center,
        };
        _openConfigBtn.Classes.Add("icon-ghost");
        _openConfigBtn.Click += (_, _) => OpenConfigDirectory();

        _configDirCaption = new TextBlock
        {
            FontSize = 11,
            FontWeight = FontWeight.Medium,
        };
        _configDirCaption[!TextBlock.ForegroundProperty] = AppTheme.Dyn(AppTheme.TextMutedBrush);

        var configDirPath = new TextBlock
        {
            Text = AppSettings.RoamingConfigDir,
            FontSize = 11.5,
            TextWrapping = TextWrapping.Wrap,
        };
        configDirPath[!TextBlock.ForegroundProperty] = AppTheme.Dyn(AppTheme.TextSecondaryBrush);

        var configPathStack = new StackPanel
        {
            Spacing = 2,
            Children = { _configDirCaption, configDirPath },
        };
        var configDirGrid = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 8 };
        configDirGrid.Children.Add(configPathStack);
        Grid.SetColumn(_openConfigBtn, 1);
        configDirGrid.Children.Add(_openConfigBtn);

        var configDirBox = new Border
        {
            Padding = new Thickness(10, 7),
            Child = configDirGrid,
        };
        configDirBox.Classes.Add("subtle-surface");

        var storageCard = MakeCard(
            Icons.Settings, out _storageCardTitle,
            _storageModeLabel,
            _mode,
            customPanel,
            configDirBox);

        // Card 4: Updates & About
        var versionText = new TextBlock
        {
            Text = $"v{UpdateVersion.ReadEntryAssemblyMajor()}",
            FontSize = 11,
            FontWeight = FontWeight.SemiBold,
        };
        versionText[!TextBlock.ForegroundProperty] = AppTheme.Dyn(AppTheme.AccentBrush);
        var versionPill = new Border
        {
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(8, 2),
            VerticalAlignment = VerticalAlignment.Center,
            Child = versionText,
        };
        versionPill[!Border.BackgroundProperty] = AppTheme.Dyn(AppTheme.AccentSoftBg);

        _checkUpdatesLabel = new TextBlock
        {
            VerticalAlignment = VerticalAlignment.Center,
        };
        _checkUpdatesButton = new Button
        {
            Name = "checkUpdatesButton",
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 6,
                VerticalAlignment = VerticalAlignment.Center,
                Children = { Icons.Create(Icons.Update, 13, AppTheme.TextSecondaryBrush), _checkUpdatesLabel },
            },
        };
        _checkUpdatesButton.Classes.Add("secondary");
        _checkUpdatesButton.Click += async (_, _) => await RunManualUpdateCheck();

        var scheduleGrid = new Grid
        {
            ColumnDefinitions = new("*,Auto"),
            ColumnSpacing = 12,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _periodLabel = MakeFieldLabel();
        var periodStack = new StackPanel
        {
            Spacing = 4,
            Children = { _periodLabel, _period },
        };
        scheduleGrid.Children.Add(periodStack);
        Grid.SetColumn(_checkUpdatesButton, 1);
        _checkUpdatesButton.VerticalAlignment = VerticalAlignment.Bottom;
        scheduleGrid.Children.Add(_checkUpdatesButton);

        var updatesCard = MakeCardWithTrailing(
            Icons.Update, out _updatesCardTitle, versionPill,
            _updates,
            _autoUpdate,
            scheduleGrid);

        // Error banner (hidden when empty)
        _errorBanner.Classes.Add("error-banner");
        _error[!TextBlock.ForegroundProperty] = AppTheme.Dyn(AppTheme.ErrorFg);
        var errorGrid = new Grid { ColumnDefinitions = new("Auto,*"), ColumnSpacing = 8 };
        errorGrid.Children.Add(Icons.Create(Icons.Error, 14, AppTheme.ErrorFg));
        Grid.SetColumn(_error, 1);
        errorGrid.Children.Add(_error);
        _errorBanner.Child = errorGrid;

        // Fixed bottom action bar
        _cancelBtn = new Button { MinWidth = 84 };
        _cancelBtn.Classes.Add("secondary");
        _cancelBtn.Click += (_, _) => Close();

        _saveBtn = new Button { MinWidth = 84 };
        _saveBtn.Classes.Add("primary");
        _saveBtn.Click += (_, _) => SaveSettings();

        var actionRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Right,
            Children = { _cancelBtn, _saveBtn },
        };
        var footerBar = new Border
        {
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(16, 12),
            Child = actionRow,
        };
        footerBar[!Border.BackgroundProperty] = AppTheme.Dyn(AppTheme.ElevatedSurfaceBg);
        footerBar[!Border.BorderBrushProperty] = AppTheme.Dyn(AppTheme.DividerBrush);

        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = new StackPanel
            {
                Margin = new Thickness(16, 12, 16, 12),
                Spacing = 10,
                Children = { notesCard, shortcutCard, storageCard, updatesCard },
            },
        };

        var root = new Grid { RowDefinitions = new("*,Auto,Auto") };
        root.Children.Add(scroll);
        Grid.SetRow(_errorBanner, 1);
        root.Children.Add(_errorBanner);
        Grid.SetRow(footerBar, 2);
        root.Children.Add(footerBar);
        Content = root;

        var initialLangIndex = Array.FindIndex(LanguageCodes,
            code => string.Equals(code, Settings.Language, StringComparison.OrdinalIgnoreCase));
        ApplyLocalization(
            initialLangIndex >= 0 ? initialLangIndex : 0,
            (int)AppSettings.EffectiveStorageLocation,
            Math.Max(0, Array.IndexOf(Intervals, Settings.UpdateHours)));

        _language.SelectionChanged += (_, _) =>
        {
            if (_updatingLocalization || _language.SelectedIndex < 0 || _language.SelectedIndex >= LanguageCodes.Length)
                return;
            AppSettings.ApplyLanguage(LanguageCodes[_language.SelectedIndex]);
        };

        Localizer.LanguageChanged += OnLanguageChanged;
        Closed += (_, _) =>
        {
            Localizer.LanguageChanged -= OnLanguageChanged;
            if (!_saved)
                AppSettings.ApplyLanguage(Settings.Language);
        };

        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) Close();
        };
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        if (Dispatcher.UIThread.CheckAccess()) ApplyLocalization();
        else Dispatcher.UIThread.Post(() => ApplyLocalization());
    }

    private void ApplyLocalization(int? languageIndex = null, int? modeIndex = null, int? periodIndex = null)
    {
        _updatingLocalization = true;
        try
        {
            var langIdx = languageIndex ?? (_language.SelectedIndex >= 0 ? _language.SelectedIndex : 0);
            var modeIdx = modeIndex ?? (_mode.SelectedIndex >= 0 ? _mode.SelectedIndex : 0);
            var periodIdx = periodIndex ?? (_period.SelectedIndex >= 0 ? _period.SelectedIndex : 0);

            Title = Localizer.Get(LocKeys.SettingsTitle);

            _notesCardTitle.Text = Localizer.Get(LocKeys.CardNotesStartup);
            _notesLabel.Text = Localizer.Get(LocKeys.NotesFolderLabel);
            _notes.PlaceholderText = Localizer.Get(LocKeys.NotesFolderPlaceholder);
            _notesBrowseButton.Content = Localizer.Get(LocKeys.Browse);
            _startup.Content = Localizer.Get(LocKeys.StartWithWindows);
            _startupCaption.Text = Localizer.Get(LocKeys.StartWithWindowsCaption);
            _languageLabel.Text = Localizer.Get(LocKeys.LanguageLabel);
            _language.ItemsSource = new[] { Localizer.Get(LocKeys.LanguageAuto), "English", "中文" };
            _language.SelectedIndex = Math.Clamp(langIdx, 0, LanguageCodes.Length - 1);

            _shortcutCardTitle.Text = Localizer.Get(LocKeys.CardGlobalShortcut);
            _wakeUpLabel.Text = Localizer.Get(LocKeys.WakeUpShortcutLabel);
            UpdateHotkeyHint();

            _storageCardTitle.Text = Localizer.Get(LocKeys.CardConfigStorage);
            _storageModeLabel.Text = Localizer.Get(LocKeys.StorageModeLabel);
            _mode.ItemsSource = new[]
            {
                Localizer.Get(LocKeys.StorageModeDefault),
                Localizer.Get(LocKeys.StorageModePortable),
                Localizer.Get(LocKeys.StorageModeCustom),
            };
            _mode.SelectedIndex = Math.Clamp(modeIdx, 0, 2);
            _customFolderLabel.Text = Localizer.Get(LocKeys.CustomFolderLabel);
            _custom.PlaceholderText = Localizer.Get(LocKeys.CustomFolderPlaceholder);
            _customBrowseButton.Content = Localizer.Get(LocKeys.Browse);
            ToolTip.SetTip(_openConfigBtn, Localizer.Get(LocKeys.OpenConfigDirTooltip));
            _configDirCaption.Text = Localizer.Get(LocKeys.ActiveConfigDirCaption);

            _updatesCardTitle.Text = Localizer.Get(LocKeys.CardUpdatesAbout);
            _updates.Content = Localizer.Get(LocKeys.CheckAtStartup);
            _autoUpdate.Content = Localizer.Get(LocKeys.AutoUpdateInBackground);
            _periodLabel.Text = Localizer.Get(LocKeys.AutoCheckIntervalLabel);
            _period.ItemsSource = new[]
            {
                Localizer.Get(LocKeys.IntervalNever),
                Localizer.Get(LocKeys.Interval6Hours),
                Localizer.Get(LocKeys.IntervalDaily),
                Localizer.Get(LocKeys.IntervalWeekly),
            };
            _period.SelectedIndex = Math.Clamp(periodIdx, 0, Intervals.Length - 1);
            _checkUpdatesLabel.Text = Localizer.Get(_isCheckingUpdates ? LocKeys.CheckingForUpdates : LocKeys.CheckForUpdates);

            _cancelBtn.Content = Localizer.Get(LocKeys.Cancel);
            _saveBtn.Content = Localizer.Get(LocKeys.Save);
        }
        finally
        {
            _updatingLocalization = false;
        }
    }

    private void SetError(string? message)
    {
        _error.Text = message ?? "";
        _errorBanner.IsVisible = !string.IsNullOrEmpty(message);
    }

    private void UpdateHotkeyHint()
    {
        if (_hotkey.IsPreviewing)
        {
            _hotkeyHintIcon.IsVisible = false;
            _hotkeyHint.Text = Localizer.Get(LocKeys.HotkeyHintPreview);
            _hotkeyHint[!TextBlock.ForegroundProperty] = AppTheme.Dyn(AppTheme.AccentBrush);
            return;
        }

        var current = Hotkey.Parse(_hotkey.Text ?? "").ToString();
        if (string.IsNullOrWhiteSpace(_hotkey.Text))
        {
            _hotkeyHintIcon.Data = Icons.Warning;
            _hotkeyHintIcon[!PathIcon.ForegroundProperty] = AppTheme.Dyn(AppTheme.WarningFg);
            _hotkeyHintIcon.IsVisible = true;
            _hotkeyHint.Text = Localizer.Get(LocKeys.HotkeyHintEmpty);
            _hotkeyHint[!TextBlock.ForegroundProperty] = AppTheme.Dyn(AppTheme.WarningFg);
        }
        else if (_owner.HotkeyError is { } hotkeyError && current == _initialWakeUpKey)
        {
            _hotkeyHintIcon.Data = Icons.Warning;
            _hotkeyHintIcon[!PathIcon.ForegroundProperty] = AppTheme.Dyn(AppTheme.WarningFg);
            _hotkeyHintIcon.IsVisible = true;
            _hotkeyHint.Text = Localizer.Get(LocKeys.HotkeyHintConflict, hotkeyError);
            _hotkeyHint[!TextBlock.ForegroundProperty] = AppTheme.Dyn(AppTheme.WarningFg);
        }
        else
        {
            _hotkeyHintIcon.IsVisible = false;
            _hotkeyHint.Text = Localizer.Get(LocKeys.HotkeyHintDefault);
            _hotkeyHint[!TextBlock.ForegroundProperty] = AppTheme.Dyn(AppTheme.TextMutedBrush);
        }
    }

    private void OpenConfigDirectory()
    {
        try
        {
            var dir = AppSettings.RoamingConfigDir;
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            ShellFile.Explore(dir);
        }
        catch (Exception ex) { SetError(ex.Message); }
    }

    private async Task RunManualUpdateCheck()
    {
        if (!_checkUpdatesButton.IsEnabled) return;
        _isCheckingUpdates = true;
        _checkUpdatesButton.IsEnabled = false;
        _checkUpdatesLabel.Text = Localizer.Get(LocKeys.CheckingForUpdates);
        try { await _owner.CheckUpdatesAsync(true); }
        finally
        {
            _isCheckingUpdates = false;
            _checkUpdatesLabel.Text = Localizer.Get(LocKeys.CheckForUpdates);
            _checkUpdatesButton.IsEnabled = true;
        }
    }

    private static Border MakeCard(StreamGeometry icon, out TextBlock titleBlock, params Control[] body)
        => MakeCardWithTrailing(icon, out titleBlock, null, body);

    private static Border MakeCardWithTrailing(StreamGeometry icon, out TextBlock titleBlock, Control? trailing, params Control[] body)
    {
        titleBlock = new TextBlock
        {
            FontSize = 13.5,
            FontWeight = FontWeight.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var headerLeft = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 7,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                Icons.Create(icon, 14, AppTheme.AccentBrush),
                titleBlock,
            },
        };
        var headerGrid = new Grid { ColumnDefinitions = new("*,Auto"), Margin = new Thickness(0, 0, 0, 2) };
        headerGrid.Children.Add(headerLeft);
        if (trailing != null)
        {
            Grid.SetColumn(trailing, 1);
            headerGrid.Children.Add(trailing);
        }

        var content = new StackPanel { Spacing = 6 };
        content.Children.Add(headerGrid);
        foreach (var child in body) content.Children.Add(child);

        var card = new Border
        {
            Padding = new Thickness(14, 10),
            Child = content,
        };
        card.Classes.Add("card");
        return card;
    }

    private static TextBlock MakeFieldLabel()
    {
        var tb = new TextBlock { FontSize = 12, FontWeight = FontWeight.Medium };
        tb[!TextBlock.ForegroundProperty] = AppTheme.Dyn(AppTheme.TextSecondaryBrush);
        return tb;
    }

    private static TextBlock MakeMutedText()
    {
        var tb = new TextBlock { FontSize = 11.5, TextWrapping = TextWrapping.Wrap };
        tb[!TextBlock.ForegroundProperty] = AppTheme.Dyn(AppTheme.TextMutedBrush);
        return tb;
    }

    private static Border MakeDivider()
    {
        var divider = new Border { Height = 1, Margin = new Thickness(0, 2) };
        divider[!Border.BackgroundProperty] = AppTheme.Dyn(AppTheme.DividerBrush);
        return divider;
    }

    private Grid FolderPicker(TextBox box, out Button browse)
    {
        browse = new Button
        {
            VerticalAlignment = VerticalAlignment.Stretch,
        };
        browse.Classes.Add("secondary");
        browse.Click += async (_, _) =>
        {
            try
            {
                var paths = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions());
                if (paths.FirstOrDefault()?.TryGetLocalPath() is { } path) box.Text = path;
            }
            catch (Exception ex) { SetError(ex.Message); }
        };
        Grid.SetColumn(browse, 1);
        return new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 8, Children = { box, browse } };
    }

    private async void SaveSettings()
    {
        SetError(null);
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
                throw new IOException(Localizer.Get(LocKeys.ErrorChooseExistingNotesFolder));
            var mode = (StorageLocation)_mode.SelectedIndex;
            var custom = _custom.Text?.Trim();
            if (mode == StorageLocation.CustomDirectory && (string.IsNullOrEmpty(custom) || !Path.IsPathFullyQualified(custom)))
                throw new IOException(Localizer.Get(LocKeys.ErrorChooseCustomStorageFolder));

            var hotkey = Hotkey.Parse(_hotkey.Text ?? "");
            var hotkeyText = hotkey.ToString();
            hotkeyChanged = hotkeyText != _initialWakeUpKey;
            if (hotkey.KeyCode == Key.None || (hotkeyChanged && !_owner.RegisterWakeUpHotkey(hotkeyText)))
                throw new IOException(Localizer.Get(LocKeys.ErrorChooseAvailableShortcut));

            if (mode != AppSettings.EffectiveStorageLocation ||
                (mode == StorageLocation.CustomDirectory
                 && !string.Equals(custom ?? "", Settings.CustomStoragePath ?? "", StringComparison.OrdinalIgnoreCase)))
            {
                var portable = AppSettings.IsPortable;
                var move = await Dialog.Ask(this, Localizer.Get(portable
                    ? LocKeys.ChangeStoragePortableMessage
                    : LocKeys.ChangeStorageMessage),
                    Localizer.Get(LocKeys.Move), Localizer.Get(portable ? LocKeys.Cancel : LocKeys.Keep),
                    title: Localizer.Get(LocKeys.ChangeStorageTitle), kind: DialogKind.Warning);
                if (move == null || (portable && move != true))
                {
                    RestoreHotkey();
                    return;
                }
                if (!AppSettings.ChangeStorageLocation(mode, custom, move.Value, out var error))
                    throw new IOException(error);
            }

            var noteFolderChanged = !string.Equals(Settings.NoteFolder, notes, StringComparison.OrdinalIgnoreCase);
            Settings.NoteFolder = notes;
            if (noteFolderChanged)
                Settings.SelectedNotePath = "";
            else
                _owner.SyncSelectedNotePathToSettings();
            if (hotkeyChanged) Settings.WakeUpKey = hotkeyText;
            Settings.Language = LanguageCodes[Math.Clamp(_language.SelectedIndex, 0, LanguageCodes.Length - 1)];
            AppSettings.ApplyLanguage(Settings.Language);
            Settings.UpdateHours = Intervals[_period.SelectedIndex];
            Settings.CheckAtStartup = _updates.IsChecked == true;
            Settings.AutoUpdate = _autoUpdate.IsChecked == true;
            if (Settings.StartWithSystem != (_startup.IsChecked == true))
                Settings.StartWithSystem = _startup.IsChecked == true;
            if (!AppSettings.Save())
                throw new IOException(Localizer.Get(LocKeys.ErrorSaveSettingsFailed));
            _saved = true;
            Close();
        }
        catch (Exception ex)
        {
            RestoreHotkey();
            SetError(ex.Message);
        }
    }
}

static class Dialog
{
    public static Task<bool?> Ask(
        Window owner,
        string message,
        string yes,
        string? no = null,
        string? title = null,
        DialogKind kind = DialogKind.Info)
    {
        var effectiveTitle = title ?? Localizer.Get(kind == DialogKind.Danger ? LocKeys.DialogConfirmActionTitle : LocKeys.AppTitle);
        var dialog = new Window
        {
            Title = effectiveTitle,
            Icon = owner.Icon,
            Width = 420,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
        };
        AppTheme.ApplyWindowChrome(dialog);

        var (iconGeom, fgKey, bgKey) = kind switch
        {
            DialogKind.Warning => (Icons.Warning, AppTheme.WarningFg, AppTheme.WarningBg),
            DialogKind.Danger => (Icons.Error, AppTheme.ErrorFg, AppTheme.ErrorBg),
            _ => (Icons.Info, AppTheme.InfoFg, AppTheme.InfoBg),
        };

        var iconBadge = new Border
        {
            Width = 38,
            Height = 38,
            CornerRadius = new CornerRadius(19),
            VerticalAlignment = VerticalAlignment.Top,
            Child = Icons.Create(iconGeom, 19, fgKey),
        };
        iconBadge[!Border.BackgroundProperty] = AppTheme.Dyn(bgKey);

        var titleBlock = new TextBlock
        {
            Name = "dialogTitle",
            Text = effectiveTitle,
            FontSize = 15,
            FontWeight = FontWeight.SemiBold,
            TextWrapping = TextWrapping.Wrap,
        };
        titleBlock[!TextBlock.ForegroundProperty] = AppTheme.Dyn(AppTheme.TextPrimaryBrush);

        var messageBlock = new TextBlock
        {
            Name = "dialogMessage",
            Text = message,
            FontSize = 13,
            TextWrapping = TextWrapping.Wrap,
        };
        messageBlock[!TextBlock.ForegroundProperty] = AppTheme.Dyn(AppTheme.TextSecondaryBrush);

        var textStack = new StackPanel
        {
            Spacing = 6,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { titleBlock, messageBlock },
        };

        var bodyGrid = new Grid { ColumnDefinitions = new("Auto,*"), ColumnSpacing = 14 };
        bodyGrid.Children.Add(iconBadge);
        Grid.SetColumn(textStack, 1);
        bodyGrid.Children.Add(textStack);

        var bodyCard = new Border
        {
            Padding = new Thickness(20, 20, 20, 18),
            Child = bodyGrid,
        };
        bodyCard[!Border.BackgroundProperty] = AppTheme.Dyn(AppTheme.CardSurfaceBg);

        Button? cancelButton = null;
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        if (!string.IsNullOrEmpty(no))
        {
            cancelButton = new Button
            {
                Name = "dialogCancelButton",
                Content = no,
                MinWidth = 84,
            };
            cancelButton.Classes.Add("secondary");
            cancelButton.Click += (_, _) => dialog.Close(false);
            buttons.Children.Add(cancelButton);
        }

        var confirmButton = new Button
        {
            Name = "dialogConfirmButton",
            Content = yes,
            MinWidth = 84,
            IsDefault = kind != DialogKind.Danger,
        };
        confirmButton.Classes.Add(kind == DialogKind.Danger ? "danger" : "primary");
        confirmButton.Click += (_, _) => dialog.Close(true);
        buttons.Children.Add(confirmButton);

        var footerBar = new Border
        {
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(20, 12),
            Child = buttons,
        };
        footerBar[!Border.BackgroundProperty] = AppTheme.Dyn(AppTheme.ElevatedSurfaceBg);
        footerBar[!Border.BorderBrushProperty] = AppTheme.Dyn(AppTheme.DividerBrush);

        var layout = new Grid { RowDefinitions = new("Auto,Auto") };
        layout.Children.Add(bodyCard);
        Grid.SetRow(footerBar, 1);
        layout.Children.Add(footerBar);
        dialog.Content = layout;

        dialog.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                dialog.Close(null);
            }
        };
        dialog.Opened += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            // Keep initial focus off destructive buttons so Enter cannot delete accidentally.
            if (kind == DialogKind.Danger && cancelButton != null)
                cancelButton.Focus();
            else
                confirmButton.Focus();
        });

        return dialog.ShowDialog<bool?>(owner);
    }
}
