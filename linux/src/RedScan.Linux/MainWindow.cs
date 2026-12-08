using RedScan.Core;

namespace RedScan.Linux;

/// <summary>Seite im Hauptbereich (Tabs in der Seitenleiste).</summary>
public enum Page { Devices, History, Settings }

/// <summary>Hauptfenster: Seitenleiste | Geräte/Verlauf/Einstellungen | Detailbereich – Aufbau wie RootView.xaml (Windows).</summary>
public sealed class MainWindow
{
    private readonly Adw.Application _app;
    private readonly Adw.ApplicationWindow _win;
    private readonly AppModel _m = new();

    // Seitenleiste
    private Gtk.Button _navDevices = null!, _navHistory = null!, _navSettings = null!;
    private Gtk.Image _navDevicesIcon = null!, _navHistoryIcon = null!, _navSettingsIcon = null!;
    private RadarView _radar = null!;
    private Gtk.Button _scanButton = null!;
    private Gtk.Label _scanButtonLabel = null!;
    private Gtk.ProgressBar _progress = null!;
    private Gtk.Label _phase = null!;
    private Gtk.Box _arpWarning = null!;
    private Gtk.Entry _target = null!;
    private Gtk.Box _ssidRow = null!;
    private Gtk.Label _netSsid = null!, _netIf = null!, _netIp = null!, _netMac = null!, _netCidr = null!, _netGw = null!, _netDns = null!, _netHosts = null!, _netNote = null!;
    private Gtk.Label _statDevices = null!, _statPorts = null!, _statServices = null!;
    // Einstellungen
    private Gtk.Button _segDark = null!, _segLight = null!, _segEnglish = null!, _segGerman = null!;
    private Gtk.Image _segDarkIcon = null!, _segLightIcon = null!;

    // Hauptbereich
    private Gtk.Label _pageTitle = null!, _subtitle = null!;
    private Gtk.Entry _search = null!;
    private Gtk.MenuButton _export = null!;
    private Gtk.Stack _stack = null!;
    private Gtk.FlowBox _tiles = null!;
    private Gtk.Box _knownList = null!, _scanList = null!;
    private Gtk.Label _historyEmpty = null!;

    // Detail
    private Gtk.Box _detail = null!;
    private Gtk.Box _detailContent = null!;
    private Gtk.Button? _deepButton;

    // Toast
    private Gtk.Box _toast = null!;
    private Gtk.Label _toastText = null!;
    private int _toastSeq;

    private readonly Gtk.Overlay _overlay;
    private Page _page = Page.Devices;
    private Device? _selected;
    private string _detailState = "";
    private bool _deepRunning;
    private int _refreshLoop;
    private int _targetSeq;

    private readonly List<Device> _shown = new();
    private readonly Dictionary<Device, DeviceCard> _cards = new(ReferenceEqualityComparer.Instance);

    public MainWindow(Adw.Application app)
    {
        _app = app;
        Log.Write("Oberfläche wird aufgebaut");
        _win = Adw.ApplicationWindow.New(app);
        _win.SetTitle(Program.WindowTitle);
        _win.SetDefaultSize(1400, 880);
        _win.SetSizeRequest(1000, 600);
        _win.SetIconName(Program.AppId);
        _win.AddCssClass("rs-window");

        _overlay = Gtk.Overlay.New();
        _overlay.SetChild(BuildRoot());
        _overlay.AddOverlay(BuildToast());
        _win.SetContent(_overlay);

        InstallActions();
        ThemeService.Changed += OnThemeChanged;
        L.Changed += OnLanguageChanged;

        RefreshNetwork();
        RefreshHistory();
        Refresh();
        Log.Write("Oberfläche aufgebaut");

        _ = AutoscanAsync();
    }

    public void Present() => _win.Present();

    // ───────────────────────── Aufbau ─────────────────────────

    private Gtk.Widget BuildRoot()
    {
        var root = Ui.HBox(0, "rs-root");
        root.Append(BuildSidebar());
        var div = Ui.VBox(0, "rs-divider");
        div.SetSizeRequest(1, -1);
        root.Append(div);

        var right = Ui.VBox(0);
        right.SetHexpand(true);
        var header = Adw.HeaderBar.New();
        header.AddCssClass("rs-headerbar");
        header.SetShowStartTitleButtons(false);
        header.SetTitleWidget(Gtk.Label.New(""));
        right.Append(header);

        var body = Ui.HBox(0);
        body.SetVexpand(true);
        body.Append(BuildMain());
        body.Append(BuildDetail());
        right.Append(body);

        root.Append(right);

        UpdateNav();
        UpdateSegments();
        return root;
    }

