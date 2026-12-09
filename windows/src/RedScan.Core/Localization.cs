using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace RedScan.Core;

/// <summary>Sprache der Oberfläche. Standard (frische Installation): Englisch.</summary>
public enum AppLanguage { English, German }

/// <summary>
/// Aktuelle Sprache und Übersetzungs-Hilfe. Texte stehen als Paar (Englisch, Deutsch) direkt am Verwendungsort
/// bzw. gesammelt in <see cref="Tx"/>; die macOS-Version spiegelt dieselben Texte in Strings.swift.
/// </summary>
public static class L
{
    private static readonly CultureInfo En = CultureInfo.GetCultureInfo("en-US");
    private static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    public static AppLanguage Current { get; private set; } = AppLanguage.English;
    public static bool IsGerman => Current == AppLanguage.German;
    public static CultureInfo Culture => IsGerman ? De : En;

    /// <summary>Nach einem Wechsel: Oberfläche neu aufbauen bzw. Texte neu setzen.</summary>
    public static event Action? Changed;

    /// <summary>Setzt die Sprache (ohne zu speichern). Löst <see cref="Changed"/> nur bei einer Änderung aus.</summary>
    public static void Set(AppLanguage language)
    {
        if (language == Current) return;
        Current = language;
        Changed?.Invoke();
    }

    /// <summary>Englischer bzw. deutscher Text je nach aktueller Sprache.</summary>
    public static string T(string en, string de) => IsGerman ? de : en;

    /// <summary>Zahl mit Tausendertrennzeichen der aktuellen Sprache (1,024 bzw. 1.024).</summary>
    public static string N(int n) => n.ToString("N0", Culture);

    /// <summary>Datum mit Uhrzeit: „Dec 8, 2026, 14:30“ bzw. „08.12.2026 14:30“.</summary>
    public static string Date(DateTime d) =>
        IsGerman ? d.ToString("dd.MM.yyyy HH:mm", De) : d.ToString("MMM d, yyyy, HH:mm", En);
}

/// <summary>
/// Liest und speichert die gewählte Sprache in <c>settings.json</c> (Schlüssel <c>language</c>: <c>en</c> oder <c>de</c>).
/// Fehlende oder ungültige Angabe → Englisch.
/// </summary>
public static class LanguageSettings
{
    public const string Key = "language";

    public static string ToKey(AppLanguage language) => language == AppLanguage.German ? "de" : "en";

    /// <summary>„en“/„english“ bzw. „de“/„deutsch“/„german“ (Groß-/Kleinschreibung egal) → Sprache, sonst null.</summary>
    public static AppLanguage? Parse(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "en" or "english" => AppLanguage.English,
        "de" or "deutsch" or "german" => AppLanguage.German,
        _ => null,
    };

