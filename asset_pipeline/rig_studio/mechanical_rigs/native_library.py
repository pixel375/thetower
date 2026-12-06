"""Native Godot audit for generated mechanical proxy animations, no game install."""
import json
import os
from pathlib import Path
import shutil
import subprocess

HERE=Path(__file__).resolve().parent

def godot_version():
    godot=Path(os.environ["GODOT_STUDIO_BIN"]).resolve()
    version=subprocess.check_output([str(godot),"--version"],text=True,timeout=15).strip()
    if not version.startswith("4.7.2.stable"):raise RuntimeError("Unexpected Godot version "+version)
    return godot,version

def validate(godot,out,families,work):
    project=work/"native-library";project.mkdir()
    (project/"project.godot").write_text('config_version=5\n[application]\nconfig/name="Mechanical animation library QA"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n')
    shutil.copyfile(HERE/"native_library_probe.gd",project/"probe.gd")
    home=project/"home";home.mkdir()
    env={"PATH":"/usr/bin:/bin","HOME":str(home),"XDG_DATA_HOME":str(home/"data"),"XDG_CONFIG_HOME":str(home/"config"),"XDG_CACHE_HOME":str(home/"cache"),"LANG":"C.UTF-8"}
    reports={}
    for family in families:
        name=family["id"]
        result=subprocess.run([str(godot),"--headless","--path",str(project),"--quit-after","600","--script","res://probe.gd"],env={**env,"RS_LIBRARY_GLB":str(out/(name+".glb")),"RS_LIBRARY_FAMILY":json.dumps(family)},capture_output=True,text=True,timeout=60)
        print(result.stdout,flush=True);print(result.stderr,flush=True)
        lines=[line.removeprefix("RS_LIBRARY_NATIVE_OK ") for line in result.stdout.splitlines() if line.startswith("RS_LIBRARY_NATIVE_OK ")]
        if result.returncode!=0 or len(lines)!=1 or "SCRIPT ERROR" in result.stderr or "RS_LIBRARY_NATIVE_FAIL" in result.stderr:
            raise RuntimeError("Native animation validation failed "+name)
        report=json.loads(lines[0])
        if report["family"]!=name or report["bones"]!=len(family["joints"]) or set(report["clips"])!=set(family["required_clips"]):
            raise RuntimeError("Native report mismatch "+name)
        reports[name]=report
    print("RS_NATIVE_ANIMATION_LIBRARY_OK families="+str(len(reports))+" clips="+str(sum(len(r["clips"]) for r in reports.values())),flush=True)
    return reports
