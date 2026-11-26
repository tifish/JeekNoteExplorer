using JeekTools;

namespace JeekNoteExplorer;

public partial class SettingsForm : Form
{
    private string _initialWakeUpKey = "";

    public SettingsForm()
    {
        InitializeComponent();
    }

    private void closeButton_Click(object sender, EventArgs e)
    {
        Close();
    }

    private void SettingsForm_FormClosing(object sender, FormClosingEventArgs e)
    {
        if (e.CloseReason is CloseReason.WindowsShutDown or CloseReason.TaskManagerClosing)
            return;
        var previousRegistration = MainForm.Instance!.RegisteredWakeUpHotkey;
        var previousKey = Settings.WakeUpKey;
        var hotkey = wakeUpHotkeyInputBox.Hotkey;
        var hotkeyChanged = hotkey.ToString() != _initialWakeUpKey;
        if (hotkeyChanged && !MainForm.Instance!.RegisterWakeUpHotkey(hotkey))
        {
            MessageBox.Show(this, "Choose an available shortcut with a main key.", "Wake up key");
            e.Cancel = true;
            return;
        }
        if (!ApplyStorageLocation())
        {
            RestoreHotkey();
            e.Cancel = true;
            return;
        }

        Settings.NoteFolder = noteFolderTextBox.Text.Trim();
        if (Settings.StartWithSystem != startWithSystemCheckBox.Checked)
            Settings.StartWithSystem = startWithSystemCheckBox.Checked;
        if (hotkeyChanged)
            Settings.WakeUpKey = hotkey.ToString();
        if (!AppSettings.Save())
        {
            RestoreHotkey();
            MessageBox.Show(this, "Could not save settings. See the application log for details.", "Settings");
            e.Cancel = true;
            return;
        }

        void RestoreHotkey()
        {
            if (!hotkeyChanged)
                return;
            Settings.WakeUpKey = previousKey;
            MainForm.Instance!.RegisterWakeUpHotkey(previousRegistration == null ? null : Hotkey.Parse(previousRegistration));
        }
    }

    private void SettingsForm_Load(object sender, EventArgs e)
    {
        noteFolderTextBox.Text = Settings.NoteFolder;
        startWithSystemCheckBox.Checked = Settings.StartWithSystem;
        wakeUpHotkeyInputBox.Hotkey = Hotkey.Parse(Settings.WakeUpKey);
        _initialWakeUpKey = wakeUpHotkeyInputBox.Hotkey.ToString();

        switch (AppSettings.EffectiveStorageLocation)
        {
            case StorageLocation.ProgramDirectory:
                storagePortableRadioButton.Checked = true;
                break;
            case StorageLocation.CustomDirectory:
                storageCustomRadioButton.Checked = true;
                break;
            default:
                storageDefaultRadioButton.Checked = true;
                break;
        }

        customStoragePathTextBox.Text = Settings.CustomStoragePath ?? "";
        UpdateCustomStoragePathEnabled();
    }

    private void storageRadioButton_CheckedChanged(object sender, EventArgs e)
    {
        UpdateCustomStoragePathEnabled();
    }

    private void UpdateCustomStoragePathEnabled()
    {
        customStoragePathTextBox.Enabled = storageCustomRadioButton.Checked;
        browseCustomStoragePathButton.Enabled = storageCustomRadioButton.Checked;
    }

    private void browseCustomStoragePathButton_Click(object sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog();
        dialog.SelectedPath = customStoragePathTextBox.Text;
        if (dialog.ShowDialog(this) == DialogResult.OK)
            customStoragePathTextBox.Text = dialog.SelectedPath;
    }

    private bool ApplyStorageLocation()
    {
        var newLocation = storagePortableRadioButton.Checked
            ? StorageLocation.ProgramDirectory
            : storageCustomRadioButton.Checked
                ? StorageLocation.CustomDirectory
                : StorageLocation.UserDirectory;
        var newCustomPath = customStoragePathTextBox.Text.Trim();

        var oldLocation = AppSettings.EffectiveStorageLocation;
        var locationChanged = newLocation != oldLocation
            || (newLocation == StorageLocation.CustomDirectory
                && !string.Equals(newCustomPath, Settings.CustomStoragePath ?? "",
                    StringComparison.OrdinalIgnoreCase));
        if (!locationChanged)
            return true;

        if (newLocation == StorageLocation.CustomDirectory && newCustomPath == "")
        {
            MessageBox.Show(this, "Please specify the custom storage folder.", "Storage mode");
            return false;
        }

        bool moveFiles;
        if (oldLocation == StorageLocation.ProgramDirectory)
        {
            // Leaving portable mode must move the files: a Config folder next to the
            // executable would force portable mode again on next start.
            if (MessageBox.Show(this,
                    "Leaving portable mode moves the Config folder to the new location. Continue?",
                    "Storage mode", MessageBoxButtons.OKCancel) != DialogResult.OK)
                return false;
            moveFiles = true;
        }
        else
        {
            var answer = MessageBox.Show(this,
                "Move existing settings to the new location?\n\n"
                + "Yes: move the whole Config folder.\n"
                + "No: keep the files and start using the new location as is.",
                "Storage mode", MessageBoxButtons.YesNoCancel);
            if (answer == DialogResult.Cancel)
                return false;
            moveFiles = answer == DialogResult.Yes;
        }

        if (!AppSettings.ChangeStorageLocation(newLocation, newCustomPath == "" ? null : newCustomPath,
                moveFiles, out var error))
        {
            MessageBox.Show(this, $"Failed to switch storage mode: {error}", "Storage mode");
            return false;
        }
        return true;
    }
}
