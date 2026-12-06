# The Tower — Master asset TODO / independent roadmap
Status: MB-01–15 interview complete; reference model production ready, comparative visual evidence and A01-G OPEN. 2026-12-02.
Branch: assets/development. Gameplay baseline 4ce00e90fe9ef52cb0c752d0ee0f2660fb148572 (M03.02 structural pass 1; native CI pending at reviewed snapshot). GAME_PLAN.md authoritative; M10.01/M10.03 remain gameplay acceptance gates. This ledger tracks assets only. Links: [Art direction](ART_DIRECTION.md), [Pipeline](ASSET_PIPELINE.md). No gameplay file edits or main merge. No automatic approval based on checked planning tasks.

## Operating rules
One bounded pass at a time; start by reading this ledger, art direction, pipeline and latest main gameplay contracts. Record exact commits, actual test results, artifacts (local paths or approved links), untested items and next work. Keep candidate styles and numeric budgets PROPOSED until explicit approval and measured evidence. Review earlier work before extending; do not introduce content, balance, age gates or new simulation mechanics. Preserve public-repo restrictions and no spending. Do not treat AI concepts as meshes. Separate test viewers from release exports; no secrets or public release. If a model family depends on unfinalized gameplay definitions, use concept-only IDs or defer. If art changes gameplay clearance/footprint, stop integration and coordinate with gameplay owner. Keep a decision log here.

## A01 — Art direction and pipeline planning
- [x] A01.01 Review live repo, GAME_PLAN, MASTER_CONCEPT, README, roadmap, TODO, project settings, native CI, M03 entry and third-party register.
- [x] A01.02 Document four distinct style hypotheses, comparison palette, shape language and tech evolution without ages.
- [x] A01.03 Document proposed Blender generation/export, validation, renderer and preview architecture.
- [x] A01.04 Define isolated branch and viewer/CI plan with integration restrictions, provenance and performance hypotheses.
- [x] A01.05 Establish asset-only master TODO and decision gates.
- [ ] A01.06 Build minimum reusable candidate generators and neutral comparison recipes; this is reversible exploration, no production selection.
- [ ] A01.07 Produce actual matched Blender meshes and render focused variations within the approved MB direction for HQ, early tower, extraction, mine, storage, enemy and mixed-tech scene; compare camera elevation/yaw, small thumbnails, grayscale, color-vision and path readability. Record actual visual evidence.
- [ ] A01.08 Owner reviews concepts and selects/rejects/refines direction; record exact choice. If none selected, revise candidates and repeat.
- [ ] A01-G Art direction approval gate. No production art, style bible lock or gameplay integration until explicit approval. A02 exploratory tooling can overlap A01.06–07 without committing to a visual style.

## A02 — Reusable pipeline foundation
- [ ] Pin Blender LTS exact patch and SHA256 for supported platforms, confirm CLI/export API, Godot matching main, tool version discovery and clean installations.
- [ ] Establish asset_pipeline/ with scoped ignores, standard-library CLI (list, generate, preview, validate, clean/dry-run), JSON schema/recipes, version/seed/cache contract, output staging and error reporting.
- [ ] Implement reusable primitive/chamfer/roof/frame/pipe/gear/bolt builders; palette/atlas material library; deterministic naming, pivots and socket conventions.
- [ ] Implement GLB export, Blender source inspection, provenance and manifest, independent semantic repeatability tests, path and malformed input checks.
- [ ] Validate axes, ground pivot, sockets, scale, transform, bounds, materials, texture references, evaluated triangles and animations on asymmetric golden fixture.
- [ ] Implement standard camera/lighting, previews and contact sheets; CPU rendering feasibility, Godot screenshot comparison, thumbnails.
- [ ] Set up path-filtered low-cost asset CI on separate branch with no native workflow changes; verify actual execution, negative tests and timeout/failure behavior.
- [ ] A02-G clean reproducible generation and import, no gameplay changes, measured output and errors documented.

## A03 — Internal asset viewer and performance lab
- [ ] Standalone Godot project, local catalog and read-only GLB scene preview with search and filters.
- [ ] Comparison mode, fixed camera presets plus inspection orbit, zoom/terrain/light/shadow/quality toggles.
- [ ] Display LOD, bounds/footprint/socket markers, triangle/surface/texture statistics and provenance.
- [ ] Animation clip playback, idle/work/off/attack loop testing, pause and 1x/2x/4x visual speeds, color-vision/readability.
- [ ] Local screenshot and JSON report export, no runtime leakage, no game save/network integration.
- [ ] Stress fixture for repeated assets, spatial batching and distance optimization; compare Compatibility vs alternatives only in isolated viewer.
- [ ] A03-G actual viewer screenshots, import smoke, meaningful desktop/Deck metrics or explicit hardware blocker.

## A04 — Starter settlement art (after A01-G/A02-G)
- [ ] Confirm current M02 IDs/footprints, selection and deposit relationships; produce dependency inventory with gameplay branch.
- [ ] Original terrain, paths, vegetation, rocks, resource deposits, protected resource visuals.
- [ ] HQ, Tower Research Center, Commanders Center; shared silhouettes/materials but distinct identities.
- [ ] Early extraction facilities, raw/crafted warehouses, woodworking workshop; confirm exact current catalog, no unapproved buildings.
- [ ] Work/idle/blocked states, building previews, icons, rotation/ground-contact/footprint validation.
- [ ] Settlement comparison scene, wide overview and selection clarity; confirm integration plan, actual model review.
- [ ] A04-G approved asset-only handoff, gameplay-side import and native tests only after explicit integration coordination.

## A05 — Starter combat art (after A01-G/A02-G)
- [ ] Confirm M03 tower/enemy/HQ contracts, terrain and route clearance; provisional starter projectile/arrow model aligned with approved roster when available.
- [ ] Common tower base and aim sockets, enemy prototypes, HQ matching settlement identity, projectiles/impact and range visuals.
- [ ] Modular branch visual states and cross-path attachment policy, no universal HQ tier map (I-06 revision); defer final recipes to gameplay decisions.
- [ ] Starter commander (identical, civilization-bound, zero mods), animation and icon review; other commanders deferred.
- [ ] Render early expedition at zoom, selection and combat stress; confirm model variants and actual state-to-art mapping.
- [ ] A05-G coordinated visual handoff to latest main, native builds, readability and simulation regression, owner approval.

## A06 — Expansion and technology progression
- [ ] Expand materials and modular families for mechanical/industrial/electric/robotic/futuristic content as M05–M08 catalogs stabilize.
- [ ] Biomes, land expansion props, machinery, factories, optional transport art and state animations; no mandatory logistics/ages.
- [ ] Tower-specific and branch-specific approved variants, mixed primary/secondary path visuals, commanders and boss/enemy silhouettes.
- [ ] Resource icons, item/chest/mod visual identity only when approved, demo allowlist and unavailable UI thumbnails without implying access.
- [ ] Palette and model coherence audits across old/new coexisting technology, preserve useful early families.
- [ ] A06-G full required catalog, no missing variants, tested fallbacks only in development.

## A07 — Optimization, commercial quality and delivery
- [ ] Benchmark representative and stress scenes on actual Deck/desktop; ordinary target 60 FPS, exceptional 30 FPS provisional; profile draw calls, frame times, memory, thermals and scaling.
- [ ] Tune LODs/instancing/mesh surfaces/shadows/particles/animations based on results, maintain readability and deterministic gameplay.
- [ ] Production manifest and provenance/notice review; ensure no tools, raw drafts, test assets, loose gameplay overrides or debug UI ship.
- [ ] Review demo art scope and actual screenshots; revisit public repo visibility before commercial-ready assets; no public marketing or release without separate approval.
- [ ] M10 visual and performance QC evidence, owner acceptance, integration PR review and native tests, release audit.
- [ ] A07-G production art accepted; no unsupported performance or license claims.

## Decision log
- A-ART-01 (DIRECTION APPROVED / reference acceptance OPEN): MB-01–15 chosen, MB-09 provisional; four historical candidates are no longer mandatory.
- A-ART-02 (DIRECTION APPROVED / tuning OPEN): MB-05 60-degree orthographic soft daylight, adjustable zoom.
- A-ART-03 (DIRECTION APPROVED / final standards OPEN): MB-03/04/12 shape, texture and animation decisions; exact palette/technical tuning remains open.
- A-TECH-01 (PROPOSED): Blender LTS, GLB and Godot standalone viewer; exact pin/API and renderer feasibility untested.
- A-TECH-02 (PROPOSED): asset budgets and performance scenarios are hypotheses, not gameplay limits.
- A-WORK-01 (working isolation decision): separate branch chosen to avoid collisions with gameplay development. Main unchanged by asset pass. Owner may change integration strategy.
- A-LEGAL-01 (OPEN): provenance and commercial review; repository is public and branch isolation is not privacy.
- A-DEPEND-01 (OPEN): tower-specific unlock balancing, branch states and final catalog depend on gameplay decisions.

## Handoff
Current handoff: see MODEL_PRODUCTION_ROADMAP.md; next REF-01 actual starter-projectile reference model and preview fixture. Historical evidence below retained; no production model accepted yet.

## A03 early viewer pass — 2026-12-02 (owner authorized standalone Deck studio)
- [x] Create independent Godot 4.7.2 GDScript project at asset_pipeline/viewer; no gameplay project changes.
- [x] Implement seven provisional built-in 3D concept families, four preliminary palettes, five vocabulary states, three detail settings; two-view comparison, shared camera/zoom, ground/shadow toggles, basic moving parts and visual-only 25/100 instance stress fixture.
- [x] Implement trusted local GLB selection, limited header/URI/node checks, runtime import and clip selection; local JSON/screenshot capture and approximate static mesh statistics.
- [x] Add SteamOS fullscreen/window/smoke/update launcher and instructions for separate checkout.
- [ ] Verify actual headless smoke, runtime screenshots, local GLB fixture, Deck controls, layout and profiling. No runtime execution in current container (Godot unavailable).
- [ ] Expand style geometry and Blender output; built-in concepts are not the required A01.07 Blender comparison or final art.
- [ ] Complete semantic catalog, search, imported LOD/texture/bone/socket validation, visual overlay and optimized stress profiling.
- Evidence: source commits through 18c7cd440b7fbb24e8e2ab7c7a5ddbeaa3b9ddb8; source code only until CI/hardware evidence. Separate path-filtered Linux headless workflow planned in same pass. Do not mark A01-G/A02-G/A03-G accepted. Main remains independent. No exported app binary.

## A03/A02 v0.2 — owner Deck feedback and next update
Owner confirmed v0.1 launches on Deck; reported trigger clicks also zooming, limited actions and unacceptable placeholder geometry. Baseline v0.1 headless passed at cb097c7c (run 46861750604).
- [x] Remove raw controller axis polling and global hotkeys; use explicit focused GUI controls, viewport-only mouse wheel and optional right drag. Scrollable focus-following sidebars; family filter, Fit/rotate, three lighting choices.
- [x] Add family-specific procedural action preview (tower attack/aim, extraction work/blocked, enemy move/attack/hit/defeat, collect and upgrade preview), replay/pause and visual effects. Imported clip restart and Work loop.
- [x] Enhance built-in provisional meshes with curved segmented bow, ladder, braces, wheel teeth, rails, vents and other functional details. Still exploratory, not accepted production art.
- [x] Add initial Blender 4.x Python generator and stdlib CLI, four styles × two families × two technology states; bevel modifiers, editable .blend, keyed attack/work, GLB export and structural validation; local output selectable in Studio. No automatic install or external upload. Exact Blender pin and full visual comparison pending.
- [x] Isolated Blender CI workflow with no game workflow change; check actual status before accepting.
- Godot source smoke passed at cdd1fd85 (run 46928774074), 926421ea (46928854367) and 16868572 (46929086628) with 420 configurations and attack/trigger-isolation fixture. Additional work/filter/idle regression at 3d594af5: []. Blender export workflow at f885eb29: []. Empty status means not confirmed, not pass. No physical Deck control retest or model screenshots from this environment.
- Next: confirm latest CI/Blender export, owner recheck Deck input, improve animation fidelity and source/import comparison, generate actual richer artist-reviewed models across all seven families, iterate silhouettes and candidate geometries rather than only palettes. Art gate still open. No gameplay change.

## Model blueprint kickoff (owner asked how to proceed)
- [x] Establish [MODEL_BLUEPRINT.md](MODEL_BLUEPRINT.md): model-specific MB-01–15 decision agenda, reference batch, inventory and per-family card template, visual review and integration workflow. All model decisions remain open. Do not treat plan as owner acceptance.
- [x] Confirm v0.2 latest work/filter/idle regression CI passed at 3d594af5, run 46929212211. Owner reported much better UI; no explicit art approval.
- [x] Diagnose prior Blender CI failure at f885eb29, run 46929136115: Ubuntu Blender 4.0.2 GLTF exporter missing NumPy; weighted normals also warned about Auto Smooth. Added python3-numpy runner dependency and guarded legacy auto-smooth property. Fix revision c24c1ded, status at this check: []. Do not count export validation as complete until success and inspect logs. No production-quality models made in this pass.
- [x] MB-01–15 owner preference interview complete (MB-09 provisional); next create matched reference models and compare at actual game zoom. First art target is proposed primitive projectile/arrow tower, then HQ/extraction and mixed scene; retain alternate candidates. Actual gameplay footprint 1100 mm square for current starter-projectile preview, not existing 2.25m Blender base; redesign/scale before integration, do not change gameplay.
- [x] Same-machine versioned generated model catalog sync implemented and verified; launcher updates Studio source, runner separately generates assets. Cross-machine transport remains open.
- [ ] Complete actual Blender export and imported runtime/visual checks, reference scene, approval and later production gate.

## SteamOS workstation setup
- [x] Confirm diagnostic run 46933485984 / 68a6ab81 passed (owner also confirmed). Prior probe showed SteamOS, 12 threads, 15.5 GiB RAM, 33 GB available at that time, Blender 4.5.1 GLB export, cache read/write; Godot subsequently provisioned and headless probe passed.
- [x] Provisioning script asset_pipeline/steamos/provision.sh and dedicated branch-only workflow .github/workflows/steamos-toolchain.yml committed. Uses pinned main game snapshot bad3c6972, Microsoft SDK metadata + SHA-512, pinned Godot .NET and template SHA-256, persistent toolchain/cache, isolated XDG directories, no sudo. See [workstation guide](STEAMOS_WORKSTATION.md).
- [x] Confirm actual full setup execution at d1ea12bc (assets/steamos-toolchain status), including real animated Blender GLB import, Studio checks, .NET/core and native Linux export. Verified successful run 46933762255: setup, two animated candidates, Studio 420 checks, GLB import, game core checks, editor and native Linux export smoke all passed. FFmpeg and Podman available; PHP/Docker/pwsh absent. 30G free at completion.
- [ ] Dedicated label, private repository / runner isolation before routine migration, cache bounds and generated model sync. Windows and PHP/MariaDB experiments remain hosted. Main native workflow unchanged.

## SteamOS local asset catalog / Studio v0.3
- [x] Add immutable local Blender catalog generations keyed by generator/tool fingerprint, GLB and source hashes, validated 16-entry manifest, import probe, atomic current.json selection and cache reuse. Separate user models and gameplay files; no binaries committed. Initial budget 2 GiB retained generations, accepted batch <=512 MiB, 5 GiB free plus batch headroom. No automatic deletion.
- [x] Studio v0.3 discovers and verifies generated models on same home directory, displays count and revision, allows refresh, preserves personal GLBs.
- [x] Branch-only SteamOS generation workflow triggers on generator/Studio changes, tests actual catalog import, reuse and viewer smoke. Source commit 872c9e58, status at this check: [{"context":"assets/steamos-catalog","state":"success","target_url":"https://github.com/pixel375/thetower/actions/runs/46934337282"}]. Hosted Studio smoke at a5d42980: [{"context":"assets/studio-smoke","state":"success","target_url":"https://github.com/pixel375/thetower/actions/runs/46934321974"}]. Empty status means unconfirmed. No production art approval or gameplay change.
- [x] Catalog workflow execution verified: run 46934337282, all 16 Blender GLBs generated and imported with animations, content cache hit, Studio catalog import and 420-configuration regression passed. Catalog 16M; initial generation about 9 seconds, cached verification about 0.15 seconds on this runner. This is pipeline evidence, not visual approval.
- [ ] Deck visual inspection and aesthetic acceptance. Full batch rebuild on generator changes; per-model caching, graphical previews, final art and cross-machine transport are still open. Keep main CI unchanged until private/isolation decision.
- MB-01–15 decision interview now complete; see latest handoff below. Exploratory generator results remain unapproved art.

## MB interview closure — 2026-12-02
- [x] All 15 owner choices recorded in MODEL_BLUEPRINT.md, 14 approved direction preferences and MB-09 provisional machine-first. MB-15 C automatic candidate pipeline with explicit exact-revision approval before integration.
- [x] Reconcile ART_DIRECTION.md, ASSET_PIPELINE.md, and roadmap with decisions; preserve historical candidate palettes as research, not required four-way variants. Main snapshot 69091f1c; starter-projectile still provisional 1.10 m square footprint. No gameplay change.
- [x] Create [MODEL_PRODUCTION_ROADMAP.md](MODEL_PRODUCTION_ROADMAP.md) with REF-01–05, model brief, QA and approval contract.
- [ ] REF-01: actual starter projectile tower Blender reference alternatives, pivot/socket/animated envelope validation, model-derived thumbnails and matched visual evidence. No reference model authored in this documentation pass. Next after REF-01 review: extraction and stone mine.
- [ ] A01-G visual direction acceptance, actual Deck visual performance, approval ledger implementation and coordinated integration still open. No unapproved assets into main.

