# RedScan

<p align="center">
  <img src="linux/packaging/icons/128x128/io.github.sandroleid.RedScan.png" width="96" alt="RedScan icon">
</p>

<p align="center">
  <a href="https://github.com/sandroleid/RedScan/releases/tag/v1.1.0"><img alt="macOS release" src="https://img.shields.io/github/v/release/sandroleid/RedScan?filter=v*&label=macOS&color=E82230"></a>
  <a href="https://github.com/sandroleid/RedScan/releases/tag/windows-v1.1.0"><img alt="Windows release" src="https://img.shields.io/github/v/release/sandroleid/RedScan?filter=windows-v*&label=Windows&color=E82230"></a>
  <a href="https://github.com/sandroleid/RedScan/releases/tag/linux-v1.1.0"><img alt="Linux release" src="https://img.shields.io/github/v/release/sandroleid/RedScan?filter=linux-v*&label=Linux&color=E82230"></a>
  <br>
  <img alt="macOS" src="https://img.shields.io/badge/macOS-14%2B-1D1012?logo=apple">
  <img alt="Windows" src="https://img.shields.io/badge/Windows-10%20%7C%2011-1D1012?logo=windows">
  <img alt="Linux" src="https://img.shields.io/badge/Linux-Fedora%20%7C%20Arch-1D1012?logo=linux&logoColor=white">
  <img alt="Languages" src="https://img.shields.io/badge/Languages-English%20%7C%20Deutsch-1D1012">
  <a href="LICENSE"><img alt="License" src="https://img.shields.io/badge/License-GPL--3.0-1D1012"></a>
</p>

**Network scanner for macOS, Windows and Linux – in a red design.**
RedScan finds every device on your local network and collects as much information as possible: vendor, name, model,
operating system, open ports, services, web pages and certificates. The app is available in **English** (default) and **German**.

| Platform | Technology | Folder | Release tag |
|---|---|---|---|
| **macOS** | Swift / SwiftUI, no dependencies | repository root | `v…` (e.g. `v1.1.0`) |
| **Windows** | C# / .NET 8, WinUI 3 | [`windows/`](windows/) | `windows-v…` (e.g. `windows-v1.1.0`) |
| **Linux** (Fedora, Arch) | C# / .NET 8, GTK 4 / libadwaita | [`linux/`](linux/) | `linux-v…` (e.g. `linux-v1.1.0`) |

## Screenshots

**Linux** (Fedora / Arch, GTK 4 + libadwaita) – device view with details:

![RedScan on Linux – dark](docs/screenshots/linux-dark.png)

| Settings | History |
|---|---|
| ![RedScan on Linux – settings](docs/screenshots/linux-settings.png) | ![RedScan on Linux – history](docs/screenshots/linux-history.png) |

**macOS** (SwiftUI) – light, and the settings in German with the dark appearance:

| Light | Settings (Deutsch, dark) |
|---|---|
| ![RedScan on macOS – light](docs/screenshots/macos-light.png) | ![RedScan on macOS – settings](docs/screenshots/macos-settings.png) |

<sub>The screenshots come from the automated start-up tests (GitHub Actions). RedScan scans a small virtual network
there, which is why only the gateway and the machine itself show up.</sub>

## Features (all platforms)

- **Device discovery** via ping sweep and ARP table (also finds devices that block ping), networks up to /16
- **Vendor** from the MAC address (~58,000 entries), detection of private/randomized MAC addresses
- **Names** via mDNS/Bonjour, NetBIOS (Windows/Samba), reverse DNS and UPnP
- **Bonjour services** incl. TXT records (AirPlay, HomeKit, printers, Google Cast, Spotify Connect …) and Apple model identifiers
- **UPnP/SSDP**: device name, manufacturer, model, serial number, admin URL
- **Port scan** (~70 common ports, in parallel) and a **deep scan** per device (ports 1–1024 + well-known service ports)
- **Banners & web**: SSH/FTP/MySQL versions, HTTP server, page title, TLS certificate
- **Automatic classification** as smartphone, router, printer, TV, NAS, camera, smart home device … plus an OS guess
- **History**: every scan is saved, new and vanished devices are highlighted, "first/last seen"
- **Wake-on-LAN**: wake devices with a magic packet – even offline devices from the history
- Search, detail view per device, **export as JSON or CSV**
- **Settings tab** (gear icon in the sidebar):
  - **Language**: English (default) or German – applies immediately and is remembered
  - **Appearance**: dark (default) or light – applies immediately and is remembered
  - **About**: version, license, website and data folder

## Installation

