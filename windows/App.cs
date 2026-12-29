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
    /// The user's own line of work, the one Ctrl+Alt+D writes for.
    public string Category { get; set; } = "auto";
    /// How far results go beyond the draft, for every category.
    public string Strength { get; set; } = "fix";
    public bool Paste { get; set; }
    public bool Send { get; set; }
    public bool Greeted { get; set; }
    /// The size picked last is the size the next prompt starts in.
    public bool Small { get; set; }
    /// On: it is always at the top, in one size or the other. Off: it leaves once the prompt is ready.
    public bool Keep { get; set; } = true;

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
        var category = Category.Named(args.SkipWhile(a => a != "--category").Skip(1).FirstOrDefault() ?? Settings.Current.Category);
        var strength = Strength.Named(args.SkipWhile(a => a != "--strength").Skip(1).FirstOrDefault() ?? Settings.Current.Strength);
        if (args.Contains("--dry")) { output.WriteLine(category.IsAuto ? Engine.Sorting(Shield.Seal(draft.Trim())) : Engine.Message(Shield.Seal(draft.Trim()), e.Language, category, strength)); return 0; }
        try { output.WriteLine(e.Write(draft, category, strength, _ => { }).GetAwaiter().GetResult()); return 0; }
        catch (Exception x) when (x is Failure or IOException or System.ComponentModel.Win32Exception) { error.WriteLine(x.Message); return 1; }
    }
}

/// The one action, the shortcut and the menu. Mirrors Sources/Delegate.swift.
public sealed class Tool : IDisposable
{
    private readonly Application app;
    private readonly Engine engine = new() { Language = Settings.Current.Language };
    private readonly Strip strip = new();
    private readonly Mini mini = new();
    private readonly Paster paster;
    private readonly Forms.NotifyIcon tray = new();
    private readonly DispatcherTimer rest = new(), refresh = new() { Interval = TimeSpan.FromMinutes(25) };
    private readonly HwndSource keys;
    private int run;
    private Form form = Form.Hidden;
    private Form? returnTo;
    private bool resting = true;
    private static Settings Saved => Settings.Current;
    private string lastDraft = "", lastResult = "";
    private Category made = Category.Named(null); // what the last result was written as
    private Strength madeStrength = Strength.All[0];
    private readonly HashSet<string> hotKeys = [];
    private static Strength Far { get => Strength.Named(Saved.Strength); set { Saved.Strength = value.Id; Saved.Save(); } }
    private static Category Mine { get => Category.Named(Saved.Category); set { Saved.Category = value.Id; Saved.Save(); } }

    public Tool(Application app)
    {
        this.app = app;
        strip.Stop += Stop; strip.Dismiss += Close; strip.Shrink += Shrink; strip.Changed += Tell; mini.Expand += Expand; strip.Copy += CopyShown; strip.Retry += () => Start(lastDraft, made); strip.Choose += Choose; strip.Strengthen += Strengthen;
        strip.Shortcut = Shortcut; strip.For(Mine, Far);
        rest.Tick += (_, _) => Rest();
        SystemEvents.DisplaySettingsChanged += Moved;
        refresh.Tick += (_, _) => Task.Run(engine.Reset); refresh.Start();
        BuildTray();
        strip.Closable = !Saved.Keep; strip.Settle("");
        if (Saved.Keep) Go(Form.Mini);
        keys = new HwndSource(new HwndSourceParameters("PromptUntanglerKeys") { ParentWindow = -3 }); // a window that only receives messages
        keys.AddHook((IntPtr _, int m, IntPtr w, IntPtr l, ref bool handled) => { if (m == Native.WmHotKey) { handled = true; Fix((int)w > 1 ? Category.All[(int)w - 1] : null); } else if (m == Native.WmInput) paster!.Heard(l); return IntPtr.Zero; });
        paster = new(keys.Handle);
        Task.Run(engine.Warm);
        for (var n = 1; n < Category.All.Count; n++) // Auto and General have no key of their own
        {
            var key = Category.All[n].Key;
            if (key.Length > 0 && !Native.Types(key[0]) && Native.RegisterHotKey(keys.Handle, n + 1, Native.ModControl | Native.ModAlt | Native.ModNoRepeat, key[0])) hotKeys.Add(key);
        }
        if (!Native.RegisterHotKey(keys.Handle, 1, Native.ModControl | Native.ModAlt | Native.ModNoRepeat, 'D'))
            app.Dispatcher.BeginInvoke(() => Fail("Another app uses Ctrl+Alt+D. Use the icon next to the clock instead."));
        else if (!Settings.Current.Greeted)
        {
            // Windows hides new tray icons, so without this the first start looks like nothing happened.
            Settings.Current.Greeted = true; Settings.Current.Save();
            app.Dispatcher.BeginInvoke(() => { Peek(); RestLater(8); });
        }
    }

