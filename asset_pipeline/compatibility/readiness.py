"""Finalize technical prototype evidence, not release approval or game integration."""
import argparse, json, re, sys
from pathlib import Path
HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"runtime_package"))
from package import read, checked, digest, require, verify_package, atomic_pointer
from playtest_subset import verify_subset, select

def load_generation(root,catalog):
    ptr=read(root,root/catalog/"current.json")
    key=ptr["generation"]
    require(re.fullmatch("[0-9a-f]{64}",key) and ptr["schema"]==1 and ptr["manifest"]==f"generations/{key}/manifest.json","Invalid generation pointer "+catalog)
    folder=root/catalog/"generations"/key
    man=read(root,folder/"manifest.json")
    require(man["generation"]==key,"Generation mismatch "+catalog)
    return folder,man

def run(root,main,revision):
    full,manifest=load_generation(root,"runtime-asset-package")
    verify_package(full,manifest)
    subset,sm=load_generation(root,"playtest-asset-subset")
    verify_subset(subset,sm)
    compat=read(root,root/"asset-compatibility"/"current.json")
    review=read(root,root/"playtest-art-review"/"current.json")
    qc=read(root,root/"asset-qc"/"current.json")
    require(qc["revision"]==revision and qc["registry_sha256"]==manifest["registry_sha256"],"Stale QC evidence")
    require(compat["reviewed_main"]==sm["reviewed_main"]==review["reviewed_main"]==main,"Stale main review")
    require(compat["package_generation"]==sm["source_generation"]==manifest["generation"] and compat["package_manifest_sha256"]==digest(full,full/"manifest.json"),"Stale package evidence")
    require(review["subset_generation"]==sm["generation"],"Stale board evidence")
    chosen,bindings=select(manifest,compat)
    require(chosen==sm["assets"] and bindings==sm["bindings"] and sm["material_icons"]==compat["material_icons"],"Subset selection mismatch")
    require(len(chosen)==105 and len(bindings)==46 and len(review["models"])==45 and len(review["materials"])==15,"Review coverage")
    require(not review["missing_normal_previews"] and review["visual_approval"] is False,"Unexpected visual status")
    board=root/"playtest-art-review"/review["board"]
    require(review["board"]==sm["generation"]+".html" and digest(root,board)==review["board_sha256"],"Review board integrity")
    for row in review["models"]:
        require(row["id"] in chosen and row["sha256"]==chosen[row["id"]]["sha256"] and "normal" in row["preview_hashes"],"Model review provenance")
    require({r["id"] for r in review["models"]}=={k for k in chosen if k.split(".")[2]=="model"},"Model review identities")
    require({r["name"] for r in review["materials"]}==set(sm["material_icons"]),"Material review identities")
    for row in review["materials"]:
        require(row["id"]==sm["material_icons"][row["name"]]["icon"] and row["sha256"]==chosen[row["id"]]["sha256"],"Material review provenance")
    report={"schema":1,"reviewed_main":main,"review_revision":revision,"full_generation":manifest["generation"],"subset_generation":sm["generation"],
      "technical_prototype_package_ready":True,"release_ready":False,"automatic_activation":False,"live_game_integration_verified":False,
      "visual_approval":False,"audio_approval":False,"graphics_performance_verified":False,"distribution_approval":False,
      "counts":{"registry":len(manifest["assets"]),"subset":len(chosen),"models":45,"materials":15,"bindings":46},
      "payload_bytes":{"full":manifest["total_payload_bytes"],"subset":sm["total_payload_bytes"]},
      "review_board":str(board.relative_to(root)),"review_board_sha256":review["board_sha256"],
      "open_gates":[
        "Inspect actual visual previews and gameplay, identify and refine defects; approve exact revisions.",
        "Listen to and mix audio; decide optional music usage.",
        "Coordinate game-side adoption with main development; retain P0 and expansion loaders and fallbacks until native tests pass.",
        "Measure actual SteamOS/Deck gameplay rendering performance; optimize only demonstrated bottlenecks.",
        "Confirm complete release content, rights/provenance, distribution and final art approval."],
      "notes":"Technical candidate packages only. Existing legacy game staging remains unchanged. Main revision is pinned evidence, not certification of later commits."}
    out=root/"asset-readiness";require(out.resolve()==out,"Unsafe readiness folder");out.mkdir(exist_ok=True)
    atomic_pointer(out/"current.json",report)
    print("ASSET_READINESS_OK registry=420 subset=105 models=45 materials=15 bindings=46 release_ready=false")
    print("ASSET_REVIEW_BOARD",board)
if __name__=="__main__":
    p=argparse.ArgumentParser();p.add_argument("--root",type=Path,required=True);p.add_argument("--main-sha",required=True);p.add_argument("--revision",required=True);a=p.parse_args()
    require(all(re.fullmatch("[0-9a-f]{40}",v) for v in (a.main_sha,a.revision)),"Invalid revision")
    run(a.root.resolve(),a.main_sha,a.revision)