All downloads are on the [Releases](https://github.com/sandroleid/RedScan/releases) page.

### macOS

1. Open the latest **RedScan for macOS** release (tag `v…`), download `RedScan-macOS-<version>.zip` and unzip it.
2. Move `RedScan.app` to **Applications**.
3. The app is not notarized by Apple. On first launch, **right-click → Open**, or run in Terminal:
   ```sh
   xattr -dr com.apple.quarantine /Applications/RedScan.app
   ```
4. **Allow access to the local network** on the first scan
   (or later under *System Settings → Privacy & Security → Local Network*).
   Without it, macOS hides the ARP table – MAC addresses and vendors will be missing.

Requirements: macOS 14 (Sonoma) or later, Apple Silicon.

### Windows

1. Open the latest Windows release (tag `windows-v…`) and download `RedScan-Setup-<version>.exe`.
2. Run the installer and confirm the Windows prompt (UAC). Installer and app are not signed:
   if **Windows SmartScreen** shows a warning, choose "More info → Run anyway".
3. RedScan is installed to `C:\Program Files\RedScan` and appears in the **Start menu**
   (desktop shortcut optional). The app is self-contained – .NET or the Windows App SDK do **not** need to be installed.
4. If the **Windows Firewall** asks, allow access on **private networks** so that device replies come through.

**Update:** just run the new installer – the existing installation is replaced, history and settings are kept.
**Uninstall:** *Settings → Apps → Installed apps → RedScan → Uninstall* (or Control Panel → Programs).
History and settings in `%LOCALAPPDATA%\RedScan` are kept and can be deleted by hand if needed.

Without installing (portable): extract `RedScan-Windows.zip` from the same release and start `RedScan.exe`.

Requirements: Windows 10 (1809 or later) or Windows 11, 64-bit.

### Linux

**Fedora** – dnf downloads the package straight from GitHub:

```sh
# x86_64 (regular PCs and laptops)
sudo dnf install https://github.com/sandroleid/RedScan/releases/download/linux-v1.1.0/redscan-1.1.0-1.fc45.x86_64.rpm

# aarch64 / ARM (e.g. Fedora Asahi Remix on Apple Silicon Macs, Raspberry Pi)
sudo dnf install https://github.com/sandroleid/RedScan/releases/download/linux-v1.1.0/redscan-1.1.0-1.fc45.aarch64.rpm
```

**Arch Linux** (x86_64):

```sh
sudo pacman -U https://github.com/sandroleid/RedScan/releases/download/linux-v1.1.0/redscan-bin-1.1.0-1-x86_64.pkg.tar.zst
```

**Other distributions:** extract [`RedScan-Linux-1.1.0-x86_64.tar.gz`](https://github.com/sandroleid/RedScan/releases/download/linux-v1.1.0/RedScan-Linux-1.1.0-x86_64.tar.gz) or
[`RedScan-Linux-1.1.0-aarch64.tar.gz`](https://github.com/sandroleid/RedScan/releases/download/linux-v1.1.0/RedScan-Linux-1.1.0-aarch64.tar.gz) (ARM) and run `usr/bin/redscan`.

`uname -m` shows your architecture (`x86_64` or `aarch64`). The packages ship their own .NET; the package manager installs GTK 4, libadwaita & co. More in [`linux/README.md`](linux/README.md).

## Usage

| Action | macOS | Windows | Linux |
|---|---|---|---|
| Scan network | ⌘R or "Scan network" button | "Scan network" button | Ctrl+R or button |
| Cancel scan | ⌘. | "Cancel scan" button | Ctrl+. or button |
| Devices / History / Settings | ⌘1 / ⌘2 / ⌘3 (Settings also ⌘,) | tabs in the sidebar (gear = Settings) | Ctrl+1 / Ctrl+2 / Ctrl+3 (Settings also Ctrl+,) |
| Export | ⌘E (JSON), "Scan" menu (CSV) | export button top right | Ctrl+E (JSON), Ctrl+Shift+E (CSV), export button |
| Scan a custom target | enter a CIDR in the "Target" field, e.g. `192.168.1.0/24` | same | same |
| Language, light/dark | "Settings" tab (gear) | same | same |

The history is stored locally:
macOS in `~/Library/Application Support/RedScan/history.json`,
Windows in `%LOCALAPPDATA%\RedScan\history.json`,
Linux in `~/.local/share/RedScan/history.json`.
Language and appearance are remembered by macOS in the app defaults (UserDefaults, keys `language` and `appearance`),
by Windows in `%LOCALAPPDATA%\RedScan\settings.json` and by Linux in `~/.local/share/RedScan/settings.json` (`{ "language": "en", "theme": "dark" }`).
Without a saved choice RedScan starts in English with the dark appearance. Both can be overridden for a single launch:
`--lang en|de` and `--theme light|dark`.

## Building from source

### macOS

Only needs the Xcode Command Line Tools (`xcode-select --install`), not full Xcode:

```sh
git clone https://github.com/sandroleid/RedScan.git
cd RedScan
./build.sh
open build/RedScan.app
```

Start a scan without the UI and save it as JSON:

```sh
open -a RedScan --args --autoscan --dump ~/Desktop/scan.json
```

### Windows

Needs the **.NET 8 SDK** and **Visual Studio 2022** with the ".NET desktop development" workload
(the WinUI resource tasks ship with the VS MSBuild installation). From the repository root:

```powershell
# Logic tests
dotnet test windows/src/RedScan.Tests/RedScan.Tests.csproj -c Release

# Build the app (x64, self-contained)
msbuild windows/src/RedScan.App/RedScan.App.csproj /t:Restore /p:Configuration=Release /p:Platform=x64
msbuild windows/src/RedScan.App/RedScan.App.csproj /t:Publish /p:Configuration=Release /p:Platform=x64 ^
  /p:RuntimeIdentifier=win-x64 /p:SelfContained=true /p:WindowsAppSDKSelfContained=true /p:WindowsPackageType=None
```

The installer is built with [Inno Setup](https://jrsoftware.org/isinfo.php) (6.3 or later) from the publish folder;
the script is [`windows/installer/RedScan.iss`](windows/installer/RedScan.iss):

```powershell
# PublishDir = output folder of /t:Publish (contains RedScan.exe); otherwise the version is read from RedScan.exe
ISCC.exe /DPublishDir=C:\path\to\publish /DAppVersion=1.1.0 windows\installer\RedScan.iss
# -> dist\RedScan-Setup-1.1.0.exe
```

GitHub Actions (`.github/workflows/windows.yml`) tests and builds the Windows version on real Windows –
including an installer test (install, launch, update, uninstall). Every run provides `RedScan-Setup-<version>` and
`RedScan-Windows` (ZIP) as artifacts. A tag `windows-v<version>` automatically creates a release with installer and ZIP;
the tag version must match `<Version>` in `windows/src/RedScan.App/RedScan.App.csproj`.

### Linux

See [`linux/README.md`](linux/README.md): .NET 8 SDK plus GTK 4/libadwaita, then
`dotnet run --project linux/src/RedScan.Linux`. The pipeline `.github/workflows/linux.yml` builds RPM, Arch package and
tar.gz, tests installation and start-up on Fedora and Arch and creates the release for a tag `linux-v<version>`.

### Updating the vendor database

```sh
curl -sSLo /tmp/manuf https://www.wireshark.org/download/automated/data/manuf
python3 Tools/make_oui.py /tmp/manuf Resources/oui.txt
```

`Resources/oui.txt` is the only copy: the macOS app bundles it, `RedScan.Core` (Windows and Linux) embeds it at build time.

### Translations

All texts exist in English and German. Windows and Linux share them in
[`windows/src/RedScan.Core/Localization.cs`](windows/src/RedScan.Core/Localization.cs) (class `Tx`);
the macOS app mirrors the same texts in [`Sources/RedScan/Strings.swift`](Sources/RedScan/Strings.swift).
Each text is written as a pair: `L.T("English", "Deutsch")` in C#, `tr("English", "Deutsch")` in Swift.

## Project structure

```
Sources/RedScan/            macOS app (Swift/SwiftUI)
  RedScanApp.swift          app entry, window, navigation, menu
  Strings.swift             language (English/German) and texts – same texts as RedScan.Core/Localization.cs
  SettingsView.swift        settings: language, appearance, about
  NetScanner.swift          scan flow, device updates, export, Wake-on-LAN
  Net.swift                 network detection, IPv4/UDP helpers, vendor database
  Probes.swift              ping, ARP, port scan, banners, NetBIOS, mDNS, DNS, SSDP/UPnP, HTTP/TLS
  Bonjour.swift             Bonjour browsing and resolving
  Classifier.swift          device type heuristics
  History.swift             history and Wake-on-LAN
  *View.swift, Theme        user interface
Resources/                  Info.plist, icon, vendor database (all platforms), InfoPlist.strings (en/de)
Tools/                      icon generator, vendor database converter
build.sh                    builds RedScan.app

windows/                    Windows app (C#/.NET, WinUI 3)
  src/RedScan.Core/         scan logic (also used on Linux): ping, ARP (iphlpapi or /proc/net/arp), ports, mDNS, SSDP, NetBIOS, history …
                            Localization.cs: language and all texts (English/German) for Windows and Linux
  src/RedScan.Tests/        xUnit tests (run in CI on real Windows and Linux)
  src/RedScan.App/          WinUI user interface in the red design
  installer/RedScan.iss     Inno Setup script for RedScan-Setup-<version>.exe

linux/                      Linux app (C#/.NET, GTK 4 / libadwaita), uses RedScan.Core
  src/RedScan.Linux/        user interface in the red design
  packaging/                desktop file, metainfo, icons, RPM spec, PKGBUILD
  ci/                       package builds and installation tests (Fedora, Arch)

.github/workflows/macos.yml     build, start-up test and release of the macOS version
.github/workflows/windows.yml   tests, build, installer test and release of the Windows version
.github/workflows/linux.yml     tests, packages, installation tests and release of the Linux version
```

## Legal notice

Only scan networks you own or have explicit permission to scan.
Port scanning other people's networks may be illegal and may violate terms of use (e.g. school or company networks).

## License

[GNU General Public License v3.0](LICENSE).
The vendor database (`Resources/oui.txt`) was generated from Wireshark's
[`manuf`](https://www.wireshark.org) file (GPL-2.0-or-later), which is based on the public IEEE registries.
