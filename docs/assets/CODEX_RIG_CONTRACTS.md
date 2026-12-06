# Codex mechanical rig contracts — RS-05a
Use the machine-readable source of truth `asset_pipeline/rig_studio/workspace/rig_contracts.json` before building a new model. This is a structural interchange contract, not a rig generator or a library of Blender actions yet. Do not alter existing production assets to satisfy a draft.
 
## Authoring procedure
1. Select the closest family; if it does not match the asset's mechanics, record a variant rather than forcing the model into a mismatched hierarchy.
2. Start from an editable local Blender source (prefer the verified Scout R2 for quadrupeds); keep mesh segmentation, pivots, bone local axes, weights, UVs and materials appropriate to the actual geometry. Export self-contained GLB with +Y up, -Z forward and meters. Preserve original sources.
3. Bake the named clips as separate actions with stable names. Idle/Move/Work/Blocked are loops when present; one-shots have meaningful start/end poses and must not be repeated automatically. Keep runtime-driven aim/steering/rotor channels separate from baked motion. Tower bases stay stationary.
4. Run the read-only structural validator from the repository checkout (Node 24, no npm install):
 
```sh
node asset_pipeline/rig_studio/workspace/check_rig_contract.mjs quadruped /path/to/candidate.glb
```
 
Exit 0 means required joint names, nearest skin-joint parents and clip names match; 1 means contract mismatch; 2 means invalid input. Extra unique joints and clips are reported, not rejected. This does not validate orientation, units, actual clip loop settings, skin weights, motion, textures or mesh quality. Those need separate asset-specific validation. The CLI accepts local self-contained uncompressed GLBs within the existing 32 MiB workspace limit.
5. Return editable .blend, candidate GLB, exact reference provenance, and a validation receipt (asset identity, source revision, family and variant, structural result, clip duration/loop intent, geometry/material and motion checks). Do not overwrite the approved original or auto-install in game. The owner uses Rig Studio to correct pivot placement and review animation only when necessary.
 
## Families
| Family | Required clips | Status |
|---|---|---|
| quadruped | Idle, Move | Scout reference; structural fixture |
| biped | Idle, Move | Draft convention |
| multiped | Idle, Move | Draft convention |
| wheels | Idle, Move | Draft convention |
| tracked | Idle, Move | Draft convention |
| flying | Idle, Move | Draft convention |
| turret | Idle, Attack | Draft convention |
| industrial | Idle, Work | Draft convention |
| rotary | Idle, Work | Draft convention |
| piston | Idle, Work | Draft convention |
 
Clip names intentionally use Idle/Move, not separate Walk/Run aliases, to match the existing Scout interface. Extra motion variants can be added explicitly later. Names/parentage for quadruped, biped, wheels and turret match existing presets; the other six are provisional design choices. Only Scout has an actual model witness in this pass. No Blender generators, rig binaries or animation templates are created or downloaded here. Next step: parameterized rig construction and reusable clip recipes using these contracts, with actual per-family fixtures.

## RS-05b — Blender starter library
The generator now creates ten editable rest-only armatures and rigid proxy test meshes from the contracts. All dimensions and fixed rest bone axes are provisional, not final hinge directions. For a real asset, remove QA_Proxy_DELETE_BEFORE_ART, fit rest pivots, choose local axes and bind the actual geometry. Prefer the owner Scout R2 source over the generic quadruped. Do not reuse proxies as game models or assume the draft is animation-ready.

On SteamOS the workflow builds privately under $TOWER_BUILD_CACHE/rig-template-library/generations/<generation>/, with current.json selecting the last validated generation. No repository binary assets, no game or Studio installation. To generate a new individual scaled template into a previously nonexistent directory from the checkout:

