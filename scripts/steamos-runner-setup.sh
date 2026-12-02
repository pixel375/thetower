#!/usr/bin/env bash
# SteamOS / Arch-based host. No sudo, pacman, system partition edits or global PATH changes.
set -euo pipefail
[[ "$(uname -m)" == x86_64 ]]
grep -Eq '^ID="?steamos"?$' /etc/os-release || { echo "::error::Expected SteamOS runner"; exit 1; }
printf 'Runner: %s / %s / %s\n' "${RUNNER_NAME:-local}" "${RUNNER_OS:-Linux}" "${RUNNER_ARCH:-X64}"
grep '^PRETTY_NAME=' /etc/os-release
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
bash -n "$root/scripts/steamos-provision.sh"
bash -n "$root/scripts/steamos-db-checks.sh"
bash "$root/scripts/steamos-provision.sh"
source "$HOME/Applications/TowerToolchain/environment.sh"
command -v podman
[[ "$(podman info --format '{{.Host.Security.Rootless}}')" == true ]] || { echo "::error::Rootless Podman required"; exit 1; }
# Recover only the known abandoned temporary tree from run 46934995403.
# Its container layers were written using subordinate rootless UIDs. No global
# Podman reset, prune, sudo or deletion of any other runner/user directories.
if [[ -n "${RUNNER_TEMP:-}" ]]; then
  legacy="$RUNNER_TEMP/tower-ci.TdXbGPFd"
  if [[ -d "$legacy" && ! -L "$legacy" ]]; then
    podman unshare rm -rf -- "$legacy"
    test ! -e "$legacy"
    echo TOWER_LEGACY_CI_TEMP_CLEANED
  fi
fi
command -v ffmpeg
command -v openssl
ffmpeg -version | sed -n '1p'
python3 -c 'import sqlite3; print("SQLite", sqlite3.sqlite_version)'
dotnet --version
"$GODOT_BIN" --version
"$BLENDER_BIN" --version | sed -n '1p'
# Managed mirrors are separate from the runner checkout, the user's manual clones,
# and generated model/cache data. Never reset or discard local changes.
workspaces="$TOWER_BUILD_CACHE/workspaces"
mkdir -p "$workspaces"
exec 8>"$workspaces/.sync.lock"
flock -w 60 8
remote=https://github.com/pixel375/thetower.git
sync_branch() {
  local branch="$1" dest="$2"
  if [[ ! -e "$dest" ]]; then
    git clone --single-branch --branch "$branch" "$remote" "$dest"
  else
    [[ "$(git -C "$dest" remote get-url origin)" == "$remote" ]]
    [[ "$(git -C "$dest" branch --show-current)" == "$branch" ]]
    local changes
    changes=$(git -C "$dest" status --porcelain)
    test -z "$changes" || { echo "::error::Managed workspace has local changes: $dest"; return 1; }
    git -C "$dest" fetch origin "$branch"
    git -C "$dest" merge --ff-only FETCH_HEAD
    [[ "$(git -C "$dest" rev-parse HEAD) == "$(git -C "$dest" rev-parse FETCH_HEAD) ]]
  fi
  printf 'Workspace %s: %s\n' "$branch" "$(git -C "$dest" rev-parse HEAD)"
}
sync_branch main "$workspaces/gameplay"
sync_branch assets/development "$workspaces/assets"
if [[ -n "${GITHUB_ENV:-}" ]]; then
  work="$(mktemp -d "$RUNNER_TEMP/tower-ci.XXXXXXXX")"
  mkdir -p "$work/data/godot" "$work/config" "$work/cache"
  ln -s "$TOWER_TEMPLATE_ROOT" "$work/data/godot/export_templates"
  {
    printf 'DOTNET_ROOT=%s\nDOTNET_CLI_HOME=%s\nNUGET_PACKAGES=%s\n' "$DOTNET_ROOT" "$DOTNET_CLI_HOME" "$NUGET_PACKAGES"
    printf 'GODOT_BIN=%s\nBLENDER_BIN=%s\nGODOT_STUDIO_BIN=%s\n' "$GODOT_BIN" "$BLENDER_BIN" "$GODOT_STUDIO_BIN"
    printf 'TOWER_BUILD_CACHE=%s\nTOWER_CI_XDG_ROOT=%s\n' "$TOWER_BUILD_CACHE" "$work"
    printf 'XDG_DATA_HOME=%s\nXDG_CONFIG_HOME=%s\nXDG_CACHE_HOME=%s\n' "$work/data" "$work/config" "$work/cache"
    printf 'DOTNET_CLI_TELEMETRY_OPTOUT=1\nDOTNET_NOLOGO=1\n'
  } >> "$GITHUB_ENV"
  printf '%s\n' "$DOTNET_ROOT" >> "$GITHUB_PATH"
fi
echo TOWER_STEAMOS_WORKSPACE_READY
