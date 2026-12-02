# M02 — Settlement entry preparation

Status: M02.01 in progress; first terrain preview native matrix verified; pass 2 CI pending. Canonical requirements remain GAME_PLAN.md and DEVELOPMENT_ROADMAP.md. REV-04/A and REV-06/B owner-approved; pass 16 CI successful; scoped M01 exit accepted. Last successful full native baseline is pass 16.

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

Owner decisions are recorded; verify pass 16 before closing M01. Actual policy-dependent save integration remains later work. Prototype values must be marked provisional, versioned and tested. This planning document is not a new gameplay specification. No further synthetic backend work needed before actual reducers exist; production verification and hosting remain M09 gates.

## Constructive progression witness

Pass 15 adds tests/settlement_entry_checks.py, a standalone development-only constructive starting-economy witness, and executes it on the existing native matrix. Local Python execution passed 24 checks and a 12-step witness. Provisional synthetic resources, capacities, costs and explicit action batches exercise initial affordability across multiple facilities, required deposits, HQ and facility prerequisites, duplicate fixture construction, missing goal, storage blocking, no consumption on rejected output and over-capacity consumption. This validates one supplied path, not a general solver, terrain placement test, production clock, proof of all real starting configurations, or finalized gameplay balance. Test file only, outside the game project; no changes to runtime, save/online policy or approved decisions. New CI pending.

Run `python tests/settlement_entry_checks.py`. A successful witness must fund both foundational facilities before assuming production, obtain candidate raw resources, fund the workshop and complete the first crafted output with available capacity. Fixture goals and values are explicitly provisional; the actual M02 catalog, physical placement and timing must be validated again once implemented.

## Entry handoff

Pass 15 verified at 27c9969a731b375ad34206ed65790ad6d61fe088, Actions run 46829028326: both native jobs and aggregate success, 6,199 C# assertions each, 24 starting-economy witness checks each, 8 English keys, 194 exported files per platform, zero compiler warnings/errors, Linux PHP parity/replay and SQLite/MariaDB 18 checks each.

Next: verify pass 16 CI, formally record scoped M01 exit if green, and implement M02.01 starting terrain/grid/HQ placement with provisional data and original 2.5D visuals. Reconcile remaining requirements before their affected features, not as a reason to block unrelated terrain work.

## M02.01 development pass 1

M02.01 development pass 1 begins: pure authored StartingRegion with provisional 16x16 owned central plot, eight neighboring unowned preview plots, fixed 2x2 HQ, four stable non-depleting deposit identities, vegetation/rock restrictions, footprint rotation and overflow-safe placement checks; original primitive-mesh Godot 3D terrain, orthographic fixed-angle camera, keyboard pan, wheel zoom, reset, click tile inspection and localized result feedback. No construction purchase, actual clearing, extraction, land expansion or saves yet; neighboring plots are flat placeholders, no procedural generation yet. Added 33 C# assertions and extended smoke to check scene/deposit creation and localization. CI pending; no manual graphical verification in current environment. Dimensions, positions, colors and camera settings provisional.

Next: verify M02.01 pass 1 CI and fix any regressions; refine terrain visibility, camera/selection and protected-resource placement, add clearing/placement state only within approved mechanics, and prepare M02.02 starting inventory and management centers. No production deployment or spending.

## M02.01 development pass 2

M02.01 pass 1 at 4a35e34f9cf08bef8f59f6569719e6e6e51da5e5, Actions run 46835879557: both native matrix jobs succeeded, 6,270 C# assertions each (35 new), 24 settlement witness checks each, 18 keys, 194 exported files each, zero compiler warnings/errors, editor/export startup and Linux PHP/SQL checks passed. Aggregate success. Initial clean editor import logged missing generated translation before CSV import; later startup passed. Addressed in pass 2; not a zero-engine-error claim.

M02.01 pass 2 adds deterministic visible neighboring terrain (eight unowned preview plots with stable ordinary deposit identities and sparse vegetation/rocks; fixed prototype seeds, no land purchases or richness/discovery), safe in-memory clearing of owned ordinary vegetation only, 1x1/2x1 footprint inspection with rotation and amber clearing feedback, resource-name inspection, middle-button camera drag, original low-poly tree meshes, and runtime translation registration after import. Clearing is explicitly a preview action with no cost, yield or persistence until inventory integration; not finalized balance. Added 40 core assertions (including loop cases), smoke exercises clearing and rotation on disposable scene state, no disk writes. New CI pending; no manual graphics or Deck verification.

