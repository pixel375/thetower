#!/usr/bin/env python3
"""Stage optional user-local settlement packs for the existing Godot loader."""
import hashlib
import os
from pathlib import Path
import re
import shutil
import tempfile
import zipfile

ROOT = Path(__file__).resolve().parents[1]
DEST = ROOT / "game/art/packs"
MANIFEST = "SHA256SUMS"
MARKER = ".tower-local-art.sha256"
ALLOWED = set("""
    Wood Copper GroundSurfaces RoadSurfaces Hills
    LandmarkHQ1 LandmarkHQ2 LandmarkHQ3 LandmarkHQ4 LandmarkResearch1 LandmarkCommand1
    ProductionLumberHarvester ProductionStoneMine ProductionCopperMine ProductionLumberMill
    ProductionIronMine ProductionSmelter ProductionBasicGenerator ProductionRawMaterialsWarehouse
    ProductionOilPump ProductionOilRefinery ProductionLiquidStorageTank ProductionOilPowerPlant
""".split())


def read_manifest(path):
    files = {}
    if path.is_symlink() or not path.is_file() or path.stat().st_size > 8192:
        raise ValueError(f"Expected a local checksum manifest at {path}")
    for line in path.read_text(encoding="ascii").splitlines():
        match = re.fullmatch(r"([0-9a-f]{64})  ([A-Za-z0-9]+)\.towerpack", line)
        if not match or match[2] not in ALLOWED or match[2] in files:
            raise ValueError(f"Invalid or duplicate art pack entry in {path}")
        files[match[2]] = match[1]
    if not files:
        raise ValueError(f"No art packs listed in {path}")
    return files


def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def stage(source):
    desired = read_manifest(source / MANIFEST)
    marker = DEST / MARKER
    managed = read_manifest(marker) if marker.exists() or marker.is_symlink() else {}
    with tempfile.TemporaryDirectory(prefix=".local-art-stage-", dir=DEST) as scratch:
        scratch = Path(scratch)
        replacements = {}
        owned = {}
        for stem, expected in sorted(desired.items()):
            name = stem + ".towerpack"
            origin = source / name
            target = DEST / name
            if origin.is_symlink() or not origin.is_file() or not 64 <= origin.stat().st_size <= 40 * 1024 * 1024:
                raise ValueError(f"Missing, linked, or oversized local art pack: {name}")
            if sha(origin) != expected or not zipfile.is_zipfile(origin):
                raise ValueError(f"Checksum or archive validation failed: {name}")
            if target.is_symlink() or (target.exists() and not target.is_file()):
                raise ValueError(f"Refusing to replace a linked or nonregular art pack: {name}")
            if target.exists():
                previous = sha(target)
                if previous == expected:
                    if managed.get(stem) == expected:
                        owned[stem] = expected
                    continue
                if previous != managed.get(stem):
                    raise ValueError(f"Refusing to overwrite an unmanaged art pack: {name}")
            staged = scratch / name
            shutil.copyfile(origin, staged)
            if sha(staged) != expected:
                raise ValueError(f"Art pack changed during staging: {name}")
            replacements[staged] = target
            owned[stem] = expected

        stale = [DEST / (stem + ".towerpack") for stem, digest in managed.items()
                 if stem not in desired and (DEST / (stem + ".towerpack")).is_file()
                 and not (DEST / (stem + ".towerpack")).is_symlink()
                 and sha(DEST / (stem + ".towerpack")) == digest]
        for staged, target in replacements.items():
            os.replace(staged, target)
        for target in stale:
            target.unlink()
        if owned:
            record = scratch / MARKER
            record.write_text("".join(f"{digest}  {stem}.towerpack\n" for stem, digest in sorted(owned.items())),
                              encoding="ascii")
            os.replace(record, marker)
        elif marker.exists():
            marker.unlink()

    print(f"TOWER_LOCAL_ART_STAGE_OK packs={len(desired)} copied={len(replacements)}")


if __name__ == "__main__":
    directory = os.environ.get("TOWER_LOCAL_ART_DIR")
    if directory:
        try:
            stage(Path(directory).resolve(strict=True))
        except (OSError, ValueError) as error:
            raise SystemExit(f"Local Tower art: {error}") from None