    private Gtk.Widget BuildSidebar()
    {
        var column = Ui.VBox(0, "rs-panel");
        column.SetSizeRequest(300, -1);
        column.SetHexpand(false);

        // Titelleiste der Seitenleiste: kleines Icon + „RedScan“ (wie die eigene Titelleiste unter Windows)
        var header = Adw.HeaderBar.New();
        header.AddCssClass("rs-headerbar");
        header.AddCssClass("rs-panel");
        header.SetShowEndTitleButtons(false);
        var winTitle = Ui.HBox(8);
        var small = Ui.IconBox("router", 16, 10, "rs-logo-small").Box;
        small.SetValign(Gtk.Align.Center);
        winTitle.Append(small);
        winTitle.Append(Ui.Label("RedScan", "rs-wintitle"));
        header.PackStart(winTitle);
        header.SetTitleWidget(Gtk.Label.New(""));
        column.Append(header);

        var scroll = Gtk.ScrolledWindow.New();
        scroll.SetPolicy(Gtk.PolicyType.Never, Gtk.PolicyType.Automatic);
        scroll.SetVexpand(true);
        var s = Ui.VBox(16);
        Ui.Margins(s, 6, 18, 18, 18);
        scroll.SetChild(s);
        column.Append(scroll);

        // Kopf
        var head = Ui.HBox(10);
        head.Append(Ui.IconBox("router", 36, 18, "rs-logo").Box);
        var titles = Ui.VBox(0);
        titles.SetValign(Gtk.Align.Center);
        titles.Append(Ui.Label("RedScan", "rs-app-title"));
        titles.Append(Ui.Label(Tx.AppSubtitle, "rs-app-subtitle"));
        head.Append(titles);
        s.Append(head);

        // Navigation
        var nav = Ui.HBox(6);
        (_navDevices, _navDevicesIcon) = NavButton("grid", Tx.Devices);
        (_navHistory, _navHistoryIcon) = NavButton("history", Tx.History);
        (_navSettings, _navSettingsIcon) = NavButton("gear", null);
        _navDevices.SetHexpand(true);
        _navHistory.SetHexpand(true);
        _navSettings.SetSizeRequest(44, -1);
        _navSettings.AddCssClass("rs-nav-icon");
        _navSettings.SetTooltipText(Tx.Settings);
        _navDevices.OnClicked += (_, _) => ShowPage(Page.Devices);
        _navHistory.OnClicked += (_, _) => ShowPage(Page.History);
        _navSettings.OnClicked += (_, _) => ShowPage(Page.Settings);
        nav.Append(_navDevices);
        nav.Append(_navHistory);
        nav.Append(_navSettings);
        s.Append(nav);

        // Radar
        _radar = new RadarView(190);
        Ui.Margins(_radar.Widget, 0, 8, 0, 8);
        s.Append(_radar.Widget);

        // Scan-Steuerung
        _scanButtonLabel = Gtk.Label.New(_m.ScanButtonText);
        _scanButton = Ui.Button(_scanButtonLabel, "rs-red-button");
        _scanButton.SetActionName("app.scan-toggle");
        s.Append(_scanButton);

        var prog = Ui.VBox(6);
        _progress = Gtk.ProgressBar.New();
        _progress.AddCssClass("rs-progress");
        _phase = Ui.Wrapped(_m.Scanner.Phase, "fs11", "rs-dim");
        prog.Append(_progress);
        prog.Append(_phase);
        s.Append(prog);

        // Hinweis: ARP-Tabelle leer
        _arpWarning = Ui.VBox(6, "rs-warning");
        _arpWarning.Append(Ui.Label(Tx.AccessLimited, "rs-bold", "rs-redtext", "fs12"));
        _arpWarning.Append(Ui.Wrapped(Tx.ArpEmpty, "fs11", "rs-dim"));
        _arpWarning.SetVisible(false);
        s.Append(_arpWarning);

        // Ziel
        _target = Gtk.Entry.New();
        _target.AddCssClass("rs-entry");
        _target.SetPlaceholderText(Tx.TargetPlaceholder);
        if (_m.Scanner.CustomTarget is { Length: > 0 } custom) _target.GetBuffer().SetText(custom, -1);
        _target.OnChanged += (_, _) => _ = TargetChangedAsync();
        s.Append(_target);

        // Netzwerk-Infos
        var net = Ui.VBox(8, "rs-card");
        net.Append(Ui.Label(Tx.NetworkSection, "rs-section"));
        (_ssidRow, _netSsid) = NetRow(net, Tx.WiFi, false);
        (_, _netIf) = NetRow(net, Tx.Interface, false);
        (_, _netIp) = NetRow(net, Tx.OwnIp, true);
        (_, _netMac) = NetRow(net, Tx.Mac, true);
        (_, _netCidr) = NetRow(net, Tx.Subnet, true);
        (_, _netGw) = NetRow(net, Tx.Gateway, true);
        (_, _netDns) = NetRow(net, Tx.Dns, true);
        (_, _netHosts) = NetRow(net, Tx.Hosts, false);
        _netNote = Ui.Wrapped("", "fs10", "rs-redtext");
        net.Append(_netNote);
        s.Append(net);

        // Statistik
        var stats = Ui.HBox(8);
        stats.SetHomogeneous(true);
        stats.Append(Stat(Tx.Devices, out _statDevices));
        stats.Append(Stat(Tx.Ports, out _statPorts));
        stats.Append(Stat(Tx.Services, out _statServices));
        s.Append(stats);

        return column;
    }

    /// <summary>Tab in der Seitenleiste; ohne Text nur das Symbol (Einstellungen).</summary>
    private (Gtk.Button, Gtk.Image) NavButton(string icon, string? text)
    {
        var box = Ui.HBox(6);
        box.SetHalign(Gtk.Align.Center);
        var img = Icons.Make(icon, text is null ? 15 : 13, IconColor.Text);
        box.Append(img);
        if (text is not null) box.Append(Ui.Label(text));
        return (Ui.Button(box, "rs-nav"), img);
    }

    private static (Gtk.Button, Gtk.Image?) SegButton(string? icon, string text, string? code = null)
    {
        var box = Ui.HBox(code is null ? 6 : 7);
        box.SetHalign(Gtk.Align.Center);
        Gtk.Image? img = null;
        if (icon is not null)
        {
            img = Icons.Make(icon, 12, IconColor.Dim);
            box.Append(img);
        }
        if (code is not null)
        {
            var c = Ui.Label(code, "rs-langcode");
            c.SetValign(Gtk.Align.Center);
            box.Append(c);
        }
        box.Append(Ui.Label(text));
        return (Ui.Button(box, "rs-seg"), img);
    }

    // ───────────────────────── Einstellungen ─────────────────────────

