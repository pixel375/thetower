"""Check every installed reference's cached payload against published bytes."""
import argparse
from pathlib import Path
import tempfile
from audit import CATALOGS,VIEWS,SIMS,audit,read_json,require
from cache import recipe_for,restore,read_payload,files_for

def main():
    p=argparse.ArgumentParser();p.add_argument("--root",type=Path,required=True);a=p.parse_args()
    root=a.root.resolve()
    report=audit(root)
    checked=0
    for catalog,names in CATALOGS.items():
        folder=root/catalog
        rows=[r for r in report["assets"] if r["catalog"]==catalog]
        key=rows[0]["generation"]
        gen=folder/"generations"/key
        manifest=read_json(root,gen/"manifest.json")
        views=dict(VIEWS)
        if catalog=="evolution-catalog":views.update(SIMS)
        generator="starter_tower.py" if catalog=="reference-catalog" else "generate.py"
        recipe=recipe_for(manifest["fingerprint"],generator,views)
        with tempfile.TemporaryDirectory(prefix=".verify-cache-",dir=folder) as tmp:
            work=Path(tmp)
            for name,entry in zip(names,manifest["models"]):
                require(entry["file"]==name+".glb","Manifest order mismatch")
                require(restore(folder/"asset-cache",name,recipe,views,work),"No valid cache for "+name)
                files=read_payload(work,files_for(name,views))
                require(files[name+".glb"]["sha256"]==entry["sha256"],"Restored GLB mismatch")
                for ext in (".blend",".json"):
                    require(files[name+ext]["sha256"]==entry["files"][ext],"Restored source/report mismatch")
                for view in views:
                    require(files[name+"/"+view+".png"]["sha256"]==entry["files"][view],"Restored preview mismatch")
                checked+=1
        print("FAMILY_CACHE_OK",catalog,len(names),flush=True)
    require(checked==len(report["assets"]),"Incomplete cache verification")
    print("ALL_REFERENCE_CACHE_OK count="+str(checked))

if __name__=="__main__":main()
