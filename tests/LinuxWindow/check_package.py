"""Check the finished Linux packages without installing them.   usage: check_package.py <build root>"""
import hashlib
import io
import json
import pathlib
import re
import struct
import sys
import tarfile

root = pathlib.Path(sys.argv[1])
app = root / "app"
repo = pathlib.Path(__file__).resolve().parents[2]
version = re.search(r"<Version>([^<]+)<", (repo / "linux/LanMessenger.Linux.csproj").read_text("utf-8")).group(1)
passed = 0


def check(ok, name):
    global passed
    if not ok:
        sys.exit("FAIL: " + name)
    print("PASS: " + name)
    passed += 1


def members(blob):
    with tarfile.open(fileobj=io.BytesIO(blob)) as tar:
        return {m.name: (m, tar.extractfile(m).read() if m.isfile() else None) for m in tar}


def elf_needs(data):
    """The shared libraries an x86-64 ELF file asks for."""
    offset, = struct.unpack_from("<Q", data, 32)
    size, count = struct.unpack_from("<HH", data, 54)
    heads = [struct.unpack_from("<IIQQQQQQ", data, offset + i * size) for i in range(count)]
    place = lambda address: next(address - h[3] + h[2] for h in heads if h[0] == 1 and h[3] <= address < h[3] + h[5])
    dynamic = next(h for h in heads if h[0] == 2)
    tags = [struct.unpack_from("<qQ", data, dynamic[2] + i) for i in range(0, dynamic[5], 16)]
    names = place(next(v for t, v in tags if t == 5))
    return {data[names + v:data.index(b"\0", names + v)].decode() for t, v in tags if t == 1}


raw = (root / f"lan-messenger_{version}_amd64.deb").read_bytes()
check(raw[:8] == b"!<arch>\n", "the .deb is an ar archive")
parts, at = [], 8
while at < len(raw):
    head = raw[at:at + 60]
    size = int(head[48:58])
    check(head[58:] == b"`\n", "entry header " + head[:16].decode().strip())
    parts.append((head[:16].decode().strip(), raw[at + 60:at + 60 + size]))
    at += 60 + size + size % 2
check([n for n, _ in parts] == ["debian-binary", "control.tar.gz", "data.tar.gz"] and parts[0][1] == b"2.0\n", "the parts dpkg expects, in order")
control = members(parts[1][1])["./control"][1].decode()
check(f"\nVersion: {version}\n" in control and "\nArchitecture: amd64\n" in control and control.endswith("\n") and "\r" not in control, "control file")
data = members(parts[2][1])
check(all(m.uid == m.gid == 0 and m.uname == "root" for m, _ in data.values()), "everything belongs to root")
check(all(m.mode == 0o755 for m, _ in data.values() if m.isdir()), "folders can be opened")
modes = lambda tree: {n: m.mode for n, (m, _) in tree.items() if m.isfile() and m.mode != 0o644}
check(modes(data) == dict.fromkeys(["./opt/lan-messenger/lan-messenger", "./opt/lan-messenger/createdump", "./usr/bin/lan-messenger"], 0o755), "the programs can be started, and nothing else")
check(all(n == "." or (n.rpartition("/")[0] in data) for n in data), "every folder comes with its parents")
check(not any(b"\r" in data[n][1] for n in ("./usr/bin/lan-messenger", "./usr/share/applications/lan-messenger.desktop")), "Unix line ends in the launchers")
check(data["./usr/share/icons/hicolor/64x64/apps/lan-messenger.png"][1][:8] == b"\x89PNG\r\n\x1a\n" and struct.unpack(">II", data["./usr/share/icons/hicolor/64x64/apps/lan-messenger.png"][1][16:24]) == (64, 64), "64x64 icon")
prefix = "./opt/lan-messenger/"
packed = {n[len(prefix):]: d for n, (m, d) in data.items() if m.isfile() and n.startswith(prefix)}
built = {p.relative_to(app).as_posix(): p.read_bytes() for p in app.rglob("*") if p.is_file()}
check(packed == built, f"the .deb holds the {len(built)} built files, byte for byte")
archive = members((root / f"LanMessenger-{version}-Linux-x64.tar.gz").read_bytes())
check(modes(archive) == {"./lan-messenger": 0o755, "./createdump": 0o755}, "the same in the portable archive")
portable = {n[2:]: d for n, (m, d) in archive.items() if m.isfile()}
check({n: d for n, d in portable.items() if n not in ("README-LINUX.md", "THIRD-PARTY.md")} == built and len(portable) == len(built) + 2, "and so does the portable archive")
native = {n: d for n, d in built.items() if n.endswith(".so") or n in ("lan-messenger", "createdump")}
check(all(d[:5] == b"\x7fELF\x02" and struct.unpack_from("<H", d, 18)[0] == 62 for d in native.values()), f"{len(native)} native files are for 64-bit Linux")
check({"libSkiaSharp.so", "libHarfBuzzSharp.so", "libcoreclr.so"} <= native.keys() and not any(n.endswith((".exe", "av_libglesv2.dll")) for n in built), "with the drawing libraries and nothing for Windows")
known = {"libc.so.6", "libm.so.6", "libdl.so.2", "libpthread.so.0", "librt.so.1", "ld-linux-x86-64.so.2", "libgcc_s.so.1", "libstdc++.so.6", "libfontconfig.so.1", "liblttng-ust.so.0", "liblttng-ust.so.1", "libz.so.1"}
needs = set().union(*(elf_needs(d) for d in native.values()))
check(needs <= known | {pathlib.PurePosixPath(n).name for n in native}, "native files need only libraries of the listed packages, saw " + ", ".join(sorted(needs)))
runtime = json.loads(built["lan-messenger.runtimeconfig.json"])["runtimeOptions"]["includedFrameworks"]
check(any(f["version"] == "9.0.22" for f in runtime), "runtime 9.0.22 inside")
check(version.encode("utf-16-le") in built["lan-messenger.dll"], "the program carries the version")
check(not any(re.search(r"\.(sec|keystore|pfx|key)$|id_ed25519|state\.txt", n) for n in portable), "no keys or profiles")
sums = dict(reversed(line.split("  ")) for line in (root / "SHA256SUMS-Linux.txt").read_text().splitlines())
check(len(sums) == 2 and all(hashlib.sha256((root / n).read_bytes()).hexdigest() == h for n, h in sums.items()), "checksums")
print(f"RESULT: {passed} checks passed")
