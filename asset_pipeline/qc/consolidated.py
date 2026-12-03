"""Read-only consolidated prototype asset audit. Reports measurements, not visual approval."""
import argparse, collections, hashlib, json, os, re, struct, sys, tempfile, wave
from pathlib import Path
from xml.etree import ElementTree as ET
HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"review"))
from glb import inspect, MAX_GLB
sys.path.insert(0,str(HERE.parent/"handoff"))
from export import GROUPS
sys.path.insert(0,str(HERE.parent/"registry"))
from resolve import checked, digest, pointer, require, read, ID

EXPECTED={"model":145,"icon":216,"sprite":32,"sound":20,"music":7}
def png_dimensions(path):
    with path.open("rb") as f: raw=f.read(29)
    require(len(raw)==29 and raw[:8]==b"\x89PNG\r\n\x1a\n" and raw[12:16]==b"IHDR",f"Invalid PNG {path}")
    return struct.unpack(">II",raw[16:24])
def svg_check(path):
    require(path.stat().st_size<=512*1024,f"SVG size {path}")
    root=ET.parse(path).getroot()
    require(root.tag=="{http://www.w3.org/2000/svg}svg" and root.get("width")=="64" and root.get("height")=="64" and len(root)>0,f"SVG dimensions {path}")
    allowed={"svg","polygon","rect","path","circle","ellipse","polyline","g"}
    for node in root.iter():
        require(node.tag.rsplit("}",1)[-1] in allowed,f"Unexpected SVG element {path}")
        require(not any("href" in k.lower() or k.lower().startswith("on") for k in node.attrib),f"External SVG reference {path}")
def audio_check(path,row,kind):
    with wave.open(str(path),"rb") as w:
        n=w.getnframes();ch=w.getnchannels()
        require((ch,w.getsampwidth(),w.getframerate(),n)==(row["channels"],2,44100,row["frames"]) and n>0,f"WAV header {path}")
        require(row["format"]=="pcm16" and row["sample_rate"]==44100 and ch==(1 if kind=="sound" else 2),f"WAV metadata {path}")
        first=w.readframes(1);w.setpos(n-1);last=w.readframes(1)
        require(first==last==bytes(ch*2),f"WAV edge samples {path}")
        require(path.stat().st_size>=n*ch*2+44,f"WAV payload size {path}")
    if kind=="music":
        require((row["loop_begin"],row["loop_end"])==(0,n if row["loop"] else 0) and 40<=row["bpm"]<=200,f"Music loop metadata {path}")
    else:require(row["loop"] is False,f"Unexpected sound loop {path}")
    return n/44100
def atomic_report(path,data):
    path.parent.mkdir(parents=True,exist_ok=True)
    require(path.parent.resolve()==path.parent,"Unsafe QC directory")
    with tempfile.NamedTemporaryFile(mode="w",dir=path.parent,prefix=".audit-",delete=False) as f:
        temp=Path(f.name);json.dump(data,f,indent=2,sort_keys=True);f.write("\n")
    os.replace(temp,path)
