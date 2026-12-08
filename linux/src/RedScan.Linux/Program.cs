using RedScan.Core;

namespace RedScan.Linux;

public static class Program
{
    public const string AppId = "io.github.sandroleid.RedScan";
    public static string WindowTitle => Tx.WindowTitle;

    public static string[] Args { get; private set; } = Array.Empty<string>();

    public static int Main(string[] args)
    {
        Args = args;
        Log.Trim();
        Log.Write("App-Start " + typeof(Program).Assembly.GetName().Version);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Write("FEHLER: Unbehandelte Ausnahme: " + e.ExceptionObject);
        TaskScheduler.UnobservedTaskException += (_, e) => { Log.Write("Unbeobachtete Task-Ausnahme: " + e.Exception); e.SetObserved(); };

        if (args.Contains("--version"))
        {
            Console.WriteLine("RedScan " + typeof(Program).Assembly.GetName().Version?.ToString(3));
            return 0;
        }

        Adw.Module.Initialize();

        ThemeService.Initialize(args);
        LanguageService.Initialize(args);

        // NonUnique: mehrere Fenster/Starts erlaubt (wie unter Windows), kein D-Bus nötig
        var app = Adw.Application.New(AppId, Gio.ApplicationFlags.NonUnique);
        MainWindow? window = null;
        app.OnStartup += (_, _) =>
        {
            Gtk.Window.SetDefaultIconName(AppId);
            Styles.Install();
            Log.Write("Darstellung: " + (ThemeService.IsLight ? "hell" : "dunkel") + ", Sprache: " + LanguageSettings.ToKey(L.Current));
        };
        app.OnActivate += (_, _) =>
        {
            try
            {
                window ??= new MainWindow(app);
                window.Present();
                Log.Write("Fenster angezeigt");
            }
            catch (Exception ex)
            {
                Log.Write("FEHLER: Hauptfenster konnte nicht erstellt werden: " + ex);
                throw;
            }
        };

        // Eigene Optionen (--autoscan, --theme …) werden selbst ausgewertet → GApplication keine Argumente geben
        return app.RunWithSynchronizationContext(null);
    }
}

/// <summary>Protokoll in ~/.local/share/RedScan/startup.log (wie %LOCALAPPDATA%\RedScan\startup.log unter Windows).</summary>
public static class Log
{
    public static string Path { get; } = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create), "RedScan", "startup.log");

    private static readonly object Lock = new();

    public static void Trim()
    {
        try { if (File.Exists(Path) && new FileInfo(Path).Length > 1_000_000) File.Delete(Path); } catch { }
    }

    public static void Write(string message)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}  {message}";
        lock (Lock)
        {
            try
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
                File.AppendAllText(Path, line + Environment.NewLine);
            }
            catch { }
        }
        if (Program.Args.Contains("--verbose")) Console.Error.WriteLine(line);
    }
}

/// <summary>Sprache der Oberfläche: --lang (nur für diesen Start) oder gespeicherter Wert, sonst Englisch.</summary>
public static class LanguageService
{
    public static void Initialize(string[] args)
    {
        var fromArgs = LanguageSettings.FromArgs(args);
        L.Set(fromArgs ?? LanguageSettings.Load(ThemeSettings.DefaultPath));
        Log.Write($"Sprache: {LanguageSettings.ToKey(L.Current)}" + (fromArgs != null ? " (Kommandozeile)" : ""));
    }

    /// <summary>Speichert die Wahl und meldet sie über <see cref="L.Changed"/> (MainWindow baut die Oberfläche neu auf).</summary>
    public static void Set(AppLanguage language)
    {
        if (language == L.Current) return;
        try { LanguageSettings.Save(ThemeSettings.DefaultPath, language); }
        catch (Exception ex) { Log.Write("Sprache konnte nicht gespeichert werden: " + ex.Message); }
        Log.Write("Sprache gewechselt: " + LanguageSettings.ToKey(language));
        L.Set(language);
    }
}

/// <summary>Aktuelle Darstellung (Hell/Dunkel): --theme (nur für diesen Start) oder gespeicherter Wert.</summary>
public static class ThemeService
{
    public static AppTheme Current { get; private set; } = AppTheme.Dark;
    public static bool IsLight => Current == AppTheme.Light;
    public static event Action? Changed;

    public static void Initialize(string[] args)
    {
        var fromArgs = ThemeSettings.FromArgs(args);
        Current = fromArgs ?? ThemeSettings.Load(ThemeSettings.DefaultPath);
    }

    public static void Set(AppTheme theme)
    {
        if (theme == Current) return;
        Current = theme;
        try { ThemeSettings.Save(ThemeSettings.DefaultPath, theme); }
        catch (Exception ex) { Log.Write("Darstellung konnte nicht gespeichert werden: " + ex.Message); }
        Log.Write("Darstellung gewechselt: " + (IsLight ? "hell" : "dunkel"));
        Changed?.Invoke();
    }
}
