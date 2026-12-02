# M02 — Settlement entry preparation

Status: planning only, no M02 implementation or acceptance. Canonical requirements remain GAME_PLAN.md and DEVELOPMENT_ROADMAP.md. REV-04/Q-07 and REV-06 still require explicit owner resolution. Last successful full native baseline is pass 14; pinned downloads resolved the pass 13 failure.

## First playable scope and sequencing

| Pass | Implementation target after M01 entry | Required verification |
| --- | --- | --- |
| M02.01 | Authored central starting region, square plots distinct from construction tiles, stable plot/deposit identity, HQ fixed footprint, protected non-depleting deposits, owned/suitable grid placement, basic clearing, fixed-angle 2.5D view | Deterministic generation, no overlap, protected deposits, owned bounds, rotation/footprints, camera and selection on desktop and Deck |
| M02.02 | HQ, Tower Research Center and Commanders Center preplaced; small starting resource registry, individual raw/crafted capacity, uncapped expedition-exclusive materials | Starting progression has a reachable path; capacity decreases retain stock; no duplicate entitlements |
| M02.03 | Instant construction, extraction, automatic inventory credit, per-player/deposit limits, ordinary building relocation and refund/upgrade preservation | Atomic affordability, placement and capacity checks, conservation, no relocation exploits |
| M02.04 | Player-gated HQ, individual building upgrade trees, management-only centers, HQ tier gates | Derived ordinary building level, no duplicate level purchase, no extra center stat gate, accurate upgrade preview |
| M02.05 | Continuous single-recipe manufacturing, then quantity and target modes | Input/output conservation, blocked output cannot consume inputs, deterministic allocation, no mandatory roads/power for primitive content |
| M02.06 | World-first HUD and construction previews, compact corner controls, three management-center shortcuts, physical selection for other buildings | Responsive selection, keyboard/controller and mouse interaction, readable localization and clear feedback |

## Initial fixture proposals (not approved balance)

- Wood, stone, copper and iron are documented candidate starting resources, not a final catalog. Guarantee essential access through authored terrain and a validated dependency path, not a random rare deposit. No exact stock amounts, recipe costs, plot dimensions, tile dimensions, richness or production rates are finalized here.
- Keep world identity, plot coordinates, tile placement, resource deposits and building instances separate. Use stable identity and deterministic enumeration. Distinguish unowned visible terrain from hidden richness/discoveries; no reroll via loading.
- Distinguish rendering and selection from authoritative local simulation. No production authority, account-bound rewards or Steam service calls in M02.
- Establish a starting reachability test before selecting numerical fixtures: initial inventory can fund at least the facilities needed to obtain each first required resource; every mandatory input can be produced without requiring its own gated output; capacity allows each mandatory recipe to finish. Check quantities, simultaneous constraints and HQ unlock prerequisites once concrete content exists.
- Preserve approved precedence: N-10 removes advanced terrain preparation and expedition tower relocation, not eligible settlement relocation; N-04 replaces ordinary building-level purchases with derived progress; H-10/N-02 HQ tab hierarchy and general capability placement remain reconciliation items before affected UI. No new universal research tree.

## Scope boundary

Do not close M01 or start policy-dependent settlement saves before owner decisions and required acceptance. Prototype values must be marked provisional, versioned and tested. This planning document is not a new gameplay specification. No further synthetic backend work needed before actual reducers exist; production verification and hosting remain M09 gates.

## Constructive progression witness

Pass 15 adds tests/settlement_entry_checks.py, a standalone development-only constructive starting-economy witness, and executes it on the existing native matrix. Local Python execution passed 24 checks and a 12-step witness. Provisional synthetic resources, capacities, costs and explicit action batches exercise initial affordability across multiple facilities, required deposits, HQ and facility prerequisites, duplicate fixture construction, missing goal, storage blocking, no consumption on rejected output and over-capacity consumption. This validates one supplied path, not a general solver, terrain placement test, production clock, proof of all real starting configurations, or finalized gameplay balance. Test file only, outside the game project; no changes to runtime, save/online policy or approved decisions. New CI pending.

Run `python tests/settlement_entry_checks.py`. A successful witness must fund both foundational facilities before assuming production, obtain candidate raw resources, fund the workshop and complete the first crafted output with available capacity. Fixture goals and values are explicitly provisional; the actual M02 catalog, physical placement and timing must be validated again once implemented.