## REF-01 development pass 1
- [x] Author two original starter projectile reference designs, open trestle and enclosed plinth, with common curved launcher and animated recoil, grounded 1.04 m base for 1.10 m preview footprint. See [model card](REF01_STARTER_TOWER.md). Geometry, palette and height are candidate hypotheses; no owner model approval.
- [x] Add evaluated Blender bounds and all-yaw radial envelope validation, imported Godot sockets/axes/Attack motion and sampled yaw envelope validation, CPU Cycles 512/384/64/32 px matched previews and local immutable reference catalog with source/model/report/preview hashes and retention guards.
- [x] Studio v0.4 adds separate REF-01 A/B entries, actual imported side-by-side comparison, shared camera and synchronized clip controls; existing exploratory 16-model catalog unchanged. Existing SteamOS catalog regression passed run 46960646137; hosted Studio smoke at bd0b7685 canceled (not a pass).
- [x] Initial REF-01 run 46960694862 failed before generation: Blender Object has no parent_recursive property; corrected to supported aim.children_recursive membership in d60af5b5. Last-good catalogs unaffected. 
- [x] Verified corrected run 46960918075 / job 143748374025: two generated 1,636-triangle models, editable .blend, five previews each, imported sockets and motion, sampled animated envelope, local cache hit, Studio actual A/B comparison and 420 regressions passed. See REF01_STARTER_TOWER.md for exact model hashes and generation. No gameplay changes.
- [ ] Owner review REF-01 candidates A/B (or revise both); no visual quality certification, no production approval. Texture refinement, draw-call/material optimization, LOD, mixed scene and Deck profiling remain open. Next REF-02 extraction and mine after feedback.

## REF-01 development pass 2 — smoother stylized refinement
- [x] Record owner feedback: on right track but too low-poly. Refine both candidates rather than approve. Working target 2,000–5,000 triangles/tower, 3,000–7,000/building, 5,000–12,000/landmark; provisional, not hard caps.
- [x] Rounded geometry, smoothed curved limbs, five original packed 256px texture roles, timber/stone construction details, polished recoil. SteamOS run 46962813997 passed; actual A 6740 triangles/51 meshes, B 6932/55; both same 1.04 m base inside 1.10 m footprint. Exceeds revised guideline; retain for review, optimize after visual feedback. Exact hashes and generation in REF01_STARTER_TOWER.md.
- [x] Studio v0.5 compares current model against original V1, preserved via exact SHA-256 snapshot. SteamOS run 46963073839 passed actual embedded texture and original comparison checks. Legacy catalog and hosted Studio regression also passed at 00a3d9e7.
- [x] Owner accepts REF-01 revision 2 as first-version style baseline: “That's better and will do for the first version. Proceed with the same style”. No tower alternative chosen, no production integration approval. Exact snapshot retained; see REF01_STARTER_TOWER.md.

## REF-02 development pass 1 — extraction facilities
- [x] Verify live core settlement contracts: lumber and quarry, one tile adjacent to matching protected deposit. Normalize art to one unit/tile; runtime scale/orientation to verify before integration.
- [x] Original rounded timber harvesting station and stone quarry with shared REF-01 packed textures and distinct work mechanisms, compact static and moving mesh groups by material while preserving editable source.
- [x] Native run 46977306087 / job 143808294726 passed generation, five previews each, all sampled animated bounds, imported sockets/work loop, texture and cache checks, Studio v0.6 actual A/B and three visual states. Lumber 4512 tris / 9 meshes; quarry 3860 tris / 10 meshes. See REF02_EXTRACTION.md for exact hashes.
- [ ] Owner visual review of both extraction candidates; final runtime integration, scale mapping, LOD, draw-call/performance profiling and mixed scene remain open. REF-03 HQ and warehouse next. No gameplay changes.

## REF-02 development pass 2 — visual redesign and idle motion
- [x] Record owner rejection of blocky R1 models; no approval. Rebuild both from continuous shaped timber/stone/machine forms in accepted style; retain old generation.
- [x] New geometry: curved laminated logging portal, hoist/wheel and articulated log sled; sculpted quarry rock face, arched frame, vertical shaped stamp ram, moving drive/counterweight, curved chute. Editable source and compact grouped export.
- [x] Author three independent looping clips (Idle, Work, Blocked) on three controls per model, replace frozen preview poses in Studio v0.7. Future settlement machinery should have subtle meaningful idle motion unless a justified static asset. Existing tower R2 accepted baseline remains unchanged; tower idle improvement separately queued.
- [x] Native run 46979676631 / job 143816898563 verified generation, all six authored state loops/18 control motions, footprint and seams, texture/preview hashes, cache and Studio advancement. Corrected earlier obsolete rotation assumption, GDScript inference and quarry peak-to-peak stroke metric (no animation change). R2 lumber 5912 tris / 15 exported meshes, quarry 5548 / 12; see REF02_EXTRACTION.md for exact hashes. Existing REF-01 smoke passed separately run 46979375454.
- [ ] Owner visual review of redesigned extraction models; no final art approval or gameplay changes; LOD and real graphical performance open. REF-03 deferred until REF-02 visual direction acceptable.

## REF-02 R3 / REF-03 development pass
- [x] Owner requests richer colors and textures, direct continuation to REF-03. Update R3 material library; 512px original color/normal maps, stronger grain/mineral detail, continuous swept-member UVs; retain REF-02 geometry and animation.
- [x] REF-02 R3 verified run 46982239441, exact hashes in REF02_EXTRACTION.md; original snapshots preserved. Visual review remains open.
- [x] Author REF-03 2x2 HQ and 1x1 raw warehouse (live StartingRegion.cs/SettlementSession.cs contracts), distinct architecture and two idle controls each, separate local catalog, Studio v0.8 comparison. See REF03_LANDMARKS.md.
- [x] Native REF-03 run 46982738347 / job 143828032817 passed both imports, two independently moving idle controls/model, sampled animated bounds, ten embedded texture images/model, previews, cache reuse and Studio comparison. HQ 5400 triangles/10 meshes, raw warehouse 5024/11. Exact hashes in REF03_LANDMARKS.md.
- [ ] Review REF-02 R3 materials and REF-03 models. Next REF-04 machine scout, terrain, vegetation and resource deposits; mixed-scene reference. No main edits, production approval, runtime scale mapping or measured graphical performance.

## Global art revision — owner screenshot review
- [x] Owner requests all current refs revised: dislike line-heavy textures, square inset planes and overall generated look. Record screenshot evidence and candidate corrective approach in GLOBAL_ART_POLISH.md.
- [x] Replace striped textures and normal maps with low-gradient 512px painted color patches, natural palette, integrated contextual foundations; REF-01 R3, REF-02 R4, REF-03 R2. HQ/warehouse broad modeled roof shakes. Preserve previous snapshots and animation clips; no gameplay changes.
- [x] SteamOS verified all six models: REF-01 run 46985562075 (initial shared import-path failure fixed), REF-02 run 46985135008, REF-03 run 46985141924. Actual metrics, hashes and generation IDs in GLOBAL_ART_POLISH.md. Studio v0.9 neutral lighting, 4x MSAA, texture filtering, smoke passed. Additional extraction/landmark reruns after import path fix are regression checks.
- [ ] Owner visual review of all six revised assets using Studio direct screenshot where practical. A01-G, graphical Deck profiling, tower idle animation, final integration still open. REF-04 paused until revised visual direction is acceptable.

## REF-04 development pass 1
- [x] Owner accepts current global REF01–03 appearance for now and authorizes next reference pass. No final art approval or main integration.
- [x] Nine REF04 model generators, independent local catalog, actual scout Idle/Move loops, static flush terrain, vegetation/rock and wood/stone/copper/iron deposits. Concept-only scout sizing, no gameplay changes.
- [x] Studio v0.10 source entries and illustrative mixed-world review, 7x5 terrain strip and prior actual reference assets. See REF04_ENVIRONMENT.md.
- [ ] Confirm latest native generation, import and Studio mixed-world smoke; record actual metrics/hashes. Owner visual review and REF05 next; A01-G and actual graphical profiling still open.

## REF04 delivery repair
- [x] Diagnose first REF04 delivery failure: Blender completed all nine designs, Godot probe timed out before atomic publication; correct typed state construction and expose failure diagnostics.
- [x] Studio v0.11 defaults to reference models, filters obsolete generated concepts. Disable automatic old concept generation; scoped idempotent removal script, runner cleanup and desktop startup cleanup. Preserve all REF snapshots and other local models.
- [x] Verified native REF04 run 46992200948 / job 143861997745: nine imports, scout loops, cache, mixed world 238 meshes and Studio smoke. Cleanup run 46992200944 / job 143862348570 removed 2 old generations, 67 files, 31,436,321 bytes; second pass zero. Reference generations preserved. Latest launcher and Studio smoke verified 46992351969. Owner visual review/REF05 next.

## REF-05 — additive progression and prototype acceptance
Owner confirmed REF-04 acceptable for now but substantial changes required before release. Four art-only candidates: mechanical/industrial tower and mechanical/industrial lumber; same original silhouettes, footprints, appended hardware and actual animation loops. Native pipeline produces four GLBs, editable Blender source, five standard previews and eight grayscale/color-vision icon variants per model. Studio v0.12 compares each mechanical asset to the earlier reference and industrial to mechanical. No new gameplay unlock assignments. See REF05_EVOLUTION.md. [x] REF05 model generation/hash evidence in REF05_EVOLUTION.md; corrected native Studio comparison run 46994849638 and hosted Studio run 46994849472 passed; inventory run 46995011830 passed all 19. [ ] Continue A02/A03 hardening and subsequent prototype asset batches after technical verification; A01-G final visual approval, production approval ledger, actual Deck profiling and substantial pre-release visual overhaul remain open.

## A02/A03 hardening pass 1
- [x] Confirm prior REF05 and inventory runs complete; 19 current references and offline icon board delivered.
- [x] Add strict bounded GLB structural inspection (embedded chunks/buffer lengths, accessors, triangle primitives, node tree, animation references, no external resources or camera/light payloads). Report actual exported vertices, surfaces, nodes and embedded images. Not an untrusted asset sandbox or exhaustive glTF conformance validator.
- [x] Add immutable exact-revision prototype snapshots and explicit local review-event CLI with stale-revision rejection, source/GLB hash matching and fail-closed conflicting decisions. No release approval operation and no automatic acceptance events; previous general owner feedback stays in documentation. All art remains candidate-only until exact prototype review; commercial polish remains mandatory.
- [x] Add 16 synthetic positive/negative regression cases and integrate them with actual native inventory/ledger checks. Native run 46995581802 / job 143873940993 passed all 16 cases and actual 19-asset audit/ledger.
- [x] Verified immutable snapshot 495d0b1c611c1574a11b001d089fc371e877a3e9db8e8c629dd2b4ff7130f49f, 19 assets, zero individual approval events, release_ready=false.
- [ ] Next per-asset caching, unified recipe metadata, Studio performance lab/LOD and expanded settlement prototype batch; final approval and handoff remain gated. No main edits.

## REF-05 R2 — major upgrade redesign
- [x] Record owner rejection of cosmetic-only progression and revise MB-06 interpretation: family identity, not immutable geometry.
- [x] Rebuild mechanical/industrial tower and lumber structures with prominent silhouette, architectural and material changes; preserve placement bounds and existing state clips/sockets.
- [x] Screen actual adjacent-stage 32/64 px renders using silhouette XOR and grayscale tonal delta, including earlier starter models. Record baseline generation hashes; require minimum 64px differences before publication. Human gameplay-distance review remains mandatory.
- [x] First R2 run rejected starter/mechanical tower shape; revised native run 46996900152 passed all four readability pairs, all state clips and Studio comparison. See REF05_EVOLUTION.md.
- [x] Resume A02/A03: pilot verified per-asset cache in REF05, initial native run 47000368741 reference job passed and stored four model bundles. Cache reuses only unchanged recipe/tool inputs; full validation before publishing.
- [x] Native 47000516617 passed: restored four REF05 model bundles without re-rendering, revalidated and compared every cached artifact hash; Studio comparison, 19-asset inventory and exact revision snapshot d3897fad0dceea219d818fc8820555f7a3862e87c04ecbf8f2480326fdde2fc2 passed. Native 47000410598 passed 21 synthetic tests. Zero review events, release_ready=false.
- [x] Universal per-model caching across REF01–05 with common recipe metadata and verified seeding from current art. Individual SteamOS runs 47003282223, 47003288266, 47003293472, 47003300516, 47003323809 passed; 15 seeded and four cache hits, no re-rendering. Consolidated 47003415339 passed all 19 byte-for-byte restores, 21 synthetic tests, full Studio checks and inventory/ledger refresh.
- [ ] A03 graphical performance laboratory and LOD implementation; expanded settlement assets after that. No main edits or release approval.

## A03 performance lab pass 1
- [x] Final universal cache rerun 47003449387 completed successfully; 19 assets, all reference comparisons and 420 Studio checks passed.
- [x] Studio v0.13 Performance lab: actual hash-checked mixed reference populations of 100/300/1000, window resolution choices, shadows/animation switches, report frame-time percentiles, render counters, build time and memory, record renderer/adapter/CPU and actual window/viewport. Headless mode explicitly nulls graphics metrics.
- [ ] Verify native lab smoke run 47005340216; initial intermediate commits may have incomplete dependencies (checker added after initial workflow). No graphical performance measurement claimed. User-operated graphical run from Studio, no remote desktop takeover. See A03_PERFORMANCE_LAB.md.
- [ ] LOD prototypes and additional workloads/quality presets after lab smoke passes; expanded settlement assets later. No changes to artwork or gameplay.

## A03 performance optimization pass 2
- [x] Headless lab 47005340216 passed; first user graphical benchmark supplied. Record aggregate baseline and resolution mismatch in A03_PERFORMANCE_LAB.md.
- [x] Fixed-size offscreen viewport, original vs static MultiMesh rendering modes, conservative moving hierarchy exclusion, exact asset identity and unique local reports. Studio v0.14.
- [ ] Confirm 47008160259 and both-mode headless population parity. Actual GPU/visual comparison requires user-operated repeat of both modes at the same target and settings; no measured improvement yet.
- [ ] LOD generation/validation and distance-based selection; animation/shadow optimization and separate workloads. No art changes or gameplay integration.

## A03 LOD pilot
- [x] Verify revision 2 native batch parity 47008160259 and record owner graphical benchmark results (static batching median FPS equivalents +56.8/62.4/71.8%); fixed resolution confirmed.
- [x] Implement actual Blender decimation of six benchmark refs into 12 separate LOD candidates, exact original animation/node/material tables, strict geometry validation and source-bound catalog. Studio v0.15 lab selects LOD0/1/2 independently of batching and records exact hashes.
- [ ] Verify native runs 47016020109 and 47016140125; fix generation/import or workload parity issues, record achieved triangles and source identity. No graphics improvement claim before owner graphical retest. No production approvals.
- [ ] Screen visually at gameplay zoom, implement automatic projected-size LOD/hysteresis, spatial batching, animation/shadow optimization and extend remaining assets. Continue expanded settlement assets afterwards.

## Owner-directed playtest-first priority — supersedes previous sequencing
- [x] LOD native generation and lab parity runs 47016020109 and 47016140125 succeeded; no further optimization required for prototype progress.
- [ ] A04 remaining playable settlement assets; start with tower-research and commanders (2x2 each, live StartingRegion.cs blob 1782cb888c8c6e9d9775a7aa1fb03bd27efe0323). Continue extraction and processing families by verifying current gameplay definitions.
- [ ] A05 combat coverage: heavy-ballista, slowing-tower, anti-air-tower and fixed starter-commander (live BattleTowerCatalog.cs and StarterCommander.cs); verify actual enemy roster and make missing enemy/boss variants and effects. Separate preview-only combat IDs from required playtest roster.
- [ ] Coordinate explicit prototype-only art handoff with main development, including actual placement, animation, game launch and playable loop testing. Prototype artwork need not pass commercial-art approval to be considered for a separately authorized prototype build; no automatic main merge. Commercial release approval stays separate.
- [ ] Defer automatic LOD switching, dynamic instancing, further graphics presets, adaptive shadows, fine-grained profiling and cosmetic overhaul until after initial playable coverage unless a real playtest blocker arises. Maintain basic model integrity and animation checks.

## Accelerated production — V0.2 inventory
- [x] Preserve owner's proposed 34-section inventory in MASTER_CONTENT_ASSET_LIST_V0.2.md; reserve unknown/TBD sections and do not infer gameplay mechanics.
- [x] Plan kit-based P0–P6 coverage in ACCELERATED_ASSET_PRODUCTION.md; pause new graphics configuration and benchmark work.
- [x] A04 civic models validated in run 47020557929; published local catalog and Studio preview.
- [ ] P0: re-read current main roster; map existing candidates, identify missing implemented entities, produce next coherent asset batches, coordinate first prototype handoff with gameplay development. No waiting for all future proposed content.
- [ ] P1–P5 broad base coverage, shared recipes for models/icons/projectiles/effects/audio. P6 refinement after playtests and design decisions. No per-tier variant explosion or commercial approval inferred.

## P0 accelerated batch 01 — combat compatibility
- [x] Re-read live BattleTowerCatalog.cs; all 8 missing IDs have 0.55 m half-width. Starter projectile already represented by REF01.
- [x] Build one shared-kit batch of 8 candidates: heavy-ballista, slowing-tower, anti-air-tower, starter-commander, preview-dual, preview-burn, preview-poison, preview-slow. Four preview-only IDs remain separate from permanent roster. Lightweight normal/icon previews; no extra graphics work.
- [ ] Confirm SteamOS run 47036537270 generation, animation/footprint validation and Studio v0.17 discovery. Candidates not yet verified or integrated.
- [ ] Identify remaining live settlement and enemy model coverage, then deliver the next batch. Coordinate explicit playable prototype integration; no automatic main merge.

First native run 47036537270 failed on Blender Object.parent_recursive (not present in 4.5.1). Fixed by checking aim.children_recursive; source .blend now saved at Idle rest. Corrected run 47036650713 queued at last check; do not claim publication until validated.

## P0 batch 02 — settlement and enemies
- [x] Batch 01 corrected run 47036650713 passed all eight models, import/motion/socket checks and Studio. Owner considers models ugly low-poly placeholders; V2 substantial redesign mandatory, not final art.
- [x] Live roster verified: four missing 1x1 settlement types and five missing enemy IDs. Nine new candidate recipes, shared structures/chassis/animations, lightweight previews, no graphics settings. See P0_WORLD.md.
- [ ] Verify 47040660453 generation and native Studio v0.18 playback; fix any failure. No publication claim until success.
- [ ] Essential projectile/effect/icon mapping and explicit prototype game handoff; actual launch/playtest. Further V0.2 breadth and commercial refinement afterwards.

## P0 handoff completion
- [x] Corrected world batch 47040774471 passed all nine candidates and Studio playback.
- [x] Export 33 selected game/presentation model IDs and 33 corresponding icons, eight feedback SVGs and nine candidate shot trace style settings. Native 47041277138 verified 33/33 model imports, 33/33 icons, 8/8 SVGs. Local immutable package ef136248fd5f63b9904c9fac016fee546421d937444d177ec47d4a8324e2d79e, see P0_HANDOFF.md.
- [ ] Coordinate game-side loader, placement/animation and UI/feedback integration in main; actual gameplay build/launch and manual playtest. Keep existing fallbacks and do not alter gameplay mechanics. No further art prerequisite for this prototype integration. P1–P5 production can proceed separately.
- [ ] Improve placeholder art substantially before commercial release; no art approval inferred. Audio and full particle/projectile art deferred.

