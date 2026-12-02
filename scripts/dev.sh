#!/usr/bin/env bash
# No sudo, no destructive reset, no implicit package installation.
set -euo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$root"
mode="${1:-run}"
if [[ "$mode" == update ]]; then
  [[ "$(git branch --show-current)" == main ]] || { echo "Switch to main first." >&2; exit 1; }
  [[ -z "$(git status --porcelain --untracked-files=no)" ]] || { echo "Tracked files have changes; preserve your changes first." >&2; exit 1; }
  git pull --ff-only origin main
  mode=run
fi
case "$mode" in run|smoke|export) ;; *) echo "Usage: bash scripts/dev.sh [update|run|smoke|export]" >&2; exit 2;; esac
command -v dotnet >/dev/null || { echo "Install the .NET 10 SDK in your user environment first." >&2; exit 1; }
godot="${GODOT_BIN:-godot}"
command -v "$godot" >/dev/null || { echo "Set GODOT_BIN to the Godot 4.7.2 .NET editor binary." >&2; exit 1; }
version="$("$godot" --version)"
[[ "$version" == 4.7.2.stable.mono* ]] || { echo "Expected Godot 4.7.2 stable .NET; got $version" >&2; exit 1; }
"$godot" --headless --path "$root/game" --editor --import
dotnet build "$root/game/Tower.Game.csproj" --configuration Debug
if [[ "$mode" == smoke ]]; then
  output="$("$godot" --headless --path "$root/game" --quit-after 120 -- --smoke-test 2>&1)"
  printf '%s\n' "$output"
  grep -q 'TOWER_BOOTSTRAP_SMOKE_OK' <<< "$output"
elif [[ "$mode" == export ]]; then
  mkdir -p "$root/dist/linux"
  "$godot" --headless --path "$root/game" --export-release "Linux x86_64" "$root/dist/linux/TheTower.x86_64"
  test -x "$root/dist/linux/TheTower.x86_64"
else
  exec "$godot" --path "$root/game"
fi