Next: verify pass 2 CI and translation import/export, refine any failures, then start M02.02 preplaced management centers and initial resource inventory/capacity model. Preserve later land purchase/discovery, clearing cost and gameplay save requirements.

## M02.02 development pass 1

M02.01 pass 2 verified at 9272007c44661fd4641c961eb177766a6f14b749, Actions run 46836322535: native matrix and aggregate success, 6,310 C# assertions each, 24 witness checks each, 25 English keys, 194 export files per platform, zero compiler warnings/errors and no prior translation-loading error in inspected logs. Scoped terrain foundation accepted; graphical/Deck validation and later land expansion/clearing economy remain open.

M02.02 pass 1: preplace HQ, Tower Research Center and Commanders Center with protected 2x2 footprints and shared physical selection/shortcut inspection; original distinguishable primitive meshes. Embedded starting-material manifest v1 (wood 4/12, stone 2/12, copper 0/6, iron 0/6, plank 0/4), same provisional values as starting-economy witness. Immutable shared inventory supports independent raw/crafted warehouse capacity, overcapacity retention, atomic ordinary batch debit/credit, validation and overflow rejection; uncapped expedition category tested with synthetic zero-stock fixture, no production mint or actual expedition catalog. Toggleable read-only inventory panel. No real construction, warehouse purchase, production, management menus, durable new-civilization entitlement or starter commander implemented. New CI pending; values/layout provisional.

Next: verify native CI and resolve regressions; finish M02.02 with starting catalog/recipe graph validation and initial civilization state, then begin M02.03 purchase/extraction. Preserve starter commander integration at appropriate milestone and no duplicate entitlement; no real trusted reward issuance.

## M02.03 initial construction and extraction

M02.02 pass 1 verified at cc024df64cc9f12a0fc6a328df0f4e4950972f19, Actions run 46837182830: both native jobs and aggregate successful; 6,366 C# assertions each, 24 witness checks, 41 English keys, 194 exported files per platform, zero compiler warnings/errors, native scene startup/export, PHP/SQL feasibility regression. Starting inventory and protected centers verified.

M02.03 initial construction/extraction pass: shared single-threaded SettlementSession owns region, immutable material inventory, extraction instances and active industrial second transitions. Four compiled provisional extraction definitions; 1x1 footprint, orthogonal adjacency to matching owned deposit, one facility per deposit, four extraction facilities at player level 1; instant atomic costs, no duplicate placement or invalid terrain, automatic 1-unit production every 2 seconds (wood/stone) or 4 seconds (copper/iron), per-resource capacity blocks output without affecting others. Build selector and explicit Construct button, dynamic affordability/placement feedback, live inventory labels and original facility meshes; new smoke builds lumber and checks automatic credit. Added 35 runtime-core assertions validating the actual path from starting stock to all four extraction facilities and capacity. No finalized balance, upgrade/player progression, offline timing, construction persistence, manufacturing, warehouse construction, relocation/refunds, animation or production bonuses. Clearing remains provisional no-cost preview. New CI pending. M02.02 foundation accepted; full recipe and starter entitlement integration later.

Next: verify CI and test real rendered layout; complete construction/extraction limits/feedback, warehouse construction and inventory refresh, then manufacturing and upgrades. Use real gameplay reducers for future reachability checks. Preserve offline production and reward restrictions for later integration.

## M02.03 development pass 2

M02.03 pass 1 verified at e4708af9f05c3a7b4d6dfca901e3cfa220661169, Actions run 46838090351: both native jobs and aggregate successful; 6,401 C# assertions each, 24 witness checks, 55 English keys, 194 export files per platform, zero compiler warnings/errors, scene build/extraction smoke and Linux PHP/SQL checks.

Pass 5 / M02.03 pass 2: raw and crafted warehouses with separate per-material capacity increases, provisional 4 wood + 2 stone cost each, +12 raw/+8 crafted capacity, one of each per HQ level; no extraction slots consumed. Added stable monotonic instance IDs, lifetime credited output, atomic validated multi-building relocation core (UI single-building move/confirm/cancel), partial demolition refund floor(50%) per paid material, confirmed UI demolition and preservation of over-capacity holdings including legitimate refunds. No free production from warehouses, no refund twice, no reuse of IDs. Rendering tracks per-instance nodes. Added 34 regression assertions and move/demolition smoke; live selection feedback refreshes after credited output. Values and single-tile footprint provisional; no upgrades or full multi-move UI yet; actual rendered layout and native CI pending. Offline/save and advanced modifiers remain open.

