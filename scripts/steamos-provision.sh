#!/usr/bin/env bash
# Persistent native toolchain, no sudo, no system filesystem edits.
# Run from a trusted checkout. All installations are under the runner user's HOME.
set -euo pipefail
umask 077
root="$HOME/Applications/TowerToolchain"
cache="$HOME/tower-build-cache"
mkdir -p "$root" "$cache"/{models,blender,previews,renders,animations,builds,logs,nuget,dotnet-cli}
for cmd in bash git curl python3 unzip tar sha256sum sha512sum timeout flock df; do
  command -v "$cmd" >/dev/null || { echo "::error::Required command unavailable: $cmd"; exit 1; }
done
exec 9>"$root/setup.lock"
flock -w 60 9
# Leave room for SDK, editors, templates, NuGet and native exports.
free_kib="$(df -Pk "$HOME" | awk 'END {print $4}')"
if (( free_kib < 10*1024*1024 )); then
  echo "::error::At least 10 GiB free required for this setup; no automatic cleanup."
  exit 1
fi
work="$(mktemp -d "$root/.stage.XXXXXXXX")"
trap 'rm -rf -- "$work"' EXIT
fetch() { curl -fL --retry 3 --retry-delay 3 --connect-timeout 15 --max-time 360 --proto '=https' --proto-redir '=https' "$1" -o "$2"; }
verify() { printf '%s  %s\n' "$1" "$2" | "$3" -c -; }
release=https://github.com/godotengine/godot-builds/releases/download/4.7.2-stable
mono_archive=Godot_v4.7.2-stable_mono_linux_x86_64.zip
mono_hash=129f82db7bafd54ae14bb5bb284041c73860e8c7a009a3a026ca5e946cbff247
template_archive=Godot_v4.7.2-stable_mono_export_templates.tpz
template_hash=92f8681e349ef1f90891b792da95e3b2b0bd1ed610b78018c58feb2d87e15a9d
blender="$HOME/Applications/Blender/blender-4.5.1-linux-x64/blender"
standard="$HOME/Applications/Godot/Godot_v4.7.2-stable_linux.x86_64"
for bin in "$blender" "$standard"; do
  test -x "$bin" || { echo "::error::Previously provisioned executable missing: $bin"; exit 1; }
done
blender_version="$("$blender" --version)"
[[ "$blender_version" == 'Blender 4.5.1'* ]]
standard_version="$("$standard" --version)"
[[ "$standard_version" == 4.7.2.stable* ]]
# Resolve a stable SDK from Microsoft's release manifest once. Reuse on subsequent
# runs; a future intentional SDK upgrade should change/remove this pin via review.
pin="$root/dotnet-sdk.json"
if [[ ! -s "$pin" ]]; then
  fetch https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json "$work/releases.json"
  python3 - "$work/releases.json" "$work/dotnet-sdk.json" <<'PY'
import json, re, sys
from urllib.parse import urlparse
data=json.load(open(sys.argv[1]))
version=data["latest-sdk"]
assert re.fullmatch(r"10\.0\.\d+", version), version
entries=[sdk for release in data["releases"] for sdk in release.get("sdks",[]) if sdk["version"]==version]
if not entries:
    entries=[release["sdk"] for release in data["releases"] if release.get("sdk",{}).get("version")==version]
assert entries, "SDK not found in official release metadata"
file=next(f for f in entries[0]["files"] if f["rid"]=="linux-x64" and f["name"].endswith(".tar.gz"))
url=urlparse(file["url"])
assert url.scheme=="https" and url.hostname in {"builds.dotnet.microsoft.com","download.visualstudio.microsoft.com","dotnetcli.blob.core.windows.net","dotnetcli.azureedge.net"}
assert re.fullmatch(r"[0-9a-fA-F]{128}",file["hash"])
json.dump({"version":version,"url":file["url"],"sha512":file["hash"]},open(sys.argv[2],"w"),indent=2)
PY
  mv "$work/dotnet-sdk.json" "$pin"
