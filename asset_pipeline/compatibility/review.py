"""Inspect pinned main integration contracts; never execute or modify main code."""
import argparse, ast, json, re, sys
from pathlib import Path
HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"runtime_package"))
from package import verify_package, atomic_pointer, require, read, digest

MATERIALS={
 "wood":"resource.wood.icon","stone":"resource.stone.icon","copper":"resource.copper-ore.icon",
 "iron":"resource.iron-ore.icon","coal":"resource.coal.icon","plank":"resource.wooden-planks.icon",
 "copper-ingot":"resource.copper-ingots.icon","iron-ingot":"resource.iron-ingots.icon",
 "oil":"resource.crude-oil.icon","gold":"resource.gold.icon",
 "processed-stone":"resource.processed-stone.icon","refined-fuel":"resource.refined-fuel.icon",
 "copper-wire":"resource.copper-wire.icon","iron-plate":"resource.iron-plates.icon","gears":"resource.gears.icon",
}
# Unknown future materials keep their existing fallback; no inferred aliases.
UNMAPPED={}
def literal(path,name):
    tree=ast.parse(path.read_text())
    matches=[n.value for n in tree.body if isinstance(n,ast.Assign) and any(isinstance(t,ast.Name) and t.id==name for t in n.targets)]
    require(len(matches)==1,"Missing main constant "+name)
    return ast.literal_eval(matches[0])
def expansion_live(view,field):
    prefix=r"expansion:\s*"
    if field=="building.TypeId":
        prefix+=r"(?:SettlementSession\.Definition\(building\.TypeId\)\.IsGenerator\s*\|\|\s*)?"
    match=re.search(prefix+re.escape(field)+r'\s+is\s+("[a-z-]+"(?:\s+or\s+"[a-z-]+")*)',view)
    require(match is not None,"Cannot inspect active expansion "+field)
    return set(re.findall(r'"([a-z-]+)"',match.group(1)))
def generator_ids(view,core):
    require(re.search(r'expansion:\s*SettlementSession\.Definition\(building\.TypeId\)\.IsGenerator\s*\|\|',view) is not None,"Generator activation contract changed")
    m=re.search(r'public bool IsGenerator\s*=>\s*Id is\s+(\w+(?:\s+or\s+\w+)*)\s*;',core)
    require(m is not None,"Generator predicate missing")
    names=m.group(1).split(" or ")
    ids=set()
    for name in names:
        hits=re.findall(r'\b'+re.escape(name)+r'\s*=\s*"([a-z-]+)"',core)
        require(len(hits)==1,"Generator constant missing or ambiguous "+name)
        ids.add(hits[0])
    require(ids=={"basic-generator","oil-power-plant","solar-panel-station"},"Generator roster drift")
    return ids
