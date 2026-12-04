"""P8.07a: exact-generation candidate audit and local comparison board.
Read-only against validated source catalogs and legacy handoff; never stage game files.
"""
import argparse
import hashlib
import html
import json
import os
from pathlib import Path
import re
import shutil
import sys
import tempfile
import fcntl

HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"review"))
from audit import regular,read_json,digest,png,require
from glb import inspect
PINS=[["p8-starter-catalog","9d34f686b99ad286034dbd871d1837d81f9337e681e5c2dd84770d37e6a569ce","starter_A starter_B","tower"],["p8-tower-family-catalog","9965a3193a831a63cfeece516b8bd998beda398c8e5e26d0bb56bd9b107e1a08","heavy-ballista slowing-tower anti-air-tower","tower"],["p8-environment-catalog","c007441952091f564e74580d924b20dd14f8c11ab22f36ea31a800f0e2345979","entrance rock border","environment"],["p8-landmark-catalog","2c8068c81c754c7ada3b9614c21d2d585df7df5f21b42f9dbba457e2e95d602f","hq hq-t2 hq-t3 hq-t4 tower-research commanders","settlement"],["p8-industry-catalog","02ec13ff7eb15819538c761658cdc10bae78878b0d8252afa94ef7ee22332c69","lumber quarry copper-mine iron-mine coal-mine oil-pump workshop stone-processing-plant","settlement"],["p8-power-catalog","038776ca4ef7dcf7a4f0265ae1e1a15fae26d797ad5a354c3b9de8d5be50d494","raw-warehouse crafted-warehouse liquid-storage-tank smelter oil-refinery manufacturing-plant basic-generator oil-power-plant solar-panel-station","settlement"],["p8-unit-catalog","5b0f8e6a8363997b1b8709a9a6a9188241c2a9d410b627c768348648a25a6d7e","scout guard mini-guardian final-guardian winged-scout swift-flier starter-commander","enemy"]]
MAIN="c0fa8c40eff343a415835431a177e14a9ea198c0"
VIEWS={"close":512,"normal":384,"far":384,"icon64":64,"icon32":32}
EXPANSION=(
 ("settlement-expansion-catalog","p1_","coal-mine oil-pump stone-processing-plant smelter manufacturing-plant oil-refinery liquid-storage-tank"),
 ("civilization-catalog","p4_","hq-t2 hq-t3 hq-t4 basic-generator oil-power-plant solar-panel-station"),
)
def canonical(obj):
    return json.dumps(obj,sort_keys=True,indent=2)+"\n"
def hash_json(obj):
    return hashlib.sha256(canonical(obj).encode()).hexdigest()
def catalog(root,name,key=None):
    folder=root/name
    pointer=read_json(root,folder/"current.json")
    current=pointer["generation"]
    require(pointer["schema"]==1 and re.fullmatch("[0-9a-f]{64}",current),"Bad pointer "+name)
    require(re.fullmatch("[0-9a-f]{40}",pointer["verified_revision"]),"Bad revision "+name)
    if key is None:key=current
    require(re.fullmatch("[0-9a-f]{64}",key),"Bad pin "+name)
    gen=folder/"generations"/key
    m=read_json(root,gen/"manifest.json")
    require(m["schema"]==1 and m["generation"]==key,"Bad manifest "+name)
    require(hashlib.sha256(json.dumps(m["fingerprint"],sort_keys=True).encode()).hexdigest()==key,"Bad generation fingerprint "+name)
    if key==current:require(m["models"]==pointer["models"],"Pointer mismatch "+name)
    return gen,m
def checked(root,gen,entry):
    name=Path(entry["file"]).stem
    require(entry["file"]==name+".glb" and re.fullmatch("[A-Za-z0-9_-]+",name),"Bad stem")
    p=regular(root,gen/"models"/entry["file"])
    require(p.stat().st_size==entry["bytes"] and digest(root,p)==entry["sha256"],"Model hash "+name)
    stats=inspect(p.read_bytes())
    require(set(stats["animations"])==set(entry["animations"]),"Clip mismatch "+name)
    return name,p,stats
