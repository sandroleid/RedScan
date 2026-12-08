namespace RedScan.Core;

/// <summary>Darstellung der App.</summary>
public enum AppTheme { Dark, Light }

/// <summary>
/// Liest und speichert die gewählte Darstellung in <c>%LOCALAPPDATA%\RedScan\settings.json</c>
/// (z. B. <c>{ "theme": "dark" }</c>). Fehlende oder ungültige Datei → Dunkel.
/// </summary>
public static class ThemeSettings
{
    public static string DefaultPath { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create), "RedScan", "settings.json");

    public static string ToKey(AppTheme theme) => theme == AppTheme.Light ? "light" : "dark";

    /// <summary>"light"/"dark" (Groß-/Kleinschreibung egal) → Theme, sonst null.</summary>
    public static AppTheme? Parse(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "light" => AppTheme.Light,
        "dark" => AppTheme.Dark,
        _ => null,
    };

    /// <summary>Kommandozeile <c>--theme light|dark</c>; null, wenn nicht (gültig) angegeben.</summary>
    public static AppTheme? FromArgs(IReadOnlyList<string> args)
    {
        for (int i = 0; i < args.Count - 1; i++)
            if (string.Equals(args[i], "--theme", StringComparison.OrdinalIgnoreCase))
                return Parse(args[i + 1]);
        return null;
    }

    public static AppTheme Load(string path) => Parse(SettingsFile.Read(path, "theme")) ?? AppTheme.Dark;

    /// <summary>Speichert das Theme; andere Einträge in settings.json bleiben erhalten.</summary>
    public static void Save(string path, AppTheme theme) => SettingsFile.Write(path, "theme", ToKey(theme));
}