    /// <summary>Sprache, Darstellung, Über RedScan – gleicher Aufbau wie unter Windows und macOS.</summary>
    private Gtk.Widget BuildSettings()
    {
        var scroll = Gtk.ScrolledWindow.New();
        scroll.SetPolicy(Gtk.PolicyType.Never, Gtk.PolicyType.Automatic);
        var col = Ui.VBox(14);
        col.SetSizeRequest(560, -1);
        col.SetHalign(Gtk.Align.Start);
        col.SetValign(Gtk.Align.Start);
        Ui.Margins(col, 0, 20, 20, 20);
        scroll.SetChild(col);

        // Sprache
        var lang = Ui.VBox(8, "rs-card");
        lang.Append(Ui.Label(Tx.LanguageSection, "rs-section"));
        lang.Append(Ui.Wrapped(Tx.LanguageHint, "fs11", "rs-dim"));
        var langSeg = Ui.HBox(6, "rs-segment");
        langSeg.SetHomogeneous(true);
        langSeg.SetMarginTop(4);
        (_segEnglish, _) = SegButton(null, Tx.English, "EN");
        (_segGerman, _) = SegButton(null, Tx.German, "DE");
        _segEnglish.OnClicked += (_, _) => LanguageService.Set(AppLanguage.English);
        _segGerman.OnClicked += (_, _) => LanguageService.Set(AppLanguage.German);
        langSeg.Append(_segEnglish);
        langSeg.Append(_segGerman);
        lang.Append(langSeg);
        col.Append(lang);

        // Darstellung (Hell/Dunkel)
        var theme = Ui.VBox(8, "rs-card");
        theme.Append(Ui.Label(Tx.AppearanceSection, "rs-section"));
        theme.Append(Ui.Wrapped(Tx.AppearanceHint, "fs11", "rs-dim"));
        var seg = Ui.HBox(6, "rs-segment");
        seg.SetHomogeneous(true);
        seg.SetMarginTop(4);
        Gtk.Image? darkIcon, lightIcon;
        (_segDark, darkIcon) = SegButton("moon", Tx.Dark);
        (_segLight, lightIcon) = SegButton("sun", Tx.Light);
        _segDarkIcon = darkIcon!;
        _segLightIcon = lightIcon!;
        _segDark.OnClicked += (_, _) => ThemeService.Set(AppTheme.Dark);
        _segLight.OnClicked += (_, _) => ThemeService.Set(AppTheme.Light);
        seg.Append(_segDark);
        seg.Append(_segLight);
        theme.Append(seg);
        col.Append(theme);

        // Über RedScan
        var about = Ui.VBox(8, "rs-card");
        about.Append(Ui.Label(Tx.AboutSection, "rs-section"));
        DetailRow(about, Tx.Version, typeof(Program).Assembly.GetName().Version?.ToString(3), false);
        DetailRow(about, Tx.License, Tx.LicenseName, false);
        DetailRow(about, Tx.Website, Tx.WebsiteUrl, false);
        DetailRow(about, Tx.DataFolder, System.IO.Path.GetDirectoryName(ThemeSettings.DefaultPath), true);
        col.Append(about);

        return scroll;
    }

    private static (Gtk.Box, Gtk.Label) NetRow(Gtk.Box parent, string label, bool mono)
    {
        var row = Ui.HBox(8);
        var l = Ui.Label(label, "fs11", "rs-dim");
        l.SetSizeRequest(74, -1);
        l.SetValign(Gtk.Align.Start);
        row.Append(l);
        var v = Ui.Selectable(Ui.Wrapped("–", "fs11", "rs-text"));
        if (mono) v.AddCssClass("rs-mono");
        row.Append(v);
        parent.Append(row);
        return (row, v);
    }

    private static Gtk.Widget Stat(string label, out Gtk.Label value)
    {
        var card = Ui.VBox(0, "rs-card", "rs-stat");
        value = Gtk.Label.New("0");
        value.AddCssClass("rs-stat-value");
        var l = Gtk.Label.New(label);
        l.AddCssClass("rs-stat-label");
        card.Append(value);
        card.Append(l);
        return card;
    }

