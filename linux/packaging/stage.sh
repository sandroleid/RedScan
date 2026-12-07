#!/usr/bin/env bash
# Legt die Dateien für alle Pakete (RPM, Arch, tar.gz) in einem usr/-Baum ab.
#   stage.sh <publish-Ordner> <Ziel-Ordner>
set -euo pipefail
pub=$(readlink -f "$1"); dest=$2
here=$(dirname "$(readlink -f "$0")")
repo=$(readlink -f "$here/../..")
id=io.github.sandroleid.RedScan

test -x "$pub/RedScan" || { echo "RedScan fehlt in $pub" >&2; exit 1; }
rm -rf "$dest"
install -d "$dest/usr/lib/redscan" "$dest/usr/bin" "$dest/usr/share/applications" "$dest/usr/share/metainfo" \
           "$dest/usr/share/licenses/redscan"
cp -a "$pub/." "$dest/usr/lib/redscan/"
rm -f "$dest/usr/lib/redscan/"*.pdb
chmod 755 "$dest/usr/lib/redscan/RedScan"
install -m 755 "$here/redscan" "$dest/usr/bin/redscan"
install -m 644 "$here/$id.desktop" "$dest/usr/share/applications/$id.desktop"
install -m 644 "$here/$id.metainfo.xml" "$dest/usr/share/metainfo/$id.metainfo.xml"
install -m 644 "$repo/LICENSE" "$dest/usr/share/licenses/redscan/LICENSE"
for d in "$here"/icons/*x*; do
  size=$(basename "$d")
  install -Dm 644 "$d/$id.png" "$dest/usr/share/icons/hicolor/$size/apps/$id.png"
done
echo "Bereitgestellt in $dest:"; du -sh "$dest/usr"
