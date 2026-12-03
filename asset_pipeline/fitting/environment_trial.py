"""Combined P7 fitting trial with environment and deposit presentation adjustments."""
import argparse, difflib, subprocess
from pathlib import Path
from enemy_trial import prepare_enemy
EDITS={
  "game/P0Art.cs": [
    [
      "float depth=0,float yaw=0,bool expansion=false)",
      "float depth=0,float yaw=0,bool expansion=false,bool emphasizeHeight=false)"
    ],
    [
      "else {float f=Math.Min(width/Math.Max(size.X,size.Z),height/size.Y);scale=new Vector3(f,f,f);}",
      "else {float f=Math.Min(width/Math.Max(size.X,size.Z),height/size.Y);scale=new Vector3(f,emphasizeHeight?Math.Min(f*1.15f,height/size.Y):f,f);}"
    ],
    [
      "    private static IEnumerable<Node> Walk(Node root)",
      "    private static readonly HashSet<string> environmentFitLogged=new();\n    private static IEnumerable<Node> Walk(Node root)"
    ],
    [
      "            if(group==\"enemy\") GD.Print($\"ENEMY_FIT {id} width={size.X*scale.X:F3} depth={size.Z*scale.Z:F3} height={size.Y*scale.Y:F3}\");",
      "            if(group==\"enemy\") GD.Print($\"ENEMY_FIT {id} width={size.X*scale.X:F3} depth={size.Z*scale.Z:F3} height={size.Y*scale.Y:F3}\");\n            if(group==\"environment\")\n            {\n                var fitted=size*scale;\n                if(!fitted.IsFinite() || fitted.X>width+.0001f || fitted.Y>height+.0001f || fitted.Z>(depth>0?depth:width)+.0001f)\n                    throw new FormatException(\"Environment fit exceeds dimensions \"+id);\n                if(environmentFitLogged.Add(id))\n                    GD.Print($\"ENVIRONMENT_FIT_OK {id} width={fitted.X:F3} depth={fitted.Z:F3} height={fitted.Y:F3}\");\n            }"
    ]
  ],
  "game/SettlementView.cs": [
    [
      "P0Art.Attach(this,\"environment\",\"rock\",pos,.84f,.65f)",
      "P0Art.Attach(this,\"environment\",\"rock\",pos,.94f,.85f,emphasizeHeight:true)"
    ],
    [
      "Box(pos + new Vector3(0, .32f, 0), new Vector3(.84f, .65f, .84f)",
      "Box(pos + new Vector3(0, .425f, 0), new Vector3(.94f, .85f, .94f)"
    ],
    [
      "P0Art.Attach(this,\"environment\",deposit.ResourceId,p,.88f,1.15f,\n                expansion:deposit.ResourceId is \"coal\" or \"oil\")",
      "P0Art.Attach(this,\"environment\",deposit.ResourceId,p+new Vector3(0,.085f,0),.96f,1.45f,\n                expansion:deposit.ResourceId is \"coal\" or \"oil\",emphasizeHeight:true)"
    ],
    [
      "if (deposit.ResourceId == \"wood\") Tree(p);",
      "if (deposit.ResourceId == \"wood\") Tree(p+new Vector3(0,.085f,0));"
    ],
    [
      "Box(p + new Vector3(-.12f, .26f, 0), new Vector3(.55f, .48f, .65f), color);",
      "Box(p + new Vector3(-.12f, .39f, 0), new Vector3(.65f, .60f, .75f), color);"
    ],
    [
      "Box(p + new Vector3(.23f, .15f, .2f), new Vector3(.32f, .27f, .35f), color);",
      "Box(p + new Vector3(.23f, .265f, .2f), new Vector3(.38f, .36f, .42f), color);"
    ],
    [
      "P0Art.Attach(tree,\"environment\",\"vegetation\",Vector3.Zero,.86f,1.35f)",
      "P0Art.Attach(tree,\"environment\",\"vegetation\",Vector3.Zero,.94f,1.65f,emphasizeHeight:true)"
    ]
  ],
  "game/ExpeditionView.cs": [
    [
      "P0Art.Attach(terrain,\"environment\",\"rock\",ToWorld(obstacle.Center),width,height)",
      "P0Art.Attach(terrain,\"environment\",\"rock\",ToWorld(obstacle.Center),width,height,width)"
    ]
  ]
}
def prepare_environment(root):
    changes=prepare_enemy(root)
    for rel,edits in EDITS.items():
        old,new=changes[rel]
        for before,after in edits:
            if new.count(before)!=1:raise ValueError("Unexpected context "+rel+": "+before)
            new=new.replace(before,after,1)
        changes[rel]=(old,new)
    return changes
def main():
    p=argparse.ArgumentParser();p.add_argument("--main-dir",type=Path,required=True);p.add_argument("--apply",action="store_true");a=p.parse_args()
    root=a.main_dir.resolve();changes=prepare_environment(root)
    for rel,(old,new) in changes.items():
        print("".join(difflib.unified_diff(old.splitlines(True),new.splitlines(True),fromfile="a/"+rel,tofile="b/"+rel)),end="")
    if a.apply:
        if subprocess.check_output(["git","-C",str(root),"status","--porcelain","--untracked-files=no"],text=True).strip():raise ValueError("Refusing dirty checkout")
        for rel,(_,new) in changes.items():(root/rel).write_text(new)
        print("ENVIRONMENT_FIT_TRIAL_APPLIED files=3")
if __name__=="__main__":main()
