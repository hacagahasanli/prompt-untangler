using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace PromptUntangler;

public enum Form { Hidden, Mini, Strip }
public enum Phase { Thinking, Writing, Done, Stopped, Failed, Hello }

/// A strip that hangs from the top edge of the screen. Small by default; opens to the full text on a click.
public sealed class Strip : Window
{
    public static readonly Color Ink = Color.FromRgb(14, 15, 22), Paper = Color.FromRgb(242, 242, 235), Raw = Color.FromRgb(255, 120, 92), Clean = Color.FromRgb(107, 237, 184);
    private const double Tall = 66, SliderRow = 46, Narrow = 510, Wide = 600;

    public event Action? Stop, Copy, Retry, Shrink, Dismiss, Changed;
    public Phase Phase { get; private set; }
    public string Shown { get; private set; } = "";
    public bool Busy => Phase is Phase.Thinking or Phase.Writing;
    public bool Open { get; private set; }
    public string Note => note;
    public bool Closable;
    /// The field the prompt is written for: the running one, at rest the user's own.
    public Category Category { get; private set; } = Category.Named(null);
    /// What Auto took this draft for.
    public Category? Found { get; private set; }
    public event Action<Category>? Choose;
    /// How far results go beyond the draft: the slider.
    public Strength Strength { get; private set; } = Strength.All[0];
    public event Action<Strength>? Strengthen;
    /// Shortcut shown for a category, or empty.
    public Func<Category, string> Shortcut = _ => "";
    private bool picking;

    private string note = "", problem = "";
    private bool copied;
    private readonly Grid root = new() { VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center, Width = Narrow };
    private readonly TranslateTransform slide = new();
    private readonly TextBlock label = Words(13, FontWeights.SemiBold, 1), line = Words(12, FontWeights.Normal, 0.66);
    private readonly TextBlock full = new() { FontSize = 14, LineHeight = 21.5, TextWrapping = TextWrapping.Wrap, Foreground = Fill(Paper, 1), Margin = new(24, 6, 24, 20) };
    private readonly ScrollViewer scroll;
    private readonly StackPanel picker = new() { Orientation = Orientation.Horizontal, Margin = new(76, 0, 0, 4), Height = Tall - 4, VerticalAlignment = VerticalAlignment.Top, Visibility = Visibility.Collapsed };
    private readonly Dial dial = new() { Height = SliderRow, Margin = new(82, Tall, 22, 0), VerticalAlignment = VerticalAlignment.Top, Visibility = Visibility.Collapsed };
    private readonly Grid top = new() { Height = Tall };
    private readonly StackPanel buttons = new() { Orientation = Orientation.Horizontal, Margin = new(0, 0, 12, 0) };
    private readonly Border words;
    private readonly Figure figure = new(false);

    internal static Brush Fill(Color c, double a) { var b = new SolidColorBrush(c) { Opacity = a }; b.Freeze(); return b; }
    private static TextBlock Words(double size, FontWeight w, double a) => new() { FontSize = size, FontWeight = w, Foreground = Fill(Paper, a), TextTrimming = TextTrimming.CharacterEllipsis, TextWrapping = TextWrapping.NoWrap };

