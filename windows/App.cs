using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace PromptUntangler;

public sealed class Settings
{
    public string Language { get; set; } = "same";
    public string? Interface { get; set; }
    public bool Paste { get; set; }
    public bool Send { get; set; }
    public bool Greeted { get; set; }

    private static readonly string File = Path.Combine(Worker.Folder, "settings.json");
    public static readonly Settings Current = Load();
    private static Settings Load()
    {
        try { return JsonSerializer.Deserialize<Settings>(System.IO.File.ReadAllText(File)) ?? new(); }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { return new(); }
    }
    public void Save() { Directory.CreateDirectory(Worker.Folder); System.IO.File.WriteAllText(File, JsonSerializer.Serialize(this)); }
}

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (Settings.Current.Interface is { } ui) Text.Azerbaijani = ui == "az";
        if (args.Contains("--fix")) return Fix(args);

        // Opening the app a second time works as the shortcut.
        using var again = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\PromptUntangler", out var first);
        if (!first) { again.Set(); return 0; }
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        using var tool = new Tool(app);
        ThreadPool.RegisterWaitForSingleObject(again, (_, _) => app.Dispatcher.BeginInvoke(tool.Trigger), null, -1, false);
        return app.Run();
    }

    /// Draft on stdin, result on stdout: the same engine as the app, for tests and scripts.
    private static int Fix(string[] args)
    {
        using var input = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
        using var output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false));
        using var error = new StreamWriter(Console.OpenStandardError(), new UTF8Encoding(false));
        var draft = input.ReadToEnd();
        var e = new Engine { Language = args.SkipWhile(a => a != "--language").Skip(1).FirstOrDefault() ?? Settings.Current.Language };
        if (args.Contains("--dry")) { output.WriteLine(Engine.Message(Shield.Seal(draft.Trim()), e.Language)); return 0; }
        try { output.WriteLine(e.Write(draft, _ => { }).GetAwaiter().GetResult()); return 0; }
        catch (Exception x) when (x is Failure or IOException or System.ComponentModel.Win32Exception) { error.WriteLine(x.Message); return 1; }
    }
}

/// The one action, the shortcut and the menu. Mirrors Sources/Delegate.swift.
public sealed class Tool : IDisposable
{
    private readonly Application app;
    private readonly Engine engine = new() { Language = Settings.Current.Language };
    private readonly Strip strip = new();
    private readonly Paster paster;
    private readonly Forms.NotifyIcon tray = new();
    private readonly DispatcherTimer hide = new(), refresh = new() { Interval = TimeSpan.FromMinutes(25) };
    private readonly HwndSource keys;
    private int run;
    private string lastDraft = "", lastResult = "";

    public Tool(Application app)
    {
        this.app = app;
        strip.Stop += Stop; strip.Dismiss += Close; strip.Copy += CopyShown; strip.Retry += () => Start(lastDraft);
        hide.Tick += (_, _) => { if (strip.IsMouseOver || strip.Open) { HideLater(2); return; } hide.Stop(); strip.Vanish(); };
        refresh.Tick += (_, _) => Task.Run(engine.Reset); refresh.Start();
        BuildTray();
        keys = new HwndSource(new HwndSourceParameters("PromptUntanglerKeys") { ParentWindow = -3 }); // a window that only receives messages
        keys.AddHook((IntPtr _, int m, IntPtr _, IntPtr l, ref bool handled) => { if (m == Native.WmHotKey) { handled = true; Trigger(); } else if (m == Native.WmInput) paster!.Heard(l); return IntPtr.Zero; });
        paster = new(keys.Handle);
        Task.Run(engine.Warm);
        if (!Native.RegisterHotKey(keys.Handle, 1, Native.ModControl | Native.ModAlt | Native.ModNoRepeat, 'D'))
            app.Dispatcher.BeginInvoke(() => Fail(Text.L("Ctrl+Alt+D başqa proqram tərəfindən tutulub. Saatın yanındakı menyudan istifadə et.", "Another app uses Ctrl+Alt+D. Use the icon next to the clock instead.")));
        else if (!Settings.Current.Greeted)
        {
            // Windows hides new tray icons, so without this the first start looks like nothing happened.
            Settings.Current.Greeted = true; Settings.Current.Save();
            app.Dispatcher.BeginInvoke(() => { strip.Begin(); strip.Enter(Phase.Hello); strip.Appear(); HideLater(8); });
        }
    }

    public void Trigger()
    {
        if (strip.IsVisible && strip.Busy) { Stop(); return; }
        if (Board.Concealed) { Fail(Text.L("Kopyaladığın parol kimi işarələnib, onu oxumadım.", "What you copied is marked as a password, so I didn't read it.")); return; }
        var text = Board.Read();
        if (lastResult.Length > 0 && text == lastResult) // our own output: show it again, do not rewrite a rewrite
        {
            if (strip.IsVisible) { Close(); return; }
            strip.Appear(); HideLater(6); return;
        }
        if (text.Length == 0) { Fail(Text.L("Əvvəlcə promptu kopyala (Ctrl+C), sonra Ctrl+Alt+D bas.", "Copy your prompt first (Ctrl+C), then press Ctrl+Alt+D.")); return; }
        Start(text);
    }

