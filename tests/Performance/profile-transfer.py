"""Generate an isolated, instrumented copy of the existing C# line harness."""
import hashlib
import json
import pathlib
import re
import shutil
import subprocess
import sys
import xml.etree.ElementTree as ET

source=pathlib.Path(__file__).resolve().parents[2]
output=pathlib.Path(sys.argv[1]).resolve()
output.mkdir(parents=True,exist_ok=True)
original=source/'tests/CsharpHarness'
project=ET.parse(original/'CsharpHarness.csproj')
hashes={}
for element in project.findall('.//Compile'):
    path=(original/element.attrib['Include']).resolve()
    copied=output/path.name
    text=path.read_text(encoding='utf-8')
    hashes[str(path)]=hashlib.sha256(path.read_bytes()).hexdigest()
    text=text.replace('new FileStream(', 'new StageFile(').replace('File.OpenRead(', 'StageProbe.OpenRead(')
    text=text.replace('IncrementalHash.CreateHash(', 'StageHash.CreateHash(').replace('SHA256.HashDataAsync(', 'StageProbe.HashDataAsync(').replace('SHA256.HashData(', 'StageProbe.HashData(')
    text=re.sub(r'\b\w+\.GetStream\(\)',lambda match:'new StageStream('+match[0]+',"socket")',text)
    if path.name=='DirectDownloads.cs':
        text=text.replace('new NetworkTimeoutStream(payload,ChunkTimeout)', 'new NetworkTimeoutStream(new StageStream(payload,"payload/"+m.Id),ChunkTimeout)')
    if path.name=='NetworkTimeoutStream.cs':
        text=text.replace('using var timeoutSource=', 'using var timing=StageProbe.Measure("tls-socket-operation");\n        using var timeoutSource=')
    if path.name=='Conversations.cs':
        text=text.replace('await crypto.WriteAsync(buffer.AsMemory(0,n));','using(StageProbe.Measure("attachment-encrypt-inclusive-file-write")){await crypto.WriteAsync(buffer.AsMemory(0,n));}')
        text=text.replace('return new CryptoStream(f,aes.CreateDecryptor(),CryptoStreamMode.Read);', 'return new StageStream(new CryptoStream(f,aes.CreateDecryptor(),CryptoStreamMode.Read),"attachment-decrypt-inclusive-file-read");')
    copied.write_text(text,encoding='utf-8')
    # Generated sources are included by the normal SDK glob.
for parent in project.iter():
    for element in list(parent):
        if element.tag=='Compile':parent.remove(element)
for path in original.glob('*.cs'):
    text=path.read_text(encoding='utf-8')
    hashes[str(path)]=hashlib.sha256(path.read_bytes()).hexdigest()
    if path.name=='TestProtector.cs':
        text=text.replace('Protect(byte[] data){','Protect(byte[] data){using var timing=StageProbe.Measure("protect-AES-GCM");').replace('Unprotect(byte[] data){','Unprotect(byte[] data){using var timing=StageProbe.Measure("unprotect-AES-GCM");')
    if path.name=='Program.cs':
        text=text.replace('int notifications=0;', 'engine.TransferProgress+=StageProbe.First;int notifications=0;')
        text=text.replace('var a=line.Split(\'\\t\');try{', 'var a=line.Split(\'\\t\');StageProbe.Mark(a[0]);try{')
        text=text.replace('if(a[0]=="FILE")', 'if(a[0]=="STAGEFILEPATH")await engine.QueueFileFromPathAsync(a[1],"",a[2]);\n if(a[0]=="FILE")')
    (output/path.name).write_text(text,encoding='utf-8')
shutil.copyfile(source/'tests/Performance/StageProbe.cs',output/'StageProbe.cs')
project.write(output/'CsharpHarness.csproj',encoding='utf-8')
(output/'source.json').write_text(json.dumps(hashes,indent=2),encoding='utf-8')
subprocess.run(['dotnet','build',str(output/'CsharpHarness.csproj'),'-c','Release','--configfile',str(source/'NuGet.Config'),'-o',str(output/'bin')],check=True)