fi
readarray -t sdk < <(python3 - "$pin" <<'PY'
import json, re, sys
from urllib.parse import urlparse
d=json.load(open(sys.argv[1])); u=urlparse(d["url"])
assert re.fullmatch(r"10\.0\.\d+",d["version"])
assert re.fullmatch(r"[0-9a-fA-F]{128}",d["sha512"])
assert u.scheme=="https" and u.hostname in {"builds.dotnet.microsoft.com","download.visualstudio.microsoft.com","dotnetcli.blob.core.windows.net","dotnetcli.azureedge.net"}
for k in ("version","url","sha512"): print(d[k])
PY
)
[[ "${#sdk[@]}" == 3 ]]
dotnet_root="$root/dotnet-${sdk[0]}"
if [[ ! -x "$dotnet_root/dotnet" ]]; then
  [[ ! -e "$dotnet_root" ]] || { echo "::error::Incomplete SDK directory; inspect $dotnet_root"; exit 1; }
  fetch "${sdk[1]}" "$work/sdk.tar.gz"
  verify "${sdk[2]}" "$work/sdk.tar.gz" sha512sum
  mkdir "$work/dotnet"
  tar -xzf "$work/sdk.tar.gz" -C "$work/dotnet"
  "$work/dotnet/dotnet" --list-sdks
  mv "$work/dotnet" "$dotnet_root"
  rm "$work/sdk.tar.gz"
fi
export DOTNET_ROOT="$dotnet_root"
export PATH="$DOTNET_ROOT:$PATH"
export DOTNET_CLI_HOME="$cache/dotnet-cli"
export NUGET_PACKAGES="$cache/nuget"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet --list-sdks
dotnet --info
mono_root="$root/godot-4.7.2-mono"
mono_name=Godot_v4.7.2-stable_mono_linux.x86_64
if [[ ! -d "$mono_root" ]]; then
  fetch "$release/$mono_archive" "$work/mono.zip"
  verify "$mono_hash" "$work/mono.zip" sha256sum
  mkdir "$work/mono"
  unzip -q "$work/mono.zip" -d "$work/mono"
  readarray -t bins < <(find "$work/mono" -type f -name "$mono_name")
  [[ "${#bins[@]}" == 1 ]]
  chmod +x "${bins[0]}"
  mv "$(dirname "${bins[0]}")" "$mono_root"
  rm "$work/mono.zip"
fi
mono="$mono_root/$mono_name"
test -x "$mono"
[[ "$("$mono" --version)" == 4.7.2.stable.mono* ]]
# Keep templates in a dedicated persistent directory and use an isolated XDG
# data directory for CI, never the user's game saves or Studio catalog.
template_parent="$root/xdg-data/godot/export_templates"
templates="$template_parent/4.7.2.stable.mono"
mkdir -p "$template_parent"
if [[ ! -d "$templates" ]]; then
  fetch "$release/$template_archive" "$work/templates.tpz"
  verify "$template_hash" "$work/templates.tpz" sha256sum
  unzip -q "$work/templates.tpz" -d "$work/template-archive"
  test -f "$work/template-archive/templates/linux_release.x86_64"
  test -f "$work/template-archive/templates/linux_debug.x86_64"
  mv "$work/template-archive/templates" "$templates"
  rm "$work/templates.tpz"
fi
test -f "$templates/linux_release.x86_64"
test -f "$templates/linux_debug.x86_64"
# A reusable environment file: explicitly source it for a new terminal/job.
envtmp="$work/environment.sh"
{
  printf 'export DOTNET_ROOT=%q\n' "$DOTNET_ROOT"
  printf 'export PATH=%q:"$PATH"\n' "$DOTNET_ROOT"
  printf 'export DOTNET_CLI_HOME=%q\n' "$DOTNET_CLI_HOME"
  printf 'export NUGET_PACKAGES=%q\n' "$NUGET_PACKAGES"
  printf 'export BLENDER_BIN=%q\n' "$blender"
  printf 'export GODOT_STUDIO_BIN=%q\n' "$standard"
  printf 'export GODOT_BIN=%q\n' "$mono"
  printf 'export TOWER_TEMPLATE_ROOT=%q\n' "$template_parent"
  printf 'export TOWER_BUILD_CACHE=%q\n' "$cache"
  printf 'export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1\n'
} > "$envtmp"
mv "$envtmp" "$root/environment.sh"
python3 --version
git --version
for cmd in ffmpeg php docker podman pwsh; do
  if command -v "$cmd" >/dev/null; then echo "Optional available: $cmd"; else echo "Optional not installed: $cmd"; fi
done
df -h "$HOME"
echo TOWER_TOOLCHAIN_READY
