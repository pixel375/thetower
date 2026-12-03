"""Local, offline visual review board for the exact current playtest subset.
No artistic approval, source asset modification, game-side changes or public uploads.
"""
import argparse, base64, html, json, os, re, struct, sys, tempfile
from pathlib import Path
HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"runtime_package"))
from package import read, digest, checked, require, atomic_pointer
from playtest_subset import verify_subset
sys.path.insert(0,str(HERE.parent/"registry"))
from resolve import pointer

def image_data(path,ext):
    require(path.stat().st_size<=8*1024*1024,"Oversized preview "+str(path))
    raw=path.read_bytes()
    if ext==".png":
        require(len(raw)>=29 and raw[:8]==b"\x89PNG\r\n\x1a\n" and raw[12:16]==b"IHDR","Invalid PNG "+str(path))
        w,h=struct.unpack(">II",raw[16:24])
        require(0<w<=2048 and 0<h<=2048,"Preview size "+str(path))
    else:require(ext==".svg","Unexpected image type")
    mime="image/png" if ext==".png" else "image/svg+xml"
    return "data:"+mime+";base64,"+base64.b64encode(raw).decode("ascii")

def atomic_text(path,value):
    with tempfile.NamedTemporaryFile(mode="w",dir=path.parent,prefix=".review-",delete=False) as f:
        tmp=Path(f.name);f.write(value);f.flush();os.fsync(f.fileno())
    os.replace(tmp,path)

