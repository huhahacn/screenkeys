using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Input;

namespace ScreenKeys.Services;

/// <summary>把按键组合注入到当前前台窗口（SendInput）。</summary>
public static class KeyboardSender
{
    private const uint INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
    private const uint KEYEVENTF_UNICODE = 0x0004;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [DllImport("user32.dll")]
    private static extern ushort MapVirtualKey(uint uCode, uint uMapType);

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HARDWAREINPUT
    {
        public uint uMsg;
        public ushort wParamL;
        public ushort wParamH;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct INPUTUNION
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
        [FieldOffset(0)] public HARDWAREINPUT hi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public INPUTUNION data;
    }

    private static readonly HashSet<Key> ExtendedKeys = new()
    {
        Key.Left, Key.Right, Key.Up, Key.Down,
        Key.Home, Key.End, Key.PageUp, Key.PageDown,
        Key.Insert, Key.Delete,
        Key.NumPad0, Key.NumPad1, Key.NumPad2, Key.NumPad3,
        Key.NumPad4, Key.NumPad5, Key.NumPad6, Key.NumPad7, Key.NumPad8, Key.NumPad9,
        Key.Multiply, Key.Add, Key.Subtract, Key.Decimal, Key.Divide,
        Key.LWin, Key.RWin, Key.Apps,
    };

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    /// <summary>前台窗口的进程名（小写、无扩展名），取不到返回空串。</summary>
    public static string GetForegroundProcessName()
    {
        try
        {
            var hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return string.Empty;
            GetWindowThreadProcessId(hwnd, out var pid);
            if (pid == 0) return string.Empty;
            using var proc = Process.GetProcessById((int)pid);
            return proc.ProcessName.ToLowerInvariant();
        }
        catch (Exception ex)
        {
            Log($"foreground-process failed: {ex.Message}");
            return string.Empty;
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);

    private static void Log(string message)
    {
        try
        {
            var path = Path.Combine(Path.GetTempPath(), "screenkeys_send.log");
            var fg = GetForegroundWindow();
            var sb = new StringBuilder(512);
            GetWindowText(fg, sb, sb.Capacity);
            File.AppendAllText(path, $"{DateTime.Now:HH:mm:ss.fff} {message} | fg={sb}\n");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"ScreenKeys logging failed: {ex.Message}");
        }
    }

    /// <summary>解析 "Ctrl+Alt+Del" 形式的组合。</summary>
    public static List<Key> Parse(string combo)
    {
        if (string.IsNullOrWhiteSpace(combo))
            throw new FormatException("快捷键不能为空。");

        var keys = new List<Key>();
        foreach (var raw in combo.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var key = FriendlyNameToKey(raw);
            if (key == Key.None)
                throw new FormatException($"无法识别快捷键：{raw}");
            keys.Add(key);
        }
        return keys;
    }

    /// <summary>发送一组键（修饰键在前，主键在后），自动按下/释放。</summary>
    public static void Send(IEnumerable<Key> keys)
    {
        var list = keys.ToList();
        if (list.Count == 0) return;

        var inputs = new List<INPUT>();
        foreach (var k in list) inputs.Add(KeyDown(k));
        for (var i = list.Count - 1; i >= 0; i--) inputs.Add(KeyUp(list[i]));

        SendInputs(list, inputs);
    }

    private static void SendKeyTransitions(IEnumerable<(Key Key, bool IsKeyUp)> transitions)
    {
        var list = transitions.ToList();
        if (list.Count == 0) return;
        var inputs = list.Select(item => Make(item.Key, item.IsKeyUp)).ToList();
        SendInputs(list.Select(item => item.Key).ToList(), inputs);
    }

    private static void SendInputs(IReadOnlyList<Key> keys, IReadOnlyList<INPUT> inputs)
    {
        var arr = inputs.ToArray();
        var foreground = GetForegroundWindow();
        var foregroundTitle = new StringBuilder(512);
        if (foreground != IntPtr.Zero) GetWindowText(foreground, foregroundTitle, foregroundTitle.Capacity);

        var sent = SendInput((uint)arr.Length, arr, Marshal.SizeOf<INPUT>());
        var error = Marshal.GetLastWin32Error();
        Log($"send [{string.Join(",", keys)}] inputs={arr.Length} sent={sent} err={error} target={foregroundTitle}");
    }

    public static void SendCombo(string combo) => Send(Parse(combo));

    private const int SlowKeyStepMs = 60;
    private const int SlowModifierSettleMs = 120;

    private static bool IsModifier(Key key) => key is
        Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
        or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin;

    /// <summary>按人手节奏发送组合键：修饰键先按下并稳定，再按主键，最后逆序释放。</summary>
    public static void SendComboSlow(string combo)
    {
        var list = Parse(combo);
        if (list.Count == 0) return;

        var sw = Stopwatch.StartNew();

        var lastNonModifierIndex = -1;
        for (var i = list.Count - 1; i >= 0; i--)
        {
            if (!IsModifier(list[i]))
            {
                lastNonModifierIndex = i;
                break;
            }
        }

        var modifiersBeforeMain = lastNonModifierIndex > 0 && list.Take(lastNonModifierIndex).Any(IsModifier);

        for (var i = 0; i < list.Count; i++)
        {
            if (i == lastNonModifierIndex && modifiersBeforeMain)
                Thread.Sleep(SlowModifierSettleMs);

            SendKeyTransitions(new[] { (list[i], false) });

            if (i < list.Count - 1)
                Thread.Sleep(SlowKeyStepMs);
        }

        for (var i = list.Count - 1; i >= 0; i--)
        {
            SendKeyTransitions(new[] { (list[i], true) });
            if (i > 0)
                Thread.Sleep(SlowKeyStepMs);
        }

        sw.Stop();
        Log($"sendComboSlow [{string.Join(",", list)}] elapsed={sw.ElapsedMilliseconds}ms step={SlowKeyStepMs} settle={SlowModifierSettleMs}");
    }

