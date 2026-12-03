"""Original animated combat effect sprites; visual-only, independent of game timing."""
import argparse, hashlib, json, math, os, re, subprocess, tempfile
from pathlib import Path

# Slug, visual family, palette, loop suggestion. Duration is presentation only.
SPECS=[
("muzzle-flash","burst",("#fff4b0","#efaf48"),False),
("projectile-trails","trail",("#f8edca","#b2c5cb"),True),
("physical-impact","burst",("#e8dfce","#9b8977"),False),
("small-explosion","explosion",("#ffde81","#e27b40"),False),
("large-explosion","explosion",("#fff1a2","#c6533b"),False),
("energy-explosion","explosion",("#d7faff","#619fd6"),False),
("smoke","smoke",("#a8b6b8","#56636b"),True),
("burning","flame",("#ffe28f","#ef753e"),True),
("poison","cloud",("#d3ef95","#78ad52"),True),
("slowing","ring",("#c9eaff","#8ab4df"),True),
("freezing","crystal",("#e7faff","#78badc"),True),
("electrical","lightning",("#efffff","#739ee8"),True),
("shield","shield",("#a9efff","#508fc4"),True),
("regeneration","plus",("#dcffc7","#78bf79"),True),
("booster-aura","aura",("#e8e8ff","#a6a0e6"),True),
("armor-reduction","crack",("#f2cf94","#b57b63"),True),
("enemy-defeat","scatter",("#e4d6ba","#a9a18a"),False),
("boss-defeat","scatter",("#fff0ad","#cba85e"),False),
("hq-damage","crack",("#ffd3aa","#e17d55"),False),
("hq-destruction","explosion",("#ffe8a8","#a95b49"),False),
("coin-drop","coin",("#ffe79a","#c69440"),False),
]
N=8
SIZE=128
def f(v):return f"{v:.2f}"
def circle(x,y,r,c,o=1):
    return f'<circle cx="{f(x)}" cy="{f(y)}" r="{f(r)}" fill="{c}" opacity="{f(o)}"/>'
def ring(x,y,r,c,w,o=1):
    return f'<circle cx="{f(x)}" cy="{f(y)}" r="{f(r)}" fill="none" stroke="{c}" stroke-width="{f(w)}" opacity="{f(o)}"/>'
def poly(pts,c,o=1):
    return '<polygon points="'+' '.join(f(x)+','+f(y) for x,y in pts)+f'" fill="{c}" opacity="{f(o)}"/>'
def line(pts,c,w,o=1):
    return '<polyline points="'+' '.join(f(x)+','+f(y) for x,y in pts)+f'" fill="none" stroke="{c}" stroke-width="{f(w)}" stroke-linecap="round" stroke-linejoin="round" opacity="{f(o)}"/>'
def radial(x,y,r,n,phase=0,inner=0.48):
    return [(x+math.cos(phase+i*math.pi/n)*r*(1 if i%2==0 else inner),y+math.sin(phase+i*math.pi/n)*r*(1 if i%2==0 else inner)) for i in range(2*n)]
