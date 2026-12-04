"""P9.01 isolated UI style trial on exact gameplay snapshot; no main edits."""
import os
import subprocess
from pathlib import Path
import argparse
import shutil

MAIN="093691080223219dc5d9552853aa60c5da18d565"
PATCHES=[["game/Main.cs","        MouseFilter = MouseFilterEnum.Ignore;\n        var session = new SettlementSession();","        Theme=GameHudTheme.Create();\n        if(smoke)\n        {\n            if(!GameHudTheme.Verify(Theme)){GD.PushError(\"P9 HUD theme contract failed\");GetTree().Quit(1);return;}\n            GD.Print(\"P9_HUD_THEME_OK\");\n        }\n        MouseFilter = MouseFilterEnum.Ignore;\n        var session = new SettlementSession();"],["game/Main.cs","            var style = new StyleBoxFlat\n            {\n                BgColor = new Color(\"#223035e6\"), BorderColor = new Color(\"#49616b\"),\n                ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 10, ContentMarginBottom = 10\n            };\n            style.SetBorderWidthAll(1);\n            style.SetCornerRadiusAll(8);\n            panel.AddThemeStyleboxOverride(\"panel\", style);\n","            panel.AddThemeStyleboxOverride(\"panel\",GameHudTheme.Surface());\n"],["game/ExpeditionView.cs","        var style = new StyleBoxFlat\n        {\n            BgColor = new Color(\"#223035ee\"), BorderColor = new Color(\"#49616b\"),\n            ContentMarginLeft=12, ContentMarginRight=12, ContentMarginTop=10, ContentMarginBottom=10\n        };\n        style.SetBorderWidthAll(1);\n        style.SetCornerRadiusAll(8);\n        panel.AddThemeStyleboxOverride(\"panel\",style);\n","        panel.AddThemeStyleboxOverride(\"panel\",GameHudTheme.Surface());\n"],["game/ExpeditionView.cs","        var style=new StyleBoxFlat {BgColor=new Color(\"#1d292e\"),BorderColor=new Color(\"#6a8588\"),\n            ContentMarginLeft=32,ContentMarginRight=32,ContentMarginTop=26,ContentMarginBottom=26};\n        style.SetBorderWidthAll(2);\n        style.SetCornerRadiusAll(12);\n        panel.AddThemeStyleboxOverride(\"panel\",style);\n","        var style=GameHudTheme.Surface(true);\n        style.ContentMarginLeft=32;style.ContentMarginRight=32;\n        style.ContentMarginTop=26;style.ContentMarginBottom=26;\n        style.SetCornerRadiusAll(12);\n        panel.AddThemeStyleboxOverride(\"panel\",style);\n"]]
def require(ok,msg):
    if not ok:raise ValueError(msg)
def main():
    p=argparse.ArgumentParser();p.add_argument("--checkout",type=Path,required=True);a=p.parse_args()
    root=a.checkout.resolve()
    require(os.environ.get("GITHUB_ACTIONS")=="true" and root==Path(os.environ["GITHUB_WORKSPACE"]).resolve()/"ui-main","Isolated CI checkout required")
    require(subprocess.check_output(["git","-C",str(root),"rev-parse","HEAD"],text=True).strip()==MAIN,"Main pin mismatch")
    require(not subprocess.check_output(["git","-C",str(root),"status","--porcelain","--untracked-files=no"],text=True).strip(),"Tracked changes")
    staged={}
    for rel,old,new in PATCHES:
        path=root/rel
        require(path.resolve()==path and path.is_file(),"Unsafe path")
        s=staged.get(rel,path.read_text())
        require(s.count(old)==1,"Patch mismatch "+rel)
        staged[rel]=s.replace(old,new)
    target=root/"game/GameHudTheme.cs"
    require(not target.exists(),"Unexpected existing UI theme")
    for rel,s in staged.items():(root/rel).write_text(s)
    shutil.copyfile(Path(__file__).resolve().parent/"GameHudTheme.cs",target)
    print("P9_STYLE_TRIAL_PREPARED",MAIN)
if __name__=="__main__":main()
