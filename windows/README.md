# RedScan for Windows

**Network scanner for Windows (C#/.NET, WinUI 3) – in a red design.**
Finds every device on your local network and collects as much information as possible:
vendor, name, model, operating system, open ports, services, web pages and certificates.
The app is available in English (default) and German.

This is the Windows version in the same repository as the macOS app (repository root) and the Linux app ([`../linux`](../linux)).
Built and tested on real Windows by GitHub Actions.

## Features

- **Device discovery** via ping sweep and ARP table (Windows IP Helper API)
- **Vendor** from the MAC address (~58,000 entries), detection of private/randomized MAC addresses
- **Names** via mDNS/Bonjour, NetBIOS, reverse DNS and UPnP
- **Bonjour services** incl. TXT records (AirPlay, HomeKit, printers, Google Cast, Spotify Connect …)
- **UPnP/SSDP**: device name, manufacturer, model, serial number, admin URL
- **Port scan** (~70 common ports) and a **deep scan** per device (ports 1–1024 + well-known service ports)
- **Banners & web**: SSH/FTP versions, HTTP server, page title, TLS certificate
- **Automatic classification** as smartphone, router, printer, TV, NAS, camera, smart home device … plus an OS guess
- **History**: every scan is saved, new and vanished devices are highlighted
- **Wake-on-LAN**: wake devices with a magic packet – even offline devices from the history
- Tile view with search and detail pane, **export as JSON or CSV**
- **Settings tab** (gear icon in the sidebar): language (English/German), appearance (dark/light) and app info –
  applied immediately and saved in `%LOCALAPPDATA%\RedScan\settings.json`

## Installation

1. Download `RedScan-Setup-<version>.exe` from the [Releases](https://github.com/sandroleid/RedScan/releases)
   (tag `windows-v…`), run it and confirm the UAC prompt. The installer is shown in English, or in German on a German Windows.
2. The installer puts RedScan into `C:\Program Files\RedScan`, adds a Start menu entry
   (desktop shortcut optional) and registers the app under "Installed apps" (uninstall from there).
   A newer installer updates an existing installation. The app is self-contained –
   .NET or the Windows App SDK do **not** need to be installed.
3. **Windows SmartScreen** may show a warning (installer and app are not signed):
   "More info" → "Run anyway".

Portable without installing: extract `RedScan-Windows.zip` from the same release and start `RedScan.exe`.

Requirements: Windows 10 (1809 or later) or Windows 11, 64-bit.

> Some probes (ICMP ping, NetBIOS) work most reliably when the app runs as administrator
> and is allowed through the Windows Firewall. For scans of your own network this is usually not necessary.

Command line: `RedScan.exe --lang en|de --theme light|dark` (only for this launch),
`--autoscan [--target <CIDR>] [--dump <file.json>]`, `--view devices|history|settings`.

## Building from source

Needs the **.NET 8 SDK** and – for the WinUI app – **Visual Studio 2022** with the
".NET desktop development" workload (the WinUI resource tasks ship with the VS MSBuild installation).

All commands from the repository root:

```powershell
# Logic tests
dotnet test windows/src/RedScan.Tests/RedScan.Tests.csproj -c Release

# Build the app (VS MSBuild, x64)
msbuild windows/src/RedScan.App/RedScan.App.csproj /t:Restore /p:Configuration=Release /p:Platform=x64
msbuild windows/src/RedScan.App/RedScan.App.csproj /t:Publish /p:Configuration=Release /p:Platform=x64 ^
  /p:RuntimeIdentifier=win-x64 /p:SelfContained=true /p:WindowsAppSDKSelfContained=true /p:WindowsPackageType=None
```

Installer (requires [Inno Setup](https://jrsoftware.org/isinfo.php) 6.3 or later):

```powershell
# PublishDir = output folder of /t:Publish (contains RedScan.exe); otherwise the version is read from RedScan.exe
ISCC.exe /DPublishDir=C:\path\to\publish /DAppVersion=1.1.0 windows\installer\RedScan.iss
# -> dist\RedScan-Setup-1.1.0.exe
```

The GitHub Actions pipeline (`.github/workflows/windows.yml`) runs all of this for every push that touches
`windows/`, tests the app in both languages and the installer (install, launch, update, uninstall) and provides
`RedScan-Setup-<version>.exe` as an artifact. A tag `windows-v<version>` (matching `<Version>`
in `RedScan.App.csproj`) automatically creates a release with installer and ZIP.

## Project structure

```
src/
  RedScan.Core/     scan logic (platform-independent C# library, shared with Linux)
    Probes/         ping, ARP (iphlpapi), ports, banners, mDNS, SSDP/UPnP, NetBIOS, reverse DNS
    *.cs            IPv4, models, vendor database, classification, Wake-on-LAN, history, scanner
    Localization.cs language and all texts (English/German)
  RedScan.Tests/    xUnit tests (run in CI on real Windows)
  RedScan.App/      WinUI 3 user interface in the red design
installer/
  RedScan.iss       Inno Setup script for RedScan-Setup-<version>.exe
```

## Legal notice

Only scan networks you own or have explicit permission to scan.
Port scanning other people's networks may be illegal and may violate terms of use.

## License

[GNU General Public License v3.0](../LICENSE).
The vendor database (`../Resources/oui.txt`, embedded into `RedScan.Core`) was generated from
[Wireshark](https://www.wireshark.org)'s `manuf` file (GPL-2.0-or-later, based on the IEEE registries).
