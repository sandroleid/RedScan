using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using RedScan.Core;
using Windows.UI;

namespace RedScan.App;

/// <summary>
/// Aktuelle Darstellung (Hell/Dunkel). Start: --theme (nur für diesen Start) oder gespeicherter Wert.
/// Wechsel wirkt sofort über RequestedTheme am Wurzelelement (ThemeResource) und das Changed-Ereignis.
/// </summary>
public static class ThemeService
{
    public static AppTheme Current { get; private set; } = AppTheme.Dark;
    public static bool IsLight => Current == AppTheme.Light;
    public static ElementTheme ElementTheme => IsLight ? ElementTheme.Light : ElementTheme.Dark;

    public static event Action? Changed;

    public static void Initialize(string[] args)
    {
        var fromArgs = ThemeSettings.FromArgs(args);
        Current = fromArgs ?? ThemeSettings.Load(ThemeSettings.DefaultPath);
        App.Log($"Darstellung: {Label(Current)}" + (fromArgs != null ? " (Kommandozeile)" : ""));
    }

    public static void Set(AppTheme theme)
    {
        if (theme == Current) return;
        Current = theme;
        try { ThemeSettings.Save(ThemeSettings.DefaultPath, theme); }
        catch (Exception ex) { App.Log("Darstellung konnte nicht gespeichert werden: " + ex.Message); }
        App.Log("Darstellung gewechselt: " + Label(theme));
        Changed?.Invoke();
    }

    private static string Label(AppTheme t) => t == AppTheme.Light ? "hell" : "dunkel";
}

/// <summary>
/// Sprache der Oberfläche – die zuletzt getroffene Wahl gewinnt (siehe <see cref="LanguageSettings.Resolve"/>):
/// --lang (nur für diesen Start), sonst nach einer neuen Installation/einem Update die im Installer gewählte Sprache
/// (HKLM\Software\RedScan: „Language“ und „InstallId“), sonst die in der App gewählte, sonst Englisch.
/// Ein Wechsel wird gespeichert und über <see cref="L.Changed"/> gemeldet (MainWindow baut die Ansicht neu auf).
/// </summary>
public static class LanguageService
{
    public static void Initialize(string[] args)
    {
        var path = ThemeSettings.DefaultPath;
        var fromArgs = LanguageSettings.FromArgs(args);
        AppLanguage? saved = null, installer = null;
        string? installId = null, applied = null;
        if (fromArgs == null)
        {
            saved = LanguageSettings.LoadSaved(path);
            applied = LanguageSettings.LoadAppliedInstall(path);
            (installer, installId) = InstallerLanguage();
        }
        var (language, source, applyInstall) = LanguageSettings.Resolve(fromArgs, saved, installer, installId, applied);
        if (applyInstall)
        {
            try { LanguageSettings.ApplyInstaller(path, language, installId!); }
            catch (Exception ex) { App.Log("Installer-Sprache konnte nicht gespeichert werden: " + ex.Message); }
        }
        L.Set(language);
        // Format „Sprache: en“ bzw. „Sprache: de (Kommandozeile|Installer)“ – der Starttest prüft diese Zeilen
        App.Log($"Sprache: {LanguageSettings.ToKey(L.Current)}" + (source is "Kommandozeile" or "Installer" ? $" ({source})" : ""));
    }

    /// <summary>Vom Installer geschriebene Sprache (en/de) und Kennung der Installation; null ohne Installation (z. B. ZIP).</summary>
    private static (AppLanguage?, string?) InstallerLanguage()
    {
        try
        {
            using var hklm = Microsoft.Win32.RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine, Microsoft.Win32.RegistryView.Registry64);
            using var key = hklm.OpenSubKey(@"Software\RedScan");
            return (LanguageSettings.Parse(key?.GetValue("Language") as string), key?.GetValue("InstallId") as string);
        }
        catch (Exception ex)
        {
            App.Log("Installer-Sprache nicht lesbar: " + ex.Message);
            return (null, null);
        }
    }

    public static void Set(AppLanguage language)
    {
        if (language == L.Current) return;
        try { LanguageSettings.Save(ThemeSettings.DefaultPath, language); }
        catch (Exception ex) { App.Log("Sprache konnte nicht gespeichert werden: " + ex.Message); }
        App.Log("Sprache gewechselt: " + LanguageSettings.ToKey(language));
        L.Set(language);
    }
}

/// <summary>Farb-Tokens für Code (Titelleiste, x:Bind-Funktionen). XAML nutzt die ThemeResources aus App.xaml.</summary>
public static class Palette
{
    public static readonly Color White = Color.FromArgb(255, 255, 255, 255);
    private static readonly Color LightText = Color.FromArgb(255, 0x1A, 0x0F, 0x11);

    public static Color Text(bool light) => light ? LightText : White;
    public static Color Dim(bool light) => light ? Color.FromArgb(0x9E, 0x1A, 0x0F, 0x11) : Color.FromArgb(0x8C, 255, 255, 255);

    // x:Bind-Funktionen für Segment-Buttons (Text auf rotem Verlauf bleibt immer weiß)

    /// <summary>Tabs „Geräte | Verlauf“: aktiv weiß, sonst Primärtext (Dunkel unverändert weiß).</summary>
    public static Brush NavForeground(bool active, bool light) => new SolidColorBrush(active ? White : Text(light));

    /// <summary>Umschalter „Dunkel | Hell“: aktiv weiß, sonst Dim.</summary>
    public static Brush SegmentForeground(bool active, bool light) => new SolidColorBrush(active ? White : Dim(light));
}