    private Gtk.Widget BuildMain()
    {
        var main = Ui.VBox(0);
        main.SetHexpand(true);

        // Kopfzeile
        var head = Ui.HBox(12);
        Ui.Margins(head, 4, 20, 12, 20);
        var titles = Ui.VBox(0);
        titles.SetHexpand(true);
        titles.SetValign(Gtk.Align.Center);
        _pageTitle = Ui.Label(Tx.Devices, "rs-page-title");
        _subtitle = Ui.Label("", "fs11", "rs-dim");
        titles.Append(_pageTitle);
        titles.Append(_subtitle);
        head.Append(titles);

        _search = Gtk.Entry.New();
        _search.AddCssClass("rs-entry");
        _search.AddCssClass("rs-search");
        _search.SetPlaceholderText(Tx.SearchPlaceholder);
        if (!string.IsNullOrEmpty(_m.SearchText)) _search.GetBuffer().SetText(_m.SearchText, -1);
        _search.SetSizeRequest(260, -1);
        _search.SetValign(Gtk.Align.Center);
        _search.OnChanged += (_, _) => { _m.SearchText = _search.GetBuffer().GetText(); Refresh(); };
        head.Append(_search);

        var menu = Gio.Menu.New();
        menu.Append(Tx.ExportJson, "app.export-json");
        menu.Append(Tx.ExportCsv, "app.export-csv");
        _export = Gtk.MenuButton.New();
        _export.AddCssClass("rs-ghost");
        _export.SetChild(Icons.Make("export", 14, IconColor.RedBright));
        _export.SetMenuModel(menu);
        _export.SetValign(Gtk.Align.Center);
        _export.SetTooltipText(Tx.Export);
        head.Append(_export);
        main.Append(head);

        _stack = Gtk.Stack.New();
        _stack.SetVexpand(true);
        _stack.SetTransitionType(Gtk.StackTransitionType.None);

        // Geräte (Kacheln)
        var devScroll = Gtk.ScrolledWindow.New();
        devScroll.SetPolicy(Gtk.PolicyType.Never, Gtk.PolicyType.Automatic);
        _tiles = Gtk.FlowBox.New();
        _tiles.AddCssClass("rs-tiles");
        _tiles.SetSelectionMode(Gtk.SelectionMode.Single);
        _tiles.SetActivateOnSingleClick(true);
        _tiles.SetHomogeneous(false);
        _tiles.SetValign(Gtk.Align.Start);
        _tiles.SetHalign(Gtk.Align.Start);
        _tiles.SetColumnSpacing(14);
        _tiles.SetRowSpacing(14);
        _tiles.SetMaxChildrenPerLine(40);
        _tiles.SetMinChildrenPerLine(1);
        Ui.Margins(_tiles, 8, 20, 20, 20);
        _tiles.OnChildActivated += (_, e) =>
        {
            int i = e.Child.GetIndex();
            if (i >= 0 && i < _shown.Count) Select(_shown[i]);
        };
        devScroll.SetChild(_tiles);
        _stack.AddNamed(devScroll, "devices");

        // Verlauf
        var hist = Ui.HBox(12);
        Ui.Margins(hist, 0, 20, 20, 20);
        var knownScroll = Gtk.ScrolledWindow.New();
        knownScroll.SetPolicy(Gtk.PolicyType.Never, Gtk.PolicyType.Automatic);
        knownScroll.SetHexpand(true);
        var knownCol = Ui.VBox(0);
        knownCol.SetValign(Gtk.Align.Start);
        _historyEmpty = Ui.Label(Tx.HistoryEmpty, "fs12", "rs-dim");
        _knownList = Ui.VBox(6);
        knownCol.Append(_historyEmpty);
        knownCol.Append(_knownList);
        knownScroll.SetChild(knownCol);
        hist.Append(knownScroll);

        var scansCol = Ui.VBox(8);
        scansCol.SetSizeRequest(320, -1);
        var scansHead = Ui.HBox(0);
        var scansLabel = Ui.Label(Tx.ScansSection, "rs-section");
        scansLabel.SetHexpand(true);
        scansHead.Append(scansLabel);
        var clear = Ui.Button(Icons.Make("trash", 12, IconColor.RedBright), "rs-ghost", "rs-small");
        clear.SetTooltipText(Tx.ClearHistory);
        clear.OnClicked += (_, _) => { _m.History.Clear(); RefreshHistory(); RebuildDetail(force: true); };
        scansHead.Append(clear);
        scansCol.Append(scansHead);
        var scanScroll = Gtk.ScrolledWindow.New();
        scanScroll.SetPolicy(Gtk.PolicyType.Never, Gtk.PolicyType.Automatic);
        scanScroll.SetVexpand(true);
        _scanList = Ui.VBox(6);
        _scanList.SetValign(Gtk.Align.Start);
        scanScroll.SetChild(_scanList);
        scansCol.Append(scanScroll);
        hist.Append(scansCol);
        _stack.AddNamed(hist, "history");
        _stack.AddNamed(BuildSettings(), "settings");

        main.Append(_stack);
        return main;
    }

    private Gtk.Widget BuildDetail()
    {
        _detail = Ui.VBox(0, "rs-detail");
        _detail.SetSizeRequest(390, -1);
        _detail.SetHexpand(false);
        var scroll = Gtk.ScrolledWindow.New();
        scroll.SetPolicy(Gtk.PolicyType.Never, Gtk.PolicyType.Automatic);
        scroll.SetVexpand(true);
        _detailContent = Ui.VBox(16);
        Ui.Margins(_detailContent, 18, 18, 18, 18);
        scroll.SetChild(_detailContent);
        _detail.Append(scroll);
        _detail.SetVisible(false);
        return _detail;
    }

    private Gtk.Widget BuildToast()
    {
        _toast = Ui.HBox(0, "rs-toast", "rs-gradient");
        _toast.SetHalign(Gtk.Align.Center);
        _toast.SetValign(Gtk.Align.End);
        _toast.SetMarginBottom(24);
        _toast.SetCanTarget(false);
        _toastText = Gtk.Label.New("");
        _toast.Append(_toastText);
        _toast.SetVisible(false);
        return _toast;
    }

    // ───────────────────────── Aktionen & Tastenkürzel ─────────────────────────

    private void InstallActions()
    {
        void Add(string name, Action run, params string[] accels)
        {
            var a = Gio.SimpleAction.New(name, null);
            a.OnActivate += (_, _) =>
            {
                try { run(); }
                catch (Exception ex) { Log.Write($"Aktion {name}: {ex}"); }
            };
            _app.AddAction(a);
            if (accels.Length > 0) _app.SetAccelsForAction("app." + name, accels);
        }

        Add("scan-toggle", () => { if (_m.IsScanning) _m.Cancel(); else _ = StartScanAsync(); });
        Add("scan", () => { if (!_m.IsScanning) _ = StartScanAsync(); }, "<Control>r", "F5");
        Add("cancel", () => _m.Cancel(), "<Control>period");
        Add("devices", () => ShowPage(Page.Devices), "<Control>1");
        Add("history", () => ShowPage(Page.History), "<Control>2");
        Add("settings", () => ShowPage(Page.Settings), "<Control>3", "<Control>comma");
        Add("export-json", () => _ = ExportAsync(json: true), "<Control>e");
        Add("export-csv", () => _ = ExportAsync(json: false), "<Control><Shift>e");
        Add("search", () => _search.GrabFocus(), "<Control>f");
        Add("quit", () => _win.Close(), "<Control>q");
    }

