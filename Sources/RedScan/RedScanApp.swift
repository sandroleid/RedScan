import SwiftUI
import AppKit

/// Gemeinsame App-Zustände – auch für den AppDelegate erreichbar (Scan-Start ohne Fenster, CI).
@MainActor
enum AppModel {
    static let history = HistoryStore()
    static let scanner = NetScanner(history: history)
    static let nav = SelectionState()
    static let appearance = AppearanceStore()
    static let language = LanguageStore()

    /// Wurzelansicht mit allen Umgebungsobjekten (für die Szene und ein ggf. selbst erzeugtes Fenster).
    static func rootView() -> some View {
        RootView()
            .environmentObject(scanner)
            .environmentObject(history)
            .environmentObject(nav)
            .environmentObject(appearance)
            .environmentObject(language)
    }
}

struct RootView: View {
    @EnvironmentObject var appearance: AppearanceStore
    @EnvironmentObject var language: LanguageStore

    var body: some View {
        ContentView()
            // Alle Texte werden beim Aufbau übersetzt: nach einem Sprachwechsel die Ansicht neu erzeugen
            .id(language.language)
            .frame(minWidth: 1080, minHeight: 680)
            .preferredColorScheme(appearance.mode.colorScheme)
            .foregroundStyle(Theme.text)
            .tint(Theme.red)
            .onAppear { appearance.apply() }
    }
}

@main
struct RedScanApp: App {
    @NSApplicationDelegateAdaptor(AppDelegate.self) var appDelegate
    @ObservedObject private var scanner = AppModel.scanner
    @ObservedObject private var nav = AppModel.nav
    @ObservedObject private var language = AppModel.language

    var body: some Scene {
        WindowGroup("RedScan", id: "main") {
            AppModel.rootView()
        }
        .windowStyle(.hiddenTitleBar)
        .defaultSize(width: 1400, height: 860)
        .commands {
            CommandGroup(replacing: .newItem) {}
            // ⌘, öffnet wie in jeder Mac-App die Einstellungen
            CommandGroup(replacing: .appSettings) {
                Button(tr("Settings …", "Einstellungen …")) { nav.tab = .settings }.keyboardShortcut(",")
            }
            CommandMenu("Scan") {
                Button(Tx.scanNetwork) { scanner.start() }.keyboardShortcut("r")
                Button(tr("Cancel", "Abbrechen")) { scanner.cancel() }.keyboardShortcut(".")
                Divider()
                Button(Tx.devices) { nav.tab = .devices }.keyboardShortcut("1")
                Button(Tx.history) { nav.tab = .history }.keyboardShortcut("2")
                Button(Tx.settings) { nav.tab = .settings }.keyboardShortcut("3")
                Divider()
                Button(Tx.exportJSON) { scanner.exportJSON() }.keyboardShortcut("e")
                Button(Tx.exportCSV) { scanner.exportCSV() }
            }
        }
    }
}

final class AppDelegate: NSObject, NSApplicationDelegate {
    private var activity: NSObjectProtocol?
    private var fallbackWindow: NSWindow?

    func applicationWillFinishLaunching(_ notification: Notification) {
        setvbuf(stdout, nil, _IOLBF, 0) // Ausgaben sofort sichtbar (CI-Log)
        // Für CI: wirksame Darstellung ausgeben und beenden (prüft Speicherung und --theme)
        if CommandLine.arguments.contains("--print-appearance") {
            print("appearance=\(Appearance.effectiveAtLaunch.rawValue) stored=\(UserDefaults.standard.string(forKey: Appearance.defaultsKey) ?? "-")")
            exit(0)
        }
        // Für CI: wirksame Sprache ausgeben und beenden (prüft Standard Englisch, Speicherung und --lang)
        if CommandLine.arguments.contains("--print-language") {
            print("language=\(AppLanguage.effectiveAtLaunch.rawValue) stored=\(UserDefaults.standard.string(forKey: AppLanguage.defaultsKey) ?? "-")")
            exit(0)
        }
        NSApp.appearance = Appearance.effectiveAtLaunch.nsAppearance
        // Autoscan/CI: kein App Nap, sonst laufen Timer im Hintergrund stark verzögert
        if CICapture.enabled || CommandLine.arguments.contains("--autoscan") {
            activity = ProcessInfo.processInfo.beginActivity(options: [.userInitiated, .idleSystemSleepDisabled], reason: "RedScan Autoscan/CI")
        }
    }