def run(root,main_dir,main_sha):
    pointer=read(root,root/"runtime-asset-package"/"current.json")
    require(pointer["schema"]==1 and pointer["automatic_activation"] is False and re.fullmatch("[0-9a-f]{64}",pointer["generation"]),"Package pointer")
    folder=root/"runtime-asset-package"/"generations"/pointer["generation"]
    require(pointer["manifest"]=="generations/"+pointer["generation"]+"/manifest.json","Package manifest pointer")
    manifest=read(root,folder/"manifest.json");verify_package(folder,manifest)
    require(manifest["generation"]==pointer["generation"],"Package generation")
    assets=manifest["assets"];bindings=manifest["legacy_gameplay_bindings"]
    p0=literal(main_dir/"scripts/stage-p0-assets.py","GROUPS")
    expected={g+"/"+i for g,ids in p0.items() for i in ids.split()}
    require(set(bindings)==expected|{"settlement/expedition-hq"},"P0 main roster drift")
    require(bindings["settlement/expedition-hq"]["model"]==bindings["settlement/hq"]["model"],"P0 alias drift")
    source=json.loads((HERE.parent/"registry"/"registry.json").read_text())
    locator={(r["catalog"],r["legacy_stem"]):r for r in source["models"]}
    expansion={}
    for cat,group,prefix,ids in literal(main_dir/"scripts/stage-expansion-assets.py","CATALOGS"):
        for name in ids.split():
            row=locator[(cat,prefix+name)];model=row["id"];icon=row["icon_id"]
            require(model in assets and icon in assets,"Missing expansion asset "+name)
            require(assets[model]["source"]["catalog"]==cat and assets[model]["source"]["legacy_id"]==prefix+name,"Expansion source mismatch")
            expansion[group+"/"+name]={"model":model,"icon":icon,"model_file":assets[model]["file"],"icon_file":assets[icon]["file"],
                "active_in_reviewed_main":False,"automatic_activation":False}
    require(len(expansion)==36,"Expansion roster drift")
    view=(main_dir/"game/SettlementView.cs").read_text()
    buildings=expansion_live(view,"building.TypeId")|generator_ids(view,(main_dir/"core/SettlementSession.cs").read_text())
    deposits=expansion_live(view,"deposit.ResourceId")
    active={"settlement/"+n for n in buildings}|{"environment/"+n for n in deposits}
    require(active<=set(expansion),"Live expansion asset missing")
    for k in active:expansion[k]["active_in_reviewed_main"]=True
    for k,row in expansion.items():
        group,name=k.split("/")
        want=set() if group=="environment" else {"Idle","Attack"} if group=="tower" else {"Idle"} if name in ("mission-board","liquid-storage-tank","hq-t2","hq-t3","hq-t4") else {"Idle","Work","Blocked"}
        require(set(assets[row["model"]]["model_metrics"]["animations"])==want,"Expansion clip mismatch "+k)
    # Preserve main material IDs, and report unmapped identities instead of guessing.
    materials=json.loads((main_dir/"content/settlement-start.json").read_text())["materials"]
    material_ids={m["id"] for m in materials}
    mapped={k:{"icon":v,"file":assets[v]["file"]} for k,v in MATERIALS.items() if k in material_ids}
    unmapped={k:UNMAPPED.get(k,"Unreviewed material; existing fallback remains.") for k in sorted(material_ids-set(mapped))}
    require(len(mapped)+len(unmapped)==len(material_ids),"Material coverage")
    p0_art=(main_dir/"game/P0Art.cs").read_text()
    tower_view=(main_dir/"game/ExpeditionView.cs").read_text()
    stars=(main_dir/"game/TierStars.cs").read_text()
    require('n.Name.ToString()=="aim_pivot"' in p0_art and "tower remains stationary" in p0_art and "VerifyStationaryAim" in tower_view,"Stationary aiming contract changed")
    require("TierStars.Create" in tower_view and "TierStars.Create" in view and "new string('★',tier)" in stars,"Tier-star contract changed")
    # Actual live tower definitions must retain original P0 bindings.
    catalog=(main_dir/"core/BattleTowerCatalog.cs").read_text()
    commander=(main_dir/"core/StarterCommander.cs").read_text()
    tower_ids=set(re.findall(r'BattleTowerDefinition\s+\w+\s*\{\s*get;\s*\}\s*=\s*new\("([a-z-]+)"',catalog))
    match=re.search(r'const string Id\s*=\s*"([a-z-]+)"',commander)
    require(match is not None,"Starter commander identity")
    tower_ids.add(match.group(1))
    require({"tower/"+k for k in tower_ids}=={k for k in expected if k.startswith("tower/")},"Live tower roster drift")
    # Main uses a different manifest and legacy effect paths. Do not switch automatically.
    report={"schema":1,"reviewed_main":main_sha,"package_generation":manifest["generation"],"package_manifest_sha256":digest(folder,folder/"manifest.json"),
      "prototype_only":True,"automatic_activation":False,"p0_bindings":bindings,"expansion":expansion,"material_icons":mapped,"unmapped_materials":unmapped,
      "legacy_loader_retained":True,"legacy_effects_retained":True,"live_expansion":sorted(active),
      "notes":["Main P0 and expansion staging contracts remain separate from the unified package.","Original P0 symbols and shot styles are not replaced by new atlases.","New icons, effects, sound and optional music are not automatically activated.","Current aim and tier-star rules retained; source review is not a live gameplay test.","Main changes after the reviewed revision require revalidation."]}
    out=root/"asset-compatibility";out.mkdir(exist_ok=True)
    require(out.resolve()==out,"Unsafe compatibility report path")
    atomic_pointer(out/"current.json",report)
    print("ASSET_COMPATIBILITY_LIVE_EXPANSION",json.dumps(sorted(active)))
    print("ASSET_COMPATIBILITY_UNMAPPED",json.dumps(unmapped,sort_keys=True))
    print(f"ASSET_COMPATIBILITY_OK p0={len(expected)} alias=1 expansion={len(expansion)} active={len(active)} materials_mapped={len(mapped)} materials_unmapped={len(unmapped)}")
if __name__=="__main__":
    p=argparse.ArgumentParser();p.add_argument("--root",type=Path,required=True);p.add_argument("--main-dir",type=Path,required=True);p.add_argument("--main-sha",required=True);a=p.parse_args()
    require(re.fullmatch("[0-9a-f]{40}",a.main_sha),"Invalid main revision")
    run(a.root.resolve(),a.main_dir.resolve(),a.main_sha)
