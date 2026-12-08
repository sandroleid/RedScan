import Foundation
import SwiftUI

// MARK: - Sprache (Englisch/Deutsch)

/// Sprache der Oberfläche. Standard (frische Installation): Englisch.
/// Gleiche Texte wie `RedScan.Core/Localization.cs` (Windows/Linux).
enum AppLanguage: String, CaseIterable {
    case en, de

    static let defaultsKey = "language"

    /// "en"/"english" bzw. "de"/"deutsch"/"german" (Groß-/Kleinschreibung egal).
    static func parse(_ value: String?) -> AppLanguage? {
        switch value?.trimmingCharacters(in: .whitespaces).lowercased() {
        case "en", "english": return .en
        case "de", "deutsch", "german": return .de
        default: return nil
        }
    }

    /// `--lang en|de` (oder `--language`) überschreibt die gespeicherte Wahl nur für diesen Start.
    static var commandLineOverride: AppLanguage? {
        let args = CommandLine.arguments
        guard let i = args.firstIndex(where: { $0 == "--lang" || $0 == "--language" }), i + 1 < args.count else { return nil }
        return parse(args[i + 1])
    }

    /// Gespeicherte Wahl (UserDefaults `language`), Standard: Englisch.
    static var stored: AppLanguage { parse(UserDefaults.standard.string(forKey: defaultsKey)) ?? .en }

    static var effectiveAtLaunch: AppLanguage { commandLineOverride ?? stored }

    var locale: Locale { Locale(identifier: self == .de ? "de_DE" : "en_US") }
}

/// Aktuelle Sprache für `tr(_:_:)` – wird vom `LanguageStore` gesetzt.
enum Lang {
    static var current: AppLanguage = AppLanguage.effectiveAtLaunch
    static var locale: Locale { current.locale }
    static var isGerman: Bool { current == .de }
}

/// Englischer bzw. deutscher Text je nach aktueller Sprache.
func tr(_ en: String, _ de: String) -> String { Lang.isGerman ? de : en }

@MainActor
final class LanguageStore: ObservableObject {
    @Published private(set) var language: AppLanguage = Lang.current

    /// Vom Nutzer gewählt: sofort anwenden (Oberfläche baut sich neu auf) und speichern.
    func select(_ l: AppLanguage) {
        UserDefaults.standard.set(l.rawValue, forKey: AppLanguage.defaultsKey)
        guard l != language else { return }
        Lang.current = l
        language = l
    }
}

// MARK: - Formatierung in der App-Sprache

extension Int {
    /// Mit Tausendertrennzeichen der App-Sprache (1,024 bzw. 1.024).
    var localized: String { formatted(.number.locale(Lang.locale)) }
}

extension Date {
    func appFormatted(date: Date.FormatStyle.DateStyle, time: Date.FormatStyle.TimeStyle) -> String {
        formatted(Date.FormatStyle(date: date, time: time, locale: Lang.locale))
    }

    /// „vor 5 Minuten“ / „5 minutes ago“
    var appRelative: String {
        formatted(Date.RelativeFormatStyle(presentation: .named, locale: Lang.locale))
    }
}

// MARK: - Gemeinsame Texte (wie Tx in RedScan.Core)

enum Tx {
    static var appSubtitle: String { tr("Network Scanner", "Netzwerk-Scanner") }

    // Navigation
    static var devices: String { tr("Devices", "Geräte") }
    static var history: String { tr("History", "Verlauf") }
    static var settings: String { tr("Settings", "Einstellungen") }

    // Seitenleiste
    static var scanNetwork: String { tr("Scan network", "Netzwerk scannen") }
    static var rescan: String { tr("Scan again", "Erneut scannen") }
    static var cancelScan: String { tr("Cancel scan", "Scan abbrechen") }
    static var accessLimited: String { tr("Limited access", "Zugriff eingeschränkt") }
    static var networkSection: String { tr("NETWORK", "NETZWERK") }
    static var services: String { tr("Services", "Dienste") }
    static func addresses(_ n: Int) -> String { tr("\(n.localized) addresses", "\(n.localized) Adressen") }

    // Kopfzeile
    static var searching: String { tr("Searching …", "Suche läuft …") }
    static var noScanYet: String { tr("No scan yet", "Noch kein Scan durchgeführt") }
    static func deviceCount(_ n: Int) -> String { tr(n == 1 ? "1 device" : "\(n) devices", "\(n) Geräte") }
    static func historyCount(_ known: Int, _ scans: Int) -> String {
        tr("\(known) known devices · \(scans) scans", "\(known) bekannte Geräte · \(scans) Scans")
    }
    static var searchPlaceholder: String { tr("Search: IP, name, vendor, port …", "Suchen: IP, Name, Hersteller, Port …") }
    static var export: String { tr("Export", "Exportieren") }
    static var exportJSON: String { tr("Export as JSON …", "Als JSON exportieren …") }
    static var exportCSV: String { tr("Export as CSV …", "Als CSV exportieren …") }

