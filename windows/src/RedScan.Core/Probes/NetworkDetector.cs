using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace RedScan.Core.Probes;

public static class NetworkDetector
{
    public static NetworkInfo? Detect(string? customCidr = null)
    {
        NetworkInterface? chosen = null;
        UnicastIPAddressInformation? chosenAddr = null;

        foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (ni.OperationalStatus != OperationalStatus.Up) continue;
            if (ni.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;
            var props = ni.GetIPProperties();
            if (props.GatewayAddresses.All(g => g.Address.AddressFamily != AddressFamily.InterNetwork)) continue;
            var addr = props.UnicastAddresses.FirstOrDefault(u =>
                u.Address.AddressFamily == AddressFamily.InterNetwork && u.IPv4Mask != null && !IsApipa(u.Address));
            if (addr is null) continue;
            // Kabel bevorzugen, sonst erstes brauchbares Interface
            if (chosen is null || (ni.NetworkInterfaceType == NetworkInterfaceType.Ethernet && !IsWireless(ni)))
            {
                chosen = ni;
                chosenAddr = addr;
            }
        }

        if (chosen is null || chosenAddr is null) return null;
        var p = chosen.GetIPProperties();

        uint ip = IPv4.ToUInt32(chosenAddr.Address.ToString())!.Value;
        uint mask = IPv4.ToUInt32(chosenAddr.IPv4Mask!.ToString())!.Value;
        int prefix = IPv4.PrefixLength(mask);
        string cidr = $"{IPv4.ToString(ip & mask)}/{prefix}";
        string? note = null;

        if (prefix < 16)
        {
            cidr = $"{IPv4.ToString(ip & 0xFFFF0000)}/16";
            note = $"Sehr großes Netz (/{prefix}) – es wird das eigene /16 gescannt. Eigenes Ziel unten eintragen.";
        }

        if (!string.IsNullOrWhiteSpace(customCidr))
        {
            if (IPv4.Hosts(customCidr.Trim()) != null) { cidr = customCidr.Trim(); note = null; }
            else note = $"Ungültiges Ziel „{customCidr.Trim()}“ (erlaubt: /16 bis /32).";
        }

        var hosts = IPv4.Hosts(cidr) ?? new List<string>();
        if (note is null && hosts.Count > 1024)
            note = $"Großes Netz: {hosts.Count:N0} Adressen – der Ping-Sweep dauert ca. {hosts.Count / 2000 + 3} s.";

        var gw = p.GatewayAddresses.FirstOrDefault(g => g.Address.AddressFamily == AddressFamily.InterNetwork)?.Address.ToString();
        var dns = p.DnsAddresses.Where(a => a.AddressFamily == AddressFamily.InterNetwork).Select(a => a.ToString()).Distinct().ToList();
        // Linux mit systemd-resolved: /etc/resolv.conf nennt nur den lokalen Stub 127.0.0.53 → echte Server erfragen
        if (OperatingSystem.IsLinux() && (dns.Count == 0 || dns.All(d => d.StartsWith("127."))))
        {
            var real = ResolvectlDns(chosen.Name);
            if (real.Count > 0) dns = real;
        }
        var macBytes = chosen.GetPhysicalAddress().GetAddressBytes();
        var mac = macBytes.Length == 6 ? IPv4.MacFromBytes(macBytes) : null;

        return new NetworkInfo
        {
            Interface = chosen.Name,
            Ip = IPv4.ToString(ip),
            Netmask = IPv4.ToString(mask),
            Prefix = prefix,
            Mac = mac,
            Gateway = gw,
            Dns = dns,
            Ssid = IsWireless(chosen) ? (OperatingSystem.IsLinux() ? LinuxWifiSsid(chosen.Name) : WifiSsid()) : null,
            Cidr = cidr,
            Hosts = hosts,
            Note = note
        };
    }

    private static bool IsApipa(IPAddress a)
    {
        var b = a.GetAddressBytes();
        return b[0] == 169 && b[1] == 254;
    }

