using JeekTools;

namespace JeekNoteExplorer;

public partial class SettingsForm : Form
{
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
        Settings.NoteFolder = noteFolderTextBox.Text;
        Settings.StartWithSystem = startWithSystemCheckBox.Checked;
        Settings.WakeUpKey = wakeUpHotkeyInputBox.Hotkey.ToString();

        ApplyStorageLocation();

        AppSettings.Save();

        MainForm.Instance!.RegisterWakeUpHotkey(wakeUpHotkeyInputBox.Hotkey);
    }

    private void SettingsForm_Load(object sender, EventArgs e)
    {
        noteFolderTextBox.Text = Settings.NoteFolder;
        startWithSystemCheckBox.Checked = Settings.StartWithSystem;
        wakeUpHotkeyInputBox.Hotkey = Hotkey.Parse(Settings.WakeUpKey);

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

    private void ApplyStorageLocation()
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
            return;

        if (newLocation == StorageLocation.CustomDirectory && newCustomPath == "")
        {
            MessageBox.Show(this, "Please specify the custom storage folder.", "Storage mode");
            return;
        }

        bool moveFiles;
        if (oldLocation == StorageLocation.ProgramDirectory)
        {
            // Leaving portable mode must move the files: a Config folder next to the
            // executable would force portable mode again on next start.
            if (MessageBox.Show(this,
                    "Leaving portable mode moves the Config folder to the new location. Continue?",
                    "Storage mode", MessageBoxButtons.OKCancel) != DialogResult.OK)
                return;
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
                return;
            moveFiles = answer == DialogResult.Yes;
        }

        if (!AppSettings.ChangeStorageLocation(newLocation, newCustomPath == "" ? null : newCustomPath,
                moveFiles, out var error))
            MessageBox.Show(this, $"Failed to switch storage mode: {error}", "Storage mode");
    }
}