    public static void SendDown(IEnumerable<Key> keys) => SendKeyTransitions(keys.Select(key => (key, false)));

    public static void SendUp(IEnumerable<Key> keys) => SendKeyTransitions(keys.Select(key => (key, true)));

    public static void SendPress(Key key)
    {
        SendKeyTransitions(new[] { (key, false), (key, true) });
    }

    public static void Apply(KeyTransition transition) =>
        SendKeyTransitions(transition.KeyDown.Select(key => (key, false))
            .Concat(transition.KeyUp.Select(key => (key, true))));

    /// <summary>发送单个字符（字母/数字/符号），按需要带上 Shift。</summary>
    public static void SendChar(char c, bool shift)
    {
        var vk = VkOfChar(c);
        if (vk == 0) return;
        var keys = new List<Key>();
        if (shift || char.IsUpper(c)) keys.Add(Key.LeftShift);
        keys.Add(KeyInterop.KeyFromVirtualKey(vk));
        Send(keys);
    }

    /// <summary>发送一个 Key（小键盘按钮用）。</summary>
    public static void SendKey(Key key) => Send(new[] { key });

    /// <summary>以 Unicode 字符直接输入（KEYEVENTF_UNICODE），绕过输入法与键盘布局。</summary>
    public static void SendCharDirect(char c)
    {
        var inputs = new[] { MakeUnicode(c, false), MakeUnicode(c, true) };
        var arr = inputs;
        var foreground = GetForegroundWindow();
        var foregroundTitle = new StringBuilder(512);
        if (foreground != IntPtr.Zero) GetWindowText(foreground, foregroundTitle, foregroundTitle.Capacity);

        var sent = SendInput((uint)arr.Length, arr, Marshal.SizeOf<INPUT>());
        var error = Marshal.GetLastWin32Error();
        Log($"send unicode '{c}' inputs={arr.Length} sent={sent} err={error} target={foregroundTitle}");
    }

    private static INPUT KeyDown(Key key) => Make(key, false);
    private static INPUT KeyUp(Key key) => Make(key, true);

    private static INPUT MakeUnicode(char c, bool up)
    {
        var flags = KEYEVENTF_UNICODE | (up ? KEYEVENTF_KEYUP : 0);
        return new INPUT
        {
            type = INPUT_KEYBOARD,
            data = new INPUTUNION
            {
                ki = new KEYBDINPUT { wVk = 0, wScan = c, dwFlags = flags },
            },
        };
    }

    private static INPUT Make(Key key, bool up)
    {
        var vk = (ushort)KeyInterop.VirtualKeyFromKey(key);
        if (vk == 0) throw new ArgumentException($"Unsupported key: {key}", nameof(key));

        var flags = up ? KEYEVENTF_KEYUP : 0;
        if (ExtendedKeys.Contains(key)) flags |= KEYEVENTF_EXTENDEDKEY;
        return new INPUT
        {
            type = INPUT_KEYBOARD,
            data = new INPUTUNION
            {
                ki = new KEYBDINPUT { wVk = vk, wScan = MapVirtualKey(vk, 0), dwFlags = flags },
            },
        };
    }

    private static ushort VkOfChar(char c)
    {
        var upper = char.ToUpperInvariant(c);
        if (upper is >= '0' and <= '9') return (ushort)upper;
        if (upper is >= 'A' and <= 'Z') return (ushort)upper;
        return char.ToLowerInvariant(c) switch
        {
            ' ' => 0x20,
            '-' => 0xBD,
            '=' => 0xBB,
            '[' => 0xDB,
            ']' => 0xDD,
            '\\' => 0xDC,
            ';' => 0xBA,
            '\'' => 0xDE,
            ',' => 0xBC,
            '.' => 0xBE,
            '/' => 0xBF,
            '`' => 0xC0,
            _ => 0,
        };
    }

    /// <summary>把 "Ctrl"/"Win" 这类友好名字映射到具体键。</summary>
    public static Key FriendlyNameToKey(string name)
    {
        if (Enum.TryParse<Key>(name, true, out var key)) return key;
        return name switch
        {
            "Ctrl" or "Control" => Key.LeftCtrl,
            "Alt" => Key.LeftAlt,
            "Shift" => Key.LeftShift,
            "Win" or "Windows" or "Meta" => Key.LWin,
            "Backspace" or "Back" => Key.Back,
            _ => Key.None,
        };
    }

    /// <summary>把键枚举转成显示友好的名字。</summary>
    public static string FriendlyName(Key key) => key switch
    {
        Key.LeftCtrl or Key.RightCtrl => "Ctrl",
        Key.LeftAlt or Key.RightAlt => "Alt",
        Key.LeftShift or Key.RightShift => "Shift",
        Key.LWin or Key.RWin => "Win",
        _ => key.ToString(),
    };
}