    func applicationDidFinishLaunching(_ notification: Notification) {
        raiseFileLimit()
        NSApp.setActivationPolicy(.regular)
        NSApp.activate(ignoringOtherApps: true)
        let scanner = AppModel.scanner
        let autoscan = CommandLine.arguments.contains("--autoscan")
        // Scan unabhängig davon starten, ob schon ein Fenster da ist
        if autoscan {
            Task { @MainActor in scanner.start() }
        }
        guard CICapture.enabled else { return }
        print("Gestartet, Darstellung \(Appearance.effectiveAtLaunch.rawValue), Sprache \(Lang.current.rawValue), Fenster: \(NSApp.windows.count)")
        Task { @MainActor in
            try? await Task.sleep(nanoseconds: 2_000_000_000)
            self.ensureWindow()
            // Warten, bis der Scan fertig ist (ohne --autoscan sofort), dann Bilder vorbereiten
            while autoscan && (scanner.isScanning || scanner.lastScan == nil) {
                try? await Task.sleep(nanoseconds: 500_000_000)
            }
            self.ensureWindow()
            CICapture.run(scanner: scanner, selection: AppModel.nav, appearance: AppModel.appearance, language: AppModel.language)
        }
    }

    /// Falls SwiftUI (noch) kein Fenster geöffnet hat, selbst eins erzeugen.
    @MainActor
    private func ensureWindow() {
        if let w = CICapture.mainWindow {
            w.makeKeyAndOrderFront(nil)
            NSApp.activate(ignoringOtherApps: true)
            return
        }
        let w = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 1400, height: 860),
                         styleMask: [.titled, .closable, .miniaturizable, .resizable, .fullSizeContentView],
                         backing: .buffered, defer: false)
        w.titlebarAppearsTransparent = true
        w.titleVisibility = .hidden
        w.title = "RedScan"
        w.isReleasedWhenClosed = false
        w.contentView = NSHostingView(rootView: AppModel.rootView())
        w.center()
        w.makeKeyAndOrderFront(nil)
        NSApp.activate(ignoringOtherApps: true)
        fallbackWindow = w
        print("Kein Fenster von SwiftUI – Fenster selbst geöffnet")
    }

    func applicationShouldTerminateAfterLastWindowClosed(_ sender: NSApplication) -> Bool { true }
}

struct ContentView: View {
    @EnvironmentObject var scanner: NetScanner
    @EnvironmentObject var sel: SelectionState

    var body: some View {
        HStack(spacing: 0) {
            SidebarView().frame(width: 290)
            Rectangle().fill(Theme.stroke).frame(width: 1)
            switch sel.tab {
            case .devices:
                DevicesView(selection: $sel.ip)
                if let ip = sel.ip, let d = scanner.devices[ip] {
                    Rectangle().fill(Theme.stroke).frame(width: 1)
                    DetailView(device: d) { withAnimation(.snappy) { sel.ip = nil } }
                        .frame(width: 400)
                        .transition(.move(edge: .trailing).combined(with: .opacity))
                }
            case .history:
                HistoryView()
            case .settings:
                SettingsView()
            }
        }
        .background(Theme.bg)
        .ignoresSafeArea()
        .overlay(alignment: .bottom) {
            if let t = scanner.toast {
                Label(t, systemImage: "power")
                    .font(.system(size: 12.5, weight: .semibold))
                    .foregroundStyle(.white)
                    .padding(.horizontal, 16).padding(.vertical, 10)
                    .background(Capsule().fill(Theme.gradient))
                    .shadow(color: Theme.shadow(0.5), radius: 14, y: 4)
                    .padding(.bottom, 24)
                    .transition(.move(edge: .bottom).combined(with: .opacity))
            }
        }
        .animation(.snappy, value: scanner.toast)
        .onAppear {
            if CICapture.enabled { print("Hauptansicht erschienen") }
        }
        .onChange(of: scanner.isScanning) { _, scanning in
            if scanning, let s = sel.ip, scanner.devices[s] == nil { sel.ip = nil }
        }
    }
}

