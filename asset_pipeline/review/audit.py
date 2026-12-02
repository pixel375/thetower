"""A02 prototype inventory: exact current references, integrity audit, offline icon board.
Never creates approvals or modifies catalog files. Uses only known catalog IDs.
"""
import argparse
import hashlib
import html
import json
import os
from pathlib import Path
import re
import struct
import tempfile
from glb import inspect, MAX_GLB

CATALOGS={
 "reference-catalog":("ref01_starter_A","ref01_starter_B"),
 "extraction-catalog":("ref02_lumber","ref02_quarry"),
 "landmark-catalog":("ref03_hq","ref03_raw-warehouse"),
 "environment-catalog":tuple("ref04_"+x for x in ("scout","grass","path","vegetation","rock","wood","stone","copper","iron")),
 "evolution-catalog":tuple("ref05_"+x for x in ("tower-mechanical","tower-industrial","lumber-mechanical","lumber-industrial")),
}
VIEWS={"close":512,"normal":384,"far":384,"icon64":64,"icon32":32}
SIMS={f"icon{n}_{mode}":n for n in (32,64) for mode in ("gray","protan","deutan","tritan")}

def require(condition,message):
    if not condition:raise ValueError(message)

def regular(root,path):
    require(path.is_file() and path.resolve()==path and path.is_relative_to(root),f"Missing/unsafe path: {path}")
    return path

def digest(root,path):
    with regular(root,path).open("rb") as f:return hashlib.file_digest(f,"sha256").hexdigest()

def read_json(root,path):
    p=regular(root,path)
    require(p.stat().st_size<2*1024**2,f"Oversized metadata: {p}")
    return json.loads(p.read_text())

def png(root,path,size):
    with regular(root,path).open("rb") as f:raw=f.read(29)
    require(raw[:8]==b"\x89PNG\r\n\x1a\n" and raw[12:16]==b"IHDR" and struct.unpack(">II",raw[16:24])==(size,size) and raw[25]==6,f"Wrong PNG: {path}")

def audit(root):
    rows=[]
    for catalog,names in CATALOGS.items():
        folder=root/catalog
        pointer=read_json(root,folder/"current.json")
        key=pointer.get("generation","")
        require(pointer.get("schema")==1 and re.fullmatch("[0-9a-f]{64}",key),f"Bad pointer {catalog}")
        require(re.fullmatch("[0-9a-f]{40}",pointer.get("verified_revision","")),f"Bad revision {catalog}")
        gen=folder/"generations"/key
        manifest=read_json(root,gen/"manifest.json")
        require(manifest.get("schema")==1 and manifest.get("generation")==key and manifest.get("models")==pointer.get("models"),f"Pointer/manifest mismatch {catalog}")
        require(re.fullmatch("[0-9a-f]{40}",manifest.get("built_revision","")),f"Bad source revision {catalog}")
        require([m["file"] for m in manifest["models"]]==[n+".glb" for n in names],f"Wrong asset set {catalog}")
        for entry,name in zip(manifest["models"],names):
            glb=gen/"models"/entry["file"]
            require(20<=regular(root,glb).stat().st_size==entry["bytes"]<=MAX_GLB and digest(root,glb)==entry["sha256"],f"GLB integrity {name}")
            structural=inspect(glb.read_bytes())
            require(set(structural["animations"])==set(entry["animations"]),f"Animation manifest mismatch {name}")
            source=gen/"source"/(name+".blend");report_path=gen/"source"/(name+".json")
            require(digest(root,source)==entry["source_sha256"]==entry["files"][".blend"],f"Source integrity {name}")
            require(digest(root,report_path)==entry["files"][".json"],f"Report integrity {name}")
            report=read_json(root,report_path)
            require(report==entry["report"] and report["status"]=="CANDIDATE",f"Report mismatch {name}")
            views=dict(VIEWS)
            if catalog=="evolution-catalog":views.update(SIMS)
            for v,size in views.items():
                path=gen/"previews"/name/(v+".png")
                png(root,path,size)
                require(digest(root,path)==entry["files"][v],f"Preview integrity {name}/{v}")
            rows.append({"asset_id":name,"catalog":catalog,"generation":key,"source_revision":manifest["built_revision"],
                "verified_revision":pointer["verified_revision"],"glb_sha256":entry["sha256"],"source_sha256":entry["source_sha256"],
                "triangles":report["triangles"],"mesh_objects":report["mesh_objects"],"animations":entry["animations"],
                "structural":structural,"preview_directory":str((gen/"previews"/name).relative_to(root)),"approval_status":"CANDIDATE_ONLY",
                "release_art_approval":False,"requires_pre_release_polish":True})
    return {"schema":1,"assets":rows,"release_ready":False}