    public Strip()
    {
        Title = "Prompt Untangler"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = null; ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false; ShowActivated = false; Topmost = true; Focusable = false; Width = 660; Height = 460; Left = Top = -4000;
        WindowStartupLocation = WindowStartupLocation.Manual; FontFamily = new("Segoe UI Variable Text, Segoe UI"); UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

        scroll = new() { Content = full, Height = 340, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Visibility = Visibility.Collapsed, Focusable = false };
        scroll.Resources.Add(SystemParameters.VerticalScrollBarWidthKey, 8.0);
        scroll.Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar), ThinScrollBar());

        words = new() { Background = Brushes.Transparent, Padding = new(76, 0, 8, 4), Child = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { label, line } } };
        line.Margin = new(0, 2, 0, 0);
        words.MouseLeftButtonUp += (_, _) => Toggle();
        top.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) }); top.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        Grid.SetColumnSpan(figure, 2); Grid.SetColumn(buttons, 1);
        Grid.SetColumnSpan(picker, 2); Grid.SetColumnSpan(dial, 2);
        dial.Picked += s => Strengthen?.Invoke(s);
        top.Background = Brushes.Transparent; top.MouseLeftButtonUp += (_, _) => Pick(false); root.MouseLeave += (_, _) => { if (!dial.Held) Pick(false); };
        top.Children.Add(figure); top.Children.Add(words); top.Children.Add(buttons); top.Children.Add(picker); top.Children.Add(dial);

        // The shadow sits on its own sheet and is cached, so the moving thread never makes it redraw.
        var shadow = new Border { CornerRadius = new(0, 0, 22, 22), Background = Fill(Ink, 1), CacheMode = new BitmapCache(), Effect = new DropShadowEffect { BlurRadius = 24, ShadowDepth = 5, Direction = 270, Opacity = 0.4 } };
        var card = new Border { CornerRadius = new(0, 0, 22, 22), Background = Fill(Ink, 1), Child = new StackPanel { Children = { top, scroll } } };
        root.Children.Add(shadow); root.Children.Add(card);
        root.RenderTransform = slide;
        Content = root;
        SourceInitialized += (_, _) => Native.NeverActivate(new WindowInteropHelper(this).Handle);
        IsVisibleChanged += (_, _) => figure.Run(IsVisible);
    }

    /// Minimal scroll bar: a thin rounded thumb and nothing else.
    private static Style ThinScrollBar()
    {
        var thumbFace = new FrameworkElementFactory(typeof(Border));
        thumbFace.SetValue(Border.BackgroundProperty, Fill(Paper, 0.35)); thumbFace.SetValue(Border.CornerRadiusProperty, new CornerRadius(3)); thumbFace.SetValue(MarginProperty, new Thickness(1, 0, 3, 0));
        var thumb = new Style(typeof(System.Windows.Controls.Primitives.Thumb));
        thumb.Setters.Add(new Setter(TemplateProperty, new ControlTemplate(typeof(System.Windows.Controls.Primitives.Thumb)) { VisualTree = thumbFace }));
        var style = new Style(typeof(System.Windows.Controls.Primitives.ScrollBar));
        style.Setters.Add(new Setter(WidthProperty, 8.0)); style.Setters.Add(new Setter(MinWidthProperty, 8.0));
        style.Setters.Add(new Setter(BackgroundProperty, Brushes.Transparent));
        var template = (ControlTemplate)System.Windows.Markup.XamlReader.Parse(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ScrollBar'><Track Name='PART_Track' IsDirectionReversed='True'><Track.Thumb><Thumb/></Track.Thumb></Track></ControlTemplate>");
        style.Setters.Add(new Setter(TemplateProperty, template));
        style.Resources.Add(typeof(System.Windows.Controls.Primitives.Thumb), thumb);
        return style;
    }

    // MARK: what is shown

    public void Begin() { Shown = ""; note = ""; problem = ""; copied = picking = false; full.Text = ""; figure.Restart(); SetOpen(false); Enter(Phase.Thinking); }
    public void Enter(Phase p, string say = "") { Phase = p; note = say; copied = false; figure.Enter(p); Refresh(); }
    public void Fail(string why) { Begin(); problem = why; Enter(Phase.Failed); }
    /// A message that has been read makes way for the last result.
    public void Settle(string result) { Begin(); Shown = result; Enter(result.Length > 0 ? Phase.Done : Phase.Hello); }
    public void For(Category c, Strength s) { if (c.Id != Category.Id || Phase == Phase.Thinking) Found = null; Category = c; Strength = s; picking = false; Refresh(); }
    public void Take(Category c) { Found = c; Refresh(); }
    public void Say(string s, bool tick = false) { note = s; copied = tick; Refresh(); }

    public void Update(string text)
    {
        var first = Shown.Length == 0;
        Shown = text; figure.Written = text.Length;
        if (Open) { full.Text = text; if (Phase == Phase.Writing && !IsMouseOver) scroll.ScrollToEnd(); }
        if (first) Refresh(); else { ShowLine(); Changed?.Invoke(); }
    }

    private string Kind => Category.Name + (Found is { } f ? ": " + f.Name : "");
    private void Refresh()
    {
        label.Text = note.Length > 0 ? note : Phase switch
        {
            Phase.Thinking => "Getting your idea",
            Phase.Writing => "Writing",
            Phase.Done => "Ready, press Ctrl+V",
            Phase.Stopped => "Stopped, your text is untouched",
            Phase.Hello => "Ready when you are",
            _ => "That didn't work",
        };
        words.Visibility = buttons.Visibility = picking ? Visibility.Hidden : Visibility.Visible;
        picker.Visibility = dial.Visibility = picking ? Visibility.Visible : Visibility.Collapsed;
        top.Height = picking ? Tall + SliderRow : Tall;
        root.Width = Open || picking ? Wide : Narrow; // the categories need the width of the open strip
        if (picking) dial.Show(Strength);
        picker.Children.Clear();
        if (picking) foreach (var c in Category.All)
            picker.Children.Add(Pill(c.Name, c.Name, c.Id == Category.Id, Shortcut(c) is { Length: > 0 } keys ? $"{c.Name}. For one prompt only: {keys}" : c.IsAuto ? "Reads your draft and picks one of these itself" : c.Name, () => Choose?.Invoke(c)));
        buttons.Children.Clear();
        // Messages need the room more than the category does.
        if (Phase != Phase.Failed && (note.Length == 0 || copied || note.StartsWith("Pasted")))
            buttons.Children.Add(Pill(Kind + (Strength.Guide.Length == 0 ? "" : " · " + Strength.Name), $"Category: {Kind}, strength: {Strength.Name}", false, "What kind of work the prompt is for, and how far it goes beyond your words", () => Pick(true)));
        if (Busy) Add(Square, "Stop", Raw, () => Stop?.Invoke());
        if (Phase == Phase.Stopped) Add("\uE72C", "Start again", Clean, () => Retry?.Invoke());
        if (!Busy && Shown.Length > 0) Add(copied ? "\uE8FB" : "\uE8C8", "Copy", Clean, () => Copy?.Invoke());
        if (Shown.Length > 0) Add(Open ? "\uE70E" : "\uE70D", Open ? "Collapse" : "Expand", Paper, Toggle);
        Add("\uE738", "Shrink", Paper, () => Shrink?.Invoke());
        if (!Busy && Closable) Add("\uE711", "Close", Paper, () => Dismiss?.Invoke());
        words.Cursor = Shown.Length > 0 ? Cursors.Hand : null;
        UpdateLayout(); ShowLine(); Changed?.Invoke();
        if (IsVisible && AutomationPeerFor(label) is { } peer) peer.RaiseAutomationEvent(System.Windows.Automation.Peers.AutomationEvents.LiveRegionChanged);
    }
    private static System.Windows.Automation.Peers.AutomationPeer? AutomationPeerFor(UIElement e)
    {
        AutomationProperties.SetLiveSetting(e, AutomationLiveSetting.Polite);
        return System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(e);
    }

    private void ShowLine()
    {
        var flat = Shown.Replace('\n', ' ');
        line.Text = Phase switch
        {
            Phase.Thinking => "Carry on with your work",
            Phase.Failed => problem,
            Phase.Hello => "Copy a prompt, then press Ctrl+Alt+D",
            Phase.Writing => Tail(flat),
            _ => flat[..Math.Min(140, flat.Length)],
        };
        line.ToolTip = Phase == Phase.Failed ? problem : null;
    }

    /// While writing, the newest words matter, so the beginning is what gets cut.
    private string Tail(string s)
    {
        var room = words.ActualWidth - 84;
        if (room < 40) return s;
        double Size(string t) => new FormattedText(t, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(FontFamily, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), 12, Brushes.White, 1).WidthIncludingTrailingWhitespace;
        if (s.Length < 140 && Size(s) <= room) return s;
        int low = 0, high = Math.Min(140, s.Length);
        while (low < high) { var mid = (low + high + 1) / 2; if (Size("…" + s[^mid..]) <= room) low = mid; else high = mid - 1; }
        return "…" + s[^low..];
    }

    /// One click on the category, one on the new one. No menu, so nothing takes the focus.
    private void Pick(bool on) { if (picking != on) { picking = on; Refresh(); } }
    private static Button Pill(string title, string name, bool chosen, string tip, Action action)
    {
        var face = new Border { Height = 26, CornerRadius = new(13), Padding = new(10, 0, 10, 1), Background = Fill(chosen ? Clean : Paper, chosen ? 1 : 0.1),
            Child = new TextBlock { Text = title, FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = Fill(chosen ? Ink : Paper, chosen ? 1 : 0.88), VerticalAlignment = VerticalAlignment.Center } };
        var b = new Button { Content = new Border { Height = 44, Background = Brushes.Transparent, Padding = new(0, 9, 6, 9), Child = face, Cursor = Cursors.Hand, ToolTip = tip }, Focusable = false, Template = Bare };
        AutomationProperties.SetName(b, chosen ? name + ", selected" : name);
        b.Click += (_, _) => action();
        return b;
    }

    private const string Square = "stop";
    private void Add(string glyph, string name, Color color, Action action)
    {
        FrameworkElement sign = glyph == Square // the icon font only has a hollow one
            ? new Border { Width = 11, Height = 11, CornerRadius = new(2), Background = Fill(color, 1) }
            : new TextBlock { Text = glyph, FontFamily = new("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 12.5, Foreground = Fill(color, 0.95) };
        sign.HorizontalAlignment = HorizontalAlignment.Center; sign.VerticalAlignment = VerticalAlignment.Center;
        var face = new Border { Width = 30, Height = 30, CornerRadius = new(15), Background = Fill(Paper, 0.08), Child = sign };
        var b = new Border { Width = 34, Height = 44, Background = Brushes.Transparent, Child = face, ToolTip = name, Cursor = Cursors.Hand };
        var button = new Button { Content = b, Focusable = false, Template = Bare };
        AutomationProperties.SetName(button, name);
        button.MouseEnter += (_, _) => face.Background = Fill(Paper, 0.18);
        button.MouseLeave += (_, _) => face.Background = Fill(Paper, 0.08);
        button.Click += (_, _) => action();
        buttons.Children.Add(button);
    }
    private static readonly ControlTemplate Bare = new(typeof(Button)) { VisualTree = new FrameworkElementFactory(typeof(ContentPresenter)) };

    private void Toggle() { if (Shown.Length > 0) { SetOpen(!Open); Refresh(); } }
    private void SetOpen(bool open)
    {
        Open = open;
        if (open) full.Text = Shown;
        scroll.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        root.Width = open || picking ? Wide : Narrow;
        if (open && Phase == Phase.Writing) scroll.ScrollToEnd(); else scroll.ScrollToTop();
        if (open && SystemParameters.ClientAreaAnimation) scroll.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.18)));
    }

    // MARK: where it is

    public void Appear()
    {
        figure.Wake();
        var was = IsVisible && Opacity > 0.99;
        var h = new WindowInteropHelper(this).EnsureHandle();
        Place(h, 660, 460);
        if (!IsVisible) Show();
        Place(h, 660, 460); // again, now that Windows has told the window which screen it is on
        BeginAnimation(OpacityProperty, null); Opacity = 1;
        if (was || !SystemParameters.ClientAreaAnimation) return;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        slide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-70, 0, TimeSpan.FromSeconds(0.24)) { EasingFunction = ease });
    }

    /// Flush with the top edge and centred, on the screen the mouse is on.
    internal static void Place(IntPtr h, int wide, int tall)
    {
        Native.GetCursorPos(out var p);
        var m = Native.MonitorFromPoint(p, 2);
        var i = new Native.MonitorInfo { Size = System.Runtime.InteropServices.Marshal.SizeOf<Native.MonitorInfo>() };
        if (!Native.GetMonitorInfoW(m, ref i)) return;
        if (Native.GetDpiForMonitor(m, 0, out var dpi, out _) != 0) dpi = 96;
        int w = (int)Math.Round(wide * dpi / 96.0), t = (int)Math.Round(tall * dpi / 96.0);
        Native.SetWindowPos(h, -1, (i.Work.Left + i.Work.Right - w) / 2, i.Work.Top, w, t, 0x10);
    }

    public void Replace() { if (IsVisible) Place(new WindowInteropHelper(this).Handle, 660, 460); }

    public void Vanish()
    {
        picking = false;
        if (!IsVisible) return;
        var fade = new DoubleAnimation(0, TimeSpan.FromSeconds(SystemParameters.ClientAreaAnimation ? 0.2 : 0));
        fade.Completed += (_, _) => { if (Opacity < 0.01) { Hide(); SetOpen(false); } };
        BeginAnimation(OpacityProperty, fade);
    }
}

