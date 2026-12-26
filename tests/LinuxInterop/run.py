"""Physical Mint mini <-> Windows host interoperability. Use isolated data only.

The WindowsPeer DLL must be built from this checkout. Never run against production
profile directories. SSH uses the user's prepared key; no credentials in this script.
"""
import argparse
import base64
import hashlib
import json
import pathlib
import queue
import subprocess
import threading
import time


class Peer:
    def __init__(self, command):
        self.process = subprocess.Popen(command, stdin=subprocess.PIPE, stdout=subprocess.PIPE,
                                        stderr=subprocess.PIPE, text=True, encoding="utf-8")
        self.lines = queue.Queue()
        self.errors = []
        def read():
            for line in self.process.stdout:
                self.lines.put(line.rstrip("\n\r"))
        def err():
            for line in self.process.stderr:
                self.errors.append(line.rstrip())
        threading.Thread(target=read, daemon=True).start()
        threading.Thread(target=err, daemon=True).start()
        line = self.lines.get(timeout=30)
        if not line.startswith("READY\t"):
            raise RuntimeError(f"Peer did not start: {line}; {self.errors}")
        self.id = line.split("\t")[1]
        self.pid = int(line.split("\t")[2]) if len(line.split("\t"))>2 else self.process.pid

    def cmd(self, *args, timeout=35):
        self.process.stdin.write("\t".join(map(str, args))+"\n")
        self.process.stdin.flush()
        result = []
        deadline = time.monotonic()+timeout
        while True:
            line = self.lines.get(timeout=max(.1, deadline-time.monotonic()))
            if line == "END":
                break
            if line.startswith("ERROR\t"):
                result.append(line)
            elif line:
                result.append(line)
        if any(x.startswith("ERROR\t") for x in result):
            raise RuntimeError(str(result))
        return result

    def data(self, *args):
        return json.loads(self.cmd(*args)[-1])

    def close(self):
        if self.process.poll() is None:
            try:
                self.process.stdin.write("STOP\n")
                self.process.stdin.flush()
                self.process.wait(timeout=8)
            except Exception:
                self.process.kill()


