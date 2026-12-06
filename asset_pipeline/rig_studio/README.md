# Rig Studio local baseline
Pending first successful RS-01b run. No public service. The app is a derivative of Mesh2Motion and this is the upstream feature baseline, not the finished custom editor.

On Steam Deck in Desktop Mode after successful workflow:
```bash
source "$HOME/Applications/TowerToolchain/environment.sh"
generation="$(python3 -c 'import json,sys; print(json.load(open(sys.argv[1]))["generation"])' "$TOWER_BUILD_CACHE/rig-studio-build/current.json")"
python3 "$TOWER_BUILD_CACHE/rig-studio-build/generations/$generation/launch.py"
```
Open http://127.0.0.1:8765/ manually in your browser. Ctrl+C stops the server. If port occupied, pass --port 8766. Only exact verified static files served; no uploads/API, no server filesystem editing, no remote access. CSP blocks external resource requests; user-selected browser files may remain in browser memory and local browser storage. Browser graphics and model/animation import/export usability not yet tested. No private models until browser behavior audited and verified. Existing sample art includes differing licenses; do not redistribute this baseline. Keep upstream notices.
CI provisions exact upstream Node 24.11.0 and bundled npm using pinned official actions/setup-node in the runner tool cache. No sudo or system packages. Manual runs require that exact version on PATH. If setup fails, inspect runner tool-cache/network permissions; do not modify SteamOS. Existing upstream staged snapshot remains untouched, build uses temporary copy and sanitized environment; this is not a hardened OS sandbox or comprehensive security audit. npm ci with integrity-pinned lockfile and lifecycle scripts disabled; actual package build/test execution still runs code in runner account. No user model files supplied to build. 
