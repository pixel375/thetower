"""Serve only the verified static Rig Studio build on loopback.
No model upload endpoint, local filesystem API, npm or remote server.
"""
import argparse
import hashlib
import http.client
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import json
import mimetypes
from pathlib import Path
import threading
from urllib.parse import unquote,urlsplit
import shutil

BASE=Path(__file__).resolve().parent
CSP="default-src 'self'; script-src 'self' 'wasm-unsafe-eval'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; font-src 'self' data:; media-src 'self' data: blob:; connect-src 'self' blob: data:; worker-src 'self' blob:; object-src 'none'; frame-src 'self' blob:; frame-ancestors 'none'; base-uri 'self'; form-action 'none'"
def digest(p):
    with p.open("rb") as f:return hashlib.file_digest(f,"sha256").hexdigest()
def verified():
    m=json.loads((BASE/"manifest.json").read_text())
    assert m["schema"]==1 and m["prototype_only"] is True
    assert digest(BASE/"launch.py")==m["launcher_sha256"]
    root=BASE/"dist";actual={}
    for p in sorted(root.rglob("*")):
        assert not p.is_symlink()
        if p.is_file():actual[p.relative_to(root).as_posix()]={"bytes":p.stat().st_size,"sha256":digest(p)}
    if actual!=m["files"]:raise RuntimeError("Rig Studio payload integrity check failed")
    return actual
def server(files,port):
    class Handler(BaseHTTPRequestHandler):
        def end_headers(self):
            self.send_header("Content-Security-Policy",CSP)
            self.send_header("X-Content-Type-Options","nosniff")
            self.send_header("Referrer-Policy","no-referrer")
            self.send_header("Cross-Origin-Resource-Policy","same-origin")
            super().end_headers()
        def do_GET(self):self.respond(True)
        def do_HEAD(self):self.respond(False)
        def respond(self,body):
            if self.headers.get("Host")!=f"127.0.0.1:{self.server.server_port}":
                self.send_error(403);return
            url=urlsplit(self.path)
            if url.scheme or url.netloc:
                self.send_error(400);return
            name=unquote(url.path).lstrip("/")
            if not name:name="tower/template.html"
            elif name.endswith("/"):name+="index.html"
            if name not in files:
                self.send_error(404);return
            path=BASE/"dist"/name
            if path.resolve()!=path or not path.is_file() or path.stat().st_size!=files[name]["bytes"]:
                self.send_error(404);return
            kind={".glb":"model/gltf-binary",".gltf":"model/gltf+json",".js":"text/javascript",".wasm":"application/wasm"}.get(path.suffix,mimetypes.guess_type(name)[0] or "application/octet-stream")
            self.send_response(200);self.send_header("Content-Type",kind);self.send_header("Content-Length",str(files[name]["bytes"]))
            self.send_header("Cache-Control","no-store");self.end_headers()
            if body:
                with path.open("rb") as f:shutil.copyfileobj(f,self.wfile)
    return ThreadingHTTPServer(("127.0.0.1",port),Handler)
def smoke(files):
    with server(files,0) as srv:
        thread=threading.Thread(target=srv.serve_forever,daemon=True);thread.start()
        try:
            c=http.client.HTTPConnection("127.0.0.1",srv.server_port,timeout=10)
            for path in ("/","/assets/manifest.json","/retarget/","/composer/","/LICENSE-MIT.MD","/tower/workspace.html","/tower/template.html","/tower/build-info.json"):
                c.request("GET",path);r=c.getresponse();content=r.read()
                assert r.status==200 and content and r.getheader("Content-Security-Policy")==CSP,(path,r.status)
                if path=="/":assert b"Open GLB (rigged or unrigged)" in content
                if path=="/tower/workspace.html":assert b"Custom workspace" in content
                if path=="/tower/template.html":assert b"Open GLB (rigged or unrigged)" in content and b"clip-preview" in content
                if path=="/tower/build-info.json":assert json.loads(content)["generation"]==json.loads((BASE/"manifest.json").read_text())["generation"]
            for path in ("/../manifest.json","/%2e%2e/manifest.json","/not-present"):
                c.request("GET",path);r=c.getresponse();r.read();assert r.status==404
            c.request("GET","/",headers={"Host":"untrusted.example"});r=c.getresponse();r.read();assert r.status==403
            c.request("POST","/");r=c.getresponse();r.read();assert r.status==501
            c.close()
        finally:srv.shutdown();thread.join()
    print("RS_LOOPBACK_HTTP_SMOKE_OK",flush=True)
def main():
    p=argparse.ArgumentParser();p.add_argument("--port",type=int,default=8765);p.add_argument("--smoke",action="store_true");a=p.parse_args()
    files=verified()
    if a.smoke:smoke(files);return
    if not 1024<=a.port<=65535:raise ValueError("Choose a nonprivileged port")
    try:
        srv=server(files,a.port)
    except OSError as e:
        raise SystemExit(f"Cannot bind 127.0.0.1:{a.port}: {e}. Stop the existing Rig Studio server with Ctrl+C or use --port 8766.") from e
    with srv:
        meta=json.loads((BASE/"manifest.json").read_text())
        print("Running generation:",meta["generation"],"revision:",meta["revision"],flush=True)
        print(f"Home: http://127.0.0.1:{srv.server_port}/",flush=True)
        print(f"Advanced animation / gait: http://127.0.0.1:{srv.server_port}/tower/workspace.html",flush=True)
        print(f"Build identity: http://127.0.0.1:{srv.server_port}/tower/build-info.json",flush=True)
        print("Ctrl+C stops Rig Studio. Restart using start.py after a new build.",flush=True)
        try:srv.serve_forever()
        except KeyboardInterrupt:pass
if __name__=="__main__":main()
