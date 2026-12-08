using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using RedScan.Core;

namespace RedScan.App;

public sealed partial class RootView : UserControl
{
    public MainViewModel VM { get; }
    private readonly DispatcherQueue _dispatcher;
    private static bool _autoscanStarted, _viewApplied;

    /// <summary>Für den XAML-Typkatalog; die App erzeugt die Ansicht mit dem gemeinsamen ViewModel.</summary>
    public RootView() : this(new MainViewModel()) { }

    /// <summary>Die Ansicht wird nach einem Sprachwechsel neu erzeugt; das ViewModel (Scan-Zustand) bleibt dasselbe.</summary>
    public RootView(MainViewModel vm)
    {
        App.Log("Oberfläche wird aufgebaut");
        VM = vm;
        _dispatcher = DispatcherQueue.GetForCurrentThread();
        InitializeComponent();
        VM.Toast += ShowToast;
        VM.PropertyChanged += OnVmChanged;
        ThemeService.Changed += VM.RaiseTheme;
        Loaded += OnLoaded;
        Loaded += (_, _) => UpdateRadar();
        // Abgelöste Ansicht (Sprachwechsel) soll keine Ereignisse mehr empfangen
        Unloaded += (_, _) =>
        {
            VM.Toast -= ShowToast;
            VM.PropertyChanged -= OnVmChanged;
            ThemeService.Changed -= VM.RaiseTheme;
        };
        App.Log("Oberfläche aufgebaut");
    }

    private void OnVmChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.IsScanning) or nameof(MainViewModel.DeviceCount))
            UpdateRadar();
    }

    private void OnThemeDark(object sender, RoutedEventArgs e) => ThemeService.Set(AppTheme.Dark);
    private void OnThemeLight(object sender, RoutedEventArgs e) => ThemeService.Set(AppTheme.Light);
    private void OnLanguageEnglish(object sender, RoutedEventArgs e) => LanguageService.Set(AppLanguage.English);
    private void OnLanguageGerman(object sender, RoutedEventArgs e) => LanguageService.Set(AppLanguage.German);

    /// <summary>Kommandozeile: --autoscan startet sofort einen Scan, --dump &lt;Pfad&gt; speichert das Ergebnis als JSON.</summary>
    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        var args = Environment.GetCommandLineArgs();
        int view = Array.IndexOf(args, "--view");
        if (view >= 0 && view + 1 < args.Length && !_viewApplied)
            VM.Page = args[view + 1] switch { "history" => AppPage.History, "settings" => AppPage.Settings, _ => AppPage.Devices };
        _viewApplied = true;
        if (!args.Contains("--autoscan") || _autoscanStarted) return;
        _autoscanStarted = true;
        int t = Array.IndexOf(args, "--target");
        if (t >= 0 && t + 1 < args.Length) VM.CustomTarget = args[t + 1];
        App.Log($"Autoscan gestartet (Ziel: {VM.NetCidr})");
        try
        {
            await VM.StartAsync();
            App.Log($"Autoscan fertig: {VM.DeviceCount} Geräte, {VM.TotalOpenPorts} offene Ports");
            int i = Array.IndexOf(args, "--dump");
            if (i >= 0 && i + 1 < args.Length)
            {
                VM.DumpJson(args[i + 1]);
                App.Log("Ergebnis gespeichert: " + args[i + 1]);
            }
        }
        catch (Exception ex) { App.Log("Autoscan-Fehler: " + ex); }
    }

    private void UpdateRadar()
    {
        if (_dispatcher.HasThreadAccess) Radar.Update(VM.IsScanning, VM.RadarBlips);
        else _dispatcher.TryEnqueue(() => Radar.Update(VM.IsScanning, VM.RadarBlips));
    }

    private void OnShowDevices(object sender, RoutedEventArgs e) => VM.Page = AppPage.Devices;
    private void OnShowHistory(object sender, RoutedEventArgs e) => VM.Page = AppPage.History;
    private void OnShowSettings(object sender, RoutedEventArgs e) => VM.Page = AppPage.Settings;
    private void OnCloseDetail(object sender, RoutedEventArgs e) => VM.SelectedDevice = null;

    private void OnSearchChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is TextBox tb) VM.SearchText = tb.Text;
    }

    private void OnDeviceSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.Count > 0 && e.AddedItems[0] is Device d) VM.Select(d);
    }

    private void OnWakeKnown(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is KnownDevice k)
            VM.WakeKnownCommand.Execute(k);
    }

    private DispatcherQueueTimer? _toastTimer;
    private void ShowToast(string text)
    {
        _dispatcher.TryEnqueue(() =>
        {
            ToastText.Text = text;
            ToastHost.Visibility = Visibility.Visible;
            _toastTimer?.Stop();
            _toastTimer = _dispatcher.CreateTimer();
            _toastTimer.Interval = TimeSpan.FromSeconds(3.5);
            _toastTimer.IsRepeating = false;
            _toastTimer.Tick += (_, _) => ToastHost.Visibility = Visibility.Collapsed;
            _toastTimer.Start();
        });
    }
}
