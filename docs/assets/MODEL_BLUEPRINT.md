# The Tower — Model Blueprint / Art Production Plan
Status: PROPOSED; owner decision interview and visual evidence required. 2026-12-02.
Authority: GAME_PLAN.md on main; ART_DIRECTION.md, ASSET_PIPELINE.md, ASSET_TODO.md on assets/development. This is an art-only plan, not a new gameplay catalog. Current main roadmap M03.03 in progress. No production art approval, integration or gameplay changes. Owner confirmed improved Studio UI v0.2. Use the standalone Steam Deck Studio to review actual rendered models, not only text.

## 1. Working procedure
1. Agree a small number of shared design decisions, one at a time, with selectable options or a custom answer. Record exact owner decisions as APPROVED, PROPOSED, OPEN, SUPERSEDED or DEFERRED. Recommendations are not approval.
2. Build matched reference models and evaluate at actual game zoom, with the same camera/light/scene across candidates. Keep style options open; do not mass-produce variants before A01-G.
3. After approval, implement one model family at a time, with functional shapes, materials, moving parts, tested GLB, preview icons, LOD and review. Model authoring can combine procedural components, custom meshes, hand refinement and baked textures; generator uniformity is not a quality goal in itself.
4. Review in Studio, revise or approve, then preserve a versioned master and expand the family. Use controlled handoff to main only with gameplay coordination and validation.
5. Maintain asset catalog and this blueprint as gameplay definitions change. Use concept IDs for unapproved types; do not invent stats, progression thresholds, enemies, branches or unlocks. Never equate tech-vocabulary tags with ages or tower branch tiers.

## 2. Decision agenda (one question at a time)
| ID | Topic | Decision to make |
|---|---|---|
| MB-01 | Detail and shape philosophy | Mature stylized vs realism; visual detail and proportions; candidate models first |
| MB-02 | World scale | Miniature vs near-proportional size, relative scale and exaggeration at actual game zoom |
| MB-03 | Geometry identity | Edge treatment, silhouette hierarchy, roof/frame and machinery shape grammar |
| MB-04 | Materials and colors | Shared palette, texture/bake vs vertex colors, finish, material separation and functional accents |
| MB-05 | Lighting and perspective | Matched camera projection/elevation/yaw, ground contact, shadows, day lighting |
| MB-06 | Technological evolution | Coexistence of primitive wood, iron/mechanical, industrial, robotic and futuristic models; no age gates |
| MB-07 | Settlement character | HQ and center identity, extraction vs manufacturing vs storage, placement and terrain cohesion |
| MB-08 | Towers | Readable family silhouettes, bases/weapons, branch additions and nonvisual upgrade handling |
| MB-09 | Enemy identity | Creature/insect vs hostile machinery visual progression, classes, motion and effects; actual roster gameplay-owned |
| MB-10 | Commanders | Starter visual identity, representation (character vs machine vs hybrid), later rarity/mod visual language |
| MB-11 | Environmental assets | Terrain, paths, deposits, vegetation, biome modularity, obstacle readability |
| MB-12 | Animation and VFX | Idle/work/blocked, attack/move/hit/defeat, cadence, clarity, reduced motion, shared FX |
| MB-13 | Icons and thumbnails | Material, tower, building and item imagery; contrast and small-size readability |
| MB-14 | Production standards | LOD and texture/triangle budgets after measurement, source/output provenance, review gates |
| MB-15 | Integration and automation | Approved model delivery/manifest, Git update behavior, versioned local cache, no silent gameplay overrides |
MB-01 through MB-08 APPROVED as design preferences; MB-09 PROVISIONAL (owner-selected machine-first direction); MB-10 APPROVED as a design preference; MB-11 APPROVED as a design preference; MB-12 through MB-15 OPEN. Reference model validation and final art acceptance remain separate. A01-G requires matched comparisons, not merely agreeing a detail preference.

## 3. Model inventory / production batches
This table identifies priorities, not approved new gameplay types. Existing settlement foundation and preview combat are first, expansion after dependencies settle. Confirm current IDs, bounds and allowed upgrades from main before integration. Exact settlement catalog file path not verified in this pass. Main BattleTowerCatalog.cs currently defines starter-projectile (preview) and preview-dual/burn/poison/slow test entries; only starter-projectile is an initial art target, others remain tests. Its current footprint is a 1100 mm square (550 mm half-width); existing concept generator's 2.25m platform is too large for that gameplay footprint without appropriate scaling/redesign. Do not change gameplay footprints to fit prototype art.

