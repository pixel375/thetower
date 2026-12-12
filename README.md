# The Tower — internal development

Development codename; not the commercial title or a public release. Current scope: M04 interconnected first playable prototype, with a starting settlement, provisional L1T1/L1T2 expeditions, research and local save/recovery. Not release-ready; owner playtest and final balancing remain open. Public repository visibility does not grant an open-source license. See [prototype acceptance](docs/M04_PROTOTYPE_ACCEPTANCE.md) for current scope, verified build evidence and playtest steps.

## Toolchain

- Godot **4.7.2 stable .NET edition**, from https://godotengine.org/download/archive/4.7.2-stable/ (not the standard GDScript-only editor).
- .NET **10 SDK**, x64, from https://dotnet.microsoft.com/download/dotnet/10.0 . The repository global.json permits serviced SDK feature bands within .NET 10.
- Git, Bash on Linux/SteamOS, PowerShell on Windows. Install matching .NET export templates via Godot's export template manager when exporting locally.
- No sudo or system modifications required by the project scripts. On SteamOS use user-installed tools and keep both Godot and its bundled GodotSharp directory together.

## SteamOS / Linux

Clone once:

```bash
git clone https://github.com/pixel375/thetower.git
cd thetower
export GODOT_BIN="/absolute/path/to/Godot_v4.7.2-stable_mono_linux.x86_64"
bash scripts/dev.sh run
```

For future updates, from the repository and with GODOT_BIN available:

```bash
bash scripts/dev.sh update
```

This fast-forward pulls main, imports, builds and runs without discarding tracked edits. Untracked generated Godot files do not by themselves block updates; Git still refuses conflicting untracked files. Other modes: smoke, export. Export goes to dist/linux and requires matching templates. Ensure the .NET SDK is on PATH. Do not run an unreviewed downloaded shell script.

## SteamOS desktop playtest launcher

From an existing trusted main checkout (update it first), run:

```bash
bash scripts/install-steamos-playtest.sh
```

This installs **The Tower (Playtest)** on your KDE desktop and application menu. Click it to fetch current main, fast-forward a dedicated user-local checkout, import, compile and launch. If KDE asks, mark the shortcut trusted. Uses the already-provisioned `~/Applications/TowerToolchain/environment.sh`; no sudo or system changes. Source is separate from runner and asset workspaces at `~/.local/share/the-tower-playtest/source`. Generated Godot sidecars are ignored; genuine local modifications or divergent history are automatically preserved in a uniquely named backup before cloning current main. Wrong remote or failed build stops the launch. A terminal shows output and errors. The SteamOS launcher builds a native executable with isolated editor configuration and single-threaded asset importing; the game itself uses ordinary user data paths. If Godot import exits 134/139, the build script retries once, then refuses to launch on failure. The launcher updates its own installed copy atomically after syncing main. An older installed launcher needs a one-time reinstall to enable automatic recovery and self-updates. Manual `~/.local/bin/the-tower-playtest --recover` remains available; recovery preserves the complete checkout and leaves saves untouched. Backups are retained, not automatically deleted. Existing game saves are not reset; back them up before testing development builds. Only models integrated into main are updated by this launcher; it does not merge the asset development branch. The launcher follows latest main, not necessarily the latest green CI build.

## Windows (PowerShell)

```powershell
git clone https://github.com/pixel375/thetower.git
cd thetower
$env:GODOT_BIN = 'C:\Tools\Godot\Godot_v4.7.2-stable_mono_win64_console.exe'
./scripts/dev.ps1 -Mode run
```

Set the real editor console path; use modes update, smoke or export as required. Export goes to dist/windows. If local script policy blocks execution, follow your system's approved PowerShell policy rather than disabling security globally.

## Project layout

