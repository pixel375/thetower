# The Tower Asset Studio — exploratory internal viewer
Standalone Godot 4.7.2 GDScript project, Compatibility renderer, 1280x800. No .NET project dependency, game code, game saves, network, or gameplay balance. Uses the same engine version as the game. A01/A03 early prototype, not final art. Built-in concepts are actual procedural Godot primitive meshes, not Blender files or commercially accepted designs. All style and technology states are visual experiments, not gameplay tiers. Style differences are initially palette, roof profiles and mesh resolution; actual matched Blender art is still required.

## Steam Deck desktop mode / Linux
Use a separate checkout, not your existing game checkout:
```bash
cd ~
git clone --single-branch --branch assets/development https://github.com/pixel375/thetower.git thetower-assets
cd ~/thetower-assets
export GODOT_BIN="/absolute/path/to/your/Godot_executable"
bash asset_pipeline/viewer/run.sh
```
Use the existing Godot 4.7.2 editor binary (the .NET build used for the game is fine if its dependencies are installed). The standalone standard Godot 4.7.2 editor also works in principle; actual hardware and binary compatibility remain to verify. No sudo or OS modification. If godot4 or godot is on PATH, GODOT_BIN is optional. To pull updates later:
```bash
cd ~/thetower-assets
bash asset_pipeline/viewer/run.sh update
```
Set GODOT_BIN in each new terminal if not on PATH. Window mode: bash asset_pipeline/viewer/run.sh window. Headless source smoke: bash asset_pipeline/viewer/run.sh smoke.
To add as a non-Steam game in Desktop Mode, add the Godot executable as target, set launch options to --path "/home/deck/thetower-assets/asset_pipeline/viewer" --fullscreen (adjust actual home), then use Gamepad controller layout. No Proton needed for native Linux Godot. No exported executable yet.

## Controls and features
v0.2: D-pad/arrows focus; A/Enter select; B/Escape closes ordinary option popup. Steam Input Desktop triggers may act as mouse clicks. All raw joypad-axis polling and global controller shortcuts removed to prevent conflicting actions. Use dedicated zoom +/−/Fit, Rotate L/R and Reset camera buttons, mouse wheel over preview, or right-button drag over preview only with Allow viewport drag enabled. Scrollable sidebars and family search. Built-in Godot UI focus behavior and Steam Input mapping need actual Deck confirmation. Mouse/touch via standard controls. Compare two styles with shared camera, technology and LOD. Comparison disabled when imported model or stress scene is selected. Select seven built-in families, four preliminary style candidates and five technology vocabulary states, three detail levels. Some families share geometry and not all tech variants change shape yet. Family-specific action selector: tower Idle/Aim/Attack (recoil and projectile); extraction Idle/Work/Blocked (wheel motion and work marker); enemy Idle/Move/Attack/Hit/Defeat; HQ/warehouse Idle/Upgrade preview; deposit Idle/Collect. Visual-only, not gameplay. Replay and pause/play controls, 0/1/2/4x speed, imported clips selectable and replayable; Work clips loop. Daylight/soft studio/dusk lighting. Stress 25/100 repeated concepts, not optimized instancing or a game workload.
Inspector: mesh count, triangle estimates from surfaces, surface count, approximate material count (max unique within one repeated instance), static world-space bounds, FPS and reciprocal FPS frame estimate. No percentile/GPU profiling or release performance evidence. Shadow/ground toggle, fixed 50/60/70 degree elevations, optional orbit. Screenshot saves full UI; JSON report records camera and choices. Output under user://reports. Linux default typically ~/.local/share/godot/app_userdata/The Tower Asset Studio/reports (XDG_DATA_HOME may change). Screen status shows output path.
Local GLBs: copy trusted self-contained GLB 2.0 to ~/.local/share/godot/app_userdata/The Tower Asset Studio/models, choose Refresh local GLBs and select Source. Up to 100 filenames listed, 32 MiB each, 2000 JSON nodes. Header and URI checks before runtime import, not a complete hostile-file sandbox; only load your own generated models. No external references/data URIs. Original coordinates preserved: fit with zoom, expected ground-centered metre scale. Imported lights/cameras removed. Standalone Blender generator now available in ../blender (see below). No asset file changes from viewer. Full schema/asset validation, semantic catalog, texture/bone stats, sockets, overlays and actual production LOD imports remain later work.
Reports and GLBs are local, never uploaded; branch and committed files are public. No art approval implied. See ../../docs/assets/ASSET_TODO.md (from repo root: docs/assets/ASSET_TODO.md).

## Optional real Blender geometry pipeline (v0.2)
Built-in models remain exploratory placeholders, now with additional bows, ladder, rails, bracing, wheel teeth, machinery and structural details. For actual editable Blender-authored meshes, install a Blender 4.x executable in your home directory (pin and checksum pending) and run from repository root:
```bash
export BLENDER_BIN="/absolute/path/to/blender"
python3 asset_pipeline/blender/build.py
```
This generates 16 candidate GLBs (tower/extraction × A/B/C/D × primitive/industrial), plus editable .blend files in the sibling blender-source folder; default GLBs enter the Studio's local models folder. Select Refresh local GLBs and choose the generated filename. Attack and Work clips are exported from keyed Blender object animation. The viewer never starts Blender itself or modifies gameplay. To make a single asset for fast iteration:
```bash
python3 asset_pipeline/blender/build.py --family tower --style A --tech primitive
```
No Blender needed to use built-in concepts. Models are bevelled modular source meshes and early art studies, not final production designs. Style variation remains limited. Blender runner stages and checks the GLB header, mesh and animation existence, embedded resources and size, then replaces each output atomically; no batch atomicity after promotion starts. Blender version and visual quality not yet accepted. See CI status at repository Actions. No asset files published or auto-committed.

## v0.3 — shared local generated catalog
On the SteamOS runner, the asset branch workflow steamos-model-catalog.yml generates all 16 current Blender candidates and verifies GLB meshes and animations before atomically switching ~/tower-build-cache/catalog/current.json. Files remain on the runner, not published to GitHub. Model and editable .blend checksums are recorded. Identical generator/tool fingerprints reuse the immutable full batch; any generator change rebuilds the current full batch (per-model rebuild optimization later). Existing user://models remains separate. Studio discovers and SHA-256 checks generated GLBs on launch or Refresh models, labels Generated versus Local, and displays count/revision. The desktop launcher already pulls the Studio source; it does not wait for runner jobs or copy models over the network. Both need to run under the same home directory; on a different machine use local generation or later explicit transport. If generation fails before publication, last-good manifest remains. A successful generated-catalog import is separate from aesthetic approval. Current candidates remain exploratory.
Catalog budget: 2 GiB overall generation retention target, 512 MiB max accepted batch, 5 GiB free-space guard plus batch headroom; no automatic deletion. Temporary files can temporarily exceed the accepted batch budget before validation. Review old generations manually only while Studio/runner are stopped; preserve current manifest target. No production-quality artwork or final style approval.
