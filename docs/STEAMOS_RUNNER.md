# SteamOS development runner

## Owner-approved SteamOS-first development policy — 2026-12-02

- Prefer the registered runner labels `[self-hosted, Linux, X64]` for all compatible game and asset development, compilation, exports and automated tests. SteamOS is Arch-based; use Bash, Python 3, user-local tools and rootless Podman, not Ubuntu apt, sudo, or read-only system partition modifications.
- Native Windows compilation/export/executable smoke stays on a Windows GitHub-hosted runner unless a compatible Windows runner becomes available. Linux hosted fallback is exceptional: only confirmed offline/unavailable or incompatible self-hosted execution. Use the native workflow manual `hosted_linux` input or temporary repository variable `TOWER_HOSTED_LINUX=true`; reset the variable after recovery. The ordinary token cannot query repository runner administration, and queued jobs do not automatically fail over. Do not treat an actual game test failure as a reason to bypass SteamOS.
- Hosted status-only reporting remains isolated from the personal runner's read-only token. It is a small control-plane job, not a Linux development/build job.
- Repository is currently public. Never run pull_request/pull_request_target, arbitrary forks or unreviewed branches on the persistent personal runner. Trusted main and the separately maintained assets/development branch only. Prefer private visibility or an isolated dedicated runner account/machine; do not change repository visibility without owner approval. No secrets, production DBs, signing credentials or elevated host privileges.
- Reuse the existing asset toolchain in `~/Applications/TowerToolchain` and `~/tower-build-cache`. Maintain separate fast-forward-only managed gameplay and asset checkouts; never overwrite personal work or auto-prune unrelated data. Keep gameplay on main and asset work on assets/development until explicitly integrated. See this document. This is a development-infrastructure revision, not a gameplay decision or modification of A–S decision IDs.


## Known verification before gameplay migration

Asset-branch diagnostic run 46933485984 and SteamOS toolchain setup run 46933762255 succeeded. The latter validated Blender/GLB generation, Studio smoke, .NET build, deterministic game checks and native Linux executable against gameplay snapshot bad3c6972900b8e476662c5fd6ded8069d87aff6. This is not proof of the new main workflow, PHP container or workspace synchronization.

## Persistent locations and bootstrap

`scripts/steamos-provision.sh` is the reviewed asset installer copied from asset commit 6d0916bb643bcad311340013ca6e6dd03652a397. It reuses checksum-verified pinned Godot .NET 4.7.2 and matching templates, a manifest-pinned .NET 10 SDK, installed Blender 4.5.1 and standard Godot 4.7.2. It does not install SteamOS system packages. Python, Git, curl, archives, checksums, flock, timeout, FFmpeg, OpenSSL and rootless Podman must be usable by the runner account. No dependency on PowerShell or Docker for SteamOS.
 
- `~/Applications/TowerToolchain/environment.sh`: source for local development.
- `~/tower-build-cache/workspaces/gameplay`: managed main checkout.
- `~/tower-build-cache/workspaces/assets`: managed assets/development checkout.
- `~/tower-build-cache/nuget`, `dotnet-cli`, asset caches: persistent.
- Rootless Podman storage: dedicated persistent `~/tower-build-cache/podman/data/containers/storage`, separate from Godot's disposable XDG directories and the user's default container store. Cached PHP 8.3 CLI/PDO image and MariaDB 11.8 image; disposable database in an isolated pod, no published ports or real data.
- Runner temp: per-job isolated Godot XDG state, removed at job completion. No local game saves used.

Run from a trusted main checkout:
```bash
bash scripts/steamos-runner-setup.sh
source ~/Applications/TowerToolchain/environment.sh
dotnet --version
python3 scripts/check_bootstrap.py
dotnet run --project tests/Tower.Core.Checks/Tower.Core.Checks.csproj --configuration Release -- --benchmark
bash scripts/steamos-db-checks.sh
export XDG_DATA_HOME="$HOME/Applications/TowerToolchain/xdg-data"
bash scripts/dev.sh smoke
bash scripts/dev.sh export
```

If main is queued and the machine is offline, cancel the queued workflow and dispatch Native build and smoke test on main with hosted_linux checked. A temporary TOWER_HOSTED_LINUX=true repository variable applies to pushes as well; remove it once SteamOS returns. The workflow does not automatically query runner state or silently retry failed tests on another OS. GitHub runner administration requires separate privileges. No such token added.

## Maintenance and verification

No automatic cleanup of personal files, no sudo/pacman/apt, no unreviewed network scripts or force-reset. A dirty managed mirror stops synchronization rather than discarding work. A new toolchain version requires updating both provisioning copies and checksum pins. Host OS updates can require rechecking Podman/user tool availability. Runner labels are generic; if more Linux hosts are added, use a dedicated SteamOS label. The repository is public: GitHub recommends against persistent self-hosted runners for public repositories. Trusted-event guards reduce but do not eliminate risk.