    /// <summary>WLAN-Interface? Linux meldet WLAN als Ethernet – dort zeigt /sys/class/net/&lt;if&gt;/wireless es an.</summary>
    private static bool IsWireless(NetworkInterface ni)
    {
        if (ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) return true;
        if (!OperatingSystem.IsLinux()) return false;
        try { return Directory.Exists($"/sys/class/net/{ni.Name}/wireless") || Directory.Exists($"/sys/class/net/{ni.Name}/phy80211"); }
        catch { return false; }
    }

    private static string? Run(string file, string args, int timeoutMs = 2000)
    {
        try
        {
            var psi = new ProcessStartInfo(file, args)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi);
            if (proc is null) return null;
            var output = proc.StandardOutput.ReadToEndAsync();
            if (!proc.WaitForExit(timeoutMs)) { try { proc.Kill(); } catch { } return null; }
            return output.Result;
        }
        catch { return null; }
    }

    /// <summary>SSID unter Linux: NetworkManager (nmcli), sonst iwgetid bzw. iw.</summary>
    private static string? LinuxWifiSsid(string iface)
    {
        var nm = ParseNmcliSsid(Run("nmcli", "-t -f active,ssid,device dev wifi list --rescan no") ?? "", iface);
        if (!string.IsNullOrEmpty(nm)) return nm;
        var iwget = Run("iwgetid", $"{iface} -r")?.Trim();
        if (!string.IsNullOrEmpty(iwget)) return iwget;
        var iw = Run("iw", $"dev {iface} link");
        if (iw != null)
        {
            var m = Regex.Match(iw, @"^\s*SSID:\s*(.+)$", RegexOptions.Multiline);
            if (m.Success) return m.Groups[1].Value.Trim();
        }
        return null;
    }

    /// <summary>Aus "nmcli -t -f active,ssid,device dev wifi" die aktive SSID (für das Interface) lesen.
    /// Doppelpunkte in der SSID sind von nmcli als "\:" maskiert.</summary>
    public static string? ParseNmcliSsid(string output, string? iface = null)
    {
        string? any = null;
        foreach (var raw in output.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            var parts = Regex.Split(line, @"(?<!\\):").Select(x => x.Replace("\\:", ":")).ToArray();
            if (parts.Length < 2) continue;
            if (!parts[0].Equals("yes", StringComparison.OrdinalIgnoreCase) && !parts[0].Equals("ja", StringComparison.OrdinalIgnoreCase)) continue;
            var ssid = parts[1];
            if (string.IsNullOrEmpty(ssid)) continue;
            if (iface == null || parts.Length < 3 || parts[2] == iface) return ssid;
            any ??= ssid;
        }
        return any;
    }

    /// <summary>DNS-Server eines Interfaces über systemd-resolved ("resolvectl dns &lt;if&gt;").</summary>
    private static List<string> ResolvectlDns(string iface)
    {
        var output = Run("resolvectl", $"dns {iface}") ?? "";
        var list = ParseResolvectlDns(output);
        if (list.Count == 0) list = ParseResolvectlDns(Run("resolvectl", "dns") ?? "");
        return list;
    }

    public static List<string> ParseResolvectlDns(string output) =>
        Regex.Matches(output, @"\b(\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3})\b")
             .Select(m => m.Groups[1].Value)
             .Where(ip => IPv4.ToUInt32(ip) != null && !ip.StartsWith("127."))
             .Distinct()
             .ToList();

    private static string? WifiSsid()
    {
        try
        {
            var psi = new ProcessStartInfo("netsh", "wlan show interfaces")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi);
            if (proc is null) return null;
            string output = proc.StandardOutput.ReadToEnd();
            proc.WaitForExit(2000);
            var m = Regex.Match(output, @"^\s*SSID\s*:\s*(.+)$", RegexOptions.Multiline);
            return m.Success ? m.Groups[1].Value.Trim() : null;
        }
        catch { return null; }
    }
}