| Batch | Model families | Required presentation |
|---|---|---|
| REF | Early projectile/arrow tower, wood extraction, stone mine, HQ, warehouse, enemy scout, terrain/props | Matched A/B/C/D prototypes; primitive and selected later tech samples; distinct topology and recognizable silhouette |
| S01 | Terrain tiles, paths, trees, rock, wood/stone/copper/iron deposits as actual catalog permits | Clear buildable ground, nondepleting deposit appearance, obstacle/selection readability |
| S02 | HQ, Tower Research Center, Commanders Center | Distinct landmarks, related material identity, HQ reuse in battle |
| S03 | Current extraction facilities, raw and crafted warehouses, woodworking workshop | Visible resource-specific function; working/idle/blocked animation; differentiate storehouse contents, preserve footprint/rotation |
| C01 | Starter-projectile tower, HQ battle appearance, current enemy roles and boss placeholders | Muzzle/aim pivot, actual projectile FX, move/hit/defeat, status readability |
| C02 | Approved tower families and branch states | Base identity, explicit primary/secondary branch visual combinations; reuse modules without repetitive silhouettes |
| H01 | Fixed starter commander | Identical across civilizations, no mod cosmetics implying slots; combat and mining representation as approved |
| S04 | Industrial and advanced facilities, power, optional transport, biomes | Moving machinery, coherent mixed-tech neighborhoods, resource/material-specific output |
| C03 | Expanded enemy/tower/boss/commander roster | Distinct roles and late technology, gameplay-confirmed variants |
| UI01 | Resource icons, inventory images, build cards, upgrade and item thumbnails | Matching model language; recognizable at 32/64px, independent of UI labels |
| VFX01 | Shared projectiles, hits, status, shields, exhaust and work effects | Readable, pooled and quality-scalable; no gameplay authority |
Batch names are internal art scheduling, not new game features or ages. Demo: prioritize actual permitted low-tier towers, essential settlement and T1/T2 visuals, fixed starter only, no other collectibles (R-03).

## 4. Per-family model card template
- Stable visual asset ID, display name, authoring source + version + provenance; linked gameplay ID/revision or concept-only flag.
- Purpose and primary silhouette; recognizable profile from elevated game camera, front/side/overhead; shape anchors that persist between variants.
- Physical description: materials, color roles, construction, believable moving mechanisms, key visual focal points and distinct from adjacent families.
- Dimensions: expected gameplay footprint/height/clearance, local forward, ground pivot, required sockets (weapon/muzzle, work, selection, optional FX). Core remains authoritative.
- Variant map: explicit state keys, purchased branches or cosmetic vocabulary tags; silhouette/attachment/material changes; permitted cross paths; no implicit universal tier map.
- Animation list: clip name, relevant state, loop/one-shot, pivot/skeleton, approximate length for preview, effects and fallback; idle/work/blocked or attack/move/hit/defeat only as appropriate.
- Review outputs: editable Blender source, GLB, material/texture metadata, LODs where justified, consistent thumbnail, close/normal/far game-angle views, turntable, action video or Studio review, validator report.
- Acceptance: correct geometry/pivot/clearance, usable visual scale, material consistency, meaningful motion, no clipping, tested import and runtime, reviewed performance/provenance, explicit owner sign-off. Record reviewer, revision and open limitations.
Status flow: CONCEPT -> CANDIDATE -> REVIEW -> REVISE or APPROVED -> INTEGRATION_READY -> INTEGRATED (verified). Owner approval for direction does not automatically approve every model. Approved art can be revised; preserve last accepted version.

## 5. Quality strategy and first reference scene
Choose a modest woodland settlement/battle strip containing a wooden projectile tower, HQ, woodworking/extraction machine, stone mine, storage, enemy and trees/rocks. Build all four styles with meaningful geometry differences: rounded handcrafted, architectural/angular engineering, irregular painterly frontier, bold retro-industrial. Keep all exact layouts and camera/lighting/zoom constant. Show isolated hero model and mixed scene at native 1280x800 and normal/distant game zoom; camera sweep candidates 50/60/70 degrees. Compare primitive vs later technological forms without inventing gameplay upgrades.
Build recognizable realistic-in-function models, not primitives arranged without intent: chamfered or sculpted cohesive masses, convincing joinery, bespoke mechanical parts and material separation; details should serve silhouette or purpose. Use custom authored mesh where templates fail, bake fine detail instead of needless geometry. Do not turn target into photorealism unless owner changes approved stylized goal. Score against ART_DIRECTION.md; report actual evidence and visual deficiencies, not assumed quality. This first reference batch is exploratory and can be thrown away.
Plan ordinary tower 800–2500 triangles as initial hypothesis, not a mandatory maximum; higher quality exceptions measured. Prioritize silhouette, material count, draw calls, clear route and actual Deck frame times over raw polygon count. Exact thresholds pending.

