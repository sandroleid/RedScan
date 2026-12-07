#!/usr/bin/env bash
# Im Arch-Container: Paket mit makepkg aus dem tar.gz bauen.  arch.sh <Version> <tar.gz> <Ausgabe>
set -euo pipefail
ver=$1; tarball=$(readlink -f "$2"); out=$(readlink -f "$3")
here=$(dirname "$(readlink -f "$0")")
pacman -Syu --noconfirm --needed base-devel >/dev/null
useradd -m builder 2>/dev/null || true
work=$(mktemp -d); chown builder "$work"
sha=$(sha256sum "$tarball" | cut -d' ' -f1)
sed -e "s/@VERSION@/$ver/" -e "s/@SHA_X86_64@/$sha/" -e "s/@SHA_AARCH64@/SKIP/" \
  "$here/../packaging/arch/PKGBUILD.in" > "$work/PKGBUILD"
cp "$tarball" "$work/"   # makepkg nimmt die vorhandene Datei statt sie herunterzuladen
chown -R builder "$work"
su builder -c "cd '$work' && makepkg --nodeps --noconfirm -f && makepkg --printsrcinfo > .SRCINFO"
mkdir -p "$out"
cp "$work"/*.pkg.tar.zst "$out/"
pacman -Qip "$out"/*.pkg.tar.zst
ls -la "$out"
