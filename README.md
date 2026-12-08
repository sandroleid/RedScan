# RedScan

<p align="center">
  <img src="linux/packaging/icons/128x128/io.github.sandroleid.RedScan.png" width="96" alt="RedScan-Icon">
</p>

<p align="center">
  <a href="https://github.com/sandroleid/RedScan/releases/tag/v1.0.3"><img alt="macOS-Release" src="https://img.shields.io/github/v/release/sandroleid/RedScan?filter=v*&label=macOS&color=E82230"></a>
  <a href="https://github.com/sandroleid/RedScan/releases/tag/windows-v1.0.6"><img alt="Windows-Release" src="https://img.shields.io/github/v/release/sandroleid/RedScan?filter=windows-v*&label=Windows&color=E82230"></a>
  <a href="https://github.com/sandroleid/RedScan/releases/tag/linux-v1.0.0"><img alt="Linux-Release" src="https://img.shields.io/github/v/release/sandroleid/RedScan?filter=linux-v*&label=Linux&color=E82230"></a>
  <br>
  <img alt="macOS" src="https://img.shields.io/badge/macOS-14%2B-1D1012?logo=apple">
  <img alt="Windows" src="https://img.shields.io/badge/Windows-10%20%7C%2011-1D1012?logo=windows">
  <img alt="Linux" src="https://img.shields.io/badge/Linux-Fedora%20%7C%20Arch-1D1012?logo=linux&logoColor=white">
  <a href="LICENSE"><img alt="Lizenz" src="https://img.shields.io/badge/Lizenz-GPL--3.0-1D1012"></a>
</p>

**Netzwerk-Scanner für macOS, Windows und Linux – im roten Design.**
RedScan findet alle Geräte im lokalen Netz und sammelt so viele Informationen wie möglich: Hersteller, Namen, Modell,
Betriebssystem, offene Ports, Dienste, Webseiten und Zertifikate.

| Plattform | Technik | Ordner | Release-Tag |
|---|---|---|---|
| **macOS** | Swift / SwiftUI, ohne Abhängigkeiten | Stammverzeichnis | `v…` (z. B. `v1.0.2`) |
| **Windows** | C# / .NET 8, WinUI 3 | [`windows/`](windows/) | `windows-v…` (z. B. `windows-v1.0.0`) |
| **Linux** (Fedora, Arch) | C# / .NET 8, GTK 4 / libadwaita | [`linux/`](linux/) | `linux-v…` (z. B. `linux-v1.0.0`) |

## Screenshots

**Linux** (Fedora / Arch, GTK 4 + libadwaita) – Geräteansicht mit Detailbereich, dunkel und hell:

![RedScan unter Linux – dunkel](docs/screenshots/linux-dark.png)

| Hell | Verlauf |
|---|---|
| ![RedScan unter Linux – hell](docs/screenshots/linux-light.png) | ![RedScan unter Linux – Verlauf](docs/screenshots/linux-history.png) |

**macOS** (SwiftUI) – dunkel und hell:

| Dunkel | Hell |
|---|---|
| ![RedScan unter macOS – dunkel](docs/screenshots/macos-dark.png) | ![RedScan unter macOS – hell](docs/screenshots/macos-light.png) |

<sub>Die Screenshots stammen aus den automatischen Starttests (GitHub Actions): Dort scannt RedScan ein kleines
virtuelles Netz, deshalb erscheinen nur Gateway und das eigene Gerät.</sub>

## Funktionen (alle Plattformen)

- **Geräteerkennung** per Ping-Sweep und ARP-Tabelle (findet auch Geräte, die Ping blockieren), Netze bis /16
- **Hersteller** aus der MAC-Adresse (~58.000 Einträge), Erkennung privater/zufälliger MAC-Adressen
- **Namen** über mDNS/Bonjour, NetBIOS (Windows/Samba), Reverse-DNS und UPnP
- **Bonjour-Dienste** inkl. TXT-Daten (AirPlay, HomeKit, Drucker, Google Cast, Spotify Connect …) und Apple-Modellkennung
- **UPnP/SSDP**: Gerätename, Hersteller, Modell, Seriennummer, Admin-URL
- **Port-Scan** (~70 typische Ports, parallel) und **Tiefenscan** pro Gerät (Ports 1–1024 + bekannte Dienst-Ports)
- **Banner & Web**: SSH/FTP/MySQL-Versionen, HTTP-Server, Seitentitel, TLS-Zertifikat
- **Automatische Einordnung** als Smartphone, Router, Drucker, TV, NAS, Kamera, Smart-Home-Gerät … plus OS-Schätzung
- **Verlauf**: jeder Scan wird gespeichert, neue und verschwundene Geräte werden markiert, „zuerst/zuletzt gesehen“
- **Wake-on-LAN**: Geräte per Magic Packet aufwecken – auch offline Geräte aus dem Verlauf
- Suche, Detailansicht pro Gerät, **Export als JSON oder CSV**
- **Sprache**: Englisch (Standard) oder Deutsch – im Tab **Einstellungen** (Zahnrad) umschaltbar, wirkt sofort und wird gespeichert
- **Hell/Dunkel-Modus**: ebenfalls in den Einstellungen (Standard: Dunkel), wirkt sofort und wird gespeichert

