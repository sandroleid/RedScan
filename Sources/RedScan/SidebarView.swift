import SwiftUI

struct SidebarView: View {
    @EnvironmentObject var scanner: NetScanner
    @EnvironmentObject var history: HistoryStore
    @EnvironmentObject var nav: SelectionState

    var body: some View {
        ScrollView {
            VStack(alignment: .leading, spacing: 18) {
                header
                tabs
                RadarView(active: scanner.isScanning, blips: scanner.devices.keys.filter { $0 != scanner.network?.ip })
                    .frame(height: 190)
                    .padding(.horizontal, 8)
                scanControls
                if scanner.arpBlocked { permissionHint }
                networkCard
                statsCard
                Spacer(minLength: 0)
            }
            .padding(18)
            .padding(.top, 18)
        }
        .background(
            ZStack {
                Theme.panel
                Theme.glow
            }
        )
    }

    private var header: some View {
        HStack(spacing: 10) {
            ZStack {
                RoundedRectangle(cornerRadius: 9, style: .continuous).fill(Theme.gradient)
                Image(systemName: "dot.radiowaves.left.and.right").font(.system(size: 16, weight: .bold)).foregroundStyle(.white)
            }
            .frame(width: 34, height: 34)
            .shadow(color: Theme.shadow(0.6), radius: 8)
            VStack(alignment: .leading, spacing: 1) {
                Text("RedScan").font(.system(size: 19, weight: .heavy, design: .rounded))
                Text(Tx.appSubtitle).font(.system(size: 11)).foregroundStyle(Theme.dim)
            }
        }
    }

    private var tabs: some View {
        HStack(spacing: 6) {
            tabButton(.devices, Tx.devices, "square.grid.2x2.fill", badge: scanner.devices.count)
            tabButton(.history, Tx.history, "clock.arrow.circlepath", badge: history.newInLastScan.count, highlight: !history.newInLastScan.isEmpty)
            settingsTab
        }
        .segmentContainer()
    }