def frame(spec,i):
    slug,kind,(a,b),loop=spec
    t=i/N if loop else i/(N-1)
    pulse=.5+.5*math.sin(t*math.tau)
    fade=.32+.68*(1-t) if not loop else .78+.22*pulse
    q=t*math.tau
    s=""
    if kind=="burst":
        r=(15+36*t)*(1.15 if slug=="muzzle-flash" else 1)
        s=poly(radial(64,64,r,8,.4+t*.6),b,fade)+poly(radial(64,64,r*.58,8,.4+t*.6),a,fade)
        for j in range(6):
            ang=j*math.tau/6+.2
            s+=line([(64+math.cos(ang)*r*.76,64+math.sin(ang)*r*.76),(64+math.cos(ang)*(r+6),64+math.sin(ang)*(r+6))],a,3,fade)
    elif kind=="explosion":
        radius=17+(33 if slug!="small-explosion" else 22)*t
        s=ring(64,64,radius+5,b,5,fade*.7)
        for j in range(7):
            ang=j*math.tau/7+.13
            s+=circle(64+math.cos(ang)*radius*.57,64+math.sin(ang)*radius*.57,12+6*(1-t),b,fade*.74)
        s+=poly(radial(64,64,radius*.72,9,.2+t*.5),a,fade)
    elif kind=="trail":
        for j in range(4):
            y=37+j*17+3*math.sin(q+j)
            x=12+6*math.sin(q+j*.8)
            s+=line([(x,y),(49,y-3),(105-j*8,y)],b,8-j,fade*.55)
            s+=line([(62,y-2),(111-j*8,y-2)],a,3,fade)
    elif kind in ("smoke","cloud"):
        for j in range(6):
            ang=j*math.tau/6
            x=64+25*math.cos(ang+q*.12);y=64+19*math.sin(ang+q*.12)
            s+=circle(x,y,17+5*math.sin(q+j),b,.4+.2*pulse)
            s+=circle(x-4,y-5,10+3*math.sin(q+j),a,.55)
        if kind=="cloud":
            for j in range(3):s+=ring(44+j*20,62+9*math.sin(q+j),4+j,b,2,.9)
    elif kind=="flame":
        for j in range(3):
            x=34+30*j;h=36+12*math.sin(q+j)
            s+=poly([(x-17,100),(x-23,77),(x-12,61),(x-7,77),(x+4,77-h),(x+12,65),(x+23,79),(x+16,100)],b,.82)
            s+=poly([(x-9,100),(x-10,83),(x+3,65+5*pulse),(x+13,86),(x+8,100)],a,.94)
    elif kind in ("ring","aura"):
        s=ring(64,64,37+8*pulse,b,7,.48)+ring(64,64,29+6*pulse,a,3,.88)
        for j in range(6):
            ang=j*math.tau/6+q
            s+=circle(64+43*math.cos(ang),64+43*math.sin(ang),4,a,.9)
        if kind=="ring":
            s+=line([(48,51),(64,71),(80,51)],a,6,.9)+line([(48,69),(64,89),(80,69)],b,5,.85)
        else:s+=poly(radial(64,64,18+3*pulse,4),a,.75)
    elif kind=="crystal":
        for j in range(6):
            ang=j*math.tau/6
            s+=line([(64,64),(64+42*math.cos(ang),64+42*math.sin(ang))],b,6,.7+.2*pulse)
            for da in (-.6,.6):
                s+=line([(64+26*math.cos(ang),64+26*math.sin(ang)),(64+26*math.cos(ang)+13*math.cos(ang+da),64+26*math.sin(ang)+13*math.sin(ang+da))],a,4,.95)
        s+=circle(64,64,8+2*pulse,a,.9)
    elif kind=="lightning":
        pts=[(18,30),(48,47+9*pulse),(40,65),(84,57-7*pulse),(72,82),(111,98)]
        s=line(pts,b,12,.55)+line(pts,a,4,.98)
        s+=line([(48,47+9*pulse),(67,29),(89,18)],a,3,.8)
    elif kind=="shield":
        pts=[(64,19),(103,32),(98,78),(84,98),(64,110),(44,98),(30,78),(25,32)]
        s=poly(pts,b,.27)+line(pts+[pts[0]],a,5,.8)+ring(64,62,27+6*pulse,a,2,.56)
    elif kind=="plus":
        for j in range(3):
            x=32+j*32;y=80-22*((t+j/3)%1)
            s+=line([(x-9,y),(x+9,y)],a,6,.9)+line([(x,y-9),(x,y+9)],a,6,.9)
        s+=ring(64,64,43,b,4,.48+.2*pulse)
    elif kind=="crack":
        pts=[(28,31),(58,53),(48,70),(77,75),(97,100)]
        s=poly([(64,15),(108,39),(98,86),(64,112),(30,86),(20,39)],b,.26*fade)
        s+=line(pts,a,6,fade)+line([(58,53),(86,37),(101,43)],b,5,fade)+line([(48,70),(30,91)],a,4,fade)
        s+=ring(64,64,45,b,3,.42*fade)
    elif kind=="scatter":
        for j in range(9):
            ang=j*math.tau/9+.1
            r=13+35*t
            x=64+math.cos(ang)*r;y=64+math.sin(ang)*r
            s+=poly(radial(x,y,9-3*t,3,ang+q),a if j%2 else b,fade)
        s+=ring(64,64,14+37*t,b,4,fade*.65)
    elif kind=="coin":
        for j in range(3):
            x=34+j*30;y=84-39*math.sin(math.pi*t)+5*j
            s+=circle(x,y,12,b,fade)+ring(x,y,8,a,3,fade)+line([(x,y-5),(x,y+5)],a,3,fade)
    else:raise ValueError(kind)
    return ('<svg xmlns="http://www.w3.org/2000/svg" width="128" height="128" viewBox="0 0 128 128">'+s+'</svg>\n').encode()