/// The strength slider. It moves with the mouse and takes effect when let go, so passing a stop on the way starts nothing.
internal sealed class Dial : Grid
{
    private const double Track = 230, Knob = 18;
    private readonly Slider slider = new() { Minimum = 0, Maximum = Strength.All.Count - 1, TickFrequency = 1, SmallChange = 1, LargeChange = 1, Width = Track, Height = 24, Focusable = false, Cursor = Cursors.Hand };
    private readonly Canvas face = new() { Width = Track, Height = 40, IsHitTestVisible = false };
    private readonly Border fill = new() { Height = 4, CornerRadius = new(2), Background = Strip.Fill(Strip.Clean, 1) }, knob = new() { Width = Knob, Height = Knob, CornerRadius = new(Knob / 2), Background = Strip.Fill(Strip.Paper, 1) };
    private readonly List<Border> dots = [];
    private readonly List<TextBlock> names = [];
    private readonly TextBlock hint = new() { FontSize = 12, Foreground = Strip.Fill(Strip.Paper, 0.72), VerticalAlignment = VerticalAlignment.Center, Margin = new(16, 0, 0, 6), TextTrimming = TextTrimming.CharacterEllipsis };
    private bool telling;
    public bool Held { get; private set; }
    public event Action<Strength>? Picked;