## 6. Delivery and GitHub updates
Keep generated experimental models separate from main. User desktop launcher already fast-forward pulls assets/development, including any tracked model changes, but locally generated GLBs live under user://models and do not regenerate automatically. Studio v0.3 now has a verified local generated catalog with content fingerprints, hashes, immutable generations and atomic manifest selection on the SteamOS runner (run 46934337282); personal user://models remain separate. Cross-machine transport and per-model caching remain open. Git public visibility is not private art storage; review public source/model publication before committing production art, do not assume Git LFS spending. Use the generated catalog on the same machine/home directory, or manual local generation elsewhere. Avoid auto-running a new Blender install or unapproved external downloads from the launcher. No game saves/authority in Studio.

## 7. Decision log
MB-01 APPROVED — owner selected A with a small variation of B and D. Clean stylized primary; selective functional detail and adaptive detail as minor influences. Owner reference: Bloons TD 6 and Bloons City feel, modernized for civilization and mining, particularly the 2.5D presentation and building character. Original art only; do not copy those games' assets. This is a detail preference, not selection of the four art-direction candidates.
MB-02 APPROVED — option B: miniature but slightly more grounded proportions; compact readable buildings with believable relative scale.
MB-03 APPROVED — option B: soft-rounded with stronger structure. Chunky softened forms, defined beams, braces, supports and platforms; visible structural logic for mining and machinery without excessive detail or angular realism.
MB-04 APPROVED — option B: clean colors with subtle textures. Recognizable wood, stone and metal with restrained surface details, clear material separation and a controlled colorful palette. Preserve the clean stylized look from MB-01; surface details should remain secondary to silhouette and functional readability. Exact palette, texture implementation and material budgets remain subject to reference-model review.
MB-05 APPROVED — option B: balanced 2.5D presentation, initial camera elevation 60 degrees above the ground, orthographic projection, soft directional daylight and visible building depth. Preserve battlefield readability, ground contact and adjustable zoom; exact yaw, lighting parameters and final camera tuning remain subject to matched reference-model and gameplay review.
MB-06 APPROVED — option A: gradual additions. Retain the recognizable original structure and family silhouette as individual buildings and towers evolve; add reinforcements, machinery and advanced components progressively rather than using complete transformations. Primitive, mechanical, industrial, robotic and futuristic vocabulary may coexist, without civilization-wide age gates or universal HQ-based tower tier mapping. Exact additions depend on actual gameplay-approved upgrades and reference-model review.
MB-07 APPROVED — option C: cohesive but distinctive settlement architecture. Share construction vocabulary, softened structural geometry and material identity across buildings, while giving each function a recognizable silhouette and visible functional components. Distinguish extraction, storage, manufacturing, research and administrative facilities through form and purpose rather than relying on labels. Specific category colors, motifs and model details remain subject to reference-model review.
MB-08 APPROVED — option C: distinctive modular towers. Preserve unique family silhouettes, reuse structural components where appropriate, and visually add weapons, armor, mechanisms and attachments for approved upgrades. Respect MB-06 additive evolution and gameplay-authoritative branch combinations, footprints and unlocks.
MB-09 PROVISIONAL — option B: machine-first enemy art direction for current development. Owner may decide to experiment with creatures and soldiers in future development stages; do not rule them out, but defer their art exploration until separately reviewed. Initial concepts emphasize recognizable hostile machinery, drones and constructs with clear ground/flying roles and readable movement; exact enemy roster and behavior remain gameplay-owned. No commitment to machine-only final game.
MB-10 APPROVED — option D: mixed commander roster, with humans, robots and specialized machines, each with a recognizable identity and technological background. Preserve the identical civilization-bound starter commander, with no modification slots or transfer/burn eligibility, per the gameplay blueprint. This decision sets visual scope only; individual commander designs, rarity appearance, equipment and mod representation require later review and gameplay confirmation.
MB-11 APPROVED — option C: clean landscape with functional detail. Prioritize simple readable terrain and clear buildable areas; distinguish mineral deposits, vegetation, excavation areas and developed industrial land through recognizable silhouettes and restrained material/detail variation. Maintain the cohesive stylized 2.5D visual language, avoid terrain clutter and preserve gameplay-authoritative placement, collision and obstacle readability. Exact biome selection, terrain geometry and resource placement remain gameplay-owned; no new biome or resource type is approved by this decision.
MB-12 through MB-15 OPEN. No final reference-model acceptance, asset roster or geometry budget chosen. Owner requested interactive selectable choices for future decisions rather than manual letter replies.
Owner feedback: v0.2 UI looks much better; previous models explicitly considered placeholders. Build the blueprint + reference art in parallel before full model production. Keep independent asset branch and gameplay main untouched.