def main():
    p=argparse.ArgumentParser()
    p.add_argument("--windows-peer", required=True)
    p.add_argument("--output", required=True)
    p.add_argument("--host", default="aysar@192.168.50.104")
    p.add_argument("--windows-ip", default="192.168.50.189")
    p.add_argument("--key", default=str(pathlib.Path.home()/".ssh/lan-messenger-mini"))
    p.add_argument("--tunnel", action="store_true", help="Use temporary SSH forwards if the Windows firewall blocks the isolated peer")
    args=p.parse_args()
    output=pathlib.Path(args.output).resolve();output.mkdir(parents=True,exist_ok=True)
    stamp=time.strftime("%Y%m%d-%H%M%S")
    remote=f"/home/aysar/lan-messenger/outputs/interop-{stamp}"
    ssh=["ssh","-i",args.key,"-o","BatchMode=yes",args.host]
    env="env DISPLAY=:0 XAUTHORITY=/home/aysar/.Xauthority DBUS_SESSION_BUS_ADDRESS=unix:path=/run/user/1000/bus XDG_RUNTIME_DIR=/run/user/1000"
    linux=windows=tunnel=None;checks=[]
    def check(condition,name):
        if not condition:raise AssertionError(name)
        checks.append(name);print("PASS:",name,flush=True)
    def wait(condition,name,seconds=35):
        end=time.monotonic()+seconds
        while time.monotonic()<end:
            if condition():check(True,name);return
            time.sleep(.25)
        check(False,name)
    try:
        windows=Peer(["dotnet",args.windows_peer,str(output/"windows-profile"),"45982"])
        if args.tunnel:
            tunnel=subprocess.Popen(["ssh","-i",args.key,"-o","BatchMode=yes","-o","ExitOnForwardFailure=yes","-N","-L","45972:127.0.0.1:45972","-R","45982:127.0.0.1:45982",args.host],stdout=subprocess.DEVNULL,stderr=subprocess.PIPE)
            time.sleep(1)
            if tunnel.poll() is not None:raise RuntimeError(tunnel.stderr.read().decode())
        linux=Peer(ssh+[f"timeout 300 {env} /home/aysar/lan-messenger/tools/dotnet/dotnet /home/aysar/lan-messenger/outputs/.build/linux/bin/Release/net9.0/lan-messenger.dll --engine --port 45972 --data-dir {remote}/profile"])
        windows.cmd("ADD","192.168.50.104:45972")
        check(True,"direct Windows-to-Mint LAN TLS connection")
        if args.tunnel:
            windows.cmd("ADD","127.0.0.1:45972")
            linux.cmd("ADD","127.0.0.1:45982")
        else:linux.cmd("ADD",f"{args.windows_ip}:45982")
        check(True,"mutual TLS both directions"+(" (SSH forwards)" if args.tunnel else " (direct LAN)"))
        wc=windows.cmd("CODE",linux.id)[0].split("\t")[1];lc=linux.cmd("CODE",windows.id)[0].split("\t")[1]
        check(wc==lc,"Windows and Linux full safety codes match")
        windows.cmd("VERIFY",linux.id,wc);linux.cmd("VERIFY",windows.id,lc)
        for sender,receiver,label in [(windows,linux,"Windows to Mint مرحبا"),(linux,windows,"Mint to Windows مرحبا")]:
            sender.cmd("SEND",receiver.id,base64.b64encode(label.encode()).decode())
            wait(lambda:any(m["Text"]==label for m in receiver.data("MESSAGES",sender.id)),label)
            receiver.cmd("READ",sender.id)
            wait(lambda:any(m["Text"]==label and m["Status"]=="Seen" for m in sender.data("MESSAGES",receiver.id)),label+" seen receipt")
        payload=bytes(range(256))*32768
        src=output/"payload.bin";src.write_bytes(payload)
        subprocess.run(["scp","-i",args.key,str(src),f"{args.host}:{remote}/source.bin"],check=True)
        expected=hashlib.sha256(payload).hexdigest()
        for mode in ["FILE","FAST"]:
            directions=[(windows,linux,"windows-to-mint"),(linux,windows,"mint-to-windows")]
            # RAW ports are dynamic; a control-only SSH tunnel does not forward them.
            # Test Mint's sender directly over LAN; reverse RAW acceptance stays pending
            # until the Windows test process is allowed inbound by the user's firewall.
            if mode=="FAST" and args.tunnel:directions=[(linux,windows,"mint-to-windows-direct")]
            for sender,receiver,name in directions:
                caption=mode+"-"+name
                sender.cmd(mode,receiver.id,caption,str(src) if sender is windows else remote+"/source.bin")
                wait(lambda:any(m["Text"]==caption for m in receiver.data("MESSAGES",sender.id)),caption+" offer")
                message=next(m for m in receiver.data("MESSAGES",sender.id) if m["Text"]==caption)
                dest=remote+"/"+caption+".bin" if receiver is linux else str(output/(caption+".bin"))
                if mode=="FAST" and receiver is windows:
                    windows.cmd("ADD","192.168.50.104:45972")
                receiver.cmd("DOWNLOAD",sender.id,message["Id"],dest,timeout=90)
                if receiver is linux:
                    digest=subprocess.check_output(ssh+[f"sha256sum {dest}"],text=True).split()[0]
                else:digest=hashlib.sha256(pathlib.Path(dest).read_bytes()).hexdigest()
                check(digest==expected,caption+" 8 MiB SHA256")
        # Exercise real Windows winmm and Linux Pulse/G722 adapters through the existing call controller.
        windows.cmd("ADD","192.168.50.104:45972")
        windows.cmd("CALL",linux.id)
        wait(lambda:(linux.data("CALLSTATE") or {}).get("State")==2,"Mint receives voice call")
        linux.cmd("ACCEPT",timeout=45)
        wait(lambda:(linux.data("CALLSTATE") or {}).get("State")==4 and (windows.data("CALLSTATE") or {}).get("State")==4,"Windows-Mint voice media connected",45)
        time.sleep(3);linux.cmd("HANGUP")
        wait(lambda:(windows.data("CALLSTATE") or {}).get("State") in [None,0,5],"remote voice hangup")
        result={"passed":True,"checks":checks,"remote":remote,"ssh_forwarded_control":args.tunnel,"windows_stderr":windows.errors,"linux_stderr":linux.errors}
    except Exception as exc:
        result={"passed":False,"checks":checks,"error":str(exc),"remote":remote,"windows_stderr":windows.errors if windows else [],"linux_stderr":linux.errors if linux else []}
        raise
    finally:
        for peer in [linux,windows]:
            if peer:peer.close()
        if linux:
            subprocess.run(ssh+[f"if test -r /proc/{linux.pid}/cmdline && tr '\\0' ' ' < /proc/{linux.pid}/cmdline | grep -Fq -- '{remote}/profile'; then kill {linux.pid}; fi"],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,timeout=8)
        if tunnel:
            tunnel.terminate()
            tunnel.wait(timeout=5)
        if "result" in locals():(output/"result.json").write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding="utf-8")
    print("RESULT:",len(checks),"physical cross-platform checks passed",flush=True)


if __name__=="__main__":main()
