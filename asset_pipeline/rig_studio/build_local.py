"""Build a minimal local-only Mesh2Motion derivative from the exact staged source.
No system install, no lifecycle scripts, no edits to upstream snapshot or gameplay.
"""
import argparse
import fcntl
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import tempfile
from urllib.parse import urlsplit
from prepare_upstream import PIN, verify, require
from native_candidate import validate as validate_native_candidate

HERE=Path(__file__).resolve().parent
def digest(path):
    with path.open("rb") as f:return hashlib.file_digest(f,"sha256").hexdigest()
def canonical(data):return json.dumps(data,sort_keys=True,indent=2)+"\n"
def files(root):
    result={}
    for p in sorted(root.rglob("*")):
        require(not p.is_symlink(),"Unexpected output symlink "+str(p))
        if p.is_file():
            result[p.relative_to(root).as_posix()]={"bytes":p.stat().st_size,"sha256":digest(p)}
    return result
def audit_lock(src):
    lock=json.loads((src/"package-lock.json").read_text())
    require(lock.get("lockfileVersion")==3,"Lockfile format")
    packages=lock["packages"]
    scripts=[]
    for name,item in packages.items():
        if not name:continue
        url=urlsplit(item["resolved"])
        require(url.scheme=="https" and url.hostname=="registry.npmjs.org" and url.port is None and not url.username and not url.password and not url.query and not url.fragment,"Nonregistry dependency "+name)
        require(re.fullmatch(r"sha512-[A-Za-z0-9+/=]+",item.get("integrity","")) is not None,"Unpinned integrity "+name)
        require(not item.get("link"),"Unexpected linked package")
        if item.get("hasInstallScript"):scripts.append(name)
    print("RS_LOCK_POLICY_OK packages="+str(len(packages)-1),"disabled_lifecycle="+",".join(scripts),flush=True)
    return {"packages":len(packages)-1,"disabled_install_scripts":scripts,"sha256":digest(src/"package-lock.json")}
def exact(text,old,new):
    require(text.count(old)==1,"Upstream patch anchor changed: "+old)
    return text.replace(old,new)
def patch(src):
    cfg=src/"vite.config.js"
    s=cfg.read_text()
    s=exact(s,"host: true,","host: '127.0.0.1',")
    s=exact(s,"open: !is_code_sandbox","open: false")
    s=exact(s,"main: resolve(__dirname, 'src/index.html'),","main: resolve(__dirname, 'src/index.html'),\n          tower: resolve(__dirname, 'src/tower/workspace.html'),\n          template: resolve(__dirname, 'src/tower/template.html'),")
    cfg.write_text(s)
    for path in ("src/create.html","src/index.html"):
        p=src/path;s=p.read_text()
        if path.endswith("create.html"):
            s=exact(s,"Create - Mesh2Motion","The Tower Rig Studio - Create")
            s=exact(s,'href="https://mesh2motion.org"','href="/create.html"')
            s=exact(s,'alt="Mesh2Motion logo"','alt="Mesh2Motion (upstream foundation)"')
        else:
            s=exact(s,"Explore - Mesh2Motion","The Tower Rig Studio - Explore")
        s=exact(s,"</body>",'<nav style="position:fixed;right:12px;bottom:12px;z-index:1000;display:flex;gap:12px;padding:8px;background:#213b44;border-radius:4px"><a style="color:white" href="/tower/workspace.html">Advanced animation / gait</a><a style="color:white" href="/tower/template.html">Main Rig Studio</a></nav></body>')
        p.write_text(s)
    tower=src/"src"/"tower";tower.mkdir()
    for file in sorted((HERE/"workspace").iterdir()):
        require(file.is_file() and not file.is_symlink(),"Invalid workspace file")
        shutil.copyfile(file,tower/file.name)
    shutil.copyfile(HERE/"profiles"/"scout.json",tower/"scout.json")
    # Existing upstream logo retained deliberately; title and local entry identify derivative.
    # Full rebrand and external-link audit are later. Static localhost CSP blocks remote resources.
def verify_generation(dest,key):
    m=json.loads((dest/"manifest.json").read_text())
    require(m.get("generation")==key and files(dest/"dist")==m["files"],"Build generation integrity mismatch")
    require(digest(dest/"launch.py")==m["launcher_sha256"],"Launcher hash mismatch")
    require(files(dest/"review")==m["review_files"],"Review candidate integrity mismatch")
    return m