    public Dial()
    {
        Background = Brushes.Transparent;
        ColumnDefinitions.Add(new() { Width = GridLength.Auto }); ColumnDefinitions.Add(new());
        void Put(UIElement e, double x, double y) { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); face.Children.Add(e); }
        Put(new Border { Width = Track, Height = 4, CornerRadius = new(2), Background = Strip.Fill(Strip.Paper, 0.16) }, 0, 7);
        Put(fill, 0, 7);
        for (var i = 0; i < Strength.All.Count; i++)
        {
            var dot = new Border { Width = 7, Height = 7, CornerRadius = new(3.5) }; dots.Add(dot); Put(dot, At(i) - 3.5, 5.5);
            var name = new TextBlock { Text = Strength.All[i].Name, FontSize = 11, FontWeight = FontWeights.SemiBold }; names.Add(name);
            name.Measure(new(200, 40)); var wide = name.DesiredSize.Width;
            Put(name, i == 0 ? 0 : i == Strength.All.Count - 1 ? Track - wide : At(i) - wide / 2, 21);
        }
        Put(knob, 0, 0);
        // The real slider lies over the drawing: invisible, but it is what a screen reader finds and can move.
        slider.Opacity = 0; slider.IsHitTestVisible = false;
        AutomationProperties.SetName(slider, "Strength");
        var left = new Grid { Background = Brushes.Transparent, Cursor = Cursors.Hand, Width = Track, Height = 40, VerticalAlignment = VerticalAlignment.Top, Children = { face, slider } };
        slider.VerticalAlignment = VerticalAlignment.Top;
        SetColumn(hint, 1); Children.Add(left); Children.Add(hint);

