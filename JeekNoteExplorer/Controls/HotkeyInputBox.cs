// 0.2 2025 Winston Feng
// HotkeyInputBox 0.1 (c) 2011 Richard Z.H. Wang
// MIT licensed.

using System.ComponentModel;

namespace JeekNoteExplorer.Controls
{
    class HotkeyInputBox : TextBox
    {
        public HotkeyInputBox()
        {
            ShortcutsEnabled = false;
            WordWrap = false;
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Hotkey Hotkey
        {
            get;
            set
            {
                field = value;
                RefreshText();
            }
        } = new();

        private void RefreshText()
        {
            Text = Hotkey.ToString();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.None)
                SelectAll();
            base.OnMouseMove(e);
        }

        const int WM_KEYDOWN = 0x100;
        const int WM_KEYUP = 0x101;
        const int WM_SYSKEYDOWN = 0x104;
        const int WM_SYSKEYUP = 0x105;

        private readonly HashSet<Keys> _pressed = [];

        protected override void OnLostFocus(EventArgs e)
        {
            _pressed.Clear();
            base.OnLostFocus(e);
        }

        protected override bool ProcessKeyMessage(ref Message m)
        {
            var key = (Keys)(int)m.WParam;
            if (m.Msg is WM_KEYUP or WM_SYSKEYUP)
            {
                _pressed.Remove(key);
                if (key != Keys.PrintScreen)
                    return true;
            }
            else if (m.Msg is not (WM_KEYDOWN or WM_SYSKEYDOWN))
                return true;

            if (_pressed.Count == 0 || SelectionLength > 0)
                Hotkey = new Hotkey();
            if (m.Msg is WM_KEYDOWN or WM_SYSKEYDOWN)
                _pressed.Add(key);
            if (key is Keys.Delete or Keys.Back)
                Hotkey = new Hotkey();
            else
            {
                Hotkey.Windows = _pressed.Contains(Keys.LWin) || _pressed.Contains(Keys.RWin);
                Hotkey.Control = ModifierKeys.HasFlag(Keys.Control);
                Hotkey.Shift = ModifierKeys.HasFlag(Keys.Shift);
                Hotkey.Alt = ModifierKeys.HasFlag(Keys.Alt);
                if (key is not (Keys.ShiftKey or Keys.ControlKey or Keys.Menu or Keys.LWin or Keys.RWin))
                    Hotkey.KeyCode = key;
            }
            RefreshText();
            Select(TextLength, 0);
            return true;
        }
    }
}

public class Hotkey
{
    public Keys KeyCode { get; set; }
    public bool Windows { get; set; }
    public bool Control { get; set; }
    public bool Alt { get; set; }
    public bool Shift { get; set; }

    public override string ToString()
    {
        return $"{(Windows ? "Win+" : "")}{(Control ? "Ctrl+" : "")}{(Alt ? "Alt+" : "")}{(Shift ? "Shift+" : "")}{KeyCodeToString(KeyCode)}";
    }

    public static string KeyCodeToString(Keys keyCode)
    {
        return keyCode switch
        {
            Keys.None => "",
            Keys.Back => "Backspace",
            Keys.Oemtilde => "`",
            Keys.D0 => "0",
            Keys.D1 => "1",
            Keys.D2 => "2",
            Keys.D3 => "3",
            Keys.D4 => "4",
            Keys.D5 => "5",
            Keys.D6 => "6",
            Keys.D7 => "7",
            Keys.D8 => "8",
            Keys.D9 => "9",
            Keys.OemMinus => "-",
            Keys.Oemplus => "=",
            Keys.OemOpenBrackets => "[",
            Keys.OemCloseBrackets => "]",
            Keys.OemSemicolon => ";",
            Keys.OemQuotes => "'",
            Keys.OemPipe => "\\",
            Keys.Oemcomma => ",",
            Keys.OemPeriod => ".",
            Keys.Oem2 => "/",

            _ => keyCode.ToString(),
        };
    }

    public static Keys ParseKeyCode(string keyCodeString)
    {
        return keyCodeString switch
        {
            "Backspace" => Keys.Back,
            "`" => Keys.Oemtilde,
            "0" => Keys.D0,
            "1" => Keys.D1,
            "2" => Keys.D2,
            "3" => Keys.D3,
            "4" => Keys.D4,
            "5" => Keys.D5,
            "6" => Keys.D6,
            "7" => Keys.D7,
            "8" => Keys.D8,
            "9" => Keys.D9,
            "-" => Keys.OemMinus,
            "=" => Keys.Oemplus,
            "[" => Keys.OemOpenBrackets,
            "]" => Keys.OemCloseBrackets,
            ";" => Keys.OemSemicolon,
            "'" => Keys.OemQuotes,
            "\\" => Keys.OemPipe,
            "," => Keys.Oemcomma,
            "." => Keys.OemPeriod,
            "/" => Keys.Oem2,

            _ => Enum.TryParse(typeof(Keys), keyCodeString, out var key) ? (Keys)key : Keys.None,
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
