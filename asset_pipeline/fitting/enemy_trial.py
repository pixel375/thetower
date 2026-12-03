"""Combined settlement, tower and enemy fitting trial; no gameplay/core changes."""
import argparse, difflib, subprocess
from pathlib import Path
from tower_trial import prepare_combined
EDITS={
  "game/P0Art.cs": [
    [
      "    public static P0Visual? Attach(",
      "    // Presentation dimensions only; simulation geometry remains authoritative.\n    internal static float EnemyVisualSize(string id,bool boss=false,bool mini=false)=>id switch\n    {\n        \"scout\"=>.72f,\"guard\"=>1.00f,\"winged-scout\"=>.74f,\"swift-flier\"=>.68f,\n        \"mini-guardian\"=>1.28f,\"final-guardian\"=>1.55f,\n        _=>mini?1.28f:boss?1.55f:.72f\n    };\n    private static Vector3 EnemyFitDimensions(Vector3 size,float nominal,bool flying)\n    {\n        float width=flying?nominal*2.4f:nominal;\n        float f=Math.Min(width/Math.Max(size.X,size.Z),nominal/size.Y);\n        return size*f;\n    }\n    public static P0Visual? Attach("
    ],
    [
      "            if(group==\"tower\") GD.Print($\"TOWER_FIT {id} width={size.X*scale.X:F3} depth={size.Z*scale.Z:F3} height={size.Y*scale.Y:F3}\");",
      "            if(group==\"tower\") GD.Print($\"TOWER_FIT {id} width={size.X*scale.X:F3} depth={size.Z*scale.Z:F3} height={size.Y*scale.Y:F3}\");\n            if(group==\"enemy\") GD.Print($\"ENEMY_FIT {id} width={size.X*scale.X:F3} depth={size.Z*scale.Z:F3} height={size.Y*scale.Y:F3}\");"
    ],
    [
      "            node.Free();if(!ok){GD.PushError(\"P0_ART clip, mesh or fit invalid \"+pair.Key);return false;}",
      "            if(parts[0]==\"enemy\")\n            {\n                var lo=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);\n                var hi=new Vector3(float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity);\n                if(!Bounds(node,Transform3D.Identity,ref lo,ref hi))ok=false;\n                else\n                {\n                    float nominal=EnemyVisualSize(parts[1]);\n                    bool flying=parts[1] is \"winged-scout\" or \"swift-flier\";\n                    var dimensions=EnemyFitDimensions(hi-lo,nominal,flying);\n                    ok &= dimensions.IsFinite() && dimensions.X>0 && dimensions.Y>0 && dimensions.Z>0 &&\n                        Math.Max(dimensions.X,dimensions.Z)<=nominal*(flying?2.4f:1f)+.0001f && dimensions.Y<=nominal+.0001f;\n                    GD.Print($\"ENEMY_FIT_VERIFY {parts[1]} width={dimensions.X:F3} depth={dimensions.Z:F3} height={dimensions.Y:F3} ok={ok}\");\n                }\n            }\n            node.Free();if(!ok){GD.PushError(\"P0_ART clip, mesh or fit invalid \"+pair.Key);return false;}"
    ]
  ],
  "game/ExpeditionView.cs": [
    [
      "float size=def.IsBoss?1.15f:enemy.TypeId==\"guard\"?.82f:.55f;",
      "float size=P0Art.EnemyVisualSize(enemy.TypeId,def.IsBoss,def.MiniBoss);"
    ],
    [
      "                Box(root,new(0,size+.2f,0),new(1.15f,.07f,.18f),new Color(\"#30382f\"));",
      "                float artTop=model!=null?model.FittedHeight+.06f:size+.06f;\n                Box(root,new(0,artTop+.14f,0),new(1.15f,.07f,.18f),new Color(\"#30382f\"));"
    ],
    [
      "new(0,size+.25f,0),new(1.1f,.05f,.14f)",
      "new(0,artTop+.19f,0),new(1.1f,.05f,.14f)"
    ],
    [
      "new(0,size+.35f,0),new(1.15f,.07f,.18f)",
      "new(0,artTop+.29f,0),new(1.15f,.07f,.18f)"
    ],
    [
      "new(0,size+.4f,0),new(1.1f,.05f,.14f)",
      "new(0,artTop+.34f,0),new(1.1f,.05f,.14f)"
    ],
    [
      "            marker=P0Art.Effect(symbol) is Texture2D texture\n                ?FeedbackSprite(root,texture,new Vector3(offset,1.8f,0),.0045f)\n                :Box(root,new(offset,1.8f,0),new(.18f,.18f,.18f),color,true);",
      "            float top=enemies[id].HealthBar.Position.Y+.40f;\n            marker=P0Art.Effect(symbol) is Texture2D texture\n                ?FeedbackSprite(root,texture,new Vector3(offset,top,0),.0045f)\n                :Box(root,new(offset,top,0),new(.18f,.18f,.18f),color,true);"
    ]
  ]
}
def prepare_enemy(root):
    changes=prepare_combined(root)
    for rel,edits in EDITS.items():
        old,new=changes[rel]
        for before,after in edits:
            if new.count(before)!=1:raise ValueError("Unexpected context "+rel+": "+before)
            new=new.replace(before,after,1)
        changes[rel]=(old,new)
    return changes
def main():
    p=argparse.ArgumentParser();p.add_argument("--main-dir",type=Path,required=True);p.add_argument("--apply",action="store_true");a=p.parse_args()
    root=a.main_dir.resolve();changes=prepare_enemy(root)
    for rel,(old,new) in changes.items():
        print("".join(difflib.unified_diff(old.splitlines(True),new.splitlines(True),fromfile="a/"+rel,tofile="b/"+rel)),end="")
    if a.apply:
        if subprocess.check_output(["git","-C",str(root),"status","--porcelain","--untracked-files=no"],text=True).strip():raise ValueError("Refusing dirty checkout")
        for rel,(_,new) in changes.items():(root/rel).write_text(new)
        print("ENEMY_FIT_TRIAL_APPLIED files=3")
if __name__=="__main__":main()
