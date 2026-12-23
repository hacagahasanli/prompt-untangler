using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PromptUntangler;

public enum Mood { Curious, Working, Happy, Asleep, Worried }

/// A loop of thread with eyes. Tangled while the thought is rough, a clean ring once it is clear. Same drawing as Sources/Mascot.swift.
public static class Mascot
{
    private static readonly Brush White = Solid(0.97, 0.97, 0.94), Dark = Solid(0.05, 0.06, 0.09);

    private static Brush Solid(double r, double g, double b, double a = 1) { var x = new SolidColorBrush(Rgb(r, g, b, a)); x.Freeze(); return x; }
    private static Color Rgb(double r, double g, double b, double a = 1) => Color.FromArgb((byte)(a * 255), (byte)(r * 255), (byte)(g * 255), (byte)(b * 255));

    /// Coral through amber to mint, so the way between never turns muddy.
    public static Brush Tint(double mess, double alpha = 1)
    {
        double[] coral = [1, 0.47, 0.36], amber = [1, 0.8, 0.4], mint = [0.42, 0.93, 0.72];
        var m = Math.Clamp(mess, 0, 1);
        var (a, b, k) = m > 0.5 ? (amber, coral, m * 2 - 1) : (mint, amber, m * 2);
        return Solid(a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k, a[2] + (b[2] - a[2]) * k, alpha);
    }

    public static Pen Line(Brush b, double w)
    {
        var p = new Pen(b, w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
        p.Freeze(); return p;
    }

    /// mess 1 = tangle, 0 = ring. Three turns of the same thread that fall into one another as it clears up.
    private static Geometry Thread(Point c, double r, double mess, double time)
    {
        var points = new Point[151];
        for (var i = 0; i < points.Length; i++)
        {
            var a = i / 150.0 * 6 * Math.PI;
            var wobble = 0.26 * Math.Sin(a * 5 / 3 + time * 1.7) + 0.2 * Math.Cos(a * 7 / 3 - time * 1.1);
            var k = r * (1 - 0.1 * mess + mess * wobble + 0.02 * Math.Sin(a * 2 + time * 2));
            points[i] = new(c.X + k * Math.Cos(a) + mess * r * 0.12 * Math.Sin(a / 3 + time), c.Y + k * Math.Sin(a));
        }
        return Poly(points, true);
    }

    public static Geometry Poly(IList<Point> points, bool closed)
    {
        var g = new StreamGeometry();
        using (var x = g.Open()) { x.BeginFigure(points[0], false, closed); x.PolyLineTo(points.Skip(1).ToList(), true, true); }
        g.Freeze(); return g;
    }

    public static void Draw(DrawingContext g, Point c, double r, double mess, Mood mood, double time, double line)
    {
        g.DrawEllipse(Tint(mess, 0.16), null, c, r, r);
        g.DrawGeometry(null, Line(Tint(mess), line), Thread(c, r, mess, time));
        double gap = r * 0.37, e = r * 0.29;
        var blink = mood is not (Mood.Happy or Mood.Asleep) && time % 3.4 > 3.25;
        foreach (var side in new[] { -1, 1 })
        {
            var o = new Point(c.X + side * gap, c.Y - r * 0.06);
            if (mood is Mood.Happy or Mood.Asleep || blink)
            {
                var bend = mood == Mood.Happy ? -e * 1.3 : e * 0.7; // smiling arcs or closed lids
                var lid = new StreamGeometry();
                using (var x = lid.Open()) { x.BeginFigure(new(o.X - e * 0.85, o.Y - bend * 0.3), false, false); x.QuadraticBezierTo(new(o.X, o.Y + bend), new(o.X + e * 0.85, o.Y - bend * 0.3), true, true); }
                lid.Freeze();
                g.DrawGeometry(null, Line(White, r * 0.13), lid);
                continue;
            }
            var look = mood switch
            {
                Mood.Working => new Vector(e * 0.42 * (0.35 + 0.65 * Math.Abs(Math.Sin(time * 2.2))), e * 0.3), // reads along the line
                Mood.Worried => new Vector(0, e * 0.35),
                _ => new Vector(e * 0.45 * Math.Sin(time * 1.3), -e * 0.35 * Math.Abs(Math.Cos(time * 0.9))),
            };
            g.DrawEllipse(White, null, o, e, e * 1.1);
            g.DrawEllipse(Dark, null, o + look, e * 0.55, e * 0.55);
        }
    }

    /// The tray icon, drawn at the size the tray asks for.
    public static System.Drawing.Icon TrayIcon(int size)
    {
        var v = new DrawingVisual();
        using (var g = v.RenderOpen())
        {
            var c = new Point(size / 2.0, size / 2.0);
            g.DrawEllipse(Dark, null, c, size * 0.42, size * 0.42); // so it reads on a light taskbar too
            Draw(g, c, size * 0.38, 0.4, Mood.Curious, 0.9, size * 0.075);
        }
        var bmp = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32); bmp.Render(v);
        var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bmp));
        using var body = new MemoryStream(); png.Save(body);
        using var ico = new MemoryStream(); var w = new BinaryWriter(ico);
        w.Write((short)0); w.Write((short)1); w.Write((short)1);
        w.Write((byte)size); w.Write((byte)size); w.Write((short)0); w.Write((short)1); w.Write((short)32); w.Write((int)body.Length); w.Write(22);
        w.Write(body.ToArray()); w.Flush(); ico.Position = 0;
        return new System.Drawing.Icon(ico, size, size);
    }
}