## Installation

Alle Downloads findest du unter [Releases](https://github.com/sandroleid/RedScan/releases).

### macOS

1. Das neueste Release **RedScan-macOS** (Tag `v…`) öffnen, `RedScan-macOS-<Version>.zip` herunterladen und entpacken.
2. `RedScan.app` nach **Programme** ziehen.
3. Die App ist nicht von Apple notarisiert. Beim ersten Start daher **Rechtsklick → Öffnen** oder im Terminal:
   ```sh
   xattr -dr com.apple.quarantine /Applications/RedScan.app
   ```
4. Beim ersten Scan den Zugriff auf das **lokale Netzwerk erlauben**
   (oder später unter *Systemeinstellungen → Datenschutz & Sicherheit → Lokales Netzwerk*).
   Ohne diese Freigabe blendet macOS die ARP-Tabelle aus – dann fehlen MAC-Adressen und Hersteller.

Voraussetzung: macOS 14 (Sonoma) oder neuer, Apple Silicon.

### Windows

1. Das neueste Windows-Release (Tag `windows-v…`) öffnen und `RedScan-Setup-<Version>.exe` herunterladen.
2. Den Installer ausführen und die Windows-Abfrage (UAC) bestätigen. Installer und App sind nicht signiert:
   Zeigt **Windows SmartScreen** eine Warnung, „Weitere Informationen → Trotzdem ausführen“ wählen.
3. RedScan wird nach `C:\Program Files\RedScan` installiert und erscheint im **Startmenü**
   (Desktop-Verknüpfung optional). Die App ist self-contained – .NET oder das Windows App SDK müssen **nicht** installiert sein.
4. Fragt die **Windows-Firewall** nach, den Zugriff im **privaten Netzwerk** erlauben, damit Antworten der Geräte ankommen.

**Update:** Einfach den neuen Installer ausführen – die bestehende Installation wird ersetzt, Verlauf und Einstellungen bleiben erhalten.
**Deinstallieren:** *Einstellungen → Apps → Installierte Apps → RedScan → Deinstallieren* (oder Systemsteuerung → Programme).
Verlauf und Einstellungen in `%LOCALAPPDATA%\RedScan` bleiben dabei erhalten und können bei Bedarf von Hand gelöscht werden.

Ohne Installation (portable): `RedScan-Windows.zip` aus demselben Release entpacken und `RedScan.exe` starten.

Voraussetzung: Windows 10 (ab 1809) oder Windows 11, 64-Bit.

### Linux

**Fedora** – dnf lädt das Paket direkt von GitHub:

```sh
# x86_64 (normale PCs und Laptops)
sudo dnf install https://github.com/sandroleid/RedScan/releases/download/linux-v1.0.0/redscan-1.0.0-1.fc45.x86_64.rpm

# aarch64 / ARM (z. B. Fedora Asahi Remix auf Apple-Silicon-Macs, Raspberry Pi)
sudo dnf install https://github.com/sandroleid/RedScan/releases/download/linux-v1.0.0/redscan-1.0.0-1.fc45.aarch64.rpm
```

**Arch Linux** (x86_64):

```sh
sudo pacman -U https://github.com/sandroleid/RedScan/releases/download/linux-v1.0.0/redscan-bin-1.0.0-1-x86_64.pkg.tar.zst
```

oder aus dem AUR: `yay -S redscan-bin`

**Andere Distributionen:** [`RedScan-Linux-1.0.0-x86_64.tar.gz`](https://github.com/sandroleid/RedScan/releases/download/linux-v1.0.0/RedScan-Linux-1.0.0-x86_64.tar.gz) bzw.
[`RedScan-Linux-1.0.0-aarch64.tar.gz`](https://github.com/sandroleid/RedScan/releases/download/linux-v1.0.0/RedScan-Linux-1.0.0-aarch64.tar.gz) (ARM) entpacken und `usr/bin/redscan` starten.

Die Architektur zeigt `uname -m` (`x86_64` oder `aarch64`). Die Pakete bringen .NET mit; GTK 4, libadwaita & Co. installiert der Paketmanager. Details in [`linux/README.md`](linux/README.md).

## Bedienung

| Aktion | macOS | Windows | Linux |
|---|---|---|---|
| Netzwerk scannen | ⌘R oder Button „Netzwerk scannen“ | Button „Netzwerk scannen“ | Strg+R oder Button |
| Scan abbrechen | ⌘. | Button „Scan abbrechen“ | Strg+. oder Button |
| Geräte / Verlauf / Einstellungen | ⌘1 / ⌘2 / ⌘3 (Einstellungen auch ⌘,) | Tabs in der Seitenleiste (Zahnrad = Einstellungen) | Strg+1 / Strg+2 / Strg+3 (Einstellungen auch Strg+,) |
| Export | ⌘E (JSON), Menü „Scan“ (CSV) | Export-Button oben rechts | Strg+E (JSON), Strg+Umschalt+E (CSV), Export-Button |
| Eigenes Ziel scannen | CIDR ins Feld „Ziel“ eintragen, z. B. `192.168.1.0/24` | ebenso | ebenso |
| Sprache, Hell/Dunkel | Tab „Einstellungen“ (Zahnrad) | ebenso | ebenso |

Der Verlauf wird lokal gespeichert:
macOS unter `~/Library/Application Support/RedScan/history.json`,
Windows unter `%LOCALAPPDATA%\RedScan\history.json`,
Linux unter `~/.local/share/RedScan/history.json`.
Sprache und Darstellung merkt sich macOS in den App-Einstellungen (UserDefaults, Schlüssel `language` und `appearance`),
Windows in `%LOCALAPPDATA%\RedScan\settings.json`, Linux in `~/.local/share/RedScan/settings.json` (`{ "language": "en", "theme": "dark" }`).
Ohne gespeicherte Wahl startet RedScan auf Englisch und dunkel. Beim Start lassen sich beide einmalig überschreiben:
`--lang en|de` bzw. `--theme light|dark`.

## Selbst bauen

### macOS

Benötigt nur die Xcode Command Line Tools (`xcode-select --install`), kein volles Xcode:

```sh
git clone https://github.com/sandroleid/RedScan.git
cd RedScan
./build.sh
open build/RedScan.app
```

Scan ohne Oberfläche starten und als JSON speichern:

```sh
open -a RedScan --args --autoscan --dump ~/Desktop/scan.json
```

### Windows

Benötigt das **.NET 8 SDK** und **Visual Studio 2022** mit der Workload „.NET-Desktopentwicklung“
(die WinUI-Ressourcen-Tasks liegen in der VS-MSBuild-Installation). Vom Stammverzeichnis aus:

```powershell
# Logik-Tests
dotnet test windows/src/RedScan.Tests/RedScan.Tests.csproj -c Release

# App bauen (x64, self-contained)
msbuild windows/src/RedScan.App/RedScan.App.csproj /t:Restore /p:Configuration=Release /p:Platform=x64
msbuild windows/src/RedScan.App/RedScan.App.csproj /t:Publish /p:Configuration=Release /p:Platform=x64 ^
  /p:RuntimeIdentifier=win-x64 /p:SelfContained=true /p:WindowsAppSDKSelfContained=true /p:WindowsPackageType=None
```

Den Installer baut [Inno Setup](https://jrsoftware.org/isinfo.php) (6.3 oder neuer) aus dem Publish-Ordner;
das Skript liegt in [`windows/installer/RedScan.iss`](windows/installer/RedScan.iss):

```powershell
# PublishDir = Ausgabeordner von /t:Publish (enthält RedScan.exe); Version wird sonst aus der RedScan.exe gelesen
ISCC.exe /DPublishDir=C:\pfad\zu\publish /DAppVersion=1.1.0 windows\installer\RedScan.iss
# -> dist\RedScan-Setup-1.1.0.exe
```

Die Windows-Version wird automatisch über GitHub Actions (`.github/workflows/windows.yml`) auf echtem Windows
getestet und gebaut – inklusive Installertest (installieren, starten, Update, deinstallieren). Bei jedem Lauf liegen
`RedScan-Setup-<Version>` und `RedScan-Windows` (ZIP) als Artefakte bereit. Ein Tag `windows-v<Version>` erzeugt
automatisch ein Release mit Installer und ZIP; die Version im Tag muss zu `<Version>` in
`windows/src/RedScan.App/RedScan.App.csproj` passen.

### Linux

Siehe [`linux/README.md`](linux/README.md): .NET 8 SDK plus GTK 4/libadwaita, dann
`dotnet run --project linux/src/RedScan.Linux`. Die Pipeline `.github/workflows/linux.yml` baut RPM, Arch-Paket und
tar.gz, testet Installation und Start unter Fedora und Arch und erstellt bei einem Tag `linux-v<Version>` das Release.

### Hersteller-Datenbank aktualisieren

```sh
curl -sSLo /tmp/manuf https://www.wireshark.org/download/automated/data/manuf
python3 Tools/make_oui.py /tmp/manuf Resources/oui.txt
```

`Resources/oui.txt` ist die einzige Kopie: Die macOS-App bündelt sie, `RedScan.Core` (Windows und Linux) bettet sie beim Bauen ein.

## Projektstruktur

```
Sources/RedScan/            macOS-App (Swift/SwiftUI)
  RedScanApp.swift          App-Einstieg, Fenster, Navigation
  Strings.swift             Sprache (Englisch/Deutsch) und Texte – gleiche Texte wie RedScan.Core/Localization.cs
  SettingsView.swift        Einstellungen: Sprache, Darstellung, Über RedScan
  NetScanner.swift          Ablauf des Scans, Geräte-Updates, Export, Wake-on-LAN
  Net.swift                 Netzwerk-Erkennung, IPv4-/UDP-Hilfen, Hersteller-DB
  Probes.swift              Ping, ARP, Port-Scan, Banner, NetBIOS, mDNS, DNS, SSDP/UPnP, HTTP/TLS
  Bonjour.swift             Bonjour-Suche und -Auflösung
  Classifier.swift          Gerätetyp-Heuristik
  History.swift             Verlauf und Wake-on-LAN
  *View.swift, Theme        Oberfläche
Resources/                  Info.plist, Icon, Hersteller-Datenbank (alle Plattformen)
Tools/                      Icon-Generator, Konverter für die Hersteller-DB
build.sh                    Baut RedScan.app

windows/                    Windows-App (C#/.NET, WinUI 3)
  src/RedScan.Core/         Scan-Logik (auch für Linux): Ping, ARP (iphlpapi bzw. /proc/net/arp), Ports, mDNS, SSDP, NetBIOS, Verlauf …
                            Localization.cs: Sprache und alle Texte (Englisch/Deutsch) für Windows und Linux
  src/RedScan.Tests/        xUnit-Tests (laufen in CI auf echtem Windows)
  src/RedScan.App/          WinUI-Oberfläche im roten Design
  installer/RedScan.iss     Inno-Setup-Skript für RedScan-Setup-<Version>.exe

linux/                      Linux-App (C#/.NET, GTK 4 / libadwaita), nutzt RedScan.Core
  src/RedScan.Linux/        Oberfläche im roten Design
  packaging/                Desktop-Datei, Metainfo, Icons, RPM-Spec, PKGBUILD
  ci/                       Paketbau und Installationstests (Fedora, Arch)

.github/workflows/macos.yml     Build, Starttest und Release der macOS-Version
.github/workflows/windows.yml   Test, Build und Release der Windows-Version
.github/workflows/linux.yml     Test, Pakete, Installationstests und Release der Linux-Version
```

## Rechtlicher Hinweis

Scanne nur Netzwerke, die dir gehören oder für die du ausdrücklich eine Erlaubnis hast.
Port-Scans fremder Netze können verboten sein und gegen Nutzungsbedingungen (z. B. Schul- oder Firmennetz) verstoßen.

## Lizenz

[GNU General Public License v3.0](LICENSE).
Die Hersteller-Datenbank (`Resources/oui.txt`) wurde aus der
[Wireshark](https://www.wireshark.org)-Datei `manuf` erzeugt (GPL-2.0-or-later), die auf den öffentlichen IEEE-Registern basiert.
