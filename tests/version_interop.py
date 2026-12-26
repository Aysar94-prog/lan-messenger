"""The previous release's engines against the current ones, in every pairing.

Same arguments as the other suites; the old builds come from LANMSG_OLD_CSHARP (CsharpHarness.dll) and
LANMSG_OLD_JAVA (class folder).
"""
import os, pathlib
exec(pathlib.Path(__file__).with_name('integration.py').read_text(encoding='utf-8').split('# Seed a real 0.2 snapshot')[0])

current={'cs':dotnet_dll,'java':java_classes}
previous={'cs':os.environ['LANMSG_OLD_CSHARP'],'java':os.environ['LANMSG_OLD_JAVA']}
def start(kind,key,ip,builds):
    global dotnet_dll,java_classes
    dotnet_dll,java_classes=builds['cs'],builds['java']
    return Peer(kind,key,ip)

try:
    old={'cs':start('cs','Old-Windows','127.0.0.2',previous),'java':start('java','Old-Android','127.0.0.3',previous)}
    new={'cs':start('cs','New-Windows','127.0.0.4',current),'java':start('java','New-Android','127.0.0.5',current)}
    for a in old.values():
        for b in new.values():
            pair(a,b)
            quoted='> '+a.key+': earlier text\nمرحبا reply'
            a.send(b.id,'From '+a.key);b.send(a.id,quoted)
            wait_for(lambda:has(b,'From '+a.key,'Received') and has(a,'From '+a.key,'Delivered') and has(a,quoted,'Received') and has(b,quoted,'Delivered'),f'{a.key} and {b.key} exchange messages')
            a.command('READ\t'+b.id);b.command('READ\t'+a.id)
            wait_for(lambda:has(b,quoted,'Seen') and has(a,'From '+a.key,'Seen'),f'{a.key} and {b.key} exchange read receipts')
    pair(old['cs'],old['java']);pair(new['cs'],new['java'])
    members=[old['java'],new['cs'],new['java']]
    group=old['cs'].command('GROUP\t'+b64('Mixed versions')+'\t'+','.join(m.id for m in members))[0][1]
    wait_for(lambda:all(any(r[0]=='G' and r[1]==group for r in m.state()) for m in members),'a group created by the old version reaches everyone')
    new['cs'].send(group,'New to all')
    wait_for(lambda:all(has(m,'New to all','Received') for m in [old['cs'],old['java'],new['java']]),'a group message from the new version reaches old and new members')
    # An update and a step back: each version opens the other's store.
    ids=(old['cs'].id,new['cs'].id)
    old['cs'].stop();new['cs'].stop()
    old['cs']=start('cs','Old-Windows','127.0.0.2',current);new['cs']=start('cs','New-Windows','127.0.0.4',previous)
    assert (old['cs'].id,new['cs'].id)==ids and has(old['cs'],'New to all','Received') and has(new['cs'],'From Old-Android','Seen')
    print('PASS: Windows history and identity open in 3.2 after 3.1, and in 3.1 after 3.2',flush=True)
    old['cs'].send(new['cs'].id,'After swapping versions')
    wait_for(lambda:has(new['cs'],'After swapping versions','Received'),'messages still flow after swapping versions')
    ids=(old['java'].id,new['java'].id)
    old['java'].stop();new['java'].stop()
    old['java']=start('java','Old-Android','127.0.0.3',current);new['java']=start('java','New-Android','127.0.0.5',previous)
    assert (old['java'].id,new['java'].id)==ids and has(old['java'],'New to all','Received') and has(new['java'],'New to all','Received')
    print('PASS: Android history and identity open in 3.2 after 3.1, and in 3.1 after 3.2',flush=True)
    print('ALL VERSION INTEROP CHECKS PASSED',flush=True)
finally:
    for p in processes:
        if p.poll() is None:p.kill()
    for p in processes:
        try:p.wait(timeout=5)
        except subprocess.TimeoutExpired:pass
