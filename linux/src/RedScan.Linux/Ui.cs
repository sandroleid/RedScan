namespace RedScan.Linux;

/// <summary>Kleine Bausteine für den Aufbau der Oberfläche im Code.</summary>
public static class Ui
{
    public static Gtk.Box VBox(int spacing = 0, params string[] css)
    {
        var b = Gtk.Box.New(Gtk.Orientation.Vertical, spacing);
        foreach (var c in css) b.AddCssClass(c);
        return b;
    }

    public static Gtk.Box HBox(int spacing = 0, params string[] css)
    {
        var b = Gtk.Box.New(Gtk.Orientation.Horizontal, spacing);
        foreach (var c in css) b.AddCssClass(c);
        return b;
    }

    public static Gtk.Label Label(string? text, params string[] css)
    {
        var l = Gtk.Label.New(text ?? "");
        l.SetXalign(0);
        l.SetYalign(0.5f);
        foreach (var c in css) l.AddCssClass(c);
        return l;
    }

    /// <summary>Einzeilig mit „…“ – ohne die Breite der Elternkarte zu vergrößern.</summary>
    public static Gtk.Label Ellipsized(string? text, params string[] css)
    {
        var l = Label(text, css);
        l.SetEllipsize(Pango.EllipsizeMode.End);
        l.SetMaxWidthChars(1);
        l.SetHexpand(true);
        l.SetSingleLineMode(true);
        return l;
    }

    public static Gtk.Label Wrapped(string? text, params string[] css)
    {
        var l = Label(text, css);
        l.SetWrap(true);
        l.SetWrapMode(Pango.WrapMode.WordChar);
        l.SetMaxWidthChars(1);
        l.SetHexpand(true);
        return l;
    }

    public static T Selectable<T>(T l) where T : Gtk.Label
    {
        l.SetSelectable(true);
        l.AddCssClass("rs-selectable");
        return l;
    }

    public static Gtk.Button Button(Gtk.Widget child, params string[] css)
    {
        var b = Gtk.Button.New();
        b.SetChild(child);
        b.SetFocusOnClick(false);
        foreach (var c in css) b.AddCssClass(c);
        return b;
    }

    /// <summary>Quadratische Fläche im roten Verlauf mit weißem Symbol (Gerätetyp, Logo).</summary>
    public static (Gtk.Box Box, Gtk.Image Icon) IconBox(string icon, int box, int iconSize, string css)
    {
        var b = Gtk.Box.New(Gtk.Orientation.Vertical, 0);
        b.AddCssClass("rs-gradient");
        b.AddCssClass(css);
        b.SetSizeRequest(box, box);
        b.SetHalign(Gtk.Align.Start);
        b.SetValign(Gtk.Align.Start);
        b.SetHexpand(false);
        b.SetVexpand(false);
        // Symbol mittig, ohne dass sich die Fläche ausdehnt (hexpand/vexpand würde an die Eltern weitergegeben)
        var img = Icons.Make(icon, iconSize, IconColor.White);
        img.SetHalign(Gtk.Align.Center);
        img.SetValign(Gtk.Align.Center);
        int pad = (box - iconSize) / 2;
        img.SetMarginTop(pad);
        img.SetMarginBottom(box - iconSize - pad);
        b.Append(img);
        return (b, img);
    }

    public static Gtk.Box Pill(Gtk.Label label, params string[] css)
    {
        var b = HBox(0, css);
        b.SetValign(Gtk.Align.Center);
        b.Append(label);
        return b;
    }

    public static void Clear(Gtk.Box box)
    {
        while (box.GetFirstChild() is { } c) box.Remove(c);
    }

    public static void Margins(Gtk.Widget w, int top, int right, int bottom, int left)
    {
        w.SetMarginTop(top);
        w.SetMarginEnd(right);
        w.SetMarginBottom(bottom);
        w.SetMarginStart(left);
    }
}