    /// Einstellungen: nur Zahnrad (passt in beiden Sprachen), Name für VoiceOver und Tooltip.
    private var settingsTab: some View {
        let active = nav.tab == .settings
        return Button { withAnimation(.snappy) { nav.tab = .settings } } label: {
            Image(systemName: "gearshape.fill").font(.system(size: 12))
                .frame(width: 34)
                .padding(.vertical, 7)
                .foregroundStyle(active ? Color.white : Theme.dim)
                .background(RoundedRectangle(cornerRadius: 9, style: .continuous).fill(active ? AnyShapeStyle(Theme.gradient) : AnyShapeStyle(Color.clear)))
                .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .help(Tx.settings)
        .accessibilityLabel(Tx.settings)
    }

    private func tabButton(_ tab: SelectionState.Tab, _ title: String, _ icon: String, badge: Int, highlight: Bool = false) -> some View {
        let active = nav.tab == tab
        return Button { withAnimation(.snappy) { nav.tab = tab } } label: {
            HStack(spacing: 6) {
                Image(systemName: icon).font(.system(size: 11))
                Text(title).font(.system(size: 12, weight: .semibold))
                if badge > 0 {
                    Text("\(badge)").font(.system(size: 10, weight: .bold))
                        .padding(.horizontal, 5).padding(.vertical, 1)
                        .background(Capsule().fill(highlight ? Color.white.opacity(active ? 0.3 : 0) : (active ? Color.black.opacity(0.25) : Theme.insetSoft)))
                        .background(Capsule().fill(highlight && !active ? Theme.red : .clear))
                }
            }
            .frame(maxWidth: .infinity)
            .padding(.vertical, 7)
            .foregroundStyle(active ? Color.white : Theme.dim)
            .background(RoundedRectangle(cornerRadius: 9, style: .continuous).fill(active ? AnyShapeStyle(Theme.gradient) : AnyShapeStyle(Color.clear)))
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
    }

    private var scanControls: some View {
        VStack(alignment: .leading, spacing: 10) {
            if scanner.isScanning {
                Button { scanner.cancel() } label: {
                    Label(Tx.cancelScan, systemImage: "stop.fill")
                }
                .buttonStyle(RedButtonStyle(prominent: false))
            } else {
                Button { scanner.start() } label: {
                    Label(scanner.lastScan == nil ? Tx.scanNetwork : Tx.rescan, systemImage: "antenna.radiowaves.left.and.right")
                }
                .buttonStyle(RedButtonStyle())
                .keyboardShortcut("r", modifiers: .command)
            }

            VStack(alignment: .leading, spacing: 6) {
                ProgressView(value: scanner.progress)
                    .progressViewStyle(.linear)
                    .tint(Theme.red)
                Text(scanner.phase)
                    .font(.system(size: 11))
                    .foregroundStyle(Theme.dim)
                    .lineLimit(2)
                if let d = scanner.scanDuration, !scanner.isScanning {
                    Text(tr("Duration: ", "Dauer: ") + d.formatted(.number.precision(.fractionLength(1)).locale(Lang.locale)) + " s").font(.system(size: 10)).foregroundStyle(Theme.faint)
                }
            }

            HStack(spacing: 6) {
                Image(systemName: "scope").foregroundStyle(Theme.redBright).font(.system(size: 11))
                TextField(scanner.network?.cidr ?? tr("e.g. 192.168.1.0/24", "z. B. 192.168.1.0/24"), text: $scanner.customTarget)
                    .textFieldStyle(.plain)
                    .font(.system(size: 12, design: .monospaced))
                    .onSubmit { scanner.refreshNetwork() }
            }
            .padding(8)
            .background(RoundedRectangle(cornerRadius: 8).fill(Theme.inset))
            .overlay(RoundedRectangle(cornerRadius: 8).stroke(Theme.stroke))
            .help(tr("Optional: custom target as CIDR, e.g. 192.168.0.0/23. Empty = automatic.", "Optional: eigenes Ziel als CIDR, z. B. 192.168.0.0/23. Leer = automatisch."))
        }
    }

    private var networkCard: some View {
        VStack(alignment: .leading, spacing: 8) {
            HStack {
                Text(Tx.networkSection).font(.system(size: 10, weight: .bold)).tracking(1.2).foregroundStyle(Theme.redBright)
                Spacer()
                Button { scanner.refreshNetwork() } label: { Image(systemName: "arrow.clockwise") }
                    .buttonStyle(.plain).foregroundStyle(Theme.dim).help(tr("Detect network again", "Netzwerk neu erkennen"))
            }
            if let n = scanner.network {
                kv("Interface", n.interface)
                if let s = n.ssid { kv(tr("Wi-Fi", "WLAN"), s) }
                kv(tr("Your IP", "Eigene IP"), n.ip, mono: true)
                kv("MAC", n.mac, mono: true)
                kv(tr("Subnet", "Subnetz"), "\(n.cidr)", mono: true)
                kv(tr("Mask", "Maske"), n.netmask, mono: true)
                kv("Gateway", n.gateway, mono: true)
                kv("DNS", n.dns.prefix(3).joined(separator: "\n"), mono: true)
                kv("Hosts", Tx.addresses(n.hosts.count))
                HStack(alignment: .top) {
                    Text(tr("Public IP", "Öffentl. IP")).font(.system(size: 11)).foregroundStyle(Theme.dim).frame(width: 74, alignment: .leading)
                    if let p = scanner.publicIP ?? (scanner.publicIPFailed ? tr("unavailable", "nicht erreichbar") : nil) {
                        Text(p).font(.system(size: 11, design: .monospaced)).textSelection(.enabled)
                    } else {
                        Button(scanner.loadingPublicIP ? tr("Loading …", "Lädt …") : tr("Fetch", "Abrufen")) { scanner.fetchPublicIP() }
                            .buttonStyle(.plain).font(.system(size: 11, weight: .semibold)).foregroundStyle(Theme.redBright)
                    }
                }
                if let note = n.note {
                    Text(note.text).font(.system(size: 10)).foregroundStyle(Theme.redBright).padding(.top, 2)
                }
            } else {
                Text(tr("No active network", "Kein aktives Netzwerk")).font(.system(size: 12)).foregroundStyle(Theme.dim)
            }
        }
        .cardStyle()
    }

    private var permissionHint: some View {
        VStack(alignment: .leading, spacing: 8) {
            Label(Tx.accessLimited, systemImage: "exclamationmark.triangle.fill")
                .font(.system(size: 12, weight: .bold)).foregroundStyle(Theme.redBright)
            Text(tr("macOS hides the ARP table. MAC addresses and vendors are missing, and devices that block ping are not found. Allow RedScan to access the local network, then scan again.",
                    "macOS blendet die ARP-Tabelle aus. Dadurch fehlen MAC-Adressen und Hersteller, und Geräte, die Ping blockieren, werden nicht gefunden. Erlaube RedScan den Zugriff auf das lokale Netzwerk und scanne danach erneut."))
                .font(.system(size: 11)).foregroundStyle(Theme.dim).fixedSize(horizontal: false, vertical: true)
            Button(tr("Open System Settings", "Systemeinstellungen öffnen")) { scanner.openLocalNetworkSettings() }
                .buttonStyle(RedButtonStyle(prominent: false))
        }
        .padding(12)
        .background(RoundedRectangle(cornerRadius: 12, style: .continuous).fill(Theme.tint(0.12)))
        .overlay(RoundedRectangle(cornerRadius: 12, style: .continuous).stroke(Theme.red.opacity(0.45)))
    }

    private var statsCard: some View {
        HStack(spacing: 8) {
            stat("\(scanner.devices.count)", Tx.devices)
            stat("\(scanner.totalOpenPorts)", "Ports")
            stat("\(scanner.totalServices)", Tx.services)
        }
    }

    private func stat(_ value: String, _ label: String) -> some View {
        VStack(spacing: 2) {
            Text(value).font(.system(size: 20, weight: .bold, design: .rounded)).foregroundStyle(Theme.redBright)
                .contentTransition(.numericText())
            Text(label).font(.system(size: 10)).foregroundStyle(Theme.dim)
        }
        .frame(maxWidth: .infinity)
        .padding(.vertical, 10)
        .background(RoundedRectangle(cornerRadius: 12, style: .continuous).fill(Theme.card))
        .overlay(RoundedRectangle(cornerRadius: 12, style: .continuous).stroke(Theme.stroke))
    }

    @ViewBuilder
    private func kv(_ k: String, _ v: String?, mono: Bool = false) -> some View {
        if let v, !v.isEmpty {
            HStack(alignment: .top) {
                Text(k).font(.system(size: 11)).foregroundStyle(Theme.dim).frame(width: 74, alignment: .leading)
                Text(v).font(.system(size: 11, design: mono ? .monospaced : .default)).textSelection(.enabled)
                Spacer(minLength: 0)
            }
        }
    }
}