    private string Shortcut(Category c) => hotKeys.Contains(c.Key) ? "Ctrl+Alt+" + c.Key : "";

    public void Trigger() => Fix(null);
    /// `once` is a category for this prompt only; without it the user's own category is used.
    private void Fix(Category? once)
    {
        var other = once is not null && once.Id != made.Id;
        if (strip.Busy) { if (other) Start(lastDraft, once!, true); else Stop(); return; }
        if (Board.Concealed) { Fail("What you copied is marked as a password, so I didn't read it."); return; }
        var text = Board.Read();
        if (lastResult.Length > 0 && text == lastResult && (other || Far.Id != madeStrength.Id) && lastDraft.Length > 0) { Start(lastDraft, once ?? made, true); return; }
        if (lastResult.Length > 0 && text == lastResult) // our own output: show it again, do not rewrite a rewrite
        {
            if (form == Form.Strip) { if (Saved.Keep) Shrink(); else Close(); return; }
            Expand(); RestLater(6); return;
        }
        if (text.Length == 0) { Fail("Copy your prompt first (Ctrl+C), then press Ctrl+Alt+D."); return; }
        Start(text, once ?? Mine);
    }

    /// Picked in the strip: it stays, and the prompt in hand is written again for it.
    private void Choose(Category c)
    {
        var taken = strip.Found?.Id; // Auto had already found it
        Mine = c; strip.For(c, Far);
        if (c.Id != made.Id && c.Id != taken && InHand) Start(lastDraft, c, true);
    }
    private void Strengthen(Strength s)
    {
        Far = s; strip.For(strip.Category, s);
        if (s.Id != madeStrength.Id && InHand) Start(lastDraft, made, true);
    }
    /// The prompt being written, or the last one if it is still what the user has copied. Otherwise they have moved on.
    private bool InHand
    {
        get
        {
            var copied = Board.Concealed ? "" : Board.Read();
            return lastDraft.Length > 0 && (strip.Busy || (copied.Length > 0 && (copied == lastResult || copied == lastDraft)));
        }
    }

    /// `again`: the same draft for another category or strength. It is never pasted: the first version may already be in there, or sent.
    private async void Start(string text, Category category, bool again = false)
    {
        var id = ++run; engine.Cancel();
        var stamp = Board.Stamp;
        if (again) paster.Forget(); else paster.Remember();
        made = category; var strength = madeStrength = Far;
        lastDraft = text; lastResult = "";
        rest.Stop(); returnTo = null; resting = false; strip.Begin(); strip.For(category, strength); Go(Saved.Small ? Form.Mini : Form.Strip);
        var drawn = DateTime.MinValue;
        try
        {
            var result = await Task.Run(() => engine.Write(text, category, strength, partial =>
            {
                // At most 12 updates a second: the eye gains nothing from more, the layout costs.
                if (DateTime.UtcNow - drawn < TimeSpan.FromMilliseconds(80)) return;
                drawn = DateTime.UtcNow;
                app.Dispatcher.BeginInvoke(() => { if (run == id && strip.Busy) { if (strip.Phase == Phase.Thinking) strip.Enter(Phase.Writing); strip.Update(partial); } });
            }, found => app.Dispatcher.BeginInvoke(() => { if (run == id) { strip.Take(found); Tell(); } })));
            if (run != id) return;
            result = result.Replace("\r\n", "\n");
            lastResult = result; strip.Update(result);
            // Never overwrite something the user copied in the meantime.
            if (Board.Stamp != stamp && Board.Read() != text) strip.Enter(Phase.Done, "Ready, but you copied something else");
            else if (!Board.Write(result)) strip.Enter(Phase.Done, "Ready, but the clipboard is busy");
            else strip.Enter(Phase.Done, again ? "" : paster.Deliver(text));
            if (strip.Note.Length > 0 && !strip.Note.StartsWith("Pasted")) Peek(); // worth reading in full
            RestLater(8);
        }
        catch (Exception e) when (e is Failure or IOException or InvalidOperationException or System.ComponentModel.Win32Exception) { if (run == id) Fail(e.Message); }
        finally { if (run == id) paster.Forget(); _ = Task.Run(engine.Warm); }
    }

    private void Stop() { run++; paster.Forget(); engine.Cancel(); strip.Enter(Phase.Stopped); RestLater(8); }
    private void Close() { run++; paster.Forget(); engine.Cancel(); Go(Form.Hidden); }
    private void CopyShown() { if (!Board.Write(strip.Shown)) return; lastResult = strip.Shown; strip.Say("Copied", true); RestLater(4); }
    private void Fail(string why) { resting = false; strip.Fail(why); Peek(); RestLater(6); }

    // MARK: size

