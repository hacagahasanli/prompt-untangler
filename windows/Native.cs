using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;

namespace PromptUntangler;

/// The few Windows calls WPF has no wrapper for.
internal static class Native
{
    public const int WmHotKey = 0x0312;
    public const uint ModAlt = 1, ModControl = 2, ModNoRepeat = 0x4000;
    [StructLayout(LayoutKind.Sequential)] public struct Pt { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] public struct MonitorInfo { public int Size; public Rect Screen, Work; public uint Flags; }

    [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
    [DllImport("user32.dll")] private static extern int GetKeyboardLayoutList(int n, IntPtr[]? list);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int ToUnicodeEx(uint vk, uint scan, byte[] state, StringBuilder s, int max, uint flags, IntPtr layout);

    /// On many keyboards Ctrl+Alt is AltGr. A key that types a letter that way must stay the user's.
    public static bool Types(char key)
    {
        var all = new IntPtr[GetKeyboardLayoutList(0, null)];
        GetKeyboardLayoutList(all.Length, all);
        var held = new byte[256]; held[0x11] = held[0x12] = held[0xA2] = held[0xA5] = 0x80;
        return all.Any(l => ToUnicodeEx(key, 0, held, new StringBuilder(8), 8, 4, l) != 0); // 4: leave the keyboard's own state alone
    }

    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowTextW(IntPtr h, StringBuilder s, int max);
    [DllImport("user32.dll")] public static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out Pt p);
    [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(Pt p, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool GetMonitorInfoW(IntPtr m, ref MonitorInfo i);
    [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr m, int type, out uint x, out uint y);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint flags);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern IntPtr GetStyle(IntPtr h, int i);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] private static extern IntPtr SetStyle(IntPtr h, int i, IntPtr v);

    [StructLayout(LayoutKind.Sequential)] private struct KeyInput { public ushort Vk, Scan; public uint Flags, Time; public IntPtr Extra; }
    [StructLayout(LayoutKind.Explicit, Size = 32)] private struct Union { [FieldOffset(0)] public KeyInput Key; }
    [StructLayout(LayoutKind.Sequential)] private struct Input { public uint Type; public Union U; }
    [DllImport("user32.dll", SetLastError = true)] private static extern uint SendInput(uint n, Input[] i, int size);

    /// Never takes focus and stays out of Alt+Tab, so the text box you were in still has the cursor.
    public static void NeverActivate(IntPtr h) => SetStyle(h, -20, (IntPtr)(GetStyle(h, -20).ToInt64() | 0x08000000 | 0x80));

    public static string Title(IntPtr h) { var s = new StringBuilder(512); GetWindowTextW(h, s, s.Capacity); return s.ToString(); }
    public static string ProcessName(IntPtr h)
    {
        GetWindowThreadProcessId(h, out var pid);
        try { using var p = Process.GetProcessById((int)pid); return p.ProcessName.ToLowerInvariant(); } catch (Exception e) when (e is ArgumentException or InvalidOperationException) { return ""; }
    }

    [StructLayout(LayoutKind.Sequential)] private struct RawDevice { public ushort Page, Usage; public uint Flags; public IntPtr Target; }
    [DllImport("user32.dll", SetLastError = true)] private static extern bool RegisterRawInputDevices(RawDevice[] d, uint n, int size);
    [DllImport("user32.dll")] private static extern uint GetRawInputData(IntPtr input, uint what, byte[] data, ref uint size, int header);
    public const int WmInput = 0x00FF;

    /// Starts or stops telling `h` about keys and clicks made in other windows. Unlike polling, it misses none; unlike a hook, it delays none.
    public static void Listen(IntPtr h, bool on)
    {
        RawDevice Device(ushort usage) => new() { Page = 1, Usage = usage, Flags = on ? 0x100u : 1u, Target = on ? h : IntPtr.Zero };
        RegisterRawInputDevices([Device(6), Device(2)], 2, Marshal.SizeOf<RawDevice>());
    }
    public static bool PressOrClick(IntPtr input)
    {
        var data = new byte[128]; var size = (uint)data.Length; var header = 8 + 2 * IntPtr.Size;
        if (GetRawInputData(input, 0x10000003, data, ref size, header) is 0 or uint.MaxValue) return false;
        return BitConverter.ToUInt32(data) switch
        {
            0 => (BitConverter.ToUInt16(data, header + 4) & 0x155) != 0, // a mouse button went down
            1 => (BitConverter.ToUInt16(data, header + 2) & 1) == 0, // a key went down
            _ => false,
        };
    }

    public static bool Down(int vk) => (GetAsyncKeyState(vk) & 0x8000) != 0;