```bash
source "$HOME/Applications/TowerToolchain/environment.sh"
"$BLENDER_BIN" --background --factory-startup --disable-autoexec --python-exit-code 1 --python asset_pipeline/rig_studio/mechanical_rigs/generate.py -- --family turret --scale 2 --output /tmp/tower-turret-new
````

The exported GLB deliberately has no clips yet; the full RS-05a CLI is expected to report missing required clips. The separate library validator independently checks exported skin names, nearest joint hierarchy, finite inverse bind matrices, exact rigid weight sums and coverage of every bone. It does not test deformed animation, texture quality or actual model contact. Next: add reusable animation recipes on this foundation, then validate native playback.

## RS-05c — Draft animation recipe library
Add `--animated` to the generator invocation to produce separate editable actions/NLA clips and corresponding GLB animation tracks; CI uses `$TOWER_BUILD_CACHE/rig-animation-library` so the verified rest library remains unchanged. Generates the two required clips per family at 30 fps: 2-second Idle, 32-frame quadruped Move, 1-second other Move/Work, 12-frame turret Attack. Idle is deliberately static for fixed machinery. Generic joint-angle walking is an illustrative starting cycle only, not the actual Scout gait or contact-aware IK. Wheels and rotor spin are baked in these examples; do not simultaneously apply runtime spin. Tracked Move is body bob only; belt movement remains procedural. Fixed turret base and aim are not animated by recoil. Optional clips remain deferred. Validator checks named clips, sampled channels, durations, finite values, loop endpoint equivalence, motion and fixed base/aim; native animated playback and deformed proxy checks still pending. No game integration.

## RS-05d — Native quality gate for generated proxy library
Before selecting a newly generated animated library, import each of the ten GLBs independently with pinned Godot 4.7.2. Verify named hierarchy, bound skin, 20 required clips, finite bone transforms, 33 time samples per clip, CPU proxy vertex motion, same-bone rigidity, endpoint continuity (including recoil recovery), horizontal root drift and stationary base/aim. Threshold 0.5 mm for proxy vertex seam, rigidity and root drift; 0.0005 transform component/basis delta for fixed bones. Compute vertices from Godot-imported bind poses and skeleton poses, not GPU rendering. Separate native reports and source hashes enter the generation manifest; previous current pointer stays intact if any probe fails. This is a rigid proxy quality gate, not a general production mesh quality certification, contact/IK or visual approval. Native imported loop flags are not guaranteed by GLB; clip intent remains in contract. No gameplay changes.

## RS-07a — Codex handoff and review
Use `python3 asset_pipeline/rig_studio/codex_handoff.py --cache "$TOWER_BUILD_CACHE" --family turret` (or `all`) on the SteamOS checkout. Resolves the current native-validated draft library, verifies the contract, manifest and chosen .blend/.glb hashes, reports required clips and exact source paths. It is read-only; proxy geometry is not final art. Actual Scout R2 remains preferred for quadrupeds. Retimed Scout at 2x requires 60 FPS matched native import density; default 30 FPS fails strict pose gate. Asset Studio Rig corrections toggle compares exact original with separately retained native-tested pivot/timing/motion fixtures. No candidate is approved for game use.

## RS-07b — General candidate intake
After selecting the exact GLB, run from the assets/development checkout with Node 24 and the local toolchain environment:

```bash
source "$HOME/Applications/TowerToolchain/environment.sh"
python3 asset_pipeline/rig_studio/candidate_intake.py --cache "$TOWER_BUILD_CACHE" --family quadruped --model /absolute/path/model.glb --name scout-next --origin codex
````

For Rig Studio exports use `--origin rig-studio --source-sha256 <original-glb-sha256>`; supply `--bake-fps 60` for the tested 2x timing case (30 default; 120 allowed). Source SHA is declared provenance, not proof of lineage. Asset Studio Candidate inbox lists successful preview-only candidates. Original files untouched. Single-skin GLB, named clips, structural family contract, finite sampled native poses and bounded geometry only; actual mesh deformation, contacts, looping quality and visual/runtime approval remain separate. Maximum 32 immutable entries; no auto deletion. No automatic gameplay integration.

## RS-07b verified / RS-07c desktop submission dialog
All nine workflows at 05ed667 passed; inbox 47619438472 confirmed accepted=3 rejected=2 tamper_hidden=true idempotent=true bake_rates=30,60,120. RS-07c adds Asset Studio v0.43 Submit candidate dialog: explicit file picker, optional original GLB for declared correction provenance, family, bake FPS, validation status and automatic inbox refresh. Fixed Python bridge computes source SHA, derives sanitized ID, invokes existing validator without shell; Node 24 from PATH or exact existing runner toolcache, current Godot executable or configured toolchain. No downloads, no browser server write endpoint, no auto game install. Worker thread keeps main viewer responsive; exit waits for bounded validation. Headless smoke exercises actual dialog worker with real Scout, not graphical file picker; pending CI. Browser exports still saved as GLB then selected in Asset Studio. Actual graphical acceptance, arbitrary asset visual/deformation/contact validation and end-to-end new asset pilot remain outstanding.

## RS-08a — Technical pilot
A new local scripted turret demonstrator exercises the full template → bound mesh → original/retimed GLB → native checks → candidate submission → Asset Studio preview chain. This is engineering validation, not actual Codex execution or approved P11 artwork. Outputs and separate review-cache are retained under `$TOWER_BUILD_CACHE/rig-production-pilot/generations/<generation>/` only after all gates pass. Default user inbox and approved catalogs unchanged.

## RS-08b — Routine production use
The technical pilot passed native validation (run 47620807774). Asset Studio v0.44: Candidate inbox → Technical pilot opens the original and 2× Attack demonstrator independently of your actual candidate list. Export report includes verified source hash, family, clip timings, native and structural receipt, and pilot comparison where applicable. For actual art, use the existing `codex_handoff.py` to locate a draft family, retain editable Blender source and art provenance, fit/bind actual geometry, then submit via CLI or Asset Studio. Rig Studio is an optional correction tool, not a full binding/retargeting replacement. Do not use pilot artwork as a production asset. Additional tool features should be driven by concrete asset production failures rather than speculative expansion.

## Moving enemy clip policy — owner decision
Future locomotion enemy assets require a looping Move animation only. Idle is optional for legacy assets or non-enemy machines sharing the rig family; do not spend time authoring it for ordinary enemies. Attack/Death are optional if actual gameplay requires them. Existing Scout source revisions retain Idle, but new stronger gait export contains Move only. Quadruped, biped, multiped, wheels, tracked, flying draft contracts now require Move only; turret/industrial/rotary/piston policies unchanged. Runtime enemy starts Move, and Scout local preview accepts a Move-only rig. Rebuild/revalidate library and contracts after change.
