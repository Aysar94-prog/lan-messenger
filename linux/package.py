"""Make the .deb and the portable archive from a published app, on Linux or Windows.

usage: python3 linux/package.py <build root>      (the folder that holds app/)
Ownership and permissions are written here, not copied, because Windows does not keep them.
"""
import concurrent.futures
import gzip
import hashlib
import io
import pathlib
import re
import subprocess
import sys
import tarfile
import time

repo = pathlib.Path(__file__).resolve().parent.parent
linux = repo / "linux"
out = pathlib.Path(sys.argv[1]).resolve()
app = out / "app"
version = re.search(r"<Version>([^<]+)</Version>", (linux / "LanMessenger.Linux.csproj").read_text("utf-8")).group(1)
deb = out / f"lan-messenger_{version}_amd64.deb"
portable = out / f"LanMessenger-{version}-Linux-x64.tar.gz"
now = int(time.time())

LAUNCHER = '#!/bin/sh\nexec /opt/lan-messenger/lan-messenger "$@"\n'
DESKTOP = """[Desktop Entry]
Type=Application
Name=LAN Messenger
Comment=Private messaging on your local network
Exec=lan-messenger
Icon=lan-messenger
Terminal=false
Categories=Network;InstantMessaging;
StartupWMClass=lan-messenger
"""
CONTROL = """Package: lan-messenger
Version: {version}
Section: net
Priority: optional
Architecture: amd64
Maintainer: LAN Messenger project
Installed-Size: {size}
Depends: libc6 (>= 2.35), libgcc-s1, libstdc++6, libicu74, libssl3t64, zlib1g, libx11-6, libxrandr2, libxi6, libxcursor1, libxext6, libxrender1, libxfixes3, libice6, libsm6, libfontconfig1, libfreetype6, libgtk-3-0t64, libsecret-1-0, gnome-keyring, pulseaudio-utils, ffmpeg, xdg-utils, libnotify-bin
Description: Private peer-to-peer LAN messaging for Linux Mint
 Native desktop client using LAN Messenger's existing verified TLS protocol.
 Self-contained .NET runtime. Messages, groups, attachments and local media adapters.
"""


def text(path):
    """A text file with Unix line ends, whatever the checkout uses."""
    return path.read_bytes().replace(b"\r\n", b"\n")


def icon():
    source = repo / "windows/lan-messenger.ico"
    try:
        from PIL import Image
    except ImportError:
        return subprocess.run(["convert", f"{source}[0]", "-resize", "64x64", "png:-"], check=True, capture_output=True).stdout
    with Image.open(source) as image:
        image.size = (64, 64)
        data = io.BytesIO()
        image.convert("RGBA").save(data, "PNG")
        return data.getvalue()


class Tree:
    """A tar archive owned by root, with parent folders added once."""

    def __init__(self, stream):
        self.tar = tarfile.open(fileobj=stream, mode="w", format=tarfile.GNU_FORMAT)
        self.folders = set()

    def folder(self, name):
        if name in self.folders:
            return
        if name != ".":
            self.folder(name.rpartition("/")[0])
        self.folders.add(name)
        self._add(name, 0o755, None)

    def file(self, name, data, mode=0o644):
        self.folder(name.rpartition("/")[0])
        self._add(name, mode, data)

    def _add(self, name, mode, data):
        info = tarfile.TarInfo(name)
        info.mode, info.mtime, info.uname, info.gname = mode, now, "root", "root"
        if data is None:
            info.type = tarfile.DIRTYPE
            self.tar.addfile(info)
        else:
            info.size = len(data)
            self.tar.addfile(info, io.BytesIO(data))

    def add_app(self, prefix):
        for path in sorted(p for p in app.rglob("*") if p.is_file()):
            # The program and .NET's crash helper are the only files that are started by name.
            name = path.relative_to(app).as_posix()
            self.file(f"{prefix}/{name}", path.read_bytes(), 0o755 if name in ("lan-messenger", "createdump") else 0o644)


def build_deb():
    size = sum(p.stat().st_size for p in app.rglob("*") if p.is_file()) // 1024
    control, data = io.BytesIO(), io.BytesIO()
    with gzip.GzipFile(fileobj=control, mode="wb", mtime=now) as stream:
        tree = Tree(stream)
        tree.file("./control", CONTROL.format(version=version, size=size).encode())
        tree.tar.close()
    with gzip.GzipFile(fileobj=data, mode="wb", mtime=now) as stream:
        tree = Tree(stream)
        tree.add_app("./opt/lan-messenger")
        tree.file("./usr/bin/lan-messenger", LAUNCHER.encode(), 0o755)
        tree.file("./usr/share/applications/lan-messenger.desktop", DESKTOP.encode())
        tree.file("./usr/share/icons/hicolor/64x64/apps/lan-messenger.png", icon())
        for name in ("README.md", "THIRD-PARTY.md"):
            tree.file(f"./usr/share/doc/lan-messenger/{name}", text(linux / name))
        tree.tar.close()
    with open(deb, "xb") as f:
        f.write(b"!<arch>\n")
        for name, body in (("debian-binary", b"2.0\n"), ("control.tar.gz", control.getvalue()), ("data.tar.gz", data.getvalue())):
            f.write(f"{name:<16}{now:<12}{0:<6}{0:<6}{'100644':<8}{len(body):<10}`\n".encode())
            f.write(body + b"\n" * (len(body) % 2))


def build_portable():
    with open(portable, "xb") as raw, gzip.GzipFile(fileobj=raw, mode="wb", mtime=now) as stream:
        tree = Tree(stream)
        tree.add_app(".")
        tree.file("./README-LINUX.md", text(linux / "README.md"))
        tree.file("./THIRD-PARTY.md", text(linux / "THIRD-PARTY.md"))
        tree.tar.close()


if not (app / "lan-messenger").is_file():
    sys.exit(f"No published app in {app}")
for package in (deb, portable):
    if package.exists():
        sys.exit(f"Package already exists: {package}")
subprocess.run([sys.executable, "-X", "utf8", str(linux / "collect-notices.py"), str(linux / "obj/project.assets.json"), str(app / "licenses")], check=True)
with concurrent.futures.ThreadPoolExecutor() as pool:
    for job in [pool.submit(build_deb), pool.submit(build_portable)]:
        job.result()
sums = "".join(f"{hashlib.sha256(p.read_bytes()).hexdigest()}  {p.name}\n" for p in (deb, portable))
(out / "SHA256SUMS-Linux.txt").write_bytes(sums.encode())
print(sums + f"Packages ready in {out}")
