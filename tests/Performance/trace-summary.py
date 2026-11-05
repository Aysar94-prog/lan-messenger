"""Count method entries in Android's non-streaming dual-clock v3 trace files."""
import collections
import struct
import sys
from pathlib import Path

data = Path(sys.argv[1]).read_bytes()
marker = data.index(b"*end\n") + len(b"*end\n")
header = data[:marker].decode("utf-8", errors="replace")
methods = {}
signatures = {}
threads = {}
section = ""
for line in header.splitlines():
    if line.startswith("*"):
        section = line
    elif section == "*methods":
        parts = line.split("\t")
        methods[int(parts[0], 16)] = ".".join(parts[1:3])
        signatures[int(parts[0], 16)] = parts[3]
    elif section == "*threads":
        number, name = line.split("\t", 1)
        threads[int(number)] = name
magic, version, offset = struct.unpack_from("<4sHH", data, marker)
if magic != b"SLOW" or version != 3:
    raise ValueError(f"Unsupported trace: {magic!r}, version {version}")
record_size = struct.unpack_from("<H", data, marker + 16)[0]
counts = collections.Counter()
by_thread = collections.Counter()
details = collections.Counter()
stacks = collections.defaultdict(list)
cpu_time = collections.Counter()
wall_time = collections.Counter()
for position in range(marker + offset, len(data) - record_size + 1, record_size):
    method = struct.unpack_from("<I", data, position + 2)[0]
    thread = struct.unpack_from("<H", data, position)[0]
    cpu, wall = struct.unpack_from('<II',data,position+6)
    key=method&~3; action=method&3
    if action==0:stacks[thread].append((key,cpu,wall))
    elif action in (1,2):
        stack=stacks[thread]
        if stack and stack[-1][0]==key:
            _,started_cpu,started_wall=stack.pop();cpu_time[key]+=(cpu-started_cpu)&0xffffffff;wall_time[key]+=(wall-started_wall)&0xffffffff
    if method & 3 == 0:
        counts[methods.get(method, hex(method))] += 1
        thread = struct.unpack_from("<H", data, position)[0]
        by_thread[(methods.get(method, hex(method)), threads.get(thread, str(thread)))] += 1
        name = methods.get(method, hex(method))
        if "readAttachment" in name or "inlineBitmap" in name or "BitmapFactory.decodeByteArray" in name:
            details[(name, signatures.get(method, ""), threads.get(thread, str(thread)))] += 1
for method, count in sorted(counts.items()):
    if "net/lanmsg/chat" in method or "net.lanmsg.chat" in method:
        print(f"METHOD|{method}|entries={count}")
for (method, thread), count in sorted(by_thread.items()):
    if "readAttachment" in method or "inlineBitmap" in method or method.endswith("MainActivity.render"):
        print(f"METHODTHREAD|{method}|{thread}|entries={count}")
print("TRACE_OVERFLOW|" + str("data-file-overflow=true" in header).lower())
if '--stages' in sys.argv:
    assert 'data-file-overflow=true' not in header,'Incomplete transfer trace'
    selected=[key for key in cpu_time if any(part in methods.get(key,'') for part in ('MessageDigest','Cipher.','FileInputStream.read','FileOutputStream.write','RandomAccessFile','Conscrypt','TransferManager','AttachmentStore','DirectDownload'))]
    for key in sorted(selected,key=lambda key:cpu_time[key],reverse=True)[:45]:print(f'STAGECPU|{methods[key]}|inclusiveCpuMs={cpu_time[key]/1000:.3f}|inclusiveWallMs={wall_time[key]/1000:.3f}')
    print('LIMIT|sampling trace; inclusive methods overlap; short/native calls can be missed; not additive pipeline latency')
for (method, signature, thread), count in sorted(details.items()):
    print(f"METHODDETAIL|{method}{signature}|{thread}|entries={count}")
if "--assert-worker" in sys.argv:
    assert "data-file-overflow=true" not in header, "Incomplete image trace"
    assert any("readAttachment" in method and thread == "lan-thumbnails" for method, thread in by_thread), "No worker attachment reads captured"
    assert not any(("readAttachment" in method or "BitmapFactory.decodeByteArray" in method) and thread == "main" for method, thread in by_thread), "Attachment read/decode ran on main thread"
    print("PASS|complete-image-worker-trace")
