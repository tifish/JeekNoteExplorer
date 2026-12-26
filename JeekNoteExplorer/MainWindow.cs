#if DEBUG
using System.Text.Json.Nodes;
#endif
using System.Runtime;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Input.TextInput;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Win32;
using Jeek.Avalonia.Localization;

namespace JeekNoteExplorer;

internal enum StatusLevel
{
    Normal,
    Info,
    Success,
    Warning,
    Error,
}

sealed partial class MainWindow : Window
{
    private const double RowHeight = 30.0;

    public static MainWindow? Instance { get; private set; }
    public SettingsWindow? SettingsDialog { get; private set; }

    private readonly TextBox _filter = new()
    {
        Name = "filterTextBox",
    };
    private readonly CheckBox _all = new()
    {
        Name = "filterAllCheckBox",
        IsChecked = true,
        Focusable = false,
    };
    private readonly Border _matchCountBadge = new()
    {
        Name = "matchCountBadge",
        CornerRadius = new CornerRadius(9),
        Padding = new Thickness(6, 1),
        VerticalAlignment = VerticalAlignment.Center,
        IsVisible = false,
    };
    private readonly TextBlock _matchCountText = new()
    {
        FontSize = 11,
        FontWeight = FontWeight.SemiBold,
        VerticalAlignment = VerticalAlignment.Center,
    };
    private readonly Button _clearFilterButton = new()
    {
        Name = "clearFilterButton",
        Focusable = false,
        Width = 24,
        Height = 24,
        MinWidth = 24,
        MinHeight = 24,
        Padding = new Thickness(0),
        IsVisible = false,
    };
    private readonly ListBox _tree = new() { Name = "noteTreeView", Focusable = true };
    private readonly StackPanel _emptyStatePanel = new()
    {
        Name = "emptyStatePanel",
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        Spacing = 10,
        Margin = new Thickness(24),
        MaxWidth = 300,
        IsVisible = false,
    };
    private readonly PathIcon _statusIcon = new()
    {
        Width = 13,
        Height = 13,
        VerticalAlignment = VerticalAlignment.Center,
        IsVisible = false,
    };
    private readonly TextBlock _status = new()
    {
        Name = "statusText",
        FontSize = 12,
        TextTrimming = TextTrimming.CharacterEllipsis,
        VerticalAlignment = VerticalAlignment.Center,
    };
    private readonly Button _hotkeyBadge = new()
    {
        Name = "hotkeyBadge",
        Focusable = false,
        VerticalAlignment = VerticalAlignment.Center,
    };
    private readonly Button _newFileBtn;
    private readonly Button _newFolderBtn;
    private readonly Button _renameBtn;
    private readonly Button _deleteBtn;
    private readonly Button _refreshBtn;
    private readonly Button _settingsBtn;

    private readonly MenuItem _ctxOpen;
    private readonly MenuItem _ctxExplore;
    private readonly MenuItem _ctxNewFile;
    private readonly MenuItem _ctxNewFolder;
    private readonly MenuItem _ctxRename;
    private readonly MenuItem _ctxDelete;
    private readonly MenuItem _ctxCopy;
    private readonly MenuItem _ctxCut;
    private readonly MenuItem _ctxPaste;

    private readonly HashSet<string> _expanded = new(StringComparer.OrdinalIgnoreCase);
    private readonly DispatcherTimer _statusTimer = new() { Interval = TimeSpan.FromMilliseconds(2600) };
    private readonly DispatcherTimer _memoryTrimTimer = new() { Interval = TimeSpan.FromSeconds(2) };
    private readonly FilterTextInputMethodClient _filterImClient;
    private List<Row> _rows = [];
    private List<string> _currentFilters = [];
    private string _lastFilterKey = "";
    private string _loadedNoteFolder = "";
    private string? _cutPath;
    private bool _transientStatus;
    private bool _handlingTextInput;
    private bool _suppressFilterClearRestore;

    private sealed record Row(Document Doc, int Depth, bool Expanded, bool Match, bool Editing = false, bool HasAssets = false, bool IsCut = false);
    private Row? Selected => _tree.SelectedItem as Row;
    private string? _beforeFilter;
    private string? _hotkeyErrorKey;
    private string? _pendingSelection;
    private TextBox? _editor;
    private Document? _editing;
    private bool _creating;

    public int RowCount => _rows.Count;
    internal bool IsEditingNode => _editor != null;
    internal string? HotkeyError => _hotkeyErrorKey == null ? null : Localizer.Get(LocKeys.ErrorShortcutUnavailable, _hotkeyErrorKey);

    internal void SetStatus(string text) => SetStatus(text, StatusLevel.Normal, autoClear: false);

    internal void SetStatus(string text, StatusLevel level, bool autoClear = false)
    {
        _statusTimer.Stop();
        _transientStatus = autoClear;
        ApplyStatusVisual(text, level);
        if (autoClear)
            _statusTimer.Start();
    }

#if DEBUG
    internal string DebugSetTheme(string variant)
    {
        if (Application.Current != null)
        {
            Application.Current.RequestedThemeVariant = variant.Trim().ToLowerInvariant() switch
            {
                "light" => ThemeVariant.Light,
                "dark" => ThemeVariant.Dark,
                _ => ThemeVariant.Default,
            };
        }
        return ActualThemeVariant.ToString();
    }

    internal string DebugGetLanguage() => Localizer.Language;

    internal string DebugSetLanguage(string language)
    {
        AppSettings.ApplyLanguage(language);
        return Localizer.Language;
    }

    internal JsonObject DebugGetLocalizationSnapshot() => new()
    {
        ["activeLanguage"] = Localizer.Language,
        ["savedLanguage"] = Settings.Language,
        ["title"] = Title,
        ["searchPlaceholder"] = _filter.PlaceholderText,
        ["scopeTooltip"] = ToolTip.GetTip(_all)?.ToString(),
        ["ctxOpen"] = _ctxOpen.Header?.ToString(),
        ["ctxDelete"] = _ctxDelete.Header?.ToString(),
        ["settingsTooltip"] = ToolTip.GetTip(_settingsBtn)?.ToString(),
        ["statusText"] = _status.Text,
        ["trayToolTip"] = Program.DebugTrayIcon?.ToolTipText,
        ["trayExitHeader"] = Program.DebugTrayExitItem?.Header?.ToString(),
    };

    internal JsonObject DebugGetTreeState()
    {
        var rootPath = RootFolder.Root.FullPath;
        string ToRelative(string fullPath) =>
            string.IsNullOrWhiteSpace(rootPath) || string.IsNullOrWhiteSpace(fullPath)
                ? fullPath
                : AppSettings.NormalizeRelativePath(Path.GetRelativePath(rootPath, fullPath));

        var expanded = new JsonArray();
        foreach (var path in _expanded.Select(ToRelative).Where(p => p.Length > 0).Order(StringComparer.OrdinalIgnoreCase))
            expanded.Add(path);

        var rows = new JsonArray();
        for (var i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            rows.Add(new JsonObject
            {
                ["relativePath"] = ToRelative(row.Doc.FullPath),
                ["name"] = row.Doc.Name,
                ["isFolder"] = row.Doc.IsFolder,
                ["depth"] = row.Depth,
                ["expanded"] = row.Expanded,
                ["match"] = row.Match,
                ["selected"] = i == _tree.SelectedIndex,
            });
        }

        var scrollViewer = _tree.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();
        bool? selectedInViewport = null;
        if (_tree.SelectedIndex >= 0 && scrollViewer != null)
        {
            if (_tree.ContainerFromIndex(_tree.SelectedIndex) is Control container
                && container.IsVisible && container.Bounds.Height > 0
                && container.TranslatePoint(new Point(0, 0), scrollViewer) is { } pos)
            {
                selectedInViewport = pos.Y >= -1 && pos.Y + container.Bounds.Height <= scrollViewer.Bounds.Height + 1;
            }
            else
            {
                selectedInViewport = false;
            }
        }

        var selectedRelative = GetCurrentSelectedRelativePath();
        return new JsonObject
        {
            ["noteFolder"] = rootPath,
            ["filterText"] = _filter.Text ?? "",
            ["savedSelectedNotePath"] = Settings.SelectedNotePath,
            ["selectedIndex"] = _tree.SelectedIndex,
            ["selectedPath"] = selectedRelative.Length > 0 ? selectedRelative : null,
            ["selectedFullPath"] = Selected?.Doc.FullPath,
            ["expandedFolders"] = expanded,
            ["scrollOffsetY"] = scrollViewer?.Offset.Y ?? 0.0,
            ["viewportHeight"] = scrollViewer?.Viewport.Height ?? 0.0,
            ["extentHeight"] = scrollViewer?.Extent.Height ?? 0.0,
            ["selectedInViewport"] = selectedInViewport,
            ["rows"] = rows,
        };
    }

