#!/usr/bin/env bash
set -euo pipefail
here="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
mode="${1:-run}"
if [[ "$mode" == update ]]; then
  repo="$(git -C "$here" rev-parse --show-toplevel)"
  [[ "$(git -C "$repo" branch --show-current)" == assets/development ]] || { echo "Use a separate assets/development checkout."; exit 2; }
  git -C "$repo" diff --quiet && git -C "$repo" diff --cached --quiet || { echo "Tracked edits present; refusing automatic update."; exit 2; }
  git -C "$repo" pull --ff-only origin assets/development
  mode=run
fi
if [[ -n "${GODOT_BIN:-}" ]]; then
  bin="$GODOT_BIN"
elif command -v godot4 >/dev/null 2>&1; then
  bin="$(command -v godot4)"
elif command -v godot >/dev/null 2>&1; then
  bin="$(command -v godot)"
else
  echo "Set GODOT_BIN to your Godot 4.7.2 editor executable."
  exit 2
fi
version="$("$bin" --version)"
[[ "$version" == 4.7.2* ]] || { echo "Expected Godot 4.7.2, got $version."; exit 2; }
case "$mode" in
  run) exec "$bin" --path "$here" --fullscreen ;;
  window) exec "$bin" --path "$here" ;;
  smoke) exec "$bin" --headless --path "$here" -- --studio-smoke ;;
  *) echo "Usage: bash run.sh [run|window|update|smoke]"; exit 2 ;;
esac
