"""P10.04a isolated terrain trial, layered on the verified P9 combined review."""
import argparse
import os
from pathlib import Path
import shutil
import subprocess
import sys

HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"p9_ui"))
import combined

PATCHES=[["game/ExpeditionView.cs","        // Temporarily omit overlapping decorative ground/path GLBs.\n        Box(terrain, new(12,-.18f,8), new(27,.3f,19), new Color(\"#78965a\"));","        // Continuous authored-color surface; original ground footprint and top.\n        terrain.AddChild(ExpeditionTerrain.Ground());"],["game/ExpeditionView.cs","    private void DrawContinuousRoute()\n    {\n        var points=Run.Plan.Route.Points;\n        var rectangles=new List<Rect2>();\n        const float half=.675f;\n        for(int i=1;i<points.Count;i++)\n        {\n            var a=ToWorld(points[i-1]);var b=ToWorld(points[i]);\n            rectangles.Add(new Rect2(new Vector2(Math.Min(a.X,b.X)-half,Math.Min(a.Z,b.Z)-half),\n                new Vector2(Math.Abs(a.X-b.X)+2*half,Math.Abs(a.Z-b.Z)+2*half)));\n            RenderedSegments++;\n        }\n        // Disjoint cells covering the original route rectangles, with no\n        // overlapping coplanar tops at bends.\n        var xs=rectangles.SelectMany(r=>new[]{r.Position.X,r.End.X}).Distinct().OrderBy(x=>x).ToArray();\n        var zs=rectangles.SelectMany(r=>new[]{r.Position.Y,r.End.Y}).Distinct().OrderBy(z=>z).ToArray();\n        for(int x=1;x<xs.Length;x++)for(int z=1;z<zs.Length;z++)\n        {\n            float w=xs[x]-xs[x-1],d=zs[z]-zs[z-1];\n            if(w<=.0001f || d<=.0001f)continue;\n            var center=new Vector2((xs[x]+xs[x-1])*.5f,(zs[z]+zs[z-1])*.5f);\n            if(rectangles.Any(r=>r.HasPoint(center)))\n                Box(terrain,new Vector3(center.X,.01f,center.Y),new Vector3(w,.1f,d),new Color(\"#baa47e\"));\n        }\n    }\n","    private void DrawContinuousRoute()\n    {\n        var points=Run.Plan.Route.Points;\n        var rectangles=new List<Rect2>();\n        const float half=.675f;\n        for(int i=1;i<points.Count;i++)\n        {\n            var a=ToWorld(points[i-1]);var b=ToWorld(points[i]);\n            rectangles.Add(new Rect2(new Vector2(Math.Min(a.X,b.X)-half,Math.Min(a.Z,b.Z)-half),\n                new Vector2(Math.Abs(a.X-b.X)+2*half,Math.Abs(a.Z-b.Z)+2*half)));\n            RenderedSegments++;\n        }\n        var route=ExpeditionTerrain.Route(rectangles,out var audit);\n        terrain.AddChild(route);\n        if(!audit.Valid)throw new InvalidOperationException(\"P10 route surface audit failed\");\n        if(!WorldLightingAuditDone)\n        {\n            GD.Print($\"P10_TERRAIN_ROUTE_OK segments={RenderedSegments} area={audit.Area:F3} top_triangles={audit.TopTriangles} side_triangles={audit.SideTriangles}\");\n            WorldLightingAuditDone=true;\n        }\n    }\n    private bool WorldLightingAuditDone=false;\n"],["game/SettlementView.cs","            if(!owned)color=color.Lerp(lockTint,.46f);","            color=ExpeditionTerrain.SettlementTint(color,x,z);\n            if(!owned)color=color.Lerp(lockTint,.46f);"]]

def main():
    p=argparse.ArgumentParser()
    p.add_argument("--cache",type=Path,required=True)
    p.add_argument("--checkout",type=Path,required=True)
    a=p.parse_args()
    checkout=a.checkout.resolve()
    require=combined.art.require
    require(os.environ.get("GITHUB_ACTIONS")=="true" and checkout==Path(os.environ["GITHUB_WORKSPACE"]).resolve()/"ui-main","Isolated checkout required")
    # Existing P9 preparation verifies pinned art, source and UI contracts.
    subprocess.run([sys.executable,str(HERE.parent/"p9_ui"/"combined.py"),"--cache",str(a.cache),"--checkout",str(checkout)],check=True)
    staged={}
    for rel,old,new in PATCHES:
        f=combined.art.regular(checkout,checkout/rel)
        text=staged.get(rel,f.read_text())
        require(text.count(old)==1,"P10 terrain anchor "+rel)
        staged[rel]=text.replace(old,new)
    # Run synthetic tests from the ordinary native smoke path, not gameplay.
    rel="game/Main.cs"
    f=combined.art.regular(checkout,checkout/rel)
    text=f.read_text()
    anchor='            var cursorView=new ExpeditionView();'
    require(text.count(anchor)==1,"P10 synthetic smoke anchor")
    staged[rel]=text.replace(anchor,'''            if(!ExpeditionTerrain.VerifySynthetic())
            {
                GD.PushError("P10 terrain synthetic union audit failed");GetTree().Quit(1);return;
            }
            GD.Print("P10_TERRAIN_SYNTHETIC_OK cases=3");
'''+anchor)
    target=checkout/"game"/"ExpeditionTerrain.cs"
    require(not target.exists() and not target.is_symlink(),"Unexpected terrain helper")
    for rel,text in staged.items():(checkout/rel).write_text(text)
    shutil.copyfile(HERE/"ExpeditionTerrain.cs",target)
    print("P10_TERRAIN_PREPARED",combined.MAIN,flush=True)

if __name__=="__main__":main()
