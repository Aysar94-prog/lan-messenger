"""Build a diagnostic copy of FolderArchive; canonical application code is untouched."""
import hashlib
import json
import pathlib
import subprocess
import sys
import xml.etree.ElementTree as ET

source = pathlib.Path(__file__).resolve().parents[2]
output = pathlib.Path(sys.argv[1]).resolve()
output.mkdir(parents=True, exist_ok=True)
original = (source / "windows/FolderArchive.cs").read_text(encoding="utf-8")
profiled = original
replacements = {
    "Visit(root, name, 0);": 'var stage = Stopwatch.StartNew(); Visit(root, name, 0); Probe.Report("enumeration",stage); stage.Restart();',
    "// Catch changes to a previously packed file or directory while later files were read.": 'Probe.Report("pack-and-source-checks",stage); stage.Restart();\n            // Catch changes to a previously packed file or directory while later files were read.',
    "draft.SkippedLinks = skipped;": 'Probe.Report("final-source-validation",stage); draft.SkippedLinks = skipped;',
    "var attributes = File.GetAttributes(source.Path);": 'using var measurement=Probe.Measure("source-guard"); var attributes = File.GetAttributes(source.Path);',
    "input.Read(buffer, 0, buffer.Length)": 'Probe.Read(input,buffer)',
    "output.Write(buffer, 0, n);": 'Probe.Write(output,buffer,n);',
}
for before, after in replacements.items():
    assert profiled.count(before) == 1, before
    profiled = profiled.replace(before, after)
(output / "FolderArchive.cs").write_text(profiled, encoding="utf-8")
project = ET.Element("Project", Sdk="Microsoft.NET.Sdk")
properties = ET.SubElement(project, "PropertyGroup")
for key, value in {"OutputType": "Exe", "TargetFramework": "net9.0-windows", "UseWindowsForms": "true", "ImplicitUsings": "enable", "Nullable": "enable"}.items():
    ET.SubElement(properties, key).text = value
items = ET.SubElement(project, "ItemGroup")
ET.SubElement(items, "ProjectReference", Include=str(source / "windows/LanMessenger.csproj"))
ET.ElementTree(project).write(output / "FolderStages.csproj", encoding="utf-8")
(output / "Program.cs").write_text(r'''
using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using LanMessenger;
static class Probe {
 static readonly Dictionary<string,(long Ticks,int Calls)> totals=new();
 sealed class Sample(string label):IDisposable {readonly long start=Stopwatch.GetTimestamp();public void Dispose(){Add(label,Stopwatch.GetTimestamp()-start);}}
 static void Add(string label,long ticks){var old=totals.GetValueOrDefault(label);totals[label]=(old.Ticks+ticks,old.Calls+1);}
 public static IDisposable Measure(string label)=>new Sample(label);
 public static void Report(string label,Stopwatch sw)=>Console.WriteLine($"STAGE|{label}|ms={sw.Elapsed.TotalMilliseconds:F3}");
 public static int Read(Stream s,byte[] b){using var t=Measure("source-read");return s.Read(b,0,b.Length);}
 public static void Write(Stream s,byte[] b,int n){using var t=Measure("zip-compress-write");s.Write(b,0,n);}
 public static void Dump(){foreach(var pair in totals)Console.WriteLine($"STAGE|{pair.Key}|calls={pair.Value.Calls}|ms={pair.Value.Ticks*1000.0/Stopwatch.Frequency:F3}");totals.Clear();}
 static void Main(string[] args){
  foreach(int count in new[]{10000,65540}.Where(c=>args.Length<3||c==int.Parse(args[2]))){
   bool reuse=args.Length>1&&args[1]=="--reuse";
   string root=reuse?Directory.GetDirectories(args.Length>3?args[3]:args[0],"fixture-"+count+"-*").First():Path.Combine(args[0],"fixture-"+count+"-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
   if(!reuse)for(int i=0;i<count;i++)File.WriteAllBytes(Path.Combine(root,i+".txt"),Array.Empty<byte>());
   // Add incompressible media to exercise source I/O and temporary-disk cost.
   var mediaPath=Path.Combine(root,"media.bin");if(!reuse){byte[] media=new byte[32*1024*1024];new Random(101).NextBytes(media);File.WriteAllBytes(mediaPath,media);}
   byte[] expected;using(var input=File.OpenRead(mediaPath))expected=SHA256.HashData(input);
   var sw=Stopwatch.StartNew();using var draft=FolderArchive.Create(root,Path.Combine(args[0],"cache"),1024L*1024*1024);
   Report("preparation",sw);Dump();long bytes=new FileInfo(draft.Path).Length,preparationPeak=Process.GetCurrentProcess().PeakWorkingSet64;
   using(var zip=ZipFile.OpenRead(draft.Path)){if(zip.Entries.Count!=count+2)throw new Exception("Entry count");using var read=zip.Entries.Single(e=>e.Name=="media.bin").Open();if(!SHA256.HashData(read).SequenceEqual(expected))throw new Exception("Media mismatch");}
   Console.WriteLine($"PASS|folder-stage|files={count}|mediaBytes={new FileInfo(mediaPath).Length}|temporaryArchiveBytes={bytes}|preparationPeakWorkingSet={preparationPeak}|root={root}");
   File.Copy(draft.Path,Path.Combine(args[0],"folder-"+count+".zip"),true);
  }
 }
}
''', encoding="utf-8")
(output / "source.json").write_text(json.dumps({"source": str(source / "windows/FolderArchive.cs"), "sha256": hashlib.sha256((source / "windows/FolderArchive.cs").read_bytes()).hexdigest(), "instrumentation": replacements}, indent=2), encoding="utf-8")
subprocess.run(["dotnet", "build", str(output / "FolderStages.csproj"), "-c", "Release", "--configfile", str(source / "NuGet.Config"), "-o", str(output / "bin")], check=True)
for count in (10000,65540):
    subprocess.run(["dotnet",str(output/'bin/FolderStages.dll'),str(output),'--reuse' if '--reuse' in sys.argv else '',str(count),str(pathlib.Path(sys.argv[3]).resolve()) if len(sys.argv)>3 else str(output)],check=True)