    /// <summary>Kommandozeile <c>--lang en|de</c> (oder <c>--language</c>); null, wenn nicht (gültig) angegeben.</summary>
    public static AppLanguage? FromArgs(IReadOnlyList<string> args)
    {
        for (int i = 0; i < args.Count - 1; i++)
            if (string.Equals(args[i], "--lang", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(args[i], "--language", StringComparison.OrdinalIgnoreCase))
                return Parse(args[i + 1]);
        return null;
    }

    public static AppLanguage Load(string path) => LoadSaved(path) ?? AppLanguage.English;

    /// <summary>In settings.json gespeicherte Sprache; null, wenn der Nutzer (noch) keine gewählt hat.</summary>
    public static AppLanguage? LoadSaved(string path) => Parse(SettingsFile.Read(path, Key));

    /// <summary>Schlüssel in settings.json: Kennung der Installation, deren Installer-Sprache schon übernommen wurde.</summary>
    public const string AppliedInstallKey = "installerLanguageApplied";

    public static string? LoadAppliedInstall(string path) => SettingsFile.Read(path, AppliedInstallKey);

    /// <summary>Übernimmt die Installer-Sprache als gespeicherte Wahl und merkt sich die Installation (nur einmal je Setup).</summary>
    public static void ApplyInstaller(string path, AppLanguage language, string installId)
    {
        Save(path, language);
        SettingsFile.Write(path, AppliedInstallKey, installId);
    }

    /// <summary>
    /// Startsprache – die zuletzt getroffene Wahl gewinnt:
    /// 1. Kommandozeile (nur für diesen Start),
    /// 2. Sprache eines neuen Setups (Installation/Update, dessen Kennung noch nicht übernommen wurde),
    /// 3. in der App gewählte Sprache,
    /// 4. Installer-Sprache ohne Kennung,
    /// 5. Englisch.
    /// <c>ApplyInstall</c>: Installer-Sprache jetzt in settings.json übernehmen.
    /// </summary>
    public static (AppLanguage Language, string Source, bool ApplyInstall) Resolve(
        AppLanguage? fromArgs, AppLanguage? saved, AppLanguage? installer, string? installId = null, string? appliedInstallId = null)
    {
        if (fromArgs is { } a) return (a, "Kommandozeile", false);
        if (installer is { } fresh && !string.IsNullOrEmpty(installId) && installId != appliedInstallId)
            return (fresh, "Installer", true);
        if (saved is { } s) return (s, "Einstellungen", false);
        if (installer is { } i) return (i, "Installer", false);
        return (AppLanguage.English, "Standard", false);
    }

    /// <summary>Speichert die Sprache; andere Einträge in settings.json bleiben erhalten.</summary>
    public static void Save(string path, AppLanguage language) => SettingsFile.Write(path, Key, ToKey(language));
}

/// <summary>Gemeinsamer Zugriff auf settings.json (ein JSON-Objekt mit Text-Werten).</summary>
internal static class SettingsFile
{
    public static string? Read(string path, string key)
    {
        try
        {
            if (!File.Exists(path)) return null;
            var node = JsonNode.Parse(File.ReadAllText(path)) as JsonObject;
            return node?[key] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
        }
        catch
        {
            return null;
        }
    }

    public static void Write(string path, string key, string value)
    {
        JsonObject obj;
        try
        {
            obj = File.Exists(path) && JsonNode.Parse(File.ReadAllText(path)) is JsonObject o ? o : new JsonObject();
        }
        catch
        {
            obj = new JsonObject();
        }
        obj[key] = value;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, obj.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    }
}

/// <summary>
/// Alle Texte der Oberfläche (Windows und Linux). Eigenschaften werden bei jedem Zugriff in der aktuellen Sprache
/// ausgewertet; WinUI bindet sie per <c>{x:Bind core:Tx.…}</c> und baut die Ansicht nach einem Sprachwechsel neu auf.
/// </summary>
public static class Tx
{
    // Fenster & Kopf
    public static string WindowTitle => L.T("RedScan – Network Scanner", "RedScan – Netzwerk-Scanner");
    public static string AppSubtitle => L.T("Network Scanner", "Netzwerk-Scanner");

    // Navigation
    public static string Devices => L.T("Devices", "Geräte");
    public static string History => L.T("History", "Verlauf");
    public static string Settings => L.T("Settings", "Einstellungen");

    // Seitenleiste
    public static string ScanNetwork => L.T("Scan network", "Netzwerk scannen");
    public static string CancelScan => L.T("Cancel scan", "Scan abbrechen");
    public static string AccessLimited => L.T("Limited access", "Zugriff eingeschränkt");
    public static string ArpEmpty => L.T("The ARP table is empty – MAC addresses and vendors may be missing.",
                                         "Die ARP-Tabelle ist leer – MAC-Adressen und Hersteller fehlen möglicherweise.");
    public static string TargetPlaceholder => L.T("Target, e.g. 192.168.1.0/24", "Ziel, z. B. 192.168.1.0/24");
    public static string NetworkSection => L.T("NETWORK", "NETZWERK");
    public static string WiFi => L.T("Wi-Fi", "WLAN");
    public static string Interface => "Interface";
    public static string OwnIp => L.T("Your IP", "Eigene IP");
    public static string Mac => "MAC";
    public static string Subnet => L.T("Subnet", "Subnetz");
    public static string Gateway => "Gateway";
    public static string Dns => "DNS";
    public static string Hosts => "Hosts";
    public static string Addresses(int n) => L.T($"{L.N(n)} addresses", $"{L.N(n)} Adressen");
    public static string Ports => "Ports";
    public static string Services => L.T("Services", "Dienste");