    // ───────────────────────── Scan ─────────────────────────

    private async Task StartScanAsync()
    {
        if (_m.IsScanning) return;
        var task = _m.StartAsync();
        _ = RefreshLoopAsync(++_refreshLoop);
        UpdateScanState();
        await task;
        RefreshNetwork();
        Refresh();
        RefreshHistory();
        UpdateScanState();
    }

    /// <summary>Wie der 350-ms-Timer der Windows-Version: Anzeige während des Scans nachführen.</summary>
    private async Task RefreshLoopAsync(int loop)
    {
        await Task.Delay(50);
        while (loop == _refreshLoop && _m.IsScanning)
        {
            try { Refresh(); } catch (Exception ex) { Log.Write("Refresh: " + ex); }
            await Task.Delay(350);
        }
    }

    private void UpdateScanState()
    {
        _scanButtonLabel.SetLabel(_m.ScanButtonText);
        _radar.Update(_m.IsScanning, _m.RadarBlips);
    }

    private async Task TargetChangedAsync()
    {
        int seq = ++_targetSeq;
        await Task.Delay(400);
        if (seq != _targetSeq) return;
        var text = _target.GetBuffer().GetText();
        _m.Scanner.CustomTarget = string.IsNullOrWhiteSpace(text) ? null : text;
        await Task.Run(() => _m.Scanner.RefreshNetwork());
        RefreshNetwork();
        Refresh();
    }

    /// <summary>Kommandozeile: --autoscan startet sofort einen Scan, --target &lt;CIDR&gt;, --dump &lt;Pfad&gt; speichert das Ergebnis als JSON,
    /// --quit beendet die App danach (für automatische Tests).</summary>
    private async Task AutoscanAsync()
    {
        var args = Program.Args;
        if (!args.Contains("--autoscan")) return;
        await Task.Delay(300);
        int t = Array.IndexOf(args, "--target");
        if (t >= 0 && t + 1 < args.Length)
        {
            _target.GetBuffer().SetText(args[t + 1], -1);
            _targetSeq++; // Entprellung überspringen
            _m.Scanner.CustomTarget = args[t + 1];
            await Task.Run(() => _m.Scanner.RefreshNetwork());
            RefreshNetwork();
        }
        Log.Write($"Autoscan gestartet (Ziel: {_m.NetCidr})");
        try
        {
            await StartScanAsync();
            Log.Write($"Autoscan fertig: {_m.DeviceCount} Geräte, {_m.TotalOpenPorts} offene Ports");
            if (_m.Scanner.SortedDevices.FirstOrDefault(d => d.IsSelf) is { } self) Select(self);
            int i = Array.IndexOf(args, "--dump");
            if (i >= 0 && i + 1 < args.Length)
            {
                File.WriteAllText(args[i + 1], _m.ToJson());
                Log.Write("Ergebnis gespeichert: " + args[i + 1]);
            }
        }
        catch (Exception ex) { Log.Write("Autoscan-Fehler: " + ex); }
        int v = Array.IndexOf(args, "--view");
        if (v >= 0 && v + 1 < args.Length)
            ShowPage(args[v + 1] switch { "history" => Page.History, "settings" => Page.Settings, _ => Page.Devices });
        if (args.Contains("--quit"))
        {
            await Task.Delay(1500);
            _win.Close();
        }
    }

    // ───────────────────────── Anzeige aktualisieren ─────────────────────────

    private void Refresh()
    {
        var snapshot = _m.Scanner.SortedDevices;
        SyncTiles(_m.Filtered());

        if (_selected != null)
        {
            var still = snapshot.FirstOrDefault(d => d.Ip == _selected.Ip);
            if (still != null && !ReferenceEquals(still, _selected)) { _selected = still; RebuildDetail(force: true); }
            else RebuildDetail(force: false);
        }

        _phase.SetLabel(_m.Scanner.Phase);
        _progress.SetFraction(Math.Clamp(_m.Scanner.Progress, 0, 1));
        _statDevices.SetLabel(_m.DeviceCount.ToString());
        _statPorts.SetLabel(_m.TotalOpenPorts.ToString());
        _statServices.SetLabel(_m.TotalServices.ToString());
        _arpWarning.SetVisible(_m.ArpBlocked);
        _subtitle.SetLabel(HeaderSubtitle);
        UpdateScanState();
    }

    private string HeaderSubtitle => _page switch
    {
        Page.History => _m.HistoryCountText,
        Page.Settings => Tx.SettingsSubtitle,
        _ => _m.Subtitle,
    };

    /// <summary>Kacheln nur abgleichen statt neu aufbauen (sonst flackern alle Karten während des Scans).</summary>
    private void SyncTiles(IReadOnlyList<Device> target)
    {
        var wanted = new HashSet<Device>(target, ReferenceEqualityComparer.Instance);
        for (int i = _shown.Count - 1; i >= 0; i--)
        {
            if (wanted.Contains(_shown[i])) continue;
            var d = _shown[i];
            _tiles.Remove(_cards[d].Child);
            _shown.RemoveAt(i);
        }
        foreach (var stale in _cards.Keys.Where(k => !wanted.Contains(k)).ToList())
            _cards.Remove(stale);

        for (int i = 0; i < target.Count; i++)
        {
            var d = target[i];
            if (i < _shown.Count && ReferenceEquals(_shown[i], d)) continue;
            int at = i + 1 < _shown.Count ? _shown.FindIndex(i + 1, x => ReferenceEquals(x, d)) : -1;
            if (at >= 0)
            {
                _tiles.Remove(_cards[d].Child);
                _shown.RemoveAt(at);
            }
            if (!_cards.TryGetValue(d, out var card))
            {
                card = new DeviceCard();
                _cards[d] = card;
            }
            _tiles.Insert(card.Child, i);
            _shown.Insert(i, d);
        }

        foreach (var d in target) _cards[d].Update(d);

        if (_selected != null && _cards.TryGetValue(_selected, out var sel))
        {
            if (!sel.Child.IsSelected()) _tiles.SelectChild(sel.Child);
        }
    }