        double Place(MouseEventArgs e) => Math.Clamp((e.GetPosition(left).X - Knob / 2) / (Track - Knob), 0, 1) * (Strength.All.Count - 1);
        left.MouseLeftButtonDown += (_, e) => { Held = left.CaptureMouse(); Move(Place(e)); e.Handled = true; };
        left.MouseMove += (_, e) => { if (Held) Move(Place(e)); };
        left.MouseLeftButtonUp += (_, e) => { e.Handled = true; if (!Held) return; var i = (int)Math.Round(Place(e)); Held = false; left.ReleaseMouseCapture(); Picked?.Invoke(Strength.All[i]); };
        left.LostMouseCapture += (_, _) => { if (Held) { Held = false; Move(slider.Value); } };
        slider.ValueChanged += (_, e) => { if (!telling) Picked?.Invoke(Strength.All[(int)Math.Round(e.NewValue)]); }; // only assistive tools get here
    }

    private static double At(double i) => Knob / 2 + i / (Strength.All.Count - 1) * (Track - Knob);
    public void Show(Strength s)
    {
        var i = Strength.All.ToList().FindIndex(x => x.Id == s.Id);
        telling = true; slider.Value = i; telling = false; Move(i);
    }
    private void Move(double at)
    {
        var now = (int)Math.Round(at);
        Canvas.SetLeft(knob, At(at) - Knob / 2); fill.Width = At(at);
        for (var i = 0; i < dots.Count; i++)
        {
            dots[i].Background = Strip.Fill(i <= at ? Strip.Clean : Strip.Paper, i <= at ? 1 : 0.4);
            names[i].Foreground = Strip.Fill(i == now ? Strip.Clean : Strip.Paper, i == now ? 1 : 0.62);
        }
        hint.Text = Strength.All[now].Hint;
        AutomationProperties.SetHelpText(slider, $"{Strength.All[now].Name}: {Strength.All[now].Hint}");
    }
}