    private void Go(Form f)
    {
        form = f;
        if (f == Form.Strip) { mini.Hide(); strip.Appear(); return; }
        strip.Vanish(); Tell();
        if (f == Form.Mini) mini.Appear(); else { mini.Hide(); rest.Stop(); }
    }
    private void Expand() { Saved.Small = false; Saved.Save(); returnTo = null; Go(Form.Strip); }
    private void Shrink() { Saved.Small = true; Saved.Save(); returnTo = null; Settle(); Go(Form.Mini); }
    /// Shows the strip for a message that does not fit in the small size, then goes back.
    private void Peek() { if (form != Form.Strip) returnTo = form; Go(Form.Strip); }
    private void Settle() { if (strip.Phase == Phase.Failed) { strip.Settle(lastResult); resting = true; } }
    private void RestLater(double s) { resting = false; Tell(); rest.Stop(); rest.Interval = TimeSpan.FromSeconds(s); rest.Start(); }
    private void Rest()
    {
        rest.Stop();
        if (form == Form.Strip && (strip.IsMouseOver || strip.Open) && (returnTo is not null || !Saved.Keep)) { RestLater(2); return; }
        if (!strip.Busy) { resting = true; strip.For(Mine, Far); Tell(); }
        if (!Saved.Keep) { returnTo = null; Settle(); Go(Form.Hidden); }
        else if (returnTo is { } back) { returnTo = null; Settle(); Go(back); }
    }
    /// Keeps the small size in step with the strip, whichever of the two is showing.
    private void Tell() => mini.Set(strip.Phase, resting ? "" : strip.Phase switch
    {
        Phase.Thinking => (strip.Found ?? strip.Category) is { Guide.Length: > 0 } c ? c.Name : "Reading", Phase.Writing => "Writing", Phase.Stopped => "Stopped", Phase.Failed => "Failed",
        Phase.Done => strip.Note.StartsWith("Pasted") ? "Pasted" : "Ready", _ => "",
    }, strip.Shown.Length);
    private void Moved(object? _, EventArgs e) => app.Dispatcher.BeginInvoke(() => { strip.Replace(); mini.Replace(); });
    private void SetKeep(bool on)
    {
        Saved.Keep = on; strip.Closable = !on; strip.Say(strip.Note);
        if (on) { if (form == Form.Hidden) Go(Saved.Small || strip.Phase == Phase.Hello ? Form.Mini : Form.Strip); }
        else if (!strip.Busy) Go(Form.Hidden);
    }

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
        Add("Fix what I copied", Trigger);
        ((Forms.ToolStripMenuItem)menu.Items[0]).ShortcutKeyDisplayString = "Ctrl+Alt+D";
        foreach (var c in Category.All.Where(c => c.Key.Length > 0))
        {
            Add("Fix it as " + c.Name, () => Fix(c));
            ((Forms.ToolStripMenuItem)menu.Items[^1]).ShortcutKeyDisplayString = Shortcut(c);
        }
        Line();
        var own = new Forms.ToolStripMenuItem("My category: " + Mine.Name);
        foreach (var c in Category.All) own.DropDownItems.Add(new Forms.ToolStripMenuItem(c.Name, null, (_, _) => { Mine = c; if (!strip.Busy) strip.For(c, Far); }) { Checked = c.Id == Mine.Id });
        menu.Items.Add(own);
        var far = new Forms.ToolStripMenuItem("Strength: " + Far.Name);
        foreach (var x in Strength.All) far.DropDownItems.Add(new Forms.ToolStripMenuItem($"{x.Name}: {char.ToLowerInvariant(x.Hint[0])}{x.Hint[1..]}", null, (_, _) => Strengthen(x)) { Checked = x.Id == Far.Id });
        menu.Items.Add(far);
        if (lastResult.Length > 0)
        {
            Line();
            Add("Copy last result", () => Board.Write(lastResult));
            Add("Copy my original text", () => Board.Write(lastDraft));
        }
        Line();
        void Language(string l) { s.Language = engine.Language = l; Task.Run(engine.Reset); }
        Add("Result in the language I wrote", () => Language("same"), s.Language == "same");
        Add("Result in English", () => Language("en"), s.Language == "en");
        Line();
        Add("Paste it for me when ready", () => { s.Paste = !s.Paste; if (!s.Paste) s.Send = false; }, s.Paste);
        if (s.Paste) Add("Then send it (Enter)", () => s.Send = !s.Send, s.Send);
        Line();
        Add("Always keep at the top", () => SetKeep(!s.Keep), s.Keep);
        Add("Open at login", () => AtLogin = !AtLogin, AtLogin);
        Add("Quit", app.Shutdown);
    }

    public void Dispose()
    {
        SystemEvents.DisplaySettingsChanged -= Moved;
        for (var n = 1; n <= Category.All.Count; n++) Native.UnregisterHotKey(keys.Handle, n);
        keys.Dispose();
        tray.Visible = false; tray.Dispose(); engine.Shutdown();
    }
}
