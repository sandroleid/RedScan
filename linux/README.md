# RedScan for Linux

**Network scanner for Linux (C#/.NET, GTK 4 / libadwaita) – in a red design.**
Same features and same look as the Windows and macOS versions, in English (default) and German. The Linux version
shares its scan logic (`windows/src/RedScan.Core`) with Windows.

Built and tested on real Fedora and Arch Linux by GitHub Actions (install, scan, screenshots, uninstall).

## Installation

All downloads are on the [Releases](https://github.com/sandroleid/RedScan/releases) page (tag `linux-v…`).

### Fedora

dnf downloads the package straight from GitHub and installs GTK 4, libadwaita and the other dependencies automatically.

**x86_64** (regular PCs and laptops):

```sh
sudo dnf install https://github.com/sandroleid/RedScan/releases/download/linux-v1.1.0/redscan-1.1.0-1.fc45.x86_64.rpm
```

**aarch64 / ARM** (e.g. Fedora Asahi Remix on Apple Silicon Macs, Raspberry Pi):

```sh
sudo dnf install https://github.com/sandroleid/RedScan/releases/download/linux-v1.1.0/redscan-1.1.0-1.fc45.aarch64.rpm
```

RedScan then shows up in the GNOME app grid (or run `redscan` in a terminal).
**Update:** run the command with the URL of the new version. **Uninstall:** `sudo dnf remove redscan`.

`uname -m` shows your architecture (`x86_64` or `aarch64`).

### Arch Linux (x86_64)

pacman can also load the package straight from GitHub:

```sh
sudo pacman -U https://github.com/sandroleid/RedScan/releases/download/linux-v1.1.0/redscan-bin-1.1.0-1-x86_64.pkg.tar.zst
```

Once published on the AUR: `yay -S redscan-bin` or `paru -S redscan-bin`.
**Uninstall:** `sudo pacman -R redscan-bin`.

### Other distributions (x86_64 and ARM)

Download the archive, extract it and run:

```sh
# x86_64
curl -LO https://github.com/sandroleid/RedScan/releases/download/linux-v1.1.0/RedScan-Linux-1.1.0-x86_64.tar.gz
tar -xzf RedScan-Linux-1.1.0-x86_64.tar.gz
./redscan-1.1.0-x86_64/usr/bin/redscan

# aarch64 / ARM
curl -LO https://github.com/sandroleid/RedScan/releases/download/linux-v1.1.0/RedScan-Linux-1.1.0-aarch64.tar.gz
tar -xzf RedScan-Linux-1.1.0-aarch64.tar.gz
./redscan-1.1.0-aarch64/usr/bin/redscan
```

Needs GTK 4.12+, libadwaita 1.4+, ICU and OpenSSL from your distribution. .NET does **not** need to be installed (self-contained).

All files and checksums: [release linux-v1.1.0](https://github.com/sandroleid/RedScan/releases/tag/linux-v1.1.0).

### Notes

- **Ping without root:** RedScan uses ICMP sockets without root privileges. Fedora and Arch allow this by default
  (`net.ipv4.ping_group_range`). If not, .NET falls back to the `ping` program.
- **Firewall:** Fedora Workstation lets mDNS, SSDP and NetBIOS replies through. With your own strict firewall
  (e.g. on Arch), allow incoming UDP 5353 (mDNS) and 1900 (SSDP) on your own network.
- **ARP table:** read from `/proc/net/arp`, the Wi-Fi SSID via NetworkManager (`nmcli`), otherwise `iwgetid`/`iw`,
  the real DNS servers via `resolvectl` (systemd-resolved).

## Usage

| Action | Linux |
|---|---|
| Scan network | Ctrl+R / F5 or "Scan network" button |
| Cancel scan | Ctrl+. or "Cancel scan" button |
| Devices / History / Settings | Ctrl+1 / Ctrl+2 / Ctrl+3 (Settings also Ctrl+,) |
| Export | Ctrl+E (JSON), Ctrl+Shift+E (CSV) or the export button top right |
| Search | Ctrl+F |
| Scan a custom target | enter a CIDR in the "Target" field, e.g. `192.168.1.0/24` |
| Language, light/dark | "Settings" tab (gear icon in the sidebar) |

Data lives in `~/.local/share/RedScan/`: `history.json` (history), `settings.json` (language and appearance),
`startup.log` (log).

Command line: `redscan --lang en|de` and `--theme light|dark` (only for this launch),
`--autoscan [--target <CIDR>] [--dump <file.json>] [--view devices|history|settings] [--quit]`, `--version`, `--verbose`.

## Building from source

Needs the **.NET 8 SDK** plus GTK 4 and libadwaita (Fedora: `sudo dnf install gtk4 libadwaita`,
Arch: `sudo pacman -S gtk4 libadwaita`). From the repository root:

```sh
# Logic tests
dotnet test windows/src/RedScan.Tests/RedScan.Tests.csproj -c Release

# Run
dotnet run --project linux/src/RedScan.Linux

# Publish (self-contained) and create the file tree for packages
dotnet publish linux/src/RedScan.Linux/RedScan.Linux.csproj -c Release -r linux-x64 --self-contained -o publish
bash linux/packaging/stage.sh publish stage
```

The GitHub Actions pipeline (`.github/workflows/linux.yml`) builds tar.gz and RPM for x86_64 and aarch64,
plus the Arch package for x86_64. It then installs the packages in Fedora and Arch containers, starts the app
under Xvfb (dark, light, history, settings; English and German), scans, takes screenshots and uninstalls again.
A tag `linux-v<version>` (matching `<Version>` in `RedScan.Linux.csproj`) automatically creates a release with
all packages plus `PKGBUILD` and `SRCINFO` for the AUR.

### Publishing the AUR package

Create an [AUR account](https://aur.archlinux.org) with an SSH key once, then for every version:

```sh
git clone ssh://aur@aur.archlinux.org/redscan-bin.git && cd redscan-bin
# download PKGBUILD and SRCINFO from the GitHub release
cp ~/Downloads/PKGBUILD . && cp ~/Downloads/SRCINFO .SRCINFO
git add PKGBUILD .SRCINFO && git commit -m "Update to <version>" && git push
```

## Project structure

```
src/RedScan.Linux/   GTK 4/libadwaita user interface (GirCore): window, radar, icons, color scheme
packaging/           desktop file, AppStream metainfo, icons, launcher script, stage.sh,
  rpm/               RPM spec (Fedora)
  arch/              PKGBUILD template (Arch/AUR)
ci/                  CI scripts: RPM, Arch package, installation and start-up test
```
