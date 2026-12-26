"""Read-only acceptance probe for the installed Linux package and default profile."""
import hashlib
import json
import os
import pathlib
import subprocess
import time

app=pathlib.Path("/opt/lan-messenger")
profile=pathlib.Path.home()/".local/share/lan-messenger"
pid=int(subprocess.check_output(["pgrep","-x","lan-messenger"],text=True).strip())
def ticks():
    fields=pathlib.Path(f"/proc/{pid}/stat").read_text().split()
    return int(fields[13])+int(fields[14])
before=ticks();start=time.monotonic();time.sleep(3);elapsed=time.monotonic()-start
cpu=(ticks()-before)/os.sysconf("SC_CLK_TCK")/elapsed*100
rss=int(pathlib.Path(f"/proc/{pid}/statm").read_text().split()[1])*os.sysconf("SC_PAGE_SIZE")
checks=[]
def check(condition,name):
    if not condition:raise AssertionError(name)
    checks.append(name)
check(os.readlink(f"/proc/{pid}/exe")==str(app/"lan-messenger"),"running installed executable")
check((profile.stat().st_mode&0o777)==0o700,"private profile directory")
for name in ["identity.sec","state.txt"]:
    check((profile/name).stat().st_mode&0o777==0o600,"private "+name)
check(pathlib.Path("/usr/share/applications/lan-messenger.desktop").exists(),"desktop launcher installed")
check(pathlib.Path("/usr/share/icons/hicolor/64x64/apps/lan-messenger.png").exists(),"application icon installed")
config=json.loads((app/"lan-messenger.runtimeconfig.json").read_text())
check(any(x["version"]=="9.0.22" for x in config["runtimeOptions"]["includedFrameworks"]),"self-contained runtime 9.0.22")
for name in ["libSkiaSharp.so","libHarfBuzzSharp.so"]:
    library=next(app.rglob(name));result=subprocess.run(["ldd",str(library)],capture_output=True,text=True)
    check(result.returncode==0 and "not found" not in result.stdout,"native dependencies resolved "+name)
check(subprocess.run(["pgrep","-x","subnetdesk"],stdout=subprocess.DEVNULL).returncode==0,"SubnetDesk remains available")
print(json.dumps({"passed":True,"checks":checks,"pid":pid,"idle_cpu_percent_one_core_3s":round(cpu,2),"rss_mib":round(rss/1024**2,2),"installed_dll_sha256":hashlib.sha256((app/"lan-messenger.dll").read_bytes()).hexdigest()},indent=2))