/// Für CI: `--ci-capture` bereitet nach dem Scan das Fenster für Screenshots vor und meldet im Log,
/// wann `screencapture -l <Fenster-ID>` ein Bild machen kann (Geräte mit Detailansicht, dann die Einstellungen).
@MainActor
enum CICapture {
    static var enabled: Bool { CommandLine.arguments.contains("--ci-capture") }
    private static var done = false

    /// `--switch-appearance light|dark`: vorher live umschalten (wie ein Klick im Umschalter, wird gespeichert).
    static var switchTo: Appearance? {
        let args = CommandLine.arguments
        guard let i = args.firstIndex(of: "--switch-appearance"), i + 1 < args.count else { return nil }
        return Appearance(rawValue: args[i + 1].lowercased())
    }

    static var mainWindow: NSWindow? {
        NSApp.windows.first { $0.isVisible && $0.contentView != nil && !($0 is NSPanel) && $0.frame.width > 600 }
    }

    /// `--switch-language en|de`: vorher live umschalten (wie ein Klick in den Einstellungen, wird gespeichert).
    static var switchLanguageTo: AppLanguage? {
        let args = CommandLine.arguments
        guard let i = args.firstIndex(of: "--switch-language"), i + 1 < args.count else { return nil }
        return AppLanguage.parse(args[i + 1])
    }

    /// `--snapshot-dir <ordner>`: Fenster an jeder Marke selbst als PNG speichern (ohne Bildschirmaufnahme-Berechtigung).
    static var snapshotDir: String? {
        let args = CommandLine.arguments
        guard let i = args.firstIndex(of: "--snapshot-dir"), i + 1 < args.count else { return nil }
        return args[i + 1]
    }

    static func snapshot(_ win: NSWindow?, _ name: String) {
        guard let dir = snapshotDir, let view = win?.contentView,
              let rep = view.bitmapImageRepForCachingDisplay(in: view.bounds) else { return }
        view.cacheDisplay(in: view.bounds, to: rep)
        let url = URL(fileURLWithPath: dir).appendingPathComponent(name + ".png")
        try? rep.representation(using: .png, properties: [:])?.write(to: url)
        print("Snapshot: \(url.path)")
    }

    static func run(scanner: NetScanner, selection: SelectionState, appearance: AppearanceStore, language: LanguageStore) {
        guard enabled, !done else { return }
        done = true
        if let m = switchTo {
            appearance.select(m)
            print("Darstellung live umgeschaltet: \(m.rawValue)")
        }
        if let l = switchLanguageTo {
            language.select(l)
            print("Sprache live umgeschaltet: \(l.rawValue)")
        }
        // Detailansicht mit zeigen (Gateway bzw. erstes Gerät) und Fenster so groß wie möglich
        if selection.ip == nil {
            selection.ip = scanner.sortedDevices.first(where: \.isGateway)?.ip ?? scanner.sortedDevices.first?.ip
        }
        let win = mainWindow
        if let win, let screen = win.screen ?? NSScreen.main {
            // Der CI-Bildschirm ist klein (1024×768): Breite so wählen, dass Liste und Detailansicht Platz haben.
            // screencapture -l nimmt auch den Teil des Fensters auf, der über den Bildschirmrand ragt.
            let v = screen.visibleFrame
            win.setFrame(NSRect(x: v.minX, y: v.minY, width: max(v.width, 1440), height: v.height), display: true)
        }
        Task { @MainActor in
            try? await Task.sleep(nanoseconds: 2_000_000_000)
            print("Fenster-ID \(win?.windowNumber ?? 0) Größe \(win.map { "\(Int($0.frame.width))x\(Int($0.frame.height))" } ?? "-") Darstellung \(win?.effectiveAppearance.name.rawValue ?? "-")")
            snapshot(win, "geraete")
            print("BEREIT-OBEN")
            try? await Task.sleep(nanoseconds: 6_000_000_000)
            selection.tab = .settings
            try? await Task.sleep(nanoseconds: 2_000_000_000)
            snapshot(win, "einstellungen")
            print("BEREIT-EINSTELLUNGEN")
        }
    }
}
