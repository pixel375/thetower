"""Scoped bootstrap localization and native-export file audit. No external packages."""
import csv
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
def require(ok, message):
    if not ok:
        raise RuntimeError(message)

def source():
    with (ROOT / "game/i18n/bootstrap.csv").open(encoding="utf-8", newline="") as f:
        rows = list(csv.reader(f))
    require(rows[0] == ["keys", "en"], "Unexpected localization header")
    require(all(len(r) == 2 and r[1].strip() for r in rows[1:]), "Missing/invalid English translation")
    keys = [r[0] for r in rows[1:]]
    require(len(set(keys)) == len(keys), "Duplicate translation key")
    main = (ROOT / "game/Main.cs").read_text(encoding="utf-8")
    sources = '\n'.join(p.read_text(encoding='utf-8') for p in sorted((ROOT / 'game').glob('*.cs')))
    used = set(re.findall(r'\bTr\("([^"]+)"\)', sources))
    require(set(keys) == used, f"Missing translations: {sorted(used - set(keys))}; unused translations: {sorted(set(keys) - used)}")
    project = (ROOT / "game/project.godot").read_text(encoding="utf-8")
    require('locale/fallback="en"' in project, "Missing English fallback")
    require('GD.Load<Translation>("res://i18n/bootstrap.en.translation")' in main and
            "TranslationServer.AddTranslation(english)" in main, "Missing runtime translation registration")
    require('config/version="0.1.0-dev"' in project, "Update versioned diagnostic fixture with game version")
    refs = [n.attrib["Include"] for n in ET.parse(ROOT / "game/Tower.Game.csproj").iter("ProjectReference")]
    require(refs == ["../core/Tower.Core.csproj"], "Unexpected game project reference")
    print(f"TOWER_BOOTSTRAP_SOURCE_OK keys={len(keys)}")

def exported(platform):
    require(platform in ("linux", "windows"), "Unknown export target")
    directory = ROOT / "dist" / platform
    binary = "TheTower.x86_64" if platform == "linux" else "TheTower.exe"
    require((directory / binary).is_file(), "Missing executable")
    require((directory / "TheTower.pck").is_file(), "Missing pack")
    files = [p for p in directory.rglob("*") if p.is_file()]
    for p in files:
        name = p.name.lower()
        require(p.suffix.lower() not in (".cs", ".csproj", ".sln", ".php", ".py", ".pdb"), "Forbidden development file: " + p.name)
        require(not any(x in name for x in ("tower.core.checks", "verification-spike", "mockrewardledger", "replayspike")), "Development fixture in export: " + p.name)
        require(name not in ("bootstrap.json", "settlement-start.json"), "Loose gameplay catalog")
    print(f"TOWER_BOOTSTRAP_EXPORT_OK platform={platform} files={len(files)}")

if __name__ == "__main__":
    source()
    if len(sys.argv) == 2:
        exported(sys.argv[1])
    elif len(sys.argv) != 1:
        sys.exit("usage: check_bootstrap.py [linux|windows]")
