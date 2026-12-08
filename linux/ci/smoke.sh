#!/usr/bin/env bash
# Im Fedora- bzw. Arch-Container: Paket installieren, App unter Xvfb starten (dunkel, hell, Verlauf, Einstellungen; Englisch/Deutsch),
# scannen, Screenshots machen, deinstallieren.   smoke.sh fedora|arch <Paketdatei> <Ausgabe>
set -euo pipefail
distro=$1; pkg=$(readlink -f "$2"); out=$(readlink -f "$3")
mkdir -p "$out"

echo "::group::Paket installieren ($distro)"
case $distro in
  fedora)
    dnf install -y -q xorg-x11-server-Xvfb ImageMagick iproute dejavu-sans-fonts dejavu-sans-mono-fonts >/dev/null
    dnf install -y "$pkg"
    rpm -ql redscan | grep -v "^/usr/lib/redscan/" || true
    ;;
  arch)
    pacman -Syu --noconfirm --needed xorg-server-xvfb imagemagick iproute2 ttf-dejavu >/dev/null
    pacman -U --noconfirm "$pkg"
    pacman -Ql redscan-bin | grep -v " /usr/lib/redscan/." || true
    ;;
esac
echo "::endgroup::"

test -x /usr/bin/redscan
test -f /usr/share/applications/io.github.sandroleid.RedScan.desktop
test -f /usr/share/icons/hicolor/256x256/apps/io.github.sandroleid.RedScan.png
redscan --version

# Nur das eigene /24 scannen
ip=$(ip -4 -o route get 1.1.1.1 | sed -n 's/.* src \([0-9.]*\).*/\1/p')
target="${ip%.*}.0/24"
echo "Container-IP: $ip -> Ziel: $target"

export DISPLAY=:99 GDK_BACKEND=x11 GSK_RENDERER=cairo NO_AT_BRIDGE=1
Xvfb :99 -screen 0 1600x1000x24 >/dev/null 2>&1 &
xvfb=$!
sleep 2

log="$HOME/.local/share/RedScan/startup.log"
run() {  # run <Name> <Argumente …>
  local name=$1; shift
  rm -f "$out/scan-$name.json"
  redscan --autoscan --target "$target" --dump "$out/scan-$name.json" --verbose "$@" >"$out/stdout-$name.log" 2>&1 &
  local pid=$!
  for i in $(seq 1 180); do
    [ -s "$out/scan-$name.json" ] && break
    if ! kill -0 $pid 2>/dev/null; then echo "::error::RedScan ($name) hat sich beendet"; cat "$out/stdout-$name.log"; exit 1; fi
    sleep 1
  done
  [ -s "$out/scan-$name.json" ] || { echo "::error::Kein Scan-Ergebnis ($name) nach 180 s"; cat "$out/stdout-$name.log"; exit 1; }
  sleep 3
  import -window root "$out/screenshot-$name.png"
  echo "Screenshot: screenshot-$name.png ($(grep -c '"Ip":' "$out/scan-$name.json" || true) Geräte)"
  kill $pid 2>/dev/null || true
  wait $pid 2>/dev/null || true
}

# Standardsprache Englisch; --lang de gilt nur für diesen Start
run dark --theme dark
run light --theme light --lang de
run history --theme dark --view history
run settings --theme dark --view settings
run settings-de --theme light --view settings --lang de

grep -q "Sprache: en$" "$log" || { echo "::error::Standardsprache ist nicht Englisch"; exit 1; }
grep -q "Sprache: de (Kommandozeile)" "$log" || { echo "::error::--lang de wurde nicht übernommen"; exit 1; }

# --theme und --lang werden NICHT gespeichert
settings="$HOME/.local/share/RedScan/settings.json"
if [ -f "$settings" ]; then
  echo "settings.json: $(cat "$settings")"
  if grep -q '"theme"\|"language"' "$settings"; then echo "::error::--theme/--lang haben settings.json verändert"; exit 1; fi
else
  echo "settings.json: (keine)"
fi
test -s "$HOME/.local/share/RedScan/history.json" && echo "Verlauf gespeichert ($(stat -c %s "$HOME/.local/share/RedScan/history.json") Bytes)"
cp "$log" "$out/startup.log" 2>/dev/null || true
if grep -q "FEHLER" "$log"; then echo "::error::Fehler im Startprotokoll"; grep "FEHLER" "$log"; exit 1; fi

kill $xvfb 2>/dev/null || true

echo "::group::Deinstallieren"
case $distro in
  fedora) dnf remove -y redscan ;;
  arch) pacman -R --noconfirm redscan-bin ;;
esac
test ! -e /usr/lib/redscan && test ! -e /usr/bin/redscan && echo "Vollständig entfernt"
echo "::endgroup::"