    private void RefreshNetwork()
    {
        _ssidRow.SetVisible(_m.HasSsid);
        _netSsid.SetLabel(_m.NetSsid);
        _netIf.SetLabel(_m.NetInterface);
        _netIp.SetLabel(_m.NetIp);
        _netMac.SetLabel(_m.NetMac);
        _netCidr.SetLabel(_m.NetCidr);
        _netGw.SetLabel(_m.NetGateway);
        _netDns.SetLabel(_m.NetDns);
        _netHosts.SetLabel(_m.NetHosts);
        _netNote.SetLabel(_m.NetNote);
        _netNote.SetVisible(_m.HasNote);
        _subtitle.SetLabel(HeaderSubtitle);
    }

    private void RefreshHistory()
    {
        Ui.Clear(_knownList);
        var known = _m.History.SortedKnown;
        _historyEmpty.SetVisible(known.Count == 0);
        foreach (var k in known) _knownList.Append(KnownRow(k));

        Ui.Clear(_scanList);
        foreach (var s in _m.History.Scans) _scanList.Append(ScanRow(s));
        _subtitle.SetLabel(HeaderSubtitle);
    }

    private Gtk.Widget KnownRow(KnownDevice k)
    {
        var row = Ui.HBox(12, "rs-row");
        var icon = Ui.IconBox(Icons.ForKind(k.Kind), 30, 14, "rs-iconbox30").Box;
        icon.SetValign(Gtk.Align.Center);
        row.Append(icon);

        var mid = Ui.VBox(0);
        mid.SetHexpand(true);
        mid.SetValign(Gtk.Align.Center);
        mid.Append(Ui.Ellipsized(k.Name, "fs13", "rs-semibold", "rs-text"));
        mid.Append(Ui.Ellipsized(k.SubText, "fs10", "rs-dim"));
        row.Append(mid);

        var right = Ui.VBox(0);
        right.SetValign(Gtk.Align.Center);
        right.Append(Ui.Label(k.LastIp, "fs12", "rs-mono", "rs-redtext"));
        right.Append(Ui.Label(k.StatusText, "fs10", "rs-faint"));
        row.Append(right);

        if (k.HasMac)
        {
            var box = Ui.HBox(5);
            box.Append(Icons.Make("power", 12, IconColor.RedBright));
            box.Append(Ui.Label(Tx.Wake, "fs11"));
            var wake = Ui.Button(box, "rs-ghost");
            wake.SetValign(Gtk.Align.Center);
            wake.OnClicked += (_, _) => ShowToast(_m.Wake(k.Mac, k.Name));
            row.Append(wake);
        }
        return row;
    }

    private static Gtk.Widget ScanRow(ScanRecord s)
    {
        var row = Ui.VBox(4, "rs-scanrow");
        row.Append(Ui.Label(s.Title, "fs12", "rs-semibold", "rs-text"));
        row.Append(Ui.Wrapped(s.Sub, "fs10", "rs-faint"));
        if (s.HasChanges) row.Append(Ui.Label(s.ChangesText, "fs11", "rs-semibold", "rs-redtext"));
        return row;
    }

    // ───────────────────────── Navigation & Auswahl ─────────────────────────

    private void ShowPage(Page page)
    {
        _page = page;
        _stack.SetVisibleChildName(page switch { Page.History => "history", Page.Settings => "settings", _ => "devices" });
        _pageTitle.SetLabel(page switch { Page.History => Tx.History, Page.Settings => Tx.Settings, _ => Tx.Devices });
        _subtitle.SetLabel(HeaderSubtitle);
        // Suche und Export nur bei Geräten und Verlauf
        _search.SetVisible(page != Page.Settings);
        _export.SetVisible(page != Page.Settings);
        if (page == Page.History) RefreshHistory();
        UpdateNav();
        _detail.SetVisible(page == Page.Devices && _selected != null);
    }

    private void UpdateNav()
    {
        SetActive(_navDevices, _page == Page.Devices);
        SetActive(_navHistory, _page == Page.History);
        SetActive(_navSettings, _page == Page.Settings);
        Icons.Set(_navDevicesIcon, color: _page == Page.Devices ? IconColor.White : IconColor.Text);
        Icons.Set(_navHistoryIcon, color: _page == Page.History ? IconColor.White : IconColor.Text);
        Icons.Set(_navSettingsIcon, color: _page == Page.Settings ? IconColor.White : IconColor.Text);
    }

    private void UpdateSegments()
    {
        bool light = ThemeService.IsLight;
        SetActive(_segDark, !light);
        SetActive(_segLight, light);
        Icons.Set(_segDarkIcon, color: !light ? IconColor.White : IconColor.Dim);
        Icons.Set(_segLightIcon, color: light ? IconColor.White : IconColor.Dim);
        SetActive(_segEnglish, L.Current == AppLanguage.English);
        SetActive(_segGerman, L.Current == AppLanguage.German);
    }

