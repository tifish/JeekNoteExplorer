using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Win32;

namespace JeekNoteExplorer;

sealed partial class MainWindow : Window
{
    public static MainWindow? Instance { get; private set; }
    public SettingsWindow? SettingsDialog { get; private set; }

    private readonly TextBox _filter = new() { Name = "filterTextBox", PlaceholderText = "Filter notes" };
    private readonly CheckBox _all = new() { Name = "filterAllCheckBox", Content = "Filter all", IsChecked = true };
    private readonly ListBox _tree = new() { Name = "noteTreeView" };
    private readonly TextBlock _status = new() { TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly HashSet<string> _collapsed = new(StringComparer.OrdinalIgnoreCase);
    private List<Row> _rows = [];
    private sealed record Row(Document Doc, int Depth, bool Expanded, bool Match, bool Editing = false);
    private Row? Selected => _tree.SelectedItem as Row;
    private string? _beforeFilter;
    private string? _hotkeyError;
    private string? _pendingSelection;
    private TextBox? _editor;
    private Document? _editing;
    private bool _creating;
    public int RowCount => _rows.Count;
    internal bool IsEditingNode => _editor != null;
    internal void SetStatus(string text) => _status.Text = text;

    public MainWindow()
    {
        Instance = this;
        Title = "Jeek Note";
        Width = 530;
        Height = 690;
        MinWidth = 440;
        MinHeight = 300;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        using var icon = AssetLoader.Open(new Uri("avares://JeekNoteExplorer/Resources/App.ico"));
        Icon = new WindowIcon(icon);
        var grid = new Grid { RowDefinitions = new("Auto,*,Auto,Auto"), Margin = new(12), RowSpacing = 8 };
        var search = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 12 };
        search.Children.Add(_filter);
        Grid.SetColumn(_all, 1);
        search.Children.Add(_all);
        grid.Children.Add(search);
        Grid.SetRow(_tree, 1);
        grid.Children.Add(_tree);
        Grid.SetRow(_status, 2);
        grid.Children.Add(_status);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        foreach (var (label, key) in new[] { ("New file", Key.N), ("Folder", Key.F7), ("Rename", Key.F2),
                     ("Delete", Key.Delete), ("Settings", Key.S) })
            buttons.Children.Add(ButtonFor(label, () => Command(key)));
        Grid.SetRow(buttons, 3);
        grid.Children.Add(buttons);
        Content = grid;

        _tree.ItemTemplate = new FuncDataTemplate<Row>((row, _) => row == null ? null : MakeRow(row));
        _tree.ContextMenu = new ContextMenu();
        foreach (var (label, key) in new[] { ("Open", Key.Enter), ("New file    Ctrl+N", Key.N),
                     ("New folder    F7", Key.F7), ("Show in Explorer", Key.E), ("Rename    F2", Key.F2),
                     ("Delete    Del", Key.Delete), ("Copy    Ctrl+C", Key.C), ("Cut    Ctrl+X", Key.X),
                     ("Paste    Ctrl+V", Key.V) })
        {
            var item = new MenuItem { Header = label };
            item.Click += (_, _) => Command(key);
            _tree.ContextMenu.Items.Add(item);
        }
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
        _filter.TextChanged += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(_filter.Text)) _beforeFilter = null;
            else _beforeFilter ??= Selected?.Doc.FullPath;
            RefreshTree();
        };
        _all.IsCheckedChanged += (_, _) => { RefreshTree(); _tree.Focus(); };
        AddHandler(KeyDownEvent, OnShortcut, RoutingStrategies.Tunnel);
        AddHandler(TextInputEvent, (_, e) =>
        {
            if (_editor != null || _filter.IsKeyboardFocusWithin || string.IsNullOrEmpty(e.Text)) return;
            _filter.Text += e.Text;
            _filter.CaretIndex = _filter.Text.Length;
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
        RootFolder.Changed += (_, _) => RefreshTree();
        RootFolder.Root.FullPath = Settings.NoteFolder;
        RootFolder.Refresh();
        AppSettings.StartRoamingWatcher();
        Win32Properties.AddWndProcHookCallback(this, WndProc);
        Opened += OnFirstOpen;
        Activated += (_, _) => EnsureVisible();
        Closing += (_, e) =>
        {
            if (e.CloseReason != WindowCloseReason.WindowClosing) return;
            e.Cancel = true;
            Hide();
        };
    }

    private void OnFirstOpen(object? sender, EventArgs args)
    {
        Opened -= OnFirstOpen;
        RegisterWakeUpHotkey(Settings.WakeUpKey);
        _tree.Focus();
        StartUpdates();
    }

    internal static Button ButtonFor(string label, Action action)
    {
        var button = new Button { Content = label };
        button.Click += (_, _) => action();
        return button;
    }

    private Control MakeRow(Row row)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(row.Depth * 18, 0, 0, 0) };
        if (row.Doc.IsFolder)
        {
            var toggle = ButtonFor(row.Expanded ? "▾" : "▸", () => Toggle(row));
            toggle.Padding = new(3, 0);
            toggle.Width = 24;
            toggle.Focusable = false;
            panel.Children.Add(toggle);
        }
        else panel.Children.Add(new TextBlock { Text = "·", Width = 24, TextAlignment = TextAlignment.Center });
        panel.Children.Add(row.Editing ? _editor! : new TextBlock
        {
            Text = row.Doc.Name, VerticalAlignment = VerticalAlignment.Center,
            Opacity = row.Match ? 1 : .6, FontWeight = row.Doc.IsFolder ? FontWeight.SemiBold : FontWeight.Normal,
        });
        return panel;
    }

    private void Toggle(Row row)
    {
        if (_editor != null) return;
        if (!string.IsNullOrWhiteSpace(_filter.Text))
        {
            _filter.Text = "";
            for (var f = row.Doc.Parent; f != null; f = f.Parent) _collapsed.Remove(f.FullPath);
        }
        if (row.Expanded) _collapsed.Add(row.Doc.FullPath);
        else _collapsed.Remove(row.Doc.FullPath);
        RefreshTree(row.Doc.FullPath);
    }

    // Flatten expanded paths into a single virtualized viewport, retaining unmatched ancestors.
    private void RefreshTree(string? select = null)
    {
        if (_editor != null) return;
        select ??= _pendingSelection ?? Selected?.Doc.FullPath;
        var index = _tree.SelectedIndex;
        var filters = (_filter.Text ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        bool filtering = filters.Count > 0;
        var rows = new List<Row>();
        var root = RootFolder.Root;
        if (filtering && _all.IsChecked != true)
        {
            var parent = RootFolder.FindPath(_beforeFilter ?? "")?.Parent ?? root;
            var ancestors = new Stack<Folder>();
            for (var f = parent; f != root && f != null; f = f.Parent) ancestors.Push(f);
            foreach (var f in ancestors) rows.Add(new(f, rows.Count, true, false));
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
                bool expanded = recursive && doc.IsFolder && (filtering || !_collapsed.Contains(doc.FullPath));
                if (!match && !expanded) continue;
                var start = rows.Count;
                rows.Add(new(doc, depth, expanded, match));
                if (expanded) AddChildren((Folder)doc, depth + 1, true);
                if (!match && rows.Count == start + 1) rows.RemoveAt(start);
            }
        }

        var chosen = rows.FindIndex(r => string.Equals(r.Doc.FullPath, select, StringComparison.OrdinalIgnoreCase) && r.Match);
        if (chosen >= 0) _pendingSelection = null;
        else chosen = filtering ? rows.FindIndex(r => r.Match) : Math.Clamp(index, 0, Math.Max(0, rows.Count - 1));
        var sameResults = rows.SequenceEqual(_rows);
        if (!sameResults)
        {
            _rows = rows;
            _tree.ItemsSource = rows;
        }
        if (!sameResults || _tree.SelectedIndex != chosen)
            SelectRow(chosen);
        UpdateStatus();
    }

    private void UpdateStatus() => _status.Text = _hotkeyError ?? (Settings.NoteFolder.Length == 0
        ? "Choose a notes folder in Settings."
        : $"{_rows.Count(r => r.Match)} items    {Settings.NoteFolder}");

    private void SelectRow(int index)
    {
        if (index < 0 || index >= _rows.Count) return;
        _tree.SelectedIndex = index;
        _tree.ScrollIntoView(index);
    }

    private void OnShortcut(object? sender, KeyEventArgs e)
    {
        if (_editor != null)
        {
            if (e.Key is Key.Enter or Key.Escape)
            {
                e.Handled = true;
                FinishEdit(e.Key == Key.Enter);
            }
            return;
        }
        var key = e.Key;
        bool tree = !_filter.IsKeyboardFocusWithin;
        var shortcut = e.KeyModifiers switch
        {
            KeyModifiers.Control | KeyModifiers.Alt => key == Key.S,
            KeyModifiers.Control => key is Key.N or Key.R || tree && key is Key.C or Key.X or Key.V,
            KeyModifiers.None => key is Key.Enter or Key.Escape or Key.Up or Key.Down
                or Key.PageUp or Key.PageDown or Key.F2 or Key.F5 or Key.F7
                || tree && key is Key.Delete or Key.Back or Key.Left or Key.Right,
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
                case Key.S: OpenSettings(); break;
                case Key.R or Key.F5: RootFolder.Refresh(); break;
                case Key.Back:
                    if (_filter.Text is { Length: > 0 } text) _filter.Text = text[..^1];
                    break;
                case Key.Escape:
                    if (string.IsNullOrEmpty(_filter.Text)) Hide();
                    else { _filter.Text = ""; _tree.Focus(); }
                    break;
                case Key.Up or Key.Down or Key.PageUp or Key.PageDown:
                    var direction = key is Key.Up or Key.PageUp ? -1 : 1;
                    var step = key is Key.PageUp or Key.PageDown ? Math.Max(1, (int)(_tree.Bounds.Height / 36)) : 1;
                    if (!NavigateMatches(direction, step))
                        SelectRow(Math.Clamp(_tree.SelectedIndex + direction * step, 0, Math.Max(0, _rows.Count - 1)));
                    _tree.Focus();
                    break;
                case Key.Left when row != null:
                    if (row.Expanded) Toggle(row);
                    else SelectRow(_rows.FindIndex(r => r.Doc == doc!.Parent));
                    break;
                case Key.Right when row != null && doc is Folder:
                    if (!row.Expanded) Toggle(row);
                    else SelectRow(_rows.FindIndex(r => r.Doc.Parent == doc));
                    break;
                case Key.Enter when doc is Folder folder:
                    for (var f = folder; f != null; f = f.Parent) _collapsed.Remove(f.FullPath);
                    _filter.Text = "";
                    RefreshTree(folder.SubFolders.FirstOrDefault()?.FullPath ?? folder.Files.FirstOrDefault()?.FullPath ?? folder.FullPath);
                    _tree.Focus();
                    break;
                case Key.Enter: doc?.OpenFile(); break;
                case Key.N or Key.F7 or Key.F2: BeginEdit(key); break;
                case Key.E when doc != null: ShellFile.Explore(doc.FullPath); break;
                case Key.C: doc?.CopyToClipboard(); break;
                case Key.X: doc?.CutToClipboard(); break;
                case Key.V when Directory.Exists(RootFolder.Root.FullPath):
                    (doc ?? RootFolder.Root).PasteFromClipboard();
                    break;
                case Key.Delete when doc != null:
                    if (await Dialog.Ask(this, $"Move {doc.Name} to the Recycle Bin?", "Delete") == true)
                    {
                        var current = _tree.SelectedIndex;
                        _pendingSelection = current + 1 < _rows.Count ? _rows[current + 1].Doc.FullPath
                            : current > 0 ? _rows[current - 1].Doc.FullPath : null;
                        if (!doc.DeleteInFileSystem())
                            _pendingSelection = null;
                    }
                    break;
            }
        }
        catch (Exception ex) { _status.Text = ex.Message; }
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
        _filter.Text = "";
        for (var f = parent; f != null; f = f.Parent) _collapsed.Remove(f.FullPath);
        RefreshTree(doc?.FullPath);
        _editing = _creating ? (key == Key.N ? new Document { Parent = parent } : new Folder { Parent = parent }) : doc!;
        var index = _creating ? _rows.FindIndex(r => r.Doc == parent) + 1 : _tree.SelectedIndex;
        if (index < 0) return;
        var depth = _creating ? index == 0 ? 0 : _rows[index - 1].Depth + 1 : _rows[index].Depth;
        _editor = new TextBox { Name = "inlineEditor", Width = 250, Text = _editing.Name };
        _editor.AttachedToVisualTree += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            _editor?.Focus();
            _editor?.SelectAll();
        });
        _editor.LostFocus += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            if (_editor is { IsKeyboardFocusWithin: false }) FinishEdit(false);
        });
        var replacement = new Row(_editing, depth, false, true, true);
        _rows = [.. _rows];
        if (_creating) _rows.Insert(index, replacement);
        else _rows[index] = replacement;
        _tree.ItemsSource = _rows.ToArray();
        SelectRow(index);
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
                    throw new IOException("Enter a single file or folder name.");
                var path = Path.Combine(doc.Parent!.FullPath, name);
                if (!_creating)
                {
                    if (!doc.RenameInFileSystem(name))
                        throw new IOException("Rename failed. Check the name, destination and attached assets.");
                }
                else if (File.Exists(path) || Directory.Exists(path)) throw new IOException("That name is already in use.");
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
            catch (Exception ex) { _status.Text = ex.Message; return; }
        }
        _editor = null;
        _editing = null;
        RefreshTree();
        _tree.Focus();
    }

    public async void OpenSettings()
    {
        if (SettingsDialog != null) { SettingsDialog.Activate(); return; }
        SettingsDialog = new SettingsWindow(this);
        try { await SettingsDialog.ShowDialog(this); }
        finally { SettingsDialog = null; _tree.Focus(); }
    }

    public void ShowApp()
    {
        if (!IsVisible) Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        EnsureVisible();
        Activate();
        SettingsDialog?.Activate();
    }

    private void EnsureVisible()
    {
        if (WindowState != WindowState.Normal ||
            (Screens.ScreenFromWindow(this) ?? Screens.Primary)?.WorkingArea is not { } area) return;
        var size = PixelSize.FromSize(Bounds.Size, RenderScaling);
        Position = new(Math.Clamp(Position.X, area.X, Math.Max(area.X, area.Right - size.Width)),
            Math.Clamp(Position.Y, area.Y, Math.Max(area.Y, area.Bottom - size.Height)));
    }
}