    // Geräte
    static var vendorUnknown: String { tr("Unknown vendor", "Hersteller unbekannt") }
    static var privateMAC: String { tr("Private (random) MAC", "Private (zufällige) MAC") }
    static var wake: String { tr("Wake", "Aufwecken") }
    static var noMAC: String { tr("no MAC", "keine MAC") }
    static func newCount(_ n: Int) -> String { tr("+\(n) new", "+\(n) neu") }
    static func goneCount(_ n: Int) -> String { tr("−\(n) gone", "−\(n) weg") }
    static var new: String { tr("NEW", "NEU") }
    static var you: String { tr("You", "Du") }

    // Detail
    static var deepScan: String { tr("Deep scan", "Tiefenscan") }
    static var identitySection: String { tr("Identity", "Identität") }
    static var type: String { tr("Type", "Typ") }
    static var vendor: String { tr("Vendor", "Hersteller") }
    static var openPorts: String { tr("Open ports", "Offene Ports") }

    // Meldungen
    static func magicPacketSent(_ name: String, _ mac: String) -> String {
        tr("Magic packet sent to “\(name)” (\(mac))", "Magic Packet an „\(name)“ gesendet (\(mac))")
    }
    static func invalidMAC(_ mac: String) -> String { tr("Invalid MAC address: \(mac)", "Ungültige MAC-Adresse: \(mac)") }
    static var csvHeader: String {
        tr("IP;Name;Type;MAC;Vendor;Hostname;mDNS;NetBIOS;OS;Latency ms;Open ports;Services",
           "IP;Name;Typ;MAC;Hersteller;Hostname;mDNS;NetBIOS;OS;Latenz ms;Offene Ports;Dienste")
    }

    // Einstellungen
    static var settingsSubtitle: String { tr("Language, appearance and app info", "Sprache, Darstellung und App-Infos") }
    static var languageSection: String { tr("LANGUAGE", "SPRACHE") }
    static var languageHint: String { tr("Language of the user interface. Changes apply immediately.", "Sprache der Benutzeroberfläche. Änderungen wirken sofort.") }
    /// Sprachnamen stehen immer in der eigenen Sprache.
    static let english = "English"
    static let german = "Deutsch"
    static var appearanceSection: String { tr("APPEARANCE", "DARSTELLUNG") }
    static var appearanceHint: String { tr("Color scheme of the app.", "Farbschema der App.") }
    static var dark: String { tr("Dark", "Dunkel") }
    static var light: String { tr("Light", "Hell") }
    static var aboutSection: String { tr("ABOUT REDSCAN", "ÜBER REDSCAN") }
    static let version = "Version"
    static var license: String { tr("License", "Lizenz") }
    static let website = "Website"
    static var dataFolder: String { tr("Data folder", "Datenordner") }
    static let licenseName = "GPL-3.0"
    static let websiteURL = "https://github.com/sandroleid/RedScan"

    // Scan-Phasen
    static var phaseReady: String { tr("Ready", "Bereit") }
    static var phaseDetecting: String { tr("Detecting network …", "Netzwerk wird erkannt …") }
    static var phaseNoNetwork: String { tr("No active network found", "Kein aktives Netzwerk gefunden") }
    static func phasePingSweep(_ n: Int) -> String { tr("Ping sweep over \(n.localized) addresses …", "Ping-Sweep über \(n.localized) Adressen …") }
    static var phaseARP: String { tr("Reading ARP table …", "ARP-Tabelle wird ausgewertet …") }
    static var phaseNames: String { tr("Querying Bonjour, UPnP, NetBIOS & DNS …", "Bonjour, UPnP, NetBIOS & DNS werden abgefragt …") }
    static var phaseUPnP: String { tr("Loading UPnP device descriptions …", "UPnP-Gerätebeschreibungen werden geladen …") }
    static func phasePortScan(_ n: Int) -> String { tr("Port scan (\(n) ports per device) …", "Port-Scan (\(n) Ports pro Gerät) …") }
    static var phaseBanners: String { tr("Reading banners, web pages & certificates …", "Banner, Webseiten & Zertifikate werden gelesen …") }
    static func phaseDone(_ n: Int, new: Int) -> String {
        let base = tr(n == 1 ? "Done – 1 device found" : "Done – \(n) devices found", "Fertig – \(n) Geräte gefunden")
        return new > 0 ? base + tr(", \(new) new", ", \(new) neu") : base
    }
    static var phaseCancelled: String { tr("Cancelled", "Abgebrochen") }
}

/// Hinweis zum Netz – Text wird bei jedem Abruf in der aktuellen Sprache erzeugt.
enum NetworkNote: Hashable {
    case hugeNetwork(prefix: Int)
    case invalidTarget(String)
    case largeNetwork(hosts: Int)

    var text: String {
        switch self {
        case .hugeNetwork(let p):
            return tr("Very large network (/\(p)) – scanning your own /16. Enter a custom target below.",
                      "Sehr großes Netz (/\(p)) – es wird das eigene /16 gescannt. Eigenes Ziel unten eintragen.")
        case .invalidTarget(let t):
            return tr("Invalid target “\(t)” (allowed: /16 to /32).", "Ungültiges Ziel „\(t)“ (erlaubt: /16 bis /32).")
        case .largeNetwork(let n):
            return tr("Large network: \(n.localized) addresses – the ping sweep takes about \(n / 2000 + 3) s.",
                      "Großes Netz: \(n.localized) Adressen – der Ping-Sweep dauert ca. \(n / 2000 + 3) s.")
        }
    }
}
