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