    // Kopfzeile Hauptbereich
    public static string Searching => L.T("Searching …", "Suche läuft …");
    public static string NoScanYet => L.T("No scan yet", "Noch kein Scan durchgeführt");
    public static string DeviceCount(int n) => L.T(n == 1 ? "1 device" : $"{n} devices", $"{n} Geräte");
    public static string HistoryCount(int known, int scans) =>
        L.T($"{known} known devices · {scans} scans", $"{known} bekannte Geräte · {scans} Scans");
    public static string SearchPlaceholder => L.T("Search: IP, name, vendor, port …", "Suchen: IP, Name, Hersteller, Port …");
    public static string Export => L.T("Export", "Exportieren");
    public static string ExportJson => L.T("Export as JSON …", "Als JSON exportieren …");
    public static string ExportCsv => L.T("Export as CSV …", "Als CSV exportieren …");
    public static string ExportJsonTitle => L.T("Export as JSON", "Als JSON exportieren");
    public static string ExportCsvTitle => L.T("Export as CSV", "Als CSV exportieren");

    // Gerätekarten
    public static string VendorUnknown => L.T("Unknown vendor", "Hersteller unbekannt");
    public static string PrivateMac => L.T("Private (random) MAC", "Private (zufällige) MAC");
    public static string PortCount(int n) => L.T(n == 1 ? "1 port" : $"{n} ports", n == 1 ? "1 Port" : $"{n} Ports");

    // Verlauf
    public static string Wake => L.T("Wake", "Aufwecken");
    public static string ScansSection => "SCANS";
    public static string ClearHistory => L.T("Clear history", "Verlauf löschen");
    public static string HistoryEmpty => L.T("No devices in the history yet – start a scan.", "Noch keine Geräte im Verlauf – starte einen Scan.");
    public static string KnownStatus(DateTime lastSeen, int count) =>
        L.T($"last seen {L.Date(lastSeen)} · seen {count}×", $"zuletzt {L.Date(lastSeen)} · {count}× gesehen");
    public static string NoMac => L.T("no MAC", "keine MAC");
    public static string NewCount(int n) => L.T($"+{n} new", $"+{n} neu");
    public static string GoneCount(int n) => L.T($"−{n} gone", $"−{n} weg");

    // Detailbereich
    public static string DeepScan => L.T("Deep scan", "Tiefenscan");
    public static string DeepScanRunning => L.T("Deep scan running …", "Tiefenscan läuft …");
    public static string WakeOnLan => L.T("Wake (Wake-on-LAN)", "Aufwecken (Wake-on-LAN)");
    public static string Close => L.T("Close", "Schließen");
    public static string IdentitySection => L.T("IDENTITY", "IDENTITÄT");
    public static string Type => L.T("Type", "Typ");
    public static string Vendor => L.T("Vendor", "Hersteller");
    public static string Hostname => "Hostname";
    public static string MdnsName => L.T("mDNS name", "mDNS-Name");
    public static string NetBios => "NetBIOS";
    public static string HistoryLabel => L.T("History", "Verlauf");
    public static string HistoryText(DateTime first, DateTime last, int count) =>
        L.T($"First {L.Date(first)} · last {L.Date(last)} · seen {count}×",
            $"Zuerst {L.Date(first)} · zuletzt {L.Date(last)} · {count}× gesehen");
    public static string OpenPortsSection => L.T("OPEN PORTS", "OFFENE PORTS");
    public static string ServicesSection => L.T("SERVICES (BONJOUR)", "DIENSTE (BONJOUR)");

