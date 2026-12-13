using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace JeekNoteExplorer;

sealed class HotkeyInputBox : TextBox
{
    protected override Type StyleKeyOverride => typeof(TextBox);

#if DEBUG
    private void DebugKeyDown(Key key, KeyModifiers modifiers) =>
        RaiseEvent(new KeyEventArgs { RoutedEvent = KeyDownEvent, Key = key, KeyModifiers = modifiers });
#endif

    public HotkeyInputBox()
    {
        IsReadOnly = true;
        AddHandler(KeyDownEvent, CaptureKey, RoutingStrategies.Tunnel);
    }

    private void CaptureKey(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Tab) return;
        e.Handled = true;
        if (e.Key is Key.LeftAlt or Key.RightAlt or Key.LeftCtrl or Key.RightCtrl
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin or Key.None) return;
        Text = new Hotkey
        {
            KeyCode = e.Key,
            Windows = e.KeyModifiers.HasFlag(KeyModifiers.Meta),
            Control = e.KeyModifiers.HasFlag(KeyModifiers.Control),
            Shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift),
            Alt = e.KeyModifiers.HasFlag(KeyModifiers.Alt),
        }.ToString();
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
