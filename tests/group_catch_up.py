"""A member who was away gets what was missed from another member, also in a group with a long recent history.

Same arguments as the other suites. With LANMSG_OLD_CSHARP and LANMSG_OLD_JAVA set, the previous release's
engines also pass messages on to the current ones.
"""
import os, pathlib
exec(pathlib.Path(__file__).with_name('integration.py').read_text(encoding='utf-8').split('# Seed a real 0.2 snapshot')[0])
HISTORY=1000  # One frame holds about 440 ids.
current=(dotnet_dll,java_classes);previous=(os.environ.get('LANMSG_OLD_CSHARP'),os.environ.get('LANMSG_OLD_JAVA'))
def start(kind,key,ip,builds):
    global dotnet_dll,java_classes
    dotnet_dll,java_classes=builds
    return Peer(kind,key,ip)
def times(peer,text):return sum(r[0]=='M' and r[5]==b64(text) for r in peer.command('CONV\t'+group))

failed=[]
try:
    author=start('cs','Author','127.0.0.2',current)
    relays=[start('cs','Relay-Windows','127.0.0.3',current),start('java','Relay-Android','127.0.0.4',current)]
    if all(previous):relays+=[start('cs','Old-Windows','127.0.0.5',previous),start('java','Old-Android','127.0.0.6',previous)]
    away=[start('cs','Away-Windows','127.0.0.7',current),start('java','Away-Android','127.0.0.8',current)]
    everyone=[author]+relays+away
    for i,a in enumerate(everyone):
        for b in everyone[i+1:]:pair(a,b)
    group=author.command('GROUP\t'+b64('Busy group')+'\t'+','.join(p.id for p in everyone[1:]))[0][1]
    wait_for(lambda:all(any(r[0]=='G' and r[1]==group for r in p.state()) for p in everyone),'the group reaches everyone')
    for p in everyone:p.command('OFFLINE')
    # The same recent messages everywhere; the previous release cannot be given them and offers only what is new.
    for p in [author]+relays[:2]+away:p.command(f'SEEDGROUP\t{group}\t{HISTORY}\t{author.id}')
    for relay in relays:
        for receiver in away:
            text=f'{relay.key} to {receiver.key}'
            author.command('ONLINE');relay.command('ONLINE');author.send(group,text)
            wait_for(lambda:times(relay,text)==1,f'{relay.key} has the message')
            author.command('OFFLINE');receiver.command('ONLINE')
            try:wait_for(lambda:times(receiver,text)==1,f'{receiver.key} gets it from {relay.key}')
            except AssertionError as e:failed.append(str(e));print('FAIL:',e,flush=True)
            receiver.command('OFFLINE');relay.command('OFFLINE')
    for receiver in away:
        rows=receiver.command('CONV\t'+group);assert len({r[1] for r in rows})==len(rows),'a message was stored twice'
    assert not failed,failed
    print('ALL GROUP CATCH-UP CHECKS PASSED',flush=True)
finally:
    for p in processes:
        if p.poll() is None:p.kill()