    public static void Press(ushort vk, bool control = false)
    {
        static Input Key(ushort vk, bool up) => new() { Type = 1, U = new() { Key = new() { Vk = vk, Flags = up ? 2u : 0u } } };
        List<Input> keys = control ? [Key(0x11, false), Key(vk, false), Key(vk, true), Key(0x11, true)] : [Key(vk, false), Key(vk, true)];
        SendInput((uint)keys.Count, [.. keys], Marshal.SizeOf<Input>());
    }
}

/// Another program can hold the clipboard for a moment, so every access is tried a few times.
internal static class Board
{
    private static T? Try<T>(Func<T> f)
    {
        for (var i = 0; ; i++)
            try { return f(); }
            catch (Exception e) when (e is ExternalException or OutOfMemoryException) { if (i == 9) return default; Thread.Sleep(20); }
    }

    public static string Read() => (Try(() => Clipboard.ContainsText() ? Clipboard.GetText() : "") ?? "").Replace("\r\n", "\n").Trim();
    public static bool Write(string s) => Try(() => { Clipboard.SetDataObject(new DataObject(DataFormats.UnicodeText, s.Replace("\n", "\r\n")), true); return true; });
    public static uint Stamp => Native.GetClipboardSequenceNumber();

    /// Password managers mark what they copy so that clipboard tools leave it alone.
    public static bool Concealed => Try(() =>
    {
        var d = Clipboard.GetDataObject();
        if (d is null) return false;
        if (d.GetDataPresent("ExcludeClipboardContentFromMonitorProcessing") || d.GetDataPresent("Clipboard Viewer Ignore")) return true;
        return d.GetDataPresent("CanIncludeInClipboardHistory") && d.GetData("CanIncludeInClipboardHistory") is MemoryStream m && m.Length >= 4 && m.ToArray().Take(4).All(b => b == 0);
    });
}

/// Optional last step, off by default: put the prompt back where the user was, and press Enter if they asked for that too.
internal sealed class Paster
{
    private static readonly HashSet<string> Terminals = ["windowsterminal", "windowsterminalpreview", "openconsole", "conhost", "cmd", "powershell", "pwsh", "alacritty", "wezterm-gui", "mintty", "warp", "ghostty", "kitty"];
    private readonly IntPtr listener;
    private IntPtr window;
    private DateTime since;
    private bool touched;

    /// `listener` is the window that gets WM_INPUT while a prompt is being written.
    public Paster(IntPtr listener) => this.listener = listener;

    public void Remember() { window = Native.GetForegroundWindow(); since = DateTime.UtcNow; touched = false; if (Settings.Current.Paste) Native.Listen(listener, true); }
    public void Forget() => Native.Listen(listener, false);

    /// Any key or click after the shortcut has been let go means the user has moved on. Which key it was is not looked at.
    public void Heard(IntPtr input) { if (DateTime.UtcNow - since > TimeSpan.FromSeconds(0.8) && Native.PressOrClick(input)) touched = true; }

    /// Returns what to tell the user; empty means "ready, press Ctrl+V".
    public string Deliver(string draft)
    {
        Forget();
        if (!Settings.Current.Paste || window == IntPtr.Zero) return "";
        if (touched || Native.GetForegroundWindow() != window || new[] { 0x10, 0x11, 0x12, 0x5B, 0x5C }.Any(Native.Down))
            return "Ready. You were busy, so I didn't paste";
        var app = Native.ProcessName(window);
        var clear = 0;
        if (Terminals.Contains(app))
        {
            if (!ClaudeCode(Native.Title(window))) return ""; // vim or a shell would take these keys as commands
            // Ctrl+U clears one visual line of Claude Code's input; extra presses do nothing and Ctrl+Y brings it all back.
            clear = Math.Min(draft.Split('\n').Sum(l => 1 + l.Length / 50) * 2 + 2, 80);
        }
        var target = window;
        _ = Send();
        return Settings.Current.Send ? "Pasted and sent" : "Pasted. Enter is yours";

        async Task Send()
        {
            bool Here() => Native.GetForegroundWindow() == target;
            await Task.Delay(100); // clipboard managers read a new copy at once, and an app cannot paste while one holds it
            for (var i = 0; i < clear && Here(); i++) { Native.Press(0x55, true); await Task.Delay(12); }
            if (app == "claude" && Here()) { Native.Press(0x41, true); await Task.Delay(30); } // the Claude app: the whole message box
            if (Here()) Native.Press(0x56, true); // elsewhere the copied draft is normally still selected, so this replaces it
            if (!Settings.Current.Send) return;
            await Task.Delay(500);
            if (Here()) Native.Press(0x0D);
        }
    }

    /// Claude Code titles its window with ✳ or a braille spinner in front of the session name.
    private static bool ClaudeCode(string title) => title.Contains("claude", StringComparison.OrdinalIgnoreCase) || (title.Length > 0 && (title[0] == '✳' || title[0] is >= '\u2800' and <= '\u28FF'));
}
