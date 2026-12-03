"""Original 64px UI symbols. No external assets or font dependencies."""
import argparse, hashlib, json, os, re, tempfile, subprocess
from pathlib import Path
from xml.etree import ElementTree as ET

OUTLINE="#34444a"
def poly(points,fill,stroke=OUTLINE):
    return f'<polygon points="{points}" fill="{fill}" stroke="{stroke}" stroke-width="2.3" stroke-linejoin="round"/>'
def rect(x,y,w,h,fill,rx=3):
    return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{rx}" fill="{fill}" stroke="{OUTLINE}" stroke-width="2.3"/>'
def line(d,color=OUTLINE,w=3):
    return f'<path d="{d}" fill="none" stroke="{color}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round"/>'
def circle(x,y,r,fill):
    return f'<circle cx="{x}" cy="{y}" r="{r}" fill="{fill}" stroke="{OUTLINE}" stroke-width="2.3"/>'
"""Original prototype UI glyphs; no gameplay state or rules."""
import math
def star(cx=32,cy=32,r=25):
    return poly(" ".join(f"{cx+math.cos(-math.pi/2+i*math.pi/5)*r*(1 if i%2==0 else .44):.2f},{cy+math.sin(-math.pi/2+i*math.pi/5)*r*(1 if i%2==0 else .44):.2f}" for i in range(10)),"#f7df8d")
def outline(d,color="#e4f2f3",w=4):
    return line(d,"#34444a",w+4)+line(d,color,w)
def ring(cx,cy,r,color,dash=""):
    return f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="none" stroke="#34444a" stroke-width="6"/><circle cx="{cx}" cy="{cy}" r="{r}" fill="none" stroke="{color}" stroke-width="3"'+(f' stroke-dasharray="{dash}"' if dash else '')+'/>'
def bar(color,track=False):
    # Uniform untextured mask; renderer may stretch/crop the interior.
    return rect(3,20,58,24,"#35444d" if track else color,4)
def corners(color):
    return outline("M8 23V8H23M41 8H56V23M56 41V56H41M23 56H8V41",color,5)
