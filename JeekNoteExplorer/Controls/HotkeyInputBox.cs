using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using Jeek.Avalonia.Localization;

namespace JeekNoteExplorer;

sealed class HotkeyInputBox : TextBox
{
    public const string DefaultHotkey = "Alt+`";

    protected override Type StyleKeyOverride => typeof(TextBox);

    private readonly Button _resetButton;
    private readonly Button _clearButton;
    private string _committedText = "";
    private bool _previewing;

    public bool IsPreviewing => _previewing;

#if DEBUG
    private void DebugKeyDown(Key key, KeyModifiers modifiers) =>
        RaiseEvent(new KeyEventArgs { RoutedEvent = KeyDownEvent, Key = key, KeyModifiers = modifiers });
#endif

    public HotkeyInputBox()
    {
        IsReadOnly = true;
        VerticalContentAlignment = VerticalAlignment.Center;
        CornerRadius = new CornerRadius(6);

        var leftIcon = Icons.Create(Icons.Keyboard, 14, AppTheme.TextSecondaryBrush);
        leftIcon.Margin = new Thickness(10, 0, 2, 0);
        leftIcon.VerticalAlignment = VerticalAlignment.Center;
        InnerLeftContent = leftIcon;

        _resetButton = new Button
        {
            Name = "resetHotkeyButton",
            Focusable = false,
            Width = 24,
            Height = 24,
            MinWidth = 24,
            MinHeight = 24,
            Padding = new Thickness(0),
            Content = Icons.Create(Icons.Reset, 12, AppTheme.TextSecondaryBrush),
        };
        _resetButton.Classes.Add("icon-ghost");
        _resetButton.Click += (_, _) => CommitText(DefaultHotkey);

        _clearButton = new Button
        {
            Name = "clearHotkeyButton",
            Focusable = false,
            Width = 24,
            Height = 24,
            MinWidth = 24,
            MinHeight = 24,
            Padding = new Thickness(0),
            Content = Icons.Create(Icons.Clear, 11, AppTheme.TextSecondaryBrush),
        };
        _clearButton.Classes.Add("icon-ghost");
        _clearButton.Click += (_, _) => CommitText("");

        InnerRightContent = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 2,
            Margin = new Thickness(0, 0, 4, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Children = { _resetButton, _clearButton },
        };

        ApplyLocalization();
        AttachedToVisualTree += (_, _) =>
        {
            Localizer.LanguageChanged += OnLanguageChanged;
            ApplyLocalization();
        };
        DetachedFromVisualTree += (_, _) => Localizer.LanguageChanged -= OnLanguageChanged;

        AddHandler(KeyDownEvent, CaptureKey, RoutingStrategies.Tunnel);
        AddHandler(KeyUpEvent, ReleaseKey, RoutingStrategies.Tunnel);
        GotFocus += (_, _) =>
        {
            _committedText = Text ?? "";
            Classes.Set("recording", true);
        };
        LostFocus += (_, _) =>
        {
            CancelPreview();
            Classes.Set("recording", false);
        };
        TextChanged += (_, _) =>
        {
            if (!_previewing)
                _committedText = Text ?? "";
            UpdateActionButtons();
        };
        UpdateActionButtons();
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        if (Dispatcher.UIThread.CheckAccess()) ApplyLocalization();
        else Dispatcher.UIThread.Post(ApplyLocalization);
    }

    private void ApplyLocalization()
    {
        PlaceholderText = Localizer.Get(LocKeys.HotkeyPlaceholder);
        ToolTip.SetTip(_resetButton, Localizer.Get(LocKeys.HotkeyResetTooltip, DefaultHotkey));
        ToolTip.SetTip(_clearButton, Localizer.Get(LocKeys.HotkeyClearTooltip));
    }

    private void CommitText(string value)
    {
        _previewing = false;
        _committedText = value;
        Text = value;
        UpdateActionButtons();
    }

    private void CancelPreview()
    {
        if (!_previewing) return;
        _previewing = false;
        Text = _committedText;
    }