def atomic(path,value):
    fd,tmp=tempfile.mkstemp(prefix=".review-",dir=path.parent)
    try:
        with os.fdopen(fd,"w") as f:f.write(value);f.flush();os.fsync(f.fileno())
        os.replace(tmp,path)
    finally:
        if os.path.exists(tmp):os.unlink(tmp)

def board(rows):
    esc=html.escape
    chunks=["<!doctype html><html lang='en'><meta charset='utf-8'><title>Tower reference review</title>",
    "<style>body{font:15px system-ui;background:#20272a;color:#e5ebe8;margin:24px}h1,h2{font-weight:600}table{border-collapse:collapse;width:100%}td,th{border-bottom:1px solid #475055;padding:9px;text-align:left}img{vertical-align:middle;background:#77807b;border-radius:4px;image-rendering:auto}small{color:#b8c0bd}.icons{display:flex;gap:8px;align-items:center;flex-wrap:wrap}.icons span{display:inline-flex;flex-direction:column;align-items:center;font-size:11px;gap:4px}code{font-size:11px}</style>",
    "<h1>The Tower — reference review</h1><p>Prototype candidates only. Substantial pre-release art revision required. Icons displayed at native pixel sizes; view simulations are approximate, not accessibility certification.</p>",
    "<table><thead><tr><th>Asset</th><th>Close preview</th><th>32 / 64 px inventory icons</th><th>Geometry / clips</th></tr></thead><tbody>"]
    for a in rows:
        base="../"+esc(a["preview_directory"],quote=True)+"/"
        def img(name,n):return f"<img alt='{esc(name)}' src='{base}{name}.png' width='{n}' height='{n}'>"
        icons=img("icon32",32)+img("icon64",64)
        if a["catalog"]=="evolution-catalog":
            for mode in ("gray","protan","deutan","tritan"):
                icons+=f"<span>{esc(mode)}<div>{img('icon32_'+mode,32)} {img('icon64_'+mode,64)}</div></span>"
        chunks.append(f"<tr><td>{esc(a['asset_id'])}<br><small>{esc(a['generation'][:12])}</small></td><td>{img('close',128)}</td><td><div class='icons'>{icons}</div></td><td>{a['triangles']:,} triangles / {a['mesh_objects']} meshes<br>{a['structural']['surfaces']} surfaces / {a['structural']['vertices']:,} exported vertices<br>{esc(', '.join(a['animations']) or 'Static')}<br><code>{esc(a['glb_sha256'][:16])}</code></td></tr>")
    chunks.append("</tbody></table></html>")
    return "\n".join(chunks)

def main():
    p=argparse.ArgumentParser();p.add_argument("--root",type=Path,default=Path.home()/"tower-build-cache");a=p.parse_args()
    root=a.root.resolve()
    report=audit(root)
    output=root/"review"
    require(not output.is_symlink(),"Unsafe review directory")
    output.mkdir(exist_ok=True)
    atomic(output/"inventory.json",json.dumps(report,indent=2)+"\n")
    atomic(output/"index.html",board(report["assets"]))
    print("REFERENCE_INVENTORY_OK count="+str(len(report["assets"]))+" release_ready=false")
    print("REVIEW_BOARD",output/"index.html")

if __name__=="__main__":main()