ICONS={
"research":circle(28,27,17,"#b4d8df")+outline("M40 40L56 56","#e4f2f3",7)+line("M20 27H36M28 19V35","#34444a",3),
"upgrade":poly("10,29 32,7 54,29 43,29 43,55 21,55 21,29","#a9d5a1"),
"burning":poly("14,44 16,25 25,34 33,7 44,27 51,22 54,45 43,56 25,57","#e77a43")+poly("24,45 32,28 42,44 38,53 29,53","#ffe4a0"),
"poison":circle(32,29,21,"#a9c777")+circle(25,28,5,"#34444a")+circle(39,28,5,"#34444a")+outline("M22 44L42 52M42 44L22 52","#dcecc0",4),
"slowing":circle(32,32,25,"#b7dbf0")+line("M32 13V33L44 39","#34444a",5)+outline("M21 47L32 53 43 47","#e6f5ff",3),
"freezing":outline("M32 6V58M9 19L55 45M9 45L55 19M24 12L32 20 40 12M24 52L32 44 40 52","#b9e8f8",4),
"electrical":poly("35,5 13,34 29,34 24,59 52,25 35,25","#f5de87"),
"shield":poly("32,6 54,15 50,39 32,58 14,39 10,15","#8cbfd8")+line("M32 15V46","#e1f4fb",3),
"regeneration":poly("23,8 41,8 41,23 56,23 56,41 41,41 41,56 23,56 23,41 8,41 8,23 23,23","#a7d29a"),
"booster-aura":ring(32,32,26,"#b9a6e8")+poly("32,13 49,32 32,51 15,32","#c8b8eb"),
"armor-reduction":poly("32,6 54,15 50,39 32,58 14,39 10,15","#c5b19b")+outline("M34 12L23 28 39 34 29 52","#f1d2b0",4),
"rarity-indicator":poly("32,5 58,32 32,59 6,32","#e7e8e6")+poly("32,16 48,32 32,48 16,32","#a8afb2"),
"tier-star":star(),
"health-bar-track":bar("#35444d",True),"health-bar-fill":bar("#8fc77f"),
"shield-bar-track":bar("#35444d",True)+line("M8 39H56","#6b91a7",2),"shield-bar-fill":bar("#87c6e4"),
"experience-bar-track":bar("#35444d",True)+line("M8 39H56","#8d80b7",2),"experience-bar-fill":bar("#b7a3e4"),
"production-bar-track":bar("#35444d",True)+line("M8 39H56","#b2956c",2),"production-bar-fill":bar("#e4be79"),
"tower-range":ring(32,32,26,"#a9d5f0")+circle(32,32,3,"#a9d5f0"),
"booster-range":ring(32,32,26,"#cab6ed","5 4")+circle(32,32,4,"#cab6ed"),
"valid-placement":corners("#a5d59a")+outline("M17 32L27 42 48 20","#a5d59a",6),
"invalid-placement":corners("#e9a199")+outline("M20 20L44 44M44 20L20 44","#e9a199",6),
"building-footprint":poly("32,7 58,22 58,42 32,57 6,42 6,22","#b0c5ca")+line("M6 22L32 33 58 22M32 33V57","#34444a",3),
"land-plot-boundary":outline("M6 32L32 7 58 32 32 57 6 32","#e4d19e",4)+line("M19 32L32 19 45 32 32 45Z","#34444a",2),
"enemy-path":outline("M8 49H25V15H52M42 5L52 15 42 25","#e3c28c",5),
"power-shortage":poly("32,5 59,56 5,56","#e6c27e")+poly("34,18 21,33 31,33 27,49 44,29 34,29","#34444a"),
"storage-full":rect(8,15,48,42,"#c2ac8a")+line("M8 27H56M17 15L23 7H41L47 15","#34444a",3)+outline("M32 46V34M24 39L32 31 40 39","#fff2c7",3),
"material-shortage":poly("6,27 32,12 58,27 58,48 32,59 6,48","#b5bcb8")+line("M6 27L32 42 58 27M32 42V59","#34444a",3)+outline("M25 27H39","#f5c0a5",5),
"building-selection":corners("#e9d5a6")+rect(22,22,20,20,"#b5c4c5"),
"tower-selection":corners("#9bd4ef")+ring(32,32,12,"#9bd4ef"),
}
def main():
    p=argparse.ArgumentParser();p.add_argument("--root",type=Path,required=True);p.add_argument("--godot",required=True);p.add_argument("--revision",required=True);a=p.parse_args()
    assert re.fullmatch("[0-9a-f]{40}",a.revision)
    assert len(ICONS)==33
    payload={k:('<svg xmlns="http://www.w3.org/2000/svg" width="64" height="64" viewBox="0 0 64 64">'+v+'</svg>\n').encode() for k,v in ICONS.items()}
    assert len(set(payload.values()))==33
    for raw in payload.values():
        root=ET.fromstring(raw);assert len(root)>0
        assert all(e.tag.rsplit("}",1)[-1] in ("svg","polygon","rect","path","circle","ellipse") for e in root.iter())
    key=hashlib.sha256(b"".join(k.encode()+b"\0"+v for k,v in sorted(payload.items()))).hexdigest()
    a.root.mkdir(parents=True,exist_ok=True);gens=a.root/"generations";gens.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(dir=a.root,prefix=".stage-") as d:
        work=Path(d);folder=work/"generation";folder.mkdir()
        manifest={"schema":1,"generation":key,"icons":[{"id":k,"file":k+".svg","sha256":hashlib.sha256(v).hexdigest()} for k,v in sorted(payload.items())]}
        for k,v in payload.items():(folder/(k+".svg")).write_bytes(v)
        (folder/"manifest.json").write_text(json.dumps(manifest,indent=2)+"\n")
        (work/"project.godot").write_text('config_version=5\n[application]\nconfig/name="UI icons"\n')
        env=dict(os.environ,TOWER_UI_ICON_DIR=str(folder),XDG_DATA_HOME=str(work/"data"),XDG_CONFIG_HOME=str(work/"config"),XDG_CACHE_HOME=str(work/"cache"))
        (work/"probe.gd").write_bytes(Path(__file__).with_name("probe.gd").read_bytes())
        result=subprocess.run([a.godot,"--headless","--path",str(work),"--script","res://probe.gd"],env=env,check=True,timeout=90,capture_output=True,text=True)
        print(result.stdout);print(result.stderr)
        assert "P5_UI_IMPORT_OK count=33 sizes=32,64" in result.stdout and "SCRIPT ERROR" not in result.stderr
        target=gens/key
        if target.exists():
            assert (target/"manifest.json").read_bytes()==(folder/"manifest.json").read_bytes()
            for k,v in payload.items():assert (target/(k+".svg")).read_bytes()==v
        else:os.rename(folder,target)
        pointer=dict(manifest,verified_revision=a.revision)
        tmp=work/"current.json";tmp.write_text(json.dumps(pointer,indent=2)+"\n");os.replace(tmp,a.root/"current.json")
    print("P5_UI_ICONS_READY count=33",key)
if __name__=="__main__":main()