    /// <summary>
    /// Alle Texte werden beim Aufbau gesetzt – nach einem Sprachwechsel die Oberfläche neu aufbauen.
    /// Zustand (Scan, Auswahl, Seite, Suche, Ziel) liegt im AppModel bzw. in diesem Fenster und bleibt erhalten.
    /// </summary>
    private async void OnLanguageChanged()
    {
        await Task.Yield(); // erst nach dem Klick-Ereignis, das den Wechsel ausgelöst hat
        try
        {
            _cards.Clear();
            _shown.Clear();
            _detailState = "";
            _deepButton = null;
            _overlay.SetChild(BuildRoot());
            _win.SetTitle(Program.WindowTitle);
            RefreshNetwork();
            RefreshHistory();
            Refresh();
            ShowPage(_page);
            if (_selected != null) RebuildDetail(force: true);
            Log.Write("Oberfläche in neuer Sprache aufgebaut");
        }
        catch (Exception ex) { Log.Write("FEHLER: Neuaufbau nach Sprachwechsel: " + ex); }
    }

    private static void SetActive(Gtk.Widget w, bool active)
    {
        if (active) w.AddCssClass("rs-active"); else w.RemoveCssClass("rs-active");
    }

    private void OnThemeChanged()
    {
        UpdateNav();
        UpdateSegments();
        RefreshHistory();
        RebuildDetail(force: true);
    }

    private void Select(Device d)
    {
        _selected = d;
        RebuildDetail(force: true);
    }

    private void CloseDetail()
    {
        _selected = null;
        _detailState = "";
        _tiles.UnselectAll();
        _detail.SetVisible(false);
    }

    // ───────────────────────── Detailbereich ─────────────────────────

    private void RebuildDetail(bool force)
    {
        if (_selected is not { } d)
        {
            _detail.SetVisible(false);
            return;
        }
        var state = _m.DetailState(d) + "|" + _deepRunning;
        if (!force && state == _detailState) return;
        _detailState = state;
        _detail.SetVisible(_page == Page.Devices);

        Ui.Clear(_detailContent);
        _deepButton = null;

        // Kopf: Symbol + Schließen
        var top = Ui.HBox(0);
        var icon = Ui.IconBox(Icons.ForKind(d.Kind), 58, 26, "rs-iconbox58").Box;
        top.Append(icon);
        var spacer = Ui.HBox(0);
        spacer.SetHexpand(true);
        top.Append(spacer);
        var close = Ui.Button(Icons.Make("close", 12, IconColor.Dim), "rs-close");
        close.SetValign(Gtk.Align.Start);
        close.SetTooltipText(Tx.Close);
        close.OnClicked += (_, _) => CloseDetail();
        top.Append(close);
        _detailContent.Append(top);

        var names = Ui.VBox(4);
        names.Append(Ui.Selectable(Ui.Wrapped(d.DisplayName, "fs20", "rs-bold", "rs-text")));
        names.Append(Ui.Selectable(Ui.Label(d.Ip, "fs14", "rs-mono", "rs-redtext")));
        if (!string.IsNullOrEmpty(d.OsGuess)) names.Append(Ui.Label(d.OsGuess, "fs12", "rs-dim"));
        _detailContent.Append(names);

        // Aktionen
        var actions = Ui.HBox(8);
        var deepBox = Ui.HBox(6);
        deepBox.Append(Icons.Make("search", 13, IconColor.White));
        deepBox.Append(Gtk.Label.New(_deepRunning ? Tx.DeepScanRunning : Tx.DeepScan));
        _deepButton = Ui.Button(deepBox, "rs-red-button");
        _deepButton.SetHalign(Gtk.Align.Start);
        _deepButton.SetSensitive(!_deepRunning);
        var ip = d.Ip;
        _deepButton.OnClicked += (_, _) => _ = DeepScanAsync(ip);
        actions.Append(_deepButton);
        var wake = Ui.Button(Icons.Make("power", 14, IconColor.RedBright), "rs-ghost");
        wake.SetTooltipText(Tx.WakeOnLan);
        wake.OnClicked += (_, _) => ShowToast(_m.Wake(d.Mac, d.DisplayName));
        actions.Append(wake);
        _detailContent.Append(actions);

        // Identität
        var id = Ui.VBox(8, "rs-card");
        id.Append(Ui.Label(Tx.IdentitySection, "rs-section"));
        DetailRow(id, Tx.Type, d.Kind.Label(), false);
        DetailRow(id, Tx.Vendor, d.Vendor, false);
        DetailRow(id, Tx.Mac, d.Mac, true);
        DetailRow(id, Tx.Hostname, d.Hostname, true);
        DetailRow(id, Tx.MdnsName, d.MdnsName, true);
        DetailRow(id, Tx.NetBios, d.NetbiosName, true);
        DetailRow(id, Tx.HistoryLabel, _m.HistoryTextFor(d), false);
        _detailContent.Append(id);

        // Offene Ports
        var ports = Ui.VBox(8, "rs-card");
        ports.Append(Ui.Label(Tx.OpenPortsSection, "rs-section"));
        foreach (var p in d.OpenPorts)
        {
            var row = Ui.HBox(10);
            Ui.Margins(row, 2, 0, 2, 0);
            var badge = Ui.HBox(0, "rs-port-badge", "rs-gradient");
            badge.SetValign(Gtk.Align.Start);
            var num = Gtk.Label.New(p.PortText);
            num.SetHexpand(true);
            num.SetHalign(Gtk.Align.Center);
            badge.Append(num);
            row.Append(badge);
            var txt = Ui.VBox(0);
            txt.SetHexpand(true);
            txt.Append(Ui.Wrapped(p.ServiceLabel, "fs12", "rs-semibold", "rs-text"));
            if (p.HasBanner) txt.Append(Ui.Selectable(Ui.Wrapped(p.Banner, "fs10", "rs-mono", "rs-dim")));
            row.Append(txt);
            ports.Append(row);
        }
        _detailContent.Append(ports);

        // Bonjour-Dienste
        if (d.Services.Count > 0)
        {
            var svc = Ui.VBox(8, "rs-card");
            svc.Append(Ui.Label(Tx.ServicesSection, "rs-section"));
            foreach (var s in d.Services)
            {
                var item = Ui.VBox(0);
                Ui.Margins(item, 2, 0, 2, 0);
                item.Append(Ui.Label(s.TypeLabel, "fs12", "rs-semibold", "rs-text"));
                item.Append(Ui.Ellipsized(s.Name, "fs10", "rs-dim"));
                svc.Append(item);
            }
            _detailContent.Append(svc);
        }
    }