    // Meldungen
    public static string NoMacKnown => L.T("No MAC address known", "Keine MAC-Adresse bekannt");
    public static string MagicPacketSent(string? name, string mac) =>
        L.T($"Magic packet sent to “{name}” ({mac})", $"Magic Packet an „{name}“ gesendet ({mac})");
    public static string InvalidMac(string mac) => L.T($"Invalid MAC address: {mac}", $"Ungültige MAC-Adresse: {mac}");
    public static string SavedJson => L.T("Saved as JSON", "Als JSON gespeichert");
    public static string SavedCsv => L.T("Saved as CSV", "Als CSV gespeichert");
    public static string ExportFailed(string reason) => L.T("Export failed: ", "Export fehlgeschlagen: ") + reason;
    public static string CsvHeader => L.T("IP;Name;Type;MAC;Vendor;Hostname;mDNS;NetBIOS;OS;Latency ms;Open ports;Services",
                                          "IP;Name;Typ;MAC;Hersteller;Hostname;mDNS;NetBIOS;OS;Latenz ms;Offene Ports;Dienste");

    // Einstellungen
    public static string SettingsSubtitle => L.T("Language, appearance and app info", "Sprache, Darstellung und App-Infos");
    public static string LanguageSection => L.T("LANGUAGE", "SPRACHE");
    public static string LanguageHint => L.T("Language of the user interface. Changes apply immediately.",
                                             "Sprache der Benutzeroberfläche. Änderungen wirken sofort.");
    /// <summary>Sprachnamen stehen immer in der eigenen Sprache.</summary>
    public static string English => "English";
    public static string German => "Deutsch";
    public static string AppearanceSection => L.T("APPEARANCE", "DARSTELLUNG");
    public static string AppearanceHint => L.T("Color scheme of the app.", "Farbschema der App.");
    public static string Dark => L.T("Dark", "Dunkel");
    public static string Light => L.T("Light", "Hell");
    public static string AboutSection => L.T("ABOUT REDSCAN", "ÜBER REDSCAN");
    public static string Version => "Version";
    public static string License => L.T("License", "Lizenz");
    public static string Website => "Website";
    public static string DataFolder => L.T("Data folder", "Datenordner");
    public static string LicenseName => "GPL-3.0";
    public static string WebsiteUrl => "https://github.com/sandroleid/RedScan";

    // Scan-Phasen
    public static string PhaseReady => L.T("Ready", "Bereit");
    public static string PhaseDetecting => L.T("Detecting network …", "Netzwerk wird erkannt …");
    public static string PhaseNoNetwork => L.T("No active network found", "Kein aktives Netzwerk gefunden");
    public static string PhasePingSweep(int hosts) => L.T($"Ping sweep over {L.N(hosts)} addresses …", $"Ping-Sweep über {L.N(hosts)} Adressen …");
    public static string PhaseArp => L.T("Reading ARP table …", "ARP-Tabelle wird ausgewertet …");
    public static string PhaseNames => L.T("Querying Bonjour, UPnP, NetBIOS & DNS …", "Bonjour, UPnP, NetBIOS & DNS werden abgefragt …");
    public static string PhaseUpnp => L.T("Loading UPnP device descriptions …", "UPnP-Gerätebeschreibungen werden geladen …");
    public static string PhasePortScan(int ports) => L.T($"Port scan ({ports} ports per device) …", $"Port-Scan ({ports} Ports pro Gerät) …");
    public static string PhaseBanners => L.T("Reading banners, web pages & certificates …", "Banner, Webseiten & Zertifikate werden gelesen …");
    public static string PhaseDone(int devices) => L.T(devices == 1 ? "Done – 1 device found" : $"Done – {devices} devices found", $"Fertig – {devices} Geräte gefunden");
    public static string PhaseCancelled => L.T("Cancelled", "Abgebrochen");

    // Hinweise zum Netz
    public static string NoteHugeNetwork(int prefix) =>
        L.T($"Very large network (/{prefix}) – scanning your own /16. Enter a custom target below.",
            $"Sehr großes Netz (/{prefix}) – es wird das eigene /16 gescannt. Eigenes Ziel unten eintragen.");
    public static string NoteInvalidTarget(string target) =>
        L.T($"Invalid target “{target}” (allowed: /16 to /32).", $"Ungültiges Ziel „{target}“ (erlaubt: /16 bis /32).");
    public static string NoteLargeNetwork(int hosts) =>
        L.T($"Large network: {L.N(hosts)} addresses – the ping sweep takes about {hosts / 2000 + 3} s.",
            $"Großes Netz: {L.N(hosts)} Adressen – der Ping-Sweep dauert ca. {hosts / 2000 + 3} s.");
}