def legacy(root):
    rows={}
    folder=root/"p0-handoff"
    ptr=read_json(root,folder/"current.json")
    key=ptr["generation"]
    require(re.fullmatch("[0-9a-f]{64}",key) and ptr["manifest"]==f"generations/{key}/manifest.json","Bad P0 pointer")
    gen=folder/"generations"/key
    m=read_json(root,gen/"manifest.json")
    require(m["generation"]==key and m["prototype_only"] is True and m["release_art_approval"] is False,"Bad P0 generation")
    require(len(m["models"])==33 and len(m["effects"])==8,"Legacy roster mismatch")
    identity={"schema":1,"models":m["models"],"shot_styles":m["shot_styles"],
              "effects":{e["id"]:regular(root,gen/e["file"]).read_text() for e in m["effects"]}}
    require(hash_json(identity)==key,"P0 digest mismatch")
    for e in m["models"]:
        group,i=e["group"],e["id"]
        require(e["model"]==f"models/{group}/{i}.glb" and e["icon"]==f"icons/{group}/{i}.png","Bad legacy path")
        p=regular(root,gen/e["model"]);icon=regular(root,gen/e["icon"])
        require(p.stat().st_size==e["bytes"] and digest(root,p)==e["sha256"] and digest(root,icon)==e["icon_sha256"],"Legacy integrity "+i)
        stats=inspect(p.read_bytes())
        require(set(stats["animations"])==set(e["clips"]),"Legacy clips "+i)
        rows[(group,i)]={"sha256":e["sha256"],"bytes":e["bytes"],"stats":stats,"icon":str(icon.relative_to(root)),"generation":key}
    for name,prefix,ids in EXPANSION:
        gen,m=catalog(root,name)
        found=set()
        for e in m["models"]:
            stem=Path(e["file"]).stem
            if not stem.startswith(prefix):continue
            i=stem.removeprefix(prefix)
            if i not in ids.split():continue
            _,p,stats=checked(root,gen,e)
            icon=regular(root,gen/"previews"/stem/"icon64.png")
            require(digest(root,icon)==e["files"]["icon64"],"Legacy expansion icon "+i)
            rows[("settlement",i)]={"sha256":e["sha256"],"bytes":e["bytes"],"stats":stats,"icon":str(icon.relative_to(root)),"generation":m["generation"]}
            found.add(i)
        require(found==set(ids.split()),"Missing expansion subset "+name)
    return rows
def audit(root):
    old=legacy(root);rows=[];seen=set()
    for cat,key,names,group in PINS:
        gen,m=catalog(root,cat,key)
        require([e["file"] for e in m["models"]]==["p8_"+n+".glb" for n in names.split()],"P8 roster "+cat)
        for e in m["models"]:
            stem,p,stats=checked(root,gen,e)
            id=stem.removeprefix("p8_")
            require(stem not in seen,"Duplicate candidate "+stem);seen.add(stem)
            source=gen/"source"/(stem+".blend");report=gen/"source"/(stem+".json")
            require(digest(root,source)==e["source_sha256"]==e["files"][".blend"],"Source hash "+stem)
            require(digest(root,report)==e["files"][".json"],"Report hash "+stem)
            meta=read_json(root,report)
            require(meta==e["report"] and meta["status"]=="CANDIDATE" and meta["review_status"]=="PROPOSED_NOT_INTEGRATED","Report mismatch "+stem)
            views={}
            for view,size in VIEWS.items():
                image=gen/"previews"/stem/(view+".png")
                png(root,image,size)
                require(digest(root,image)==e["files"][view],"Preview hash "+stem)
                views[view]=str(image.relative_to(root))
            runtime_group="tower" if id=="starter-commander" else group
            runtime_id="starter-projectile" if id in ("starter_A","starter_B") else id
            prior=old.get((runtime_group,runtime_id))
            status="new_environment_binding" if prior is None else "clip_contract_review" if set(stats["animations"])!=set(prior["stats"]["animations"]) else "matching_clip_contract"
            require(prior is not None or (group=="environment" and id in ("entrance","border")),"Unexpected missing runtime binding "+id)
            rows.append({"candidate":stem,"catalog":cat,"generation":key,"runtime_group":runtime_group,"runtime_id":runtime_id,
                         "sha256":e["sha256"],"bytes":e["bytes"],"stats":stats,"views":views,"legacy":prior,
                         "contract":status,"selection_required":id in ("starter_A","starter_B")})
    require(len(rows)==38 and len({(r["runtime_group"],r["runtime_id"]) for r in rows})==37,"Candidate count")
    require(sum(r["legacy"] is None for r in rows)==2,"New binding count")
    return {"schema":1,"main_contract_review":MAIN,"prototype_only":True,"integration_approved":False,"rows":rows}