Acceptance: main workflow success on SteamOS, successful rootless PHP and MariaDB parity/recovery tests, verified main and assets checkout revisions, native Linux export execution, Windows native build and aggregate commit status. Record run ID and actual results before claiming success.

## Migration quality control — 2026-12-02

Run 46934995403 (617f4e5f): actual SteamOS runner steamdeck synchronized both managed mirrors (main 617f4e5f, assets 731ae849), passed 9,638 core assertions, 24 entry checks, 167 localization keys, PHP parity (10,000 draws) and replay, MariaDB 11.8.10 (18 checks), SQLite (18 checks), editor/native Linux smoke and 194 exported files. Windows job passed. Overall failure was exclusively final cleanup: inherited Godot XDG_DATA_HOME directed Podman image layers into disposable data, whose subordinate UID ownership prevented ordinary rm. Fixed by separate persistent project Podman XDG directories, graph-root validation, serialized DB checks, cache reuse, verified pod removal, and scoped recovery of the exact known abandoned CI directory via rootless podman unshare. No global prune or sudo. Full new workflow success still required.

Asset migration runs 46934912904 (16 GLBs and .blend files) and 46934912923 (420 Studio configurations) both passed on steamdeck. No gameplay changes.

## Final infrastructure acceptance — 2026-12-02

Run 46948054824 on 64a96711 passed both native jobs and aggregate status, including persistent project Podman graph root and TOWER_STEAMOS_TEMP_CLEAN_OK. Earlier run 46947696493 on 7f80463f verified TOWER_LEGACY_CI_TEMP_CLEANED, synchronized main 7f80463f and assets 731ae849, passed 9,679 core assertions, MariaDB 18, Linux export and cleanup; Windows core passed but native job cancelled by another workflow. Infrastructure accepted. No manual intervention required. Persistent PHP and MariaDB image reuse verified by TOWER_PHP_IMAGE_CACHE_HIT and TOWER_MARIADB_IMAGE_CACHE_HIT in 46948054824; no broad cleanup performed. Keep public-repository risk and manual offline fallback policy in force.


## Desktop playtest checkout

