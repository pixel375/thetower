"""Combined settlement and expedition presentation trial; exact context, isolated checkout."""
import argparse, difflib, subprocess
from pathlib import Path
from settlement_trial import prepare
EDITS={
  "game/P0Art.cs": [
    [
      "    public static P0Visual? Attach(",
      "    // Rest-pose horizontal envelope: fixed mesh corners plus the full\n    // yaw circle of the weapon attachment. Horizontal scale remains uniform.\n    private static Transform3D ModelTransform(Node node,Node3D model)\n    {\n        var local=node is Node3D spatial?spatial.Transform:Transform3D.Identity;\n        return node==model?local:ModelTransform(node.GetParent(),model)*local;\n    }\n    private static (Vector3 Scale,float Sweep) TowerFit(Node3D model,Vector3 lo,Vector3 hi,float width,float height)\n    {\n        var size=hi-lo;var center=(lo+hi)*.5f;\n        var aim=Walk(model).OfType<Node3D>().FirstOrDefault(n=>n!=model && n.Name.ToString()==\"aim_pivot\");\n        float sweep=Math.Max(size.X,size.Z);\n        if(aim!=null)\n        {\n            var origin=ModelTransform(aim,model).Origin;\n            float radius=0;\n            foreach(var mesh in Walk(model).OfType<MeshInstance3D>())\n            {\n                if(mesh.Mesh==null || !aim.IsAncestorOf(mesh))continue;\n                var transform=ModelTransform(mesh,model);var box=mesh.GetAabb();\n                for(int i=0;i<8;i++)\n                {\n                    var p=transform*(box.Position+new Vector3((i&1)!=0?box.Size.X:0,(i&2)!=0?box.Size.Y:0,(i&4)!=0?box.Size.Z:0));\n                    radius=Math.Max(radius,new Vector2(p.X-origin.X,p.Z-origin.Z).Length());\n                }\n            }\n            sweep=Math.Max(sweep,2*(radius+Math.Max(Math.Abs(origin.X-center.X),Math.Abs(origin.Z-center.Z))));\n        }\n        float f=Math.Min(width/sweep,height/size.Y);\n        // Provisional height emphasis; yaw is unaffected by equal X/Z scale.\n        float vertical=Math.Min(f*1.2f,height/size.Y);\n        return (new Vector3(f,vertical,f),sweep*f);\n    }\n    public static P0Visual? Attach("
    ],
    [
      "            else {float f=Math.Min(width/Math.Max(size.X,size.Z),height/size.Y);scale=new Vector3(f,f,f);}",
      "            else if(group==\"tower\") scale=TowerFit(model,lo,hi,width,height).Scale;\n            else {float f=Math.Min(width/Math.Max(size.X,size.Z),height/size.Y);scale=new Vector3(f,f,f);}"
    ],
    [
      "            if(group==\"settlement\") GD.Print($\"SETTLEMENT_FIT {id} width={size.X*scale.X:F3} depth={size.Z*scale.Z:F3} height={size.Y*scale.Y:F3}\");",
      "            if(group==\"settlement\") GD.Print($\"SETTLEMENT_FIT {id} width={size.X*scale.X:F3} depth={size.Z*scale.Z:F3} height={size.Y*scale.Y:F3}\");\n            if(group==\"tower\") GD.Print($\"TOWER_FIT {id} width={size.X*scale.X:F3} depth={size.Z*scale.Z:F3} height={size.Y*scale.Y:F3}\");"
    ],
    [
      "            node.Free();if(!ok){GD.PushError(\"P0_ART clip or mesh missing \"+pair.Key);return false;}",
      "            if(parts[0]==\"tower\")\n            {\n                var lo=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);\n                var hi=new Vector3(float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity);\n                if(!Bounds(node,Transform3D.Identity,ref lo,ref hi))ok=false;\n                else\n                {\n                    var fit=TowerFit(node,lo,hi,1.1f,1.9f);\n                    var size=hi-lo;\n                    ok &= fit.Sweep<=1.1001f && size.Y*fit.Scale.Y<=1.9001f && fit.Scale.X>0 && fit.Scale.Y>0 && fit.Scale.X==fit.Scale.Z;\n                    GD.Print($\"TOWER_FIT_VERIFY {parts[1]} sweep={fit.Sweep:F3} height={size.Y*fit.Scale.Y:F3} ok={ok}\");\n                }\n            }\n            node.Free();if(!ok){GD.PushError(\"P0_ART clip, mesh or fit invalid \"+pair.Key);return false;}"
    ]
  ],
  "game/ExpeditionView.cs": [
    [
      "P0Art.Attach(root,\"tower\",tower.TypeId,Vector3.Zero,1.1f,1.5f)",
      "P0Art.Attach(root,\"tower\",tower.TypeId,Vector3.Zero,1.1f,1.9f)"
    ],
    [
      "towerStars.Add(tower.Id,TierStars.Create(root,1.8f,TierStars.TowerTier(tower.Tiers)));",
      "float starHeight=towerArt[tower.Id].FittedHeight>0?towerArt[tower.Id].FittedHeight+.30f:1.8f;\n        towerStars.Add(tower.Id,TierStars.Create(root,starHeight,TierStars.TowerTier(tower.Tiers)));"
    ]
  ]
}
def prepare_combined(root):
    changes=prepare(root)
    for rel,edits in EDITS.items():
        old,new=changes[rel]
        for before,after in edits:
            if new.count(before)!=1:raise ValueError("Unexpected context "+rel+": "+before)
            new=new.replace(before,after,1)
        changes[rel]=(old,new)
    return changes
def main():
    p=argparse.ArgumentParser();p.add_argument("--main-dir",type=Path,required=True);p.add_argument("--apply",action="store_true");a=p.parse_args()
    root=a.main_dir.resolve()
    changes=prepare_combined(root)
    for rel,(old,new) in changes.items():
        print("".join(difflib.unified_diff(old.splitlines(True),new.splitlines(True),fromfile="a/"+rel,tofile="b/"+rel)),end="")
    if a.apply:
        if subprocess.check_output(["git","-C",str(root),"status","--porcelain","--untracked-files=no"],text=True).strip():
            raise ValueError("Refusing dirty checkout")
        for rel,(_,new) in changes.items():(root/rel).write_text(new)
        print("COMBINED_FIT_TRIAL_APPLIED files=3")
if __name__=="__main__":main()