## P1 settlement expansion batch 01
- [x] Implement nine V0.2 facility recipes: mission-board, coal-mine, oil-pump, lumber-mill, stone-processing-plant, smelter, manufacturing-plant, oil-refinery, liquid-storage-tank. Shared kit, basic clips, provisional one-tile footprints, no actual gameplay decisions or integration. Studio v0.19, separate local catalog. See P1_SETTLEMENT.md.
- [ ] Verify native run 47042284521, fix failures before claiming model availability. P0 package remains unchanged.
- [ ] Coal and oil deposits, then P2 base tower roster. Keep future gameplay IDs and tower aliases provisional. No graphics configuration or commercial polish yet.

## P1 deposit completion batch
- [x] P1 building run 47042284521 succeeded; all nine published and Studio v0.19 playback verified.
- [x] Coal and oil static deposit recipes, separate local catalog, hashed previews, native import/bounds checks and Studio v0.20. Corrected workflow run 47043954729; confirm completion before claiming availability.
- [ ] P2 damage/functional towers: maintain V0.2 names and role labels provisionally, reuse suitable existing placeholder geometry only where explicitly mapped; no new unlock/targeting rules. No upgrade variants or graphics configuration.

## P2 tower batch
- [x] P1 deposit corrected run 47043954729 succeeded; coal/oil catalog and Studio verified. P1 placeholder base coverage complete.
- [x] Sixteen V0.2 tower candidate recipes, including ship and all four functional towers. REF01 starter A provisional Arrow Tower reuse. Separate tower-expansion-catalog, Studio v0.21; no new gameplay assignments, upgrade variants or graphics work.
- [ ] Verify native run 47044625046, fix any failures before claiming availability. See P2_TOWERS.md.
- [ ] P3 enemy and boss base roster using reusable construction kits. No wait for commercial art polish.

## P3 ground enemy batch
- [x] P2 run 47044625046 passed 16/16, Studio; all 17 proposed tower representations available with provisional Arrow reuse.
- [x] Twelve ground enemy model recipes, shared family modules, basic Idle/Move, separate catalog and Studio v0.22. See P3_ENEMIES.md.
- [ ] Confirm native run 47045156305; fix failures before claiming availability.
- [ ] P3.02 eight air enemies, P3.03 eight boss identities. No commercial polish or graphics configuration.

## P3 air enemy batch
- [x] Corrected ground run 47045538064 passed all twelve models and Studio; brass and ivory palette omissions fixed.
- [x] Eight flying enemy recipes with exact low/high-air proposal labels, reusable family components and basic in-place banking. Studio v0.23, separate local catalog; no flight rules, gameplay changes or graphics configuration.
- [ ] Confirm native run 47045807020; fix failures before claiming availability.
- [ ] P3.03 eight proposed boss models, then P4 HQ and power facilities.

## P3 boss batch
- [x] Flying enemy run 47045807020 passed all eight models and Studio, 20/20 regular enemy proposals now validated.
- [x] Eight mini/final boss model recipes, shared ground family modules and distinct boss geometry/scale, basic clips; separate boss-catalog and Studio v0.24.
- [ ] Confirm native run 47046897629; correct failures before P3 closure.
- [ ] P4.01 HQ T2–T4 and six power facilities. Keep gameplay contracts provisional, no commercial-art approval or optimization expansion.

## P4.01 civilization and power batch
- [x] Three remaining distinct HQ era recipes and all six power facility recipes, separate local civilization-catalog, basic state clips, Studio v0.25. See P4_CIVILIZATION.md.
- [ ] Boss native run 47046897629 still queued at check; verify P3 before closure.
- [ ] Verify civilization run 47065844257; repair native failures. No claim of generated catalog until successful.
- [ ] P4.02 infrastructure, supporting buildings and settlement units; P4.03 geographical and biome assets. No new graphics configs or gameplay contracts.

## P4.02 infrastructure and entities
- [x] Nine additional candidate recipes for paved road, bridge, conveyor, worker housing, mech workshop, drone command, worker, mech vehicle, settlement drone. REF04 dirt path reuse. Separate local catalog and Studio v0.26.
- [ ] Native verification runs 47046897629 (boss), 47065844257 (civilization), 47066917556 (infrastructure). Check runner availability; do not bypass tests or report queued jobs as successful.
- [ ] P4.03 geographical features, biomes and expedition environment; P5 icons/collectibles/projectiles/effects/audio. Gameplay decisions remain open.

## P4.03 environment samples
- [x] P3 boss run 47046897629 and P4.01 civilization run 47065844257 succeeded. All 28 proposed enemy/boss identities, four HQ eras and six power facilities have validated placeholders.
- [x] Correct infrastructure static validator mismatch; corrected run 47158348905 status completed/failure; verify before claiming completion.
- [x] Eleven environment/biome sample recipes, static checks and Studio v0.27. Native workflow committed b56ad7ce326ab780e18c8ec022b6f7636e72a781; run not yet listed; validation pending. See P4_ENVIRONMENT.md.
- [ ] Complete P4 validation; check river seam and bridge fit during integration, not a full terrain-generation system yet.
- [ ] P5 resource/currency icons, collectibles and buried discoveries, projectile/effect and audio presentation coverage; defer commercial refinements.

## Initial upgrade visual rule
- [x] Record owner direction: same model per tower/building type across its own upgrade tiers; star count indicates current tier. HQ civilization designs remain separate. No additional tier model variants required for prototype; REF05 optional research only.
- [ ] Coordinate game-side star overlay using actual upgrade state, separate from civilization/unlock tiers; verify readability, selection and overlap during playtesting. No main code changed in this note pass.

## P5.01 collectible batch
- [x] Corrected infrastructure run 47158621649 and biome run 47158201758 passed. P4 validated placeholder coverage complete.
- [x] Nine collectible/discovery/currency recipes with neutral rarity accent material, model-derived icons, independent local catalog and Studio v0.28.
- [ ] Confirm native run 47159868647; correct any failure before claiming availability. Chest opening animation/reward effects later.
- [ ] P5.02 37 resource icons, then projectile/effect/audio presentation. Same model across upgrades; no new per-tier variants.

## P5.02 resources and aiming rule
- [x] Collectibles native run 47159868647 passed all nine and Studio.
- [x] All 37 original resource icon recipes and native 32/64px import checks; no unnecessary separate resource GLBs.
- [x] Owner rule documented: stationary base/root, attachment-only yaw, recoil below aim; native 26-candidate hierarchy probe added. Game-side implementation separate.
- [ ] Confirm native run 47161888840, correct failures, continue P5.03 projectile/effect presentation.

- [x] P5.02 run 47161888840 passed all 37 resource icons at both sizes and all 26 tower aiming hierarchies. Same-model upgrade and stationary-base rules remain active. P5.03 next.

## P5.03 projectile batch
- [x] Fourteen projectile and road-defense prop recipes; static GLB, previews, separate catalog, Studio v0.29. No changes to simulation or tier/aiming rules.
- [ ] Confirm native run 47164075766; correct failures before claiming availability.
- [ ] P5.04 twenty-one combat effects and P5.05 eleven reward effects; reusable presentation-only recipes. UI and audio follow.

## P5.04 combat effects and asset naming
- [x] P5.03 projectile run 47164075766 passed all fourteen models and Studio.
- [x] 21 eight-frame combat effect sprite recipes, native Godot raster atlas and SpriteFrames checks.
- [x] Stable asset naming convention category.name.asset-type[.variant], 348 registry IDs (145 model + 145 derived icon + 37 resource icon + 21 effect), existing P0 bindings/alias retained. See ASSET_ID_REGISTRY.md. No file renames or game-side migration.
- [x] Corrected run 47168360091 passed combat effect import and stable registry verification.
- [ ] P5.05 eleven reward effects; extend registry, then UI and audio. Actual gameplay integration and artistic refinement remain separate.

## P5.05 reward effects
- [x] Eleven reward animation recipes; shared sprite exporter; separate reward-effect-catalog; 359 registered IDs. Neutral rarity glow for runtime tint.
- [x] Combined combat/reward run 47171224350 passed native import and all 359 registry IDs.
- [ ] UI assets and audio next; no gameplay integration or artistic approval implied.

## P5.06 UI/gameplay assets
- [x] 33 original UI SVG glyphs: research, upgrade, status, rarity/tier, bar pieces, range/placement/path/footprint, shortage and selection indicators. Reuse existing model-derived and resource icons for other V0.2 categories.
- [x] Extend registry to 392 candidate IDs; existing 34 gameplay bindings unchanged.
- [x] Run 47171808287 passed combined UI/effects/registry validation. UI scaling, contrast, runtime overlays and actual art approval remain separate.
- [ ] P5.07 audio: 20 combat/interface sound cues; optional music later.

## P5.07 audio cues
- [x] 20 original deterministic procedural sound candidates (15 combat, five interface/reward). Mono PCM16 WAV at 44.1kHz, non-looping, bounded peaks and edge fades. Separate sound-catalog; 412 registry IDs.
- [x] Native run 47172378685 passed WAV import, combined regressions and 412-ID registry. Listening/mixing approval and game playback remain open.
- [ ] P5.08 optional original music sketches; no final soundtrack approval implied.

## P5.08 optional music sketches
- [x] Seven original procedural stereo PCM16 WAV candidates; five short background loop sketches and two one-shot result cues. Separate music-catalog, explicit frame loop metadata, 419 registry IDs.
- [x] Native run 47176563613 passed music import/loop configuration and 419-ID registry. Listening, musical continuity, final arrangement, mixing and owner approval remain open; not automatically enabled in game.
- [ ] Consolidated asset quality-control pass, then bounded art refinement and runtime handoff. Retain original P0 bindings and do not merge the assets branch wholesale.

## P6.01 consolidated technical QC
- [x] Add read-only structural audit for all 419 IDs: GLB metadata and geometry statistics, PNG/SVG dimensions, WAV and loop metadata, source provenance, exact registry identities and P0 compatibility. Report duplicate hashes and largest models for targeted later review. Negative fixtures for PNG, SVG and WAV.
- [x] Native QC run 47177038979 passed all 419 IDs, 145 GLBs, 34 bindings and three fixtures. Payload 43,266,014 bytes; highest triangle model commander-control-center (10,012). No visual approval or performance certification.
- [ ] P6.02 staged prototype runtime package and compatibility review; prioritize actual playtest blockers, defer broad optimization/graphics changes and artistic polish to evidence-driven review.

## P6.02 unified prototype runtime package
- [x] Build isolated immutable 419-file candidate package with stable filenames, manifest, per-file hashes, source provenance, presentation metadata, 34 P0 compatibility mappings and explicit opt-in flags. Fresh QC required; atomic current pointer and exact file inventory; no legacy P0 mutation.
- [x] Native package run 47185130698 and QC regression 47185130499 passed; repeat-export verified. No automatic activation or main integration.
- [ ] P6.03 compare live main content/loaders against package; staged integration with main development session. Defer broad optimization until playtest evidence.

## P6.03 main integration compatibility
- [x] Review pinned main 7da95489a909e9eb02a5319ae797745e9a58873b; existing P0 and expansion loader formats remain distinct. Explicit mapping for 27 staged expansion assets, seven active in reviewed settlement, ten material icons; processed-stone remains unmapped. Existing P0 shot styles and symbols retained. No new gameplay unlocks or main changes.
- [x] Native compatibility run 47185615310 passed; main revision unchanged at correction review. Re-review main before any loader change. Coordinate prototype art adoption with main development session; retain fallback and original packages.

## P6.04 material icon correction
- [x] Add original processed-stone icon as a distinct cut masonry symbol; retain all 37 V0.2 resource icons and existing gameplay IDs. Total 38 resource icons, 420 registry IDs, 11 mapped live materials.
- [x] Update QC/package expectations and independently refresh resource catalog before registry resolution in all dependent workflows; compatibility refreshes its own package to avoid workflow ordering dependency.
- [x] All five correction runs passed: 47187922778, 47187923499, 47187923392, 47187923505, 47187923400. Actual UI adoption remains coordinated with main development; no graphics changes.

## P6.05 targeted package optimization
- [x] Re-review main 4c1f8ebd9ce9f3a6361207501ad18be0fc778880; oil-refinery model already exists, refined-fuel icon already exists. Eight active expansion models, 12 material mappings, no new art required.
- [x] Opt-in local 94-payload playtest subset (41 models, 53 icons; 42 mappings including HQ alias), excludes optional music and unused content, retains full immutable 420-ID package and original legacy staging. Negative selection fixtures and repeated-export check.
- [x] Native run 47189780189 passed compatibility and repeat subset export: 8,224,875 B vs 43,266,929 B full (81.0% reduction). No broad mesh reduction, new graphics settings or live performance claims; wait for measured gameplay issues.
- [ ] P6.06 targeted visual review/refinement, prioritizing live prototype assets. Keep owner approval separate from technical validation.

## P6.06 visual review preparation and live roster refresh
- [x] Main 71baa3f447f3f37014e3d9302bebc09e7de4db73 activated manufacturing plant, copper-wire and iron-plate; map existing candidates. Nine active expansion entries, fourteen materials; subset 98 files (42 models, 56 icons), 43 bindings.
- [x] Offline self-contained visual board for exact candidate versions, existing verified normal/close/far previews where present, 32/64px icons and geometry/clip metadata. Local only; no public upload. Missing normal previews explicitly reported. No changes to models without actual visual evidence.
- [x] Native run 47191286779 passed: 98 payloads, 8,364,898 B, 42 model previews, 14 materials, no missing normal previews. Review actual visuals and gameplay screenshots; record prioritized defects, then targeted model corrections. Human art approval remains separate.
- [ ] P6.07 release asset review is a readiness/gap review, not final commercial certification.

## P6.07 prototype readiness and handoff
- [x] Re-review main 11f377fb31944133d049c57bdc0b4645d51d5786; industrial-chain QC did not change active asset/material roster. Consolidate current registry, QC, compatibility, subset and board evidence into local asset-readiness/current.json; verify matching revisions, package identities and board hash. Release-ready remains false.
- [x] Native readiness run 47197939638 passed. Initial technical asset production complete. Owner subsequently reports models are broadly too small and poorly fitted; reopen focused sizing refinement.
- [ ] Owner visual review: use local board or gameplay screenshots to identify desired corrections. No final art approval inferred. Actual audio listening, native gameplay integration, performance profiling, release rights/content and approval remain open.

## P7.01 sizing first (owner direction 2026-12-03)
- [x] Owner reports most/all models too small, require better fit; defer major art-style changes. Main 6fe12bacb59a0c7a5ca81a73a65de6c76e5babcb still normalizes uniform scale by min of horizontal and vertical limits, so raw GLB scale alone cancels out.
- [x] Native imported mesh bounds and conservative rest-pose aim-yaw envelope for all 42 playtest models; proposed footprint-first uniform scale profiles for 27 structure/tower bindings (including expedition HQ alias). Preserve gameplay footprint and IDs; flag narrow or yaw-limited geometry for model revision. Actual animations and live fit remain unverified.
- [x] Native fit run 47201566226 passed all 42 models and 27 profiles. HQ +27.3% settlement / +33.3% expedition; other buildings already nearly fill bounding footprint; towers mostly unchanged, heavy-ballista and commander yaw-limited.
- [ ] use per-asset measurements to choose geometry corrections and coordinated main-side fitting changes. Review enemy/terrain/deposit sizing, star/health bar/muzzle clearance; no art-style overhaul yet.

## P7.02 settlement fitting trial
- [x] Implement exact-context presentation patch for current main 120b55928fc56ad3957ea145aca3c7501650b210: larger HQ envelope, .98/1.75 standard structures, 1.98/2.8 landmarks, 2.3/2.8 expedition HQ; fitted-height star placement. Uniform scale, no core or content changes; original fallback geometry remains.
- [x] Native settlement trial 47202321036 and footprint regression 47202320743 passed. HQ actual 1.855 x 1.804 x 2.800, all original and expansion art imports, gameplay smoke. Coordinate adoption with main development. Not live yet.
- [ ] Remaining user concern: bounding footprints are largely filled by foundations, not necessarily visible building bodies. Inspect proportion/height and camera/world scale in actual screenshots; do not expand placement footprints without gameplay decision.

## P7.03 expedition tower fit trial
- [x] Combined settlement/tower trial against main 120b55928fc56ad3957ea145aca3c7501650b210: keep horizontal footprint 1.1, conservative rest-pose weapon yaw clearance, up to 20% vertical emphasis capped at 1.9, height-relative stars. Existing aim hierarchy/placement and core untouched. Test all nine imported P0 tower fit envelopes plus native gameplay smoke.
- [x] Combined run 47202827974 and footprint regression 47202827669 passed. All nine tower rest yaw envelopes 1.1; fitted heights 1.107–1.740. Native smoke passed.
- [ ] review muzzle/tracer alignment and full animated envelope in follow-up. Heavy-ballista/commander may need source remodeling, not blanket shrinking. Main adoption remains coordinated.

## P7.04 enemy/boss sizing trial
- [x] Compose verified settlement/tower trial against current main cec9a2badebbf5068a22981f03a58747e5057cba. Distinct visual size limits for scout .72, guard 1.0, winged .74, swift .68, mini-boss 1.28, final boss 1.55. Uniform aspect ratio, flying width allowance unchanged in ratio; health/shield/status indicators move above fitted rest bounds. No change to simulation, route, speed, flight altitude, damage or target geometry. Verify six exact P0 model fits and all existing smoke tests.
- [x] Native run 47204700095, combined regression 47204700161 and measurement regression 47204700068 passed. Six enemy dimensions verified; animation clearance and visual acceptance remain open.

## P7.05 environment/deposit sizing trial
- [x] Compose prior fit trials against current main 892a458a9d7e610e0963409d2545ff944fba242a. Settlement rock .94/.85, vegetation .94/1.65, deposits .96/1.45 and grounded on existing .085 pad. Optional 15% vertical emphasis within bounds for decorative objects only. Expedition obstacle fits exact existing blocking width/depth/height; path/grass unchanged. Validate all ten environment asset IDs during native gameplay smoke, retain prior nine tower/six enemy checks.
- [x] Native environment trial 47206603138 and measurement regression 47206602959 passed. All ten identities, existing enemy/tower checks and gameplay smoke passed.

