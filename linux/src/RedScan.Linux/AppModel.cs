using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using RedScan.Core;

namespace RedScan.Linux;

/// <summary>Zustand und Logik ohne GTK – entspricht dem MainViewModel der Windows-Version.</summary>
public sealed class AppModel
{
    public Scanner Scanner { get; } = new();
    public HistoryStore History { get; } = new();
    private CancellationTokenSource? _cts;

    public string? SearchText { get; set; }
    public DeviceKind? KindFilter { get; set; }

    public bool IsScanning => Scanner.IsScanning;
    public string ScanButtonText => Scanner.IsScanning ? "Scan abbrechen" : "Netzwerk scannen";
    public int DeviceCount => Scanner.DeviceCount;
    public int TotalOpenPorts => Scanner.TotalOpenPorts;
    public int TotalServices => Scanner.TotalServices;
    public bool ArpBlocked => Scanner.ArpBlocked;

    /// <summary>IPs aller gefundenen Geräte (ohne eigenes Gerät) für das Radar – unabhängig vom Suchfilter.</summary>
    public IReadOnlyList<string> RadarBlips => Scanner.SortedDevices.Select(d => d.Ip).Where(ip => ip != Scanner.Network?.Ip).ToList();

    public string Subtitle
    {
        get
        {
            if (Scanner.DeviceCount == 0) return Scanner.IsScanning ? "Suche läuft …" : "Noch kein Scan durchgeführt";
            return $"{Scanner.DeviceCount} Geräte · {Scanner.Network?.Cidr}";
        }
    }

    public string HistoryCountText => $"{History.Known.Count} bekannte Geräte · {History.Scans.Count} Scans";

    public string HistoryTextFor(Device d)
    {
        var k = History.KnownFor(d);
        if (k is null) return "";
        return $"Zuerst {k.FirstSeen:dd.MM.yyyy HH:mm} · zuletzt {k.LastSeen:dd.MM.yyyy HH:mm} · {k.SeenCount}× gesehen";
    }

    // Netzwerk-Infos (Seitenleiste)
    public string NetInterface => Scanner.Network?.Interface ?? "–";
    public string NetSsid => Scanner.Network?.Ssid ?? "";
    public bool HasSsid => !string.IsNullOrEmpty(Scanner.Network?.Ssid);
    public string NetIp => Scanner.Network?.Ip ?? "–";
    public string NetMac => Scanner.Network?.Mac ?? "–";
    public string NetCidr => Scanner.Network?.Cidr ?? "–";
    public string NetGateway => Scanner.Network?.Gateway ?? "–";
    public string NetDns => Scanner.Network is { Dns.Count: > 0 } n ? string.Join(", ", n.Dns) : "–";
    public string NetHosts => Scanner.Network != null ? $"{Scanner.Network.Hosts.Count:N0} Adressen" : "–";
    public string NetNote => Scanner.Network?.Note ?? "";
    public bool HasNote => !string.IsNullOrEmpty(Scanner.Network?.Note);

    public async Task StartAsync()
    {
        if (Scanner.IsScanning) return;
        _cts = new CancellationTokenSource();
        try { await Scanner.RunAsync(_cts.Token); }
        catch (OperationCanceledException) { }
        catch (Exception ex) { Log.Write("Scan-Fehler: " + ex); }
        finally
        {
            if (Scanner.Network is { } net && Scanner.DeviceCount > 0)
                History.Record(Scanner.SortedDevices, net, Scanner.LastDurationSeconds);
        }
    }

    public void Cancel() => _cts?.Cancel();

    public IReadOnlyList<Device> Filtered()
    {
        IEnumerable<Device> q = Scanner.SortedDevices;
        if (KindFilter is { } k) q = q.Where(d => d.Kind == k);
        var s = (SearchText ?? "").Trim().ToLowerInvariant();
        if (s.Length > 0) q = q.Where(d => d.SearchBlob.Contains(s) || d.DisplayName.ToLowerInvariant().Contains(s));
        return q.ToList();
    }

    public static string CardState(Device d) =>
        string.Join("|", d.Kind, d.IsGateway, d.DisplayName, d.VendorDisplay, d.PortCountText, d.LatencyText,
            d.Mac, d.Vendor, d.Hostname, d.MdnsName, d.NetbiosName);

    public string DetailState(Device d) =>
        string.Join("|", CardState(d), d.OsGuess, d.DeepScanned, HistoryTextFor(d),
            string.Join(",", d.OpenPorts.Select(p => $"{p.Port}:{p.Service}:{p.Banner}")),
            string.Join(",", d.Services.Select(s => $"{s.Name}:{s.Type}")),
            string.Join(",", d.Http.Select(h => $"{h.Server}:{h.Title}")),
            string.Join(",", d.Upnp.Select(u => u.FriendlyName)));

    // Wake-on-LAN

    public string Wake(string? mac, string? name)
    {
        if (string.IsNullOrEmpty(mac)) return "Keine MAC-Adresse bekannt";
        var targets = new List<string>();
        if (Scanner.Network is { } net && WakeOnLan.Broadcast(net) is { } b) targets.Add(b);
        bool ok = WakeOnLan.Wake(mac!, targets);
        return ok ? $"Magic Packet an „{name}“ gesendet ({mac})" : $"Ungültige MAC-Adresse: {mac}";
    }

    // Export

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public string ToJson() => JsonSerializer.Serialize(Scanner.SortedDevices, JsonOpts);

    public string ToCsv()
    {
        static string Esc(string? s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
        var sb = new StringBuilder();
        sb.AppendLine("IP;Name;Typ;MAC;Hersteller;Hostname;mDNS;NetBIOS;OS;Latenz ms;Offene Ports;Dienste");
        foreach (var d in Scanner.SortedDevices)
            sb.AppendLine(string.Join(";", new[]
            {
                d.Ip, d.DisplayName, d.Kind.Label(), d.Mac, d.Vendor, d.Hostname, d.MdnsName, d.NetbiosName, d.OsGuess,
                d.LatencyMs?.ToString("F1"),
                string.Join(" ", d.OpenPorts.Select(p => p.Port)),
                string.Join(", ", d.Services.Select(s => s.TypeLabel))
            }.Select(Esc)));
        return sb.ToString();
    }
}
