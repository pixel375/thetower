"""Resolve stable asset IDs to verified local payloads without renaming legacy files."""
import argparse, hashlib, json, re, os, tempfile
from pathlib import Path
from collections import defaultdict

ID=re.compile(r"[a-z][a-z0-9-]*\.[a-z0-9]+(?:-[a-z0-9]+)*\.(?:model|icon|sprite|sound|music)(?:\.[a-z0-9]+(?:-[a-z0-9]+)*)?")
HEX=re.compile(r"[0-9a-f]{64}")
def require(cond,msg):
    if not cond:raise ValueError(msg)
def checked(root,path):
    require(path.is_file() and path.resolve()==path and path.is_relative_to(root),f"Unsafe/missing payload {path}")
    return path
def read(root,path):
    require(checked(root,path).stat().st_size<=4*1024*1024,f"Oversized metadata {path}")
    return json.loads(path.read_text())
def digest(root,path):
    with checked(root,path).open("rb") as f:return hashlib.file_digest(f,"sha256").hexdigest()
def pointer(root,cat):
    ptr=read(root,root/cat/"current.json")
    key=ptr.get("generation","")
    require(ptr.get("schema")==1 and HEX.fullmatch(key) and re.fullmatch("[0-9a-f]{40}",ptr.get("verified_revision","")),f"Bad catalog pointer {cat}")
    folder=root/cat/"generations"/key
    man=read(root,folder/"manifest.json")
    require(man.get("schema")==1 and man.get("generation")==key,f"Bad manifest {cat}")
    return ptr,man,folder
def main():
    p=argparse.ArgumentParser();p.add_argument("--root",type=Path,required=True);a=p.parse_args();root=a.root.resolve()
    source=json.loads(Path(__file__).with_name("registry.json").read_text())
    require(source["schema"]==1,"Registry schema")
    resolved={};bindings={};groups=defaultdict(list)
    def add(id,cat,ptr,folder,path,sha,legacy,display):
        require(ID.fullmatch(id) and id not in resolved,f"Duplicate or invalid ID {id}")
        require(HEX.fullmatch(sha) and digest(root,path)==sha,f"Payload integrity {id}")
        resolved[id]={"catalog":cat,"generation":ptr["generation"],"verified_revision":ptr["verified_revision"],"path":str(path.relative_to(root)),"sha256":sha,"legacy_id":legacy,"display_name":display,"status":"candidate"}
    for row in source["models"]:groups[row["catalog"]].append(row)
    for cat,rows in groups.items():
        ptr,man,folder=pointer(root,cat)
        require(ptr["models"]==man["models"],f"Pointer mismatch {cat}")
        records={e["file"]:e for e in man["models"]}
        require(len(records)==len(man["models"]) and set(records)=={r["legacy_stem"]+".glb" for r in rows},f"Registry coverage mismatch {cat}")
        for row in rows:
            stem=row["legacy_stem"];e=records[stem+".glb"]
            display=row["display_name"]+(" ("+row["variant"]+")" if row["variant"] else "")
            add(row["id"],cat,ptr,folder,folder/"models"/e["file"],e["sha256"],stem,display)
            add(row["icon_id"],cat,ptr,folder,folder/"previews"/stem/"icon64.png",e["files"]["icon64"],stem,display)
            bind=row["gameplay_binding"]
            if bind:
                require(bind not in bindings,f"Duplicate binding {bind}")
                bindings[bind]=row["id"]
    for kind,field in (("resource_icons","icons"),("ui_icons","icons"),("effects","effects"),("sounds","sounds"),("music","tracks")):
        by_catalog=defaultdict(list)
        for row in source[kind]:by_catalog[row["catalog"]].append(row)
        for cat,rows in by_catalog.items():
            ptr,man,folder=pointer(root,cat)
            require(ptr[field]==man[field],f"Pointer mismatch {cat}")
            records={e["id"]:e for e in man[field]}
            require(len(records)==len(man[field]) and set(records)=={r.get("legacy_id",r["id"]) for r in rows},f"Registry coverage mismatch {cat}")
            for row in rows:
                legacy=row.get("legacy_id",row["id"]);e=records[legacy]
                path=e["file"] if kind!="effects" else e["atlas"]
                sha=e["sha256"] if kind!="effects" else e["atlas_sha256"]
                add(row["id"],cat,ptr,folder,folder/path,sha,legacy,e.get("display_name",legacy.replace("-"," ").title()))
                if kind in ("sounds","music"):
                    for field_name in ("sample_rate","channels","frames","format","loop"):
                        resolved[row["id"]][field_name]=e[field_name]
                if kind=="music":
                    for field_name in ("bpm","loop_begin","loop_end"):
                        resolved[row["id"]][field_name]=e[field_name]
                if kind=="effects":
                    resolved[row["id"]]["frame_count"]=e["frame_count"]
                    resolved[row["id"]]["frame_size"]=e["frame_size"]
                    resolved[row["id"]]["fps"]=e["fps"]
                    resolved[row["id"]]["loop_suggestion"]=e["loop_suggestion"]
                    for frame in e["frames"]:require(digest(root,folder/frame["file"])==frame["sha256"],f"Frame hash {row['id']}")
    for alias in source["gameplay_aliases"]:
        require(alias["binding"] not in bindings and alias["target"] in resolved,"Invalid alias")
        bindings[alias["binding"]]=alias["target"]
    # Read-only lookup snapshot; never moves or updates any existing catalog.
    payload={"schema":1,"assets":resolved,"legacy_gameplay_bindings":bindings,"release_ready":False}
    out=root/"asset-registry";out.mkdir(exist_ok=True)
    with tempfile.NamedTemporaryFile(mode="w",dir=out,prefix=".registry-",delete=False) as f:
        temp=Path(f.name);json.dump(payload,f,indent=2,sort_keys=True);f.write("\n")
    os.replace(temp,out/"current.json")
    print(f"ASSET_REGISTRY_OK count={len(resolved)} models={len(source['models'])} bindings={len(bindings)}")
if __name__=="__main__":main()
