"""8 MiB File/Fast physical Wi-Fi smoke test. Requires the isolated test APKs."""
import base64
import hashlib
import pathlib
import queue
import subprocess
import sys
import threading
import time

profile = '--trace' in sys.argv
adb, serial, windows_ip, harness, output = [value for value in sys.argv[1:] if value != '--trace']
# Reuse the project's real line-protocol peer and process cleanup, without its test body.
sys.argv = [sys.argv[0], "unused-java", "unused-classes", harness, output]
prefix = (pathlib.Path(__file__).parents[1] / "integration.py").read_text(encoding="utf-8").split("# Seed a real 0.2 snapshot")[0]
exec(prefix)
device = None
server = None
try:
    server = Peer("cs", "physical-wifi", windows_ip)
    command = [adb, "-s", serial, "shell", "am", "instrument", "-w", "-e", "windowsAddress", windows_ip + ":44972", "-e", "windowsId", server.id, "net.lanmsg.performance/net.lanmsg.performance.PairedTransferInstrumentation"]
    if profile: command[-1:-1]=['-e','profileStages','true']
    print(f'MODE|physical-wifi|samplingTrace={profile}',flush=True)
    device = subprocess.Popen(command, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="utf-8")
    lines = queue.Queue()
    log = pathlib.Path(output) / "paired-instrumentation.txt"
    log.parent.mkdir(parents=True, exist_ok=True)
    def read():
        with log.open("w", encoding="utf-8") as stream:
            for line in device.stdout:
                stream.write(line); stream.flush(); lines.put(line.strip())
        lines.put(None)
    threading.Thread(target=read, daemon=True).start()
    phone_id = None
    end = time.monotonic() + 90
    while time.monotonic() < end:
        line = lines.get(timeout=90)
        if line is None:
            raise AssertionError(log.read_text(encoding="utf-8"))
        if "PAIRDATA|" in line:
            _, phone_id, code = line[line.index("PAIRDATA|"):].split("|")
            break
    assert phone_id, "Phone did not announce test identity"
    actual = server.command("CODE\t" + phone_id)[0][1]
    assert actual == code, "Cross-platform safety codes differ"
    server.command("VERIFY\t" + phone_id + "\t" + code)
    payload = bytes(range(256)) * 32768
    expected = hashlib.sha256(payload).hexdigest()
    source = work / "pc-fast.bin"; source.write_bytes(payload)
    started = time.monotonic()
    server.command("FILE\t" + phone_id + "\t" + b64("pc-file.bin") + "\t" + base64.b64encode(payload).decode())
    print(f"PREP|Windows|File|ms={(time.monotonic()-started)*1000:.3f}", flush=True)
    started = time.monotonic(); server.command("FASTFILE\t" + phone_id + "\t" + str(source))
    print(f"PREP|Windows|Fast|ms={(time.monotonic()-started)*1000:.3f}", flush=True)
    received = set()
    end = time.monotonic() + 240
    while time.monotonic() < end and len(received) < 2:
        for row in server.command("CONV\t" + phone_id):
            if row[2] != phone_id or row[1] in received:
                continue
            name = base64.b64decode(row[7]).decode()
            if not name.startswith("phone-"):
                continue
            target = work / name; started = time.monotonic()
            server.command("DOWNLOADTO\t" + phone_id + "\t" + row[1] + "\t" + str(target))
            elapsed = time.monotonic()-started
            assert hashlib.sha256(target.read_bytes()).hexdigest() == expected
            received.add(row[1]); print(f"PASS|Android-to-Windows|{name}|bytes={len(payload)}|ms={elapsed*1000:.3f}|MiBps={8/elapsed:.3f}|sha256={expected}", flush=True)
        time.sleep(.2)
    assert len(received) == 2, "Missing phone File/Fast offers"
    server.send(phone_id, "PAIR-DONE")
    result = device.wait(timeout=120)
    assert result == 0 and "PASS: paired File/Fast" in log.read_text(encoding="utf-8"), log.read_text(encoding="utf-8")
    subprocess.run([adb, "-s", serial, "pull", "/sdcard/Android/data/net.lanmsg.chat.performance/files/paired.txt", str(pathlib.Path(output)/"paired-phone.txt")], check=True)
    if profile:subprocess.run([adb,'-s',serial,'pull','/sdcard/Android/data/net.lanmsg.chat.performance/files/transfer.trace',str(pathlib.Path(output)/'transfer.trace')],check=True)
    print("PASS: paired physical Wi-Fi File/Fast both directions, SHA-256 verified", flush=True)
finally:
    if server:
        server.stop()
    if device and device.poll() is None:
        subprocess.run([adb, "-s", serial, "shell", "am", "force-stop", "net.lanmsg.chat.performance"], check=False)
        device.terminate(); device.wait(timeout=10)
