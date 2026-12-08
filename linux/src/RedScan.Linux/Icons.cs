using RedScan.Core;

namespace RedScan.Linux;

/// <summary>Farbrolle eines Symbols – wird beim Wechsel der Darstellung neu aufgelöst.</summary>
public enum IconColor { White, Text, Dim, RedBright }

/// <summary>
/// Eigene Linien-Symbole (24×24, wie die Fluent-Symbole der Windows-Version), unabhängig vom Icon-Theme
/// der Distribution. Sie werden als SVG mit fester Farbe in ~/.cache/RedScan/icons abgelegt und per GtkImage geladen.
/// </summary>
public static class Icons
{
    private static readonly Dictionary<string, string> Shapes = new()
    {
        ["router"] = "<circle cx='12' cy='9' r='2'/><path d='M8.5 5.5C6.5 7.5 6.5 10.5 8.5 12.5M15.5 5.5c2 2 2 5 0 7M5.5 2.5C2 6 2 12 5.5 15.5M18.5 2.5c3.5 3.5 3.5 9.5 0 13M12 11l-3.2 10.5M12 11l3.2 10.5M10 17.5h4'/>",
        ["thispc"] = "<rect x='2' y='4' width='13' height='10' rx='2'/><path d='M5.5 19h6M8.5 14v5'/><rect x='17' y='8' width='5' height='12' rx='1.5'/>",
        ["computer"] = "<rect x='2' y='3' width='20' height='14' rx='2'/><path d='M8 21h8M12 17v4'/>",
        ["laptop"] = "<rect x='4' y='4' width='16' height='11' rx='2'/><path d='M2 19h20'/>",
        ["phone"] = "<rect x='6' y='2' width='12' height='20' rx='2.5'/><path d='M11 18h2'/>",
        ["tablet"] = "<rect x='4' y='2' width='16' height='20' rx='2.5'/><path d='M11 18h2'/>",
        ["tv"] = "<rect x='2' y='6' width='20' height='13' rx='2'/><path d='M8 2l4 4 4-4M7 22h10'/>",
        ["speaker"] = "<rect x='5' y='2' width='14' height='20' rx='2.5'/><circle cx='12' cy='14' r='4'/><path d='M12 6h.01'/>",
        ["printer"] = "<path d='M6 9V3h12v6M6 17H4a2 2 0 0 1-2-2v-4a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v4a2 2 0 0 1-2 2h-2'/><rect x='6' y='14' width='12' height='8'/>",
        ["nas"] = "<rect x='3' y='3' width='18' height='8' rx='2'/><rect x='3' y='13' width='18' height='8' rx='2'/><path d='M7 7h.01M7 17h.01'/>",
        ["camera"] = "<path d='M3 8a2 2 0 0 1 2-2h2.5L9 4h6l1.5 2H19a2 2 0 0 1 2 2v10a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z'/><circle cx='12' cy='13' r='3.5'/>",
        ["iot"] = "<path d='M9 18h6M10 22h4M12 2a7 7 0 0 0-4 12.7c.6.5 1 1.3 1 2.1V18h6v-1.2c0-.8.4-1.6 1-2.1A7 7 0 0 0 12 2z'/>",
        ["console"] = "<rect x='2' y='6' width='20' height='12' rx='6'/><path d='M6 12h4M8 10v4M15 11h.01M18 13h.01'/>",
        ["server"] = "<rect x='3' y='2' width='18' height='6' rx='1.5'/><rect x='3' y='9' width='18' height='6' rx='1.5'/><rect x='3' y='16' width='18' height='6' rx='1.5'/><path d='M7 5h.01M7 12h.01M7 19h.01'/>",
        ["watch"] = "<rect x='6' y='6' width='12' height='12' rx='3'/><path d='M9 6l1-4h4l1 4M9 18l1 4h4l1-4M12 10v2l1.5 1'/>",
        ["unknown"] = "<circle cx='12' cy='12' r='10'/><path d='M9.1 9a3 3 0 0 1 5.8 1c0 2-3 3-3 3M12 17h.01'/>",

        ["grid"] = "<rect x='3' y='3' width='7' height='7' rx='1'/><rect x='14' y='3' width='7' height='7' rx='1'/><rect x='3' y='14' width='7' height='7' rx='1'/><rect x='14' y='14' width='7' height='7' rx='1'/>",
        ["history"] = "<path d='M3 12a9 9 0 1 0 3-6.7L3 8M3 3v5h5M12 7v5l4 2'/>",
        ["search"] = "<circle cx='11' cy='11' r='7'/><path d='M21 21l-4.3-4.3'/>",
        ["power"] = "<path d='M12 2v10M18.4 6.6a9 9 0 1 1-12.8 0'/>",
        ["export"] = "<path d='M12 15V3M7 8l5-5 5 5M5 13v6a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2v-6'/>",
        ["trash"] = "<path d='M3 6h18M8 6V4a1 1 0 0 1 1-1h6a1 1 0 0 1 1 1v2M19 6l-1 14a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2L5 6M10 11v6M14 11v6'/>",
        ["close"] = "<path d='M18 6L6 18M6 6l12 12'/>",
        ["moon"] = "<path d='M12 3a6 6 0 0 0 9 9 9 9 0 1 1-9-9z'/>",
        ["gear"] = "<path d='M12.22 2h-.44a2 2 0 0 0-2 2v.18a2 2 0 0 1-1 1.73l-.43.25a2 2 0 0 1-2 0l-.15-.08a2 2 0 0 0-2.73.73l-.22.38a2 2 0 0 0 .73 2.73l.15.1a2 2 0 0 1 1 1.72v.51a2 2 0 0 1-1 1.74l-.15.09a2 2 0 0 0-.73 2.73l.22.38a2 2 0 0 0 2.73.73l.15-.08a2 2 0 0 1 2 0l.43.25a2 2 0 0 1 1 1.73V20a2 2 0 0 0 2 2h.44a2 2 0 0 0 2-2v-.18a2 2 0 0 1 1-1.73l.43-.25a2 2 0 0 1 2 0l.15.08a2 2 0 0 0 2.73-.73l.22-.39a2 2 0 0 0-.73-2.73l-.15-.08a2 2 0 0 1-1-1.74v-.5a2 2 0 0 1 1-1.74l.15-.09a2 2 0 0 0 .73-2.73l-.22-.38a2 2 0 0 0-2.73-.73l-.15.08a2 2 0 0 1-2 0l-.43-.25a2 2 0 0 1-1-1.73V4a2 2 0 0 0-2-2z'/><circle cx='12' cy='12' r='3'/>",
        ["sun"] = "<circle cx='12' cy='12' r='4'/><path d='M12 2v2M12 20v2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M2 12h2M20 12h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4'/>",
    };

