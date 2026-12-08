import SwiftUI
import AppKit

/// Einstellungen: Sprache, Darstellung, Über RedScan – gleicher Aufbau wie unter Windows und Linux.
struct SettingsView: View {
    @EnvironmentObject var appearance: AppearanceStore
    @EnvironmentObject var language: LanguageStore

    var body: some View {
        VStack(alignment: .leading, spacing: 0) {
            toolbar
            ScrollView {
                VStack(alignment: .leading, spacing: 14) {
                    languageCard
                    appearanceCard
                    aboutCard
                }
                .frame(width: 560, alignment: .leading)
                .padding(.horizontal, 20)
                .padding(.bottom, 20)
                .frame(maxWidth: .infinity, alignment: .leading)
            }
        }
        .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .topLeading)
        .background(Theme.bg)
    }

    private var toolbar: some View {
        VStack(alignment: .leading, spacing: 2) {
            Text(Tx.settings).font(.system(size: 24, weight: .heavy, design: .rounded))
            Text(Tx.settingsSubtitle).font(.system(size: 11)).foregroundStyle(Theme.dim)
        }
        .padding(.horizontal, 20)
        .padding(.top, 26)
        .padding(.bottom, 12)
    }

    private func sectionLabel(_ text: String) -> some View {
        Text(text).font(.system(size: 10, weight: .bold)).tracking(1.2).foregroundStyle(Theme.redBright)
    }

    private func hint(_ text: String) -> some View {
        Text(text).font(.system(size: 11)).foregroundStyle(Theme.dim).fixedSize(horizontal: false, vertical: true)
    }

    private var languageCard: some View {
        VStack(alignment: .leading, spacing: 8) {
            sectionLabel(Tx.languageSection)
            hint(Tx.languageHint)
            HStack(spacing: 6) {
                languageButton(.en, Tx.english, "EN")
                languageButton(.de, Tx.german, "DE")
            }
            .segmentContainer()
            .padding(.top, 4)
        }
        .frame(maxWidth: .infinity, alignment: .leading)
        .cardStyle()
    }

    private func languageButton(_ l: AppLanguage, _ title: String, _ code: String) -> some View {
        Button { language.select(l) } label: {
            SegmentLabel(title: title, code: code, active: language.language == l)
        }
        .buttonStyle(.plain)
        .accessibilityLabel(title)
    }

    private var appearanceCard: some View {
        VStack(alignment: .leading, spacing: 8) {
            sectionLabel(Tx.appearanceSection)
            hint(Tx.appearanceHint)
            HStack(spacing: 6) {
                appearanceButton(.dark, Tx.dark, "moon.fill")
                appearanceButton(.light, Tx.light, "sun.max.fill")
            }
            .segmentContainer()
            .padding(.top, 4)
        }
        .frame(maxWidth: .infinity, alignment: .leading)
        .cardStyle()
    }

    private func appearanceButton(_ mode: Appearance, _ title: String, _ icon: String) -> some View {
        Button { withAnimation(.snappy) { appearance.select(mode) } } label: {
            SegmentLabel(title: title, icon: icon, active: appearance.mode == mode)
        }
        .buttonStyle(.plain)
        .accessibilityLabel(title)
    }

    private var aboutCard: some View {
        VStack(alignment: .leading, spacing: 8) {
            sectionLabel(Tx.aboutSection)
            row(Tx.version, Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String ?? "–")
            row(Tx.license, Tx.licenseName)
            row(Tx.website, Tx.websiteURL)
            row(Tx.dataFolder, Self.dataFolder, mono: true)
        }
        .frame(maxWidth: .infinity, alignment: .leading)
        .cardStyle()
    }

    /// Ordner von history.json (die Einstellungen liegen in den UserDefaults).
    static var dataFolder: String {
        FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
            .appendingPathComponent("RedScan", isDirectory: true).path
    }

    private func row(_ k: String, _ v: String, mono: Bool = false) -> some View {
        HStack(alignment: .top, spacing: 10) {
            Text(k).font(.system(size: 11.5)).foregroundStyle(Theme.dim).frame(width: 108, alignment: .leading)
            Text(v).font(.system(size: 12, design: mono ? .monospaced : .default)).textSelection(.enabled)
            Spacer(minLength: 0)
        }
    }
}
