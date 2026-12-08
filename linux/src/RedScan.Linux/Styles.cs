using System.Globalization;

namespace RedScan.Linux;

/// <summary>Farb-Tokens – identisch zu App.xaml der Windows-Version (Dunkel = Standard, Hell).</summary>
public readonly record struct Rgba(byte R, byte G, byte B, double A = 1)
{
    public static Rgba Hex(string hex, double a = 1) => new(
        byte.Parse(hex.AsSpan(1, 2), NumberStyles.HexNumber),
        byte.Parse(hex.AsSpan(3, 2), NumberStyles.HexNumber),
        byte.Parse(hex.AsSpan(5, 2), NumberStyles.HexNumber), a);

    /// <summary>Windows-Schreibweise #AARRGGBB.</summary>
    public static Rgba Argb(string hex) => Hex("#" + hex.Substring(3, 6), int.Parse(hex.AsSpan(1, 2), NumberStyles.HexNumber) / 255.0);

    public Rgba WithAlpha(double a) => this with { A = a };
    public string Css => A >= 0.999 ? $"#{R:X2}{G:X2}{B:X2}" : $"rgba({R},{G},{B},{A.ToString("0.###", CultureInfo.InvariantCulture)})";
    public string Key => $"{R:X2}{G:X2}{B:X2}{(int)Math.Round(A * 255):X2}";
    public double Rd => R / 255.0;
    public double Gd => G / 255.0;
    public double Bd => B / 255.0;
}

public static class Palette
{
    public static readonly Rgba White = Rgba.Hex("#FFFFFF");
    public static readonly Rgba Red = Rgba.Hex("#E82230");
    public static readonly Rgba RedDeep = Rgba.Hex("#6B0A12");
    public static readonly Rgba RedGradientStart = Rgba.Hex("#FF566B");

    static bool L => ThemeService.IsLight;

    public static Rgba Bg => L ? Rgba.Hex("#F6F1F2") : Rgba.Hex("#0D0809");
    public static Rgba Panel => L ? Rgba.Hex("#FBF7F7") : Rgba.Hex("#14090B");
    public static Rgba Card => L ? Rgba.Hex("#FFFFFF") : Rgba.Hex("#1D1012");
    public static Rgba CardHi => L ? Rgba.Hex("#F7E6E8") : Rgba.Hex("#2A1316");
    public static Rgba Text => L ? Rgba.Hex("#1A0F11") : Rgba.Hex("#FFFFFF");
    public static Rgba Dim => L ? Rgba.Argb("#9E1A0F11") : Rgba.Argb("#8CFFFFFF");
    public static Rgba Faint => L ? Rgba.Argb("#661A0F11") : Rgba.Argb("#52FFFFFF");
    public static Rgba Stroke => L ? Rgba.Argb("#1A1A0F11") : Rgba.Argb("#14FFFFFF");
    public static Rgba Inset => L ? Rgba.Argb("#0D1A0F11") : Rgba.Argb("#4D000000");
    public static Rgba RedBright => L ? Rgba.Hex("#C8102E") : Rgba.Hex("#FF566B");
    public static Rgba RedTint => L ? Rgba.Argb("#1AE82230") : Rgba.Argb("#22E82230");
    public static Rgba RedPill => L ? Rgba.Argb("#1AE82230") : Rgba.Argb("#24E82230");
    public static Rgba RedTintStroke => L ? Rgba.Argb("#4DE82230") : Rgba.Argb("#73E82230");
    /// <summary>Radar-Leuchten im Hellmodus etwa halbiert (wie Windows/macOS).</summary>
    public static double Glow(double a) => L ? a / 2 : a;
}

/// <summary>GTK-CSS im roten Design. Wird beim Wechsel der Darstellung neu geladen.</summary>
public static class Styles
{
    private static Gtk.CssProvider? _provider;

    public static void Install()
    {
        var display = Gdk.Display.GetDefault() ?? throw new InvalidOperationException("Kein Display verfügbar");
        _provider = Gtk.CssProvider.New();
        Gtk.StyleContext.AddProviderForDisplay(display, _provider, 800); // > APPLICATION (600): auch über libadwaita
        Apply();
        ThemeService.Changed += Apply;
    }

    private static void Apply()
    {
        Adw.StyleManager.GetDefault().SetColorScheme(ThemeService.IsLight ? Adw.ColorScheme.ForceLight : Adw.ColorScheme.ForceDark);
        _provider?.LoadFromString(Build());
    }

