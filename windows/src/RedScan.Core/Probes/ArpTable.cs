using System.Runtime.InteropServices;

namespace RedScan.Core.Probes;

/// <summary>Liest die ARP-Tabelle: unter Windows über die IP-Helper-API (iphlpapi, GetIpNetTable),
/// unter Linux aus <c>/proc/net/arp</c>.</summary>
public static class ArpTable
{
    public readonly record struct Entry(string Ip, string Mac);

    [DllImport("iphlpapi.dll", SetLastError = true)]
    private static extern int GetIpNetTable(IntPtr pIpNetTable, ref int pdwSize, bool bOrder);

    private const int ERROR_INSUFFICIENT_BUFFER = 122;

    /// <summary>MACs, die für sehr viele IPs gleichzeitig auftauchen, gehören zu einem Router/Cloud-Netz,
    /// das ARP stellvertretend beantwortet (Proxy-ARP). Solche Einträge sind keine echten Geräte.</summary>
    public static HashSet<string> ProxyMacs(IEnumerable<Entry> entries, int threshold = 16) =>
        entries.GroupBy(e => e.Mac)
               .Where(g => g.Select(e => e.Ip).Distinct().Count() > threshold)
               .Select(g => g.Key)
               .ToHashSet();

    public static List<Entry> Read()
    {
        if (OperatingSystem.IsLinux())
        {
            try { return ParseProcNetArp(File.ReadAllText("/proc/net/arp")); }
            catch { return new List<Entry>(); }
        }
        return ReadWindows();
    }

    /// <summary>Wertet den Inhalt von /proc/net/arp aus (Spalten: IP, HW-Typ, Flags, MAC, Maske, Gerät).
    /// Unvollständige Einträge (Flags 0x0) und Broadcast/Multicast werden übersprungen.</summary>
    public static List<Entry> ParseProcNetArp(string content)
    {
        var result = new List<Entry>();
        foreach (var line in content.Split('\n').Skip(1))
        {
            var cols = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (cols.Length < 4) continue;
            if (IPv4.ToUInt32(cols[0]) is null) continue;
            if (cols[1] != "0x1") continue;                      // nur Ethernet
            if (!int.TryParse(cols[2].Replace("0x", ""), System.Globalization.NumberStyles.HexNumber, null, out var flags)) continue;
            if ((flags & 0x2) == 0) continue;                    // ATF_COM fehlt → unvollständig
            var mac = cols[3].ToUpperInvariant();
            if (!System.Text.RegularExpressions.Regex.IsMatch(mac, "^([0-9A-F]{2}:){5}[0-9A-F]{2}$")) continue;
            if (mac == "FF:FF:FF:FF:FF:FF" || mac == "00:00:00:00:00:00" || mac.StartsWith("01:00:5E")) continue;
            result.Add(new Entry(cols[0], mac));
        }
        return result;
    }

    private static List<Entry> ReadWindows()
    {
        var result = new List<Entry>();
        int size = 0;
        if (GetIpNetTable(IntPtr.Zero, ref size, false) != ERROR_INSUFFICIENT_BUFFER || size <= 0)
            return result;

        IntPtr buffer = Marshal.AllocHGlobal(size);
        try
        {
            if (GetIpNetTable(buffer, ref size, false) != 0) return result;
            int count = Marshal.ReadInt32(buffer);
            // MIB_IPNETROW: dwIndex(4) + dwPhysAddrLen(4) + bPhysAddr(8) + dwAddr(4) + dwType(4) = 24 Bytes
            const int rowSize = 24;
            IntPtr rowPtr = buffer + 4;
            for (int i = 0; i < count; i++)
            {
                int physLen = Marshal.ReadInt32(rowPtr + 4);
                var macBytes = new byte[8];
                Marshal.Copy(rowPtr + 8, macBytes, 0, 8);
                uint addr = (uint)Marshal.ReadInt32(rowPtr + 16);
                int type = Marshal.ReadInt32(rowPtr + 20);
                rowPtr += rowSize;

                if (physLen != 6) continue;          // nur Ethernet-MACs
                if (type == 2) continue;              // 2 = invalid
                var mac = IPv4.MacFromBytes(macBytes);
                if (mac == "FF:FF:FF:FF:FF:FF" || mac == "00:00:00:00:00:00" || mac.StartsWith("01:00:5E")) continue;
                result.Add(new Entry(IPv4.FromNetworkOrder(addr), mac));
            }
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
        return result;
    }
}
