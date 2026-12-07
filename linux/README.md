# RedScan für Linux

**Netzwerk-Scanner für Linux (C#/.NET, GTK 4 / libadwaita) – im roten Design.**
Gleicher Funktionsumfang und gleiches Aussehen wie die Windows- und macOS-Version. Die Scan-Logik
(`windows/src/RedScan.Core`) teilt sich die Linux-Version mit Windows.

Gebaut und auf echtem Fedora und Arch Linux getestet über GitHub Actions (installieren, scannen, Screenshots, deinstallieren).

## Installation

Alle Downloads unter [Releases](https://github.com/sandroleid/RedScan/releases) (Tag `linux-v…`).

### Fedora

dnf lädt das Paket direkt von GitHub und installiert GTK 4, libadwaita und die übrigen Abhängigkeiten automatisch mit.

**x86_64** (normale PCs und Laptops):

```sh
sudo dnf install https://github.com/sandroleid/RedScan/releases/download/linux-v1.0.0/redscan-1.0.0-1.fc45.x86_64.rpm
```

**aarch64 / ARM** (z. B. Fedora Asahi Remix auf Apple-Silicon-Macs, Raspberry Pi):

```sh
sudo dnf install https://github.com/sandroleid/RedScan/releases/download/linux-v1.0.0/redscan-1.0.0-1.fc45.aarch64.rpm
```

RedScan erscheint danach im GNOME-Startmenü (oder im Terminal: `redscan`).
**Update:** den Befehl mit der URL der neuen Version ausführen. **Deinstallieren:** `sudo dnf remove redscan`.

Welche Architektur du hast, zeigt `uname -m` (`x86_64` oder `aarch64`).

### Arch Linux (x86_64)

pacman kann das Paket ebenfalls direkt von GitHub laden:

```sh
sudo pacman -U https://github.com/sandroleid/RedScan/releases/download/linux-v1.0.0/redscan-bin-1.0.0-1-x86_64.pkg.tar.zst
```

oder aus dem AUR (sobald veröffentlicht): `yay -S redscan-bin` bzw. `paru -S redscan-bin`.
**Deinstallieren:** `sudo pacman -R redscan-bin`.

### Andere Distributionen (x86_64 und ARM)

Archiv herunterladen, entpacken und starten:

```sh
# x86_64
curl -LO https://github.com/sandroleid/RedScan/releases/download/linux-v1.0.0/RedScan-Linux-1.0.0-x86_64.tar.gz
tar -xzf RedScan-Linux-1.0.0-x86_64.tar.gz
./redscan-1.0.0-x86_64/usr/bin/redscan

# aarch64 / ARM
curl -LO https://github.com/sandroleid/RedScan/releases/download/linux-v1.0.0/RedScan-Linux-1.0.0-aarch64.tar.gz
tar -xzf RedScan-Linux-1.0.0-aarch64.tar.gz
./redscan-1.0.0-aarch64/usr/bin/redscan
```

Benötigt GTK 4.12+, libadwaita 1.4+, ICU und OpenSSL aus der Distribution. .NET muss **nicht** installiert sein (self-contained).

Alle Dateien und Prüfsummen: [Release linux-v1.0.0](https://github.com/sandroleid/RedScan/releases/tag/linux-v1.0.0).

### Hinweise

- **Ping ohne root:** RedScan nutzt ICMP-Sockets ohne Root-Rechte. Fedora und Arch erlauben das standardmäßig
  (`net.ipv4.ping_group_range`). Notfalls weicht .NET auf das `ping`-Programm aus.
- **Firewall:** Fedora Workstation lässt die Antworten von mDNS, SSDP und NetBIOS durch. Bei einer eigenen,
  strengen Firewall (z. B. unter Arch) eingehendes UDP 5353 (mDNS) und 1900 (SSDP) im eigenen Netz erlauben.
- **ARP-Tabelle:** wird aus `/proc/net/arp` gelesen, die WLAN-SSID über NetworkManager (`nmcli`), sonst `iwgetid`/`iw`,
  die echten DNS-Server über `resolvectl` (systemd-resolved).

## Bedienung

| Aktion | Linux |
|---|---|
| Netzwerk scannen | Strg+R / F5 oder Button „Netzwerk scannen“ |
| Scan abbrechen | Strg+. oder Button „Scan abbrechen“ |
| Geräte / Verlauf | Strg+1 / Strg+2 |
| Export | Strg+E (JSON), Strg+Umschalt+E (CSV) oder Export-Button oben rechts |
| Suchen | Strg+F |
| Eigenes Ziel scannen | CIDR ins Feld „Ziel“ eintragen, z. B. `192.168.1.0/24` |
| Hell/Dunkel | Umschalter „Darstellung“ unten in der Seitenleiste |

Gespeichert wird unter `~/.local/share/RedScan/`: `history.json` (Verlauf), `settings.json` (Darstellung),
`startup.log` (Protokoll).

Kommandozeile: `redscan --theme light|dark` (nur für diesen Start), `--autoscan [--target <CIDR>] [--dump <Datei.json>] [--quit]`,
`--version`, `--verbose`.

## Selbst bauen

Benötigt das **.NET 8 SDK** sowie GTK 4 und libadwaita (Fedora: `sudo dnf install gtk4 libadwaita`,
Arch: `sudo pacman -S gtk4 libadwaita`). Vom Projekt-Stammverzeichnis aus:

```sh
# Logik-Tests
dotnet test windows/src/RedScan.Tests/RedScan.Tests.csproj -c Release

# Starten
dotnet run --project linux/src/RedScan.Linux

# Veröffentlichen (self-contained) und Dateibaum für Pakete erzeugen
dotnet publish linux/src/RedScan.Linux/RedScan.Linux.csproj -c Release -r linux-x64 --self-contained -o publish
bash linux/packaging/stage.sh publish stage
```

Die GitHub-Actions-Pipeline (`.github/workflows/linux.yml`) baut für x86_64 und aarch64 jeweils tar.gz und RPM,
für x86_64 zusätzlich das Arch-Paket. Danach installiert sie die Pakete in Fedora- und Arch-Containern, startet die App
unter Xvfb (dunkel, hell, Verlauf), scannt, macht Screenshots und deinstalliert wieder.
Ein Tag `linux-v<Version>` (passend zu `<Version>` in `RedScan.Linux.csproj`) erstellt automatisch ein Release mit
allen Paketen sowie `PKGBUILD` und `SRCINFO` für das AUR.

### AUR-Paket veröffentlichen

Einmalig ein [AUR-Konto](https://aur.archlinux.org) mit SSH-Schlüssel anlegen, dann je Version:

```sh
git clone ssh://aur@aur.archlinux.org/redscan-bin.git && cd redscan-bin
# PKGBUILD und SRCINFO aus dem GitHub-Release herunterladen
cp ~/Downloads/PKGBUILD . && cp ~/Downloads/SRCINFO .SRCINFO
git add PKGBUILD .SRCINFO && git commit -m "Update auf <Version>" && git push
```

## Projektstruktur

```
src/RedScan.Linux/   GTK-4/libadwaita-Oberfläche (GirCore): Fenster, Radar, Symbole, Farbschema
packaging/           Desktop-Datei, AppStream-Metainfo, Icons, Startskript, stage.sh,
  rpm/               RPM-Spec (Fedora)
  arch/              PKGBUILD-Vorlage (Arch/AUR)
ci/                  Skripte für die CI: RPM, Arch-Paket, Installations- und Starttest
```
