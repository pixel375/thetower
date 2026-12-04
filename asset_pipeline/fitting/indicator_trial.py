"""P7 combined fit plus muzzle-socket alignment and live generator coverage."""
import argparse, difflib, subprocess
from pathlib import Path
from structure_trial import prepare_structure
EDITS={
  "game/P0Art.cs": [
    [
      "\"oil-pump\"=>1.20f,\"liquid-storage-tank\"=>1.05f,",
      "\"oil-pump\"=>1.20f,\"liquid-storage-tank\"=>1.05f,\n            \"basic-generator\" or \"oil-power-plant\"=>1.30f,\"solar-panel-station\"=>.80f,"
    ],
    [
      "string[] expansion={\"coal-mine\",\"oil-pump\",\"liquid-storage-tank\",\"stone-processing-plant\",\"smelter\",\"oil-refinery\",\"manufacturing-plant\"};",
      "string[] expansion={\"coal-mine\",\"oil-pump\",\"liquid-storage-tank\",\"stone-processing-plant\",\"smelter\",\"oil-refinery\",\"manufacturing-plant\",\"basic-generator\",\"oil-power-plant\",\"solar-panel-station\"};"
    ],
    [
      "var visual=new P0Visual(pivot,Walk(model).OfType<AnimationPlayer>().ToArray(),aim,group==\"enemy\",size.Y*scale.Y);",
      "var muzzle=aim==null?null:Walk(aim).OfType<Node3D>().FirstOrDefault(n=>n.Name.ToString()==\"muzzle_01\");\n            var visual=new P0Visual(pivot,Walk(model).OfType<AnimationPlayer>().ToArray(),aim,group==\"enemy\",size.Y*scale.Y,muzzle);"
    ],
    [
      "private readonly Node3D? aim;",
      "private readonly Node3D? aim;\n    private readonly Node3D? muzzle;\n    public Vector3? MuzzleWorldPosition=>muzzle!=null && GodotObject.IsInstanceValid(muzzle) && muzzle.IsInsideTree() && muzzle.GlobalPosition.IsFinite()?muzzle.GlobalPosition:null;"
    ],
    [
      "bool rotateWhole=false,float fittedHeight=0)",
      "bool rotateWhole=false,float fittedHeight=0,Node3D? muzzleNode=null)"
    ],
    [
      "Pivot=pivot;FittedHeight=fittedHeight;this.players=players;aim=rotateWhole?pivot:aimNode;",
      "Pivot=pivot;FittedHeight=fittedHeight;this.players=players;aim=rotateWhole?pivot:aimNode;muzzle=muzzleNode;"
    ],
    [
      "                    GD.Print($\"TOWER_FIT_VERIFY {parts[1]} sweep={fit.Sweep:F3} height={size.Y*fit.Scale.Y:F3} ok={ok}\");",
      "                    var socketAim=Walk(node).OfType<Node3D>().FirstOrDefault(n=>n.Name.ToString()==\"aim_pivot\");\n                    var socket=socketAim==null?null:Walk(socketAim).OfType<Node3D>().FirstOrDefault(n=>n.Name.ToString()==\"muzzle_01\");\n                    bool socketOk=socket!=null && socketAim!=null && socketAim.IsAncestorOf(socket) && ModelTransform(socket,node).Origin.IsFinite();\n                    ok &= socketOk;\n                    GD.Print($\"MUZZLE_SOCKET_VERIFY {parts[1]} ok={socketOk}\");\n                    GD.Print($\"TOWER_FIT_VERIFY {parts[1]} sweep={fit.Sweep:F3} height={size.Y*fit.Scale.Y:F3} ok={ok}\");"
    ]
  ],
  "game/ExpeditionView.cs": [
    [
      "            if(tower!=null && towerArt.TryGetValue(tower.Id,out var art)) art.Attack(delta);",
      "            if(tower!=null && towerArt.TryGetValue(tower.Id,out var art))\n            {\n                // Simulation shot coordinates remain untouched. Aim from the\n                // original gameplay origin, then use the authored visual socket.\n                art.Attack(delta);\n                if(art.MuzzleWorldPosition is Vector3 muzzle)\n                {\n                    // Tracers are children of terrain, so use its local space.\n                    var origin=terrain.ToLocal(muzzle);\n                    if((b-origin).LengthSquared()>=.0001f){a=origin;delta=b-a;}\n                }\n            }"
    ]
  ]
}
def prepare_indicators(root):
    changes=prepare_structure(root)
    for rel,edits in EDITS.items():
        old,new=changes[rel]
        for before,after in edits:
            if new.count(before)!=1:raise ValueError("Unexpected context "+rel+": "+before)
            new=new.replace(before,after,1)
        changes[rel]=(old,new)
    return changes
def main():
    p=argparse.ArgumentParser();p.add_argument("--main-dir",type=Path,required=True);p.add_argument("--apply",action="store_true");a=p.parse_args()
    root=a.main_dir.resolve();changes=prepare_indicators(root)
    for rel,(old,new) in changes.items():
        print("".join(difflib.unified_diff(old.splitlines(True),new.splitlines(True),fromfile="a/"+rel,tofile="b/"+rel)),end="")
    if a.apply:
        if subprocess.check_output(["git","-C",str(root),"status","--porcelain","--untracked-files=no"],text=True).strip():raise ValueError("Refusing dirty checkout")
        for rel,(_,new) in changes.items():(root/rel).write_text(new)
        print("INDICATOR_FIT_TRIAL_APPLIED files=3")
if __name__=="__main__":main()
