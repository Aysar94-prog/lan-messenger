#!/usr/bin/env bash
set -euo pipefail
repo="$(cd "$(dirname "$0")/.." && pwd)"
out="${LANMESSENGER_BUILD_ROOT:-$repo/../outputs/.build/linux-release}"
version="3.1.0"
app="$out/app"
test -x "$app/lan-messenger"
python3 "$repo/linux/collect-notices.py" "$repo/linux/obj/project.assets.json" "$app/licenses"
stage="$out/deb-$version"
if test -e "$stage"; then printf 'Package staging already exists: %s\n' "$stage" >&2; exit 1; fi
mkdir -p "$stage/DEBIAN" "$stage/opt/lan-messenger" "$stage/usr/bin" \
 "$stage/usr/share/applications" "$stage/usr/share/icons/hicolor/64x64/apps" "$stage/usr/share/doc/lan-messenger"
cp -a "$app/." "$stage/opt/lan-messenger/"
cp "$repo/linux/README.md" "$stage/usr/share/doc/lan-messenger/README.md"
cp "$repo/linux/THIRD-PARTY.md" "$stage/usr/share/doc/lan-messenger/THIRD-PARTY.md"
printf '#!/bin/sh\nexec /opt/lan-messenger/lan-messenger "$@"\n' > "$stage/usr/bin/lan-messenger"
chmod 755 "$stage/usr/bin/lan-messenger"
cat > "$stage/usr/share/applications/lan-messenger.desktop" <<'DESKTOP'
[Desktop Entry]
Type=Application
Name=LAN Messenger
Comment=Private messaging on your local network
Exec=lan-messenger
Icon=lan-messenger
Terminal=false
Categories=Network;InstantMessaging;
StartupWMClass=lan-messenger
DESKTOP
convert "$repo/windows/lan-messenger.ico[0]" -resize 64x64 "$stage/usr/share/icons/hicolor/64x64/apps/lan-messenger.png"
size="$(du -sk "$stage/opt/lan-messenger" | cut -f1)"
cat > "$stage/DEBIAN/control" <<CONTROL
Package: lan-messenger
Version: $version
Section: net
Priority: optional
Architecture: amd64
Maintainer: LAN Messenger project
Installed-Size: $size
Depends: libc6 (>= 2.35), libgcc-s1, libstdc++6, libicu74, libssl3t64, zlib1g, libx11-6, libxrandr2, libxi6, libxcursor1, libxext6, libxrender1, libxfixes3, libice6, libsm6, libfontconfig1, libfreetype6, libgtk-3-0t64, libsecret-1-0, gnome-keyring, pulseaudio-utils, ffmpeg, xdg-utils, libnotify-bin
Description: Private peer-to-peer LAN messaging for Linux Mint
 Native desktop client using LAN Messenger's existing verified TLS protocol.
 Self-contained .NET runtime. Messages, groups, attachments and local media adapters.
CONTROL
dpkg-deb --root-owner-group --build "$stage" "$out/lan-messenger_${version}_amd64.deb"
cp "$repo/linux/README.md" "$app/README-LINUX.md"
cp "$repo/linux/THIRD-PARTY.md" "$app/THIRD-PARTY.md"
tar -czf "$out/LanMessenger-${version}-Linux-x64.tar.gz" -C "$app" .
(cd "$out" && sha256sum "lan-messenger_${version}_amd64.deb" "LanMessenger-${version}-Linux-x64.tar.gz" > SHA256SUMS-Linux.txt)
printf 'Packages ready in %s\n' "$out"