## P7.06 structure proportions trial
- [x] Compose previous fitting passes against main 295299cc0a9d6bb6ca87c5c39262e5d58d36bd01. Per-family provisional height targets 1.05–1.30 for extraction/storage/industrial structures and 2.20 for management landmarks, capped at existing P7.02 limits and 30% vertical emphasis. HQ unchanged from previous trial. Horizontal footprint, ground position, tier star height tracking, animation hierarchy and IDs unchanged.
- [x] Upper-body AABB proxy ignores meshes entirely within bottom 18% of model; logs relative horizontal extent and flags either axis below .70 for targeted source review. Not actual visible area; tall or protruding meshes can inflate proxy. Native smoke verifies coverage, limits, meaningful height gain and prior regressions.
- [ ] Verify native trial, review flagged models, and prioritize source geometry remodeling only when evidence supports it. No Blender rewrites yet. Proceed indicator/effect placement and consolidated integration before major style change.

### P7.06 coverage correction
- [x] Run 47209086463 failed only after native smoke: the fixture exercised 15 unique structures; both warehouses absent. Keep the original 15 live smoke checks, and add exact direct import/fit audit of all 17 mapped settlement models including both warehouses. Do not weaken the coverage check. Keep same reviewed main 295299cc0a9d6bb6ca87c5c39262e5d58d36bd01 for reproducible correction.
- [ ] Native corrected run; proceed P7.07 only after validation. Main has advanced to 213c8185e3cd13668b7326faf235e1246b3f1e9b (coal generator, gears). Existing `building.basic-generator.model` / `.icon` in civilization-catalog and `resource.gears.icon` in resource-icon-catalog are candidates; generator is not in current P0/P1 staging roster. Review actual generator gameplay ID and animation contracts and coordinate staging/adoption with main dev separately; no automatic alias or live activation.

## P7.07 indicator and effect alignment
- [x] Corrected structure run 47237588768 and measurement regression 47237588726 both success. Full 17-model direct audit passed; detailed log retrieval timed out, no unverified flag values recorded.
- [x] Rebase combined trial to main b0158675d646e4c0e746fdd8060a873562c6d69a: existing expansion staging now covers 36 models including P4 civilization assets. Add basic-generator, oil-power-plant, solar-panel-station to direct structure fit roster (20 total); provisional generator targets 1.30/1.30/.80, still capped by 30% emphasis. Gear icon already exists; live mapping not yet refreshed.
- [x] Resolve authored muzzle_01 below aim_pivot; use actual world socket converted to terrain coordinates for tracer and muzzle sprite origin after aiming, retain simulation origin/target, fallback old origin. Nine socket provenance checks and native gameplay smoke, height-aware building/tower stars and enemy health/shield/status bars retained.
- [ ] Verify native trial; check rendered animation/effect alignment and generator fit. P7.08 consolidate into reviewable main-side patch (do not merge whole branch), refresh live asset compatibility for gears and staged generators. No visual approval inferred.

### P7.07 validation refresh
- [x] Original indicator commit 10eace68abef1cf4244ad88d40e6a7f5bf072f12 returned no Actions runs on repeated lookup. Main e353c473ed4966ee4957ce702caf2472f2a7a407 corrects mixed-generation smoke construction stock; re-pin combined trial to that revision. All exact-context edits checked against three current presentation files before push. Require all three new generators in live smoke coverage as well as direct 20-model audit.
- [ ] Await actual run outcome; do not adopt into main until combined trial passes. No manual action yet. Existing gear icon and generator staging remain separate from older unified compatibility package; refresh after fit validation.

## P7.08 consolidated fit preparation and current roster compatibility
- [x] Original P7.07 run 47240061318 and regression 47240061274 passed. Native audit 20 models, 18 live, all nine muzzle sockets. Oil-power-plant body depth .680 flagged; basic generator .954 -> 1.241; oil plant .992 -> 1.289; solar .648 -> .800. Re-pin run 47241047206 still running at review. All three target presentation files byte-identical at main 2241a56743cb3942fa8804f4d2752c85316c690a vs e353c473; 50 exact edits apply cleanly. Do not deploy before refreshed validation and current main coordination.
- [x] Refresh compatibility to main 2241a56743cb3942fa8804f4d2752c85316c690a: 36 staged expansion candidates, 12 active (including three generator models), 15 material icons including gears. Expected subset 105 payloads (45 models, 60 icons), 46 bindings, 420 full registry; update board/readiness coverage and add generator-predicate fixture. Preserve historic P7.01 immutable 42-model subset and restrict its triggers to baseline scripts. Existing gameplay loaders unchanged.
- [ ] Verify refreshed indicator and compatibility runs; then integrate narrow presentation changes into current main with native checks, and inspect real gameplay visuals. Oil power plant targeted source remodeling remains optional pending actual visuals. No final art approval.

### P7.08 native verification and main adoption
- [x] Refreshed indicator 47241047206 and compatibility 47242624642 passed. Direct audit 20 structures, 18 live, oil-power-plant flagged; updated subset 105 payloads, 45 models/60 icons, 46 bindings, 15 materials, 8,932,596 bytes, generation 4a4808469bffc298dad9f5f72f0eeb3c8fdf6ab070ee85fcd0e34294ff839cd2. Historical regression 47242624635 failed because immutable generation 08b869... was produced against 71baa3f, not 11f377f. Correct expected source revision based on P6.06 workflow; keep hash and all measurement assertions.
- [x] Main baseline 2241a56743cb3942fa8804f4d2752c85316c690a native build 47241234356 passed. Applied exact 50 validated presentation edits to three files only via main commit 7cbced9b90c6851b950ba9d2456fb6b4ced08b9d. No whole-branch merge, core/content edits or model rewrites. Retain stable IDs, base/attachment separation, fitting limits and visual fallback; native main build now required.
- [ ] Verify corrected historical run and new main native build before declaring integration complete. Then owner playtest/screenshots for relative visual scale; oil power plant and tower clearance candidates remain. Defer P8 art style.

## P7.09 — Owner playtest visual follow-up (2026-12-03)
- [x] Main integrated fit build 47243988375 and corrected historical regression 47244006210 passed. Owner supplied six screenshots of settlement, build category cards and expedition; exact executable commit not visible. New generator models and candidate sizing visible. No final visual approval.
- [ ] High priority: expedition camera/fit composition and tower readability. Current main camera size 25, offset (0,24,18); too steep and distant in screenshot. Trial shallower oblique camera and fit using usable screen region; keep route, placement, combat and collision unchanged. Coordinate with main gameplay session.
- [ ] High priority: expedition grass triangular artifacts and route segment seams visible; inspect overlapping surfaces/mesh normals/material depth and path joints, avoid changing collision. Replace primitive spawn block with matching gate/entry asset candidate.
- [ ] Settlement: thinner, terrain-integrated foundations and deposit pads; softer shadows and less dominant grid. Maintain tile footprint and distinguish deposits from normal vegetation. Do not treat screenshot findings as final art-style direction.
- [ ] Build UI: several long-name icons appear tiny/missing (Liquid Storage Tank, Crafted warehouse, Woodworking workshop, Stone Processing Plant, Solar Panel Station); Build toggle overlaps construction panel in Manufacturing screenshot. Main UI layout owns fixed icon slot, label fit, responsive panel size and non-overlap. Verify at actual user viewport/Steam Deck. No evidence that source icon files are absent.
- [ ] HQ L13 T2 displayed T1 design; source still calls P0Art.Attach(...settlement,hq...) unconditionally. Coordinate civilization-tier model binding with main, retain existing tier rules and same-model stars for ordinary upgrades. Staged HQ T2–T4 candidates already exist.
- [ ] P8 artistic redesign still deferred; prioritize terrain/camera/readability fixes and HQ presentation before remodeling entire roster.

## P7.10 construction UI functional corrections
- [x] P7.09 corrected native workflow 47249846527 passed (original compile collisions corrected by gameplay session in 1c90e32). Main e0043423ff5388f48164e4a2687c7cf54ce13434 bounds catalog scroll and uses fixed-size build icons; all four categories checked in smoke. Native validation and physical review pending. Lighting/shadows and foundation proportions remain open.

## P9 — Complete game UI and inventory redesign (owner request)
- [ ] Later dedicated phase after visual stabilization and coordinated P8 art direction. Replace software-dashboard styling with cohesive game HUD, menus, contextual panels, game iconography and inventory/resource presentation. Preserve gameplay functionality, resource accounting, always-visible expedition HUD information and controller access. Plan design alternatives and confirm with owner before full implementation. Desktop/Steam Deck usability and localization checks. Detailed theme and inventory interaction choices remain open. Main TODO.md records same phase; no redesign implementation yet.

## P7.11 shared world lighting
- [x] P7.10 construction UI run 47250374996 passed. Main 62560e72273f2f9bcb4ca734c1ebb89ddfa00ddf adds shared daylight settings: lower direct energy .95, ambient fill .55, shadow opacity .72, existing sun angles. Per-camera ambient environment; native world entry smoke checks actual settings. No renderer, gameplay, model source or placement changes.
- [ ] Verify native build and physical contrast/shadow appearance. Next foundation proportions and remaining visual corrections (P7.12), then consolidated owner visual review. P8/P9 deferred; no full style redesign.

## P7.12 foundations and grid
- [x] Lighting run 47253957846 passed. Main 3ad51168c1f2dd22e3c5e4b49616aef0823f20ed adds settlement-only opt-in bounded recess for broad low plinth meshes, at most .09 units including .03 ground gap; hides at most 30% of plinth, adjusts visible height/stars, no tower or expedition changes. Native direct audit expanded to 23 settlement models (HQ T2–T4 included), requires eligible candidate and safe bounds. Grid lines .014 width and no shadow casting. Original models preserved.
- [ ] Verify native build and actual eligible roster; check ground intersections and remaining foundation bulk on real gameplay screenshots. P7.13 consolidated review then defer major art and UI until owner direction. No visual approval inferred.

## P7.13 consolidated visual checkpoint
- [x] Main 3ad51168c1f2dd22e3c5e4b49616aef0823f20ed native run 47254582422 passed SteamOS and Windows. 23 foundation audits, 18 recessed; tower-research/quarry/iron-mine/coal-mine/stone-processing-plant unchanged. All previous P7 implementation checks passed. Main `docs/P7_CONSOLIDATED_VISUAL_REVIEW.md` records evidence and owner playtest checklist. P7 technical work complete.
- [ ] Physical owner review at latest launcher build: settlement overview/ground contact/HQ era, four construction categories, expedition fit/path/towers/reticle/muzzle. No art approval or physical performance claim. Oil power plant and final source geometry/animated clearance remain open. P8/P9 deferred pending review and owner direction.

## P7.14 second physical screenshot review
- [x] Owner provided three updated screenshots. HQ T2, construction spacing, icons, idle power labels, expedition path and Save & exit show improvements. Overbright lighting and fragmented grid visible; expedition board still vertically compressed. No performance/controller or final visual acceptance inferred.
- [x] Main e2b7d66ce467257d5eb03d2efc0495ceac8dfbc3 lowers sun .95→.78 and ambient .55→.22, shadow opacity .72→.80, neutralizes light colors; grid .014→.022 and raised slightly, camera 18/28→23/28. Native and physical review pending. No gameplay or source asset changes. P8/P9 remain deferred.

## P7.15 third physical screenshot review
- [x] Corrected lighting run 47268940881 and later main 47272101159 passed. Two owner screenshots (2026-12-04) show improved exposure, shadows and grid continuity, T2 HQ, separated Build panel and clean expedition path. Keep P7.14 lighting as provisional baseline; no new tuning or code changes.
- [ ] Remaining artistic issues (landmark foundations, industry coherence, tower silhouettes, flat battlefield, temporary edge-on portal) tracked in P8. Full dashboard-to-game UI and inventory redesign remain P9. No explicit owner art approval inferred from screenshots, no exact executable/performance/controller confirmation. P7 technical work complete; gameplay not blocked. Seek explicit art/UI direction before broad redesign.

## P8 — Artistic refinement (owner authorized continuation 2026-12-04)
- [x] Owner: keep lighting. Freeze P7.14 gameplay lighting (.78 sun/.22 ambient/.80 shadow opacity); do not adjust it in subsequent art passes unless owner requests.
- [x] P8.01 starter tower A/B redesigned candidates: separate catalog, Blender and native animated clearance, stationary base, five previews, exact hash; verify workflow. See P8_STARTER_REDESIGN.md. No live asset replacement before comparison.
- [ ] P8.02 other current tower silhouettes and attachments, using selected direction; P8.03 expedition terrain/portal/environment; P8.04 HQ/management foundations; P8.05 industrial/extraction coherence; P8.06 enemies/commanders and consolidated prototype handoff. Sequence provisional; preserve original model and stable IDs, no upgrade variants, no gameplay changes. P9 game UI/inventory separately planned.

## P8.01 native completion
Run 47273129571 passed. Immutable generation 9d34f686b99ad286034dbd871d1837d81f9337e681e5c2dd84770d37e6a569ce; both 0.930 x 0.930 x 1.315, all-yaw radius .469774, imported recoil .045528, fixed transform checks passed, five previews per candidate and cache hit verified. A 5452 triangles / 37 meshes, SHA f4e6830fc028ba709fcf1849322519d402d62a472bb2908ec7db5d1099999035; B 5508 /39, SHA 30ad963dc11357c5d6afd1e44abc28686983273f47e9b6698e51b2e07e2f2727. Both over advisory triangle target; optimization/physical graphical review pending. Neither visually selected. P8.02 continues candidate family work without changing live asset or requiring immediate selection.

- [x] P8.02 generate/validate heavy-ballista, slowing-tower and anti-air-tower in separate immutable candidate catalog; main/lighting untouched; review all candidates before handoff. See P8_TOWER_FAMILY.md.

## Native completion
Run 47273697953 passed, immutable generation 36936a8d1809e4ce4f137849f04a6858c8712db08881375e361d20714c8de3fb. Ballista height 1.213599, 3864 triangles, 26 mesh objects, radius .450025, SHA 9f2992706424207637976e7acb0d05fb4c28c6027a0932e94a6956a770cb0857; slowing height 1.286315, 3500 triangles, 17 meshes, radius .373626, SHA 4f4989b29ac149036a5d021ae8b9859ccdd8de8de0aea62e77ec9903266cdd80; anti-air height 1.414812, 3372 triangles, 17 meshes, radius .415351, SHA 83609f4c4fdf14293ec0b8c037fb2040a664b07222c355ca902f3b919817cd84. All footprint .93 x .93, native import/animated clearance/stationary transforms and cache reuse passed. Technical only; visual selection, mesh optimization, physical performance and integration pending.

- [x] P8.03 native static environment generation/import: entrance, obstacle rock and outside-playable border; verify aperture, bounds, no overlays. See P8_ENVIRONMENT.md. No new live art or gameplay changes.

- [x] P8.03 corrective run: initial workflow 47276171899 failed entrance height (2.66047549 vs 2.50 cap). Explicit pitched crown geometry corrected; retain aperture and original limits. Remaining models not tested by failed run. Verify full generation, import and cache reuse before P8.04. No main edits.

## Native completion
Corrected run 47276837016 passed. Immutable generation c007441952091f564e74580d924b20dd14f8c11ab22f36ea31a800f0e2345979. Entrance 2.434389 high, 2448 triangles, SHA 4fa65f90d7e46d597a36642fa24a7c1721d9b608aa10d001fbf499a86d52d6c4; rock 2.12 high, 204 triangles, SHA fca24004602d47bab6dfeb2540e2f45fc51d3a91f1189ccd0cffaf9a81b4745e; border .46 high, 716 triangles, SHA 3c2d6d4f29321ae1f8b99d661ae74e5fe2f09620c8f2bc9462e5df869cc86c06. All three imports, original envelopes, portal aperture and cache reuse passed. No live substitution yet.

- [x] P8.04 generate and validate six landmark candidates: four HQ eras, research and commander centers. Thin footings, unique shapes, real Idle, fixed structure, existing 2x2 fit. No live art changes. See P8_LANDMARKS.md.

## Native completion
Run 47278978077 passed, generation 2c8068c81c754c7ada3b9614c21d2d585df7df5f21b42f9dbba457e2e95d602f. HQ T1 2.65/1884 triangles/15 meshes SHA 84888771438cd605c63079d71aaf6b534c02fca8a635c3363de6cf2388bbf090; T2 2.475/2188/14 SHA 9088ede1dece184a5c899e16dd871610fd5e142d5d28399a84f143057861eed0; T3 2.64/1856/12 SHA 57cab47f17798784885d5d2eb3e6dc0111ea30c547b12da5d27e84c43b6a6527; T4 2.605/2364/13 SHA 79cadabec04bd5fbce1b99e5d49a6f4f15d64ae42f4efd8d317e2a6f152678d8; research 1.79/1816/11 SHA 82700e72394717d5a1807ea99d979e56186a93c7f89168ee89508201f6192949; commanders 2.54/1612/11 SHA fa49a5c3c4596834f063aad2b0f148e252189c711b59ed1eaeec2e784203643a. Native six imports, animated clearance, Idle motion/seam, stationary structure, preview hashes and cache reuse passed. No visual or integration approval inferred.

- [x] P8.05a extraction + early processing: eight one-tile models; verify all 24 state clips, stationary structure, ground contact, bounds and cache. P8.05b storage, advanced processing and power next. See P8_INDUSTRY.md.

## Native completion
Run 47362602901 passed; generation 02ec13ff7eb15819538c761658cdc10bae78878b0d8252afa94ef7ee22332c69. All 8 imports and 24 clip checks, ground contact, vertex envelopes, stationary structure, motion/seams, previews and cache reuse passed. Exact GLB hashes / triangles / heights: lumber b850d54e6e94c77e0232b018fddb55cbaf4f9fe000116b09a73499cdc077cf85 /2932/1.036419; quarry 1d39dd423daebf7c3d09203447c07f83c93f500443800f957c7f23fa0d67ddc6 /1800/1.005; copper-mine 3c20e7199550eddacbe626751d8687e27a70e5bf76dcfcc08eee1787635ad3ef /1932/1.05; iron-mine 2500048cfce124143719c4ff32ff57724f4d4c1d657485f39e613d26c5425123 /1904/1.165; coal-mine f23277113e9db048c02ca4b4a2c9091b609cdf51514069199ca3a29c999ebd71 /1796/.856724; oil-pump 3d40ae835b25ef0bc9cd6960c92924882d78c3b24447a40ef06cbcdda1d02299 /1648/.997609; workshop aa9e812bf8481840b0b17738c0100aab558c2139177743a49abb458b6ee36a97 /1072/.975653; stone-processing-plant b1a9ae6a0ad53f7257fbce71e8f1d59c64a028a8339a1243a013e5558d631678 /1664/.9925. Technical validation only, no live integration or visual acceptance.