def main():
    p=argparse.ArgumentParser();p.add_argument("--cache",type=Path,required=True);p.add_argument("--revision",required=True);a=p.parse_args()
    cache=a.cache.resolve();source=cache/"rig-studio-upstream"/"generations"/PIN["commit"]
    verify(source)
    lock=audit_lock(source)
    node=shutil.which("node");npm=shutil.which("npm")
    require(node and npm,"RS_NODE_REQUIRED: Node.js 24 with npm must be available on runner PATH; no system install attempted")
    nv=subprocess.check_output([node,"--version"],text=True,timeout=15).strip()
    require(nv=="v"+PIN["node"],"RS_NODE_REQUIRED: expected exact upstream Node.js "+PIN["node"]+", found "+nv)
    # npm version query in a sanitized environment as well.
    path=os.pathsep.join(dict.fromkeys([str(Path(node).parent),str(Path(npm).parent),"/usr/bin","/bin"]))
    root=cache/"rig-studio-build";gens=root/"generations";gens.mkdir(parents=True,exist_ok=True)
    require(root.resolve()==root,"Unsafe build path")
    with (root/"build.lock").open("a") as lockfile:
        fcntl.flock(lockfile,fcntl.LOCK_EX)
        with tempfile.TemporaryDirectory(prefix=".build-",dir=root) as tmp:
            work=Path(tmp);home=work/"home";home.mkdir();tmpdir=work/"tmp";tmpdir.mkdir()
            # npm 11 rejects loading the same config path twice, even /dev/null.
            user_config=home/"user.npmrc";global_config=home/"global.npmrc"
            user_config.write_text("");global_config.write_text("")
            env={"PATH":path,"HOME":str(home),"TMPDIR":str(tmpdir),"LANG":"C.UTF-8","CI":"true",
                 "XDG_CACHE_HOME":str(home/"cache"),"XDG_CONFIG_HOME":str(home/"config"),
                 "NPM_CONFIG_USERCONFIG":str(user_config),"NPM_CONFIG_GLOBALCONFIG":str(global_config),
                 "NPM_CONFIG_CACHE":str(home/"npm-cache"),"NPM_CONFIG_REGISTRY":"https://registry.npmjs.org/",
                 "NPM_CONFIG_IGNORE_SCRIPTS":"true","NPM_CONFIG_AUDIT":"false","NPM_CONFIG_FUND":"false",
                 "NPM_CONFIG_UPDATE_NOTIFIER":"false"}
            npm_version=subprocess.check_output([npm,"--version"],env=env,text=True,timeout=20).strip()
            fingerprint={"schema":1,"upstream":PIN["commit"],"tree":PIN["tree"],"lock":lock,"node":nv,"npm":npm_version,
                         "scripts":{f:digest(HERE/f) for f in ("build_local.py","launch_local.py","prepare_upstream.py","mesh2motion_pin.json","native_candidate.py","native_probe.gd","start_latest.py")}}
            fingerprint["workspace"]=files(HERE/"workspace")
            fingerprint["profile"]=digest(HERE/"profiles"/"scout.json")
            key=hashlib.sha256(canonical(fingerprint).encode()).hexdigest()
            dest=gens/key
            if dest.exists():
                verify_generation(dest,key)
                print("RS_BUILD_CACHE_HIT",key,flush=True)
            else:
                require(shutil.disk_usage(root).free>8*1024**3,"Keep 8 GiB reserve for dependency installation")
                src=work/"src"
                shutil.copytree(source,src,ignore=shutil.ignore_patterns(".git"))
                patch(src)
                subprocess.run([npm,"ci","--ignore-scripts","--no-audit","--no-fund","--registry=https://registry.npmjs.org/"],cwd=src,env=env,check=True,timeout=360)
                require(digest(src/"package-lock.json")==lock["sha256"],"Lockfile modified")
                print("RS_NPM_CI_OK",nv,npm_version,flush=True)
                subprocess.run([node,"node_modules/vitest/vitest.mjs","run","--maxWorkers=2"],cwd=src,env=env,check=True,timeout=240)
                print("RS_UPSTREAM_UNIT_TESTS_OK",flush=True)
                scout=cache/"p11-studio-catalog"/"generations"/"537a9eb3fb3f58c9180480bc79749798b4bcc38610b0f4471de953efb45a5851"/"models"/"scout-r2.glb"
                require(scout.is_file(),"Missing validated local Scout fixture")
                subprocess.run([node,"src/tower/fixture.js",str(scout),"src/tower/scout.json"],cwd=src,env=env,check=True,timeout=30)
                candidate=work/"scout-gait-candidate.glb"
                pivot=work/"scout-pivot-candidate.glb"
                timing=work/"scout-timing-candidate.glb"
                motion=work/"scout-motion-candidate.glb"
                subprocess.run([node,"src/tower/gait_fixture.js",str(scout),"src/tower/scout.json",str(candidate),str(pivot),str(timing),str(motion)],cwd=src,env=env,check=True,timeout=60)
                native_receipt=validate_native_candidate(cache,scout,candidate,work,a.revision,pivot=pivot,timing=timing,motion=motion)
                subprocess.run([node,"node_modules/vite/bin/vite.js","build"],cwd=src,env=env,check=True,timeout=240)
                dist=src/"dist"
                require(all((dist/f).is_file() for f in ("create.html","index.html","retarget/index.html","composer/index.html","assets/manifest.json","tower/workspace.html","tower/template.html")),"Missing build pages")
                require("The Tower Rig Studio - Create" in (dist/"create.html").read_text(),"Brand patch absent")
                (dist/"tower"/"build-info.json").write_text(canonical({"generation":key,"revision":a.revision,"pages":["/tower/workspace.html","/tower/template.html"]}))
                for f in PIN["license_files"]:shutil.copyfile(src/f,dist/f)
                (dist/"TOWER-LOCAL-NOTICE.txt").write_text("The Tower Rig Studio — local Mesh2Motion baseline. Upstream "+PIN["commit"]+". See LICENSE-MIT.MD and LICENSE-CC0.MD. Third-party sample assets have individual licenses/attributions; do not redistribute this exploratory bundle as a product. Custom workspace includes experimental pose and gait editing; candidate export remains preview-only.\n")
                batch=work/"publication";batch.mkdir();os.rename(dist,batch/"dist")
                shutil.copyfile(HERE/"launch_local.py",batch/"launch.py")
                review=batch/"review";review.mkdir()
                for label,path,receipt in (("pivot",pivot,native_receipt["pivot_validation"]),("timing",timing,native_receipt["correction_validation"]["timing"]),("motion",motion,native_receipt["correction_validation"]["motion"])):
                    target=review/(label+".glb");shutil.copyfile(path,target)
                    require(digest(target)==receipt["sha256"] and target.stat().st_size==receipt["bytes"],"Review candidate copy mismatch "+label)
                manifest={"schema":1,"generation":key,"revision":a.revision,"fingerprint":fingerprint,"prototype_only":True,
                          "files":files(batch/"dist"),"launcher_sha256":digest(batch/"launch.py"),"native_candidate":native_receipt,"review_files":files(review),"review_source_sha256":digest(scout)}
                (batch/"manifest.json").write_text(canonical(manifest))
                # Test copied artifact HTTP serving on a kernel-selected loopback port.
                subprocess.run(["/usr/bin/python3",str(batch/"launch.py"),"--smoke"],env=env,check=True,timeout=60)
                verify_generation(batch,key)
                verify(source)
                os.rename(batch,dest)
            manifest=verify_generation(dest,key)
            fd,temp=tempfile.mkstemp(prefix=".current-",dir=root)
            with os.fdopen(fd,"w") as f:f.write(canonical({"schema":1,"generation":key,"manifest_sha256":digest(dest/"manifest.json")}))
            os.replace(temp,root/"current.json")
            fd,starter=tempfile.mkstemp(prefix=".start-",dir=root)
            with os.fdopen(fd,"wb") as f:f.write((HERE/"start_latest.py").read_bytes())
            os.replace(starter,root/"start.py")
            subprocess.run(["/usr/bin/python3",str(root/"start.py"),"--check"],env=env,check=True,timeout=20)
    print("RS_LOCAL_BUILD_READY",key,"files="+str(len(manifest["files"])),flush=True)
if __name__=="__main__":main()