    private static void DetailRow(Gtk.Box parent, string label, string? value, bool mono)
    {
        if (string.IsNullOrEmpty(value)) return;
        var row = Ui.HBox(10);
        Ui.Margins(row, 1, 0, 1, 0);
        var l = Ui.Label(label, "fs11", "rs-dim");
        l.SetSizeRequest(108, -1);
        l.SetValign(Gtk.Align.Start);
        row.Append(l);
        var v = Ui.Selectable(Ui.Wrapped(value, "fs12", "rs-text"));
        if (mono) v.AddCssClass("rs-mono");
        row.Append(v);
        parent.Append(row);
    }

    private async Task DeepScanAsync(string ip)
    {
        if (_deepRunning) return;
        _deepRunning = true;
        RebuildDetail(force: true);
        try { await _m.Scanner.DeepScanAsync(ip); }
        catch (Exception ex) { Log.Write("Tiefenscan-Fehler: " + ex); }
        finally
        {
            _deepRunning = false;
            Refresh();
            RebuildDetail(force: true);
        }
    }

    // ───────────────────────── Export ─────────────────────────

    private async Task ExportAsync(bool json)
    {
        var dialog = Gtk.FileDialog.New();
        dialog.SetTitle(json ? Tx.ExportJsonTitle : Tx.ExportCsvTitle);
        dialog.SetInitialName(json ? "RedScan.json" : "RedScan.csv");
        Gio.File? file;
        try { file = await dialog.SaveAsync(_win); }
        catch (Exception ex)
        {
            // Abbrechen im Dialog meldet GTK als Fehler „dismissed“ – kein Toast nötig
            Log.Write("Export abgebrochen: " + ex.Message);
            return;
        }
        var path = file?.GetPath();
        if (string.IsNullOrEmpty(path)) return;
        try
        {
            await File.WriteAllTextAsync(path, json ? _m.ToJson() : _m.ToCsv());
            ShowToast(json ? Tx.SavedJson : Tx.SavedCsv);
        }
        catch (Exception e) { ShowToast(Tx.ExportFailed(e.Message)); }
    }

    // ───────────────────────── Toast ─────────────────────────

    private void ShowToast(string text)
    {
        _toastText.SetLabel(text);
        _toast.SetVisible(true);
        int seq = ++_toastSeq;
        _ = HideToastAsync(seq);
    }

    private async Task HideToastAsync(int seq)
    {
        await Task.Delay(3500);
        if (seq == _toastSeq) _toast.SetVisible(false);
    }
}

/// <summary>Eine Gerätekachel (240 px) – Texte werden nur bei Änderung neu gesetzt.</summary>
public sealed class DeviceCard
{
    public Gtk.FlowBoxChild Child { get; }
    private readonly Gtk.Image _icon;
    private readonly Gtk.Box _gateway;
    private readonly Gtk.Label _name, _ip, _vendor, _kind, _ports, _latency;
    private string _state = "";

    public DeviceCard()
    {
        var card = Ui.VBox(10, "rs-tile");
        card.SetSizeRequest(240, -1);

        var top = Ui.HBox(0);
        Gtk.Box iconBox;
        (iconBox, _icon) = Ui.IconBox("unknown", 42, 19, "rs-iconbox42");
        top.Append(iconBox);
        var spacer = Ui.HBox(0);
        spacer.SetHexpand(true);
        top.Append(spacer);
        _gateway = Ui.HBox(0, "rs-gw-pill", "rs-gradient");
        _gateway.SetValign(Gtk.Align.Start);
        _gateway.Append(Gtk.Label.New(Tx.Gateway));
        top.Append(_gateway);
        card.Append(top);

        var names = Ui.VBox(2);
        _name = Ui.Ellipsized("", "fs14", "rs-bold", "rs-text");
        _ip = Ui.Label("", "fs12", "rs-mono", "rs-redtext");
        _vendor = Ui.Ellipsized("", "fs11", "rs-dim");
        names.Append(_name);
        names.Append(_ip);
        names.Append(_vendor);
        card.Append(names);

        var pills = Ui.HBox(6);
        _kind = Gtk.Label.New("");
        _ports = Gtk.Label.New("");
        pills.Append(Ui.Pill(_kind, "rs-pill"));
        pills.Append(Ui.Pill(_ports, "rs-pill"));
        _latency = Ui.Label("", "fs10", "rs-mono", "rs-faint");
        _latency.SetValign(Gtk.Align.Center);
        pills.Append(_latency);
        card.Append(pills);

        Child = Gtk.FlowBoxChild.New();
        Child.SetChild(card);
        Child.SetHalign(Gtk.Align.Start);
        Child.SetValign(Gtk.Align.Start);
    }

    public void Update(Device d)
    {
        var state = AppModel.CardState(d);
        if (state == _state) return;
        _state = state;
        Icons.Set(_icon, name: Icons.ForKind(d.Kind));
        _gateway.SetVisible(d.IsGateway);
        _name.SetLabel(d.DisplayName);
        _ip.SetLabel(d.Ip);
        _vendor.SetLabel(d.VendorDisplay);
        _kind.SetLabel(d.Kind.Label());
        _ports.SetLabel(d.PortCountText);
        _latency.SetLabel(d.LatencyText);
        _latency.SetVisible(!string.IsNullOrEmpty(d.LatencyText));
    }
}
