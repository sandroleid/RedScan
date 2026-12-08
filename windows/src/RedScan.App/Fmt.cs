using Microsoft.UI.Xaml;
using RedScan.Core;

namespace RedScan.App;

/// <summary>Formatierungs-Hilfen für die x:Bind-Funktionsbindungen in XAML.</summary>
public static class Fmt
{
    public static string Glyph(DeviceKind k) => k.Glyph();
    public static string KindLabel(DeviceKind k) => k.Label();

    public static Visibility Vis(bool b) => b ? Visibility.Visible : Visibility.Collapsed;
    public static Visibility VisNot(bool b) => b ? Visibility.Collapsed : Visibility.Visible;
    public static Visibility VisIfText(string? s) => string.IsNullOrEmpty(s) ? Visibility.Collapsed : Visibility.Visible;

    public static string Vendor(Device d) =>
        d.Vendor ?? (d.RandomizedMac ? Tx.PrivateMac : Tx.VendorUnknown);

    public static string Ports(Device d) => d.OpenPorts.Count == 0 ? "–" : string.Join(" ", d.OpenPorts.Select(p => p.Port));
    public static int PortCount(Device d) => d.OpenPorts.Count;
    public static int ServiceCount(Device d) => d.Services.Count;

    public static string Latency(Device d) =>
        d.LatencyMs is null ? "" : d.LatencyMs < 1 ? "<1 ms" : $"{Math.Round(d.LatencyMs.Value)} ms";

    public static string PortLabel(OpenPort p) => p.ServiceLabel;
    public static string PortText(OpenPort p) => p.Port.ToString();
    public static Visibility BannerVis(OpenPort p) => VisIfText(p.Banner);

    public static string ServiceTitle(BonjourService s) => s.TypeLabel;
    public static string HttpUrl(HttpInfo h) => $"{(h.Tls ? "https" : "http")}://:{h.Port}";

    public static string KnownStatus(KnownDevice k) =>
        Tx.KnownStatus(k.LastSeen, k.SeenCount);
    public static string KnownSub(KnownDevice k) =>
        string.Join(" · ", new[] { k.Kind.Label(), k.Vendor }.Where(x => !string.IsNullOrEmpty(x)));
    public static string KnownMac(KnownDevice k) => k.Mac ?? Tx.NoMac;
    public static bool HasMac(KnownDevice k) => !string.IsNullOrEmpty(k.Mac);
    public static Visibility MacVis(KnownDevice k) => Vis(!string.IsNullOrEmpty(k.Mac));

    public static string ScanTitle(ScanRecord s) => s.Title;
    public static string ScanSub(ScanRecord s) =>
        s.Sub;
    public static string ScanChanges(ScanRecord s)
    {
        return s.ChangesText;
    }
    public static Visibility ScanChangesVis(ScanRecord s) => Vis(s.NewKeys.Count > 0 || s.GoneKeys.Count > 0);
}
