# P7.09 — Gameplay visual follow-up

Owner screenshots reviewed. Expedition: temporary single ground surface, disjoint route rectangles (same 1.35 visual width), open timber portal instead of brown spawn cube, shallower 18/28 camera and usable-width fit with reticle projected onto logical focus. Remove decorative grass/path overlays pending inspection; source assets retained. Settlement: stage HQ model by existing MaximumUpgradeTier (clamped 1–4), update on tier change, T1/primitive fallback, remove dark deposit pad and reduce grid contrast. No core, save, combat, placement or content changes. Visual causes and effectiveness require actual playtest; UI icons/panel, lighting/foundation style, final spawn art and expedition HQ variants remain follow-ups. Main gameplay session's recent changes retained. Native validation pending.


## Native compile correction
Run 47249074072 failed on both platforms after 11,205 core assertions passed: local spawn position `start` shadowed the wave-start Button field and loop variable `side` collided with the sidebar local (CS0136, CS0029, CS1061, CS1503). Rename only to `portalOrigin` and `postSide`; preserve portal, path, camera, HQ, assets and all UI behavior. Corrective native workflow pending. Visual effectiveness still requires physical review.