/// The small size: a pill at the very top edge that grows a word while there is something to say.
public sealed class Mini : Window
{
    private readonly Figure figure = new(true) { Width = 30 };
    private readonly TextBlock word = new() { FontSize = 11.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new(1, 0, 11, 1) };
    private readonly Button pill;
    private Phase phase = Phase.Hello;
    public event Action? Expand;

    public Mini()
    {
        Title = "Prompt Untangler (small)"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = null; ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false; ShowActivated = false; Topmost = true; Focusable = false; Width = 200; Height = 40; Left = Top = -4000;
        WindowStartupLocation = WindowStartupLocation.Manual; FontFamily = new("Segoe UI Variable Text, Segoe UI"); UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        var face = new Border { Height = 24, CornerRadius = new(0, 0, 10, 10), Background = Strip.Fill(Strip.Ink, 1), Cursor = Cursors.Hand, Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { figure, word } } };
        pill = new() { Content = face, Focusable = false, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, ToolTip = "Prompt Untangler: click to open", Template = new(typeof(Button)) { VisualTree = new FrameworkElementFactory(typeof(ContentPresenter)) } };
        pill.Click += (_, _) => Expand?.Invoke();
        Content = pill;
        SourceInitialized += (_, _) => Native.NeverActivate(new WindowInteropHelper(this).Handle);
        IsVisibleChanged += (_, _) => figure.Run(IsVisible);
        Set(Phase.Hello, "", 0);
    }

    public void Set(Phase p, string say, int written)
    {
        if (p != phase) { if (p == Phase.Thinking) figure.Restart(); figure.Enter(phase = p); }
        figure.Written = written;
        word.Text = say; word.Visibility = say.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        word.Foreground = Strip.Fill(p == Phase.Done ? Strip.Clean : Strip.Paper, 1);
        AutomationProperties.SetName(pill, say.Length > 0 ? "Prompt Untangler, " + say : "Prompt Untangler");
    }

    public void Appear()
    {
        figure.Wake();
        var h = new WindowInteropHelper(this).EnsureHandle();
        Strip.Place(h, 200, 40);
        if (!IsVisible) Show();
        Strip.Place(h, 200, 40);
    }
    public void Replace() { if (IsVisible) Strip.Place(new WindowInteropHelper(this).Handle, 200, 40); }
}

