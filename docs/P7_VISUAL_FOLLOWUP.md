# P7.09 — Gameplay visual follow-up

Owner screenshots reviewed. Expedition: temporary single ground surface, disjoint route rectangles (same 1.35 visual width), open timber portal instead of brown spawn cube, shallower 18/28 camera and usable-width fit with reticle projected onto logical focus. Remove decorative grass/path overlays pending inspection; source assets retained. Settlement: stage HQ model by existing MaximumUpgradeTier (clamped 1–4), update on tier change, T1/primitive fallback, remove dark deposit pad and reduce grid contrast. No core, save, combat, placement or content changes. Visual causes and effectiveness require actual playtest; UI icons/panel, lighting/foundation style, final spawn art and expedition HQ variants remain follow-ups. Main gameplay session's recent changes retained. Native validation pending.


## Native compile correction
Run 47249074072 failed on both platforms after 11,205 core assertions passed: local spawn position `start` shadowed the wave-start Button field and loop variable `side` collided with the sidebar local (CS0136, CS0029, CS1061, CS1503). Rename only to `portalOrigin` and `postSide`; preserve portal, path, camera, HQ, assets and all UI behavior. Corrective native workflow pending. Visual effectiveness still requires physical review.

## P7.10 construction catalog
Corrected visual build 47249846527 passed. Bounded construction ScrollContainer follows focus; bottom offset -76 preserves space above Build toggle at -60. Fixed 24x24 resized icons avoid shrinking when text is long; labels use ellipsis and full name/cost tooltip. Native smoke exercises all four categories, expected card counts and fixed icon dimensions when required art is staged. Physical layout confirmation still needed.

Owner requested eventual complete game-like UI and inventory redesign, rather than dashboard look. Recorded dedicated P9 in TODO.md after prototype visual stabilization and coordinated art direction. No full redesign started.

## P7.11 lighting and shadow readability
Construction UI workflow 47250374996 passed. Shared WorldLighting uses warm directional light at .95 energy (previous 1.20 settlement / 1.25 expedition), cool neutral ambient fill .55, shadow opacity .72 rather than full opacity, retaining existing sun angles. Camera-local environment preserves clear color and avoids shared WorldEnvironment conflicts. Existing world entry smoke verifies both actual lighting profiles via IsReady; no gameplay, collision, asset source or renderer changes. This is a provisional contrast adjustment, not verified penumbra/soft-shadow filtering or art approval. Native validation and physical visual comparison pending. P9 full UI/inventory redesign remains deferred.

## P7.12 foundation and grid refinement
Lighting run 47253957846 passed. Settlement-only optional visual foundation recess identifies a broad shallow mesh at the lowest plane (at least 70% of each horizontal model dimension; 4–30% of overall height). Lower fitted model by at most .09 units, including the .03 ground-plane gap, hiding at most 30% of candidate plinth thickness; no changes to mesh scale, animation hierarchy, tile placement or tower/expedition bases. If no qualifying plinth exists, leave unchanged. Fitted visible top and tier stars account for recess. Native package audit expands to all 23 mapped structures including three staged HQ variants; verifies recess limits, requires at least one eligible model, logs which models qualify. Grid lines thinner and no longer cast shadows. This is a non-destructive presentation trial, not source remodeling; visual intersections and proportions require physical verification. P8/P9 deferred.

## P7.13 technical consolidation
Native run 47254582422 passed both platforms; 23 structure audits, 18 recessed, five unchanged. See docs/P7_CONSOLIDATED_VISUAL_REVIEW.md for validated evidence and physical review checklist. P7 technical implementation complete; visual approval remains open. P8/P9 deferred.