Use `bash scripts/install-steamos-playtest.sh` from trusted main. Dedicated `~/.local/share/the-tower-playtest/source` is independent of both runner mirrors; existing provisioned environment is reused. Desktop launch is intentionally not performed by CI (no interaction with owner's desktop or game save). The disposable fixture exercises installer and fast-forward/refusal behavior. See README for launch instructions.


## SteamOS native crash containment and diagnosis — 2026-12-04
Run 47379247729 attempts 1 and 2, commit 70a2317d: both Linux jobs (145202567600, 145204930359) passed 38,429 core assertions and all regular native smoke launches; reproducibly crashed with signal 11/exit 139 at first persistence launch, after export. Windows passed. Runner uploaded logs and completed disposable cleanup both times; owner separately reports runner service crashing, host-side cause unverified. dev.sh disabled core dumps only within its child shell; direct exported native QA previously inherited the parent core limit. Set soft and hard core limits to zero across the Linux native workflow step and disable .NET minidumps, including crash recovery children. Add phase-specific exit/log tail, bounded timeout kill grace, RAM/disk/cgroup snapshots and flushed managed persistence startup traces (no save contents). Keep all original checks and failure codes; no retry masking, no elevated permissions or deletion of host crash data, no hosted fallback. No claim that signal 11 or runner service cause is fixed until fresh validation and host status. If runner actually offline, owner may need to restart its existing service and inspect journal/OOM/disk; connector cannot control the host service. Hold feature development pending green. All outstanding TODOs retained.


Run 47380700525 on f0e40137 passed both platforms with crash containment, 38,429 SteamOS assertions and all persistence phases, core_limit=0 and clean exit in each ordinary native phase. Owner kernel journal identified the two earlier faults on .NET Finalizer in TheTower.x86_64/libc; no actual OOM kill in supplied lines. Available RAM about 5.2 GiB during persistence, /home ~36 GiB available. This is not proof of root-cause resolution; retain traces and dump restrictions, monitor later runs. No host service changes or manual cleanup performed.


## M05.01 pass 14 — QC fixture correction and core abort containment
Run 47384776667 failed at the same assertion on Windows (exit 1) and SteamOS (exit 134/SIGABRT), before the native Godot phase: combined twenty-second iron yield expected seven, actual six. Starting iron capacity is six; ordinary extraction correctly capped output. Fix independent earned campaign fixture by purchasing a raw warehouse with normal materials before the event, assert capacity 18 and adequate headroom, retain exact 7 units plus 56 hundredths and subsequent full-storage assertion. No production rule or balancing change. Linux core checks now inherit zero soft/hard core limits and disabled .NET minidump generation, just like native QA, with a logged core limit. Preserve failing exit codes and all assertions; no retries, no deletion of host dump files, no test suppression. Runner completed cleanup and uploaded logs; owner's separately reported host service crash is unverified by CI logs. Earlier native finalizer crash not conclusively resolved. Native validation pending. Hold M05.02 until green. All outstanding TODOs retained.


## M05.02 pass 2 — native finalizer resource-lifetime hardening
Run 47386897097 on 5f4dc1bc: Windows passed, SteamOS core passed 38,518 assertions, native smoke passed; persistence seed failed exit 139 after seed-expedition-ready, before success marker. ~5 GiB available RAM and 36 GiB disk; cleanup completed. Earlier kernel logs showed .NET Finalizer thread native segfaults. Target plausible lifetime/churn contributors without changing gameplay or graphics: use deterministic disposal of temporary SurfaceTool and icon source Image, traverse scene nodes by GetChildCount/GetChild rather than allocating native-backed GetChildren arrays, dispose transient Node.Name StringName wrappers after comparison. Do not dispose shared assets, scene nodes, cached resources or suppress finalizers globally. Add detailed flushed seed placement/wave/save-exit traces. Upstream Godot issues 106494, 125198 describe related finalizer/native-call races; not proof of same fault. Core limits retained; piped host crash collectors may still run despite ulimit, host-level configuration not changed. Root cause and host runner service status remain unverified; no test bypass or blind retry, validation pending. Hold feature changes until green and retain all TODOs.

## M05.02 pass 3 — fresh-settlement industrial reachability and managed failure containment
Run 47387492754 on 31cd3134 passed both native platforms; actual steamdeck runner recorded 38,518 assertions, all seed/resume/recover phases exited 0, forced termination recovery and disposable cleanup passed. Owner journal: core checks SIGABRT at 12:14:27 and native .NET Finalizer SIGSEGV in libc at 12:26:51 Winnipeg time, before the 12:29 commit; no direct runner-service crash or OOM kill shown. DrKonqi may still receive piped crash notifications despite core limits. One successful run is not proof of native root-cause resolution. Add top-level managed test exception boundary: log full exception, exit 1, never mark failed assertions successful; does not catch or mask native signals. Resume scoped M05.02 with one bounded fresh HQ1 legal construction/production witness for all 17 facilities, all eight recipes, six extraction sites, all three generators, oil storage gating, blackout, paid power, exact construction charges and bounded inventory. No grants, edited saves, progression, economy, graphics, CI runner routing or gameplay rules changed. Current all-at-HQ1 reachability is provisional, not final G-11 balancing approval. Native validation pending; next contextual dependency inspection/purchased node effects after green. Retain prior crash diagnostics and outstanding TODOs.

## M05.02 pass 4 — contextual production dependency inspection
Run 47388698969 on b3ad3288 passed both native build jobs, with actual SteamOS 38,653 assertions, TOWER_M05_INDUSTRIAL_REACHABILITY_OK facilities=17 recipes=8 power=80, ordinary native exit 0, forced recovery and cleanup. Second consecutive SteamOS success after finalizer mitigation; native root cause still not proven fixed. Add optional read-only Production chain button for selected manufacturing facilities, bounded dialog, selected draft recipe (before Apply), recursively localized material and source facility, per-batch quantities, stock/capacity, installed facility count, minimum HQ, authored work/interval and required recipe power. Snapshot on explicit open, not a per-frame native allocation or economy projection. Explain that construction, storage and fuel are separate; count does not promise a producer is ready. Native smoke asserts actual copper and iron draft dialog content, unchanged fingerprint, gear multi-hop/power display, no stale open after deselection. No economy, graphics, save or unlock changes; final G-10/G-11 balancing and physical visual/controller review remain open. Native validation pending; next purchased-node effect inspection. All prior TODOs and crash diagnostics retained.

## M05.02 pass 5 — individual facility upgrade effect inspection
Run 47389261666 on f358c35f passed both native jobs and aggregate, SteamOS 38,653 assertions, TOWER_INDUSTRIAL_DEPENDENCY_UI_OK across editor/export smoke, native ordinary exits 0, forced recovery and cleanup. Third consecutive successful SteamOS native run since lifetime mitigation; root cause not conclusively established. Add pure nominal current/next effect descriptor for extraction, manufacturing, warehouse contribution and installed generation, derived from existing reducer functions. Show actual current -> next effect, owned/required costs, completion and lock state, explain nominal versus delivered output; no new upgrade mechanics or balance values. Guard ordinary upgrade button against hidden/disabled/stale selection and management lock. Extend fresh legal settlement witness after initial reachability to purchase first node on all 17 facilities with exact debits, compare effect, storage and installed generation, verify second remains HQ-gated and rejected atomically; complete-node preview only synthetic descriptor, not a grant. Native UI smoke checks workshop before/after preview, other effect formatting and hidden purchase rejection. Current existing HQ gate and two-node policy preserved; G-10/G-11 final design and physical visual/controller review remain outstanding. Native validation pending. All outstanding TODOs and crash diagnostics retained.
