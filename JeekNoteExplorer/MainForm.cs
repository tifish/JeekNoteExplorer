using System.Globalization;
using JeekTools;
using Microsoft.Extensions.Logging;
using System.Runtime.InteropServices;
using System.ComponentModel;
using ZLogger;

namespace JeekNoteExplorer;

partial class MainForm : Form
{
    private static readonly ILogger Log = LogManager.CreateLogger(nameof(MainForm));

    public static MainForm? Instance { get; private set; }

    public MainForm()
    {
        Instance = this;

        InitializeComponent();
    }

    private void MainForm_Load(object sender, EventArgs e)
    {
        RootFolder.Changed += RootFolderOnChanged;

        AppSettings.Load();
        RootFolder.Root.FullPath = Settings.NoteFolder;
        RootFolder.Refresh();

        RegisterWakeUpHotkey(Hotkey.Parse(Settings.WakeUpKey));

        AppSettings.StartRoamingWatcher();
    }

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr window, int id);

    private string? _registeredHotkey;
    private int _hotkeyId;

    internal string? RegisteredWakeUpHotkey => _hotkeyId == 0 ? null : _registeredHotkey;

    public bool RegisterWakeUpHotkey(Hotkey? hotkey)
    {
        if (hotkey == null)
        {
            if (_hotkeyId != 0)
                UnregisterHotKey(Handle, _hotkeyId);
            _hotkeyId = 0;
            _registeredHotkey = null;
            return true;
        }
        var name = hotkey.ToString();
        if (_hotkeyId != 0 && _registeredHotkey == name)
            return true;
        if (hotkey.KeyCode == Keys.None)
            return false;

        // Register the replacement before releasing the working shortcut.
        var nextId = _hotkeyId == 1 ? 2 : 1;
        uint modifiers = (hotkey.Alt ? 1u : 0) | (hotkey.Control ? 2u : 0)
            | (hotkey.Shift ? 4u : 0) | (hotkey.Windows ? 8u : 0);
        if (!RegisterHotKey(Handle, nextId, modifiers, (uint)hotkey.KeyCode))
        {
            var error = new Win32Exception(Marshal.GetLastWin32Error());
            Log.ZLogWarning(error, $"Could not register hotkey {hotkey}");
            notifyIcon.ShowBalloonTip(4000, Text, $"Could not register {hotkey}: {error.Message}", ToolTipIcon.Warning);
            return false;
        }
        if (_hotkeyId != 0)
            UnregisterHotKey(Handle, _hotkeyId);
        _hotkeyId = nextId;
        _registeredHotkey = name;
        return true;
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (_hotkeyId != 0)
            UnregisterHotKey(Handle, _hotkeyId);
        _hotkeyId = 0;
        base.OnHandleDestroyed(e);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (_registeredHotkey != null)
            RegisterWakeUpHotkey(Hotkey.Parse(_registeredHotkey));
    }

    protected override void WndProc(ref Message m)
    {
        const int WM_HOTKEY = 0x0312;
        if (m.Msg == WM_HOTKEY && _hotkeyId != 0 && m.WParam == _hotkeyId)
            ShowApp();
        else
            base.WndProc(ref m);
    }

    private void RootFolderOnChanged(object? sender, EventArgs e)
    {
        RefreshTree();
    }

    private void ShowApp()
    {
        Show();
        if (WindowState == FormWindowState.Minimized)
            WindowState = FormWindowState.Normal;
        Activate();
    }

    private string _selectedPathAfterRefresh = "";
    private string _selectedPathBeforeFilter = "";
    private List<Document> _filteredDocuments = [];
    private List<Document> _previousDocuments = [];
    private bool _wasGlobalFilter;
    private readonly Dictionary<int, int> _filteredDocumentsIdIndexMap = [];

    /// <summary>
    ///     There are 3 modes of refreshing the tree:
    ///     - No filter: filter text is empty, show selected file/folder and collapse all the other nodes.
    ///     - Filter all: search filter text in all files and expand all nodes.
    ///     - Filter current: search filter text in the same folder of selected file/folder, and collapse all the other nodes.
    /// </summary>
    private void RefreshTree()
    {
        var selectedPathPassed = false;
        int? firstMatchId = null;
        var filteredNodeIdBeforeSelectedNode = -1;
        var filteredNodeIdAfterSelectedNode = -1;

        var hasFilter = _filters.Count != 0;
        var filterAll = filterAllCheckBox.Checked;

        noteTreeView.BeginUpdate();

        try
        {
            // Save selected path before filter, which will be used in filter current mode
            if (hasFilter && _selectedPathBeforeFilter == "")
            {
                _selectedPathBeforeFilter = (noteTreeView.SelectedNode?.Tag as Document)?.FullPath ?? "";
            }
            else if (!hasFilter)
            {
                _selectedPathBeforeFilter = "";
            }

            // _selectedPathAfterRefresh can be specified to select the nearest node after refresh.
            // If it's not specified, use the current selected node.
            if (_selectedPathAfterRefresh == "" && noteTreeView.SelectedNode?.Tag is Document selected)
                _selectedPathAfterRefresh = selected.FullPath;

            (_previousDocuments, _filteredDocuments) = (_filteredDocuments, _previousDocuments);
            _filteredDocuments.Clear();
            _filteredDocumentsIdIndexMap.Clear();

            // No filter or filter all
            if (!hasFilter || filterAll)
            {
                AddFolderDocuments(RootFolder.Root, _filteredDocuments, true);
                if (hasFilter)
                {
                    for (var i = 0; i < _filteredDocuments.Count; i++)
                        _filteredDocumentsIdIndexMap[_filteredDocuments[i].Id] = i;
                }
            }
            else // filter current
                FilterCurrentFolder(_filteredDocuments);

            // Load documents into noteTreeView
            int getId(Document x) => x.Id;
            int? getParentId(Document x) => x.Parent == RootFolder.Root ? null : x.Parent?.Id;
            string getDisplayName(Document x) => x.Name;
            var globalFilter = hasFilter && filterAll;
            var sameResults = globalFilter && _previousDocuments.SequenceEqual(_filteredDocuments);
            _previousDocuments.Clear();
            if (!sameResults)
                noteTreeView.LoadItems(_filteredDocuments, getId, getParentId, getDisplayName);
            if (globalFilter && (!sameResults || !_wasGlobalFilter))
                noteTreeView.ExpandAll();
            _wasGlobalFilter = globalFilter;
        }
        finally
        {
            noteTreeView.EndUpdate();

            // Select node after refresh
            if (filteredNodeIdAfterSelectedNode != -1)
                noteTreeView.SelectedNode = noteTreeView.GetNode(filteredNodeIdAfterSelectedNode);
            else if (selectedPathPassed && filteredNodeIdBeforeSelectedNode != -1)
                noteTreeView.SelectedNode = noteTreeView.GetNode(filteredNodeIdBeforeSelectedNode);
            else if (firstMatchId is int first)
                noteTreeView.SelectedNode = noteTreeView.GetNode(first);

            noteTreeView.SelectedNode?.EnsureVisible();
            _selectedPathAfterRefresh = "";
        }

        return;

        bool AddFolderDocuments(Folder folder, List<Document> documents, bool recursive)
        {
            var hasAddedDoc = false;

            foreach (var doc in folder.SubFolders.Concat(folder.Files))
            {
                if (
                    !selectedPathPassed
                    && _selectedPathAfterRefresh != ""
                    && _selectedPathAfterRefresh == doc.FullPath
                )
                    selectedPathPassed = true;

                var filterMatched = false;

                if (doc.MatchFilter(_filters))
                {
                    documents.Add(doc);
                    firstMatchId ??= doc.Id;
                    filterMatched = true;
                    hasAddedDoc = true;

                    // Select next node if current selected node doesn't match the filter
                    if (selectedPathPassed || _selectedPathAfterRefresh == "")
                    {
                        if (filteredNodeIdAfterSelectedNode == -1)
                            filteredNodeIdAfterSelectedNode = doc.Id;
                    }
                    else
                    {
                        filteredNodeIdBeforeSelectedNode = doc.Id;
                    }
                }

                if (doc.IsFolder && recursive)
                {
                    if (!filterMatched)
                        documents.Add(doc);

                    if (AddFolderDocuments(doc.ToFolder(), documents, true))
                        hasAddedDoc = true;
                    else if (!filterMatched)
                        documents.RemoveAt(documents.Count - 1);
                }
            }

            return hasAddedDoc;
        }

        void FilterCurrentFolder(List<Document> documents)
        {
            var doc = RootFolder.FindPath(_selectedPathBeforeFilter);

            // If the selected path is not found, select the first folder/file in the root folder
            if (doc == null)
            {
                if (RootFolder.Root.SubFolders.Count > 0)
                    doc = RootFolder.Root.SubFolders[0];
                else if (RootFolder.Root.Files.Count > 0)
                    doc = RootFolder.Root.Files[0];
                else
                    return;

                _selectedPathBeforeFilter = doc.FullPath;
            }

            // Get all parent folders from top to bottom
            var parentFolders = new List<Folder>();
            var parent = doc.Parent;
            while (parent != null && parent != RootFolder.Root)
            {
                parentFolders.Add(parent);
                parent = parent.Parent;
            }

            parentFolders.Reverse();

            // Add all parent folders to the documents list
            documents.AddRange(parentFolders);

            // Add all documents in the current folder with filter
            if (!AddFolderDocuments(doc.Parent ?? RootFolder.Root, documents, false))
                documents.Clear();
        }
    }

    private void noteTreeView_DoubleClick(object sender, EventArgs e)
    {
        OpenFileNode();
    }

    private bool OpenFileNode()
    {
        if (noteTreeView.SelectedNode == null)
            return false;

        var doc = noteTreeView.SelectedNode.GetDocument();
        if (!doc.IsFile)
            return false;

        return doc.OpenFile();
    }

    private bool OpenFolderNode()
    {
        if (noteTreeView.SelectedNode == null)
            return false;

        if (!noteTreeView.SelectedNode.IsFolder())
            return false;

        if (filterTextBox.Text != "")
        {
            _selectedPathAfterRefresh = noteTreeView.SelectedNode.GetDocument().FullPath;
            filterTextBox.Clear();
        }
        if (noteTreeView.SelectedNode == null)
            return true;

        noteTreeView.SelectedNode.EnsureVisible();
        noteTreeView.SelectedNode.Expand();

        // Select the first node after expanding. Filter current mode requires this.
        if (noteTreeView.SelectedNode.Nodes.Count > 0)
            noteTreeView.SelectedNode = noteTreeView.SelectedNode.Nodes[0];

        return true;
    }

    private void noteTreeView_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e)
        {
            case { KeyCode: Keys.Enter, Control: false, Alt: false, Shift: false }:
                e.Handled = true;
                OpenSelectedNode();
                break;

            // Backspace to delete the last filter text character
            case { KeyCode: Keys.Back, Control: false, Alt: false, Shift: false }:
                if (filterTextBox.Text.Length > 0)
                {
                    filterTextBox.Text = filterTextBox.Text[..^1];
                    e.Handled = true;
                }

                break;

            // Esc to clear the filter text or hide the form
            case { KeyCode: Keys.Escape, Control: false, Alt: false, Shift: false }:
                if (filterTextBox.Text != "")
                    filterTextBox.Text = "";
                else
                    Hide();
                e.Handled = true;

                break;

            // Up and Down to navigate matching nodes
            case { KeyCode: Keys.Up, Control: false, Alt: false, Shift: false }:
                if (NavigateMatches(-1, 1))
                    e.Handled = true;
                break;

            // Up and Down to navigate matching nodes
            case { KeyCode: Keys.Down, Control: false, Alt: false, Shift: false }:
                if (NavigateMatches(1, 1))
                    e.Handled = true;
                break;

            // PageUp and PageDown to navigate matching nodes
            case { KeyCode: Keys.PageUp, Control: false, Alt: false, Shift: false }:
                if (NavigateMatches(-1, noteTreeView.VisibleCount))
                    e.Handled = true;
                break;

            // PageUp and PageDown to navigate matching nodes
            case { KeyCode: Keys.PageDown, Control: false, Alt: false, Shift: false }:
                if (NavigateMatches(1, noteTreeView.VisibleCount))
                    e.Handled = true;
                break;

            // Ctrl+R or F5 to refresh the tree
            case { KeyCode: Keys.R, Control: true, Alt: false, Shift: false }:
            case { KeyCode: Keys.F5, Control: false, Alt: false, Shift: false }:
                RootFolder.Refresh();
                e.Handled = true;
                break;

            // Ctrl+Alt+S to open settings
            case { KeyCode: Keys.S, Control: true, Alt: true, Shift: false }:
                settingsButton_Click(sender, e);
                e.Handled = true;
                break;

            // Delete to delete the selected node
            case { KeyCode: Keys.Delete, Control: false, Alt: false, Shift: false }:
                if (noteTreeView.SelectedNode == null)
                    break;
                if (noteTreeView.SelectedNode.IsEditing)
                    break;

                DeleteSelectedNode();
                e.Handled = true;
                break;

            // Ctrl+C to copy the selected file or folder
            case { KeyCode: Keys.C, Control: true, Alt: false, Shift: false }:
                e.Handled = CopySelectedNode();
                break;

            // Ctrl+X to cut the selected file or folder
            case { KeyCode: Keys.X, Control: true, Alt: false, Shift: false }:
                e.Handled = CutSelectedNode();
                break;

            // Ctrl+V to paste the copied file or folder
            case { KeyCode: Keys.V, Control: true, Alt: false, Shift: false }:
                e.Handled = PasteSelectedNode();
                break;
        }
    }

    private bool NavigateMatches(int direction, int count)
    {
        if (_filters.Count == 0 || !filterAllCheckBox.Checked
            || noteTreeView.SelectedNode?.Tag is not Document selected)
            return false;

        TreeNode? target = null;
        var remaining = Math.Max(1, count);
        for (var i = _filteredDocumentsIdIndexMap[selected.Id] + direction;
             i >= 0 && i < _filteredDocuments.Count; i += direction)
        {
            var doc = _filteredDocuments[i];
            if (!doc.MatchFilter(_filters))
                continue;
            target = noteTreeView.GetNode(doc.Id);
            if (--remaining == 0)
                break;
        }

        if (target != null)
        {
            noteTreeView.SelectedNode = target;
            target.EnsureVisible();
        }
        return true;
    }

    private void OpenSelectedNode()
    {
        // Open file
        if (!OpenFileNode())
            // Expand folder
            OpenFolderNode();
    }

    private bool _isCreating;
    internal bool IsEditingNode => _isCreating || noteTreeView.SelectedNode?.IsEditing == true;

    private void CreateNewFileOrDirectory(bool isFile)
    {
        if (IsEditingNode || !Directory.Exists(RootFolder.Root.FullPath))
            return;

        noteTreeView.Focus();
        var selectedNode = noteTreeView.SelectedNode;
        var parentNode = selectedNode?.IsFolder() == true ? selectedNode : selectedNode?.Parent;
        var parentPath = parentNode?.GetDocument().FullPath ?? RootFolder.Root.FullPath;
        var parentNodes = parentNode == null ? noteTreeView.Nodes : parentNode.Nodes;
        var newNode = new TreeNode();
        parentNodes.Add(newNode);
        parentNode?.Expand();
        noteTreeView.SelectedNode = newNode;

        _isCreating = true;
        noteTreeView.AfterLabelEdit += OnNoteTreeViewOnAfterLabelEdit;
        newNode.BeginEdit();

        return;

        void OnNoteTreeViewOnAfterLabelEdit(object? sender, NodeLabelEditEventArgs e)
        {
            noteTreeView.AfterLabelEdit -= OnNoteTreeViewOnAfterLabelEdit;
            e.CancelEdit = true;

            try
            {
                if (e.Label == null || e.Node == null)
                    return;
                if (!Document.IsValidName(e.Label))
                {
                    notifyIcon.ShowBalloonTip(4000, Text, "Enter a single file or folder name.", ToolTipIcon.Warning);
                    return;
                }

                var newPath = Path.Combine(parentPath, e.Label);
                if (File.Exists(newPath) || Directory.Exists(newPath))
                {
                    notifyIcon.ShowBalloonTip(4000, Text, "That name is already in use.", ToolTipIcon.Warning);
                    return;
                }

                try
                {
                    if (isFile)
                    {
                        var ext = Path.GetExtension(newPath);
                        var newFileTemplate = Path.Combine(AppSettings.NewFilesDirectory, ext);
                        if (File.Exists(newFileTemplate))
                            File.Copy(newFileTemplate, newPath);
                        else
                            File.Open(newPath, FileMode.CreateNew, FileAccess.Write).Dispose();
                    }
                    else
                    {
                        Directory.CreateDirectory(newPath);
                    }
                }
                catch (Exception ex)
                {
                    Log.ZLogError(
                        ex,
                        $"Failed to create {(isFile ? "file" : "directory")} {newPath}"
                    );
                    notifyIcon.ShowBalloonTip(4000, Text, ex.Message, ToolTipIcon.Warning);
                    return;
                }

                _selectedPathAfterRefresh = newPath;
            }
            finally
            {
                parentNodes.Remove(newNode);

                _isCreating = false;

                noteTreeView.SelectedNode?.EnsureVisible();
            }
        }
    }

    private void RenameSelectedNode()
    {
        if (noteTreeView.SelectedNode == null)
            return;
        if (noteTreeView.SelectedNode.IsEditing)
            return;

        noteTreeView.SelectedNode.BeginEdit();
    }

    private void DeleteSelectedNode()
    {
        if (noteTreeView.SelectedNode == null)
            return;
        if (noteTreeView.SelectedNode.IsEditing)
            return;

        var nextSelectedNode =
            noteTreeView.SelectedNode.NextVisibleNode ?? noteTreeView.SelectedNode.PrevVisibleNode;
        _selectedPathAfterRefresh = nextSelectedNode?.GetDocument().FullPath ?? "";

        if (!noteTreeView.SelectedNode.GetDocument().DeleteInFileSystem())
            _selectedPathAfterRefresh = "";
    }

    private bool CopySelectedNode()
    {
        if (noteTreeView.SelectedNode == null)
            return false;
        if (noteTreeView.SelectedNode.IsEditing)
            return false;

        noteTreeView.SelectedNode.GetDocument().CopyToClipboard();
        return true;
    }

    private bool CutSelectedNode()
    {
        if (noteTreeView.SelectedNode == null)
            return false;
        if (noteTreeView.SelectedNode.IsEditing)
            return false;

        noteTreeView.SelectedNode.GetDocument().CutToClipboard();
        return true;
    }

    private bool PasteSelectedNode()
    {
        if (IsEditingNode || !Directory.Exists(RootFolder.Root.FullPath))
            return false;
        if (noteTreeView.SelectedNode == null)
        {
            ShellFile.Paste(RootFolder.Root.FullPath);
            return true;
        }

        noteTreeView.SelectedNode.GetDocument().PasteFromClipboard();
        return true;
    }

    // Type to filter
    private void noteTreeView_KeyPress(object sender, KeyPressEventArgs e)
    {
        if ((ModifierKeys & Keys.Control) != 0)
            return;
        if ((ModifierKeys & Keys.Alt) != 0)
            return;

        if (
            char.GetUnicodeCategory(e.KeyChar)
            is UnicodeCategory.Control
                or UnicodeCategory.OtherNotAssigned
        )
            return;

        filterTextBox.Text += e.KeyChar;
        e.Handled = true;
    }

    private List<string> _filters = [];

    // Filter tree nodes
    private void filterTextBox_TextChanged(object sender, EventArgs e)
    {
        var filterText = filterTextBox.Text.Trim();
        if (filterText == "")
            _filters.Clear();
        else
            _filters = filterText.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();

        RefreshTree();

        filterTextBox.Visible = filterTextBox.Text.Length != 0;
    }

    private void settingsButton_Click(object sender, EventArgs e)
    {
        noteTreeView.Focus();
        using var settingsForm = new SettingsForm();
        settingsForm.ShowDialog(this);
    }

    private bool _isExiting;

    private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
    {
        if (_isExiting || e.CloseReason != CloseReason.UserClosing)
            return;

        e.Cancel = true;
        Hide();
    }

    private void MainForm_Activated(object sender, EventArgs e)
    {
        noteTreeView.Focus();

        EnsureFormWithinScreen();
    }

    private void EnsureFormWithinScreen()
    {
        if (WindowState == FormWindowState.Minimized || WindowState == FormWindowState.Maximized)
            return;

        var screen = Screen.FromControl(this);
        var workingArea = screen.WorkingArea;

        // Ensure form width doesn't exceed screen width
        if (Width > workingArea.Width)
        {
            Width = Math.Max(workingArea.Width, MinimumSize.Width);
        }

        // Ensure form height doesn't exceed screen height
        if (Height > workingArea.Height)
        {
            Height = Math.Max(workingArea.Height, MinimumSize.Height);
        }

        // Ensure form position stays within screen bounds
        if (Left < workingArea.Left)
        {
            Left = workingArea.Left;
        }
        else if (Left + Width > workingArea.Right)
        {
            Left = workingArea.Right - Width;
        }

        if (Top < workingArea.Top)
        {
            Top = workingArea.Top;
        }
        else if (Top + Height > workingArea.Bottom)
        {
            Top = workingArea.Bottom - Height;
        }
    }

    private void exitToolStripMenuItem_Click(object sender, EventArgs e)
    {
        _isExiting = true;
        Application.Exit();
    }

    private void notifyIcon_MouseClick(object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            if (Visible)
                Hide();
            else
                ShowApp();
        }
    }

    private void noteTreeView_AfterLabelEdit(object sender, NodeLabelEditEventArgs e)
    {
        if (_isCreating)
            return;

        // Is editing
        e.CancelEdit = true;

        try
        {
            if (e.Label == null || e.Node == null)
                return;

            var doc = e.Node.GetDocument();
            if (doc.Name == e.Label)
                return;

            if (doc.RenameInFileSystem(e.Label))
            {
                _selectedPathAfterRefresh = Path.Combine(Path.GetDirectoryName(doc.FullPath)!, e.Label);
                e.CancelEdit = false;
            }
            else
                notifyIcon.ShowBalloonTip(4000, Text, "Rename failed. Check the name, destination and attached assets.", ToolTipIcon.Warning);
        }
        finally
        {
            noteTreeView.SelectedNode?.EnsureVisible();
        }
    }

    private void openToolStripMenuItem_Click(object sender, EventArgs e)
    {
        OpenSelectedNode();
    }

    private void newFileToolStripMenuItem_Click(object sender, EventArgs e)
    {
        CreateNewFileOrDirectory(true);
    }

    private void newFolderToolStripMenuItem_Click(object sender, EventArgs e)
    {
        CreateNewFileOrDirectory(false);
    }

    private void renameToolStripMenuItem_Click(object sender, EventArgs e)
    {
        RenameSelectedNode();
    }

    private void deleteToolStripMenuItem_Click(object sender, EventArgs e)
    {
        DeleteSelectedNode();
    }

    private void noteTreeView_NodeMouseClick(object sender, TreeNodeMouseClickEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
            noteTreeView.SelectedNode = e.Node;
    }

    private void renameButton_Click(object sender, EventArgs e)
    {
        noteTreeView.Focus();
        RenameSelectedNode();
    }

    private void deleteButton_Click(object sender, EventArgs e)
    {
        noteTreeView.Focus();
        DeleteSelectedNode();
    }

    private void filterAllCheckBox_CheckedChanged(object sender, EventArgs e)
    {
        noteTreeView.Focus();
        if (filterTextBox.Text != "")
            RefreshTree();
    }

    private void copyToolStripMenuItem_Click(object sender, EventArgs e)
    {
        CopySelectedNode();
    }

    private void cutToolStripMenuItem_Click(object sender, EventArgs e)
    {
        CutSelectedNode();
    }

    private void pasteToolStripMenuItem_Click(object sender, EventArgs e)
    {
        PasteSelectedNode();
    }

    private void exploreToToolStripMenuItem_Click(object sender, EventArgs e)
    {
        if (noteTreeView.SelectedNode == null)
            return;

        var doc = noteTreeView.SelectedNode.GetDocument();
        ShellFile.Explore(doc.FullPath);
    }
}