Next: verify pass 5 CI; fix regressions; add building upgrade and HQ-level gated progression with legitimate player progression dependency, preserve no duplicate level purchase and no new management center gate. Complete staged multi-building editor and production/clearing economy follow-up as applicable.

## M02.04 development pass 1

Pass 5 verified at 3af11abaa6b5a001199a82ccae74e5709d30b75f, Actions run 46840579514: both native jobs and aggregate success; 6,434 C# assertions each, 24 witness checks each, 67 English keys, 194 export files per platform, zero compiler warnings/errors, native relocation/demolition smoke and Linux PHP/SQL checks.

Pass 6 / M02.04 initial progression: provisional individual sequential T1/T2 upgrade nodes, derived ordinary level 1 + purchased nodes, HQ ten-level bands, linear extraction +1 unit per cycle per node, warehouse +4 capacity per eligible material per node; partial batch capped by remaining storage. Upgrades preserve identity/progress on relocation and refund floor(50%) of total actually invested materials on demolition, remove full upgraded warehouse capacity. Add HQ purchase/eligibility core and UI preview; player level remains 1 until real approved XP sources are implemented, no debug level grant. Reserve essential starting materials against construction/upgrade/demolition deadlocks. Selection upgrade button, next cost/level/lock feedback and small visual marker. Added regression checks and adapted native smoke for protected demolition. No finalized balance, no combat stats, no full HQ Mining/Combat tabs or multi-branch UI yet. CI pending; manual visuals not verified.

Next: verify CI, address any regression, reconcile progression UI and actual capacity/production feedback, then implement first manufacturing recipe with real input/output conservation. Full player XP, HQ combat attributes, expanded branch content, save/offline and production gate follow-up remain.

## M02.05 development pass 1

Pass 6 verified at 20119bb09b9d696570964accd318d45302e803bf, Actions run 46842582974: both native jobs and aggregate success; 6,472 C# assertions each, 24 witness checks, 76 English keys, 194 exported files per platform, zero compiler warnings/errors, native startup/export and Linux PHP/SQL checks.

Pass 7 / M02.05 initial manufacturing: compiled woodworking workshop (2 wood + 2 stone, HQ1, provisional one per HQ level, no deposit or power prerequisite), continuous plank recipe (2 wood -> 1 plank, 6 work units, +1 work/second per purchased upgrade node). Whole batches consume inputs and credit outputs atomically on completion; missing ingredients, full output and protected starting stock pause work without consuming materials or stockpiling blocked work. Workshop shares existing construction, relocation, demolition, upgrade and inventory lifecycle, independent HQ allowance and actual credited lifetime output. UI shows recipe, work progress and blocked state; added 32 regression assertions and native smoke. Single recipe and only one workshop at HQ1; order/target mode, proportional multi-facility allocation, input reservations for general competing recipes, durable saves/offline, additional recipes, final balance and manual visuals remain open. HQ tier and player-level integration remains gated on actual XP; no fabricated progression. CI pending.

Next: verify pass 7 CI, fix regressions, implement quantity/target production modes with exact batch accounting and progress preservation; plan deterministic fair shared-input allocation before enabling multiple competing workshops. Then refine HUD and begin M04 persistence/integration only at roadmap gates.

## M02.05 development pass 2

Pass 7 verified at 19fd63dbc3d93f127ea7770eccd1d62fc525c22e, Actions run 46845791583: both native jobs and aggregate success; 6,503 C# assertions each, 24 witness checks, 82 English keys, 194 exported files per platform, zero compiler warnings/errors, native manufacturing startup smoke and Linux PHP/SQL checks.

Pass 8 / M02.05 pass 2: per-workshop continuous, quantity order, inventory target and explicit pause/cancel modes; finite orders decrement only when whole output batches actually commit, target compares actual shared stock each tick, capacity and ingredient blocking preserve remaining work/order, relocation retains mode and progress. Explicit replacement resets uncommitted work without material loss; same unchanged mode/remaining amount is idempotent. Provisional numeric request bound 1..1,000,000 units. UI mode selector, quantity/target field and Apply order, live order/blocked/completion labels; drafts not overwritten by live inventory refresh. 45 new regression assertions and native finite-order smoke. Target consumption-resume checked in pure goal helper; no current plank consumer in live catalog. Single workshop at current HQ1; multi-facility proportional allocation and general reservations, recipe selection/catalog expansion, actual consumption of crafted inputs, durable saves/offline and manual graphical/Deck verification remain open. Pause cancels current order and unpaid progress, not a suspend/resume of an order. CI pending.