    public const string Gradient = "linear-gradient(135deg, #FF566B 0%, #E82230 55%, #6B0A12 100%)";
    public const string MonoFont = "\"Cascadia Mono\", \"JetBrains Mono\", \"DejaVu Sans Mono\", \"Noto Sans Mono\", \"Liberation Mono\", monospace";

    public static string Build()
    {
        string bg = Palette.Bg.Css, panel = Palette.Panel.Css, card = Palette.Card.Css, cardHi = Palette.CardHi.Css,
            text = Palette.Text.Css, dim = Palette.Dim.Css, faint = Palette.Faint.Css, stroke = Palette.Stroke.Css,
            inset = Palette.Inset.Css, red = Palette.Red.Css, redBright = Palette.RedBright.Css, redTint = Palette.RedTint.Css,
            redPill = Palette.RedPill.Css, redTintStroke = Palette.RedTintStroke.Css,
            hover = (ThemeService.IsLight ? Rgba.Hex("#1A0F11", 0.06) : Rgba.Hex("#FFFFFF", 0.06)).Css,
            ghostHover = Palette.Red.WithAlpha(ThemeService.IsLight ? 0.16 : 0.22).Css;

        return $$"""
        window.rs-window { background-color: {{bg}}; color: {{text}}; }
        window.rs-window .rs-root { background-color: {{bg}}; color: {{text}}; }
        .rs-panel { background-color: {{panel}}; }
        .rs-divider { background-color: {{stroke}}; min-width: 1px; min-height: 1px; }
        .rs-detail { background-color: {{panel}}; border-left: 1px solid {{stroke}}; }

        headerbar.rs-headerbar { background: none; background-color: transparent; box-shadow: none; border: none; color: {{text}}; min-height: 40px; }
        headerbar.rs-headerbar.rs-panel { background-color: {{panel}}; }
        headerbar.rs-headerbar windowcontrols button { color: {{text}}; }
        .rs-wintitle { font-size: 12px; color: {{text}}; }

        scrolledwindow, viewport { background: none; background-color: transparent; }

        .rs-gradient { background-image: {{Gradient}}; color: #FFFFFF; }
        .rs-logo { border-radius: 9px; }
        .rs-logo-small { border-radius: 4px; }
        .rs-iconbox42 { border-radius: 12px; }
        .rs-iconbox30 { border-radius: 9px; }
        .rs-iconbox58 { border-radius: 16px; }

        .rs-app-title { font-size: 20px; font-weight: 700; color: {{text}}; }
        .rs-app-subtitle { font-size: 11px; color: {{dim}}; }
        .rs-page-title { font-size: 24px; font-weight: 700; color: {{text}}; }
        .rs-text { color: {{text}}; }
        .rs-dim { color: {{dim}}; }
        .rs-faint { color: {{faint}}; }
        .rs-redtext { color: {{redBright}}; }
        .rs-mono { font-family: {{MonoFont}}; }
        .rs-bold { font-weight: 700; }
        .rs-semibold { font-weight: 600; }
        .fs10 { font-size: 10px; } .fs11 { font-size: 11px; } .fs12 { font-size: 12px; } .fs13 { font-size: 13px; }
        .fs14 { font-size: 14px; } .fs20 { font-size: 20px; } .fs24 { font-size: 24px; }

        button.rs-nav { background: none; background-color: transparent; border: 1px solid {{stroke}}; border-radius: 9px; padding: 8px;
                        color: {{text}}; box-shadow: none; min-height: 0; min-width: 0; font-size: 12px; font-weight: 600; }
        button.rs-nav:hover { background-color: {{hover}}; }
        button.rs-nav.rs-active { background-image: {{Gradient}}; color: #FFFFFF; border-color: transparent; }

        button.rs-red-button { background-image: {{Gradient}}; background-color: transparent; color: #FFFFFF; border: none; border-radius: 10px;
                               padding: 9px 14px; font-weight: 600; font-size: 14px; box-shadow: none; min-height: 0; }
        button.rs-red-button:hover { filter: brightness(1.08); }
        button.rs-red-button:active { filter: brightness(0.9); }
        button.rs-red-button:disabled { opacity: 0.6; }

        button.rs-ghost, menubutton.rs-ghost > button { background: none; background-color: {{redTint}}; color: {{redBright}}; border: none; border-radius: 10px;
                          padding: 8px 12px; font-weight: 600; box-shadow: none; min-height: 0; min-width: 0; }
        button.rs-ghost:hover, menubutton.rs-ghost > button:hover { background-color: {{ghostHover}}; }
        button.rs-ghost.rs-small { padding: 5px 8px; }
        button.rs-ghost:disabled { opacity: 0.5; }

        button.rs-close { background: none; background-color: {{card}}; border: none; border-radius: 20px; padding: 8px; min-width: 0; min-height: 0; box-shadow: none; }
        button.rs-close:hover { background-color: {{cardHi}}; }

        .rs-card { background-color: {{card}}; border: 1px solid {{stroke}}; border-radius: 14px; padding: 14px; }
        .rs-card.rs-stat { padding: 8px; }
        .rs-section { color: {{redBright}}; font-size: 11px; font-weight: 700; letter-spacing: 0.9px; }
        .rs-stat-value { font-size: 20px; font-weight: 700; color: {{redBright}}; }
        .rs-stat-label { font-size: 10px; color: {{dim}}; }

        .rs-warning { background-color: {{redTint}}; border: 1px solid {{redTintStroke}}; border-radius: 12px; padding: 12px; }

        progressbar.rs-progress > trough { background-color: {{stroke}}; min-height: 3px; border-radius: 2px; border: none; box-shadow: none; }
        progressbar.rs-progress > trough > progress { background-color: {{red}}; background-image: none; min-height: 3px; border-radius: 2px; border: none; }

        entry.rs-entry { background-color: {{inset}}; color: {{text}}; border: 1px solid {{stroke}}; border-radius: 6px; min-height: 34px;
                         box-shadow: none; outline: none; padding-left: 10px; padding-right: 10px; font-size: 14px; }
        entry.rs-entry.rs-search { background-color: {{card}}; }
        entry.rs-entry:focus-within { border-color: {{red}}; box-shadow: inset 0 -2px {{red}}; outline: none; }
        entry.rs-entry > text > placeholder { color: {{dim}}; }

        .rs-segment { background-color: {{inset}}; border: 1px solid {{stroke}}; border-radius: 12px; padding: 4px; }
        button.rs-seg { background: none; background-color: transparent; border: none; border-radius: 9px; padding: 7px 8px; color: {{dim}};
                        font-size: 12px; font-weight: 600; box-shadow: none; min-height: 0; min-width: 0; }
        button.rs-seg:hover { background-color: {{hover}}; }
        button.rs-seg.rs-active { background-image: {{Gradient}}; color: #FFFFFF; }
        .rs-langcode { font-size: 10px; font-weight: 700; opacity: 0.75; }
        button.rs-nav.rs-nav-icon { padding: 8px 0; }

        flowbox.rs-tiles { background: none; }
        flowbox.rs-tiles > flowboxchild { padding: 0; margin: 0; background: none; border-radius: 16px; outline: none; }
        flowbox.rs-tiles > flowboxchild:selected { background: none; }
        flowbox.rs-tiles > flowboxchild:focus-visible > .rs-tile { outline: 2px solid {{red}}; outline-offset: -2px; }
        .rs-tile { background-color: {{card}}; border: 1px solid {{stroke}}; border-radius: 16px; padding: 14px; }
        flowbox.rs-tiles > flowboxchild:hover > .rs-tile { background-color: {{cardHi}}; }
        flowbox.rs-tiles > flowboxchild:selected > .rs-tile { border-color: {{red}}; background-color: {{cardHi}}; }

        .rs-row { background-color: {{card}}; border: 1px solid {{stroke}}; border-radius: 11px; padding: 12px; }
        .rs-scanrow { background-color: {{card}}; border: 1px solid {{stroke}}; border-radius: 12px; padding: 12px; }

        .rs-pill { background-color: {{redPill}}; color: {{redBright}}; border-radius: 10px; padding: 3px 7px; font-size: 10px; font-weight: 600; }
        .rs-gw-pill { border-radius: 8px; padding: 3px 7px; font-size: 10px; font-weight: 600; color: #FFFFFF; }
        .rs-port-badge { border-radius: 6px; min-width: 52px; min-height: 22px; }
        .rs-port-badge > label { font-size: 12px; font-weight: 700; color: #FFFFFF; font-family: {{MonoFont}}; }

        .rs-toast { border-radius: 20px; padding: 10px 16px; color: #FFFFFF; font-weight: 600; font-size: 12.5px;
                    box-shadow: 0 4px 16px rgba(0,0,0,0.35); }

        label.rs-selectable selection { background-color: {{Palette.Red.WithAlpha(0.35).Css}}; }
        """;
    }
}
