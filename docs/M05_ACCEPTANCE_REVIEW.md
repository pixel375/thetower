# M05 — Industrial expansion: prototype acceptance review

Reviewed 2026-12-05 Winnipeg time, pass 59. Verified implementation baseline: `0dd53af80114c39c45ea6d251f44614298d22edc`, [run 47610176911](https://github.com/pixel375/thetower/actions/runs/47610176911). This is a scoped automated readiness review, not owner approval, full specification completion, or final art/balance certification.

## Verified execution
- [SteamOS self-hosted job](https://github.com/pixel375/thetower/actions/runs/47610176911/job/145957808007): 65,026 deterministic core assertions; native editor and export smoke; PHP/MariaDB disposable checks; normal restart, corrupt-primary recovery and forced-termination recovery; cleanup passed.
- [Windows hosted job](https://github.com/pixel375/thetower/actions/runs/47610176911/job/145957807876): 65,026 deterministic core assertions, native editor/export and file boundary passed.
- Aggregate job succeeded. Expanded entry/restoration marker observed in SteamOS seed, resume, recover and crash-resume logs. No current failed run. No conclusion about the earlier native finalizer root cause or physical frame rate.

## Criterion review

| Requirement | Implemented and exercised prototype scope | Remaining / deferral candidate |
|---|---|---|
| D-03 land expansion | Cardinal adjacent gem/level checks, special victory, warning and atomic debit; native paid T1/T2 route to outer plot | Price/level curve; outer ring currently all T2-gated, distinguish routine vs special expansion in future balancing |
| D-04 exploration | Public terrain/resource/requirements; hidden richness and stable opportunity; no rerolls on reload, no offline restricted grant | Designed landmarks, rare discovery content and trusted evaluation (P-10/M09); no claim of live chest rewards |
| D-11 safety | Safe settlement, beneficial extraction event, expiry and active/offline equivalence | More beneficial event content and pacing |
| D-12 biomes / D-02 expansion | 25 plots, 80x80, 30 deposits, five blended climates, specialized coal/oil and weighted outer deposits, guaranteed authored starting access; v4 fresh entry | Broader procedural extent, per-civilization seed selection (default 1000 now), further environments and landmarks; no automatic legacy migration |
| G-10 facility upgrades | Individual speed, material and power research, fuel research on generators, paid costs and HQ gates; no double counting displayed level | Final values, further trees |
| G-11 production chains | 17 facilities, 8 recipes; staged HQ1–4, real earned gear output, dependency inspection and reachable startup fuels | Broader catalog and pacing; legacy unrestricted policy remains |
| G-04 electricity | Later powered facilities, shared grid, early unpowered industry | Additional generator technologies and final costs |
| G-05 shortage | Proportional power, scaled batch work/material consumption, unpowered unaffected, shortage indicator | Numerical tuning; no priority controls required now |
| G-06 generation | Fuel-dependent and fuel-free generators, paid capacity/fuel research, recoverable startup | Additional technologies and tuning |
| G-07 demand management | Renewable-first, actual demand-led fuel and no idle fuel consumption | Future dispatch strategy only if approved |
| G-08 batteries | No electrical storage, as approved | Future storage explicitly deferred by plan |
| G-09 shared allocation | Deterministic multi-input planner, fair credits, output and reserve constraints, prepaid material accounting | Larger-facility performance, final ratios |
| D-09/N-11 transport | Optional roads, functional unconnected sites, small efficiency bonuses, cart/hauler/electric carrier progression, no physical delivery gating | Further infrastructure progression/upgrades consistent with N-11 (no separate compulsory logistics system or upgrade trees), mature visuals |
| D-07 regional support | Two specializations, paid construction, local coverage, additive bonus, relocation/removal and persistence | Final coverage/bonus/cost and art |
| G-12 monitoring | Actual gross/net rates, nominal rates, storage, power, bottlenecks, conditional ETA, dependency trees, informational advice; read-only | Physical readability, UX redesign and larger-settlement profiling |
| Consolidated QC | Real earned settlement, mixed industrial conservation per tick, split offline save/restart parity, no passive XP/keys/gems/gold; independent v4 outer extraction/save, native purchase/restore | Physical Deck performance and playtest, larger active industry stress, final balance |

## Evidence markers
Latest run includes `TOWER_M05_OUTER_WORLD_GENERATION_OK`, `TOWER_M05_TERRITORY_EVENT_QC_OK`, `TOWER_M05_SPECIALIZED_BIOME_LIVE_OK`, `TOWER_M05_EXPANDED_WORLD_LIVE_OK`, `TOWER_M05_EARNED_STAGED_INDUSTRY_OK`, `TOWER_M05_CONSOLIDATED_INDUSTRY_QC_OK`, `TOWER_M05_REGIONAL_OWNERSHIP_QC_OK`, `TOWER_M05_COMBINED_RESEARCH_ALLOCATION_OK`, `TOWER_M05_PREPAID_ALLOCATION_OK`, `TOWER_M05_MATERIAL_ACCOUNTING_OK`, `TOWER_M05_INDUSTRIAL_MONITOR_OK`, and native `TOWER_STAGED_RECIPE_UI_OK`, `TOWER_TRANSPORT_EVOLUTION_UI_OK`, `TOWER_INDUSTRIAL_MONITOR_UI_OK`, `TOWER_EXPANDED_WORLD_VIEW_OK`, `TOWER_EXPANDED_WORLD_PURCHASE_RESTORE_OK`, `TOWER_BOOTSTRAP_SMOKE_OK`. These are automated smoke/regression witnesses, not measurements of graphics performance.

## Owner review and next action
The scoped M05 prototype is ready for review. Preserve every full-scope TODO; do not mark owner acceptance or enter M06 without explicit owner approval of this prototype and deferral of remaining content, balance and polish work. Recommend accepting the implemented foundation provisionally and moving into combat expansion after approval, with outstanding items retained for later passes. Alternatively, address a specifically identified missing M05 mechanic first. Physical Deck review should use the existing launcher and a fresh or separately backed-up civilization for the expanded world; existing saves remain v1-v3 if created under those policies. Do not delete existing saves to force a new map. Inspect camera and controller behavior, territory interactions, production/power and monitoring, save/reopen and responsiveness. Record actual issues rather than treating headless smoke as proof of physical usability. No system/graphics changes in this audit.

## Owner decision
Owner explicitly approved the M05 prototype foundation, asked to retain all outstanding improvements, and authorized M06. All full-scope gaps and physical acceptance remain open; this supersedes the pending owner gate above.
