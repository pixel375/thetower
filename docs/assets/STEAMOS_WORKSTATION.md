# SteamOS native development workstation
SteamOS-first across both gameplay and asset branches (owner revision 2026-12-02; main migration ea3c8ebe). Diagnostic run 46933485984 passed. Runner labels self-hosted/Linux/X64; owner reports probe completed. Repository was PUBLIC at setup: GitHub recommends against persistent self-hosted runners on public repositories. These workflows intentionally accept only trusted branch pushes/manual dispatch on assets/development, never pull_request, use read-only checkout tokens with credential persistence disabled, and run no sudo. This does not isolate the machine from other workflows in the repo. Make repo private or stop the service when not needed; do not expose tokens or grant elevated privileges. Hosted status job alone writes commit status.

## Provisioned / validation target
- Existing Blender 4.5.1 LTS and standard Godot 4.7.2 from successful probe.
- Persistent standalone .NET 10 SDK under ~/Applications/TowerToolchain/dotnet-<version>; exact selected version and official Microsoft SHA-512 recorded in dotnet-sdk.json. SDK follows latest stable 10.0 on first installation, then reuses pin; no automatic SDK updates.
- Godot 4.7.2 .NET editor and full matching mono export template pack, SHA-256 pins taken from current main native-build workflow. Template files stored under ~/Applications/TowerToolchain/xdg-data/godot/export_templates/4.7.2.stable.mono. This pack includes multiple platforms; native validation here is Linux only.
- Persistent NuGet and dotnet CLI cache, directories under ~/tower-build-cache. Temporary downloads and disposable probe/validation data removed on normal exit; no broad automatic cleanup. Free-space guard 10 GiB before setup, not a hard cache quota.
- Required existing commands checked: bash/git/curl/python3/unzip/tar/checksum tools/timeout/flock/df. Optional commands inventoried: ffmpeg, php, docker, podman, pwsh. No privileged package installs or unsupported SteamOS system changes. Native Windows testing stays hosted. Main now attempts PHP/PDO and MariaDB development-only experiments through rootless Podman; new container validation pending.
- Workflow tests actual Blender generation of two .blend/animated GLB candidates, Godot Studio smoke (420 configurations), GLB scene import and animation existence, game core regression, bootstrap/boundary checks, .NET editor smoke, native Linux export and executable headless smoke against reviewed main snapshot bad3c6972900b8e476662c5fd6ded8069d87aff6. No graphical FPS/animation quality or Windows test claim. No gameplay model changes, no asset publishing, no release.
- Installation and checks must be confirmed from actual workflow results, not source availability. Setup trigger commit d1ea12bc636e840c1bd5d95c3383f40ef0414329; status context assets/steamos-toolchain.

## Usage after successful installation
Run this in a fresh terminal when working on the game:
```bash
source ~/Applications/TowerToolchain/environment.sh
dotnet --version
"$GODOT_BIN" --version
"$BLENDER_BIN" --version
```
For local game export with the installed isolated template pack, in the game checkout:
```bash
source ~/Applications/TowerToolchain/environment.sh
export XDG_DATA_HOME="$HOME/Applications/TowerToolchain/xdg-data"
bash scripts/dev.sh export
```
XDG_DATA_HOME also changes where Godot looks for saves/settings; use this in a dedicated terminal for development/test, not as a permanent global change. The Studio desktop launcher already points at the standard Godot binary and need not change. For manual Blender generation in asset checkout:
```bash
source ~/Applications/TowerToolchain/environment.sh
python3 asset_pipeline/blender/build.py --family tower --style A --tech primitive
```
For Studio launch in that terminal explicitly select standard editor:
```bash
GODOT_BIN="$GODOT_STUDIO_BIN" bash asset_pipeline/viewer/run.sh
```
No permanent changes to .bashrc or runner service required: each CI job sources environment file explicitly. Use a separate shell for testing; game user data and local asset models are not CI test destinations.

## Runner maintenance
Current systemd user service tower-runner.service; stop/start manually as needed. Runner labels are generic, so additional Linux runners could also match; add a dedicated label before routine migration. Disk usage check: df -h "$HOME"; review du -sh ~/tower-build-cache ~/Applications/TowerToolchain before cleanup. Do not remove toolchain root while jobs running. No auto-prune of user data. Provisioning is idempotent for complete installations; if an incomplete target exists, inspect rather than delete it automatically. SDK pin retained for reproducibility. Current migration: gameplay Linux CI and both Asset Studio/Blender validation prefer SteamOS; hosted fallback only when unavailable or incompatible, using manual hosted_linux input or TOWER_HOSTED_LINUX=true. Main provisions and synchronizes separate managed gameplay and asset workspaces, using rootless Podman for DB checks. See main docs/STEAMOS_RUNNER.md. Private visibility, dedicated runner labels and cache quotas remain advisable; no owner visibility change made. Local model catalog/toolchain workflows require the actual SteamOS workstation and cannot be substituted by a hosted job. Status-only jobs remain hosted to isolate write credentials. Existing successful toolchain run 46933762255: 9,638 game assertions, 420 Studio configurations, real animated GLB import and native Linux export/execution. New routing and DB checks require fresh verification.
