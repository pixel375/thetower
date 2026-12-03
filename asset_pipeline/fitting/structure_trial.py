"""Combined P7 fitting trial with building-specific height and upper-body audit."""
import argparse, difflib, subprocess
from pathlib import Path
from environment_trial import prepare_environment
EDITS={
  "game/P0Art.cs": [
    [
      "    public static P0Visual? Attach(",
      "    // Presentation trial: keep horizontal fit; selectively emphasize\n    // low building profiles. Do not alter gameplay or authored hierarchy.\n    private static float SettlementHeight(string id,float fitted,float cap)\n    {\n        float target=id switch\n        {\n            \"lumber\" or \"quarry\" or \"copper-mine\" or \"iron-mine\" or \"coal-mine\"=>1.10f,\n            \"raw-warehouse\" or \"crafted-warehouse\" or \"workshop\"=>1.15f,\n            \"stone-processing-plant\" or \"smelter\" or \"oil-refinery\" or \"manufacturing-plant\"=>1.30f,\n            \"oil-pump\"=>1.20f,\"liquid-storage-tank\"=>1.05f,\n            \"tower-research\" or \"commanders\"=>2.20f,\n            _=>fitted\n        };\n        return Math.Min(cap,Math.Min(fitted*1.30f,Math.Max(fitted,target)));\n    }\n    // Conservative upper-structure proxy, not exact visible surface area:\n    // ignore mesh AABBs wholly in the bottom 18% of the model.\n    private static Vector2 UpperBodyExtent(Node3D model,Vector3 lo,Vector3 hi)\n    {\n        float cutoff=lo.Y+(hi.Y-lo.Y)*.18f;\n        var low=new Vector2(float.PositiveInfinity,float.PositiveInfinity);\n        var high=new Vector2(float.NegativeInfinity,float.NegativeInfinity);\n        foreach(var mesh in Walk(model).OfType<MeshInstance3D>())\n        {\n            if(mesh.Mesh==null)continue;\n            var t=ModelTransform(mesh,model);var a=mesh.GetAabb();\n            var mlo=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);\n            var mhi=new Vector3(float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity);\n            for(int i=0;i<8;i++)\n            {\n                var p=t*(a.Position+new Vector3((i&1)!=0?a.Size.X:0,(i&2)!=0?a.Size.Y:0,(i&4)!=0?a.Size.Z:0));\n                mlo=mlo.Min(p);mhi=mhi.Max(p);\n            }\n            if(mhi.Y<=cutoff)continue;\n            low=low.Min(new Vector2(mlo.X,mlo.Z));\n            high=high.Max(new Vector2(mhi.X,mhi.Z));\n        }\n        return low.IsFinite() && high.IsFinite()?high-low:Vector2.Zero;\n    }\n    public static P0Visual? Attach("
    ],
    [
      "            // Authored settlement façades point along Blender +Y, imported",
      "            if(group==\"settlement\" && depth<=0)\n            {\n                float before=size.Y*scale.Y;\n                float after=SettlementHeight(id,before,height);\n                scale.Y=after/size.Y;\n                if(settlementFitLogged.Add(id+\":\"+width))\n                {\n                    var body=UpperBodyExtent(model,lo,hi);\n                    float bodyX=body.X/size.X,bodyZ=body.Y/size.Z;\n                    bool review=Math.Min(bodyX,bodyZ)<.70f;\n                    GD.Print($\"STRUCTURE_FIT_OK {id} before={before:F3} after={after:F3} body_x={bodyX:F3} body_z={bodyZ:F3} source_review={review}\");\n                }\n            }\n            // Authored settlement façades point along Blender +Y, imported"
    ],
    [
      "    private static readonly HashSet<string> environmentFitLogged=new();",
      "    private static readonly HashSet<string> environmentFitLogged=new(),settlementFitLogged=new();"
    ],
    [
      "            if(group==\"settlement\") GD.Print($\"SETTLEMENT_FIT {id} width={size.X*scale.X:F3} depth={size.Z*scale.Z:F3} height={size.Y*scale.Y:F3}\");",
      "            if(group==\"settlement\")\n            {\n                var fitted=size*scale;\n                if(!fitted.IsFinite() || fitted.X>width+.0001f || fitted.Z>width+.0001f || fitted.Y>height+.0001f)\n                    throw new FormatException(\"Structure fit exceeds dimensions \"+id);\n                GD.Print($\"SETTLEMENT_FIT {id} width={fitted.X:F3} depth={fitted.Z:F3} height={fitted.Y:F3}\");\n            }"
    ]
  ]
}
def prepare_structure(root):
    changes=prepare_environment(root)
    for rel,edits in EDITS.items():
        old,new=changes[rel]
        for before,after in edits:
            if new.count(before)!=1:raise ValueError("Unexpected context "+rel+": "+before)
            new=new.replace(before,after,1)
        changes[rel]=(old,new)
    return changes
def main():
    p=argparse.ArgumentParser();p.add_argument("--main-dir",type=Path,required=True);p.add_argument("--apply",action="store_true");a=p.parse_args()
    root=a.main_dir.resolve();changes=prepare_structure(root)
    for rel,(old,new) in changes.items():
        print("".join(difflib.unified_diff(old.splitlines(True),new.splitlines(True),fromfile="a/"+rel,tofile="b/"+rel)),end="")
    if a.apply:
        if subprocess.check_output(["git","-C",str(root),"status","--porcelain","--untracked-files=no"],text=True).strip():raise ValueError("Refusing dirty checkout")
        for rel,(_,new) in changes.items():(root/rel).write_text(new)
        print("STRUCTURE_FIT_TRIAL_APPLIED files=3")
if __name__=="__main__":main()