    private void UpdateActionButtons()
    {
        var current = _previewing ? _committedText : (Text ?? "");
        _clearButton.IsEnabled = !string.IsNullOrEmpty(current);
        _resetButton.IsEnabled = !string.Equals(current, DefaultHotkey, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsModifierKey(Key key) => key is
        Key.LeftAlt or Key.RightAlt or Key.LeftCtrl or Key.RightCtrl
        or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin;

    private static KeyModifiers ModifierFromKey(Key key) => key switch
    {
        Key.LeftCtrl or Key.RightCtrl => KeyModifiers.Control,
        Key.LeftAlt or Key.RightAlt => KeyModifiers.Alt,
        Key.LeftShift or Key.RightShift => KeyModifiers.Shift,
        Key.LWin or Key.RWin => KeyModifiers.Meta,
        _ => KeyModifiers.None,
    };

    private static string FormatModifierPreview(KeyModifiers modifiers)
    {
        var win = modifiers.HasFlag(KeyModifiers.Meta) ? "Win+" : "";
        var ctrl = modifiers.HasFlag(KeyModifiers.Control) ? "Ctrl+" : "";
        var alt = modifiers.HasFlag(KeyModifiers.Alt) ? "Alt+" : "";
        var shift = modifiers.HasFlag(KeyModifiers.Shift) ? "Shift+" : "";
        return $"{win}{ctrl}{alt}{shift}…";
    }

    private void CaptureKey(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers == KeyModifiers.None)
        {
            if (e.Key == Key.Tab)
                return;
            if (e.Key == Key.Escape)
            {
                // Cancel any active modifier preview and allow the dialog's Esc handler to close.
                CancelPreview();
                return;
            }
            if (e.Key is Key.Enter or Key.Return or Key.Space or Key.Back or Key.Delete)
            {
                e.Handled = true;
                CancelPreview();
                return;
            }
        }

        e.Handled = true;
        if (e.Key == Key.None) return;

        if (IsModifierKey(e.Key))
        {
            var mods = e.KeyModifiers | ModifierFromKey(e.Key);
            if (!_previewing)
            {
                _committedText = Text ?? "";
                _previewing = true;
            }
            Text = FormatModifierPreview(mods);
            return;
        }

        var hotkeyText = new Hotkey
        {
            KeyCode = e.Key,
            Windows = e.KeyModifiers.HasFlag(KeyModifiers.Meta),
            Control = e.KeyModifiers.HasFlag(KeyModifiers.Control),
            Shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift),
            Alt = e.KeyModifiers.HasFlag(KeyModifiers.Alt),
        }.ToString();
        CommitText(hotkeyText);
    }

    private void ReleaseKey(object? sender, KeyEventArgs e)
    {
        if (!_previewing || !IsModifierKey(e.Key))
            return;
        var remaining = e.KeyModifiers & ~ModifierFromKey(e.Key);
        if (remaining == KeyModifiers.None)
            CancelPreview();
        else
            Text = FormatModifierPreview(remaining);
    }
}

sealed class Hotkey
{
    public Key KeyCode { get; set; }
    public bool Windows, Control, Alt, Shift;
    public uint Modifiers => (uint)((Alt ? 1 : 0) | (Control ? 2 : 0) | (Shift ? 4 : 0) | (Windows ? 8 : 0));

    public override string ToString()
    {
        return $"{(Windows ? "Win+" : "")}{(Control ? "Ctrl+" : "")}{(Alt ? "Alt+" : "")}{(Shift ? "Shift+" : "")}{KeyCodeToString(KeyCode)}";
    }

    public static string KeyCodeToString(Key keyCode)
    {
        return keyCode switch
        {
            Key.None => "",
            Key.Back => "Backspace",
            Key.OemTilde => "`",
            Key.D0 => "0",
            Key.D1 => "1",
            Key.D2 => "2",
            Key.D3 => "3",
            Key.D4 => "4",
            Key.D5 => "5",
            Key.D6 => "6",
            Key.D7 => "7",
            Key.D8 => "8",
            Key.D9 => "9",
            Key.OemMinus => "-",
            Key.OemPlus => "=",
            Key.OemOpenBrackets => "[",
            Key.OemCloseBrackets => "]",
            Key.OemSemicolon => ";",
            Key.OemQuotes => "'",
            Key.OemPipe => "\\",
            Key.OemComma => ",",
            Key.OemPeriod => ".",
            Key.Oem2 => "/",

            _ => keyCode.ToString(),
        };
    }

    public static Key ParseKeyCode(string keyCodeString)
    {
        return keyCodeString switch
        {
            "Backspace" => Key.Back,
            "`" => Key.OemTilde,
            "0" => Key.D0,
            "1" => Key.D1,
            "2" => Key.D2,
            "3" => Key.D3,
            "4" => Key.D4,
            "5" => Key.D5,
            "6" => Key.D6,
            "7" => Key.D7,
            "8" => Key.D8,
            "9" => Key.D9,
            "-" => Key.OemMinus,
            "=" => Key.OemPlus,
            "[" => Key.OemOpenBrackets,
            "]" => Key.OemCloseBrackets,
            ";" => Key.OemSemicolon,
            "'" => Key.OemQuotes,
            "\\" => Key.OemPipe,
            "," => Key.OemComma,
            "." => Key.OemPeriod,
            "/" => Key.Oem2,

            _ => Enum.TryParse<Key>(keyCodeString, true, out var key) ? key : Key.None,
        };
    }

    public static Hotkey Parse(string hotkeyString)
    {
        var hotkeyParts = hotkeyString.Split('+');
        var hotkey = new Hotkey();

        foreach (var part in hotkeyParts)
        {
            switch (part)
            {
                case "Win":
                    hotkey.Windows = true;
                    break;
                case "Ctrl":
                    hotkey.Control = true;
                    break;
                case "Alt":
                    hotkey.Alt = true;
                    break;
                case "Shift":
                    hotkey.Shift = true;
                    break;
                default:
                    hotkey.KeyCode = ParseKeyCode(part);
                    break;
            }
        }

        return hotkey;
    }

}
