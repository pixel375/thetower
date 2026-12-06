# Rig Studio local baseline
RS-01b verified; RS-02a custom workspace pending. No public service. The app is a derivative of Mesh2Motion and this is the upstream feature baseline, not the finished custom editor.

On Steam Deck in Desktop Mode after successful workflow:
```bash
source "$HOME/Applications/TowerToolchain/environment.sh"
generation="$(python3 -c 'import json,sys; print(json.load(open(sys.argv[1]))["generation"])' "$TOWER_BUILD_CACHE/rig-studio-build/current.json")"
python3 "$TOWER_BUILD_CACHE/rig-studio-build/generations/$generation/launch.py"
```
Open http://127.0.0.1:8765/ manually in your browser. Ctrl+C stops the server. If port occupied, pass --port 8766. Only exact verified static files served; no uploads/API, no server filesystem editing, no remote access. CSP blocks external resource requests; user-selected browser files may remain in browser memory and local browser storage. Browser graphics and model/animation import/export usability not yet tested. No private models until browser behavior audited and verified. Existing sample art includes differing licenses; do not redistribute this baseline. Keep upstream notices.
CI provisions exact upstream Node 24.11.0 and bundled npm using pinned official actions/setup-node in the runner tool cache. No sudo or system packages. Manual runs require that exact version on PATH. If setup fails, inspect runner tool-cache/network permissions; do not modify SteamOS. Existing upstream staged snapshot remains untouched, build uses temporary copy and sanitized environment; this is not a hardened OS sandbox or comprehensive security audit. npm ci with integrity-pinned lockfile and lifecycle scripts disabled; actual package build/test execution still runs code in runner account. No user model files supplied to build. 

## RS-01b verified / RS-02a custom workspace
Run 47600943071 (job 145928783984) passed 317 packages, 147 tests/20 files, Vite and HTTP smoke; generation f6ee471137476bd4d9268e333479e8b8dfbc7062712dc6bb41fdebc02c4e603e, 1339 files. Regression 47600943250 passed. Node 24.11.0 engine warnings from jsdom31 and w3c-xmlserializer6; retain successful pin this pass; future reviewed compatible Node upgrade, no suppressed warnings. RS-02a adds custom local workspace linked from baseline Create/Explore, using same Three.js GLTFLoader/OrbitControls/SkeletonHelper. GLB <=32MiB, read-only hierarchy, selected joint data, model/rig visibility, clip playback/scrub/rate, session-only JSON profile imports and unique-name match. Not retarget compatibility, binding, editing or gait rebaking. Five parser unit tests, exact validated Scout fixture via Node, HTTP route smoke. Actual browser/WebGL not verified. Scout remains local, not in build. No main or Asset Studio changes. Next browser smoke, custom rig registry persistence/editor and trusted rebaker. Pending validation.

After successful RS-02a build, click Custom rig workspace or open http://127.0.0.1:8765/tower/workspace.html. No actual editing or export yet.