    public static string ForKind(DeviceKind k) => k switch
    {
        DeviceKind.ThisPc => "thispc",
        DeviceKind.Router => "router",
        DeviceKind.Computer => "computer",
        DeviceKind.Laptop => "laptop",
        DeviceKind.Phone => "phone",
        DeviceKind.Tablet => "tablet",
        DeviceKind.Tv => "tv",
        DeviceKind.Speaker => "speaker",
        DeviceKind.Printer => "printer",
        DeviceKind.Nas => "nas",
        DeviceKind.Camera => "camera",
        DeviceKind.Iot => "iot",
        DeviceKind.Console => "console",
        DeviceKind.Server => "server",
        DeviceKind.Watch => "watch",
        _ => "unknown",
    };

    private sealed class Entry
    {
        public required string Name;
        public required int Size;
        public required IconColor Color;
    }

    // Metadaten je Bild (ohne die Bilder am Leben zu halten) + Liste für das Umfärben beim Theme-Wechsel
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Gtk.Image, Entry> Meta = new();
    private static readonly List<WeakReference<Gtk.Image>> Live = new();

    private static readonly string CacheDir = Path.Combine(
        Environment.GetEnvironmentVariable("XDG_CACHE_HOME") is { Length: > 0 } x ? x
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache"),
        "RedScan", "icons", "v1");

    static Icons() => ThemeService.Changed += Retheme;

    public static Gtk.Image Make(string name, int size, IconColor color)
    {
        var img = Gtk.Image.NewFromFile(PathFor(name, size, Resolve(color)));
        img.SetPixelSize(size);
        img.SetSizeRequest(size, size);
        img.SetCanTarget(false);
        Meta.AddOrUpdate(img, new Entry { Name = name, Size = size, Color = color });
        if (color != IconColor.White)
        {
            if (Live.Count > 256) Live.RemoveAll(w => !w.TryGetTarget(out _));
            Live.Add(new WeakReference<Gtk.Image>(img));
        }
        return img;
    }

    /// <summary>Symbol oder Farbe eines bestehenden Bildes ändern.</summary>
    public static void Set(Gtk.Image img, string? name = null, IconColor? color = null)
    {
        if (!Meta.TryGetValue(img, out var e)) return;
        if ((name == null || name == e.Name) && (color == null || color == e.Color)) return;
        if (name != null) e.Name = name;
        if (color != null)
        {
            if (e.Color == IconColor.White && color != IconColor.White) Live.Add(new WeakReference<Gtk.Image>(img));
            e.Color = color.Value;
        }
        img.SetFromFile(PathFor(e.Name, e.Size, Resolve(e.Color)));
        img.SetPixelSize(e.Size);
    }

    private static void Retheme()
    {
        Live.RemoveAll(w => !w.TryGetTarget(out _));
        foreach (var w in Live)
        {
            if (!w.TryGetTarget(out var img) || !Meta.TryGetValue(img, out var e)) continue;
            if (e.Color is IconColor.White) continue; // auf rotem Verlauf immer weiß
            img.SetFromFile(PathFor(e.Name, e.Size, Resolve(e.Color)));
            img.SetPixelSize(e.Size);
        }
    }

    private static Rgba Resolve(IconColor c) => c switch
    {
        IconColor.White => Palette.White,
        IconColor.Text => Palette.Text,
        IconColor.Dim => Palette.Dim,
        _ => Palette.RedBright,
    };

    private static string PathFor(string name, int size, Rgba color)
    {
        if (!Shapes.TryGetValue(name, out var shape)) shape = Shapes["unknown"];
        // doppelte Auflösung → scharf auch bei HiDPI-Skalierung
        int px = size * 2;
        var file = Path.Combine(CacheDir, $"{name}-{size}-{color.Key}.svg");
        if (File.Exists(file)) return file;
        double stroke = size <= 14 ? 2.2 : 2.0;
        var svg = $"<svg xmlns='http://www.w3.org/2000/svg' width='{px}' height='{px}' viewBox='0 0 24 24' fill='none' " +
                  $"stroke='#{color.R:X2}{color.G:X2}{color.B:X2}' stroke-opacity='{color.A.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)}' " +
                  $"stroke-width='{stroke.ToString(System.Globalization.CultureInfo.InvariantCulture)}' stroke-linecap='round' stroke-linejoin='round'>{shape}</svg>";
        try
        {
            Directory.CreateDirectory(CacheDir);
            var tmp = file + "." + Environment.ProcessId + ".tmp";
            File.WriteAllText(tmp, svg);
            File.Move(tmp, file, overwrite: true);
        }
        catch (Exception ex) { Log.Write("Symbol konnte nicht gespeichert werden: " + ex.Message); }
        return file;
    }
}