/// The only thing that moves: one small drawing, no text, no blur. It can be on screen all day, so at rest it stands still and costs nothing.
internal sealed class Figure : FrameworkElement
{
    public int Written;
    private readonly bool tiny;
    private readonly DispatcherTimer clock = new(DispatcherPriority.Render);
    private DateTime started = DateTime.UtcNow, changed = DateTime.UtcNow, last = DateTime.UtcNow, woke = DateTime.UtcNow;
    private double mess = 1;
    private bool shown;
    private Phase phase;

    public Figure(bool tiny)
    {
        this.tiny = tiny; IsHitTestVisible = false;
        clock.Tick += (_, _) => { if (phase is not (Phase.Thinking or Phase.Writing) && (DateTime.UtcNow - woke).TotalSeconds > 3) clock.Stop(); InvalidateVisual(); };
    }
    public void Run(bool on) { shown = on; if (on) Wake(); else clock.Stop(); }
    public void Wake() { woke = DateTime.UtcNow; if (shown && SystemParameters.ClientAreaAnimation) clock.Start(); InvalidateVisual(); }
    public void Restart() { started = changed = last = DateTime.UtcNow; mess = 1; Written = 0; }
    public void Enter(Phase p) { phase = p; changed = DateTime.UtcNow; clock.Interval = TimeSpan.FromMilliseconds(p is Phase.Thinking or Phase.Writing ? 33 : 50); Wake(); }

    protected override void OnRender(DrawingContext g)
    {
        var now = DateTime.UtcNow;
        double time = clock.IsEnabled ? (now - started).TotalSeconds : 1, since = (now - changed).TotalSeconds; // at rest never frozen mid-blink
        // The tangle clears as the prompt grows and is gone when it is finished.
        var goal = phase switch { Phase.Writing => 0.2 + 0.8 * Math.Exp(-Written / 600.0), Phase.Done => 0, Phase.Stopped => mess, Phase.Hello => 0.45, _ => 1 };
        mess = SystemParameters.ClientAreaAnimation ? mess + (goal - mess) * Math.Min(1, (now - last).TotalSeconds * 3.5) : goal;
        last = now;
        var mood = phase switch { Phase.Writing => Mood.Working, Phase.Done => Mood.Happy, Phase.Stopped => Mood.Asleep, Phase.Failed => Mood.Worried, _ => Mood.Curious };
        if (tiny) { Mascot.Draw(g, new(ActualWidth / 2 + 0.5, 11.5), 7.5, mess, mood, time, 1.3); return; }
        var c = new Point(41, 32 + 1.6 * Math.Sin(time * 2.4));
        if (phase == Phase.Done && since < 1.1) c.Y -= Math.Abs(Math.Sin(since * Math.PI / 0.55)) * 11 * (1 - since / 1.1); // two hops
        // Its loose end runs under the words: wavy at first, a straight line when done.
        double x0 = 60, x1 = ActualWidth - 22, y0 = c.Y + 14;
        if (x1 > x0)
        {
            var tail = new List<Point>();
            for (var x = x0; x <= x1; x += 5)
            {
                var k = (x - x0) / (x1 - x0);
                tail.Add(new(x, 57 + mess * 4.5 * Math.Sin(x * 0.085 - time * 4) * Math.Min(1, k * 6) - (1 - Math.Min(1, k * 9)) * (57 - y0)));
            }
            g.DrawGeometry(null, Mascot.Line(Mascot.Tint(mess, 0.75), 1.8), Mascot.Poly(tail, false));
        }
        Mascot.Draw(g, c, 21, mess, mood, time, 2.4);
    }
}