    internal JsonObject DebugSelectNote(string? relativePath, bool expandAncestors)
    {
        var normalized = AppSettings.NormalizeRelativePath(relativePath);
        if (normalized.Length == 0)
        {
            _pendingSelection = null;
            _tree.SelectedIndex = -1;
            UpdateToolbarState();
            UpdateStatus();
            return new JsonObject
            {
                ["selectedIndex"] = _tree.SelectedIndex,
                ["selectedPath"] = null,
            };
        }

        if (string.IsNullOrWhiteSpace(RootFolder.Root.FullPath))
            throw new InvalidOperationException("No notes folder configured.");

        var fullPath = Path.Combine(RootFolder.Root.FullPath, normalized);
        var doc = RootFolder.FindPath(fullPath)
            ?? throw new FileNotFoundException($"Note or folder not found: {normalized}");
        if (doc == RootFolder.Root)
            throw new ArgumentException("Cannot select the root folder.");

        if (expandAncestors)
            ExpandAncestors(doc);
        RefreshTree(doc.FullPath);
        var actual = GetCurrentSelectedRelativePath();
        return new JsonObject
        {
            ["selectedIndex"] = _tree.SelectedIndex,
            ["selectedPath"] = actual.Length > 0 ? actual : null,
        };
    }
#endif

    public MainWindow()
    {
        Instance = this;
        Title = Localizer.Get(LocKeys.AppTitle);
        Width = 540;
        Height = 700;
        MinWidth = 440;
        MinHeight = 340;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        AppTheme.ApplyWindowChrome(this);

        using var icon = AssetLoader.Open(new Uri("avares://JeekNoteExplorer/Resources/App.ico"));
        Icon = new WindowIcon(icon);

        // Layer 1: Top search bar + scope capsule
        _filterImClient = new FilterTextInputMethodClient(_filter);
        _filter.Classes.Add("search-box");
        var searchIcon = Icons.Create(Icons.Search, 14, AppTheme.TextMutedBrush);
        searchIcon.Margin = new Thickness(10, 0, 2, 0);
        searchIcon.VerticalAlignment = VerticalAlignment.Center;
        _filter.InnerLeftContent = searchIcon;

        _matchCountBadge.Child = _matchCountText;
        _clearFilterButton.Classes.Add("icon-ghost");
        _clearFilterButton.Content = Icons.Create(Icons.Clear, 11, AppTheme.TextSecondaryBrush);
        _clearFilterButton.Click += (_, _) =>
        {
            ClearFilter();
            FocusTree();
        };

        _filter.InnerRightContent = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 4,
            Margin = new Thickness(0, 0, 5, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Children = { _matchCountBadge, _clearFilterButton },
        };

        _all.Classes.Add("scope-pill");
        UpdateScopePillVisual();

        var searchBar = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 8 };
        searchBar.Children.Add(_filter);
        Grid.SetColumn(_all, 1);
        searchBar.Children.Add(_all);

        // Layer 2: Compact borderless icon toolbar
        _newFileBtn = MakeToolbarButton("newFileButton", Icons.NewFile, Localizer.Get(LocKeys.ToolbarNewFile), () => Command(Key.N));
        _newFolderBtn = MakeToolbarButton("newFolderButton", Icons.NewFolder, Localizer.Get(LocKeys.ToolbarNewFolder), () => Command(Key.F7));
        _renameBtn = MakeToolbarButton("renameButton", Icons.Rename, Localizer.Get(LocKeys.ToolbarRename), () => Command(Key.F2));
        _deleteBtn = MakeToolbarButton("deleteButton", Icons.Delete, Localizer.Get(LocKeys.ToolbarDelete), () => Command(Key.Delete));
        _refreshBtn = MakeToolbarButton("refreshButton", Icons.Refresh, Localizer.Get(LocKeys.ToolbarRefresh), () => Command(Key.F5));
        _settingsBtn = MakeToolbarButton("settingsButton", Icons.Settings, Localizer.Get(LocKeys.ToolbarSettings), () => Command(Key.S));

        var toolbarDivider = new Border
        {
            Width = 1,
            Height = 14,
            Margin = new Thickness(4, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        toolbarDivider[!Border.BackgroundProperty] = AppTheme.Dyn(AppTheme.DividerBrush);

        var leftTools = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 2,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { _newFileBtn, _newFolderBtn, toolbarDivider, _renameBtn, _deleteBtn },
        };
        var rightTools = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 2,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { _refreshBtn, _settingsBtn },
        };
        var toolbar = new Grid
        {
            Name = "toolbarPanel",
            ColumnDefinitions = new("*,Auto"),
            Margin = new Thickness(2, -2, 2, -2),
        };
        toolbar.Children.Add(leftTools);
        Grid.SetColumn(rightTools, 1);
        toolbar.Children.Add(rightTools);

        // Layer 3: Rounded card tree list + empty state overlay
        _tree.Classes.Add("note-tree");
        _tree.ItemTemplate = new FuncDataTemplate<Row>((row, _) => row == null ? null : MakeRow(row));
        ScrollViewer.SetHorizontalScrollBarVisibility(_tree, Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled);

        var treeHost = new Grid { Children = { _tree, _emptyStatePanel } };
        var treeCard = new Border
        {
            ClipToBounds = true,
            Child = treeHost,
        };
        treeCard.Classes.Add("card");

        // Context menu with native InputGesture, 14px vector icons, and 4 logical groups
        _ctxOpen = MakeMenuItem(Localizer.Get(LocKeys.MenuOpen), Icons.FileGeneric, new KeyGesture(Key.Enter), () => Command(Key.Enter));
        _ctxExplore = MakeMenuItem(Localizer.Get(LocKeys.MenuShowInExplorer), Icons.OpenExplorer, null, () => Command(Key.E));
        _ctxNewFile = MakeMenuItem(Localizer.Get(LocKeys.MenuNewFile), Icons.NewFile, new KeyGesture(Key.N, KeyModifiers.Control), () => Command(Key.N));
        _ctxNewFolder = MakeMenuItem(Localizer.Get(LocKeys.MenuNewFolder), Icons.NewFolder, new KeyGesture(Key.F7), () => Command(Key.F7));
        _ctxRename = MakeMenuItem(Localizer.Get(LocKeys.MenuRename), Icons.Rename, new KeyGesture(Key.F2), () => Command(Key.F2));
        _ctxDelete = MakeMenuItem(Localizer.Get(LocKeys.MenuDelete), Icons.Delete, new KeyGesture(Key.Delete), () => Command(Key.Delete));
        _ctxCopy = MakeMenuItem(Localizer.Get(LocKeys.MenuCopy), Icons.Copy, new KeyGesture(Key.C, KeyModifiers.Control), () => Command(Key.C));
        _ctxCut = MakeMenuItem(Localizer.Get(LocKeys.MenuCut), Icons.Cut, new KeyGesture(Key.X, KeyModifiers.Control), () => Command(Key.X));
        _ctxPaste = MakeMenuItem(Localizer.Get(LocKeys.MenuPaste), Icons.Paste, new KeyGesture(Key.V, KeyModifiers.Control), () => Command(Key.V));

        var contextMenu = new ContextMenu
        {
            Items =
            {
                _ctxOpen, _ctxExplore,
                new Separator(),
                _ctxNewFile, _ctxNewFolder,
                new Separator(),
                _ctxRename, _ctxDelete,
                new Separator(),
                _ctxCopy, _ctxCut, _ctxPaste,
            },
        };
        contextMenu.Opening += (_, _) => UpdateContextMenuState();
        _tree.ContextMenu = contextMenu;

        // Layer 4: Bottom semantic status bar + hotkey badge
        _hotkeyBadge.Classes.Add("hotkey-badge");
        _hotkeyBadge.Click += (_, _) => OpenSettings();

        var statusLeft = new Grid { ColumnDefinitions = new("Auto,*"), ColumnSpacing = 6, VerticalAlignment = VerticalAlignment.Center };
        statusLeft.Children.Add(_statusIcon);
        Grid.SetColumn(_status, 1);
        statusLeft.Children.Add(_status);

        var statusBar = new Grid
        {
            ColumnDefinitions = new("*,Auto"),
            ColumnSpacing = 8,
            MinHeight = 24,
            Margin = new Thickness(2, 0, 2, 0),
        };
        statusBar.Children.Add(statusLeft);
        Grid.SetColumn(_hotkeyBadge, 1);
        statusBar.Children.Add(_hotkeyBadge);

        // Assemble 4-layer root layout
        var rootGrid = new Grid
        {
            RowDefinitions = new("Auto,Auto,*,Auto"),
            Margin = new Thickness(12, 10, 12, 10),
            RowSpacing = 8,
        };
        rootGrid.Children.Add(searchBar);
        Grid.SetRow(toolbar, 1);
        rootGrid.Children.Add(toolbar);
        Grid.SetRow(treeCard, 2);
        rootGrid.Children.Add(treeCard);
        Grid.SetRow(statusBar, 3);
        rootGrid.Children.Add(statusBar);
        Content = rootGrid;