- [x] P8.05b nine candidates (3 static storage, 6 animated industry/power), 18 state loops and 3 static bounds checks; verify native run. See P8_POWER.md. Review static clip requirements and generator state routing before integration.

## Native completion
Run 47363806169 passed; generation 038776ca4ef7dcf7a4f0265ae1e1a15fae26d797ad5a354c3b9de8d5be50d494. All 9 imports, 18 state clips and 3 static checks, previews/cache reuse passed. Exact GLB hashes and triangle counts: raw-warehouse f71923423c8f64134386ddc19022907661d42bc8e345aecb1b3d5996dd1b7d90 /1704; crafted-warehouse 5a1f1ba0d35016609387f46ab33633bdf5dff99cabb9b40030aa8728141dab5e /996; liquid-storage-tank fa13b4436f2eaf5d7a953762be4d755057b9bc2b1c72cf0ac9c11f3ae2402e0b /2060; smelter 45e5273f2d049e6aff8257ead42b369fd53c0c7179128355e214302f06e302a4 /1644; oil-refinery 372bac3ce0e74c77a77f114f75e27d9446c44aa8692c03705b6ca0f88a13e03d /1880; manufacturing-plant 1aed9a21d14e6d832d034fa73fddc78d8da6a1ca44b9868adeb04caaa4463ef4 /1232; basic-generator 48f9987448763e9192f9ef66b871b3a280259f837dd7686b90313530a8cf2939 /1300; oil-power-plant 847d82ff69f9b34f0a2d093f75498538e6571cbdbdbed25736110cac2239de1b /1488; solar-panel-station a80616cdbb9ee972f10ed3d363b23500a7b0dbd781ff883efb78c7eeeb14a4f1 /1288. All 17 ordinary building IDs now have technically validated P8 candidates. Runtime storage clip and generator-state review still pending.

- [x] P8.06 generate six enemy and one commander candidates, validate Idle/Move and Idle/Attack, bounds, fixed commander base and sockets. See P8_UNITS.md. P8.07 consolidated candidate/contract review next; no automatic replacement.

- [x] P8.06 corrective validation: run 47367308732 failed winged-scout animated min Z (-.03965 vs -.025); adjust flyer-specific geometry normalization without relaxing checks. First four Blender models passed but full native validation, swift-flier and commander outstanding. Recheck seven-model catalog and cache before P8.07.

- [x] P8.06 second corrective validation: run 47370085895 all seven Blender models passed, native probe timed out at 120s without printed diagnostics. Harden typed arrays, cache vertex arrays and preserve timeout output; no bounds/geometry/sample changes. Require full import marker and cache reuse before P8.07.

## Native completion
Corrected run 47379158492 passed: generation 5b0f8e6a8363997b1b8709a9a6a9188241c2a9d410b627c768348648a25a6d7e, seven imports, 14 state checks, eight commander yaw angles, fixed structure, preview integrity and cache reuse. GLB hashes: scout 81e93575229df01b8d82e55c6cd9908c2f1ae2210d73bb473d6e3c59c72cd951; guard 3ace12933bd88209becb810905a379d30bbe5309dab47d6252ac15d7c4260f67; mini-guardian b1fc37cba6fbfa5ba00219d2ceda9de0c551e5507a8e1b800d4fedc84618aa66; final-guardian 5340501ee062e94602c4e94969baa130979f032edac4993a28d1bafa76c69a59; winged-scout 8a4df4ace89f092b409fd95f7c5bd92ae6bfc08c794fed5c26bfbbded6f25acd; swift-flier ad56dbee56d90e3435e6e8525673b4edc891f51fe48d37ce65e1f3555b761b79; commander 6a7fabeb2d127d1172de8df098e0904837dd72710c53fb1bbcbae3bf2f80bcac. All 38 candidates in seven catalogs now technically validated individually. No visual or runtime integration approval. Timeout resolved by harness correction, exact underlying cause not independently isolated.

- [x] P8.07a exact-generation consolidated candidate audit and local comparison board. Compare runtime clip contracts and geometry/surface metrics; no live asset replacements. See P8_CONSOLIDATED_REVIEW.md. P8.07b compatibility corrections and optimization; P8.07c reversible trial integration and owner visual review. P9 remains separate.

## P8.07a verified completion
Native run 47380261252 passed and repeated identical output. Review generation 8c3e5c90d793927d604fceda6228a0b02e9426971505d97b6f01b99a6b704710. 38 candidates, 30 matching clip contracts, six actual mismatches (heavy-ballista, slowing-tower, anti-air-tower and raw-warehouse, crafted-warehouse, liquid-storage-tank), two new environment bindings (entrance/border). Both starter alternatives correctly match legacy Attack-only contract; earlier assumption all five towers need Idle is superseded. Major triangle savings HQ T1 8028->1884, research 7440->1816, commanders 10012->1612, quarry 6304->1800, raw warehouse 6860->1704. Combat family regressions 1444->3864, 1948->3500, 1644->3372. Actual mesh surfaces matter; P8.07b targets these three first. Static storage stays static; trial staging must explicitly allow zero clips for those three IDs rather than invent animation, preserve legacy package checks for other IDs. No runtime modifications yet. Review board available on SteamOS at documented command. A/B choice and in-game visual acceptance remain open.

- [x] P8.07b.1 native validate three optimized Idle/Attack tower candidates; retain original source generation and repin review after successful validation.
- [x] P8.07b.2 prepare explicit static storage compatibility and generator-state routing review; preserve original staging default.

## P8.07b.1 verified completion
Run 47383689367 passed, generation 9965a3193a831a63cfeece516b8bd998beda398c8e5e26d0bb56bd9b107e1a08. Heavy ballista 3864->1528 triangles, 26->10 meshes, SHA 52a904fce8859791a4aad27e5aecff7b9ea28ee4044b8e36c23485f50d5307ec; slowing 3500->1772, 17->7, SHA d1917e7c1508f2c317dd8cf4b379c4957c809134fec728ee198eda65bc026953; anti-air 3372->1660, 17->7, SHA da5424059f00dc0c2ab24cd5a6cbe0472666f1aa30cec674f4e1f8bdefbd9c37. All six clips and 25x8 samples/state, stationary foundation, recoil/muzzle, cache reuse passed. Combined 10736->4960 triangles and 60->24 mesh objects. No physical graphical profiling. Repin review to exact new generation. Historical board retained.

- [x] P8.07b.2 verify both isolated P0 starter alternatives and shared expansion trial package, static storage allowlist and legacy stage compatibility; refresh consolidated board. Generator state telemetry reviewed; actual presentation patch and native game smoke in P8.07c. No default asset replacement.

## P8.07b.2 verified completion
Runs 47384989613 (review) and 47384989789 (trial packages) passed. Refreshed board 407e2cc09a71fa3b259cc16758ba9621280baffd17d2b2ac7fa2096050107a1e. Trial generation 74011f2e8f4b0a8085761c75d3dece1e6ae91a9b3fcf8ee0b2673efc749a31ff, A P0 b8ce603a0a06abd01da95d2397cb969dcba9b1196a95db23bb4697d8a6408bec, B P0 2a07e688c84814cbedc8723090b659531cffa63b8eb0314928a2fc08722dd228. Both original P0 stager runs and trial cache reuse passed; 35 replacements each, 3 explicit static exceptions, no active staging changes.

- [x] P8.07c.1 native export smoke of both trial variants against pinned latest main; full required package markers, isolated save/editor directories, no main changes. P8.07c.2 generator presentation and environment binding follow after baseline.

## P8.07c.1 verified completion
Run 47391494961 passed both native export variants against 978da70fb59f316972b236b6d68cb0e94b262174. Both full 33 P0 / 36 expansion package verifications, smoke and native startup markers; zero missing fallbacks. B 939 attachments, 22 unique, 54 building facing checks zero failures, foundation audit 23 with 22 recessed, 47 P0 and 75 expansion clips. Both variant marker present. No graphical FPS or physical visual acceptance. Main unchanged.

- [x] P8.07c.2 validate isolated presentation patch (actual generator dispatch, authored gateway and margin borders) on A/B native exports. No main or default changes. c.3 reversible handoff and owner visual review next.

## P8.07c.2 verified completion
Run 47395822746 passed both variants with P8_GENERATOR_STATE_OK, P8_ENV_TRIAL_OK gate=1 borders=8, no environment failure, full P0/expansion verifications and native startup markers. Consolidated review run 47395822614 also passed. No core/lighting/default changes or physical review inferred.

- [x] P8.07c.3 publish both complete native review builds, smoke exact copies, verify launcher, preserve isolated review saves. Owner visual review and starter A/B decision after publication; no automatic default switch. P9 UI preparation can proceed separately.

## P8.07c.3 verified completion
Run 47397805029 passed, published generation 63ae048ba7b65465b674e90f322359eeaa33db5b5b6383a432127a6b0edb520b. A 194 files /174147604 bytes; B 194 files /174149364 bytes; combined 348296968 bytes. Both original and copied native smoke passes and launcher --verify-only passed. Consolidated review run 47397805151 passed. Technical P8 handoff complete; final visual approval, physical performance/controller review, starter A/B selection and default integration on latest main remain open. User can launch A/B via documented command; review saves isolated. P9 proceeds independently. No main changes.

- [x] P9.01 shared HUD style trial, native validation; see P9_UI_REDESIGN.md.
- [x] P9.02 settlement HUD hierarchy and dock.
- [x] P9.03 complete inventory redesign.
- [x] P9.04 construction and contextual management.
- [x] P9.05 expedition HUD and results.
- [x] P9.06 automated responsive, focus and English extended-label checks; physical controller/localization review remains open.
- [x] P9.07 combined review and reversible handoff; P8 A/B owner decision still open.

## P9.01 verified completion
Run 47406197933 passed shared theme contract, required 33 P0 / 36 expansion packages, startup and native export smoke. No actual graphical or controller approval.

- [x] P9.02 native validation of top resource strip, bottom dock and collapsed expedition entry; preserve all current controls. Detailed inventory redesign next.

## P9.02 verified completion
Run 47408435762 passed shared theme, settlement dock, original category/icon and gameplay regression checks, 33 P0 / 36 expansion package checks, native executable smoke. No actual screenshot/layout/controller approval.

- [x] P9.03 validate grouped material tiles, exact original icons, detail/capacity and pins; P9.04 context/construction next.

## P9.03 verified completion
Run 47410634191 passed: exact 15 original resource icons, 15 tiles/4 groups, selected detail, capacity/overcapacity/uncapped checks, synchronized pins, close and dock, full required packages and native export smoke. No physical layout/controller approval.

- [x] P9.04 validate construction category tabs, facility cards/costs, fixed confirmation footer and bounded contextual inspector; P9.05 expedition HUD next.

## P9.04 verified completion
Run 47448495160 passed all four construction category checks, fixed actions, scrollable inspector, inventory and settlement dock, full required packages and native export smoke. No physical layout/controller approval.

- [x] P9.05 validate expedition top HUD, fixed wave/navigation dock, contextual tower construction/upgrades and results reward grouping. P9.06 responsive/controller audit next.

## P9.05 verified completion
Run 47449151437 passed cumulative settlement/inventory/construction, expedition dock and results group, full required packages and native export smoke. Both dock/results markers in all exercised views. No physical visual/layout/controller approval.

- [x] P9.06a actual deferred native layout rects at three logical resolutions, inventory focus and gamepad camera gating; fix failures and complete remaining responsive checks before combined P8/P9 handoff.

## P9.06a verified completion
Run 47449651019 passed native full smoke and actual deferred layout audit at 1280x800, 1280x720 and 1680x1050. At 1280x800 settlement HUD 1104x126, dock 1248x56, inventory 1056x566, construction 450x566, inspector 410x566; battle top 1248x65, dock 1248x56, sidebar 294x592. At 1280x720 inventory height 486, sidebar 512. No measured overlap/out-of-bounds, inventory focus restoration and gamepad camera focus predicate passed. Physical input, rendering and other states remain unverified.

- [x] P9.06b all-pin, scroll, extended-label, terminal results bounds and modal focus stress at three resolutions; P9.07 next after green.

## P9.06b verified completion
Run 47451935747 passed native full smoke and P9_LAYOUT_QA_OK / P9_LAYOUT_STRESS_OK at 1280x800, 1280x720 and 1680x1050; P9_RESPONSIVE_OK. All-pin overflow, scroll/focus, extended inspector label and actual withdrawal/result modal checks passed. Physical graphics, real controller input and translated locales remain unverified.

## P9.07a — Combined native compatibility
Pinned green gameplay main 123e742ffb2639b1d4ac89dc8f5cdd6d78fd8dcd. Preflight 70 cumulative P9 and five P8 source anchors (plus staging hook), exact immutable P8 trial, two environment models and 15 material icons. Run both starter alternatives against same main, full required packages, P8 generator/environment markers, P9 UI markers and three deferred layout/stress resolutions per variant. Keep standalone P8/P9 workflows, existing review cache, lighting, gameplay branch and player saves unchanged. P9.07b publishes separate combined review builds only after both variants pass; no default activation or starter selection. Physical visual/controller/performance review remains open.

- [x] P9.07a combined P8/P9 native smoke and layout stress for A/B.
- [x] P9.07b separate immutable combined playable handoff, after green P9.07a; owner review before default activation.

## P9.07a corrective pass
Run 47455063527 failed during Python imports before staging/compilation: material_icons prepends compatibility/ to sys.path, shadowing p8_review/review.py. Standalone P9 run 47455063414 passed. Load and validate the P8 review module first, then load material icons; add an explicit import-only check before checkout preparation. Preserve exact same combined main pin and all package/layout/asset checks. No native combined validation yet; publish remains gated.

## P9.07a verified completion
Corrected run 47457591496 passed both variants with exact P0 generations, 33 P0 models/icons, 36 expansion models/icons, P8 generator and environment markers, all P9 HUD markers, native startup and all six layout/stress checks. Standalone run 47457591486 also passed. No further corrections required. No physical visual, input, or FPS approval.

## P9.07b — Combined playable handoff
Keep the verified main pin 123e742ffb2639b1d4ac89dc8f5cdd6d78fd8dcd for reproducibility, rather than silently rebasing the review build onto newer untested gameplay. Separate p9-playable cache and launcher, never alter p8-playable or main. Rebuild both A/B variants, verify complete package/HUD/environment markers and three native layout/stress resolutions each, capture exact exports, repeat native smoke and all three layout checks on each copied binary, verify SHA-256/mode inventory and publish atomically only when both pass. Manifest pins asset/main revisions, trial, environment and material icon generation; no automatic integration or visual approval. Launcher verifies every file, uses separate persistent XDG data/config/cache per review variant. After successful publication, launch from SteamOS desktop Konsole:

