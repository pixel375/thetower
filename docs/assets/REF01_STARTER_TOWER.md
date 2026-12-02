# REF-01 — starter projectile tower / candidate model card
Status: CANDIDATE — no owner art acceptance or gameplay integration. Two alternatives within the MB-selected direction. Source: asset_pipeline/reference/starter_tower.py, publish.py, probe.gd. Original generated geometry; no third-party mesh or texture. Main BattleTowerCatalog.cs still identifies starter-projectile as a provisional preview with half-width 550 mm (1.10 m square). No gameplay values altered. These are not two gameplay towers or unlock states.

| ID | Concept | Visual intent |
|---|---|---|
| ref01_starter_A | Open timber trestle | Chunky splayed timber legs, bracing, open negative space; raised plank deck on a stone footing |
| ref01_starter_B | Enclosed timber plinth | Compact timber housing, framed corners, inset panel, reinforcement belt; same deck height and stone footing |

Both share the recognizable bent wooden bow/launcher assembly, traverse ring, visible tension strings, timber deck and muted teal/steel accents. Palette is a working hypothesis; subtle material separation via colored timber boards and edge trim, not final textured wood grain. Eight material roles; surface count/triangle complexity and material sharing need review. This pass prioritizes cohesive forms rather than texture noise. Not intended as a replica of another game.

## Technical contract and planned evidence
- Metres, Blender Z-up +Y forward; glTF / Godot Y-up -Z forward. Ground root at center, 1.04 m stone base within 1.10 m gameplay square. Height target 1.15–1.45 m. No collision authority in meshes.
- Sockets: aim_pivot, muzzle_01, selection_anchor. Independent yaw node and recoil_slide; Attack keyed over frames 1–25 at 30 fps, rest is static. No gameplay projectile/hit events. Actual projectile spawns from game adapter later. No separate Idle clip or animated reload in this pass.
- Blender checks evaluated mesh bounds at integer frames 1–25, all-yaw radial envelope for moving subtree, height, grounded pivot. Godot checks sockets, axis, clip movement and transformed mesh AABB at 25 time samples and eight yaw directions. Not a proof of every continuous sub-frame transform or later game adapter.
- CPU Cycles previews: matched 60° ortho / 15° yaw, soft daylight, transparent 512 px close, 384 px normal/far, 64/32 px icon. These are isolated scale comparisons, not final game lighting/zoom or mixed environment screenshots.
- Technical import and preview validation, SHA-256 of GLB/source/reports/previews, immutable reference catalog and cache reuse. Viewer v0.4 selects both and compares actual imported models with synchronized camera and attack clip. Separate original concept catalog preserved.
- Acceptance still requires actual aesthetic review: compare silhouettes at normal/distant zoom; assess appearance of wood, stone and metal; bow/launcher readability, support structure, proportions, visual liveliness and BTD-like miniature feel without copying. Evaluate on Steam Deck/desktop, compare intended gameplay footprint overlay with future scene. No LOD, baked atlas, performance certification, mixed-scene render, grayscale/color-vision evidence or final palette approval yet.

## Local package
Reference catalog at ~/tower-build-cache/reference-catalog, pointer current.json and immutable generations/<generation>/{models,source,previews}. Review in updated Studio or open previews directly from local machine. Per-model report under source/<id>.json. Actual generation and import result must be confirmed before stating files exist. Workflow .github/workflows/steamos-reference.yml; first trigger abbde0eeeadb44fd8196d37d9823bb049704f18c, run 46960694862. All output stays local; no public binaries or renders uploaded. Any future approval identifies exact generation/asset/GLB hash rather than merely A/B.