        // Events & bindings
        _statusTimer.Tick += (_, _) =>
        {
            _statusTimer.Stop();
            _transientStatus = false;
            UpdateStatus();
        };

        _tree.SelectionChanged += (_, _) => UpdateToolbarState();
        _tree.AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (e.GetCurrentPoint(_tree).Properties.IsRightButtonPressed &&
                (e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(true) is { } item)
                item.IsSelected = true;
        }, RoutingStrategies.Tunnel);
        _tree.DoubleTapped += (_, e) =>
        {
            if ((e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(true) != null) Command(Key.Enter);
        };
        _filter.GotFocus += (_, _) =>
        {
            if (_filterImClient.IsComposing || _filterImClient.HasSavedPlaceholder)
                _filterImClient.ResetComposition(notifyIme: false);
        };
        _filter.TextChanged += (_, _) =>
        {
            _filterImClient.OnFilterTextChanged(_handlingTextInput);
            var hasText = !string.IsNullOrEmpty(_filter.Text);
            _clearFilterButton.IsVisible = hasText;
            if (_suppressFilterClearRestore)
            {
                _beforeFilter = null;
                return;
            }
            var nowFiltering = !string.IsNullOrWhiteSpace(_filter.Text);
            var wasFiltering = _currentFilters.Count > 0;
            string? restoreAfterClear = null;
            if (!nowFiltering)
            {
                if (wasFiltering)
                {
                    restoreAfterClear = Selected?.Doc.FullPath ?? _beforeFilter;
                    if (restoreAfterClear != null
                        && RootFolder.FindPath(restoreAfterClear) is { } target
                        && target != RootFolder.Root)
                    {
                        ExpandAncestors(target);
                    }
                }
                _beforeFilter = null;
            }
            else
            {
                _beforeFilter ??= Selected?.Doc.FullPath;
            }
            RefreshTree(restoreAfterClear);
        };
        _all.IsCheckedChanged += (_, _) =>
        {
            UpdateScopePillVisual();
            RefreshTree();
            FocusTree();
        };
        AddHandler(KeyDownEvent, OnShortcut, RoutingStrategies.Tunnel);
        AddHandler(TextInputMethodClientRequestedEvent, OnTextInputMethodClientRequested, RoutingStrategies.Bubble);
        AddHandler(TextInputEvent, (_, e) =>
        {
            if (_editor != null || _filter.IsKeyboardFocusWithin
                || string.IsNullOrEmpty(e.Text) || char.IsControl(e.Text[0])) return;
            _handlingTextInput = true;
            try
            {
                _filter.Text += e.Text;
                _filter.CaretIndex = _filter.Text?.Length ?? 0;
            }
            finally
            {
                _handlingTextInput = false;
            }
            e.Handled = true;
        }, RoutingStrategies.Tunnel);

        RootFolder.Root.FullPath = Settings.NoteFolder;
        RootFolder.Refresh();
        RestoreSavedSelection();
        ApplyLocalization();
        Localizer.LanguageChanged += OnLanguageChanged;
        RootFolder.Changed += (_, _) => OnRootFolderChanged();
        AppSettings.StartRoamingWatcher();
        Win32Properties.AddWndProcHookCallback(this, WndProc);
        Opened += OnFirstOpen;
        Activated += (_, _) =>
        {
            EnsureVisible();
            if (_editor == null && !_filter.IsKeyboardFocusWithin && !_tree.IsKeyboardFocusWithin)
                FocusTree();
        };
        _memoryTrimTimer.Tick += (_, _) =>
        {
            _memoryTrimTimer.Stop();
            if (IsVisible || SettingsDialog != null) return;
            GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
        };
        Closing += (_, e) =>
        {
            SaveSelection();
            if (e.CloseReason != WindowCloseReason.WindowClosing) return;
            e.Cancel = true;
            _filterImClient.ResetComposition();
            Hide();
            ScheduleMemoryTrim();
        };
    }

    private void OnFirstOpen(object? sender, EventArgs args)
    {
        Opened -= OnFirstOpen;
        RegisterWakeUpHotkey(Settings.WakeUpKey);
        ScrollSelectedIntoView();
        FocusTree();
        StartUpdates();
    }

    internal static Button ButtonFor(string label, Action action)
    {
        var button = new Button { Content = label };
        button.Click += (_, _) => action();
        return button;
    }

    private static Button MakeToolbarButton(string name, StreamGeometry icon, string tip, Action action)
    {
        var button = new Button
        {
            Name = name,
            Focusable = false,
            Content = Icons.Create(icon, 15),
        };
        button.Classes.Add("icon-ghost");
        ToolTip.SetTip(button, tip);
        AutomationProperties.SetName(button, tip);
        button.Click += (_, _) => action();
        return button;
    }

    private static MenuItem MakeMenuItem(string header, StreamGeometry icon, KeyGesture? gesture, Action action)
    {
        var item = new MenuItem
        {
            Header = header,
            Icon = Icons.Create(icon, 14, AppTheme.TextSecondaryBrush),
            InputGesture = gesture,
        };
        item.Click += (_, _) => action();
        return item;
    }

    private static void SetToolbarButtonTip(Button button, string key)
    {
        var tip = Localizer.Get(key);
        ToolTip.SetTip(button, tip);
        AutomationProperties.SetName(button, tip);
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        if (Dispatcher.UIThread.CheckAccess()) ApplyLocalization();
        else Dispatcher.UIThread.Post(ApplyLocalization);
    }

    private void ApplyLocalization()
    {
        Title = Localizer.Get(LocKeys.AppTitle);
        _filterImClient.UpdatePlaceholder(Localizer.Get(LocKeys.SearchPlaceholder));
        ToolTip.SetTip(_clearFilterButton, Localizer.Get(LocKeys.ClearFilterTooltip));
        AutomationProperties.SetName(_clearFilterButton, Localizer.Get(LocKeys.ClearFilter));
        UpdateScopePillVisual();

        SetToolbarButtonTip(_newFileBtn, LocKeys.ToolbarNewFile);
        SetToolbarButtonTip(_newFolderBtn, LocKeys.ToolbarNewFolder);
        SetToolbarButtonTip(_renameBtn, LocKeys.ToolbarRename);
        SetToolbarButtonTip(_deleteBtn, LocKeys.ToolbarDelete);
        SetToolbarButtonTip(_refreshBtn, LocKeys.ToolbarRefresh);
        SetToolbarButtonTip(_settingsBtn, LocKeys.ToolbarSettings);

        _ctxOpen.Header = Localizer.Get(LocKeys.MenuOpen);
        _ctxExplore.Header = Localizer.Get(LocKeys.MenuShowInExplorer);
        _ctxNewFile.Header = Localizer.Get(LocKeys.MenuNewFile);
        _ctxNewFolder.Header = Localizer.Get(LocKeys.MenuNewFolder);
        _ctxRename.Header = Localizer.Get(LocKeys.MenuRename);
        _ctxDelete.Header = Localizer.Get(LocKeys.MenuDelete);
        _ctxCopy.Header = Localizer.Get(LocKeys.MenuCopy);
        _ctxCut.Header = Localizer.Get(LocKeys.MenuCut);
        _ctxPaste.Header = Localizer.Get(LocKeys.MenuPaste);

        if (_editor != null && _editing != null)
        {
            _editor.PlaceholderText = _creating
                ? Localizer.Get(_editing.IsFolder ? LocKeys.InlineFolderNamePlaceholder : LocKeys.InlineNoteNamePlaceholder)
                : Localizer.Get(LocKeys.InlineNewNamePlaceholder);
        }
        else if (_rows.Count > 0)
        {
            var selectedIndex = _tree.SelectedIndex;
            _tree.ItemsSource = _rows.ToArray();
            if (selectedIndex >= 0 && selectedIndex < _rows.Count)
                _tree.SelectedIndex = selectedIndex;
        }

        UpdateEmptyState(_currentFilters.Count > 0);
        _statusTimer.Stop();
        _transientStatus = false;
        UpdateStatus();
    }

    private void UpdateScopePillVisual()
    {
        var all = _all.IsChecked == true;
        var icon = Icons.Create(all ? Icons.Globe : Icons.FolderScope, 13);
        var label = new TextBlock
        {
            Text = Localizer.Get(all ? LocKeys.ScopeAll : LocKeys.ScopeLocal),
            VerticalAlignment = VerticalAlignment.Center,
        };
        _all.Content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 5,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { icon, label },
        };
        ToolTip.SetTip(_all, Localizer.Get(all ? LocKeys.ScopeAllTooltip : LocKeys.ScopeLocalTooltip));
    }

    private void UpdateToolbarState()
    {
        var hasSelection = Selected != null && !IsEditingNode;
        _newFileBtn.IsEnabled = !IsEditingNode;
        _newFolderBtn.IsEnabled = !IsEditingNode;
        _renameBtn.IsEnabled = hasSelection;
        _deleteBtn.IsEnabled = hasSelection;
        _refreshBtn.IsEnabled = !IsEditingNode;
    }

    private void UpdateContextMenuState()
    {
        var hasSelection = Selected != null && !IsEditingNode;
        var hasRoot = Directory.Exists(RootFolder.Root.FullPath) && !IsEditingNode;
        _ctxOpen.IsEnabled = hasSelection;
        _ctxExplore.IsEnabled = hasSelection;
        _ctxRename.IsEnabled = hasSelection;
        _ctxDelete.IsEnabled = hasSelection;
        _ctxCopy.IsEnabled = hasSelection;
        _ctxCut.IsEnabled = hasSelection;
        _ctxNewFile.IsEnabled = hasRoot;
        _ctxNewFolder.IsEnabled = hasRoot;
        _ctxPaste.IsEnabled = hasRoot;
    }

    private Control MakeRow(Row row)
    {
        var grid = new Grid
        {
            Height = RowHeight,
            ColumnDefinitions = new("Auto,Auto,Auto,*,Auto"),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
        };

        if (row.IsCut)
            grid.Opacity = 0.45;

        // Col 0: Indent guides (16px per level with 1px subtle vertical guide line)
        if (row.Depth > 0)
        {
            var guides = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Height = RowHeight,
                VerticalAlignment = VerticalAlignment.Stretch,
            };
            for (var level = 0; level < row.Depth; level++)
            {
                var line = new Border
                {
                    Width = 1,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Margin = new Thickness(9, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Stretch,
                };
                line[!Border.BackgroundProperty] = AppTheme.Dyn(AppTheme.IndentGuideBrush);
                guides.Children.Add(new Border
                {
                    Width = 16,
                    VerticalAlignment = VerticalAlignment.Stretch,
                    Child = line,
                });
            }
            grid.Children.Add(guides);
        }

        // Col 1: Expander chevron (hidden for files and directory links)
        if (row.Doc is Folder folder && !folder.IsDirectoryLink)
        {
            var chevron = new Button
            {
                Focusable = false,
                Content = Icons.Create(row.Expanded ? Icons.ChevronDown : Icons.ChevronRight, 9, AppTheme.TextMutedBrush),
                VerticalAlignment = VerticalAlignment.Center,
            };
            chevron.Classes.Add("tree-chevron");
            chevron.Click += (_, _) => Toggle(row);
            Grid.SetColumn(chevron, 1);
            grid.Children.Add(chevron);
        }
        else
        {
            var spacer = new Border { Width = 20, Height = 20 };
            Grid.SetColumn(spacer, 1);
            grid.Children.Add(spacer);
        }

        // Col 2: File / folder type icon
        var docIcon = Icons.ForDocument(row.Doc, row.Expanded, 15);
        var iconSlot = new Border
        {
            Width = 20,
            Margin = new Thickness(1, 0, 6, 0),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            Child = docIcon,
        };
        Grid.SetColumn(iconSlot, 2);
        grid.Children.Add(iconSlot);

        // Col 3: Name label (with search highlights) or elastic inline editor
        if (row.Editing && _editor != null)
        {
            Grid.SetColumn(_editor, 3);
            grid.Children.Add(_editor);
        }
        else
        {
            var label = BuildRowLabel(row);
            Grid.SetColumn(label, 3);
            grid.Children.Add(label);
        }

        // Col 4: Trailing micro-badges (Directory link capsule, Pinyin badge, Attachment icon)
        if (!row.Editing)
        {
            StackPanel? badges = null;
            void AddBadge(Control badge)
            {
                badges ??= new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 5,
                    Margin = new Thickness(6, 0, 4, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                };
                badges.Children.Add(badge);
            }

            if (row.Doc is Folder { IsDirectoryLink: true })
            {
                var linkText = new TextBlock { Text = Localizer.Get(LocKeys.BadgeLink), FontSize = 10, FontWeight = FontWeight.Medium };
                linkText[!TextBlock.ForegroundProperty] = AppTheme.Dyn(AppTheme.TextSecondaryBrush);
                var linkPill = new Border
                {
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(5, 1),
                    BorderThickness = new Thickness(1),
                    Child = linkText,
                };
                linkPill[!Border.BackgroundProperty] = AppTheme.Dyn(AppTheme.SubtleSurfaceBg);
                linkPill[!Border.BorderBrushProperty] = AppTheme.Dyn(AppTheme.BorderSubtleBrush);
                AddBadge(linkPill);
            }

            if (_currentFilters.Count > 0 && row.Match && row.Doc.IsPinyinMatch(_currentFilters))
            {
                var pyText = new TextBlock { Text = Localizer.Get(LocKeys.BadgePinyin), FontSize = 10, FontWeight = FontWeight.SemiBold };
                pyText[!TextBlock.ForegroundProperty] = AppTheme.Dyn(AppTheme.PinyinBadgeFg);
                var pyPill = new Border
                {
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(4, 1),
                    Child = pyText,
                };
                pyPill[!Border.BackgroundProperty] = AppTheme.Dyn(AppTheme.PinyinBadgeBg);
                ToolTip.SetTip(pyPill, Localizer.Get(LocKeys.BadgePinyinTooltip));
                AddBadge(pyPill);
            }

            if (row.Doc.IsFile && row.HasAssets)
            {
                var clip = Icons.Create(Icons.Attachment, 12, AppTheme.TextMutedBrush);
                clip.Name = "attachmentIcon";
                ToolTip.SetTip(clip, Localizer.Get(LocKeys.BadgeAssetsTooltip));
                AddBadge(clip);
            }

            if (badges != null)
            {
                Grid.SetColumn(badges, 4);
                grid.Children.Add(badges);
            }
        }

        return grid;
    }

    private TextBlock BuildRowLabel(Row row)
    {
        var tb = new TextBlock
        {
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            FontSize = 13,
            FontWeight = row.Doc.IsFolder ? FontWeight.Medium : FontWeight.Normal,
        };
        tb[!TextBlock.ForegroundProperty] = AppTheme.Dyn(row.Match ? AppTheme.TextPrimaryBrush : AppTheme.TextMutedBrush);
        AutomationProperties.SetName(tb, row.Doc.Name);

        if (_currentFilters.Count > 0 && row.Match)
        {
            var ranges = row.Doc.GetMatchRanges(_currentFilters);
            if (ranges.Count > 0)
            {
                var name = row.Doc.Name;
                var pos = 0;
                tb.Inlines ??= new InlineCollection();
                foreach (var (start, length) in ranges)
                {
                    if (start > pos)
                        tb.Inlines.Add(new Run(name[pos..start]));
                    var hit = new Run(name.Substring(start, length)) { FontWeight = FontWeight.SemiBold };
                    hit[!TextElement.BackgroundProperty] = AppTheme.Dyn(AppTheme.MatchHighlightBg);
                    hit[!TextElement.ForegroundProperty] = AppTheme.Dyn(AppTheme.MatchHighlightFg);
                    tb.Inlines.Add(hit);
                    pos = start + length;
                }
                if (pos < name.Length)
                    tb.Inlines.Add(new Run(name[pos..]));
                return tb;
            }
        }

        tb.Text = row.Doc.Name;
        return tb;
    }

    private void ExpandAncestors(Document doc)
    {
        for (var f = doc.Parent; f != null && f != RootFolder.Root; f = f.Parent)
            _expanded.Add(f.FullPath);
    }

    private void ExpandFolderAndAncestors(Folder folder)
    {
        for (var f = folder; f != null && f != RootFolder.Root; f = f.Parent)
            _expanded.Add(f.FullPath);
    }

    private void ClearFilterWithoutRestore()
    {
        _filterImClient.ResetComposition();
        if (string.IsNullOrEmpty(_filter.Text)) return;
        _suppressFilterClearRestore = true;
        try { _filter.Text = ""; }
        finally { _suppressFilterClearRestore = false; }
    }

    private void OnRootFolderChanged()
    {
        if (!string.Equals(_loadedNoteFolder, RootFolder.Root.FullPath, StringComparison.OrdinalIgnoreCase))
        {
            _loadedNoteFolder = RootFolder.Root.FullPath;
            _expanded.Clear();
            _beforeFilter = null;
        }
        else if (_expanded.Count > 0)
        {
            _expanded.RemoveWhere(p => RootFolder.FindPath(p) is not Folder);
        }
        RefreshTree();
    }

    private void RestoreSavedSelection()
    {
        _expanded.Clear();
        _loadedNoteFolder = RootFolder.Root.FullPath;
        string? selectPath = null;
        var savedRelative = AppSettings.NormalizeRelativePath(Settings.SelectedNotePath);
        if (savedRelative.Length > 0 && !string.IsNullOrWhiteSpace(RootFolder.Root.FullPath))
        {
            var candidate = Path.Combine(RootFolder.Root.FullPath, savedRelative);
            if (RootFolder.FindPath(candidate) is { } target && target != RootFolder.Root)
            {
                ExpandAncestors(target);
                selectPath = target.FullPath;
            }
        }
        RefreshTree(selectPath);
    }

    internal string GetCurrentSelectedRelativePath()
    {
        var doc = Selected?.Doc;
        var rootPath = RootFolder.Root.FullPath;
        if (doc == null || doc == RootFolder.Root || string.IsNullOrWhiteSpace(rootPath) || string.IsNullOrWhiteSpace(doc.FullPath))
            return "";
        return AppSettings.NormalizeRelativePath(Path.GetRelativePath(rootPath, doc.FullPath));
    }

    internal void SyncSelectedNotePathToSettings()
    {
        Settings.SelectedNotePath = GetCurrentSelectedRelativePath();
    }

    public void SaveSelection()
    {
        if (!string.Equals(RootFolder.Root.FullPath, AppSettings.SavedNoteFolder, StringComparison.OrdinalIgnoreCase))
            return;
        AppSettings.SaveSelectedNotePath(GetCurrentSelectedRelativePath());
    }

    private void ScrollSelectedIntoView()
    {
        if (_tree.SelectedIndex < 0 || _tree.SelectedIndex >= _rows.Count) return;
        _tree.ScrollIntoView(_tree.SelectedIndex);
        Dispatcher.UIThread.Post(() =>
        {
            if (_tree.SelectedIndex >= 0 && _tree.SelectedIndex < _rows.Count)
                _tree.ScrollIntoView(_tree.SelectedIndex);
        }, DispatcherPriority.Loaded);
    }

    private void Toggle(Row row)
    {
        if (_editor != null) return;
        if (row.Doc is Folder { IsDirectoryLink: true } link)
        {
            ShellFile.Explore(link.FullPath);
            SetStatus(Localizer.Get(LocKeys.StatusOpenedLinkedFolder, link.Name), StatusLevel.Info, autoClear: true);
            return;
        }
        if (!string.IsNullOrWhiteSpace(_filter.Text) || IsFilterComposing())
        {
            ClearFilterWithoutRestore();
            ExpandAncestors(row.Doc);
        }
        if (row.Expanded) _expanded.Remove(row.Doc.FullPath);
        else _expanded.Add(row.Doc.FullPath);
        RefreshTree(row.Doc.FullPath);
        FocusTree();
    }

    private bool IsCut(Document doc) =>
        _cutPath != null && string.Equals(doc.FullPath, _cutPath, StringComparison.OrdinalIgnoreCase);

    private void ClearFilter()
    {
        _filterImClient.ResetComposition();
        if (!string.IsNullOrEmpty(_filter.Text))
            _filter.Text = "";
    }

    private void FocusTree()
    {
        if (_tree.SelectedIndex >= 0 && _tree.ContainerFromIndex(_tree.SelectedIndex) is Control item && item.Focus())
            return;
        _tree.Focus();
    }

    // Flatten expanded paths into a single virtualized viewport, retaining unmatched ancestors.
    private void RefreshTree(string? select = null)
    {
        if (_editor != null) return;
        select ??= _pendingSelection ?? Selected?.Doc.FullPath;
        var index = _tree.SelectedIndex;
        var filterText = _filter.Text ?? "";
        var filters = filterText.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        var filterKey = string.Join('\u001F', filters);
        bool filtering = filters.Count > 0;
        _currentFilters = filters;

        if (_cutPath != null && RootFolder.FindPath(_cutPath) == null)
            _cutPath = null;

        var rows = new List<Row>();
        var root = RootFolder.Root;
        if (filtering && _all.IsChecked != true)
        {
            var parent = RootFolder.FindPath(_beforeFilter ?? "")?.Parent ?? root;
            var ancestors = new Stack<Folder>();
            for (var f = parent; f != root && f != null; f = f.Parent) ancestors.Push(f);
            foreach (var f in ancestors) rows.Add(new(f, rows.Count, true, false, IsCut: IsCut(f)));
            var beforeChildren = rows.Count;
            AddChildren(parent, rows.Count, false);
            if (rows.Count == beforeChildren) rows.Clear();
        }
        else AddChildren(root, 0, true);

        void AddChildren(Folder folder, int depth, bool recursive)
        {
            foreach (var doc in folder.SubFolders.Concat(folder.Files))
            {
                bool match = doc.MatchFilter(filters);
                bool expanded = recursive && doc.IsFolder && doc is Folder { IsDirectoryLink: false }
                    && (filtering || _expanded.Contains(doc.FullPath));
                if (!match && !expanded) continue;
                var start = rows.Count;
                rows.Add(new(doc, depth, expanded, match, HasAssets: doc.HasAssets, IsCut: IsCut(doc)));
                if (expanded) AddChildren((Folder)doc, depth + 1, true);
                if (!match && rows.Count == start + 1) rows.RemoveAt(start);
            }
        }

        var chosen = rows.FindIndex(r => string.Equals(r.Doc.FullPath, select, StringComparison.OrdinalIgnoreCase) && r.Match);
        if (chosen >= 0) _pendingSelection = null;
        else chosen = filtering ? rows.FindIndex(r => r.Match) : Math.Clamp(index, 0, Math.Max(0, rows.Count - 1));

        var visualsChanged = filterKey != _lastFilterKey;
        var sameResults = !visualsChanged && rows.SequenceEqual(_rows);
        _lastFilterKey = filterKey;

        var treeHadFocus = _tree.IsKeyboardFocusWithin;
        var emptyStateHadFocus = _emptyStatePanel.IsKeyboardFocusWithin;
        if (!sameResults)
        {
            // Keep focus anchored on the tree host while replacing item containers so the IME
            // client is never torn down and recreated mid-session.
            if ((treeHadFocus && !_tree.IsFocused) || emptyStateHadFocus)
                _tree.Focus();
            _rows = rows;
            _tree.ItemsSource = rows;
        }
        if (!sameResults || _tree.SelectedIndex != chosen)
            SelectRow(chosen);
        if (treeHadFocus && (!sameResults || !_tree.IsKeyboardFocusWithin))
            FocusTree();

        UpdateFilterBadge(filtering, rows.Count(r => r.Match));
        UpdateEmptyState(filtering);
        if (SettingsDialog == null && _editor == null && !_filter.IsKeyboardFocusWithin
            && (emptyStateHadFocus || (IsVisible && FocusManager?.GetFocusedElement() == null)))
            FocusTree();
        UpdateToolbarState();
        UpdateStatus();
    }

    private void UpdateFilterBadge(bool filtering, int matchCount)
    {
        _matchCountBadge.IsVisible = filtering;
        if (!filtering) return;
        _matchCountText.Text = matchCount.ToString();
        if (matchCount == 0)
        {
            _matchCountBadge[!Border.BackgroundProperty] = AppTheme.Dyn(AppTheme.ErrorBg);
            _matchCountText[!TextBlock.ForegroundProperty] = AppTheme.Dyn(AppTheme.ErrorFg);
        }
        else
        {
            _matchCountBadge[!Border.BackgroundProperty] = AppTheme.Dyn(AppTheme.AccentSoftBg);
            _matchCountText[!TextBlock.ForegroundProperty] = AppTheme.Dyn(AppTheme.AccentBrush);
        }
    }

    private void UpdateEmptyState(bool filtering)
    {
        if (_rows.Count > 0 || IsEditingNode)
        {
            if (_emptyStatePanel.IsKeyboardFocusWithin && _editor == null && !_filter.IsKeyboardFocusWithin)
                FocusTree();
            _emptyStatePanel.IsVisible = false;
            return;
        }

        if (_emptyStatePanel.IsKeyboardFocusWithin)
            _tree.Focus();
        _emptyStatePanel.Children.Clear();
        StreamGeometry iconGeom;
        string title;
        string subtitle;
        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 4, 0, 0),
        };

        if (string.IsNullOrWhiteSpace(Settings.NoteFolder) || !Directory.Exists(Settings.NoteFolder))
        {
            iconGeom = Icons.FolderOpen;
            title = Localizer.Get(string.IsNullOrWhiteSpace(Settings.NoteFolder)
                ? LocKeys.EmptyNoFolderTitle
                : LocKeys.EmptyFolderNotFoundTitle);
            subtitle = Localizer.Get(LocKeys.EmptyNoFolderSubtitle);
            var btn = new Button { Content = Localizer.Get(LocKeys.OpenSettings), Focusable = false };
            btn.Classes.Add("primary");
            btn.Click += (_, _) => OpenSettings();
            actions.Children.Add(btn);
        }
        else if (filtering)
        {
            iconGeom = Icons.Search;
            title = Localizer.Get(LocKeys.EmptyNoMatchesTitle);
            var query = _filter.Text?.Trim() ?? "";
            subtitle = Localizer.Get(_all.IsChecked == true
                ? LocKeys.EmptyNoMatchesAllSubtitle
                : LocKeys.EmptyNoMatchesLocalSubtitle, query);
            var clearBtn = new Button { Content = Localizer.Get(LocKeys.ClearFilter), Focusable = false };
            clearBtn.Classes.Add("secondary");
            clearBtn.Click += (_, _) => { ClearFilter(); FocusTree(); };
            actions.Children.Add(clearBtn);
            if (_all.IsChecked != true)
            {
                var allBtn = new Button { Content = Localizer.Get(LocKeys.SearchAll), Focusable = false };
                allBtn.Classes.Add("primary");
                allBtn.Click += (_, _) => _all.IsChecked = true;
                actions.Children.Add(allBtn);
            }
        }
        else
        {
            iconGeom = Icons.NewFile;
            title = Localizer.Get(LocKeys.EmptyFolderTitle);
            subtitle = Localizer.Get(LocKeys.EmptyFolderSubtitle);
            var newBtn = new Button { Content = Localizer.Get(LocKeys.NewNote), Focusable = false };
            newBtn.Classes.Add("primary");
            newBtn.Click += (_, _) => Command(Key.N);
            var folderBtn = new Button { Content = Localizer.Get(LocKeys.MenuNewFolder), Focusable = false };
            folderBtn.Classes.Add("secondary");
            folderBtn.Click += (_, _) => Command(Key.F7);
            actions.Children.Add(newBtn);
            actions.Children.Add(folderBtn);
        }

        var iconWrap = new Border
        {
            Width = 44,
            Height = 44,
            CornerRadius = new CornerRadius(22),
            HorizontalAlignment = HorizontalAlignment.Center,
            Child = Icons.Create(iconGeom, 20, AppTheme.TextSecondaryBrush),
        };
        iconWrap[!Border.BackgroundProperty] = AppTheme.Dyn(AppTheme.SubtleSurfaceBg);

        var titleBlock = new TextBlock
        {
            Text = title,
            FontSize = 14,
            FontWeight = FontWeight.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
        };
        titleBlock[!TextBlock.ForegroundProperty] = AppTheme.Dyn(AppTheme.TextPrimaryBrush);

        var subBlock = new TextBlock
        {
            Text = subtitle,
            FontSize = 12.5,
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
        };
        subBlock[!TextBlock.ForegroundProperty] = AppTheme.Dyn(AppTheme.TextSecondaryBrush);

        _emptyStatePanel.Children.Add(iconWrap);
        _emptyStatePanel.Children.Add(titleBlock);
        _emptyStatePanel.Children.Add(subBlock);
        _emptyStatePanel.Children.Add(actions);
        _emptyStatePanel.IsVisible = true;
    }

    private void UpdateStatus()
    {
        UpdateHotkeyBadge();
        var hotkeyError = HotkeyError;
        if (_transientStatus && hotkeyError == null)
            return;

        if (hotkeyError != null)
        {
            ApplyStatusVisual(hotkeyError, StatusLevel.Warning);
        }
        else if (Settings.NoteFolder.Length == 0)
        {
            ApplyStatusVisual(Localizer.Get(LocKeys.StatusChooseNotesFolder), StatusLevel.Info);
        }
        else
        {
            var count = _rows.Count(r => r.Match);
            var summary = Localizer.Get(
                count == 1 ? LocKeys.StatusItemCountSingular : LocKeys.StatusItemCountPlural,
                count, Settings.NoteFolder);
            ApplyStatusVisual(summary, StatusLevel.Normal);
        }
    }

    private void ApplyStatusVisual(string text, StatusLevel level)
    {
        _status.Text = text;
        ToolTip.SetTip(_status, text);

        var (icon, fgKey) = level switch
        {
            StatusLevel.Info => (Icons.Info, AppTheme.InfoFg),
            StatusLevel.Success => (Icons.Success, AppTheme.SuccessFg),
            StatusLevel.Warning => (Icons.Warning, AppTheme.WarningFg),
            StatusLevel.Error => (Icons.Error, AppTheme.ErrorFg),
            _ => (null, AppTheme.TextSecondaryBrush),
        };

        _status[!TextBlock.ForegroundProperty] = AppTheme.Dyn(fgKey);
        if (icon != null)
        {
            _statusIcon.Data = icon;
            _statusIcon[!PathIcon.ForegroundProperty] = AppTheme.Dyn(fgKey);
            _statusIcon.IsVisible = true;
        }
        else
        {
            _statusIcon.IsVisible = false;
        }
    }

    private void UpdateHotkeyBadge()
    {
        var hotkeyError = HotkeyError;
        var hasError = hotkeyError != null;
        _hotkeyBadge.Classes.Set("warning", hasError);

        var display = hasError
            ? Localizer.Get(LocKeys.HotkeyConflict)
            : string.IsNullOrWhiteSpace(Settings.WakeUpKey) ? Localizer.Get(LocKeys.NoShortcut) : Settings.WakeUpKey;
        var badgeIcon = Icons.Create(hasError ? Icons.Warning : Icons.Keyboard, 11);
        var badgeText = new TextBlock
        {
            Text = display,
            FontSize = 11,
            FontWeight = hasError ? FontWeight.SemiBold : FontWeight.Normal,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _hotkeyBadge.Content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 5,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { badgeIcon, badgeText },
        };
        ToolTip.SetTip(_hotkeyBadge, hasError
            ? Localizer.Get(LocKeys.HotkeyBadgeConflictTooltip, hotkeyError!)
            : Localizer.Get(LocKeys.HotkeyBadgeTooltip, display));
    }

    private void SelectRow(int index)
    {
        if (index < 0 || index >= _rows.Count) return;
        _tree.SelectedIndex = index;
        _tree.ScrollIntoView(index);
    }

    private void OnTextInputMethodClientRequested(object? sender, TextInputMethodClientRequestedEventArgs e)
    {
        if (e.Client != null || _editor != null || _filter.IsKeyboardFocusWithin)
            return;

        _filterImClient.SetFocusHost(e.Source as Visual ?? this);
        e.Client = _filterImClient;
        e.Handled = true;
    }

    private bool IsFilterComposing() =>
        _filterImClient.IsComposing || !string.IsNullOrEmpty(_filterImClient.PresenterPreeditText);

    private static bool IsTextBoxComposing(TextBox box) =>
        !string.IsNullOrEmpty(box.FindDescendantOfType<TextPresenter>()?.PreeditText);

    private void OnShortcut(object? sender, KeyEventArgs e)
    {
        if (_editor != null)
        {
            if (IsTextBoxComposing(_editor))
                return;
            if (e.Key is Key.Enter or Key.Escape)
            {
                e.Handled = true;
                FinishEdit(e.Key == Key.Enter);
            }
            return;
        }
        if (IsFilterComposing())
            return;
        var key = e.Key;
        bool tree = !_filter.IsKeyboardFocusWithin;
        var shortcut = e.KeyModifiers switch
        {
            KeyModifiers.Control | KeyModifiers.Alt => key == Key.S,
            KeyModifiers.Control => key is Key.N or Key.R or Key.F or Key.L || tree && key is Key.C or Key.X or Key.V,
            KeyModifiers.None => key is Key.Enter or Key.Escape or Key.Up or Key.Down
                or Key.PageUp or Key.PageDown or Key.F2 or Key.F5 or Key.F7
                || tree && key is Key.Delete or Key.Back or Key.Left or Key.Right or Key.Home or Key.End,
            _ => false,
        };
        if (!shortcut) return;
        e.Handled = true;
        Command(key);
    }

    private async void Command(Key key)
    {
        if (_editor != null) return;
        var row = Selected;
        var doc = row?.Doc;
        try
        {
            switch (key)
            {
                case Key.F or Key.L:
                    _filter.Focus();
                    _filter.SelectAll();
                    break;
                case Key.S: OpenSettings(); break;
                case Key.R or Key.F5:
                    RootFolder.Refresh();
                    SetStatus(Localizer.Get(LocKeys.StatusRefreshedTree), StatusLevel.Info, autoClear: true);
                    break;
                case Key.Back:
                    if (_filter.Text is { Length: > 0 } text)
                    {
                        _filterImClient.ResetComposition();
                        _filter.Text = text[..^1];
                        _filter.CaretIndex = _filter.Text.Length;
                    }
                    break;
                case Key.Escape:
                    if (string.IsNullOrEmpty(_filter.Text) && !IsFilterComposing())
                    {
                        SaveSelection();
                        _filterImClient.ResetComposition();
                        Hide();
                        ScheduleMemoryTrim();
                    }
                    else
                    {
                        ClearFilter();
                        FocusTree();
                    }
                    break;
                case Key.Home:
                    var first = _rows.FindIndex(r => r.Match);
                    SelectRow(first >= 0 ? first : 0);
                    FocusTree();
                    break;
                case Key.End:
                    var last = _rows.FindLastIndex(r => r.Match);
                    SelectRow(last >= 0 ? last : _rows.Count - 1);
                    FocusTree();
                    break;
                case Key.Up or Key.Down or Key.PageUp or Key.PageDown:
                    var direction = key is Key.Up or Key.PageUp ? -1 : 1;
                    var step = key is Key.PageUp or Key.PageDown ? Math.Max(1, (int)(_tree.Bounds.Height / RowHeight)) : 1;
                    if (!NavigateMatches(direction, step))
                        SelectRow(Math.Clamp(_tree.SelectedIndex + direction * step, 0, Math.Max(0, _rows.Count - 1)));
                    FocusTree();
                    break;
                case Key.Left when row != null:
                    if (row.Expanded) Toggle(row);
                    else { SelectRow(_rows.FindIndex(r => r.Doc == doc!.Parent)); FocusTree(); }
                    break;
                case Key.Right when row != null && doc is Folder rightFolder:
                    if (rightFolder.IsDirectoryLink)
                    {
                        ShellFile.Explore(rightFolder.FullPath);
                        SetStatus(Localizer.Get(LocKeys.StatusOpenedLinkedFolder, rightFolder.Name), StatusLevel.Info, autoClear: true);
                    }
                    else if (!row.Expanded) Toggle(row);
                    else { SelectRow(_rows.FindIndex(r => r.Doc.Parent == doc)); FocusTree(); }
                    break;
                case Key.Enter when doc is Folder folder:
                    if (folder.IsDirectoryLink)
                    {
                        ShellFile.Explore(folder.FullPath);
                        SetStatus(Localizer.Get(LocKeys.StatusOpenedLinkedFolder, folder.Name), StatusLevel.Info, autoClear: true);
                        break;
                    }
                    ExpandFolderAndAncestors(folder);
                    ClearFilterWithoutRestore();
                    RefreshTree(folder.SubFolders.FirstOrDefault()?.FullPath ?? folder.Files.FirstOrDefault()?.FullPath ?? folder.FullPath);
                    FocusTree();
                    break;
                case Key.Enter: doc?.OpenFile(); break;
                case Key.N or Key.F7 or Key.F2: BeginEdit(key); break;
                case Key.E when doc != null: ShellFile.Explore(doc.FullPath); break;
                case Key.C when doc != null:
                    doc.CopyToClipboard();
                    if (_cutPath != null)
                    {
                        _cutPath = null;
                        RefreshTree(doc.FullPath);
                    }
                    SetStatus(Localizer.Get(LocKeys.StatusCopied, doc.Name), StatusLevel.Success, autoClear: true);
                    break;
                case Key.X when doc != null:
                    doc.CutToClipboard();
                    _cutPath = doc.FullPath;
                    RefreshTree(doc.FullPath);
                    SetStatus(Localizer.Get(LocKeys.StatusCut, doc.Name), StatusLevel.Info, autoClear: true);
                    break;
                case Key.V when Directory.Exists(RootFolder.Root.FullPath):
                    var hadCut = _cutPath != null;
                    _cutPath = null;
                    (doc ?? RootFolder.Root).PasteFromClipboard();
                    if (hadCut) RefreshTree();
                    break;
                case Key.Delete when doc != null:
                    if (await Dialog.Ask(this, Localizer.Get(LocKeys.ConfirmDeleteMessage, doc.Name),
                        Localizer.Get(LocKeys.MenuDelete), Localizer.Get(LocKeys.Cancel),
                        title: Localizer.Get(LocKeys.ConfirmDeleteTitle), kind: DialogKind.Danger) == true)
                    {
                        var current = _tree.SelectedIndex;
                        _pendingSelection = current + 1 < _rows.Count ? _rows[current + 1].Doc.FullPath
                            : current > 0 ? _rows[current - 1].Doc.FullPath : null;
                        if (doc.DeleteInFileSystem())
                            SetStatus(Localizer.Get(LocKeys.StatusMovedToRecycleBin, doc.Name), StatusLevel.Info, autoClear: true);
                        else
                            _pendingSelection = null;
                    }
                    FocusTree();
                    break;
            }
        }
        catch (Exception ex) { SetStatus(ex.Message, StatusLevel.Error); }
    }

    private bool NavigateMatches(int direction, int count)
    {
        if (string.IsNullOrWhiteSpace(_filter.Text) || _all.IsChecked != true || _tree.SelectedIndex < 0)
            return false;
        var target = -1;
        var remaining = Math.Max(1, count);
        for (var i = _tree.SelectedIndex + direction; i >= 0 && i < _rows.Count; i += direction)
        {
            if (!_rows[i].Match)
                continue;
            target = i;
            if (--remaining == 0)
                break;
        }
        if (target >= 0)
            SelectRow(target);
        return true;
    }

    private void BeginEdit(Key key)
    {
        var doc = Selected?.Doc;
        _creating = key != Key.F2;
        if (!_creating && doc == null) return;
        var parent = _creating ? doc as Folder ?? doc?.Parent ?? RootFolder.Root : doc!.Parent!;
        if (!Directory.Exists(parent.FullPath)) { OpenSettings(); return; }
        ClearFilterWithoutRestore();
        ExpandFolderAndAncestors(parent);
        RefreshTree(doc?.FullPath);
        _editing = _creating ? (key == Key.N ? new Document { Parent = parent } : new Folder { Parent = parent }) : doc!;
        var index = _creating ? _rows.FindIndex(r => r.Doc == parent) + 1 : _tree.SelectedIndex;
        if (index < 0) return;
        var depth = _creating ? index == 0 ? 0 : _rows[index - 1].Depth + 1 : _rows[index].Depth;

        _editor = new TextBox
        {
            Name = "inlineEditor",
            Text = _editing.Name,
            PlaceholderText = _creating
                ? Localizer.Get(_editing.IsFolder ? LocKeys.InlineFolderNamePlaceholder : LocKeys.InlineNoteNamePlaceholder)
                : Localizer.Get(LocKeys.InlineNewNamePlaceholder),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            MinHeight = 24,
            Height = 26,
            Padding = new Thickness(6, 2),
            FontSize = 13,
            CornerRadius = new CornerRadius(5),
        };
        _editor.TextChanged += (_, _) => _editor?.Classes.Remove("input-error");
        _editor.AttachedToVisualTree += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            if (_editor == null) return;
            _editor.Focus();
            if (!_creating && _editing is { IsFile: true } editingFile)
            {
                var ext = Path.GetExtension(editingFile.Name);
                var stemLength = ext.Length > 0 && editingFile.Name.Length > ext.Length
                    ? editingFile.Name.Length - ext.Length
                    : editingFile.Name.Length;
                _editor.CaretIndex = stemLength;
                _editor.SelectionStart = 0;
                _editor.SelectionEnd = stemLength;
            }
            else
            {
                _editor.SelectAll();
            }
        });
        _editor.LostFocus += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            if (_editor is { IsKeyboardFocusWithin: false }) FinishEdit(false);
        });

        var replacement = new Row(_editing, depth, false, true, true, HasAssets: _editing.HasAssets, IsCut: IsCut(_editing));
        _rows = [.. _rows];
        if (_creating) _rows.Insert(index, replacement);
        else _rows[index] = replacement;
        _emptyStatePanel.IsVisible = false;
        _tree.ItemsSource = _rows.ToArray();
        SelectRow(index);
        UpdateToolbarState();
    }

    private void FinishEdit(bool save)
    {
        var name = _editor?.Text?.Trim();
        var doc = _editing!;
        if (save && !string.IsNullOrEmpty(name))
        {
            try
            {
                if (!Document.IsValidName(name))
                    throw new IOException(Localizer.Get(LocKeys.ErrorInvalidFileName));
                var path = Path.Combine(doc.Parent!.FullPath, name);
                if (!_creating)
                {
                    if (!doc.RenameInFileSystem(name))
                        throw new IOException(Localizer.Get(LocKeys.ErrorRenameFailed));
                }
                else if (File.Exists(path) || Directory.Exists(path)) throw new IOException(Localizer.Get(LocKeys.ErrorNameInUse));
                else if (doc.IsFolder) Directory.CreateDirectory(path);
                else
                {
                    var template = Path.Combine(AppSettings.NewFilesDirectory, Path.GetExtension(path));
                    if (File.Exists(template)) File.Copy(template, path);
                    else File.Open(path, FileMode.CreateNew, FileAccess.Write).Dispose();
                }
                _pendingSelection = path;
                RootFolder.Refresh();
            }
            catch (Exception ex)
            {
                _editor?.Classes.Add("input-error");
                SetStatus(ex.Message, StatusLevel.Error);
                return;
            }
        }
        _editor = null;
        _editing = null;
        RefreshTree();
        FocusTree();
        if (FocusManager?.GetFocusedElement() is Interactive focused)
        {
            focused.RaiseEvent(new TextInputMethodClientRequeryRequestedEventArgs
            {
                RoutedEvent = InputMethod.TextInputMethodClientRequeryRequestedEvent,
            });
        }
    }

    public async void OpenSettings()
    {
        if (SettingsDialog != null) { SettingsDialog.Activate(); return; }
        SettingsDialog = new SettingsWindow(this);
        try { await SettingsDialog.ShowDialog(this); }
        finally { SettingsDialog = null; UpdateStatus(); FocusTree(); }
    }

    private void ScheduleMemoryTrim()
    {
        _memoryTrimTimer.Stop();
        _memoryTrimTimer.Start();
    }

    public void ShowApp()
    {
        if (!IsVisible) Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        EnsureVisible();
        Activate();
        if (SettingsDialog != null)
            SettingsDialog.Activate();
        else if (_editor == null && !_filter.IsKeyboardFocusWithin)
            FocusTree();
    }

    private void EnsureVisible()
    {
        if (WindowState != WindowState.Normal ||
            (Screens.ScreenFromWindow(this) ?? Screens.Primary)?.WorkingArea is not { } area) return;
        var size = PixelSize.FromSize(Bounds.Size, RenderScaling);
        Position = new(Math.Clamp(Position.X, area.X, Math.Max(area.X, area.Right - size.Width)),
            Math.Clamp(Position.Y, area.Y, Math.Max(area.Y, area.Bottom - size.Height)));
    }