    private async void Start(string text)
    {
        var id = ++run; engine.Cancel();
        var stamp = Board.Stamp;
        paster.Remember();
        lastDraft = text; lastResult = "";
        hide.Stop(); strip.Begin(); strip.Appear();
        var drawn = DateTime.MinValue;
        try
        {
            var result = await Task.Run(() => engine.Write(text, partial =>
            {
                // At most 12 updates a second: the eye gains nothing from more, the layout costs.
                if (DateTime.UtcNow - drawn < TimeSpan.FromMilliseconds(80)) return;
                drawn = DateTime.UtcNow;
                app.Dispatcher.BeginInvoke(() => { if (run == id && strip.Busy) { if (strip.Phase == Phase.Thinking) strip.Enter(Phase.Writing); strip.Update(partial); } });
            }));
            if (run != id) return;
            result = result.Replace("\r\n", "\n");
            lastResult = result; strip.Update(result);
            // Never overwrite something the user copied in the meantime.
            if (Board.Stamp != stamp && Board.Read() != text) strip.Enter(Phase.Done, Text.L("Hazırdır, amma başqa şey kopyalamısan", "Ready, but you copied something else"));
            else if (!Board.Write(result)) strip.Enter(Phase.Done, Text.L("Hazırdır, amma kopyalaya bilmədim", "Ready, but the clipboard is busy"));
            else strip.Enter(Phase.Done, paster.Deliver(text));
            HideLater(8);
        }
        catch (Exception e) when (e is Failure or IOException or InvalidOperationException or System.ComponentModel.Win32Exception) { if (run == id) Fail(e.Message); }
        finally { if (run == id) paster.Forget(); _ = Task.Run(engine.Warm); }
    }

    private void Stop() { run++; paster.Forget(); engine.Cancel(); strip.Enter(Phase.Stopped); HideLater(8); }
    private void Close() { run++; paster.Forget(); engine.Cancel(); hide.Stop(); strip.Vanish(); }
    private void CopyShown() { if (!Board.Write(strip.Shown)) return; lastResult = strip.Shown; strip.Say(Text.L("Kopyalandı", "Copied"), true); HideLater(4); }
    private void Fail(string why) { strip.Fail(why); strip.Appear(); HideLater(6); }
    private void HideLater(double s) { hide.Stop(); hide.Interval = TimeSpan.FromSeconds(s); hide.Start(); }

    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private static bool AtLogin
    {
        get { using var k = Registry.CurrentUser.OpenSubKey(RunKey); return k?.GetValue("PromptUntangler") as string == $"\"{Environment.ProcessPath}\""; }
        set { using var k = Registry.CurrentUser.CreateSubKey(RunKey); if (value) k.SetValue("PromptUntangler", $"\"{Environment.ProcessPath}\""); else k.DeleteValue("PromptUntangler", false); }
    }

    private void BuildTray()
    {
        tray.Icon = Mascot.TrayIcon(Math.Max(16, Forms.SystemInformation.SmallIconSize.Width));
        tray.Text = "Prompt Untangler (Ctrl+Alt+D)";
        var menu = new Forms.ContextMenuStrip();
        menu.Opening += (_, e) => { e.Cancel = false; Fill(menu); };
        Fill(menu);
        tray.ContextMenuStrip = menu;
        // Windows opens this menu on a right click only; people try the left one first.
        tray.MouseUp += (_, e) => { if (e.Button == Forms.MouseButtons.Left) typeof(Forms.NotifyIcon).GetMethod("ShowContextMenu", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.Invoke(tray, null); };
        tray.Visible = true;
    }

    private void Fill(Forms.ContextMenuStrip menu)
    {
        menu.Items.Clear();
        var s = Settings.Current;
        void Add(string title, Action act, bool on = false) => menu.Items.Add(new Forms.ToolStripMenuItem(title, null, (_, _) => { act(); s.Save(); }) { Checked = on });
        void Line() => menu.Items.Add(new Forms.ToolStripSeparator());
        Add(Text.L("Son kopyalananı düzəlt", "Fix what I copied"), Trigger);
        ((Forms.ToolStripMenuItem)menu.Items[0]).ShortcutKeyDisplayString = "Ctrl+Alt+D";
        if (lastResult.Length > 0)
        {
            Add(Text.L("Son nəticəni kopyala", "Copy last result"), () => Board.Write(lastResult));
            Add(Text.L("İlkin mətnimi kopyala", "Copy my original text"), () => Board.Write(lastDraft));
        }
        Line();
        void Language(string l) { s.Language = engine.Language = l; Task.Run(engine.Reset); }
        Add(Text.L("Nəticə yazdığım dildə", "Result in the language I wrote"), () => Language("same"), s.Language == "same");
        Add(Text.L("Nəticə ingiliscə", "Result in English"), () => Language("en"), s.Language == "en");
        Line();
        Add(Text.L("Hazır olanda özü yapışdırsın", "Paste it for me when ready"), () => { s.Paste = !s.Paste; if (!s.Paste) s.Send = false; }, s.Paste);
        if (s.Paste) Add(Text.L("Sonra özü göndərsin (Enter)", "Then send it (Enter)"), () => s.Send = !s.Send, s.Send);
        Line();
        Add(Text.L("Windows açılanda başlasın", "Open at login"), () => AtLogin = !AtLogin, AtLogin);
        Add(Text.L("Interface in English", "İnterfeys azərbaycanca"), () => { Text.Azerbaijani = !Text.Azerbaijani; s.Interface = Text.Azerbaijani ? "az" : "en"; });
        Add(Text.L("Çıx", "Quit"), app.Shutdown);
    }

    public void Dispose()
    {
        Native.UnregisterHotKey(keys.Handle, 1); keys.Dispose();
        tray.Visible = false; tray.Dispose(); engine.Shutdown();
    }
}
