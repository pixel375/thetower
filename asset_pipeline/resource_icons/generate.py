"""Original 64px resource symbols. No external assets or font dependencies."""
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
def block(x,y,w,h,top,front,side):
    return poly(f"{x},{y+8} {x+w-9},{y} {x+w},{y+7} {x+9},{y+15}",top)+poly(f"{x},{y+8} {x+9},{y+15} {x+9},{y+15+h} {x},{y+8+h}",side)+poly(f"{x+9},{y+15} {x+w},{y+7} {x+w},{y+7+h} {x+9},{y+15+h}",front)
def rock(top,side,vein=None):
    s=poly("6,43 12,22 29,9 48,16 58,37 48,54 21,57",top)+poly("6,43 27,36 48,16 58,37 48,54 21,57",side)
    if vein:s+=poly("16,24 28,17 36,22 28,31 19,32",vein)+poly("35,39 45,30 52,35 46,45 38,48",vein)
    return s
def ingot(top,front,side):
    return block(7,15,48,18,top,front,side)+line("M20 37L45 30","#ffffff",2)
def pile(top,shade):
    return poly("5,49 13,36 21,31 28,15 36,20 43,35 55,40 59,50 40,57 20,56",top)+poly("5,49 27,41 36,20 43,35 55,40 59,50 40,57 20,56",shade)
def bottle(color,cap):
    return rect(25,7,14,12,cap,2)+rect(17,18,30,39,color,7)+line("M23 26V45","#e5e9e1",3)
def chip(body,core,pins="#d8b26c"):
    s=rect(11,11,42,42,body,6)+rect(22,22,20,20,core,3)
    for a in (17,27,37,47):
        s+=line(f"M{a} 5V12M{a} 52V59M5 {a}H12M52 {a}H59",pins,4)
    return s
def gear():
    import math
    pts=[]
    for i in range(32):
        a=i*math.tau/32;r=27 if i%4 in (1,2) else 22
        pts.append(f"{32+r*math.cos(a):.2f},{32+r*math.sin(a):.2f}")
    return poly(" ".join(pts),"#8c9da1")+circle(32,32,13,"#46575f")+circle(32,32,6,"#d8e1df")
def coil(color):
    return rect(14,12,36,40,"#61757a",4)+''.join(f'<ellipse cx="32" cy="{y}" rx="21" ry="6" fill="none" stroke="{color}" stroke-width="5"/>' for y in (17,25,33,41,49))
