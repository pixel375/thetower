#!/usr/bin/env bash
# No sudo, no destructive reset, no implicit package installation.
set -euo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$root"
mode="${1:-run}"
if (( $# > 0 )); then shift; fi
if [[ "$mode" == update ]]; then
  [[ "$(git branch --show-current)" == main ]] || { echo "Switch to main first." >&2; exit 1; }
  [[ -z "$(git status --porcelain --untracked-files=no)" ]] || { echo "Tracked files have changes; preserve your changes first." >&2; exit 1; }
  git pull --ff-only origin main
  mode=run
fi
case "$mode" in run|smoke|export|playtest-smoke) ;; *) echo "Usage: bash scripts/dev.sh [update|run|smoke|export|playtest-smoke]" >&2; exit 2;; esac
command -v dotnet >/dev/null || { echo "Install the .NET 10 SDK in your user environment first." >&2; exit 1; }
godot="${GODOT_BIN:-godot}"
command -v "$godot" >/dev/null || { echo "Set GODOT_BIN to the Godot 4.7.2 .NET editor binary." >&2; exit 1; }
version="$("$godot" --version)"
[[ "$version" == 4.7.2.stable.mono* ]] || { echo "Expected Godot 4.7.2 stable .NET; got $version" >&2; exit 1; }
# The SteamOS desktop launcher uses a real native export, with an isolated
# build-only editor environment. Do not apply these XDG paths to the game:
# its existing user:// saves and settings must stay in their usual location.
if [[ "$mode" == playtest-smoke || ( "$mode" == run && -n "${TOWER_TEMPLATE_ROOT:-}" ) ]]; then
  templates="${TOWER_TEMPLATE_ROOT:-}"
  [[ -d "$templates/4.7.2.stable.mono" ]] || { echo "Missing provisioned .NET export templates." >&2; exit 1; }
  (
    work="$(mktemp -d "${TMPDIR:-/tmp}/tower-playtest-build.XXXXXXXX")"
    trap 'rm -rf -- "$work"' EXIT
    export XDG_DATA_HOME="$work/data" XDG_CONFIG_HOME="$work/config" XDG_CACHE_HOME="$work/cache"
    mkdir -p "$XDG_DATA_HOME/godot" "$XDG_CONFIG_HOME/godot" "$XDG_CACHE_HOME"
    ln -s "$templates" "$XDG_DATA_HOME/godot/export_templates"
    # Godot 4.7.2 headless import crash mitigation (upstream #125245).
    cat > "$XDG_CONFIG_HOME/godot/editor_settings-4.7.tres" <<'EOF'
[gd_resource type="EditorSettings" format=3]

[resource]
editor/import/use_multiple_threads = false
EOF
    echo "Building native playtest with isolated editor settings..."
    # Desktop run may use the local audited Scout; ordinary exports default off.
    if [[ "$mode" == run ]]; then
      TOWER_P11_SCOUT="${TOWER_P11_SCOUT:-auto}" bash "$root/scripts/dev.sh" export
    else
      bash "$root/scripts/dev.sh" export
    fi
  )
  binary="$root/dist/linux/TheTower.x86_64"
  test -x "$binary"
  if [[ "$mode" == playtest-smoke ]]; then
    status=0
    output="$(timeout 30s "$binary" --headless --quit-after 120 -- --smoke-test 2>&1)" || status=$?
    printf '%s\n' "$output"
    ((status == 0))
    grep -q TOWER_BOOTSTRAP_SMOKE_OK <<< "$output"
    if [[ "${TOWER_P11_SCOUT:-off}" == required ]]; then
      grep -q P11_SCOUT_PLAYTEST_ATTACHED <<< "$output"
    fi
    echo TOWER_STEAMOS_PLAYTEST_NATIVE_OK
    exit 0
  fi
  echo "Starting native game..."
  exec "$binary" "$@"
fi

# Some fresh imports crash in engine teardown; retry once on signal failure
# only, retaining the generated import cache. Never ignore a second failure.
# Do not create a large core dump on the player's device.
ulimit -c 0 || true
import_status=0
python3 "$root/scripts/stage-local-art.py"
python3 "$root/scripts/stage-p0-assets.py"
python3 "$root/scripts/stage-p11-scout.py"
if [[ "${TOWER_P0_MODE:-auto}" == off ]]; then
  TOWER_EXPANSION_MODE=off python3 "$root/scripts/stage-expansion-assets.py"
else
  TOWER_EXPANSION_MODE="${TOWER_EXPANSION_MODE:-${TOWER_P0_MODE:-auto}}" python3 "$root/scripts/stage-expansion-assets.py"
fi
"$godot" --headless --path "$root/game" --editor --import || import_status=$?
if [[ "$import_status" == 134 || "$import_status" == 139 ]]; then
  echo "Godot import crashed (exit $import_status); retrying once with existing import cache." >&2
  "$godot" --headless --path "$root/game" --editor --import
elif ((import_status != 0)); then
  exit "$import_status"
fi
dotnet build "$root/game/Tower.Game.csproj" --configuration Debug
if [[ "$mode" == smoke ]]; then
  status=0
  output="$("$godot" --headless --path "$root/game" --quit-after 120 -- --smoke-test 2>&1)" || status=$?
  printf '%s\n' "$output"
  ((status == 0))
  grep -q 'TOWER_BOOTSTRAP_SMOKE_OK' <<< "$output"
  if [[ "${TOWER_P0_MODE:-auto}" == off ]]; then
    status=0
    output="$(timeout 30s "$godot" --headless --path "$root/game" --quit-after 420 -- --settlement-menu-smoke 2>&1)" || status=$?
    printf '%s\n' "$output"
    ((status == 0))
    grep -q 'TOWER_NEW_SETTLEMENT_MENU_OK' <<< "$output"
  fi
elif [[ "$mode" == export ]]; then
  mkdir -p "$root/dist/linux"
  "$godot" --headless --path "$root/game" --export-release "Linux x86_64" "$root/dist/linux/TheTower.x86_64"
  test -x "$root/dist/linux/TheTower.x86_64"
else
  exec "$godot" --path "$root/game" "$@"
fi