- game/: Godot project, C# bootstrap scene, explicit solution, English translation CSV and native export presets.
- core/: engine-independent C# prototype utilities (seeded RNG, integer tick budget, stable IDs, strict provisional content parser, command-order cursor, immutable named RNG streams and diagnostic frame hashes).
- content/bootstrap.json: development-only source of the empty versioned bootstrap catalog, embedded in the core assembly at build time. No loose gameplay overrides or approved gameplay balance.
- docs/CORE_CONTRACTS.md: preliminary content and command conventions, limitations and unresolved acceptance gates.
- docs/PERSISTENCE_CONTRACTS.md: provisional local snapshot envelope/store and remaining save/recovery decisions. M04 has single-civilization local saves and expedition recovery; cloud sync and multi-civilization support remain outstanding.
- docs/TRUSTED_VERIFICATION_SPIKE.md and tools/verification-spike/parity.php: internal PHP CLI feasibility experiment, no server/API or actual reward issuance.
- tests/Tower.Core.Checks/: dependency-free regression console. Run `dotnet run --project tests/Tower.Core.Checks/Tower.Core.Checks.csproj --configuration Release` from the repo root. No external test package required.
- scripts/: non-destructive local build/run helpers.
- .github/workflows/native-build.yml: SteamOS-first Linux and hosted Windows CI (hosted Linux fallback only), editor startup and exported startup checks. Aggregate CI result is posted to the tested commit as tower/native-validation when the report job runs. No public artifact upload, larger runner or release publication.
- THIRD_PARTY.md: dependency/license provenance.
- GAME_PLAN.md: authoritative design; BLUEPRINT_REVIEW.md: decisions/risks; DEVELOPMENT_ROADMAP.md: milestones; TODO.md: progress and actual verification evidence.

