# Physical playtest visual reference — 2026-12-03

Source: six owner-provided screenshots in the The Tower development conversation (settlement overview, storage build list, manufacturing build list, power build list, inventory/HQ inspection, paused L1T1 expedition). They are reference evidence for the later design pass, not an instruction to change the art style. No original screenshots published to the public repository. Exact display settings and input mode not established from these images.

## Visible observations

- Settlement: stylized 3D models are readable and consistent with the current early-civilization palette. Main buildings have distinct shapes; upgraded ordinary facilities use overhead stars. Preserve the stationary base and tier-star rules.
- Build menu: lower-left Build toggle visibly overlaps the construction panel in extraction/manufacturing views, including the hint/Construct region. Storage and power are close to the same boundary. Long button labels crowd available width; some icons shrink to a sliver or disappear (liquid storage, crafted warehouse, solar, long manufacturing labels). Do not infer missing source assets solely from screenshots.
- Inventory: scrollable list is present; current power summary wraps awkwardly across lines. Installed capacity 80, demand/supply 0/0, 100% represents idle rather than actual generated electricity. Distinguish idle/no load clearly; preserve actual versus projected values. "Starting inventory" label is outdated for developed settlements. Right-hand HQ inspection has a large unused vertical area; shown HQ13/T2 with early-era visual. Confirm intended HQ model switching and art readiness in later era integration.
- Expedition: top status bar legible. Right sidebar is dense, long text wraps, and the bottom Save & quit control is partially below the visible boundary. Build tray is wide, text-first, crowded near bottom; game board occupies a smaller region than the available viewport. Path corners show overlaps/seams; several triangular-looking terrain artifacts are visible. These are visual symptoms, not diagnosed mesh/shader causes. Review ground/path alignment, shadow/depth conflicts and map framing at normal and zoomed views.
- Screenshot includes desktop shell; distinguish game viewport from external OS taskbar. No device performance claim, controller assessment or full UX approval inferred from still images.

## Proposed later design acceptance checks (not owner-approved final design)

1. No overlap between Build toggle, catalog, construction hint or action controls; all four categories fit or scroll gracefully at Steam Deck 1280x800 and desktop sizes.
2. Fixed readable icon area and flexible text layout, no tiny/clipped icons or labels; keyboard/controller focus can reach every item.
3. Compact, clearly labeled idle grid state; power warning and inventory remain readable without excessive wrap. HQ inspection uses content-driven space; verify separate major HQ-era visuals against owner progression decision.
4. Expedition sidebar and build controls remain reachable at smaller viewport sizes, with compact stats and scrolling where necessary; preserve required always-visible HQ/coins/wave. Check selected/unselected tower layouts and controller navigation.
5. Inspect expedition terrain/path seams and triangular artifacts at multiple zooms and native hardware, retain stationary tower bases, check asset scale and clarity before changing visual direction.
6. Review all against owner screenshot evidence and seek physical playtest confirmation; no art/balance approval implied.

Priority: interaction-blocking clipping/overlap first, then readability/layout, then world/path polish. Keep existing gameplay and save behavior unchanged during visual-only passes.
