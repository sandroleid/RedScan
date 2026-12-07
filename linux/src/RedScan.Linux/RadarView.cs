using System.Diagnostics;

namespace RedScan.Linux;

/// <summary>Animiertes Radar mit Blips für gefundene Geräte – Nachbau der Windows-/macOS-RadarView (Cairo).</summary>
public sealed class RadarView
{
    private const double SweepSeconds = 2.4;
    private const int SweepWedges = 90; // 90 × 2° = 180° Schweif

    public Gtk.DrawingArea Widget { get; }

    private bool _active;
    private int _loop;
    private IReadOnlyList<string> _blips = Array.Empty<string>();
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    public RadarView(int height)
    {
        Widget = Gtk.DrawingArea.New();
        Widget.SetContentHeight(height);
        Widget.SetHexpand(true);
        Widget.SetDrawFunc((_, cr, w, h) =>
        {
            try { Draw(cr, w, h); }
            catch (Exception ex) { Log.Write("Radar: " + ex.Message); }
        });
        ThemeService.Changed += () => Widget.QueueDraw();
    }

    public void Update(bool active, IEnumerable<string> blipIps)
    {
        _blips = blipIps.Where(ip => !string.IsNullOrWhiteSpace(ip)).Distinct().ToList();
        if (active != _active)
        {
            _active = active;
            if (active) _ = AnimateAsync(++_loop);
        }
        Widget.QueueDraw();
    }

    private async Task AnimateAsync(int loop)
    {
        // Läuft auf dem GLib-Hauptthread (SynchronizationContext von RunWithSynchronizationContext)
        while (_active && loop == _loop)
        {
            Widget.QueueDraw();
            await Task.Delay(16);
        }
        Widget.QueueDraw();
    }

    private static void Source(Cairo.Context cr, Rgba c, double alpha) =>
        cr.SetSourceRgba(c.Rd, c.Gd, c.Bd, Math.Clamp(alpha, 0, 1));

    private void Draw(Cairo.Context cr, int width, int height)
    {
        double s = Math.Floor((double)Math.Min(width, height));
        if (s <= 0) return;
        double r = s / 2;
        double cx = width / 2.0, cy = height / 2.0;
        var red = Palette.Red;
        var redBright = Palette.RedBright;
        var bg = Palette.Bg;

        // Hintergrund: radialer Verlauf Rot 18 % → Hintergrund 20 %
        var pat = new Cairo.RadialGradient(cx, cy, 0, cx, cy, r);
        pat.AddColorStopRgba(0, red.Rd, red.Gd, red.Bd, 0.18);
        pat.AddColorStopRgba(1, bg.Rd, bg.Gd, bg.Bd, 0.2);
        cr.NewPath();
        cr.Arc(cx, cy, r, 0, 2 * Math.PI);
        cr.SetSource(pat);
        cr.Fill();

        // Ringe
        cr.LineWidth = 1;
        for (int i = 1; i < 5; i++)
        {
            double d = s * i / 4;
            cr.NewPath();
            cr.Arc(cx, cy, d / 2 - 0.5, 0, 2 * Math.PI);
            Source(cr, red, 0.22);
            cr.Stroke();
        }

        // Fadenkreuz
        Source(cr, red, 0.15);
        cr.NewPath();
        cr.MoveTo(Math.Floor(cx) + 0.5, cy - r);
        cr.LineTo(Math.Floor(cx) + 0.5, cy + r);
        cr.MoveTo(cx - r, Math.Floor(cy) + 0.5);
        cr.LineTo(cx + r, Math.Floor(cy) + 0.5);
        cr.Stroke();

        // Sweep: Schweif aus Kreissegmenten mit ansteigender Deckkraft (0 → 0,55)
        if (_active)
        {
            double rot = (_clock.Elapsed.TotalSeconds % SweepSeconds) / SweepSeconds * 360.0;
            double step = 180.0 / SweepWedges;
            for (int k = 0; k < SweepWedges; k++)
            {
                double a0 = rot - 180 + k * step;
                double a1 = Math.Min(a0 + step + 0.35, rot);
                double alpha = 0.55 * (k + 1) / SweepWedges;
                cr.NewPath();
                cr.MoveTo(cx, cy);
                cr.Arc(cx, cy, r, a0 * Math.PI / 180, a1 * Math.PI / 180);
                cr.ClosePath();
                Source(cr, redBright, alpha);
                cr.Fill();
            }
        }

        // Blips
        foreach (var ip in _blips)
        {
            var (px, py) = Position(ip, s);
            Dot(cr, cx + px, cy + py, 12, redBright, Palette.Glow(0.28)); // Leuchten
            Dot(cr, cx + px, cy + py, 6, redBright, 1);
        }

        // Eigene Position in der Mitte
        Dot(cr, cx, cy, 13, red, Palette.Glow(0.35));
        Dot(cr, cx, cy, 5, Palette.White, 1);
    }

    private static void Dot(Cairo.Context cr, double x, double y, double d, Rgba c, double alpha)
    {
        cr.NewPath();
        cr.Arc(x, y, d / 2, 0, 2 * Math.PI);
        Source(cr, c, alpha);
        cr.Fill();
    }

    /// <summary>Gleiche Verteilung wie macOS/Windows: goldener Winkel nach letztem Oktett.</summary>
    public static (double X, double Y) Position(string ip, double size)
    {
        var last = ip.Split('.').LastOrDefault();
        double n = int.TryParse(last, out var v) ? v : 1;
        double a = n * 2.399963;
        double rr = (0.22 + (n % 11) / 15) * size / 2;
        return (Math.Cos(a) * rr, Math.Sin(a) * rr);
    }
}
