#!/usr/bin/env bash
# Im Fedora-Container: Binär-RPM aus dem usr/-Baum bauen.  rpm.sh <Version> <stage> <Ausgabe>
set -euo pipefail
ver=$1; stage=$(readlink -f "$2"); out=$(readlink -f "$3")
dnf install -y -q rpm-build desktop-file-utils appstream >/dev/null
desktop-file-validate "$stage/usr/share/applications/io.github.sandroleid.RedScan.desktop"
appstreamcli validate --no-net --explain "$stage/usr/share/metainfo/io.github.sandroleid.RedScan.metainfo.xml" || echo "::warning::AppStream-Hinweise (nicht kritisch)"
top=$(mktemp -d)
rpmbuild -bb --define "_topdir $top" --define "_version $ver" --define "_stagedir $stage" \
  "$(dirname "$(readlink -f "$0")")/../packaging/rpm/redscan.spec"
mkdir -p "$out"
find "$top/RPMS" -name '*.rpm' -exec cp {} "$out/" \;
for f in "$out"/*.rpm; do
  rpm -qip "$f"
  echo "Abhängigkeiten:"; rpm -qRp "$f"
done
ls -la "$out"