ICONS={
"wood":block(8,12,43,22,"#d1a06a","#a97747","#805431")+circle(44,37,12,"#dfb57a")+circle(44,37,6,"#bc854f"),
"stone":rock("#b5bdb7","#818f91"),
"processed-stone":block(6,12,50,12,"#c5c9c1","#929b97","#697976")+block(6,32,50,8,"#d0d4cd","#a0aba4","#778580")+line("M29 20V31M40 40V48","#687975",2),
"copper-ore":rock("#a0a7a0","#687777","#d58c56"),
"iron-ore":rock("#aaa6a0","#6f7679","#a95547"),
"coal":rock("#50595e","#2e383d","#7b858a"),
"crude-oil":'<path d="M32 5Q51 31 53 42Q54 59 32 59Q10 59 11 42Q13 31 32 5Z" fill="#303c44" stroke="#17282f" stroke-width="3"/>'+line("M21 42Q21 48 26 50","#8eacb8",3),
"silver":ingot("#e1e7e8","#b5c5cd","#85959d"),
"gold":ingot("#ffe08e","#d9aa4c","#ac7933"),
"platinum":ingot("#e4e1f1","#b7b5cf","#777c9c")+line("M17 23L23 18","#ffffff",3),
"charcoal":rock("#4a4741","#252d2d","#77695b")+line("M15 45L24 33L21 20","#a29988",2),
"copper-ingots":ingot("#e5ae7d","#c57f51","#925637"),
"iron-ingots":ingot("#b6bec0","#7f8c90","#59686c"),
"sand":pile("#e4c58d","#c3a36c"),
"cement-powder":pile("#e1ddd0","#a8aaa6")+rect(8,8,19,25,"#bfb5a0"),
"wooden-planks":block(6,12,47,9,"#dca86c","#b37c47","#885630")+block(8,29,47,9,"#d7a46c","#ae7946","#885630"),
"copper-wire":coil("#d88d51")+line("M50 49L58 55","#d88d51",4),
"iron-plates":block(6,14,49,5,"#aeb9bd","#77888e","#54676e")+block(6,30,49,5,"#b9c4c7","#819297","#54676e"),
"glass":poly("9,14 49,7 55,49 15,56","#9cd7dd")+line("M19 43L41 19M28 48L46 29","#e2f7f6",3),
"bricks":rect(7,11,50,40,"#b9684c")+line("M7 24H57M7 38H57M23 11V24M40 24V38M23 38V51","#efd3ae",3),
"rubber":circle(32,32,26,"#435158")+circle(32,32,13,"#aebdb9")+line("M14 17L20 22M44 12L42 20M51 42L44 39M20 52L24 45","#82928f",3),
"concrete":block(8,10,48,27,"#c5c8bd","#a0a69e","#7d8883")+circle(28,35,2,"#626e69")+circle(44,30,2,"#626e69"),
"refined-fuel":bottle("#ba9b56","#536b71")+poly("32,25 40,39 37,47 27,47 24,39","#f6d483"),
"gears":gear(),
"wooden-pallets":block(6,10,50,9,"#d7a875","#ab7442","#81552e")+block(8,32,46,6,"#c9945c","#976a42","#795238")+line("M18 18L18 39M33 15L33 36M48 12L48 32","#795238",3),
"circuit-boards":rect(6,8,52,48,"#477a55")+rect(23,23,18,18,"#38484c")+line("M12 14H24V23M50 15H40V23M13 50H24V41M50 50H40V41","#d5ba70",3),
"steel":ingot("#b4c6cc","#657c88","#435b68")+line("M22 41L40 37","#cde0e4",3),
"plastic":bottle("#76a7d0","#e1d0ae")+line("M19 35H45","#d5eaf4",4),
"silicon":circle(32,32,25,"#8295ba")+line("M14 23H50M10 34H54M17 45H47M23 13V51M34 8V56M45 14V50","#d4ddf0",2),
"electric-motors":rect(11,17,42,30,"#788b91",6)+circle(19,32,12,"#c69a63")+circle(19,32,5,"#52636c")+line("M47 32H59","#495b65",6)+line("M32 18V46M39 18V46","#c0cdce",3),
"batteries":rect(15,13,34,44,"#62875c",4)+rect(25,6,14,8,"#b0bdbd",2)+line("M33 21L23 36H33L29 49L42 32H32Z","#f0d276",4),
"processors":chip("#57747e","#b4cbd1"),
"sensors":rect(8,14,48,36,"#728d99",6)+circle(32,32,16,"#344f69")+circle(32,32,9,"#80d2e5")+circle(29,28,3,"#d9f6fc"),
"control-modules":rect(7,10,50,44,"#657b81",5)+rect(13,16,28,20,"#344e61")+line("M17 29L23 23L31 29L37 21","#83dfc9",2)+circle(47,22,3,"#e0bd73")+circle(47,32,3,"#83c78a")+line("M16 45H48","#c4d3d4",4),
"carbon-fiber":rect(7,9,50,46,"#35434d",4)+''.join(line(f"M{x} 13L{x+12} 25L{x} 37L{x+12} 49","#788995",3) for x in (11,26,41) if x+12<56),
"ai-control-modules":chip("#534c7f","#a3a4ef","#b5bfe9")+circle(32,32,5,"#e5d9fc"),
"superconductors":coil("#77ceda")+circle(32,32,8,"#e0f5ff"),
"energy-cores":poly("32,5 54,18 54,46 32,59 10,46 10,18","#5e7b98")+circle(32,32,17,"#72d7de")+circle(32,32,8,"#e1f9ea")
}
def main():
    p=argparse.ArgumentParser();p.add_argument("--root",type=Path,required=True);p.add_argument("--godot",required=True);p.add_argument("--revision",required=True);a=p.parse_args()
    assert re.fullmatch("[0-9a-f]{40}",a.revision)
    assert len(ICONS)==38
    payload={k:('<svg xmlns="http://www.w3.org/2000/svg" width="64" height="64" viewBox="0 0 64 64">'+v+'</svg>\n').encode() for k,v in ICONS.items()}
    assert len(set(payload.values()))==38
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
        (work/"project.godot").write_text('config_version=5\n[application]\nconfig/name="Resource icons"\n')
        env=dict(os.environ,TOWER_RESOURCE_ICON_DIR=str(folder),XDG_DATA_HOME=str(work/"data"),XDG_CONFIG_HOME=str(work/"config"),XDG_CACHE_HOME=str(work/"cache"))
        (work/"probe.gd").write_bytes(Path(__file__).with_name("probe.gd").read_bytes())
        subprocess.run([a.godot,"--headless","--path",str(work),"--script","res://probe.gd"],env=env,check=True,timeout=90)
        target=gens/key
        if target.exists():
            assert (target/"manifest.json").read_bytes()==(folder/"manifest.json").read_bytes()
            for k,v in payload.items():assert (target/(k+".svg")).read_bytes()==v
        else:os.rename(folder,target)
        pointer=dict(manifest,verified_revision=a.revision)
        tmp=work/"current.json";tmp.write_text(json.dumps(pointer,indent=2)+"\n");os.replace(tmp,a.root/"current.json")
    print("P5_RESOURCE_ICONS_READY count=38",key)
if __name__=="__main__":main()