CI is configured, including the core regression console and a bootstrap smoke test of UI localization and the referenced core assembly; Linux/Windows CI passed at 9df4ac4 (run https://github.com/pixel375/thetower/actions/runs/46821974046), including 6,133 assertions per platform, expanded repair/revision comparison and exported startup checks. PHP/C# primitive parity passed at ee9be01e (run https://github.com/pixel375/thetower/actions/runs/46822606242), with 6,134 assertions on each platform. Pass 8 bounded replay passed on both platforms (6,152 assertions; https://github.com/pixel375/thetower/actions/runs/46824998596). Pass 9 mock transaction fixtures passed (6,181 assertions each; https://github.com/pixel375/thetower/actions/runs/46825600901). Pass 10 adds a disposable SQLite transaction/process recovery experiment: run `python3 tools/verification-spike/sql_spike.py` (18 checks passed locally and in CI, run https://github.com/pixel375/thetower/actions/runs/46826156226). Neither experiment is a production service. Steam Deck hardware validation remains pending. See https://github.com/pixel375/thetower/actions and TODO.md. Do not treat the bootstrap as a release. No production credentials or real inventory service.

Pass 11 adds disposable PHP/MariaDB CI and [M01 quality-control review](docs/M01_QUALITY_CONTROL.md). Compatibility test passed (18 checks, MariaDB 11.8.10, https://github.com/pixel375/thetower/actions/runs/46827143916); never deploy the fixture or use a real database.

Pass 12 adds explicit local bootstrap diagnostics (`tower-diagnostics.json` in Godot user data; replaces previous report, no upload), localization checks and scoped export audit. New CI pending.

Pass 12 native matrix passed (6,189 assertions per platform, run https://github.com/pixel375/thetower/actions/runs/46827598363). Pass 13 stages diagnostic reports before replacement and adds optional internal benchmark: `dotnet run --project tests/Tower.Core.Checks/Tower.Core.Checks.csproj --configuration Release -- --benchmark`. New CI pending; benchmark is not a gameplay performance claim.

Pass 13 core checks passed on both platforms (6,199 each); Windows native passed, Linux Godot metadata request was rate-limited (run https://github.com/pixel375/thetower/actions/runs/46827976943). Pass 14 uses direct official Godot 4.7.2 downloads with pinned SHA-256 and bounded retries; new CI pending. See [M02 entry plan](docs/M02_SETTLEMENT_ENTRY.md).

Pass 14 fixed the Linux download failure and both platforms passed 6,199 assertions (https://github.com/pixel375/thetower/actions/runs/46828412481). Pass 15 adds the provisional development-only settlement entry witness (`python tests/settlement_entry_checks.py`, 24 local checks); new CI pending. No playable settlement yet.

Pass 15 native matrix verified (6,199 assertions and 24 settlement witness checks per platform; https://github.com/pixel375/thetower/actions/runs/46829028326). Pass 16 records owner decisions REV-04/A and REV-06/B and adds local activity policy guard; new CI pending. M02 terrain next after scoped M01 acceptance.

M01 foundation accepted at pass 16 (https://github.com/pixel375/thetower/actions/runs/46835265889); M02.01 begins with original 3D terrain preview, fixed HQ, protected deposits and placement inspection. WASD/arrows pan, wheel zoom, left click inspects tiles, Reset camera restores the initial view. No construction or mining yet; new CI pending.

M02.01 pass 2 adds deterministic neighboring terrain, visible deposit inspection, 1x1/2x1 footprint preview and rotation, middle-button pan, and a temporary clearing preview (no cost/yield/save). New CI pending; no land purchase or construction yet.

M02.01 pass 2 verified in run https://github.com/pixel375/thetower/actions/runs/46836322535 (6,310 checks per platform). M02.02 pass 1 introduces the preplaced management centers and a read-only starting inventory; no actual building purchases or production yet. New CI pending.

M02.02 verified (6,366 assertions per platform, https://github.com/pixel375/thetower/actions/runs/46837182830). M02.03 begins live construction and automatic extraction: choose a facility, select a suitable tile directly next to its matching resource, and Construct; inventory updates automatically. Prototype balance and no save/offline production yet. New CI pending.

M02.03 pass 1 verified (6,401 checks per platform, https://github.com/pixel375/thetower/actions/runs/46838090351). Pass 2 adds raw/crafted warehouses, free relocation and confirmed partial-refund demolition. New CI pending. Provisional balance and local in-memory state only.

Pass 5 verified (6,434 assertions per platform; https://github.com/pixel375/thetower/actions/runs/46840579514). M02.04 begins individual upgrade nodes and HQ eligibility, protects starting resource access. Player remains level 1 until legitimate XP integration; prototype balance, CI pending.

Pass 6 verified (6,472 assertions per platform; https://github.com/pixel375/thetower/actions/runs/46842582974). M02.05 starts a working woodworking workshop: construct for 2 wood + 2 stone; automatically process 2 wood into 1 plank every 6 work units. Capacity-aware, no input loss when blocked. Provisional balance, new CI pending.

Pass 7 verified (6,503 assertions per platform; https://github.com/pixel375/thetower/actions/runs/46845791583). Pass 8 adds continuous/quantity/target/paused production settings with explicit Apply order and storage-aware completion. New CI pending; no persistence or multiple competing workshops yet.

M02.06 pass 1 introduces corner HUD controls, tracked material pins, category-filtered Build menu, contextual building panels, statistics and Help. Pass 8 native status recorded in roadmap. New CI pending; no manual visual test or durable preferences yet.

M02.06 pass 2: selectable category cards, expandable upgrade details and validated relocation preview. Pass 9 Windows succeeded; Linux blocked on Docker Hub TLS timeout, so the MariaDB pull now has bounded retries. New CI pending.

Pass 10 verified on both native platforms (6,557 assertions each; https://github.com/pixel375/thetower/actions/runs/46847868411). Pass 11 consolidated settlement QC adds integrated deterministic replay, material conservation and initial equal-demand whole-batch allocation. See docs/M02_QC.md for remaining obligations. New CI pending.

M02 consolidated QC verified at 3e662d281f5e40e30d58306a708724b50f48efbe, Actions run 46849084227: both native jobs and aggregate successful, 8,273 C# assertions each (+1,716), 24 witness checks, 114 English keys, 194 exported files per platform, zero compiler warnings/errors, native startup/export, PHP parity/replay, SQLite18 and MariaDB18. Scoped M02 foundation accepted; unresolved obligations in docs/M02_QC.md retained.

M03.01 starts deterministic integer battlefield route and wave scheduling core; new CI pending. No playable combat screen or tower crafting yet. See docs/M03_EXPEDITION_ENTRY.md and owner tower-tier clarification in GAME_PLAN.md.

M03.01 pass 1 verified at 4c6418d32057604fc34f28e0e4d4d19f4f837acf, Actions run 46850618961: both native jobs and aggregate success; 8,321 assertions per platform, 24 entry witness checks, 114 keys, 194 export files each, zero compiler warnings/errors, PHP parity/replay, SQLite18 and MariaDB18.

M03.01 pass 2 introduces a disposable battlefield preview accessible from the settlement. Actual core movement and wave controls; no towers or rewards connected. New CI pending.

M03.01 pass 2 verified at 91848282f16d75a9c9d45de10f93d9e41e5557bb, Actions run 46854813995: both native jobs and aggregate success, 8,321 assertions per platform, 136 English keys, 24 entry witness checks, 194 export files each, zero compiler warnings/errors, native battlefield transition and movement smoke, PHP/SQLite/MariaDB checks.

M03.02 starts preview-only tower placement, collision checks and run-local coin transactions. No attacks or permanent progression yet. New CI pending; tower tier balancing remains open.

M03.03 pass 1 adds actual preview tower attacks, targeting preferences, damage/range/speed upgrades, kill coins and visual attack cues. No permanent rewards or final tower progression balance. Latest CI pending.


## Owner-approved SteamOS-first development policy — 2026-12-02

- Prefer the registered runner labels `[self-hosted, Linux, X64]` for all compatible game and asset development, compilation, exports and automated tests. SteamOS is Arch-based; use Bash, Python 3, user-local tools and rootless Podman, not Ubuntu apt, sudo, or read-only system partition modifications.
- Native Windows compilation/export/executable smoke stays on a Windows GitHub-hosted runner unless a compatible Windows runner becomes available. Linux hosted fallback is exceptional: only confirmed offline/unavailable or incompatible self-hosted execution. Use the native workflow manual `hosted_linux` input or temporary repository variable `TOWER_HOSTED_LINUX=true`; reset the variable after recovery. The ordinary token cannot query repository runner administration, and queued jobs do not automatically fail over. Do not treat an actual game test failure as a reason to bypass SteamOS.
- Hosted status-only reporting remains isolated from the personal runner's read-only token. It is a small control-plane job, not a Linux development/build job.
- Repository is currently public. Never run pull_request/pull_request_target, arbitrary forks or unreviewed branches on the persistent personal runner. Trusted main and the separately maintained assets/development branch only. Prefer private visibility or an isolated dedicated runner account/machine; do not change repository visibility without owner approval. No secrets, production DBs, signing credentials or elevated host privileges.
- Reuse the existing asset toolchain in `~/Applications/TowerToolchain` and `~/tower-build-cache`. Maintain separate fast-forward-only managed gameplay and asset checkouts; never overwrite personal work or auto-prune unrelated data. Keep gameplay on main and asset work on assets/development until explicitly integrated. See [docs/STEAMOS_RUNNER.md](docs/STEAMOS_RUNNER.md). This is a development-infrastructure revision, not a gameplay decision or modification of A–S decision IDs.

### P0 playtest art (SteamOS)
The native build stages the validated local package from `~/tower-build-cache/p0-handoff` automatically, using the existing toolchain environment. Only verified asset files are copied into ignored `game/p0_assets`; no model uploads. `TOWER_P0_MODE=off` uses primitive fallbacks; `TOWER_P0_MODE=required` fails staging if package missing or invalid and verifies all resources during smoke. The desktop launcher auto-detects the package; generated visual assets are not gameplay state. Check console `P0_STAGE_READY`, `P0_ART`, and `P0_GAME_VISUALS` for generation, attached/fallback counts and missing IDs. Models remain provisional, not release art.

### Local settlement art for the desktop playtest

The launcher also reads `~/.local/share/the-tower-playtest/art/SHA256SUMS` when present. The manifest uses standard `sha256sum` lines for supported optional `.towerpack` files stored beside it. The build validates their bytes, stages them outside tracked content, and uses the existing Godot pack loaders. The in-game menu shows the loaded terrain and landmark art. Existing prototype overlays remain available for other models and fallbacks.

### P1/P2 proposal asset registry
Validated settlement, deposit and tower expansion catalogs are staged locally, separately from P0. The game can load all 27 proposed models/icons by exact group and ID; no live construction, research or combat definitions are created by art. CI verifies the resources and animation clips in editor and native export. No GLB uploads or branch merge. `TOWER_EXPANSION_MODE=off` disables staging; required P0 CI also requires expansion catalogs. Until gameplay content definitions are approved, these assets remain dormant in ordinary play.
