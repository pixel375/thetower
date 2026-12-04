# Owner visual playtest observations — December 3, 2026

Basis: six owner-provided screenshots in asset development conversation; no assertion of exact executable revision from screenshots. Main fit commit 7cbced9 and native build 47243988375 passed; historical fit correction 47244006210 passed. Inspected main bb0f899eb91d57b77f87da37644da96c70a59d37.

| Priority | Observed | Proposed next step / owner |
|---|---|---|
| High | Expedition towers occupy small screen area and show little side detail; large surrounding empty space. | Main camera fit/angle trial with usable viewport, preserve simulation. Source FitMap size 25; camera offset (0,24,18). |
| High | Triangular terrain artifacts and visible route seams; brown spawn cube. | Asset/main: diagnose grass/path depth overlap, mesh geometry and joints; candidate spawn gate, keep route geometry. Cause not yet proven. |
| High | Build toggle overlaps panel, especially Manufacturing. Long building labels crowd icons. | Main UI: fixed icon column and text wrap/ellipsis, responsive layout, dedicated toggle space. Existing ExpansionArt.Icon and P0Art.SetIcon source paths; no proof of missing icon files. |
| High | HQ level 13, T2, still primitive visual. | Main: bind staged HQ T2–T4 by approved civilization tier; source presently attaches hq unconditionally. Do not change progression or use separate models for normal upgrades. |
| Medium | Settlement foundations look thick/rounded; deposit pads dark; heavy grid lines/shadows. | Asset geometry and main lighting/grid trial; blend with ground while respecting footprint and deposit visibility. |
| Medium | Industrial buildings still visually small relative to landmark structures. | Check visual hierarchy after camera/grid/lighting changes; targeted source model revision if needed. Oil power plant previously flagged body depth .680. |

No screenshot file copied into repository. This is a visual review and handoff, not a claim of fixes or art approval. P8 remains deferred.


P7.09 main 27602aa, corrected in 1c90e32 (native run 47249846527 passed); P7.10 main e0043423ff5388f48164e4a2687c7cf54ce13434 implements bounded construction scrolling and fixed-size build icons. Owner additionally requests full game-like UI and inventory redesign; deferred to dedicated P9 (main TODO.md and asset TODO). Physical visual acceptance not yet established.

P7.10 run 47250374996 passed. P7.11 main 62560e72273f2f9bcb4ca734c1ebb89ddfa00ddf: ambient fill, reduced direct light and shadow opacity trial for both worlds. Native check pending; actual shadow edges and visual clarity remain physical review items.

P7.11 native run 47253957846 passed. P7.12 main 3ad51168c1f2dd22e3c5e4b49616aef0823f20ed: bounded settlement foundation recess and thinner non-shadow-casting grid. Native validation and physical review pending; not a source geometry redesign.

P7.12 native run 47254582422 passed both platforms: 23 foundation models audited, 18 recessed, five unchanged. P7.13 technical review complete; actual visual acceptance pending current-build screenshots. Main consolidated checklist in docs/P7_CONSOLIDATED_VISUAL_REVIEW.md; no further blind scaling or broad redesign before review.

Second owner physical screenshot review (2026-12-03): T2 HQ, fixed Build overlap, improved icons, path artifacts no longer obvious, Save & exit accessible, idle power readable. Visible overexposure and thin fragmented grid; expedition map still vertically compressed. Main e2b7d66ce467257d5eb03d2efc0495ceac8dfbc3 applies provisional lighting/grid/camera corrections; native and renewed visual validation pending. Exact executable revision not proven by screenshots. See main docs/P7_CONSOLIDATED_VISUAL_REVIEW.md.

## P7.15 — Third physical screenshot review, 2026-12-04
Owner supplied two screenshots (settlement overview and paused L1T1 expedition) showing the corrected lighting, restored grid continuity, T2 HQ, resource deposit integration, construction menu spacing, and expedition camera/path. P7.14 native workflow 47268940881 and subsequent main workflow 47272101159 passed. The third review indicates the overexposure is substantially reduced and current lighting is suitable as a provisional prototype baseline; freeze the current sun .78 / ambient .22 / shadow opacity .80 settings rather than continuing blind tuning. Screenshots do not establish the exact executable revision, animated clearance, controller behavior, performance or final owner acceptance. The owner supplied images without explicit approval; visual assessment is assistant review only. No original screenshot binaries committed.

Remaining non-blocking visual work: broad white landmark foundations and inconsistent industrial/landmark visual vocabulary; plain rectangular expedition terrain, small tower silhouettes, edge-on temporary portal, sparse environmental detail; dashboard-style HUD and inventory. Defer broad geometry/style changes to P8 and game HUD/inventory overhaul to P9. Keep P7 technically complete and the current prototype visual baseline provisionally stable; do not claim final art approval or M04 acceptance. No new code changes; main gameplay proceeds independently. Further changes only for concrete interaction/rendering regressions or agreed art/UI direction.
