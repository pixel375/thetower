# P11 — Art pipeline replacement and vertical slice
Status: planned, 2026-12-05. Owner authorized a guided pilot, not purchase, release integration, or a final style lock.

## Why change
Owner feedback on P10: starter A looks better than B, but models still look like placeholders and the overall game lacks a polished visual identity. A is a directional preference (open lower structure), not approval of its mesh. Stop generating new full rosters by assembling Blender primitives. Preserve the technically verified P10 packages, 76-model Studio review, animation/socket contracts, runtime staging, game code and existing approved lighting. Do not delete older generations or merge to main. Blender remains a finishing tool, not primary design generator.

## Target direction
Original mature, colorful stylized 3D miniature world. Early tier: substantial timber frames, sculpted stone, iron fittings, coherent proportions, selective hand-painted/PBR detail, designed silhouette and negative space; avoid toy-block assemblies, photorealism, noise, random decoration, or copying another game's assets. Maintain family visual language through later industrial/mechanized/futuristic eras. Readability at game camera and 32/64px icons takes priority over close-up complexity. Open-frame starter, grounded consistent supports; base stationary, only weapon attachment rotates. Preserve four HQ progression designs and tier-star conventions. Exact art style remains provisional until the pilot is reviewed in a scene.

## Milestones and guided gates
| Stage | Deliverable | Owner action | Exit criteria |
| --- | --- | --- | --- |
| P11.00 | Document plan, freeze primitive roster iteration | None | Plan committed on assets/development |
| P11.01 | Provider readiness | Create free Meshy account or report access issue; no purchase/API key | Browser image-to-3D and free downloadable GLB option confirmed |
| P11.02 | Concept batch | One consolidated art-direction choice, not individual models | Original coherent concepts: HQ T1, starter open base/weapon, scout; isolated single-object reference images for generation; retain prompts/reference hashes |
| P11.03 | Three-model generator bakeoff | Upload reference images into provider UI and download textured GLBs (assistant guides settings); optional alternate provider if needed | Usable geometry and textures, topology/UV inspection, cost and time recorded; no API automation yet |
| P11.04 | Local Codex + Blender finishing pilot | Install/authenticate local Codex only when ready; provide local paths to downloads; no secret sharing | Repeatable import, scale/orient, split mechanical parts, pivots, animation, decimation/retopology if needed, UV/textures and export; render comparisons |
| P11.05 | Asset Studio batch and scene slice | One bulk review of polished models in coherent expedition/settlement scene | Aesthetic review, native Godot checks, actual camera/thumbnail and animation readability; record FPS/frame time on Deck |
| P11.06 | Decision and expansion | Approve pipeline/budget or change provider/direction based on evidence | Only if pilot meets quality bar: extend to lumber harvester, commander, rock/vegetation and scene set, then batch remaining roster; build paid API only after explicit budget approval |

Initial three-model scope is intentionally smaller than the full seven-category pilot: one architectural, one articulated tower, one mechanical enemy. The extended vertical slice includes lumber harvester, commander, rock/vegetation and a complete sample expedition. Do not request individual asset approvals. If a candidate fails, iterate internally within capped trial budget or compare alternate provider; do not regenerate 38 unreviewed models. A licensed professional asset pack or commissioned artist is a fallback if AI quality/rigging fails.

## Tools and budget
- Start with Meshy browser UI; free plan offers 100 monthly credits, limited downloads (including free Lite where available), CC BY 4.0 commercial use with attribution for free outputs per published terms. Free/public pilot is not private production IP. No paid sign-up, API keys, credit purchases or automated external calls without owner's explicit consent. If free export blocked, stop and report options.
- Tripo browser as alternate quality/segmentation test if necessary; its free outputs are noncommercial per official pricing. Never include those in a release. Paid/private rights and terms must be checked at generation time. Rodin/other tools or licensed assets only if evidence warrants.
- OpenAI Codex CLI on Linux for local technical art and pipeline, not primary mesh design. Use ChatGPT-authenticated Codex if available, within plan limits; no API key by default. Work on separate asset-only branch/worktree or staging directory, with reviewable diffs and explicit file scope. Never assume remote Codex has Steam Deck GPU/files. Keep Blender 4.5.1 and existing Godot/native pipeline. No risky install changes to immutable SteamOS base, no root, no overwriting normal launcher/saves.
- Local open-source generators are optional later on suitable GPU hardware; no requirement to train or run them on Deck.
- Record observed cost per usable asset and iteration count before proposing subscription/API automation. Check commercial license, privacy, attribution and output ownership for each asset at generation time. Before release, retain rights record and required credits; generated artwork alone is not proof of exclusive rights.

Provider source links checked 2026-12-05:
https://docs.meshy.ai/en/webapp/pricing
https://www.meshy.ai/pricing
https://www.meshy.ai/topics/3d-printing/how-to-convert-image-to-3d-for-free
https://www.tripo3d.ai/pricing
https://www.tripo3d.ai/product-doc/getting-started/pricing-credits
https://learn.chatgpt.com/docs/codex/cli

## Model production contract
Generate a clean reference per object with centered isolated subject, readable silhouette, full geometry in frame, three-quarter view, neutral background, no text/labels or ground scenery; avoid a multi-object contact sheet as input. For tower, generate or segment base and weapon as separable assemblies; if provider cannot isolate a useful part, test alternative before claiming animation-ready. Preserve design reference as separate file. Archive untouched original downloaded GLB and source references locally outside tracked repo, record hash/provider/model/task/date/license, intended stable asset ID, prompts, generation and finishing settings. Do not commit credentials or bulky raw models by default. Verify imported scene has no unwanted nodes/cameras/lights, finite geometry, positive scale, consistent Y-up Godot coordinates and runtime forward direction. Normalize footprint/origin, preserve stationary base and existing named aim/recoil/muzzle hierarchy; preserve actual animation contracts for enemy/tower/building. Retain editable Blender file, game GLB, textures, views and 32/64px icons. Verify bounds during motion, loop seams, clip roster, textures and normals, no duplicate or floating faces, collision unchanged. Use measured triangle/texture budgets as starting proposals; optimize only after checking readability. Asset Studio integration should accept immutable external-source candidates alongside P10, with provenance/rights checks and native smoke.

## Acceptance
Compare P10 and P11 under identical gameplay camera, lighting, scale and zoom with a coherent scene and thumbnail sheet. Technical tests are necessary, not artistic approval. Rate silhouette, coherent materials, visual interest, believable mechanics, scene cohesion, gameplay readability (especially path and buildability), and actual measured performance. No production claim until bulk visual feedback and commercial provenance resolved. No main changes until explicit approval and new compatibility checks against current main.

## Immediate next step
Owner opens Meshy browser free account (no card); confirm access to Image to 3D and which model/export options are free. No image generation, account creation, or 3D conversion has been performed by assistant in P11. Next guided step is concept batch, followed by converting original images. Codex setup comes only after initial exported meshes exist. If provider access is blocked, select an alternate path before paying.
