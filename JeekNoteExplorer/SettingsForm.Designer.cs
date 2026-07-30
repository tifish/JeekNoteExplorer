namespace JeekNoteExplorer
{
    partial class SettingsForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            Hotkey hotkey1 = new Hotkey();
            tableLayoutPanel1 = new TableLayoutPanel();
            label1 = new Label();
            noteFolderTextBox = new TextBox();
            label2 = new Label();
            wakeUpHotkeyInputBox = new JeekNoteExplorer.Controls.HotkeyInputBox();
            storageLabel = new Label();
            storageFlowLayoutPanel = new FlowLayoutPanel();
            storageDefaultRadioButton = new RadioButton();
            storagePortableRadioButton = new RadioButton();
            storageCustomRadioButton = new RadioButton();
            customStoragePathLabel = new Label();
            customStoragePathFlowLayoutPanel = new FlowLayoutPanel();
            customStoragePathTextBox = new TextBox();
            browseCustomStoragePathButton = new Button();
            startWithSystemCheckBox = new CheckBox();
            closeButton = new Button();
            tableLayoutPanel1.SuspendLayout();
            storageFlowLayoutPanel.SuspendLayout();
            customStoragePathFlowLayoutPanel.SuspendLayout();
            SuspendLayout();
            //
            // tableLayoutPanel1
            //
            tableLayoutPanel1.AutoSize = true;
            tableLayoutPanel1.ColumnCount = 2;
            tableLayoutPanel1.ColumnStyles.Add(new ColumnStyle());
            tableLayoutPanel1.ColumnStyles.Add(new ColumnStyle());
            tableLayoutPanel1.Controls.Add(label1, 0, 0);
            tableLayoutPanel1.Controls.Add(noteFolderTextBox, 1, 0);
            tableLayoutPanel1.Controls.Add(label2, 0, 1);
            tableLayoutPanel1.Controls.Add(wakeUpHotkeyInputBox, 1, 1);
            tableLayoutPanel1.Controls.Add(storageLabel, 0, 2);
            tableLayoutPanel1.Controls.Add(storageFlowLayoutPanel, 1, 2);
            tableLayoutPanel1.Controls.Add(customStoragePathLabel, 0, 3);
            tableLayoutPanel1.Controls.Add(customStoragePathFlowLayoutPanel, 1, 3);
            tableLayoutPanel1.Controls.Add(startWithSystemCheckBox, 0, 4);
            tableLayoutPanel1.Controls.Add(closeButton, 1, 5);
            tableLayoutPanel1.Location = new Point(17, 17);
            tableLayoutPanel1.Margin = new Padding(4);
            tableLayoutPanel1.Name = "tableLayoutPanel1";
            tableLayoutPanel1.RowCount = 6;
            tableLayoutPanel1.RowStyles.Add(new RowStyle());
            tableLayoutPanel1.RowStyles.Add(new RowStyle());
            tableLayoutPanel1.RowStyles.Add(new RowStyle());
            tableLayoutPanel1.RowStyles.Add(new RowStyle());
            tableLayoutPanel1.RowStyles.Add(new RowStyle());
            tableLayoutPanel1.RowStyles.Add(new RowStyle());
            tableLayoutPanel1.Size = new Size(601, 260);
            tableLayoutPanel1.TabIndex = 0;
            //
            // label1
            //
            label1.Anchor = AnchorStyles.Right;
            label1.AutoSize = true;
            label1.Location = new Point(60, 8);
            label1.Margin = new Padding(4, 0, 4, 0);
            label1.Name = "label1";
            label1.Size = new Size(102, 21);
            label1.TabIndex = 0;
            label1.Text = "Note folder:";
            //
            // noteFolderTextBox
            //
            noteFolderTextBox.Anchor = AnchorStyles.Left;
            noteFolderTextBox.Location = new Point(170, 4);
            noteFolderTextBox.Margin = new Padding(4);
            noteFolderTextBox.Name = "noteFolderTextBox";
            noteFolderTextBox.Size = new Size(427, 29);
            noteFolderTextBox.TabIndex = 1;
            //
            // label2
            //
            label2.Anchor = AnchorStyles.Right;
            label2.AutoSize = true;
            label2.Location = new Point(49, 44);
            label2.Margin = new Padding(4, 0, 4, 0);
            label2.Name = "label2";
            label2.Size = new Size(113, 21);
            label2.TabIndex = 5;
            label2.Text = "Wake up key:";
            //
            // wakeUpHotkeyInputBox
            //
            wakeUpHotkeyInputBox.Alt = false;
            wakeUpHotkeyInputBox.Control = false;
            hotkey1.Alt = false;
            hotkey1.Control = false;
            hotkey1.KeyCode = Keys.None;
            hotkey1.Shift = false;
            hotkey1.Windows = false;
            wakeUpHotkeyInputBox.Hotkey = hotkey1;
            wakeUpHotkeyInputBox.KeyCode = Keys.None;
            wakeUpHotkeyInputBox.Location = new Point(169, 40);
            wakeUpHotkeyInputBox.Name = "wakeUpHotkeyInputBox";
            wakeUpHotkeyInputBox.Shift = false;
            wakeUpHotkeyInputBox.ShortcutsEnabled = false;
            wakeUpHotkeyInputBox.Size = new Size(428, 29);
            wakeUpHotkeyInputBox.TabIndex = 2;
            wakeUpHotkeyInputBox.Windows = false;
            wakeUpHotkeyInputBox.WordWrap = false;
            //
            // storageLabel
            //
            storageLabel.Anchor = AnchorStyles.Right;
            storageLabel.AutoSize = true;
            storageLabel.Location = new Point(30, 81);
            storageLabel.Margin = new Padding(4, 0, 4, 0);
            storageLabel.Name = "storageLabel";
            storageLabel.Size = new Size(132, 21);
            storageLabel.TabIndex = 6;
            storageLabel.Text = "Settings storage:";
            //
            // storageFlowLayoutPanel
            //
            storageFlowLayoutPanel.AutoSize = true;
            storageFlowLayoutPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            storageFlowLayoutPanel.Anchor = AnchorStyles.Left;
            storageFlowLayoutPanel.Controls.Add(storageDefaultRadioButton);
            storageFlowLayoutPanel.Controls.Add(storagePortableRadioButton);
            storageFlowLayoutPanel.Controls.Add(storageCustomRadioButton);
            storageFlowLayoutPanel.Location = new Point(169, 76);
            storageFlowLayoutPanel.Margin = new Padding(3);
            storageFlowLayoutPanel.Name = "storageFlowLayoutPanel";
            storageFlowLayoutPanel.Size = new Size(428, 31);
            storageFlowLayoutPanel.TabIndex = 7;
            storageFlowLayoutPanel.WrapContents = false;
            //
            // storageDefaultRadioButton
            //
            storageDefaultRadioButton.AutoSize = true;
            storageDefaultRadioButton.Location = new Point(3, 3);
            storageDefaultRadioButton.Name = "storageDefaultRadioButton";
            storageDefaultRadioButton.Size = new Size(85, 25);
            storageDefaultRadioButton.TabIndex = 0;
            storageDefaultRadioButton.TabStop = true;
            storageDefaultRadioButton.Text = "&Default";
            storageDefaultRadioButton.UseVisualStyleBackColor = true;
            storageDefaultRadioButton.CheckedChanged += storageRadioButton_CheckedChanged;
            //
            // storagePortableRadioButton
            //
            storagePortableRadioButton.AutoSize = true;
            storagePortableRadioButton.Location = new Point(94, 3);
            storagePortableRadioButton.Name = "storagePortableRadioButton";
            storagePortableRadioButton.Size = new Size(92, 25);
            storagePortableRadioButton.TabIndex = 1;
            storagePortableRadioButton.TabStop = true;
            storagePortableRadioButton.Text = "&Portable";
            storagePortableRadioButton.UseVisualStyleBackColor = true;
            storagePortableRadioButton.CheckedChanged += storageRadioButton_CheckedChanged;
            //
            // storageCustomRadioButton
            //
            storageCustomRadioButton.AutoSize = true;
            storageCustomRadioButton.Location = new Point(192, 3);
            storageCustomRadioButton.Name = "storageCustomRadioButton";
            storageCustomRadioButton.Size = new Size(88, 25);
            storageCustomRadioButton.TabIndex = 2;
            storageCustomRadioButton.TabStop = true;
            storageCustomRadioButton.Text = "&Custom";
            storageCustomRadioButton.UseVisualStyleBackColor = true;
            storageCustomRadioButton.CheckedChanged += storageRadioButton_CheckedChanged;
            //
            // customStoragePathLabel
            //
            customStoragePathLabel.Anchor = AnchorStyles.Right;
            customStoragePathLabel.AutoSize = true;
            customStoragePathLabel.Location = new Point(40, 118);
            customStoragePathLabel.Margin = new Padding(4, 0, 4, 0);
            customStoragePathLabel.Name = "customStoragePathLabel";
            customStoragePathLabel.Size = new Size(122, 21);
            customStoragePathLabel.TabIndex = 8;
            customStoragePathLabel.Text = "Custom folder:";
            //
            // customStoragePathFlowLayoutPanel
            //
            customStoragePathFlowLayoutPanel.AutoSize = true;
            customStoragePathFlowLayoutPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            customStoragePathFlowLayoutPanel.Anchor = AnchorStyles.Left;
            customStoragePathFlowLayoutPanel.Controls.Add(customStoragePathTextBox);
            customStoragePathFlowLayoutPanel.Controls.Add(browseCustomStoragePathButton);
            customStoragePathFlowLayoutPanel.Location = new Point(169, 113);
            customStoragePathFlowLayoutPanel.Margin = new Padding(3);
            customStoragePathFlowLayoutPanel.Name = "customStoragePathFlowLayoutPanel";
            customStoragePathFlowLayoutPanel.Size = new Size(428, 39);
            customStoragePathFlowLayoutPanel.TabIndex = 9;
            customStoragePathFlowLayoutPanel.WrapContents = false;
            //
            // customStoragePathTextBox
            //
            customStoragePathTextBox.Anchor = AnchorStyles.Left;
            customStoragePathTextBox.Location = new Point(4, 5);
            customStoragePathTextBox.Margin = new Padding(4);
            customStoragePathTextBox.Name = "customStoragePathTextBox";
            customStoragePathTextBox.Size = new Size(360, 29);
            customStoragePathTextBox.TabIndex = 0;
            //
            // browseCustomStoragePathButton
            //
            browseCustomStoragePathButton.Anchor = AnchorStyles.Left;
            browseCustomStoragePathButton.AutoSize = true;
            browseCustomStoragePathButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            browseCustomStoragePathButton.Location = new Point(372, 4);
            browseCustomStoragePathButton.Margin = new Padding(4);
            browseCustomStoragePathButton.Name = "browseCustomStoragePathButton";
            browseCustomStoragePathButton.Size = new Size(48, 31);
            browseCustomStoragePathButton.TabIndex = 1;
            browseCustomStoragePathButton.Text = "...";
            browseCustomStoragePathButton.UseVisualStyleBackColor = true;
            browseCustomStoragePathButton.Click += browseCustomStoragePathButton_Click;
            //
            // startWithSystemCheckBox
            //
            startWithSystemCheckBox.Anchor = AnchorStyles.Left;
            startWithSystemCheckBox.AutoSize = true;
            startWithSystemCheckBox.CheckAlign = ContentAlignment.MiddleRight;
            startWithSystemCheckBox.Location = new Point(3, 165);
            startWithSystemCheckBox.Name = "startWithSystemCheckBox";
            startWithSystemCheckBox.Size = new Size(160, 25);
            startWithSystemCheckBox.TabIndex = 3;
            startWithSystemCheckBox.Text = "&Start with system";
            startWithSystemCheckBox.UseVisualStyleBackColor = true;
            //
            // closeButton
            //
            closeButton.Anchor = AnchorStyles.Right;
            closeButton.AutoSize = true;
            closeButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            closeButton.Location = new Point(536, 221);
            closeButton.Margin = new Padding(4);
            closeButton.Name = "closeButton";
            closeButton.Size = new Size(61, 31);
            closeButton.TabIndex = 4;
            closeButton.Text = "Close";
            closeButton.UseVisualStyleBackColor = true;
            closeButton.Click += closeButton_Click;
            //
            // SettingsForm
            //
            AutoScaleDimensions = new SizeF(10F, 21F);
            AutoScaleMode = AutoScaleMode.Font;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            CancelButton = closeButton;
            ClientSize = new Size(628, 294);
            Controls.Add(tableLayoutPanel1);
            Font = new Font("Microsoft YaHei", 12F, FontStyle.Regular, GraphicsUnit.Point, 0);
            Margin = new Padding(4);
            Name = "SettingsForm";
            StartPosition = FormStartPosition.CenterParent;
            Text = "Settings";
            FormClosing += SettingsForm_FormClosing;
            Load += SettingsForm_Load;
            tableLayoutPanel1.ResumeLayout(false);
            tableLayoutPanel1.PerformLayout();
            storageFlowLayoutPanel.ResumeLayout(false);
            storageFlowLayoutPanel.PerformLayout();
            customStoragePathFlowLayoutPanel.ResumeLayout(false);
            customStoragePathFlowLayoutPanel.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private TableLayoutPanel tableLayoutPanel1;
        private Label label1;
        private TextBox noteFolderTextBox;
        private Button closeButton;
        private CheckBox startWithSystemCheckBox;
        private Label label2;
        private Controls.HotkeyInputBox wakeUpHotkeyInputBox;
        private Label storageLabel;
        private FlowLayoutPanel storageFlowLayoutPanel;
        private RadioButton storageDefaultRadioButton;
        private RadioButton storagePortableRadioButton;
        private RadioButton storageCustomRadioButton;
        private Label customStoragePathLabel;
        private FlowLayoutPanel customStoragePathFlowLayoutPanel;
        private TextBox customStoragePathTextBox;
        private Button browseCustomStoragePathButton;
    }
}
