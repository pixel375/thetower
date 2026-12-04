"""P8.07c.2 isolated presentation patch; exact anchors against pinned main.
Never applies to the owner's checkout. Baseline game_smoke.py must run first.
"""
import argparse
import os
from pathlib import Path
import shutil
import subprocess
from review import catalog, checked, digest, require, regular
from game_smoke import MAIN

PATCHES=[["game/SettlementView.cs","    public long AdvanceIndustrialSecond()","    // Visual-only state, never changes the industrial tick or saved economy.\n    internal static string GeneratorAnimationState(bool solar,long renewableUsed,long? generated)\n        => (solar?renewableUsed>0:generated.GetValueOrDefault()>0)?\"Work\":\"Idle\";\n    public long AdvanceIndustrialSecond()"],["game/SettlementView.cs","                var stock=def.IsExtraction?Session.Inventory.Get(def.ResourceId):null;\n                visual.State(def.IsManufacturing","                if(def.IsGenerator)\n                {\n                    var tick=Session.LastPowerTick;\n                    var sample=tick?.Generators.FirstOrDefault(x=>x.FacilityId==b.Id);\n                    visual.State(GeneratorAnimationState(b.TypeId==ExtractionDefinition.SolarGeneratorId,\n                        tick?.Delivery.RenewableUsed??0,sample?.Generated));\n                    continue;\n                }\n                var stock=def.IsExtraction?Session.Inventory.Get(def.ResourceId):null;\n                visual.State(def.IsManufacturing"],["game/Main.cs","            if(plantOk)GD.Print(\"TOWER_POWER_MONITOR_OK\");","            if(plantOk)GD.Print(\"TOWER_POWER_MONITOR_OK\");\n            plantOk &= SettlementView.GeneratorAnimationState(true,20,null)==\"Work\" &&\n                SettlementView.GeneratorAnimationState(true,0,null)==\"Idle\" &&\n                SettlementView.GeneratorAnimationState(false,20,0)==\"Idle\" &&\n                SettlementView.GeneratorAnimationState(false,0,null)==\"Idle\" &&\n                SettlementView.GeneratorAnimationState(false,0,20)==\"Work\";\n            if(plantOk)GD.Print(\"P8_GENERATOR_STATE_OK\");"],["game/P0Art.cs","    private static bool VerifyStructureFitRoster()","    // Separate optional decorative models. Their authored origin and size\n    // are the contract; never rescale the route aperture or alter collision.\n    internal static bool AttachP8Environment(Node3D parent,string id,Vector3 origin,float yaw)\n    {\n        if(id!=\"entrance\" && id!=\"border\")return false;\n        string path=\"res://p8_environment/\"+id+\".glb\";\n        if(!ResourceLoader.Exists(path) || GD.Load<PackedScene>(path) is not PackedScene scene)return false;\n        var model=scene.Instantiate<Node3D>();\n        var lo=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);\n        var hi=new Vector3(float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity);\n        float halfWidth=id==\"entrance\"?1.15f:1.50f, height=id==\"entrance\"?2.50f:.55f;\n        bool ok=Bounds(model,Transform3D.Identity,ref lo,ref hi) && lo.IsFinite() && hi.IsFinite() &&\n            Math.Abs(lo.Y)<=.003f && hi.Y<=height+.003f &&\n            Math.Max(Math.Abs(lo.X),Math.Abs(hi.X))<=halfWidth+.003f &&\n            Math.Max(Math.Abs(lo.Z),Math.Abs(hi.Z))<=.553f &&\n            !Walk(model).Any(n=>n is CollisionObject3D || n is Camera3D || n is Light3D || n is AnimationPlayer);\n        if(id==\"entrance\")\n        {\n            var anchor=Walk(model).OfType<Node3D>().FirstOrDefault(n=>n.Name.ToString()==\"route_anchor\");\n            ok &= anchor!=null && ModelTransform(anchor,model).Origin.Length()<=.002f;\n        }\n        if(!ok){model.Free();GD.PushWarning(\"P8_ENV invalid decorative model \"+id);return false;}\n        var pivot=new Node3D {Position=origin,Rotation=new Vector3(0,yaw,0)};\n        pivot.AddChild(model);parent.AddChild(pivot);\n        return true;\n    }\n    private static bool VerifyStructureFitRoster()"],["game/ExpeditionView.cs","        for(int postSide=-1;postSide<=1;postSide+=2)\n        {\n            Box(gate,new Vector3(postSide*.76f,.78f,0),new Vector3(.24f,1.56f,.30f),new Color(\"#80664b\"));\n            Box(gate,new Vector3(postSide*.76f,.14f,0),new Vector3(.38f,.28f,.44f),new Color(\"#68706a\"));\n        }\n        Box(gate,new Vector3(0,1.62f,0),new Vector3(1.84f,.24f,.38f),new Color(\"#a68156\"));","        // Gate follows existing route orientation; imported Blender +Y is Godot -Z.\n        bool entranceArt=P0Art.AttachP8Environment(gate,\"entrance\",Vector3.Zero,Mathf.Pi);\n        if(!entranceArt)\n        {\n            for(int postSide=-1;postSide<=1;postSide+=2)\n            {\n                Box(gate,new Vector3(postSide*.76f,.78f,0),new Vector3(.24f,1.56f,.30f),new Color(\"#80664b\"));\n                Box(gate,new Vector3(postSide*.76f,.14f,0),new Vector3(.38f,.28f,.44f),new Color(\"#68706a\"));\n            }\n            Box(gate,new Vector3(0,1.62f,0),new Vector3(1.84f,.24f,.38f),new Color(\"#a68156\"));\n        }\n        // Margins of the existing 27x19 ground only; playable bounds 0..24 x 0..16.\n        // Border half depth <=.553, centers .85 outside, leaves >=.297 clearance.\n        int borders=0;\n        foreach(float edge in new[]{-.85f,16.85f})\n            foreach(float x in new[]{3f,9f,15f,21f})\n                if(P0Art.AttachP8Environment(terrain,\"border\",new Vector3(x,0,edge),0))borders++;\n        if(entranceArt && borders==8)GD.Print(\"P8_ENV_TRIAL_OK gate=1 borders=8\");\n        else if(System.Environment.GetEnvironmentVariable(\"TOWER_P8_ISOLATED_TRIAL\")==\"1\")\n            GD.Print($\"P8_ENV_TRIAL_FAILED gate={entranceArt} borders={borders}\");"]]
ENV_GEN="c007441952091f564e74580d924b20dd14f8c11ab22f36ea31a800f0e2345979"
HASHES={"entrance":"4fa65f90d7e46d597a36642fa24a7c1721d9b608aa10d001fbf499a86d52d6c4",
        "border":"3c2d6d4f29321ae1f8b99d661ae74e5fe2f09620c8f2bc9462e5df869cc86c06"}

