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

public enum Phase { Thinking, Writing, Done, Stopped, Failed, Hello }

/// A strip that hangs from the top edge of the screen. Small by default; opens to the full text on a click.
public sealed class Strip : Window
{
    public static readonly Color Ink = Color.FromRgb(14, 15, 22), Paper = Color.FromRgb(242, 242, 235), Raw = Color.FromRgb(255, 120, 92), Clean = Color.FromRgb(107, 237, 184);
    private const double Tall = 66, Narrow = 470, Wide = 600;

    public event Action? Stop, Copy, Retry, Dismiss;
    public Phase Phase { get; private set; }
    public string Shown { get; private set; } = "";
    public bool Busy => Phase is Phase.Thinking or Phase.Writing;
    public bool Open { get; private set; }

    private string note = "", problem = "";
    private bool copied;
    private readonly Grid root = new() { VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center, Width = Narrow };
    private readonly TranslateTransform slide = new();
    private readonly TextBlock label = Words(13, FontWeights.SemiBold, 1), line = Words(12, FontWeights.Normal, 0.66);
    private readonly TextBlock full = new() { FontSize = 14, LineHeight = 21.5, TextWrapping = TextWrapping.Wrap, Foreground = Fill(Paper, 1), Margin = new(24, 6, 24, 20) };
    private readonly ScrollViewer scroll;
    private readonly StackPanel buttons = new() { Orientation = Orientation.Horizontal, Margin = new(0, 0, 12, 0) };
    private readonly Border words;
    private readonly Figure figure = new();

    private static Brush Fill(Color c, double a) { var b = new SolidColorBrush(c) { Opacity = a }; b.Freeze(); return b; }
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
        var top = new Grid { Height = Tall, ColumnDefinitions = { new() { Width = new(1, GridUnitType.Star) }, new() { Width = GridLength.Auto } } };
        Grid.SetColumnSpan(figure, 2); Grid.SetColumn(buttons, 1);
        top.Children.Add(figure); top.Children.Add(words); top.Children.Add(buttons);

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

    public void Begin() { Shown = ""; note = ""; problem = ""; copied = false; full.Text = ""; figure.Restart(); SetOpen(false); Enter(Phase.Thinking); }
    public void Enter(Phase p, string say = "") { Phase = p; note = say; copied = false; figure.Enter(p); Refresh(); }
    public void Fail(string why) { Begin(); problem = why; Enter(Phase.Failed); }
    public void Say(string s, bool tick = false) { note = s; copied = tick; Refresh(); }

    public void Update(string text)
    {
        var first = Shown.Length == 0;
        Shown = text; figure.Written = text.Length;
        if (Open) { full.Text = text; if (Phase == Phase.Writing && !IsMouseOver) scroll.ScrollToEnd(); }
        if (first) Refresh(); else ShowLine();
    }

