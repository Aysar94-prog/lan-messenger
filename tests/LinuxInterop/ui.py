"""Exercise the physical Mint desktop with an isolated Windows peer.

Requires a running Linux UI using a disposable profile on port 43872. The script
pauses for visual comparison of the full safety code before confirming verification.
"""
import base64
import pathlib
import subprocess
import sys
import time
from run import Peer

root=pathlib.Path(__file__).resolve().parents[2]
out=root.parent/"outputs/.build/linux/ui-peer"
out.mkdir(parents=True,exist_ok=True)
key=str(pathlib.Path.home()/".ssh/lan-messenger-mini")
host="aysar@192.168.50.104"
ssh=["ssh","-i",key,host]
env="export DISPLAY=:0 XAUTHORITY=/home/aysar/.Xauthority; "
def remote(command):return subprocess.check_output(ssh+[env+command],text=True).strip()
peer=None;tunnel=None
try:
    peer=Peer(["dotnet",str(root.parent/"outputs/.build/linux/windows-peer/WindowsPeer.dll"),str(out/"profile"),"45982"])
    tunnel=subprocess.Popen(["ssh","-i",key,"-o","ExitOnForwardFailure=yes","-N","-L","43872:127.0.0.1:43872","-R","45982:127.0.0.1:45982",host])
    time.sleep(1)
    peer.cmd("ADD","127.0.0.1:43872")
    target=peer.data("PEERS")[0]["Id"]
    code=peer.cmd("CODE",target)[0].split("\t")[1]
    peer.cmd("VERIFY",target,code)
    time.sleep(2)
    window=remote('xdotool search --onlyvisible --name "LAN Messenger"').splitlines()[0]
    remote(f"xdotool windowactivate --sync {window} mousemove --window {window} 100 145 click 1; sleep 1; xdotool mousemove --window {window} 350 182 click 1; sleep 1; import -window root /home/aysar/lan-messenger/outputs/ui-safety.png")
    subprocess.run(["scp","-i",key,host+":lan-messenger/outputs/ui-safety.png",str(out/"safety.png")],check=True)
    print("EXPECTED COMPLETE SAFETY CODE:",code,flush=True)
    print("SCREENSHOT:",out/"safety.png",flush=True)
    input("Compare visually, then confirm Codes match in the Linux dialog. Press Enter here after confirmation. ")
    peer.cmd("SEND",target,base64.b64encode("Hello Linux Mint — مرحبا من ويندوز".encode()).decode())
    time.sleep(2)
    remote(f'xdotool mousemove --window {window} 550 735 click 1; xdotool key --clearmodifiers ctrl+a; xdotool type --clearmodifiers "Mint GUI to Windows"; xdotool key --clearmodifiers Return')
    end=time.monotonic()+25
    while time.monotonic()<end:
        messages=peer.data("MESSAGES",target)
        if any(m["Text"]=="Mint GUI to Windows" for m in messages):break
        time.sleep(.25)
    assert any(m["Text"]=="Mint GUI to Windows" for m in messages),"GUI message was not delivered"
    print("PASS: real Mint GUI sends to Windows peer",flush=True)
    assert any(m["Text"].startswith("Hello Linux Mint") and m["Status"]=="Seen" for m in messages),"GUI did not mark inbound message as read"
    print("PASS: real Mint GUI receives and reads Unicode Windows message",flush=True)
    remote(f'import -window {window} /home/aysar/lan-messenger/outputs/ui-conversation.png')
    subprocess.run(["scp","-i",key,host+":lan-messenger/outputs/ui-conversation.png",str(out/"conversation.png")],check=True)
    (out/"result.txt").write_text("PASS: GUI safety-code verification, outbound message, inbound Unicode/Seen receipt.\n",encoding="utf-8")
finally:
    if peer:peer.close()
    if tunnel:tunnel.terminate();tunnel.wait(timeout=5)