def sha(data):return hashlib.sha256(data).hexdigest()
def main(specs=SPECS, render=frame):
    p=argparse.ArgumentParser();p.add_argument("--root",type=Path,required=True);p.add_argument("--godot",required=True);p.add_argument("--revision",required=True);a=p.parse_args()
    assert re.fullmatch("[0-9a-f]{40}",a.revision)
    count=len(specs)
    assert count>0 and len({s[0] for s in specs})==count
    payload={};entries=[]
    for spec in specs:
        slug,kind,palette,loop=spec
        files=[]
        for i in range(N):
            path=f"{slug}/{i:02}.svg";raw=render(spec,i);payload[path]=raw;files.append({"file":path,"sha256":sha(raw)})
        assert len({f["sha256"] for f in files})>=2,slug  # symmetric loop frames may intentionally repeat
        entries.append({"id":f"effect.{slug}.sprite","display_name":slug.replace("-"," ").title(),"frames":files,"atlas":f"{slug}/atlas.png","frame_size":[SIZE,SIZE],"frame_count":N,"fps":12,"loop_suggestion":loop,"visual_only":True})
    key=sha(json.dumps(entries,sort_keys=True).encode())
    a.root.mkdir(parents=True,exist_ok=True);gens=a.root/"generations";gens.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(dir=a.root,prefix=".stage-") as d:
        work=Path(d);folder=work/"generation";folder.mkdir()
        for path,raw in payload.items():
            out=folder/path;out.parent.mkdir(exist_ok=True);out.write_bytes(raw)
        manifest={"schema":1,"generation":key,"effects":entries}
        (folder/"manifest.json").write_text(json.dumps(manifest,indent=2)+"\n")
        (work/"project.godot").write_text('config_version=5\n[application]\nconfig/name="Combat effect validation"\n')
        (work/"probe.gd").write_bytes(Path(__file__).with_name("probe.gd").read_bytes())
        env=dict(os.environ,TOWER_EFFECT_DIR=str(folder),TOWER_EFFECT_COUNT=str(count),XDG_DATA_HOME=str(work/"data"),XDG_CONFIG_HOME=str(work/"config"),XDG_CACHE_HOME=str(work/"cache"))
        result=subprocess.run([a.godot,"--headless","--path",str(work),"--script","res://probe.gd"],env=env,check=False,timeout=100,capture_output=True,text=True)
        print(result.stdout);print(result.stderr)
        assert result.returncode==0 and f"P5_EFFECT_IMPORT_OK count={count} frames={count*N}" in result.stdout and "SCRIPT ERROR" not in result.stderr
        for e in entries:e["atlas_sha256"]=sha((folder/e["atlas"]).read_bytes())
        (folder/"manifest.json").write_text(json.dumps(manifest,indent=2)+"\n")
        # Rasterized atlas bytes are included in the immutable identity.
        key=sha(json.dumps(entries,sort_keys=True).encode());manifest["generation"]=key
        (folder/"manifest.json").write_text(json.dumps(manifest,indent=2)+"\n")
        target=gens/key
        if target.exists():
            assert (target/"manifest.json").read_bytes()==(folder/"manifest.json").read_bytes()
            for path,raw in payload.items():assert (target/path).read_bytes()==raw
            for e in entries:assert sha((target/e["atlas"]).read_bytes())==e["atlas_sha256"]
        else:os.rename(folder,target)
        tmp=work/"current.json";tmp.write_text(json.dumps(dict(manifest,verified_revision=a.revision),indent=2)+"\n");os.replace(tmp,a.root/"current.json")
    print(f"P5_EFFECT_CATALOG_READY count={count}",key)
if __name__=="__main__":main()
