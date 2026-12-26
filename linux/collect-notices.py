"""Copy upstream NuGet license/notice documents and record exact package metadata."""
import json
import pathlib
import sys
import xml.etree.ElementTree as ET
import zipfile

assets=pathlib.Path(sys.argv[1]);out=pathlib.Path(sys.argv[2]);out.mkdir(parents=True,exist_ok=True)
data=json.loads(assets.read_text())
folders=[pathlib.Path(x) for x in data["packageFolders"]]
manifest=[]
for name,library in data["libraries"].items():
    if library.get("type")!="package":continue
    root=next((base/library["path"] for base in folders if (base/library["path"]).is_dir()),None)
    if root is None:raise RuntimeError(f"Missing package: {name}")
    nuspec=next(root.glob("*.nuspec"))
    xml=ET.fromstring(nuspec.read_text(encoding="utf-8-sig"))
    metadata=next(x for x in xml if x.tag.endswith("metadata"))
    fields={x.tag.rsplit("}",1)[-1]:x.text for x in metadata}
    record={"package":name,"sha512":library.get("sha512"),"license":fields.get("license"),"licenseUrl":fields.get("licenseUrl"),"projectUrl":fields.get("projectUrl"),"copyright":fields.get("copyright")}
    dest=out/name.replace("/","-");dest.mkdir(exist_ok=True)
    (dest/nuspec.name).write_bytes(nuspec.read_bytes())
    for archive in root.glob("*.nupkg"):
        with zipfile.ZipFile(archive) as z:
            for entry in z.infolist():
                leaf=pathlib.PurePosixPath(entry.filename).name.lower()
                if entry.is_dir() or entry.file_size>2_000_000:continue
                if any(token in leaf for token in ["license","licence","notice","copying"]) and not leaf.endswith((".dll",".pdb",".so",".dylib")):
                    target=dest/entry.filename.replace("/","_").replace("\\","_")
                    target.write_bytes(z.read(entry))
    manifest.append(record)
(out/"packages.json").write_text(json.dumps(manifest,indent=2),encoding="utf-8")
print(f"Collected package metadata/notices for {len(manifest)} dependencies")
