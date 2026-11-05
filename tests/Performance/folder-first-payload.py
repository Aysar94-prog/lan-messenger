"""Send the exact ZIPs produced by profile-folder.py over real loopback File/Fast."""
import base64
import hashlib
import pathlib
import sys
import time
import zipfile

harness,archives,output=sys.argv[1:]
archives=pathlib.Path(archives).resolve()
sys.argv=[sys.argv[0],'unused-java','unused-classes',harness,output]
exec((pathlib.Path(__file__).parents[1]/'integration.py').read_text(encoding='utf-8').split('# Seed a real 0.2 snapshot')[0])
sender=receiver=None
try:
    sender=Peer('cs','folder-sender','127.0.0.181');receiver=Peer('cs','folder-receiver','127.0.0.182');pair(sender,receiver)
    for count in (10000,65540):
        archive=archives/f'folder-{count}.zip'
        with archive.open('rb') as stream:expected=hashlib.file_digest(stream,'sha256').hexdigest()
        with zipfile.ZipFile(archive) as zipped:assert len(zipped.infolist())==count+2
        for fast in (False,True):
            before={row[1] for row in receiver.command('CONV\t'+sender.id)}
            start=time.monotonic();sender.command(('FASTFILE' if fast else 'STAGEFILEPATH')+'\t'+receiver.id+'\t'+str(archive));prep=(time.monotonic()-start)*1000
            deadline=time.monotonic()+45;message=None
            while time.monotonic()<deadline:
                message=next((row for row in receiver.command('CONV\t'+sender.id) if row[1] not in before and row[2]==sender.id),None)
                if message:break
                time.sleep(.05)
            assert message,'No folder offer'
            destination=work/f'received-{count}-{fast}.zip';start=time.monotonic();receiver.command('DOWNLOADTO\t'+sender.id+'\t'+message[1]+'\t'+str(destination));elapsed=(time.monotonic()-start)*1000
            with destination.open('rb') as stream:actual=hashlib.file_digest(stream,'sha256').hexdigest()
            assert actual==expected
            print(f'PASS|folder-wire|entries={count}|mode={"Fast" if fast else "File"}|id={message[1]}|temporaryZipBytes={archive.stat().st_size}|prepMs={prep:.3f}|downloadMs={elapsed:.3f}|sha256={actual}',flush=True)
finally:
    if sender:sender.stop()
    if receiver:receiver.stop()
