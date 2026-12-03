"""Verify real per-model cache reuse against the current immutable generation.
Temporary copies only; no changes to catalog or review decisions.
"""
import argparse
import json
from pathlib import Path
import tempfile
from publish import MODELS,VIEWS,restore,digest,validate,check_png

def main():
    p=argparse.ArgumentParser();p.add_argument("--root",type=Path,required=True);a=p.parse_args()
    root=a.root.resolve()
    pointer=json.loads((root/"current.json").read_text())
    gen=root/"generations"/pointer["generation"]
    manifest=json.loads((gen/"manifest.json").read_text())
    fp=manifest["fingerprint"]
    recipe={"schema":1,"blender":fp["blender"],"generator":fp["inputs"]["generate.py"],
        "shared_style":fp["shared_style_sha256"],"facility":fp["facility_sha256"],
        "palette":fp["palette_sha256"],"views":VIEWS}
    with tempfile.TemporaryDirectory(prefix=".reuse-test-",dir=root) as tmp:
        work=Path(tmp)
        for name,entry in zip(MODELS,manifest["models"]):
            assert entry["file"]==name+".glb"
            assert restore(root/"asset-cache",name,recipe,VIEWS,work),name
            raw=work/(name+".glb")
            assert digest(raw)==entry["sha256"]
            validate(raw)
            for suffix in (".blend",".json"):assert digest(raw.with_suffix(suffix))==entry["files"][suffix]
            for view,pixels in VIEWS.items():
                path=work/name/(view+".png");check_png(path,pixels)
                assert digest(path)==entry["files"][view]
    print("REF05_ASSET_CACHE_REUSE_OK count=4")

if __name__=="__main__":main()