```bash
source "$HOME/Applications/TowerToolchain/environment.sh"
python3 "$TOWER_BUILD_CACHE/p9-playable/launch.py" A
# Quit the game before comparing the other variant:
python3 "$TOWER_BUILD_CACHE/p9-playable/launch.py" B
````

Physical review checklist: settlement scale/readability, all HQ and facility models, inventory scroll/pins, build and context controls, expedition tower base stationary / rotating attachment, enemies and commander silhouettes, gate/borders, HUD readability, Steam Deck triggers/focus, sustained frame pacing. Choose starter A/B and report visual or functional issues before default integration. Current review palette remains provisional. No changes to lighting, gameplay or normal launcher. Publication pending.

## P9.07b verified completion — owner review gate
Run 47459424450 passed. Published immutable generation 657b8e3eb304fa1e93eea4cbf74f004938433a8ef5e944040f8aef76df346f0f, variant A 194 files / 174240432 bytes, B 194 files / 174242192 bytes, total 348482624 bytes. Full native and copied-export smoke/layout tests at all three resolutions passed for both, both launcher verify-only checks passed, no errors in job log. Main pin remains 123e742ffb2639b1d4ac89dc8f5cdd6d78fd8dcd. Review launches are available via the P9.07b commands above. Await owner visual feedback, starter A/B selection, controller and performance review before any default integration. Headless tests do not prove physical graphics or controller usability. Existing normal launcher, main and saved games untouched. No corrective code changes required.

- [x] Initial owner visual feedback received; no final selection or production approval. Individual review gate replaced by bulk review workflow.
- [ ] Revalidate approved presentation against current main and integrate only after consolidated approval.

## P10 — Bulk art iteration (owner feedback, 2026-12-04)
Owner states current art is nowhere near production-ready; slight preference for open-bottom starter A but uncertain due to less consistent bases. Neither A nor B approved. Stop individual design playtest/selection gates; continue autonomous candidate generation and technical validation, then request only consolidated Studio batch review when warranted. No automatic default asset adoption. Retain current gameplay lighting. Two owner screenshots show A/B starter, plain green ground, pale route with visible edge seams, mottled gray rock and commander footing, gold/wood starter and gray blocky commander, persistent sidebar with tiny unlabeled-looking control and densely wrapped technical/reward text. Screenshot observations are assistant assessment, not confirmed root causes or separate owner requests. No evidence of frame rate, motion or controller behavior in stills. Improve coherence and production quality rather than polishing isolated primitives: consistent recessed/ground-contact support grammar by category (open lower frame permitted above common restrained footings), more deliberate hero silhouette, mechanically plausible mounts, selective bevels and texture detail, reduce mottled noise, preserve readable scale and stationary tower base. Expedition terrain requires designed material/edge treatment, subtle ground variation and environment composition without collision/path changes; UI needs compact readable icons, fewer repetitive labels, less permanent panel area and a visual hierarchy; diagnose blank-looking button before altering it. Coordinate UI presentation in separate batch; no changes to gameplay, economy or approved lighting. P10.01 first makes all 38 exact P8 models available in Asset Studio together, one-click sequential navigation and same-camera starter comparison; prefer Studio batches over isolated playable builds. P10.02 next: generate a coherent revised combat/foundation/environment batch (not individual approval), including a hybrid open-frame tower with restrained common ground contacts, stronger commander silhouette, rock/terrain material studies, and measurable native bounds/animation/performance budgets. P10.03 expand improvements to settlement/industrial families and P10.04 consolidated UI/art review; scope provisional. Preserve older immutable generations. Bulk owner review at milestone, no single-design questions. No production-readiness claim.

- [x] P10.01 bulk P8 Asset Studio import and review navigation native validation.
- [x] P10.02 coherent combat/foundation/environment batch (technical validation and Studio delivery).
- [x] P10.03 settlement and industrial art refinement batch (technical validation and Studio delivery).
- [x] P10.04 consolidated UI/art review (technical delivery).
- [ ] Future: bulk visual feedback and approval before any eventual main integration.

## P10.01 verified completion
Run 47468859573 passed all 38 exact P8 model imports, animation rosters, previous/next navigation and A/B comparison; all nine other triggered Studio/reference workflows also succeeded. Studio v0.30 ready. No final art approval.

## P10.02a — combat/environment source refinement batch
Separate revision-5 catalogs for 15 candidates: two starter variants, three combat towers, three environment pieces, six enemies and one commander. Retain prior gameplay bounds, clip rosters, native animation tests, fixed bases, selection and muzzle anchors, gateway aperture, source .blend and five views. New original palette: warmer muted timber with restrained directional texture, solid shaded masonry and metal instead of cloudy noise. Common low shoes and iron attachments, open-frame starter ties and launcher reinforcement, commander with independent footings and distinctive crest/visor/armor, enemy armor accents, lower asymmetric rock group with material zoning and border accents. Starter source remains editable and exported mesh surfaces merged per parent/material; explicit under-5200 triangle and max 20 object guard. Preserve P8 catalogs and existing gameplay lighting. Run separate local immutable P10 catalogs (inherited probe filenames/markers for compatibility); aggregate 15-model success only after native validation and cache reuse. No terrain/path mesh or UI edits in this first source batch; those need a separate scene-level presentation pass. P10.02b adds all successful generations to Studio together with earlier models; no individual owner testing gate. No game integration or production-readiness assertion.

- [x] P10.02a validate 15 revision-5 combat/environment candidates.
- [x] P10.02b consolidated Studio delivery; scene-level terrain/UI follow-up remains P10.04.

## P10.02a correction — native starter envelope
Run 47473205606 failed on imported AABB overhang for a merged starter A aiming mesh (z=-0.589976 vs allowed -0.551). Both Blender candidates were generated and passed measured actual vertices, animated yaw radius .469774 and 0.93m x 0.93m resting footprint; A 2776 triangles / 11 merged meshes, B 2904 / 12 (previous 5452/37 and 5508/39). Six related reference workflows passed. Correct P10 starter native probe to cache imported surface vertices and, when transformed AABB exceeds the original limits, test every actual transformed vertex at the same 25 animation samples and eight yaw angles; reject any real overhang/nonfinite vertex or bounds, retain fixed-base transform and socket checks and verify recoil returns to rest. This uses the proven P8 family/unit broad-phase + exact fallback, not a larger permitted envelope. Native retest required before claiming a false positive or publication; 13 other models did not yet run. Preserve existing art and cache, no main changes.

## P10.02a verified completion
Run 47475212459 passed all 15 candidates and all four cache-reuse checks. Exact vertex fallback sampled A 292 and B 92 overhanging boxes; actual geometry and recoil seam passed without changing bounds. Published generations: p10-starter-catalog c9b8fda9f21737dbb311eaa82bd3f189526ad626b0007636f17f3f66b930d2ca; p10-tower-family-catalog e4fa32b42fbf1d435a1cccc1a0b42a9fee917d34f9e809fedd56642512528c27; p10-environment-catalog 80d74430650be9d9f9c4fd9be5b1c18967ad5e80acac994980a825955985647e; p10-unit-catalog 208c5ddccc9c9d3137614f2775163365a47a1ccfcabb16083d6e06eaf8c37d1f. No errors in job logs. No physical graphical approval.

## P10.02b — Studio v0.31 consolidated combat review
Load the 15 exact P10 models as a separate all-or-nothing SHA-256 checked batch alongside all 38 exact P8 models. Default to latest batch if present. Batch previous/next wraps within selected batch; starter A/B comparison remains available, and each P10 model can be compared with matching P8 at shared camera angle/scale. Starter checkbox selects matched P8 instead of A/B. Preserve prior catalogs and old local paths; no main or lighting changes. Native workflow requires all 53 models import with expected clips, 15 matched prior comparisons, starter A/B comparison and navigation wrap. No individual user approval required; continue to P10.03 settlement families after green. Terrain/path geometry and HUD are separate upcoming presentation work. No release approval or performance claim.

## P10.02b verified completion
Run 47482478561 and standard Studio 47482478539 passed. 53 pinned models, 15 matched P8/P10 comparisons, starter A/B and batch navigation all technically validated. Studio v0.31 ready, no individual owner gate or gameplay integration.

## P10.03a — settlement source refinement
23 revision-5 candidate models in separate catalogs: 6 civic/landmarks (four HQs, research and commander halls), 8 extraction/early processing facilities, 9 storage/processing/power facilities. Match P10 combat materials, reduce bevel subdivisions, preserve ground contact and existing structural top height with chamfered sloped foundations rather than an enlarged ornamental slab. Add roof ridges, facade lintels and window separation, landmark-specific details, headframe braces, machinery housings, vents, structural supports and functional visual cues. Each model retains its existing footprint, sockets and exact clip contract (three storage models remain static), editable Blender source and five previews; native probes unchanged. Explicit max 6500 triangles / 60 mesh objects per candidate, not a measured FPS claim. Separate P10 catalogs with dependency-keyed reuse; no changes to P8 art, gameplay lighting or main. Narrow combat workflow trigger to its own four model directories; changing it may cause one cached revalidation. After native green, P10.03b adds all 23 to Studio with P8 comparison; P10.04 terrain/path and UI presentation remains separate. Art remains provisional; no intermediate owner approval needed.

- [x] P10.03a validate all 23 settlement models.
- [x] P10.03b consolidated Studio delivery with matched P8 models.

## P10.03a verified completion
Run 47485832976 passed all 23 models and all three cache-reuse checks; cached combat regression 47485832888 also passed. No errors in settlement job log. Geometry 596–1936 triangles, 9–24 mesh objects per model, below the configured budgets; no real graphical FPS measurement. Published exact generations: p10-landmark-catalog 54257af32030e2e67226278e09748464c9f2e5f669c0a591d5b270016489e4ea; p10-industry-catalog aa11ee823cbc078dfded3d99a4224e9312f9f055d3a2f49f88d802a488b5aae0; p10-power-catalog 0b7426b45bd746f44294f5ea1734da159191fbcafcbfd416bb457d549790ff07.

## P10.03b — consolidated Studio v0.32
Extend the pinned P10 batch from 15 to all 38 candidates, in the same asset ID order as P8 (starter, combat, environment, civic, industry, power, units). All 76 P8/P10 models remain available with exact generation/hash checks, matched prior comparisons and starter A/B mode. Batch navigation includes the 23 new settlement entries, with native smoke checking full roster, duplicates, category boundaries, all clips and comparisons. P10 remains all-or-nothing; if any required catalog is missing or corrupt the existing P8 batch and other catalogs remain available. No new individual owner approval gate; P10.04 terrain/path and HUD presentation follows green Studio verification. No main, lighting, existing gameplay or saved-data changes. Art not production approved.

## P10.03b verified completion
Run 47487488624 passed all 76 pinned models and 38 matched comparisons; all nine related workflows also passed. Studio v0.32 is technically ready. No production art approval.

## P10.04a — continuous terrain and route presentation
Isolated review on the known-good P9 combined gameplay pin 123e742ffb2639b1d4ac89dc8f5cdd6d78fd8dcd, not current main or player saves. Replace 27x19 expedition ground box with one vertex-colored mesh of identical extents and top, use restrained deterministic world-space greens; replace disjoint route boxes with one indexed mesh of the exact union of original 1.35m-wide rectangles at original .06m top, exposed side faces only, blended earth edges and subtle center variation. No overlapping top planes or internal box walls. Add subtle world-coordinate color variation to settlement biome surfaces without changing territory sampling, ownership tint, grid or placement. Use built-in material/vertex colors, no shader or renderer change, no lighting changes. Visual meshes have no collision or simulation authority. Native audit checks exact union area, committed top-triangle area and centroid coverage, indexed counts and finite vertex heights, bounded geometry; synthetic straight/L/overlap cases and original ground bounds. Full P8/P9 smoke and 3 layout resolutions for A/B retained. This intentionally isolates terrain changes using earlier P8/P9 art; P10 model integration and UI compaction are separate upcoming passes. No actual graphical quality or FPS confirmation yet. No manual test requested until consolidated review.

- [x] P10.04a validate terrain/path surfaces with native smoke and geometry audit.
- [x] P10.04b expedition HUD density/readability.
- [x] P10.04c consolidated P10 models + terrain/HUD review (technical validation and publication).

## P10.04a corrective pass
Run 47489777453 compiled without errors but failed the first actual expedition route audit, followed by incomplete-view errors. Original audit did not log individual predicates, so the exact failure is unconfirmed. A likely cause is float-derived Rect2 ends differing from adjacent starts by tiny ULPs, producing sliver or degenerate cells (the original box renderer skipped widths/depths <=.0001). Canonicalize rectangle boundaries to integer mm with strict .00002m round-trip check, compute coarse union occupancy and area using integer bounds, use double precision area and centroid accumulation, reject degenerate triangles, and print specific diagnostic fields on failure. Add synthetic fourth case matching real five-segment starter route, independently expected area 53.1225m². No widened limits, route/placement changes or lighting modifications. Retest both variants and all layouts; HUD pass blocked until green.

## P10.04a verified completion
Run 47491175586 passed both starter variants, four synthetic route cases, actual five-segment path 53.123 m² (1360 top + 48 side triangles), original native regression and all three layout/stress resolutions. No errors in logs. Rounding correction works; no native graphics/FPS approval.

## P10.04b — compact expedition HUD candidate
Layer only on validated isolated P8/P9 + P10 terrain pin. Fixed context title/status and always-accessible Help/Diagnostics footer, compact notice with original notice tooltip, 38px tower buttons with existing icons, smaller text hierarchy without removing wave/air warnings or reward totals, explicit localized Snap on/off toggle and contextual cancel button only during placement. Preserve current focus gate, control actions, reward strings and modal behavior; move focus before hiding cancel. No assertion about exact cause of prior blank-looking control. Retain existing right-side width, camera framing and all original gameplay. Verify native construction and utility bounds/containment/disjointness with inherited P9 audits at 1280x800, 1280x720 and 1680x1050 for both starter variants. No main edits; consolidated P10 asset integration remains P10.04c. No individual owner test until consolidated batch.

## P10.04b verified completion
Run 47492301184 passed compact HUD construction, all original terrain and native game checks, both starter variants and layout/stress at all three resolutions. No error lines in logs. No physical graphical approval.

## P10.04c.1 — integrated native review
Build temporary isolated trial packages from immutable P8 trial plus all seven exact P10 catalog generations already validated in Studio. Check all 38 GLBs, reports, Blender source hashes, five preview hashes, clip rosters and unique IDs. Use inherited P8 runtime materialization with 22 P0 replacements and 13 expansion replacements per starter variant, plus two decorative environment replacements (37 unique designs per variant; both starter alternatives across the two builds). Preserve remaining 34 legacy model bindings, effects, original inventory icons and all gameplay contracts. Verify exact replacement coverage, distinct P0 generation identities, immutable prior trial and staged copy hashes; no active cache pointer changes. Use verified cumulative terrain/HUD on pinned main 123e742ffb2639b1d4ac89dc8f5cdd6d78fd8dcd, not advancing gameplay main, for reproducibility. Native smoke and three layout/stress resolutions for each starter variant before any playable publication. P10.04c.2 after green publishes both isolated exports together, with separate review states and complete payload hashes. No individual asset testing requested. No visual or FPS approval claim.

- [x] P10.04c.1 validate integrated P10 models, terrain and compact HUD.
- [x] P10.04c.2 publish consolidated isolated review exports.

## P10.04c.1 verified completion
Run 47569385393 completed successfully. Integrated trial identity 9a161770f28a52852e4ce354f2486b48a21f02d1817da43912949fb35361fd29 (revision bf4543ea7df7c9774ac573d6e6338727cac61d18); exact P0 A 5c56d05973f501b3fdcf91c20c41bd973753aadcbc60c2097cddd86cfedb2efd and B 427abbae455a86eba6a9c45f755d9d722a84e971e34f54266e897c36666c3ae4. All 38 sources verified; 37 designs per variant; terrain, HUD, native smoke and all three layout/stress sizes passed. Logged P0 fallback=0, no errors. No physical art/FPS approval.

## P10.04c.2 — opt-in consolidated playable publication
Rebuild both isolated variants from the verified pinned main and exact P10 catalogs, require the same P0 generations, verify the temporary trial manifest and full file inventory, capture each native Linux export separately. Re-run the copied executables with isolated temporary XDG state, all terrain/HUD/game markers, all layout stress checks and zero error/fallback guards. Publish both together only after all tests, complete byte/SHA-256/executable-mode inventories and 5GiB free-space reserve. Separate cache p10-playable, no overwrite of P8/P9 reviews or active game. Launcher verifies entire payload before starting and uses separate review-state/A or B; no normal saves. After publication use existing Asset Studio for bulk model inspection or optional consolidated playable review (not individual model tests). Launch: source "$HOME/Applications/TowerToolchain/environment.sh"; python3 "$TOWER_BUILD_CACHE/p10-playable/launch.py" A (or B). Commands only usable after successful publication. Main integration and production visual approval remain separate; no automatic A/B choice. Gameplay pin retained for reproducibility, not latest main.

## P10.04c.2 verified publication — technical milestone complete
Run 47570366531 (job 145831564734) succeeded at revision 0db86c906cad37dc9ed84287a972013cc7d04d2b. P10 playable generation 4ff1884bd28e1e6b92f1a7326cb2a13a0b8e78a3fdfc4b3e7d3db4d90f25a5d1; publication trial 840a89e5385cfe51016305678cb80ac4bae8b9a7496353a5c7d8ad94664db6bb. Same exact P0 A/B identities as integration run. Each variant has 194 files, A 170407248 bytes, B 170410128 bytes; total 340817376 bytes. Both copied executable native smokes, all three layout/stress sizes per variant, P10 terrain/HUD markers and launcher complete file/mode/hash verification passed. No error lines or reported environment fallback. Cache: $TOWER_BUILD_CACHE/p10-playable. Existing P8/P9 and normal game remain unchanged.

### Consolidated visual review checkpoint
P10 technical work is complete, not production-art approval. Review the full 76-model batch in Asset Studio v0.32 when convenient; optionally use the consolidated playable A/B launcher, not separate tests for each model. Open timber is only a provisional preference, no A/B selection or active gameplay integration. Current main may have moved ahead of the deliberately pinned gameplay revision. Physical graphics, actual Steam Deck performance, visual polish and selection remain unverified. Next art pass should be driven by bulk visual feedback or an explicitly approved new direction, not another round of minor unreviewed refinements. No automatic merges, no required individual tests.

## P11 — Art pipeline replacement (2026-12-05)
Owner prefers starter A direction but considers P10 designs placeholders and the overall art unpolished. Owner authorized guided replacement pipeline. P10 remains technically complete and immutable, not approved art. Suspend primitive-driven roster expansion. See [P11 plan](P11_ART_PIPELINE.md) and [concept brief](P11_CONCEPT_BRIEF.md). Start small, free browser image-to-3D pilot; Codex/Blender finishing only after downloaded meshes; batch scene review before scale-up. No paid service, API spending, production release, or main merge approved.

- [x] P11.00 document guided pilot.
- [x] P11.01 provider readiness (owner account/access; Scout GLB exported).
- [x] P11.02 concept batch (three reference concepts; visual approval pending).
- [ ] P11.03 provider bakeoff.
- [ ] P11.04 Codex/Blender finishing.
- [ ] P11.05 Studio and scene vertical slice.
- [ ] P11.06 decision/expansion.

## P11.01–04 progress — first external Scout source
Owner confirmed Meshy Image to 3D access. Three isolated concept references generated (HQ, open-frame starter tower, hostile crimson Scout; friendly blue Scout variation rejected for hostile role). User reports HQ flagship preview impressive but export paywalled; no purchase made or authorized. User supplied actual textured Meshy 6 Scout GLB: Meshy_AI_Crimson_Iron_Prowler_20261206_texture.glb, SHA256 b032cbda4bc183e75f54330e9d729ada52312b66baaa8defe3748d2bc278f9f3, 18,879,488 bytes, 254,878 triangles, 166,300 exported vertices, single connected component after seam welding, 1 mesh/primitive/material, UVs, 3 embedded 2048x2048 base-color, metallic/roughness and normal images, no skins or clips. Model version owner-reported; license/credit usage and private/commercial rights for this specific export not verified. Keep raw file local, no production use until provenance resolved. P11.03 first source succeeded; remaining HQ/tower exports deferred pending finishing evidence. P11.04a static optimization trial: 3K/6K/12K targets independently decimated from untouched imported source, same .72 horizontal size and grounded origin, no inferred forward rotation, packed .blend and textured GLB, matched five previews for original and each candidate, exact original hash, GLB texture and UV checks, native Godot import/material checks, geometry bounds sanity, immutable local cache. Decimation may harm UVs, silhouette and surface detail; renders need bulk review, no visual approval. No attempt to fake movement on fused mesh. P11.04b after first results: inspect actual leg joint topology, choose segmentation or rigid weighting and build real Idle/Move clips, preserve runtime forward/orientation and bounds. Codex installation/auth not yet verified; optional local technical-art agent, not required for scripted CI baseline. Runner checks ONLY exact known filename in Downloads or exact hash archive; if not present, owner must supply file manually, never scan unrelated files. No gameplay, lighting or existing catalog modifications.

- [x] P11.04a static optimization and native import validation.
- [ ] P11.04b articulation and animation pilot.

## P11.04a verified completion and local Codex handoff
Run 47594874026 succeeded, job 145909401739. Exact static generation 7949bb6deec423f486ce09c830c775b229f2a876584463505cf6a52626302166; original 254878 triangles, optimized 3000/6000/12000 triangles exactly; all three native Godot geometry/material imports passed; no reported errors. Source bounds about .504 x .720 x .539m in Blender Z-up; 3K minimum Z -.00251m, 6K .000276m, 12K -.000033m; rest pose only. Embedded PBR maps retained; actual appearance, UV artifacts, articulation and frame rates unverified. Owner confirms source in Downloads and local Codex running. Next P11.04b local task documented in asset_pipeline/p11_scout/CODEX_TASK.md; owner pastes task to local Codex, work isolated outside Git, no push or gameplay changes. No requirement to install any other tool or generate more assets yet. Provider rights remain unverified for release.

## P11.04b report and P11.05a Studio reset
Owner supplied Codex report: 6000 triangle Scout, four articulated legs, 30fps Idle 2s / Move 1.07s, three PBR maps reportedly byte-identical, local sampled deformation within bounds and no ground penetration, scaled 97%, raised blue visor treated as forward. Hinge distortion and foot slip at speed remain unverified. DNS blocked fresh fetch; used cached fc0683c. Actual files need independent runner intake. Default Studio v0.40 reads only validated P11 manifest, no legacy scans or fallback primitives. Archive mode explicit; old models retained. Imported clip playback, pause/replay/speed and camera. Provisional reusable rig profiles in asset_pipeline/p11_rigs; actual armature/action library follows visual Scout review. No game changes or purchase.

- [x] P11.05a P11-only Studio and animated Scout intake validation.
- [ ] P11.05b Scout visual/gait review and actual reusable armature/action template.

P11 animated intake workflow: scoped discovery only inside owner-authorized ~/Applications/Tower-P11/scout-rig; select unique exact 6000 triangle GLB with Idle/Move and identical three PBR image byte hashes vs verified static generation. If absent/ambiguous, fail with actionable path; no scan elsewhere. Native import, actual motion transforms and loop seam (not independent skinned vertex bounds or foot sliding). Publish immutable hashed P11 candidate catalog. Validate empty/no fallback and real model playback in v0.40, keep archive smoke. Local Codex report remains unverified until run green. No gameplay integration. Rig/animation specifications are preliminary, not working .blend templates. Review forward, hinge deformation and foot contact before deriving actual reusable rig.

## P11.05a verified completion and Scout revision 2
Run 47596424484 (job 145914357695) succeeded: native animated import Idle 2.0s, Move 1.06666672229767s, exact 6000 triangle/PBR byte checks, Studio empty state count=0 and real candidate count=1 with legacy hidden. Candidate local source candidate/scout.glb; immutable catalog f0634b9975523cc7fbfc0926ef9c5c28ea4bc54397d07339fc83eefa9277b5dc. Legacy regression runs passed. Owner visual feedback: fairly decent, front/back mixed up and leg motion too small; close to correct quad walk physics. Preserve current gait; correct orange-eye front vs blue rear and initial 1.5x stride trial, not an owner-specified multiplier. See asset_pipeline/p11_scout/CODEX_REVISION2.md and provisional quadruped profile. No full re-rig or new model. Codex works on separate local copy and saves revision2/scout.glb; v1 remains untouched. Next intake must explicitly select revision2, not ambiguous discovery of both v1/v2. Actual deformed bounds/foot contact and visual acceptance remain open; previous intake verified motion transforms and seams, not independent skinned vertex or gameplay-speed checks. Draft actual rig/action template requested after correction, not yet created. No main changes.

## P11.05b revision 2 report and controlled intake
Owner relays Codex results: orange sensor now points Godot -Z, diagonal gait/timing retained; stance travel per foot 16 -> 24 mm (+50%), 6000 triangles, weights, UVs, embedded maps preserved; both Blender/Godot deformed bounds, loop seams and no sampled penetration reportedly verified. Move chassis lowered 3 mm, stance 2 mm rearward, most extended front knee ~13 deg bend. Some hinge deformation and actual game-speed slip unresolved. Codex also reports reusable quadruped Blender template, guide and embedded rebaker successfully tested on edited leg with 28 mm stance. Not independently inspected; no exact template file path supplied. Keep template local and provisional until actual files, mapping, scripts, license and reproducibility are verified; do not execute arbitrary embedded scripts automatically. Intake selects exact revision2/scout.glb only, verifies unchanged 6K triangle/PBR contract, rechecks native motion and seams, copies revision 1 only from exact immutable verified catalog f0634b9975523cc7fbfc0926ef9c5c28ea4bc54397d07339fc83eefa9277b5dc. Publish both versions with revision 2 first, selectable in Studio, older procedural models still hidden. Previous original files/generation untouched. Independent skinned vertex bounds, forward visual, hinge and foot contact checks remain separate; no production/game approval. Next: bulk Studio review of revisions and retrieve exact template .blend/guide/rebaker paths; build template verification and speed-matched test before freezing library. No paid generation or main changes.

- [x] P11.05b.1 revision 2 and exact revision 1 native intake.
- [ ] P11.05b.2 actual reusable quadruped template validation and gameplay-speed gait test.

## P11.05b.1 verified + Rig Studio initiative
Run 47597719621 (job 145918525228) succeeded: native R2 and R1 Idle 2.0 / Move 1.0666667, exact 6K and PBR checks, empty and two-entry Studio legacy-hidden smoke. Catalog 537a9eb3fb3f58c9180480bc79749798b4bcc38610b0f4471de953efb45a5851. Owner reports R2 better but leg movement distance still too small and proposes editable rig/animation Studio. Stop fixed Scout amplitude iterations; prioritize user-controlled rebake and reusable mechanical rigs, no visual approval. See [Rig Studio roadmap](RIG_STUDIO_PLAN.md). Mesh2Motion MIT app/CC0 assets candidate for local reuse; no fork/install/import done. RS-00 includes read-only GLB skeleton/clip compatibility inventory and exact Scout regression. Actual editor, adjustable gait, arbitrary joint editing, binding/retarget/export remain future work. Keep Asset Studio as review viewer; Rig Studio local authoring, backend Blender where useful. No paid services, main or older asset modifications. Actual Codex template paths/rebaker still unverified.

## RS-01a — Mesh2Motion selected as preferred codebase (owner direction)
Owner confirms M2M would work but included rigs limited; reuse its source code to build our own. Choose private/local derivative in The Tower asset tooling, retain Asset Studio and existing game. Actual upstream source inspected at Mesh2Motion/mesh2motion-app commit 342da14956893dab0d2a4687588c2ce09f423e01, tree 0f88cbe680abfaff4dc7b22223697f451b2d541d, .nvmrc 24.11.0, TypeScript/Three.js/Vite, lockfile. Code MIT (LICENSE-MIT.MD Scott Petrovic 2025), art rigs/animations CC0 per LICENSE-CC0.MD, but RigConfig includes per-model CC-BY/CC-SA declarations; preserve original licenses and individual third-party asset attributions, exclude unnecessary sample models from derivative. No public fork, new remote or publication.
Source findings: SkeletonType fixed enum of nine real types; RigConfig combines fixed rig_settings and static asset manifest; ManifestRig has skeleton, model, variations, animations. StepLoadSkeleton consumes config, StepEditSkeleton implements mirrored transforms and undo, StepWeightSkin has manual overrides and skinning algorithm; UndoRedoSystem snapshots transforms only (topology edits require richer transactional state). ImportedAnimationRetargeter explicitly humanoid chain mapping; don't assume arbitrary quadruped retarget. BoneClassifier uses anatomical name heuristics; mechanical rigid weighting needs explicit roles. Vite default dev host true; derivative must bind localhost and audit external calls before use with private models. Reuse frontend/viewport/edit and import/export where appropriate, then refactor registry, add dynamic custom rig import and save, topology editing, mechanical bind/weight options, gait parameter rebake and retarget; preserve upstream notices.
RS-00 run 47599246360 (job 145923401249) passed self-tests and actual R1/R2 inventory. Both have 13 named bones, one chassis + 4 hip/knee/ankle chains; R1 vs R2 inventory returns retarget_mapping_required because chassis intermediate ancestry and 8 knee/ankle local rest transforms differ. This is first-filter not proof of incompatibility. RS-01a introduces exact local upstream acquisition (read-only source snapshot, no npm install/build or upstream execution on Deck yet) and data-only custom profile registration against actual R2 GLB with semantic role mapping. Foot role is ankle bone, not sole contact. Stage cache $TOWER_BUILD_CACHE/rig-studio-upstream/generations/<upstream commit>. Independent native workflow pending. No actual browser editor yet; next audit locked dependency/install/build and isolate local-only baseline, then integrate registry into Mesh2Motion's rig selector. Preserve custom rig profiles outside vendor tree for reproducible patch series. No game/main changes, paid services or raw source model commits. 

- [x] RS-00 compatibility inventory validated.
- [x] RS-01a pinned Mesh2Motion source and custom rig registry validation.
- [x] RS-01b local baseline build and HTTP smoke.
- [x] RS-02a custom workspace and fixture validation.
- [x] RS-02b profile library build and unit tests.
- [ ] Browser visual smoke and owner review.
- [x] RS-03a temporary joint pose preview build and unit tests.
- [x] RS-03b experimental gait preview and exact Scout fixture.
- [x] RS-03c bend safeguard and mesh playback audit (quality issues detected).
- [x] RS-03d loop fix and Scout envelope fit validation.
- [x] RS-03e guarded append-only GLB candidate export and round-trip fixture.
- [x] RS-03f independent native candidate validation and private publication.
- [x] RS-03g three-entry Asset Studio comparison intake and smoke.
- [x] RS-04a editable skeleton template workspace and Scout fixture.
- [x] RS-04b static reference mesh overlay, presets and whole-rig fitting.
- [x] RS-04c stable launcher and build identity (404 resolved by restart).
- [x] RS-04d model-first UX and original animation playback.
- [x] RS-04e integrated Scout gait controls and export.
- [x] RS-04f direct point dragging and simplified interface (math/build validated).
- [ ] RS-04g real browser acceptance (native Chromium unavailable; owner accepts UX).
- [ ] RS-04h existing-rig pivot correction candidate and export.
- [ ] RS-04i native pivot validation, mechanical binding/weight correction.
- [ ] Owner visual review of Scout gait candidate.

## RS-01a verified and RS-01b local baseline build
RS-01a run 47600033596 (job 145925889650) succeeded: RS_CUSTOM_RIG_OK mechanical-quadruped-scout bones=13 and RS_M2M_SOURCE_READY 342da14956893dab0d2a4687588c2ce09f423e01 source-only. RS-00 regression 47600033554 passed. Next RS-01b uses exact staged snapshot, reads actual upstream lockfile (317 registry dependencies, integrity pins; esbuild/fsevents/workerd install scripts disabled), requires existing Node 24.x and npm; no installation of system packages. Isolated temporary source copy, minimal title/localhost config, sanitized build env (not OS sandbox), npm ci --ignore-scripts --no-audit --no-fund, upstream unit suite then Vite build, exact file inventory, licenses retained, copied artifact loopback HTTP smoke with CSP and traversal/host rejection, publish atomically separate build generation and launcher. Upstream logo and third-party samples retained as baseline only; not release distribution. No comprehensive security audit or browser/WebGL/actual private-model workflow validation yet. No custom rig editing, dynamic selector, stride rebake or game changes. Next after baseline: audit browser interactions, add real custom-rig UI and connect verified Scout template. If node/npm/network missing, report exact blocker, don't modify SteamOS. See asset_pipeline/rig_studio/README.md. Pending native run.

## RS-01b correction 1 — isolated Node provisioning
Run 47600399974 (job 145927038463) failed after RS_LOCK_POLICY_OK packages=317: RS_NODE_REQUIRED (Node or npm missing on PATH); no dependencies installed and no build/test/publish attempted. Compatibility regression 47600399825 succeeded. Fix: exact upstream .nvmrc Node 24.11.0 x64 via official actions/setup-node v6 pinned commit 249970729cb0ef3589644e2896645e5dc5ba9c38 (action schema verified); disable package-manager cache and latest-version checking. Runner tool-cache only, no sudo/system packages, no global npm config change. Preserve setup-node PATH across existing toolchain environment script; require exact runtime in Python as well. No change to source snapshot, dependency lock, lifecycle-script policy, artifact integrity or local-server constraints. Setup requires runner cache permissions and network access; not yet verified. Rerun baseline, don't proceed to actual custom UI until build and local HTTP smoke pass. No manual actions unless provisioning fails.

## RS-01b correction 2 — npm configuration isolation
Run 47600650787 (job 145927840294) provisioned exact Node v24.11.0 / npm 11.6.1 successfully in the runner tool cache and passed lock policy. Failed before npm ci at npm --version under sanitized env: npm 11 rejects double-loading /dev/null as user and global config. Fix: two distinct empty temporary npmrc files in isolated build HOME. No change to lock, registry allowlist, lifecycle policy or production files. Compatibility regression 47600650788 passed. Build/tests/publish still unverified; rerun. No manual actions.

## RS-01b verified / RS-02a custom workspace
Run 47600943071 (job 145928783984) passed 317 packages, 147 tests/20 files, Vite and HTTP smoke; generation f6ee471137476bd4d9268e333479e8b8dfbc7062712dc6bb41fdebc02c4e603e, 1339 files. Regression 47600943250 passed. Node 24.11.0 engine warnings from jsdom31 and w3c-xmlserializer6; retain successful pin this pass; future reviewed compatible Node upgrade, no suppressed warnings. RS-02a adds custom local workspace linked from baseline Create/Explore, using same Three.js GLTFLoader/OrbitControls/SkeletonHelper. GLB <=32MiB, read-only hierarchy, selected joint data, model/rig visibility, clip playback/scrub/rate, session-only JSON profile imports and unique-name match. Not retarget compatibility, binding, editing or gait rebaking. Five parser unit tests, exact validated Scout fixture via Node, HTTP route smoke. Actual browser/WebGL not verified. Scout remains local, not in build. No main or Asset Studio changes. Next browser smoke, custom rig registry persistence/editor and trusted rebaker. Pending validation.

## RS-02a verified / RS-02b profile library
Run 47602307995 (job 145933070785) passed 152 tests/21 files, actual Scout 13 joint fixture Idle/Move, Vite and loopback HTTP smoke. Published generation a61c44d14a996c1db79154b4d097e96f4cb4b48bd73463428c4307ee9713e4ab, 1345 files. Regression 47602308018 passed. Same Node engine warnings remain. User requested access; launch current generation in Konsole and open http://127.0.0.1:8765/tower/workspace.html, original create at root. Actual browser rendering not independently verified. RS-02b adds localStorage-backed semantic profile library (max 32 custom, 512 KiB, same origin/port), derive from named skin joints, edit role and clip requirements, import/export JSON and remove custom entries; immutable builtin Scout profile. Reject duplicate roles/joints/IDs, unnamed joints, malformed saved data, and report storage failure rather than pretending persistence. User model remains read-only and in-memory; no automatic skeleton or bind-pose changes. Six unit tests for library logic; actual browser UI smoke and owner review pending. No model or complete rig export, no skeleton editing or stride rebaking yet. Next: live browser review and pose/gait editing, not just further registry changes.

## RS-02b verified / RS-03a reversible joint pose preview
Run 47602644717 (job 145934130738) passed 158 tests/22 files, actual Scout fixture, Vite and HTTP smoke. Exact generation 33c48e8a113a21d94a14788fb7191e8ff388a3454774599deee2ed261191a39f (1345 files), regression 47602644730 passed. Same nonfatal Node engine warnings. RS-03a implements explicit temporary pose editing on a loaded skinned model after stopping clips and capturing rest transforms. Three.js TransformControls move/rotate gizmo, local numeric parent-space translation mm and joint-space rotation degrees, undo/redo (100 edits), reset joint/all and discard on exit or model reload. Never alters original bytes, bind matrices, weights or animation tracks. Numeric offsets absolute relative to session baseline; gizmo edits current pose. Numeric translation is parent-local, gizmo local axes may differ. Five new unit tests for pose math/history. No true rig rest/bind edit, topology editor, animation export, IK/stride rebake or visual acceptance. Pending native build. Actual browser interaction still unverified; owner should test existing published workspace. Next: inspect local Codex rebaker and implement measured gait controls; no main/Asset Studio changes.

## RS-03a verified / RS-03b experimental measured gait preview
Run 47603407577 (job 145936535843) passed 163 tests/23 files, Scout fixture, build and loopback smoke; generation 2cc62767a0e7a9a8470bb6b07be778918433a211f760ee0bccb6fd63089bb7f6, 1345 files. Regression 47603407620 passed. RS-03b implements local in-memory Move clip preview using direct role-mapped two-joint leg chains, authored gait phases and sampled baseline fore/aft ankle excursion relative to body, user factor .5–3x and chassis lowering 0–20mm, reach clamp, preserve segment lengths and ankle world orientation, quaternion tracks at ~60Hz, no source/weights/bind changes, no export. Numeric measure is full-cycle ankle excursion, NOT Codex reported stance 24mm, no claim of sole contact or actual game speed. Experimental bend plane, reach-only constraint (no collision/joint-specific hard stops or actual deformed bounds); visually inspect before accepting. Independent CPU fixture strips material/image references on a temporary in-memory copy of exact local R2 to exercise actual Three GLTFLoader, semantic chains, 1x and 1.5x+3mm trial, no original mutation; four pure tests. No arbitrary local Codex scripts executed, no external uploads, no main changes. Pending actual native validation; prior build remains valid. Browser visual and deformed mesh/loop/contact validation pending. Next after tests: owner preview, then export/independent validation and inspect reusable Codex template; keep existing Mesh2Motion workflows.

## RS-03b verified / RS-03c bend safeguard and independent deformed playback audit
Run 47604558613 (job 145940110434) passed 167 tests/24 files, actual R2 fixture, build and loopback smoke; generation ce409d57b3a6abb56a097f053be20746f66e51e2a016596e6af73326fc7909e0 (1345 files), regression 47604558620 passed. Actual 1.5x+3mm test full-cycle ankle travel FL 29.066->43.599, FR 29.061->43.591, RL 29.075->43.289, RR 29.063->43.054 mm; 12/264 reach-limited, minimum bend 0.095deg, unacceptable near-straight extension risk. RS-03c adds adjustable min bend 5–30deg default 10 (design choice; not measured physical stop), analytical reach cap, target/achieved travel and target-miss reporting, guards discard during pose mode. New independent replay uses actual CPU-skinned getVertexPosition on exact Scout geometry, 129 samples fixture and bounded 33 sample browser audit <=20k vertices, compares original/preview envelope, min knee, vertex loop seam, ground min Y. Fixture asserts sampled solver limit and reports replay quality flags (not falsely declares export-ready if fail). Browser reports warnings, no export. Actual contact/slip, hinge deformation, joint-specific limits and visual review still pending. Prior generation immutable; no game or upstream changes. Two new unit tests. Same Node engine warnings persist. Next inspect deformed playback audit results and correct quality before export.

## RS-03c verified / RS-03d loop sampling and Scout envelope fit
Run 47604894592 (job 145941166582) passed 169 tests/24 files, build and server; generation dd4656c1426b2ab683c1cbafc2c3cc9c61b21c4282ff2d97586a6853656df6f8, 1345 files. Regression 47604894583 passed. Actual 1.5x/3mm/10deg fixture: 18/264 reach-limited, max target error 2.720mm, ankle travel FL/FR 43.599/43.591, RL/RR 42.627/42.324mm; replay 129x7546=973434 vertices, min Y +0.470mm, min knee 9.99975deg, min Z -0.367317 outside -0.364 by 3.317mm, loop vertex seam 10.000mm (baseline 0.000081mm). Build green but quality NOT export-ready. Suspected sampling bug: resetting local transforms behind an active AnimationMixer may leave cached PropertyMixer values unchanged. RS-03d deactivates/rebinds action before restoring tree in bake, independent audit plays sequentially without external resets. Added constant-track loop regression, strict fixture gates for original and corrected loop, and bounded discrete search for highest tested acceptable factor <= request at unchanged lowering/knee (no model resizing, no timing changes). Explicit Fit Scout bounds action with 65 samples, fixture 129; quality checks include bounds, bend tolerance 0.25deg, seam <=2mm; fitting is discrete, not globally optimal, and may fail if no tested factor works. Report requested and fitted multipliers, no silent substitution. Require actual fixture fit >1 and improved all four legs before publication. Pending run; suspected root cause unverified until replay results. No export, actual sole contact, hinge visual, game speed or browser review yet. Prior build intact. Node warning unchanged. Next verify quality, then export candidate pipeline.

## RS-03d verified / RS-03e append-only candidate GLB export
Run 47605163764 (job 145942001237) passed 170 tests/24 files, Scout fixture, Vite and loopback smoke; generation 40cf6b64c55cc1143e883a482193b085790a5e044e75bbf5ae26e8bb63b9e975, 1345 files; regression 47605163757 passed. Loop bug corrected: 1.5x/3mm/10deg preview seam 0.000077mm but envelope exceeds by 3.317mm. Highest passing tested factor 1.15x at 3mm lowering, all four ~33.42–33.44mm full-cycle ankle travel vs ~29.06–29.08mm baseline, 0 clamps, max target miss 0.000022mm, replay min bend 14.037deg, min Y +0.483mm, min Z -0.363475m, seam 0.000080mm; no sampled envelope overrun. RS-03e candidate export for built-in Scout profile only: re-audit exact current preview 129 samples before browser download; append new float32 accessor/bufferView data and replace only generated Move rotation channels (and chassis translation when lowered), keep existing node/mesh/skin/material/image/texture tables, original BIN prefix byte-for-byte and Idle unchanged. New file suffix -gait-candidate.glb, no overwrite or game installation. Unit tests for GLB structure and failure cases; actual Scout fixture builds candidate in memory, checks original BIN prefix and all relevant tables/Idle, reloads geometry-only copy in Three, verifies duration, bounds and sampled quality. No textures decoded by headless fixture, browser visual test or native Godot candidate check yet; next independent Godot import and visual review before Asset Studio intake. Node warnings remain. Pending validation; prior published generation intact. No game/main changes.

## RS-03e verified / RS-03f independent native candidate validation
Run 47605543453 (job 145943181709) passed 173 tests/25 files, exact R2 export round-trip with original BIN bytes and Idle unchanged, 10995176 vs 10974732 bytes, 129-sample quality passed, generation 223ec1055c2ca66e54561ab9b5ee72f77b8fd08eb356f6073d4178f79c2a4c99 (1345 files), regression 47605543443 passed. RS-03f saves same fixture candidate in a private temporary directory, verifies catalog source SHA, imports baseline and full textured candidate in existing pinned Godot 4.7.2 native toolchain, reuses prior P11 import/material/6000 triangle/Idle Move loop checks plus exact 13-bone hierarchy and independent 129-sample body-relative ankle excursion, min bend and ankle loop seam. Gates >10% travel gain each leg, plausible baseline range, min bend >=9.75deg, ankle seam <=0.1mm. Candidate-only immutable publication in $TOWER_BUILD_CACHE/rig-studio-candidates/generations/<sha>/scout-gait-candidate.glb, manifest with SHA, recipe, native receipt and visual/runtime approval false; no current game/Asset Studio pointer changes, no public upload or model bytes in frontend. Native validation is bone transforms, not independent native skinned vertex bounds; Three round-trip already sampled those. Node engine warnings remain. Pending native run, no manual file placement. Next visual comparison and safe candidate intake, then editable skeleton library/topology. No release or runtime approval.

## RS-03f verified / RS-03g Asset Studio comparison intake
Run 47605879275 (job 145944233412) passed 173 tests/25 files, Three round-trip, native Godot 4.7.2 textured 6000-triangle import and Idle/Move, actual 129-sample native travel baseline ~29.1158mm all legs, candidate 33.2845–33.3138mm (+14.4%), min knee 14.0368deg and ankle seam 0.00006144mm. Native candidate generation b25e75ef6819ea361a55312067320e7f988deaf1ec8da2d7f6f9e1be9b9bf4bb, local Rig Studio generation 5e603685c15600bc43a923ab74f15d993aa7fc939c686fb622962e031c165bc5, regression 47605879327 success. RS-03g imports exact native candidate into a separate immutable three-entry P11 preview catalog, R2 remains first/default, new gait candidate second, R1 third; verifies prior generation and source hashes, candidate receipt hash/size, embedded PBR identity, 6000 triangle/clip contract, stages complete catalog, runs existing native Studio headless smoke against isolated temporary cache before changing current pointer under shared intake lock. Refuses to overwrite newer catalog, all originals retained; no gameplay or main changes. No paired side-by-side mode implemented; use Source or Batch previous/next and Move. Visual quality, sole contact and gameplay-speed sliding still unverified; owner visual comparison requested after successful publication. Prior legacy assets remain hidden. Existing RS native generation remains independent. Pending workflow validation. Note old manual P11 intake can reselect two-entry catalog if deliberately rerun; normal Studio refresh will see whichever current catalog was published. Next continue editable skeleton/template authoring while visual feedback pending.

## RS-03g verified / RS-04a editable skeleton template workspace
Run 47606585032 (job 145946455979) passed STUDIO_P11_OK count=3 legacy_hidden=true and published comparison generation 02dd217f59ef9f51b5d1854e7c2e030b0cb2c56a39186b8a7763b16a8732f579; all ten workflows at d6e26bc completed successfully. R2/default, gait candidate, R1. Owner visual review pending; no game activation. RS-04a creates separate /tower/template.html linked from model workspace: import single-skin GLB rest node geometry, collapse intermediate nonjoint parents into nearest joint-local TRS, validate unique IDs/names, parent acyclicity and finite transforms, visualize joint hierarchy in Three, select by list/viewport, empty templates, add root/child, rename, numeric local position/rotation, reparent preserving world transforms (reject shear), remove leaves only, undo/redo, explicit local draft save/restore and reusable template JSON export/import. Scope deliberately excludes skin weights, inverse-bind reconstruction, clip migration and modifying original GLB; separate skeleton geometry format, not semantic profile. Six unit tests plus exact Scout 13-joint fixture matching rest-world matrices to imported Three bones and reparent preservation. New Vite entry and HTTP smoke. Browser/WebGL visual/interactive checks still pending. No main or Asset Studio changes in this pass. Native candidate build creates an independent receipt per revision, does not replace existing comparison. Next: template presets, fitting to mesh and skin binding with independent validation; owner feedback helpful but not blocking. Pending build.

## RS-04a verified / RS-04b reference mesh fitting and starting presets
Run 47607015058 (job 145947823427) passed 179 tests/26 files, exact Scout 13-joint rest-world match and world-preserving reparent, native Godot and HTTP smoke; generation 6d5b8842f90a5c354df9813f221f2437007d7086d351200485881f0ee53a5007 (1353 files), all ten workflows successful. RS-04b adds static unrigged self-contained GLB reference overlay (32 MiB / 250k vertices, no clips/cameras/lights, no network), mesh visibility and x-ray joint overlay, four provisional starting templates (13-joint quadruped matching Scout role names, stationary turret, four-wheel chassis, biped), uniform fit to reference AABB with explicit coverage, whole-rig scale/XYZ translation, undoable changes and original mesh read-only. AABB fit is not anatomically/mechanically correct joint placement, no auto binding. Four math tests and actual Scout AABB containment fixture (uses existing rigged fixture geometry bounds, not browser static import validation). Pending native build and actual WebGL review. Existing gait comparison remains intact, no gameplay changes. Node engine warnings still present. Next bounded mechanical rigid weighting and bind candidate export, not automatic smooth skinning guarantee.

## RS-04b verified / RS-04c access and launcher reliability
Run 47607418676 (job 145949101606) passed 183 tests/27 files, Scout template rest-world and AABB fit (scale 1.485488), native regressions, explicit HTTP GET /tower/template.html 200 and loopback smoke. Published generation 157f7ef4b991fa595fcbc242fd11ed7a73d56ede3a15c149dcd9af882cc0f9e4 (1351 files); compatibility 47607418709 passed. User reported template URL 404. Likely stale running generation; actual desktop server not independently inspected. Existing launcher pins generation per process, restart required. RS-04c installs stable $TOWER_BUILD_CACHE/rig-studio-build/start.py beside current.json; validates current pointer, manifest and launcher hashes, selects latest successful generation, supports --check and --port, prints identity/direct URLs, clear bind-conflict guidance. Adds static /tower/build-info.json and direct template link to upstream home/create, HTTP smoke verifies identity and page. No auto-switch of a live server or killing processes; preserve unsaved drafts. Use same port for localStorage, alternative port has separate storage. New build pending. User can already launch last verified generation by previous commands. Prioritize access issue before skin binding; continue RS-04d mechanical binding after confirmation. No main/Asset Studio changes. Browser rendering not yet verified; Node engine warnings remain.

## RS-04c verified / RS-04d model-first UX correction
Run 47609165294 (job 145954616369) passed 183 tests, template HTTP 200, stable launcher check, generation f5c51d3ed5ec4843a6b3ef6418f886c33a83c06b0304fd4ee849af823d7a4db9 (1352 files), regression 47609165289 success. User confirmed template opens but confused by JSON, rig-only import, missing mesh and animation. RS-04d makes / and /tower/template.html model-first, single Open GLB for rigged/unrigged, original textured scene with actual skeleton overlay and authored Idle/Move clips, autoplay Idle/first clip on rigged load, play/pause/scrub/speed, Edit skeleton stops clips/restores source rest and displays editable draft on reference mesh. Save/load named local reusable rigs (32 maximum, 1 MiB limit, explicit overwrite/remove), JSON and legacy draft tools collapsed under Advanced backup; separate optional semantic mapping in advanced animation workspace. Existing pose/gait/export tools remain in linked advanced workspace, must reopen same GLB there for now; no claim fully merged. Template editing does not modify actual bound skeleton/weights/clips, binding remains pending; user reported real UX issue, prioritized this ahead of binding. Added three unit tests and actual Scout playback/rest restoration fixture; HTTP smoke checks new home and timeline. Browser actual rendering still requires owner test; same Node warnings. No gameplay/Asset Studio changes. Pending native workflow. Next unify advanced gait tools with model-first session and implement mechanical binding, avoiding extra JSON-facing steps.

## RS-04d verified / RS-04e integrated Scout animation controls
Run 47610297895 (job 145958188657) passed 186 tests, RS_MODEL_FIRST_PLAYBACK_OK Idle/Move/rest restored, HTTP and native regressions, generation be8581e0c519c9c14b0baa30e67de80baff942a88d844317da9e586b98afca53 (1352 files); compatibility 47610297929 success. RS-04e integrates existing Scout gait solver, fitting, 129-sample skinned audit and append-only candidate export into main model-first page; no re-open or JSON mapping needed for compatible Scout names/hierarchy. Original Move/Idle stay in timeline, temporary adjusted Move can be previewed, scrubbed, discarded or exported after audit, preset 1.5x/3mm/10deg. Shared ScoutGaitSession uses existing solver and exact source bytes, OriginalPlayback owns separate transient clip list and removes cached preview. Two new unit tests plus actual Scout integrated fit/export byte identity and discard fixture. Fix skeleton visibility checkbox in edit mode and saved rig guidance. Advanced custom mapping/bound pose gizmo remain on legacy workspace; no mesh binding or animation retargeting yet. No main/Asset Studio changes. Browser actual interaction still unverified; previous generation intact until native run passes. Next integrate bound pose editing and mechanical binding; user can review model-first interface now.

## RS-04e verified / RS-04f direct viewport editing and simplified UX
Run 47610868759 (job 145960036911) passed 188 tests, RS_INTEGRATED_GAIT_OK export byte identity and discard, HTTP and native regressions; generation 0cd3e8c8136bc0ab204311d6c0fc54d6cc7b2caf568c2dc02ad43e0b5e0ee775, regression 47610868910 success. Owner feedback: too complicated, no drag/drop points. RS-04f prioritizes direct screen-plane drag of visible point in Rig mode (capture before OrbitControls, preserve other points including children, release one undo entry, Escape/cancel rollback), front/side/top/3D camera presets, GLB drop into viewport, short Rig/Animate switch, compact visible actions and collapses numeric fitting/point properties/hierarchy/JSON/advanced gait checks. Existing gait and named rig library retained. Three new math/history tests and actual Scout world-position fixture; actual pointer interaction and browser visuals still not verified. Direct drag edits the rest skeleton draft over original model; NOT skin binding or animation retarget, explicit notice. No new page or game changes. Next prioritize usable skin binding/export and browser acceptance rather than expanding settings. Pending run.

## RS-04f verified / RS-04g actual browser acceptance gate
Run 47611219489 (job 145961105234) passed 191 tests/29 files, RS_DIRECT_POINT_FIXTURE_OK and integrated gait/native regressions, HTTP; generation 9ea15346ffe1109d8efbb057c9d1c4a0afd1a8e7d8d39d9133834af6b4d58912 (1352 files), compatibility 47611219445 success. User usability feedback prioritizes simple direct point placement; no extra user-visible controls or binding changes until actual browser interaction assessed. RS-04g adds independent native Chromium CDP acceptance against exact immutable generation on a kernel-selected loopback port with sandbox enabled, temporary isolated profile and sanitized environment, no install or external upload. Checks real mouse drag on a simple root, undo/redo, Escape cancel, full actual Scout file chooser import/animation timeline, actual Scout point hit/drag/undo and return to Animate, no runtime exceptions. Uses known system browser only; if absent reports explicit RS_BROWSER_NOT_AVAILABLE and optional known Flatpak inventory, NOT a passed browser test. Existing browser profiles untouched. No published build changes. Browser acceptance pending; if unavailable owner must try direct drag in Desktop browser or authorize suitable headless runner setup. Then mechanical binding, preserving simple workflow; do not claim template placement binds skin. Existing Node warnings remain. No main/Asset Studio change.

## RS-04g browser availability / RS-04h existing-rig correction pilot
Run 47611534079 (job 145962093584) completed with RS_BROWSER_NOT_AVAILABLE; Flatpak Brave and Firefox detected, no supported native Chromium. No real browser test ran; owner says current UX better and wants to retain it, avoid frequent manual testing. Codex/Blender remains primary authoring, Rig Studio lightweight correction. RS-04h implements translation-only correction for existing single-skin TRS GLBs with same names/topology/rotation/scale. Recompute inverse binds via inv(new world)*old world*old IBM to preserve rest mesh, adjust translation-key values by local rest deltas (CUBICSPLINE tangents unchanged), preserve all original BIN bytes and mesh/material/image data, keep animation clips. Apply correction & preview loads a separate candidate in same session; Export corrected GLB explicit; originals untouched. Restricts unsupported topology/rotation edits, shared mesh movement and invalid accessors. Unit tests and actual Scout full geometry-only roundtrip checks rest deformed vertices, joint positions, clips and source binary prefix. Animation motion after pivot changes is not independently contact/envelope validated; native full textured pivot candidate test next. Unrigged auto-binding and weight editing remain pending. Added CODEX_REFERENCE_LIBRARY.md with verified source candidates and scoped intake policy; no third-party download or install. No main or Asset Studio changes. Pending build. Next native corrected GLB probe and automated browser path using compatible isolated browser if available; no manual test requirement unless actual blocker.

## RS completion / P11.05c actual asset production
RS-08b passed all 13 workflows at 60f5156; technical tooling complete for correction/review, not artistic approval. Resume actual Scout source-art QA with independent native deformed-vertex comparison of exact R2 and published gait candidate. New workflow steamos-p11-scout-deformation.yml records bounds, loop seams and provisional foot-ground diagnostic; not contact/visual/runtime acceptance. No new art purchase, main edits or existing model replacement. Pending run; see P11_ART_PIPELINE.md.

P11.05c audit 47622455619 failed rest reconstruction (801mm difference to unskinned source); existing optimization passed. Correct mesh-space transform and independently check raw GLB weighted world rest point cloud both directions before any animated mesh conclusions. No asset change. Pending CI.

P11.05c corrected audit 47623006251 passed: raw/native rest error .0106262mm, 7546 vertices/6000 tris, both candidates no sampled penetration, gait travel ~33.30mm vs R2 29.12mm (+14.4%), gait envelope only .534mm rearward margin. P11.05d measures signed/absolute foot-region ground-proxy stance velocities against current reviewed main cdd2ed9 (4.5/3.5 world units/s), without changing gameplay or forcing retiming. Pending CI. Actual visual facing, rights and game-speed presentation remain open.

P11.05d verified: both 680cb7d workflows passed, 47623517150 confirms ~98.87% starter / ~98.54% level2 mean stance residual for improved Scout. Freeze best technical gait preview; do not blindly retime or alter simulation speeds. Real source-art expansion P11.06a starter tower awaiting owner-selected textured GLB; prepared local Codex task asset_pipeline/p11_tower/CODEX_TASK.md. HQ/tower exports not confirmed. No more generic tool iterations, placeholder models, purchases or production changes. Coordinate eventual movement presentation/rights/visual gates separately.

P11 owner live review rejected Scout: tiny, out of style, near-static limbs, too fast. Pause next model. Main local preview presentation correction + independent actual R2 stronger-gait Move-only trial pending CI. Future moving enemies require Move, not Idle. New gait must demonstrate ≥50mm foot travel and ≥28mm lift, ground and seam checks before game pin; no automatic promotion. Style/silhouette redesign still necessary if this art remains incompatible.