    private void Refresh()
    {
        label.Text = note.Length > 0 ? note : Phase switch
        {
            Phase.Thinking => Text.L("Fikrini tuturam", "Getting your idea"),
            Phase.Writing => Text.L("Yazıram", "Writing"),
            Phase.Done => Text.L("Hazırdır, Ctrl+V bas", "Ready, press Ctrl+V"),
            Phase.Stopped => Text.L("Dayandırdım, mətnin yerindədir", "Stopped, your text is untouched"),
            Phase.Hello => Text.L("Hazıram", "Ready when you are"),
            _ => Text.L("Alınmadı", "That didn't work"),
        };
        buttons.Children.Clear();
        if (Busy) Add(Square, Text.L("Dayandır", "Stop"), Raw, () => Stop?.Invoke());
        if (Phase == Phase.Stopped) Add("\uE72C", Text.L("Yenidən başla", "Start again"), Clean, () => Retry?.Invoke());
        if (!Busy && Shown.Length > 0) Add(copied ? "\uE8FB" : "\uE8C8", Text.L("Kopyala", "Copy"), Clean, () => Copy?.Invoke());
        if (Shown.Length > 0) Add(Open ? "\uE70E" : "\uE70D", Open ? Text.L("Yığ", "Collapse") : Text.L("Genişləndir", "Expand"), Paper, Toggle);
        if (!Busy) Add("\uE711", Text.L("Bağla", "Close"), Paper, () => Dismiss?.Invoke());
        words.Cursor = Shown.Length > 0 ? Cursors.Hand : null;
        UpdateLayout(); ShowLine();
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
            Phase.Thinking => Text.L("Sən işinə davam et", "Carry on with your work"),
            Phase.Failed => problem,
            Phase.Hello => Text.L("Promptu kopyala, sonra Ctrl+Alt+D bas", "Copy a prompt, then press Ctrl+Alt+D"),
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
        root.Width = open ? Wide : Narrow;
        if (open && Phase == Phase.Writing) scroll.ScrollToEnd(); else scroll.ScrollToTop();
        if (open && SystemParameters.ClientAreaAnimation) scroll.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.18)));
    }

    // MARK: where it is

    public void Appear()
    {
        var was = IsVisible && Opacity > 0.99;
        var h = new WindowInteropHelper(this).EnsureHandle();
        Place(h);
        if (!IsVisible) Show();
        Place(h); // again, now that Windows has told the window which screen it is on
        BeginAnimation(OpacityProperty, null); Opacity = 1;
        if (was || !SystemParameters.ClientAreaAnimation) return;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        slide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-70, 0, TimeSpan.FromSeconds(0.24)) { EasingFunction = ease });
    }

    /// Flush with the top edge and centred, on the screen the mouse is on.
    private static void Place(IntPtr h)
    {
        Native.GetCursorPos(out var p);
        var m = Native.MonitorFromPoint(p, 2);
        var i = new Native.MonitorInfo { Size = System.Runtime.InteropServices.Marshal.SizeOf<Native.MonitorInfo>() };
        if (!Native.GetMonitorInfoW(m, ref i)) return;
        if (Native.GetDpiForMonitor(m, 0, out var dpi, out _) != 0) dpi = 96;
        int w = (int)Math.Round(660 * dpi / 96.0), t = (int)Math.Round(460 * dpi / 96.0);
        Native.SetWindowPos(h, -1, (i.Work.Left + i.Work.Right - w) / 2, i.Work.Top, w, t, 0x10);
    }

    public void Vanish()
    {
        if (!IsVisible) return;
        var fade = new DoubleAnimation(0, TimeSpan.FromSeconds(SystemParameters.ClientAreaAnimation ? 0.2 : 0));
        fade.Completed += (_, _) => { if (Opacity < 0.01) { Hide(); SetOpen(false); } };
        BeginAnimation(OpacityProperty, fade);
    }

    /// The only thing that moves every frame: one small drawing, no text, no blur.
    private sealed class Figure : FrameworkElement
    {
        public int Written;
        private readonly DispatcherTimer clock = new(DispatcherPriority.Render);
        private DateTime started = DateTime.UtcNow, changed = DateTime.UtcNow, last = DateTime.UtcNow;
        private double mess = 1;
        private Phase phase;

        public Figure() { IsHitTestVisible = false; clock.Tick += (_, _) => InvalidateVisual(); }
        public void Run(bool on) { clock.IsEnabled = on && SystemParameters.ClientAreaAnimation; InvalidateVisual(); }
        public void Restart() { started = changed = last = DateTime.UtcNow; mess = 1; Written = 0; }
        public void Enter(Phase p) { phase = p; changed = DateTime.UtcNow; clock.Interval = TimeSpan.FromMilliseconds(p is Phase.Thinking or Phase.Writing ? 33 : 50); InvalidateVisual(); }

        protected override void OnRender(DrawingContext g)
        {
            var now = DateTime.UtcNow;
            double time = (now - started).TotalSeconds, since = (now - changed).TotalSeconds;
            // The tangle clears as the prompt grows and is gone when it is finished.
            var goal = phase switch { Phase.Writing => 0.2 + 0.8 * Math.Exp(-Written / 600.0), Phase.Done => 0, Phase.Stopped => mess, Phase.Hello => 0.45, _ => 1 };
            mess = SystemParameters.ClientAreaAnimation ? mess + (goal - mess) * Math.Min(1, (now - last).TotalSeconds * 3.5) : goal;
            last = now;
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
            var mood = phase switch { Phase.Writing => Mood.Working, Phase.Done => Mood.Happy, Phase.Stopped => Mood.Asleep, Phase.Failed => Mood.Worried, _ => Mood.Curious };
            Mascot.Draw(g, c, 21, mess, mood, time, 2.4);
        }
    }
}