def run(root,revision):
    snapshot=read(root,root/"asset-registry"/"current.json")
    require(snapshot["schema"]==1 and snapshot["release_ready"] is False,"Registry status")
    assets=snapshot["assets"];bindings=snapshot["legacy_gameplay_bindings"]
    source=json.loads((HERE.parent/"registry"/"registry.json").read_text())
    # Verify exact source identities, and compatibility against the existing P0 export contract.
    ids={r["id"] for r in source["models"]}|{r["icon_id"] for r in source["models"]}
    for field in ("resource_icons","ui_icons","effects","sounds","music"):ids.update(r["id"] for r in source[field])
    require(set(assets)==ids and len(ids)==420,"Registry identity coverage")
    by_binding={r["gameplay_binding"]:r for r in source["models"] if r["gameplay_binding"]}
    require(len(by_binding)==33 and len(bindings)==34,"Binding count")
    for group,items in GROUPS.items():
        for name,(cat,stem) in items.items():
            # Existing bindings encode group/name; source locator is independently compared.
            matches=[r for r in by_binding.values() if r["catalog"]==cat and r["legacy_stem"]==stem]
            require(len(matches)==1,f"P0 source mapping {group}/{name}")
            row=matches[0];bind=row["gameplay_binding"]
            require(bindings.get(bind)==row["id"],f"P0 binding {group}/{name}")
            require(bind.replace(":","/").replace(".","/")==group+"/"+name,f"P0 binding name {bind}")
    for alias in source["gameplay_aliases"]:
        require(bindings.get(alias["binding"])==alias["target"] and alias["target"] in assets,"Alias target")
    require(len(source["gameplay_aliases"])==1,"Alias count")
    counts=collections.Counter();sizes=collections.Counter();hashes=collections.defaultdict(list);models=[];audio_seconds=collections.Counter();catalogs={}
    for asset_id,row in sorted(assets.items()):
        require(ID.fullmatch(asset_id) and row["status"]=="candidate",f"Asset identity {asset_id}")
        kind=asset_id.split(".")[2];counts[kind]+=1
        cat=row["catalog"]
        if cat not in catalogs:catalogs[cat]=pointer(root,cat)
        ptr,man,folder=catalogs[cat]
        path=checked(root,root/row["path"])
        require(path.is_relative_to(folder) and row["generation"]==ptr["generation"] and row["verified_revision"]==ptr["verified_revision"],f"Stale provenance {asset_id}")
        require(digest(root,path)==row["sha256"],f"Payload hash {asset_id}")
        size=path.stat().st_size;sizes[kind]+=size;hashes[row["sha256"]].append(asset_id)
        if kind=="model":
            require(path.suffix==".glb" and 20<=size<=MAX_GLB,f"GLB size {asset_id}")
            details=inspect(path.read_bytes())
            matches=[m for m in man["models"] if m["file"]==path.name]
            require(len(matches)==1,f"Model manifest {asset_id}")
            e=matches[0]
            require(e["bytes"]==size and set(details["animations"])==set(e["animations"]),f"Model metadata {asset_id}")
            models.append(dict(id=asset_id,bytes=size,**details))
        elif kind=="icon":
            if path.suffix==".png":require(png_dimensions(path)==(64,64),f"Icon PNG {asset_id}")
            elif path.suffix==".svg":svg_check(path)
            else:raise ValueError(f"Unsupported icon {asset_id}")
        elif kind=="sprite":
            require(path.suffix==".png" and row["frame_size"]==[128,128] and row["frame_count"]==8 and row["fps"]==12 and png_dimensions(path)==(1024,128),f"Sprite atlas {asset_id}")
        elif kind in ("sound","music"):
            require(path.suffix==".wav",f"Audio extension {asset_id}")
            audio_seconds[kind]+=audio_check(path,row,kind)
        else:raise ValueError(f"Unknown representation {kind}")
    require(dict(counts)==EXPECTED,f"Representation counts {counts}")
    report={"schema":1,"revision":revision,"prototype_only":True,"release_ready":False,"visual_review_complete":False,"graphics_measurement":False,
        "registry_sha256":digest(root,root/"asset-registry"/"current.json"),"counts":dict(counts),"bytes_by_type":dict(sizes),"total_bytes":sum(sizes.values()),"catalogs":len(catalogs),"bindings":len(bindings),
        "audio_seconds":{k:round(v,3) for k,v in audio_seconds.items()},
        "models":models,"largest_models":sorted(models,key=lambda m:m["bytes"],reverse=True)[:15],
        "highest_triangle_models":sorted(models,key=lambda m:m["triangles"],reverse=True)[:15],
        "duplicate_payload_groups":[v for v in hashes.values() if len(v)>1],
        "notes":["Duplicate hashes are informational, not automatically errors.","Counts are candidate payloads, not distinct gameplay types.","Geometry totals are source mesh counts, not live rendering measurements.","Art and audio quality require human review. No assets or graphics settings changed."]}
    atomic_report(root/"asset-qc"/"current.json",report)
    print("ASSET_QC_COUNTS",json.dumps(dict(counts),sort_keys=True))
    print("ASSET_QC_BYTES",json.dumps(dict(sizes),sort_keys=True))
    print("ASSET_QC_TOP_TRIANGLES",json.dumps([{k:m[k] for k in ("id","triangles","surfaces")} for m in report["highest_triangle_models"][:5]]))
    print("ASSET_QC_OK count=420 models=145 bindings=34")
if __name__=="__main__":
    p=argparse.ArgumentParser();p.add_argument("--root",type=Path,required=True);p.add_argument("--revision",required=True);a=p.parse_args()
    require(re.fullmatch("[0-9a-f]{40}",a.revision),"Invalid audit revision")
    run(a.root.resolve(),a.revision)
