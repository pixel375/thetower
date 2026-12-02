"""Publish a verified local-only Blender catalog for Asset Studio, never gameplay.

Immutable generation directories; atomic current.json switch; no deletion of old
generations or personal models. Run only from a trusted asset branch checkout.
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

from build import validate

HERE = Path(__file__).resolve().parent
MAX_CATALOG = 2 * 1024**3
MAX_BATCH = 512 * 1024**2
MIN_FREE = 5 * 1024**3

def digest(path):
    with path.open("rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()

def size_tree(path):
    return sum(p.stat().st_size for p in path.rglob("*") if p.is_file() and not p.is_symlink())

def atomic_json(path, value):
    fd, name = tempfile.mkstemp(prefix=".manifest-", dir=path.parent)
    try:
        with os.fdopen(fd, "w") as stream:
            json.dump(value, stream, indent=2, sort_keys=True)
            stream.write("\n")
            stream.flush()
            os.fsync(stream.fileno())
        os.replace(name, path)
    finally:
        if os.path.exists(name):
            os.unlink(name)

def verify_generation(path, key):
    manifest = json.loads((path / "manifest.json").read_text())
    if manifest["schema"] != 1 or manifest["generation"] != key:
        raise ValueError("Generation identity mismatch")
    expected = {f"concept_{family}_{style}_{tech}.glb"
                for family in ("tower", "extraction") for style in "ABCD"
                for tech in ("primitive", "industrial")}
    if {entry["file"] for entry in manifest["models"]} != expected or len(manifest["models"]) != len(expected):
        raise ValueError("Incomplete generated catalog")
    for entry in manifest["models"]:
        file = path / "models" / entry["file"]
        source = path / "blender-source" / file.with_suffix(".blend").name
        if file.is_symlink() or source.is_symlink():
            raise ValueError("Unexpected symlink")
        if file.stat().st_size != entry["bytes"] or digest(file) != entry["sha256"]:
            raise ValueError("GLB integrity mismatch")
        if digest(source) != entry["source_sha256"]:
            raise ValueError("Source integrity mismatch")
        validate(file)
    return manifest

def main():
    p = argparse.ArgumentParser()
    p.add_argument("--root", type=Path, default=Path.home() / "tower-build-cache/catalog")
    p.add_argument("--blender", default=os.environ.get("BLENDER_BIN"))
    p.add_argument("--godot", default=os.environ.get("GODOT_STUDIO_BIN"))
    p.add_argument("--revision", required=True)
    args = p.parse_args()
    if not args.blender or not args.godot or not re.fullmatch(r"[0-9a-f]{40}", args.revision):
        p.error("Explicit Blender, Godot and full commit SHA required")
    blender_version = subprocess.check_output([args.blender, "--version"], text=True, timeout=20).splitlines()[0]
    godot_version = subprocess.check_output([args.godot, "--version"], text=True, timeout=20).strip()
    if blender_version != "Blender 4.5.1 LTS" or not godot_version.startswith("4.7.2.stable"):
        raise RuntimeError("Unexpected workstation tool versions")
    inputs = {file.name: digest(file) for file in sorted(HERE.glob("*.py"))}
    inputs["catalog_probe.gd"] = digest(HERE / "catalog_probe.gd")
    fingerprint = {"schema": 1, "inputs": inputs, "blender": blender_version,
                   "godot": godot_version, "selection": "all"}
    key = hashlib.sha256(json.dumps(fingerprint, sort_keys=True).encode()).hexdigest()
    root = args.root.resolve()
    root.mkdir(parents=True, exist_ok=True)
    generations = root / "generations"
    generations.mkdir(exist_ok=True)
    with (root / "catalog.lock").open("a") as lock:
        fcntl.flock(lock, fcntl.LOCK_EX)
        target = generations / key
        if target.exists():
            manifest = verify_generation(target, key)
            print("CATALOG_CACHE_HIT", key)
        else:
            if shutil.disk_usage(root).free < MIN_FREE + MAX_BATCH:
                raise RuntimeError("Insufficient free space; existing catalog preserved")
            if size_tree(generations) > MAX_CATALOG - MAX_BATCH:
                raise RuntimeError("Catalog budget reached; inspect old generations manually")
            with tempfile.TemporaryDirectory(prefix=".stage-", dir=root) as tmp:
                stage = Path(tmp)
                batch = stage / "generation"
                batch.mkdir()
                subprocess.run([os.sys.executable, str(HERE / "build.py"),
                                "--blender", args.blender, "--output", str(batch / "models")],
                               check=True, timeout=1200)
                models = []
                for file in sorted((batch / "models").glob("*.glb")):
                    source = batch / "blender-source" / file.with_suffix(".blend").name
                    stats = validate(file)
                    models.append({"file": file.name, "bytes": file.stat().st_size,
                                   "sha256": digest(file), "source_sha256": digest(source), **stats})
                if size_tree(batch) > MAX_BATCH:
                    raise RuntimeError("Generation exceeds 512 MiB batch budget")
                manifest = {"schema": 1, "generation": key, "built_revision": args.revision,
                            "fingerprint": fingerprint, "models": models}
                atomic_json(batch / "manifest.json", manifest)
                verify_generation(batch, key)
                # Import every candidate in a disposable project before publishing.
                probe = stage / "probe"
                probe.mkdir()
                (probe / "project.godot").write_text('config_version=5\n[application]\nconfig/name="Tower catalog probe"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n')
                shutil.copyfile(HERE / "catalog_probe.gd", probe / "probe.gd")
                env = dict(os.environ, XDG_DATA_HOME=str(stage / "data"),
                           XDG_CONFIG_HOME=str(stage / "config"), XDG_CACHE_HOME=str(stage / "cache"),
                           TOWER_PROBE_MODELS=str(batch / "models"))
                result = subprocess.run([args.godot, "--headless", "--path", str(probe),
                                         "--script", "res://probe.gd"], env=env, text=True,
                                        stdout=subprocess.PIPE, stderr=subprocess.STDOUT, timeout=180)
                print(result.stdout)
                if result.returncode or "CATALOG_IMPORT_OK count=16" not in result.stdout or "SCRIPT ERROR" in result.stdout:
                    raise RuntimeError("Godot catalog import validation failed")
                os.rename(batch, target)
            print("CATALOG_BUILT", key)
        atomic_json(root / "current.json", {"schema": 1, "generation": key,
                    "verified_revision": args.revision, "models": manifest["models"]})
        print("CATALOG_READY count=", len(manifest["models"]), " generation=", key, sep="")

if __name__ == "__main__":
    main()
