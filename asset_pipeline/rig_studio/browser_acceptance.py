"""Run a browser acceptance test on the exact published immutable generation.
No browser install, desktop profile access, sandbox disabling, or public uploads.
"""
import argparse
import hashlib
import importlib.util
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import threading
import time

HERE=Path(__file__).resolve().parent
GEN="9ea15346ffe1109d8efbb057c9d1c4a0afd1a8e7d8d39d9133834af6b4d58912"
SCOUT="537a9eb3fb3f58c9180480bc79749798b4bcc38610b0f4471de953efb45a5851"
def digest(p):
    with p.open("rb") as f:return hashlib.file_digest(f,"sha256").hexdigest()
def require(ok,m):
    if not ok:raise RuntimeError(m)
def main():
    p=argparse.ArgumentParser();p.add_argument("--cache",type=Path,required=True);a=p.parse_args()
    cache=a.cache.resolve()
    base=cache/"rig-studio-build"/"generations"/GEN
    meta=json.loads((base/"manifest.json").read_text())
    require(meta["generation"]==GEN and digest(base/"launch.py")==meta["launcher_sha256"],"Build integrity")
    # Only trusted known system executable names, not arbitrary user commands.
    browser=next((Path("/usr/bin")/n for n in ("chromium","chromium-browser","google-chrome-stable","google-chrome","brave-browser") if (Path("/usr/bin")/n).is_file() and os.access(Path("/usr/bin")/n,os.X_OK)),None)
    if browser is None:
        if Path("/usr/bin/flatpak").is_file():
            result=subprocess.run(["/usr/bin/flatpak","list","--app","--columns=application"],capture_output=True,text=True,timeout=15)
            known={"org.chromium.Chromium","com.google.Chrome","com.brave.Browser","org.mozilla.firefox"}
            print("RS_BROWSER_FLATPAK_INVENTORY",",".join(sorted(set(result.stdout.splitlines())&known)) or "none",flush=True)
        print("RS_BROWSER_NOT_AVAILABLE: no supported native Chromium executable; manual browser acceptance remains required.",flush=True)
        return
    scout_base=cache/"p11-studio-catalog"/"generations"/SCOUT
    source=scout_base/"models"/"scout-r2.glb"
    catalog=json.loads((scout_base/"manifest.json").read_text())
    row=next(m for m in catalog["models"] if m["id"]=="scout-r2")
    require(source.resolve()==source and source.stat().st_size==row["bytes"] and digest(source)==row["sha256"],"Scout fixture integrity")
    spec=importlib.util.spec_from_file_location("verified_launcher",base/"launch.py");launcher=importlib.util.module_from_spec(spec);spec.loader.exec_module(launcher)
    files=launcher.verified()
    node=shutil.which("node");require(node,"Node runtime missing")
    with tempfile.TemporaryDirectory(prefix=".browser-check-",dir=cache/"rig-studio-build") as temp:
        work=Path(temp);home=work/"home";home.mkdir();profile=work/"profile";profile.mkdir()
        env={"PATH":str(Path(node).parent)+":/usr/bin:/bin","HOME":str(home),"XDG_DATA_HOME":str(home/"data"),"XDG_CONFIG_HOME":str(home/"config"),"XDG_CACHE_HOME":str(home/"cache"),"LANG":"C.UTF-8","TMPDIR":str(work)}
        with launcher.server(files,0) as server:
            thread=threading.Thread(target=server.serve_forever,daemon=True);thread.start()
            try:
                with (work/"browser.log").open("w+") as log:
                    args=[str(browser),"--headless=new","--remote-debugging-address=127.0.0.1","--remote-debugging-port=0","--user-data-dir="+str(profile),"--window-size=1280,800","--no-first-run","--no-default-browser-check","--disable-background-networking","--disable-component-update","--disable-sync","--disable-default-apps","--disable-extensions","--no-proxy-server","--host-resolver-rules=MAP * ~NOTFOUND, EXCLUDE localhost","--use-angle=swiftshader","--enable-unsafe-swiftshader","about:blank"]
                    proc=subprocess.Popen(args,env=env,stdout=log,stderr=subprocess.STDOUT,start_new_session=True)
                    try:
                        deadline=time.monotonic()+25;port_file=profile/"DevToolsActivePort"
                        while not port_file.is_file() and proc.poll() is None and time.monotonic()<deadline:time.sleep(.2)
                        require(port_file.is_file(),"Browser did not start with sandbox enabled; inspect runner browser support")
                        port=int(port_file.read_text().splitlines()[0])
                        result=subprocess.run([node,str(HERE/"browser_acceptance.js"),str(port),f"http://127.0.0.1:{server.server_port}/",str(source)],env=env,text=True,capture_output=True,timeout=150)
                        print(result.stdout,flush=True);print(result.stderr,flush=True)
                        require(result.returncode==0 and "RS_BROWSER_ACCEPTANCE_OK" in result.stdout,"Browser acceptance failed")
                    finally:
                        # Only the dedicated process group created above, never user's browser.
                        import signal
                        try:os.killpg(proc.pid,signal.SIGTERM)
                        except ProcessLookupError:pass
                        try:proc.wait(timeout=8)
                        except subprocess.TimeoutExpired:
                            try:os.killpg(proc.pid,signal.SIGKILL)
                            except ProcessLookupError:pass
                            proc.wait(timeout=5)
                        log.seek(0);print("RS_BROWSER_LOG_TAIL",log.read()[-3000:],flush=True)
            finally:server.shutdown();thread.join()
if __name__=="__main__":main()