def main():
    p=argparse.ArgumentParser();p.add_argument("--cache",type=Path,required=True);p.add_argument("--checkout",type=Path,required=True);a=p.parse_args()
    root=a.cache.resolve();checkout=a.checkout.resolve()
    require(os.environ.get("GITHUB_ACTIONS")=="true" and checkout==Path(os.environ["GITHUB_WORKSPACE"]).resolve()/"trial-main","Isolated CI checkout required")
    require(subprocess.check_output(["git","-C",str(checkout),"rev-parse","HEAD"],text=True).strip()==MAIN,"Main revision mismatch")
    staged={}
    for rel,old,new in PATCHES:
        f=regular(checkout,checkout/rel)
        content=staged.get(rel,f.read_text())
        require(content.count(old)==1,"Unexpected patch context "+rel)
        staged[rel]=content.replace(old,new)
    gen,manifest=catalog(root,"p8-environment-catalog",ENV_GEN)
    source={}
    for id,sha in HASHES.items():
        e=next(x for x in manifest["models"] if x["file"]=="p8_"+id+".glb")
        _,model,stats=checked(root,gen,e)
        require(e["sha256"]==sha and not stats["animations"],"Environment identity "+id)
        source[id]=model
    out=checkout/"game"/"p8_environment"
    require(not out.exists() and not out.is_symlink(),"Unexpected environment directory")
    out.mkdir()
    for id,model in source.items():
        target=out/(id+".glb");shutil.copyfile(model,target)
        require(digest(out,target)==HASHES[id],"Environment copy integrity")
    for rel,content in staged.items():(checkout/rel).write_text(content)
    print("P8_PRESENTATION_PREPARED",MAIN,ENV_GEN,flush=True)
if __name__=="__main__":main()