Next: verify pass 8 CI, resolve regressions, finish scoped M02.05 single-workshop acceptance and prioritize M02.06 world-first compact HUD, construction and management interaction. Retain G-09 proportional allocation as required before enabling multiple workshops in playable progression; no need to fabricate XP or add unapproved recipes.

## M02.06 development pass 1

Pass 8 at 6a6e8a21268f5d129d239405e4172f9f0d071aea, Actions run 46846540356: both native matrix and aggregate successful; Windows 6,548 C# assertions, 91 keys, zero compiler warnings/errors, 194 loose export files; Linux job success (full log review pending). No claim of manual visual verification.

Pass 9 / M02.06 first HUD pass: compact top-left inventory/statistics and player level, collapsible selected material pins (default wood/stone; session-only), contextual right building/deposit/clearing panel with close, top-right management shortcuts/menu, bottom-left Build toggle with category-filtered selectable facility list and owned/required costs, closed details by default. Preserve live construction, upgrades, manufacturing and relocation controls. Basic Help reference in menu, no tutorial or additional onboarding gate. Statistics are actual lifetime outputs of currently existing facilities, not aggregate history or instantaneous rates. Arrow focus guards; text editing does not pan camera, clicking world releases focus. Native smoke checks clean HUD, contextual manufacturing, pin data and close behavior. No finished visual cards/icons, persistent pin preferences, XP/gem/key values, controller cursor, remapping, final UI polish, manual graphical validation or platform certification. New native CI pending. No economic rule changes.

Next: verify pass 8 aggregate if still pending and pass 9 native CI; fix visual/interaction regressions and improve compact responsive layout, category cards, contextual upgrades and controller navigation. Keep later M03 combat, M04 saves/offline and restricted authority gates separate.

## M02.06 development pass 2

Pass 9 at 17f1da77dcf5b5048a1f96c63019d4b92753f60f, Actions run 46847061874: Windows native success (6,548 assertions, 108 keys, 194 export files, no compiler warnings/errors); Linux 6,548 assertions, source/witness, PHP parity/replay and SQLite checks passed; MariaDB Docker Hub TLS handshake timeout before test execution stopped Linux native export. Aggregate failed; not a gameplay failure or full matrix pass. Bounded pull retries added in pass 10, still fail closed on exhausted retries.

Pass 10 / M02.06 pass 2: category-filtered selectable two-column building buttons with readable costs/tooltips and muted unaffordable state (still inspectable); explicit Construct confirmation retained. Expand/collapse individual upgrade detail, next-node benefits and identity-bound view; pure nonmutating relocation preview shares exact commit validator; valid/invalid destination feedback and visible tile-edge outline, disabled invalid move confirmation. Nine new regression assertions and expanded native HUD smoke. CI image pull retries (3 x 90-second bound with backoff, no implicit second pull, 8-minute step limit); retain MariaDB test. No economy changes. Cards use text/colored preliminary styling, not final visual assets; full hover/controller interaction, persistent pins, viewport/manual graphics, full HQ tabs and other milestone obligations still open. New CI pending.

Next: verify native matrix including MariaDB retry and UI smoke, then consolidated M02 QC. Resolve scope gaps explicitly before accepting a limited playable settlement foundation and proceeding to M03; no claim of complete game/Steam Deck readiness.

## M02 consolidated QC pass 11

Pass 10 verified at 16a6f183e3699dfc7676ba8d8ec87313ef397c9e, Actions run 46847868411: both native jobs/aggregate success, 6,557 C# assertions per platform, 24 entry witness checks, 114 English keys, 194 export files each, zero compiler warnings/errors; Linux PHP parity/replay, SQLite18 and MariaDB18 success. Previous external registry failure did not recur; retry path not exercised.

Pass 11 consolidated M02 QC: real deterministic settlement state fingerprint including region, inventory, building/order/upgrade/progress, IDs and allocation cursor (diagnostic only); integrated actual reducer replay from start to 4 extraction facilities, workshop, crafted warehouse, finite order, relocation and upgrade with per-second material conservation and capacity checks. Separate extraction phase then whole-batch same-recipe allocation; stable rotating remainder priority among equal due demands, material and output bounds, per-commit goal revalidation, no consumption on blocked output. Pure allocator fairness tested; multiple workshops remain inaccessible at current HQ1, general multi-recipe proportional allocation NOT complete. Inventory/build panels mutually exclusive to avoid overlap; native smoke exercises actual button signals. New CI pending.

Next: verify pass 11 native CI and integrated conservation/replay, correct regressions, then start M03.01 battlefield path and deterministic wave scheduler; retain M02 open obligations in explicit review. Do not treat scoped foundation as final acceptance.
