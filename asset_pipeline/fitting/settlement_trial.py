"""Opt-in, exact-context presentation-only settlement fitting trial.

Run against a disposable main checkout. Refuse drift, do not modify core or assets.
"""
import argparse, difflib, subprocess
from pathlib import Path

EDITS={
 "game/P0Art.cs":[
 ('var visual=new P0Visual(pivot,Walk(model).OfType<AnimationPlayer>().ToArray(),aim,group=="enemy");',
  'var visual=new P0Visual(pivot,Walk(model).OfType<AnimationPlayer>().ToArray(),aim,group=="enemy",size.Y*scale.Y);\n            if(group=="settlement") GD.Print($"SETTLEMENT_FIT {id} width={size.X*scale.X:F3} depth={size.Z*scale.Z:F3} height={size.Y*scale.Y:F3}");'),
 ('public Node3D Pivot {get;}','public Node3D Pivot {get;}\n    public float FittedHeight {get;}'),
 ('Node3D? aimNode=null,bool rotateWhole=false)','Node3D? aimNode=null,bool rotateWhole=false,float fittedHeight=0)'),
 ('Pivot=pivot;this.players=players;aim=rotateWhole?pivot:aimNode;','Pivot=pivot;FittedHeight=fittedHeight;this.players=players;aim=rotateWhole?pivot:aimNode;')],
 "game/SettlementView.cs":[
 ('if(P0Art.Attach(root,"settlement",building.TypeId,Vector3.Zero,.94f,1.4f,','if(P0Art.Attach(root,"settlement",building.TypeId,Vector3.Zero,.98f,1.75f,'),
 ('buildingStars.Add(building.Id,TierStars.Create(root,1.65f,building.PurchasedNodes));','float starHeight=buildingArt.TryGetValue(building.Id,out var fitted)?fitted.FittedHeight+.25f:1.65f;\n        buildingStars.Add(building.Id,TierStars.Create(root,starHeight,building.PurchasedNodes));'),
 ('P0Art.Attach(this,"settlement","hq",new Vector3(8,0,8),1.96f,2.2f)','P0Art.Attach(this,"settlement","hq",new Vector3(8,0,8),1.98f,2.8f)'),
 ('P0Art.Attach(this,"settlement",research?"tower-research":"commanders",p,1.96f,2.2f)','P0Art.Attach(this,"settlement",research?"tower-research":"commanders",p,1.98f,2.8f)')],
 "game/ExpeditionView.cs":[
 ('P0Art.Attach(terrain,"settlement","hq",end,2.3f,2.1f)','P0Art.Attach(terrain,"settlement","hq",end,2.3f,2.8f)')]
}
def prepare(root):
    changes={}
    for rel,edits in EDITS.items():
        p=root/rel
        if p.resolve()!=p or not p.is_file():raise ValueError("Unsafe file "+rel)
        old=p.read_text();new=old
        for before,after in edits:
            if new.count(before)!=1:raise ValueError("Unexpected context "+rel+": "+before)
            new=new.replace(before,after,1)
        changes[rel]=(old,new)
    return changes
def main():
    p=argparse.ArgumentParser();p.add_argument("--main-dir",type=Path,required=True);p.add_argument("--apply",action="store_true");a=p.parse_args()
    root=a.main_dir.resolve();changes=prepare(root)
    for rel,(old,new) in changes.items():
        print("".join(difflib.unified_diff(old.splitlines(True),new.splitlines(True),fromfile="a/"+rel,tofile="b/"+rel)),end="")
    if a.apply:
        if subprocess.check_output(["git","-C",str(root),"status","--porcelain","--untracked-files=no"],text=True).strip():
            raise ValueError("Refusing to modify dirty checkout")
        for rel,(_,new) in changes.items():(root/rel).write_text(new)
        print("SETTLEMENT_FIT_TRIAL_APPLIED files=3")
if __name__=="__main__":main()