def board(root,data):
    esc=html.escape
    rows=[]
    for r in data["rows"]:
        stem=r["candidate"];prior=r["legacy"];s=r["stats"]
        old_img=f'<img src="{esc(prior["icon"])}" width="64" height="64" alt="Existing icon">' if prior else "New binding"
        old_stats=f'{prior["stats"]["triangles"]:,} tris / {prior["stats"]["surfaces"]} surfaces' if prior else "—"
        flags=r["contract"]+(" · A/B choice pending" if r["selection_required"] else "")
        imgs="".join(f'<img src="{esc(r["views"][v])}" width="{n}" height="{n}" alt="{v}">' for v,n in [("close",176),("normal",112),("icon64",64),("icon32",32)])
        rows.append(f'<tr><td><b>{esc(stem)}</b><br><small>{esc(r["runtime_group"]+"/"+r["runtime_id"])}</small></td><td>{old_img}<br>{old_stats}</td><td>{imgs}</td><td>{s["triangles"]:,} tris / {s["surfaces"]} surfaces<br>{esc(", ".join(s["animations"]) or "Static")}<br>{esc(flags)}</td></tr>')
    return """<!doctype html><meta charset="utf-8"><title>The Tower P8 candidate review</title>
<style>body{font:15px system-ui;background:#172128;color:#e4e9eb;margin:24px}table{border-collapse:collapse;width:100%}td,th{padding:12px;text-align:left;border-bottom:1px solid #42505a}img{background:#303e45;object-fit:contain;margin:3px;vertical-align:middle}small{color:#b3c0c6}</style>
<h1>P8 — consolidated candidate review</h1><p>38 provisional candidates, no live replacements. Studio previews are not gameplay lighting. Old icons are reference only. Compare close, normal, 64px and 32px views. Animation compatibility and real game review remain required.</p><table><tr><th>Candidate</th><th>Existing</th><th>New studio previews</th><th>Geometry and contract</th></tr>"""+"".join(rows)+"</table>"
def main():
    p=argparse.ArgumentParser();p.add_argument("--cache",type=Path,required=True);a=p.parse_args()
    root=a.cache.resolve();data=audit(root)
    key=hash_json(data)
    out=root/"p8-consolidated-review";out.mkdir(exist_ok=True)
    with (out/"review.lock").open("a") as lock:
        fcntl.flock(lock,fcntl.LOCK_EX)
        gens=out/"generations";gens.mkdir(exist_ok=True)
        dest=gens/key
        # Copy only checked review images into the board generation; no source files or game assets.
        if not dest.exists():
            with tempfile.TemporaryDirectory(prefix=".review-",dir=out) as tmp:
                stage=Path(tmp)/"payload";stage.mkdir()
                rels={v for r in data["rows"] for v in r["views"].values()}
                rels.update(r["legacy"]["icon"] for r in data["rows"] if r["legacy"])
                require(sum(regular(root,root/r).stat().st_size for r in rels)<128*1024**2,"Review image budget")
                for rel in sorted(rels):
                    source=regular(root,root/rel);target=stage/rel
                    target.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(source,target)
                    require(digest(root,source)==digest(stage,target),"Board copy mismatch")
                (stage/"report.json").write_text(canonical(data));(stage/"index.html").write_text(board(root,data))
                os.rename(stage,dest)
        require(regular(out,dest/"report.json").read_text()==canonical(data),"Review cache mismatch")
        require(regular(out,dest/"index.html").read_text()==board(root,data),"Board cache mismatch")
        rels={v for r in data["rows"] for v in r["views"].values()}
        rels.update(r["legacy"]["icon"] for r in data["rows"] if r["legacy"])
        for rel in rels:
            require(digest(root,root/rel)==digest(dest,dest/rel),"Cached board image mismatch")
        fd,tmp=tempfile.mkstemp(prefix=".pointer-",dir=out)
        with os.fdopen(fd,"w") as f:f.write(canonical({"generation":key,"board":f"generations/{key}/index.html","report":f"generations/{key}/report.json"}))
        os.replace(tmp,out/"current.json")
    for r in data["rows"]:
        old=r["legacy"]
        print("P8_REVIEW_ROW",r["candidate"],r["contract"],"triangles",r["stats"]["triangles"],"surfaces",r["stats"]["surfaces"],"legacy_triangles",old["stats"]["triangles"] if old else "-","clips",",".join(r["stats"]["animations"]),flush=True)
    print("P8_REVIEW_READY count=38",key,flush=True)
if __name__=="__main__":main()