def build(root,main_sha):
    ptr=read(root,root/"playtest-asset-subset"/"current.json")
    key=ptr["generation"];require(re.fullmatch("[0-9a-f]{64}",key),"Subset identity")
    folder=root/"playtest-asset-subset"/"generations"/key
    man=read(root,folder/"manifest.json");verify_subset(folder,man)
    require(man["reviewed_main"]==main_sha and man["generation"]==key,"Stale playtest subset")
    assets=man["assets"];bindings=man["bindings"];esc=html.escape
    by_model={}
    for bind,row in sorted(bindings.items()):
        by_model.setdefault(row["model"],[]).append(bind)
    rows=[];catalogs={}
    for model_id,keys in sorted(by_model.items(),key=lambda item:(item[1][0].split("/")[0],item[1][0])):
        row=assets[model_id];src=row["source"];cat=src["catalog"];stem=src["legacy_id"]
        if cat not in catalogs:catalogs[cat]=pointer(root,cat)
        current,source,gen=catalogs[cat]
        require(src["generation"]==current["generation"],"Stale source preview "+model_id)
        entries=[e for e in source["models"] if e["file"]==stem+".glb"]
        require(len(entries)==1 and entries[0]["sha256"]==row["sha256"],"Preview source mismatch "+model_id)
        e=entries[0]
        preview_dir=gen/"previews"/stem
        # New batches use normal/icon64. Older ones also provide close/far.
        previews={}
        for name in ("normal","close","far"):
            if name not in e["files"]:continue
            path=checked(root,preview_dir/(name+".png"))
            require(digest(root,path)==e["files"][name],"Preview integrity "+model_id)
            previews[name]={"data":image_data(path,".png"),"sha256":e["files"][name]}
        icon_id=bindings[keys[0]]["icon"]
        icon=assets[icon_id];icon_path=checked(folder,folder/icon["file"])
        require(digest(folder,icon_path)==icon["sha256"],"Icon integrity "+model_id)
        rows.append({"id":model_id,"display_name":row["display_name"],"bindings":keys,"sha256":row["sha256"],
                     "metrics":row["model_metrics"],"previews":previews,"icon":image_data(icon_path,icon_path.suffix),
                     "icon_sha256":icon["sha256"],"preview_only":all(bindings[k]["preview_only"] for k in keys)})
    materials=[]
    for name,row in sorted(man["material_icons"].items()):
        a=assets[row["icon"]];p=checked(folder,folder/a["file"])
        require(digest(folder,p)==a["sha256"],"Material icon integrity "+name)
        materials.append({"name":name,"id":row["icon"],"sha256":a["sha256"],"icon":image_data(p,p.suffix)})
    require(len(rows)==42 and len(materials)==14,"Review roster drift")
    missing=[r["id"] for r in rows if "normal" not in r["previews"]]
    # Missing full previews are visible review gaps, not manufactured evidence.
    chunks=['<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>The Tower — Playtest art review</title>',
     '<style>body{font:15px system-ui,sans-serif;background:#20272a;color:#eef2ef;margin:24px}h1,h2,h3{font-weight:600}section{display:grid;grid-template-columns:repeat(auto-fit,minmax(245px,1fr));gap:14px}article{background:#2d383c;border:1px solid #49575b;border-radius:9px;padding:12px;overflow-wrap:anywhere}article img{object-fit:contain;vertical-align:middle}img.preview{width:100%;height:190px;background:#77807b;border-radius:6px}small,code{color:#bec9c8;font-size:11px}.icons{display:flex;gap:12px;align-items:center;padding:10px 0}.icons img{background:#465356;border-radius:3px}.icons span{font-size:11px}.note{color:#e9cf94}details{margin-top:8px}summary{cursor:pointer}</style>',
     '<h1>The Tower — Playtest art review</h1>',
     '<p>Exact verified candidate revisions. Compare silhouette, function, proportion, color, and icon readability at actual sizes. No visual approval is recorded. Preview lighting is inherited from each source batch, not a new unified render.</p>',
     '<p><code>Main '+esc(main_sha)+'<br>Subset '+esc(key)+'</code></p>']
    def img(data,cls,alt,extra=""):
        return f'<img class="{cls}" alt="{esc(alt,quote=True)}" src="{data}" {extra}>'
    def icons(data):
        return '<div class="icons">'+img(data,"","32px",'width="32" height="32"')+'<span>32 px</span>'+img(data,"","64px",'width="64" height="64"')+'<span>64 px</span></div>'
    for group in ("settlement","tower","enemy","environment"):
        chunks.append("<h2>"+esc(group.title())+"</h2><section>")
        for row in rows:
            if row["bindings"][0].split("/")[0]!=group:continue
            m=row["metrics"];chunks.append("<article><h3>"+esc(row["display_name"])+"</h3>")
            chunks.append("<small>"+esc(", ".join(row["bindings"]))+"</small>")
            if row["preview_only"]:chunks.append('<p class="note">Preview-only game entry</p>')
            if "normal" in row["previews"]:chunks.append(img(row["previews"]["normal"]["data"],"preview","Normal source preview"))
            else:chunks.append('<p class="note">No verified normal preview available; inspect model in Studio.</p>')
            chunks.append(icons(row["icon"]))
            chunks.append(f'<p>{m["triangles"]:,} triangles · {m["surfaces"]} surfaces<br><small>'+esc(", ".join(m["animations"]) or "Static")+"</small></p><code>"+esc(row["id"])+"<br>"+row["sha256"][:16]+"</code>")
            for name in ("close","far"):
                if name in row["previews"]:chunks.append("<details><summary>"+esc(name.title())+" preview</summary>"+img(row["previews"][name]["data"],"preview",name)+"</details>")
            chunks.append("</article>")
        chunks.append("</section>")
    chunks.append("<h2>Settlement materials</h2><section>")
    for row in materials:chunks.append("<article><h3>"+esc(row["name"])+"</h3>"+icons(row["icon"])+"<code>"+esc(row["id"])+"</code></article>")
    chunks.append("</section><h2>Review priorities</h2><p>Check adjacent building silhouettes and mechanisms; compare material and currency icons; check stationary bases and weapon attachments in-game; assess star visibility at playtest zoom. Record exact model ID and revision before altering art. This board is not evidence of animation or live rendering quality.</p></html>")
    out=root/"playtest-art-review";require(out.resolve()==out,"Unsafe review root");out.mkdir(exist_ok=True)
    board=out/(key+".html");atomic_text(board,"\n".join(chunks))
    report={"schema":1,"reviewed_main":main_sha,"subset_generation":key,"board":board.name,"board_sha256":digest(root,board),
      "visual_approval":False,"models":[{k:v for k,v in row.items() if k not in ("previews","icon")} | {"preview_hashes":{k:v["sha256"] for k,v in row["previews"].items()}} for row in rows],
      "materials":[{k:v for k,v in row.items() if k!="icon"} for row in materials],"missing_normal_previews":missing}
    atomic_pointer(out/"current.json",report)
    print("PLAYTEST_ART_REVIEW_GAPS",json.dumps(missing))
    print("PLAYTEST_ART_REVIEW_OK models=42 materials=14 board="+str(board))
if __name__=="__main__":
    p=argparse.ArgumentParser();p.add_argument("--root",type=Path,required=True);p.add_argument("--main-sha",required=True);a=p.parse_args()
    require(re.fullmatch("[0-9a-f]{40}",a.main_sha),"Invalid main revision");build(a.root.resolve(),a.main_sha)