#if DEBUG
    internal TextBox DebugFilterBox => _filter;
    internal ListBox DebugTree => _tree;
    internal StackPanel DebugEmptyStatePanel => _emptyStatePanel;
    internal TextBox? DebugInlineEditor => _editor;
    internal int DebugMatchCount => _rows.Count(r => r.Match);
    internal string? DebugSelectedPath => Selected?.Doc.FullPath;
    internal string? DebugSelectedName => Selected?.Doc.Name;
    internal string DebugFilterPreeditText => _filterImClient.PresenterPreeditText ?? "";
    internal bool DebugIsFilterComposing => IsFilterComposing();
    internal void DebugFocusTree() => FocusTree();
#endif

    private sealed class FilterTextInputMethodClient : TextInputMethodClient
    {
        private readonly TextBox _filter;
        private TextPresenter? _presenter;
        private Visual? _focusHost;
        private string? _preeditText;
        private string? _savedPlaceholder;
        private bool _updatingPreedit;

        public FilterTextInputMethodClient(TextBox filter)
        {
            _filter = filter;
            _filter.TemplateApplied += (_, _) => AttachPresenter();
        }

        public bool IsComposing => !string.IsNullOrEmpty(_preeditText);
        public bool HasSavedPlaceholder => _savedPlaceholder != null;
        public string? PresenterPreeditText => EnsurePresenter()?.PreeditText;

        public override Visual TextViewVisual => (Visual?)EnsurePresenter() ?? _filter;
        public override bool SupportsPreedit => true;
        public override bool SupportsSurroundingText => false;
        public override string SurroundingText => "";

        public override TextSelection Selection
        {
            get
            {
                var end = _filter.Text?.Length ?? 0;
                return new TextSelection(end, end);
            }
            set { }
        }

        public override Rect CursorRectangle
        {
            get
            {
                var presenter = EnsurePresenter();
                Visual source;
                Rect rect;
                if (presenter != null)
                {
                    source = presenter;
                    rect = presenter.CursorRectangle;
                }
                else
                {
                    source = _filter;
                    rect = new Rect(8, 4, 1, Math.Max(16, _filter.Bounds.Height - 8));
                }

                // TextInputMethodManager transforms CursorRectangle from the focused element to VisualRoot.
                // Map the filter caret rect into the focused element's local coordinates so the OS IME
                // candidate window stays anchored to the search box regardless of which control has focus.
                var host = _focusHost;
                if (host != null && host != source && source.TransformToVisual(host) is { } toHost)
                    return rect.TransformToAABB(toHost);

                return rect;
            }
        }

        public void SetFocusHost(Visual? host)
        {
            _focusHost = host;
            AttachPresenter();
            SyncCaretToEnd();
            RaiseCursorRectangleChanged();
        }

        public void AttachPresenter()
        {
            var presenter = _filter.FindDescendantOfType<TextPresenter>();
            if (ReferenceEquals(presenter, _presenter))
                return;

            if (_presenter != null)
            {
                _presenter.CaretBoundsChanged -= OnPresenterCaretBoundsChanged;
                _presenter.PropertyChanged -= OnPresenterPropertyChanged;
            }

            _presenter = presenter;
            if (_presenter != null)
            {
                _presenter.CaretBoundsChanged += OnPresenterCaretBoundsChanged;
                _presenter.PropertyChanged += OnPresenterPropertyChanged;
            }

            RaiseTextViewVisualChanged();
            RaiseCursorRectangleChanged();
        }

        public void OnFilterTextChanged(bool fromTextInput)
        {
            if (_filter.IsKeyboardFocusWithin)
            {
                if (IsComposing || HasSavedPlaceholder)
                    ResetComposition(notifyIme: false, clearPresenter: false);
            }
            else if (!fromTextInput)
            {
                ResetComposition(notifyIme: true);
            }
            else if ((IsComposing || HasSavedPlaceholder) && string.IsNullOrEmpty(PresenterPreeditText))
            {
                ResetComposition(notifyIme: false, clearPresenter: false);
            }

            RaiseCursorRectangleChanged();
        }

        public void ResetComposition(bool notifyIme = true, bool clearPresenter = true)
        {
            var presenter = EnsurePresenter();
            var hadPresenterPreedit = clearPresenter
                && presenter != null
                && (!string.IsNullOrEmpty(presenter.PreeditText) || presenter.PreeditTextCursorPosition != null);
            if (!IsComposing && !HasSavedPlaceholder && !hadPresenterPreedit)
                return;

            _preeditText = null;
            RestorePlaceholder();

            if (hadPresenterPreedit && presenter != null)
            {
                _updatingPreedit = true;
                try
                {
                    presenter.SetCurrentValue(TextPresenter.PreeditTextProperty, null);
                    presenter.SetCurrentValue(TextPresenter.PreeditTextCursorPositionProperty, null);
                }
                finally
                {
                    _updatingPreedit = false;
                }
            }

            if (notifyIme)
                RequestReset();

            RaiseCursorRectangleChanged();
        }

        public override void SetPreeditText(string? preeditText) => SetPreeditText(preeditText, null);

        public override void SetPreeditText(string? preeditText, int? cursorPos)
        {
            _preeditText = preeditText;
            var hasPreedit = !string.IsNullOrEmpty(preeditText);

            if (hasPreedit)
            {
                SyncCaretToEnd();
                if (_savedPlaceholder == null && !string.IsNullOrEmpty(_filter.PlaceholderText))
                {
                    _savedPlaceholder = _filter.PlaceholderText;
                    _filter.PlaceholderText = "";
                }
            }
            else
            {
                RestorePlaceholder();
            }

            var presenter = EnsurePresenter();
            if (presenter != null)
            {
                _updatingPreedit = true;
                try
                {
                    presenter.SetCurrentValue(TextPresenter.PreeditTextProperty, preeditText);
                    presenter.SetCurrentValue(TextPresenter.PreeditTextCursorPositionProperty, cursorPos);
                }
                finally
                {
                    _updatingPreedit = false;
                }
            }

            RaiseCursorRectangleChanged();
        }

        private void RestorePlaceholder()
        {
            if (_savedPlaceholder != null)
            {
                _filter.PlaceholderText = _savedPlaceholder;
                _savedPlaceholder = null;
            }
        }

        public void UpdatePlaceholder(string text)
        {
            if (_savedPlaceholder != null)
                _savedPlaceholder = text;
            else
                _filter.PlaceholderText = text;
        }

        private void SyncCaretToEnd()
        {
            if (_filter.IsKeyboardFocusWithin)
                return;
            var end = _filter.Text?.Length ?? 0;
            if (_filter.CaretIndex != end)
                _filter.CaretIndex = end;
            if (_filter.SelectionStart != end || _filter.SelectionEnd != end)
            {
                _filter.SelectionStart = end;
                _filter.SelectionEnd = end;
            }
            var presenter = EnsurePresenter();
            if (presenter != null && presenter.CaretIndex != end)
                presenter.SetCurrentValue(TextPresenter.CaretIndexProperty, end);
        }

        private TextPresenter? EnsurePresenter()
        {
            if (_presenter == null)
                AttachPresenter();
            return _presenter;
        }

        private void OnPresenterCaretBoundsChanged(object? sender, EventArgs e) => RaiseCursorRectangleChanged();

        private void OnPresenterPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (_updatingPreedit || e.Property != TextPresenter.PreeditTextProperty)
                return;
            if (string.IsNullOrEmpty(e.NewValue as string) && (IsComposing || HasSavedPlaceholder))
            {
                _preeditText = null;
                RestorePlaceholder();
                RaiseCursorRectangleChanged();
            }
        }
    }
}
