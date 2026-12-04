# M04.03 — First playable prototype acceptance checklist

Status: IN PROGRESS. M04.02 scoped automated acceptance verified on a130d7e6 (46985082316), both native platforms, 10,223 assertions and successful actual forced termination recovery. Explicit owner acceptance is required before expanded gameplay.

## Automated acceptance evidence

- Verify clean native SteamOS (self-hosted Linux X64) and Windows builds on the same main commit, aggregate status, core tests, exports and isolated QA cleanup.
- Reproduce the authored L1T1/L1T2 campaign through mining, paid research, battle-coin tower construction/upgrades, legitimate victories and earned reinvestment. Check tier access, commander role exclusivity, ordinary and boss rewards, and no unfinished-wave payout.
- Verify live startup catch-up, exact wave checkpoints, safe exit and resume, corruption recovery, forced termination, no duplicate currency or commander placement, and retained settlement management lock.
- Review storage and manufacturing constraints, no passive XP, no unearned keys/gems, no unsupported unlocks.
- Inspect Help and local diagnostic export. Diagnostic output must not disclose credentials or personal files.

## Owner playtest (ready for first feedback on verified build)

Use the verified native build on SteamOS. Check:
1. Start a civilization, mine and manage buildings, understand stock/capacity without tutorial.
2. Inspect commander and research, deploy a commander and ordinary tower, select targeting and upgrades.
3. Complete waves, inspect reward summaries, withdraw mid-wave and return to mining.
4. Save & exit in an active wave, reopen and resume; confirm visuals, health, coins and banked rewards.
5. Assess camera pan/zoom, controller focus/navigation, readable UI, HUD and performance on the SteamOS device.
6. Judge early economy, combat pacing, provisional art, tower usefulness and overall enjoyment.

Record observed issues separately from owner-approved design choices; do not treat a green build as approval. Scope decisions: current starter content is provisional, tower-specific tier unlock balancing remains open, assets branch integration is separate, and full Steam Cloud, multi-civilization, collectible trading and physical suspend/power-loss verification are outstanding. Do not silently expand or finalize these systems.


## M04.03 development pass 1 — usability and camera controls

M04.02 native acceptance run 46985082316 on a130d7e6 succeeded both platforms: 10,223 assertions, three-process persistence, actual externally forced termination and recovery, export 194 files, SteamOS cleanup. Close scoped single-civilization prototype recovery; carry full cloud/multiple civilizations, OS suspend, power-loss durability and summary preferences as outstanding. Enter M04.03. Add shared camera-only gamepad right-stick analog pan with radial deadzone and shoulder zoom, no trigger/face-button remapping or pointer emulation; both settlement/expedition retain keyboard/mouse. Add contextual expedition Help, pause active combat when opened, explain rewards/safe exit and current provisional commander, update settlement Help. Hide unavailable branch upgrade controls when fixed commander selected but preserve back/deselect, use captured HQ/type for placement range. No content/economic changes or new tower unlock thresholds. Actual controller and screen layout require owner playtest; gamepad world interaction still depends on pointer/Steam Input. Native CI pending.


## M04.03 development pass 2 — second owned tower

Run 46988156996 on c02da9be passed both native platforms (10,223 assertions, restart/forced-kill recovery, exports 194 files, SteamOS cleanup). Introduce provisional heavy ballista base recipe (4 wood, 2 stone, 1 plank, 20 earned gold; once-only 5 XP), independent of HQ/other tower upgrade tiers. Base 60 battle coins, 8 damage, 0.8-second interval, 4.8m ground-only direct range; starter unchanged. Persist permanent unlock, capture owned loadout, validate checkpoint against restored entitlement, expose research and contextual build/inspect UI, distinct temporary mesh. No ballista upgrade recipes or tier thresholds yet. Save schema 3 accepts schema 2 with missing entitlement default false; preserve existing filename, legacy migration verification still needed. New regression covers locked placement, actual earned recipe, no repeated purchase, independent tiers, real damage and checkpoint. No enemy plan changes; current tower stats/costs provisional, actual balance and owner playtest pending. CI pending.


## M04.03 development pass 3 — crowd-control tower

Run 46988771156 on 868bd8f passed both native platforms (10,246 assertions, restart/forced-kill recovery, exports 194 files, SteamOS cleanup). Add provisional slowing tower base recipe (2 wood, 3 stone, 1 plank, 20 earned gold; once-only 5 XP). Base 45 battle coins, 2 damage, 0.8-second interval, 3.6m ground range; 30% slow for 3 seconds using existing strongest-only reducer. Independent permanent unlock, schema 4 accepts schema 2 and 3, save validates owned slowing effects and allows sold-source attribution with valid monotonic ID; no unsupported burn/poison grants. Research/build/inspection UI and distinct placeholder; split placement controls onto second row. Added owned combat, sold-source checkpoint, deterministic movement and expiry regressions. Upgrade tiers remain intentionally pending. Enemy plans unchanged to preserve active saves; air specialization/content versioning and actual owner playtest outstanding. Native CI pending.


## M04.03 development pass 4 — air specialization and versioned encounters

Run 46991946224 on 3fdcfdf passed both platforms (10,264 assertions, native persistence and forced termination, 194 export files, SteamOS cleanup). Add provisional anti-air-only base tower (3 wood, 3 stone, 20 earned gold, one-time 5 XP; 50 battle coins, 6 damage, 0.8s interval, 4.8m range). Introduce winged scouts along path and swift fliers direct flight in L1T2 ordinary waves 11–20; early T1 and first ten T2 waves unchanged. New T2 content version v6-air, retain exact old T2 v5 schedule for existing checkpoints; save schema 5 accepts 2/3/4 and restores version-specific plan. UI research, construction, model and air-only route coverage with LOS, distinguish flying visuals and names. Tests extend real T2 campaign with paid air defense, targeting, legacy plan selection and checkpoint. Values and names provisional; no forced anti-air research gate, final tower-tier thresholds still pending. Old schema fixture migration and mixed-wave checkpoint QC remain outstanding at this pass; native workflow 46994883068 on 207636d2 passed both platforms.


## M04.03 development pass 5 — compatibility and mixed-wave recovery QC

Verified prior native run 46994883068 (207636d2) succeeded on both platforms. Added checksummed reconstructed schema 2/3/4 save fixtures with absent historical fields, migration to current envelope, rejection of premature entitlements/content, legacy T2 plan pinning across resave, and actual mixed ground/flying wave save/resume/withdrawal after earned preceding encounters. Compare active enemies, coins, health, tick budget and settlement rewards; no economy or tier balancing changes. Historical fixtures are reconstructed, not archived player saves. Native run 46995797129 on 3702247d passed both platforms; owner playtest and physical device acceptance remain open. No transition to M05.


## M04.03 development pass 6 — wave intelligence and tower selection usability

Verified 46995797129 on 3702247d, both native platforms. Replace next-only battle composition with compact current remaining (active plus not yet spawned) and next-wave compositions; preparation lists scheduled enemies, final active encounter retains remaining counts, terminal clears composition. Advisory distinguishes available anti-air loadout without deployed air defense from no air-capable loadout, and clears when an air-capable tower is placed. Advisory only; no new entry or wave gate. Add role tooltips on tower construction buttons. Native smoke exercises mixed flight, deployment/sale, current/next display and final-wave display. No gameplay or unlock balancing changes. CI pending; physical screen layout and controller playtest outstanding.


## M04.03 development pass 7 — localization regression repair

Workflow 46996825629 on d7d1c249 failed at the strict bootstrap translation audit on both platforms (unused keys expedition.air_research_advice and expedition.upcoming, caused by dynamic Tr arguments). Use explicit literal Tr calls in both conditional branches; retain exact key-set validation. Extend native smoke to cover a loadout without air capability as well as the previous owned anti-air fixture. No gameplay or economy changes. Native rerun 47000320209 on ab33f2e4 passed both platforms.


## M04.03 development pass 8 — expedition readiness before deployment

Verified native run 47000320209 on ab33f2e4 passed both platforms. Add authored ordinary-wave and boss counts to settlement expedition selection, plus an advisory distinguishing researched anti-air from recommended research before entering a flight expedition. Keep future tiers without content blank and all existing gates unchanged. Refresh selection after HQ and research purchases as well as commander changes and return. Native smoke covers T1, locked T2 with missing anti-air, and unavailable T3. No economy, save schema or tier balancing changes. Native run 47003427430 on 87cc6d2c passed both platforms; physical layout review remains pending.


## M04.03 development pass 9 — safe withdrawal confirmation

Verified native run 47003427430 on 87cc6d2c on both platforms. Require explicit confirmation for nonterminal withdrawal, freeze combat and block world input while the modal is open, restore the previous speed on cancel, retain existing withdrawal reducer and separate terminal return. Describe banked versus unfinished rewards and battle coins. Native UI smoke verifies frozen ticks and risk, cancellation and confirmation; persistence QA follows the same explicit confirmation signal. No save format, reward values or progression changes. Native run 47004955795 on 19a63e32 passed both platforms; actual modal/controller focus requires device review.


## M04.03 development pass 10 — reduce prototype battlefield visual resource churn

Verified 47004955795 on 19a63e32 passed both native platforms. Share immutable box meshes by exact dimensions and palette materials by color/shading mode within each expedition instance. Keep node transforms, health/shield scales, visibility, material override selection and effect attribution independent. Reuse cursor and effect materials rather than allocating on every placement refresh or effect spawn. Native smoke checks repeated guard waves do not grow the mesh/material cache while fresh enemy health/shield visuals remain independent. No geometry, gameplay, reward or save format changes. This is allocation reduction, not measured FPS improvement; SteamOS hardware profiling and physical playtest remain pending. Native run 47007431209 on ca6217fd passed both platforms.


## M04.03 development pass 11 — settlement visual resource reuse

Verified native run 47007431209 on ca6217fd passed both platforms. Share immutable settlement box meshes by dimensions, tree trunk and crown meshes, and palette materials per settlement instance. Reuse selection highlight/outline material and avoid unchanged material assignments. Vegetation removal, building relocation, demolition and construction continue to operate on individual nodes. Native smoke checks individual vegetation removal, repeated valid/blocked selection without cache growth, and demolition/rebuild without new geometry or materials. No asset design, gameplay, economy or persistence changes. Native run 47013351401 on 21111014 passed both platforms (10,377 assertions on SteamOS, native persistence and forced termination, 194 export files). Actual FPS and memory gains require physical device measurement.


## M04.03 development pass 12 — reproducible early balance evidence and playtest handoff

Verified 47013351401 on 21111014. Instrument the existing legitimately earned full T1/T2 campaign with actual simulated ticks, health, coins, tower counts, kills and banked rewards per encounter. Add three fresh-civilization, bounded baseline strategies (undefended, free commander alone, commander plus two basic towers) through at most ten ordinary waves, with conservation/idempotence checks. Emit TOWER_BALANCE_CAMPAIGN, TOWER_BALANCE_BASELINE and TOWER_BALANCE_SUMMARY to CI logs; seconds at 1x = ticks / 10, not wall-clock playtime or physical performance. Baselines deliberately do not require a particular winner; no final boss attempt, no test damage, no grants. Existing campaign shows the first two undefended ordinary waves can bank 40 gold by surviving breaches, indicating a potentially farmable loop. Do not change the approved completed-wave banking rule without owner input; review telemetry and discuss whether wholly undefended waves should count, and how to distinguish legitimate imperfect defense from farming. Also keep tower-specific tier prerequisites open, not a universal HQ mapping. Native run 47014988894 on 9e4c6eb3 passed both platforms (10,466 assertions on SteamOS). Owner may begin hands-on playtest using verified commit 9e4c6eb3 or a later green commit; M05 requires explicit owner acceptance. Current controls still rely on mouse/Steam Input pointer for world interaction, and the approved global Auto preference across new expeditions is outstanding.


## M04.03 development pass 13 — owner reward clarification and persistent wave preference

Owner decision A (2026-12-02): keep full ordinary-wave rewards on survival regardless of kills or deployed defenses. Record B-03 clarification in GAME_PLAN.md and assert full gold/XP for undefended survived waves. Prior run 47014988894 measured undefended 4 waves, 787 ticks, 80 gold, 20 XP, failed; commander-only 8 waves, 1731 ticks, 160 gold, 40 XP, failed; basic defense 10 waves, 1254 ticks, 200 gold, 50 XP, 98 health, preparation. These are fixed strategies, not optimal play or final balance. Implement C-06 local Auto/manual preference separately from civilization save, default manual (legacy active checkpoint fallback), atomic local text replacement on user toggle, apply to new expeditions; restored active run retains its exact checkpoint mode. Smoke checks new expedition inheritance; native persistence QA exercises actual preference file across restart and forced termination with isolated QA path. No save schema or reward formula changes. Local preference not yet Steam Cloud synchronized; preference write failures log warning and retain in-memory choice. Native run 47016004204 on 49e62fbc passed both platforms; owner device test and tower-specific upgrade balance remain open.


## M04.03 development pass 14 — native controller world reticle

Verified 47016004204 on 49e62fbc passed both native platforms. Add explicit native Y toggle for a screen-center world reticle, right-stick camera aim, A world selection or tower placement, B return to menu (cancel battle placement). Keep shoulders for zoom, leave triggers and ordinary GUI input untouched; no synthesized mouse actions. Settlement uses current camera focus tile; battlefield uses exact camera focus millimetres and existing snap/placement validation. Exit world mode on mouse clicks, GUI focus, withdrawal/help or terminal battle, and when settlement hides. Native headless smoke drives the same world-action handlers for HQ selection, tower construction and inspection. This does not prove actual Godot controller event routing or Steam Input mapping on hardware; manual owner device verification required. Provisional Y/A/B bindings chosen for prototype, not final configurable controls. No balance, rewards or persistence changes. Native run 47020481161 on 067d6765 passed both platforms.


## M04.03 development pass 15 — opt-in playtest diagnostic report

Verified 47020481161 on 067d6765 passed both platforms. Replace bootstrap-only player-facing report with explicit allowlisted schema 2 snapshot of live materials/capacity, HQ/player progress, research, facilities/production, current or most recent completed/withdrawn/failed run in this process, tower contributions, rewards and instantaneous FPS. Existing bootstrap test report API remains intact. Add export in battle (pauses active wave before capture) and settlement menu; same local filename, atomic replacement, no upload, no personal identifiers, paths, free-form logs or credentials. Last run not persisted across restart; FPS is instantaneous rather than benchmark or hardware profile. Test consent, field shape, live values, no state mutation, last-run scope and file output. Native run 47034979990 on d11bfe94 passed both platforms (10,491 SteamOS core assertions, native crash recovery, 194 export files, temporary data cleanup); actual usability and report sharing at owner's discretion.


## M04.03 development pass 16 — contextual combat sidebar and acceptance review

Verified 47034979990 on d11bfe94 passed both platforms. Implement O-09 contextual separation: tower selection hides general expedition notice, wave composition and reward text while showing tower details, target selection, eligible sale and upgrade controls. Keep top health/coins/wave and common controls including pause/speeds/withdraw accessible in both states. Restore general information on deselection, selling, or terminal result (terminal wave composition is hidden). Native smoke verifies selection, sale and explicit deselection with shared controls visible. No gameplay, balancing, asset or save changes. Native run 47036441014 on 647dc384 passed both platforms. Automated tests are not evidence of physical controller routing, actual display readability, performance or enjoyment; owner playtest remains the M04 exit gate. Separate asset pipeline and tower-specific requirements remain open; do not advance into M05 without approval.


## M04.03 development pass 17 — SteamOS playtest desktop launcher

Verified 47036441014 on 647dc384 both native platforms. Owner requested a desktop shortcut to update, compile and run latest. Add user-local installer, KDE desktop and menu entry, dedicated checkout separate from runner/asset workspaces, existing pinned environment, lock, origin and clean/fast-forward guards, and fail-closed compilation via scripts/dev.sh. No sudo, automatic package installation, personal save deletion or branch merging. Add isolated local-Git fixture to SteamOS CI covering install, first launch, update, refusal of dirty/ahead checkout. Follows latest main per owner request, not last green build; only assets integrated into main are included. Initial placeholder-art playtest ready on verified gameplay commit; installer CI and actual KDE desktop launch pending. Owner acceptance remains required before M05.


## M04.03 development pass 18 — SteamOS desktop import crash repair

Owner observed Godot 4.7.2 mono ed1daf0bf crash (null editor singleton, signal 11, shell exit 134) during headless initial asset import. Launcher CI 47036992018 passed both platforms, but fixture did not launch actual editor in desktop environment. Upstream Godot issue https://github.com/godotengine/godot/issues/125245 reports intermittent fresh C# import segfault on exact engine version, with single-threaded import mitigation; exact cause of this instance not proven. Existing shortcut still runs scripts/dev.sh run after fast-forward. Change provisioned Linux run path to build/export native executable inside disposable XDG editor settings with multithreaded import disabled and existing template link. Runtime restores original XDG paths to retain personal saves. Retry import once only on 134/139, retain import cache, fail on subsequent errors, no toolchain reinstall or personal data deletion. Add native headless playtest-smoke using same build path on SteamOS CI. Desktop GUI launch still requires owner retry. CI pending.


## M04.03 development pass 19 — desktop checkout recovery

Owner's installed launcher stopped on local changes after the initial import failure. Native run 47037385116 on fd549cb5 passed both platforms, including SteamOS TOWER_STEAMOS_PLAYTEST_NATIVE_OK. Exact changed files on desktop unknown. Ignore expected generated game C# UID sidecars (no UID-based C# scene references in current prototype), maintain strict tracked/untracked guard for other changes and print paths. Add explicit --recover action to installed launcher that locks against concurrent play, moves entire dedicated checkout into uniquely named backup (no reset/clean/delete), and leaves user data outside checkout unchanged. Next launch clones fresh latest main. Extend local fixture to verify ignored sidecar and backup preservation including local commits/notes. Existing installed guard needs one-time installer refresh and recovery. Native run 47037855127 on 55894f6b passed; owner confirmed desktop launch works.


## M04.03 development pass 20 — playtest feedback: expedition results screen

Owner confirmed game runs on SteamOS and reported no victory screen after final boss, with placeholder art unacceptable long-term. Keep asset development separate; implement centered terminal result overlay for completed, failed and withdrawn runs. Show actual completed encounter count, HQ health, banked rewards, victory bonus and total secured, no payout from UI; return to settlement, local report export and save/exit. Hide world input and focus return control. Restore results on terminal reentry; no endless continuation implemented in prototype and no new reward/balance/save rules. Add native smoke for real tower kills through a reward-enabled small deterministic final encounter fixture, withdrawal, defeat, terminal reentry and return signal. Full authored campaign and recovery remain covered by existing tests. Owner feedback is not explicit M04 acceptance; physical UI and visual review pending. New CI pending.


## M04.03 development pass 21 — result screen build repair

Native run 47040301503 on c7424f18 failed compilation on both platforms: new defeat-screen fixture called internal HeadquartersCombatSnapshot.Legacy from game assembly (CS0117). Use the public ExpeditionRun maximumHealth constructor argument instead; retain the one-health defeat fixture and all victory/withdrawal checks. Improve Linux editor/native playtest smoke output to always emit captured logs before rejecting nonzero process status (previous errexit could hide failing assertions). No behavior, art, economy or save changes. New native verification pending; do not advance scope until terminal result tests pass.


## M04.03 development pass 22 — valid final encounter fixture

Run 47040762093 on f91899a1 passed 10,491 core assertions and native compilation both platforms, but both native editor smoke runs threw Invalid encounter composition: the new fixture's final encounter contained only a boss. Correct fixture to include a scout at tick 0 and exactly one boss at tick 10, as required by existing ExpeditionPlan validation; do not loosen the production rule. Assert exact 10-wave bank (200 gold, 50 XP), final bonus (40 gold, 20 XP, one key, three gems), 11 completed encounters, and print explicit TOWER_TERMINAL_RESULTS_OK after existing withdrawal, victory, terminal reentry and defeat checks. No gameplay/reward/save changes. Native verification pending; no expanded scope on unverified results screen.


## M04.03 development pass 23 — P0 local art integration

Verified 47041141612 on e3307cbd passed; owner requested integration of validated local P0 generation ef136248fd5f63b9904c9fac016fee546421d937444d177ec47d4a8324e2d79e from assets/development handoff 8c94f5bc. Stage and hash-verify exact local manifest/74 asset files (33 models, 33 icons, eight SVGs), generation digest, alias and roster. No public uploads; absent/invalid package uses existing primitives; SteamOS CI exercises both missing and required package modes. Cache imported PackedScene/Texture2D resources, fit model geometry to existing presentation footprints, retain gameplay roots and bars. Settlement uses HQ, management, production/deposit/vegetation/rock models and button icons; battlefield uses HQ, path/grass/rock, towers and enemies, current target-facing/recoil, movement clips, status symbols and shot traces/muzzle/impact. Existing tier markers remain, no invented tier art. Animations are presentation only. Verify all models/icons/effects/clips, log attached/fallback/missing identities. Source package identity verified at staging; imported runtime resources validated separately. Current art remains prototype-only. Native CI pending; manual visual fit, animation, and desktop playtest required.


## M04.03 — playtest launcher self-maintenance

Owner observed confirmed untracked game/i18n/bootstrap.csv.import blocking an ordinary desktop update. Add exact Git ignore and local info/exclude rules before update (works on old checkout). Normal generated sidecars never trigger recovery. Genuine changes, non-main or divergent history and ignored-file merge conflicts preserve the entire dedicated checkout in a unique backup then clone latest main automatically. No destructive reset or deletion; wrong remote still fails closed. Refresh installed launcher atomically from the synced main checkout for subsequent launches. Existing launcher needs one-time reinstall, not repeated recover commands. Fixture covers ignored sidecar before remote update, self-update, automatic preservation of edits/unknown files/local commits, explicit recovery and launch. CI pending. No gameplay or save changes.


## M04.03 — P0 façade orientation and launcher fixture correction

P0 integration e50a1545 run 47042009916 passed both platforms: SteamOS fallback and full P0 native exports, 10,491 assertions, 33 models/icons, eight effects, 49 clips, 287 attached instances/22 identities, no unexpected fallbacks, terminal results and forced termination recovery. Owner reports buildings facing wrong direction. Source landmark/civic/playtest façade geometry and preview cameras show authored Blender +Y front, converted to Godot -Z; settlement camera offset (16,25,22), expedition (0,24,18). Set all settlement group art pivots to 180 degrees around Y including expedition HQ, leaving original parent and footprint untouched. Track actual attached building forward-vector checks in native required-package smoke. Also orient path strips along actual X/Z route segment; maintain continuous underlying path color, no route/obstacle changes. Provisional art correction, actual screenshot/hardware review still required. Launcher self-maintenance run 47042532924 Windows passed, SteamOS fixture failed before gameplay because Git omitted empty game/i18n; add tracked bootstrap.csv fixture and retain all self-update/backup tests. No mechanics or save changes. New native CI pending.


## M04.03 — P1/P2 proposal registry preparation

Verified building orientation/launcher run 47043757619 passed. Owner indicated P1/P2 ready. Read P1_SETTLEMENT.md and P2_TOWERS.md at assets e512bdcb; verified original runs 47042284521, 47043954729, 47044625046 completed successfully. Stage the nine P1 buildings, two deposits, sixteen P2 towers from immutable local catalogs; verify current pointer, manifest generation, source report, model/icon hashes and exact roster/clips. Separate proposal-only registry keyed by group/id, no P0 aliases or changes to live gameplay. Existing launcher automatically stages on next build, no generated binary uploads. Native required-package smoke loads all 27 scenes/icons and checks clips; missing catalog in auto mode retains P0 gameplay. Explicitly do not invent unlocks, recipes, storage/power rules, water placement, tower stats or functional abilities; workshop remains separate from lumber mill, P0 starter remains unchanged. Native CI pending. New assets will not appear in normal gameplay until corresponding content definitions are implemented. No additional preview UI duplicates Studio.


## M04.03 — manufacturing recipe foundation

P1/P2 verification on 7d732401 run 47045293572 passed both platforms. SteamOS exact catalog generations staged, 27/27 models and icons and 55 clips loaded in editor/export, 18 building orientation checks zero failures, launcher and 10,491 core assertions passed. Prepare P1 production expansion by moving existing workshop work/input/output/target lookup into a compiled one-output recipe descriptor registry. Current workshop remains sole active recipe; old IDs, quantities, work, construction, order modes, capacity and foundational reserve unchanged. Remove redundant hard-coded wood/plank global budget in due loop; each due batch still revalidates against actual stock, target, capacity and reserve and retains rotating cursor. Restore work bounds and HUD read descriptor. New assertions cover exact legacy recipe and transaction/preflight parity, unknown proposal IDs fail closed. This is not yet general proportional competing-recipe allocation, multi-output or recipe selection. No P1/P2 gameplay unlocks added, no save schema changes. CI pending. Continue with content-specific provisional recipes and shared allocation design after verification; owner tower-specific balancing remains open.

Manufacturing descriptor QC: Windows run 47046894191 failed compiling the new enum parity assertion (CS0315: Equal<T> requires IEquatable<T>); compare integer enum representations as in existing tests. SteamOS job was queued when inspected. No changes to production logic. Corrected native verification required before expanding allocation or recipes.


## M04.03 — isolated competing-recipe batch planning

Corrected descriptor run 47065623923 on 7533f4c6 passed Windows (10,501 assertions, native startup/export/persistence/crash recovery); SteamOS remained queued at inspection. Add pure ManufacturingBatchPlanner for one due batch per facility, immutable projected inventory, preflight all ingredients/output/modes, revalidate target/capacity/reserve, no same-round reuse of new ingredients, exact batch accounting and deterministic contested remainder priority unaffected by unrelated fully-funded batches. Synthetic fixtures cover unequal input requests, multi-input blockage, independent output, shared target, reserve, currency denial, input order and immutability. This is an isolated prototype, NOT full G-09 proportional multi-recipe allocation: multi-batch proportional redistribution, persistent per-resource fairness and power are still outstanding. Do not connect to live reducer or enable expansion recipes until verified and allocation policy developed. No save/gameplay changes. New CI pending; self-hosted availability remains a blocker for native P0/P1/P2 verification.


## M04.03 — proportional manufacturing shares (isolated)

Run 47066779287 on d99a4af2: Windows passed 10,518 assertions, startup/export/persistence/crash recovery; self-hosted SteamOS active in native stage at inspection. Previous descriptor Linux job cancelled, not a test failure. Add pure fixed-point progressive filling (1,000,000 units per full demand; BigInteger budgets) over initially eligible one-batch demands. Each active demand receives equal normalized fraction of its own requested consumption; bottlenecked constraints freeze and unconstrained recipes redistribute remaining budget. Separate initial input/output capacity budgets, exclude blocked demands, deterministic enumeration-independent and overflow-safe. Expose ideal shares on isolated plan for diagnostics, not reservations/credits or actual selection. Regression fixtures cover unequal requirements, independent and coupled bottlenecks, zero stock, 1/3 rounding, long.MaxValue and output capacity. Existing whole-batch rotation unchanged; complete G-09 still needs explicit reserve and goal budgets, fair durable rounding/multi-batch scheduling, electricity and online/offline integration. No changes to live recipes, saves or gameplay. New CI pending.


## M04.03 — bounded whole-batch fairness carry

Windows run 47157897167 on a0fffff0 passed 10,538 assertions, native startup/export and persistence/crash recovery; SteamOS queued at inspection. Isolated ManufacturingBatchPlanner now optionally receives caller-owned bounded fixed-point credit ledger, ranks eligible whole-batch candidates by accumulated ideal-share deficit with rotating tie priority, returns immutable next ledger, prunes blocked/paused/removed facilities and supports explicit starting-input reserves. Reject out-of-range credits/negative reserves. Enforce initial output capacity budget as well as input budgets; no same-round consumption may enlarge initial output allocation. Added repeated-round fairness, unrelated output, prior-deficit priority, reserve and initial output-space fixtures. Credits are bounded at two batches; indivisibility can make the ideal unattainable, so this is not a proof of global optimality or unlimited fairness. No live connection or save schema changes; durable credits, target-aware shared budgets, power and complete integration still required. Native CI pending; no new facilities enabled.


## M04.03 — visual tier stars

Run 47158649419 on 03c85aa6 passed both native platforms, 10,612 assertions, P0/P1/P2 imports and save recovery. Replace temporary upgrade meshes with billboard stars for ordinary buildings/towers. Provisional convention: actual purchased building nodes and highest applied tower branch, no stars until an upgrade is applied. Exact branches remain in inspection. HQ era indicators deferred. No new model variants, mechanics or save fields. Native smoke exercises paid upgrades, rejection, relocation, scene reconstruction, demolition/sale and 5-2-0. CI pending; glyph readability requires manual review. P4 does not block development.


## M04.03 — tier-star QC and stationary tower foundation

Run 47159899920 failed both editor smokes on invalid owned expedition fixture: ConfigureOwnedRun requires RewardPreviewEnabled. Correct fixture to explicitly set previewRewards:true; actual gameplay untouched. Owner requires fixed tower base and only rotating weapon attachment. Source P0 reference/combat models already provide aim_pivot with recoil_slide descendants. Use named imported aim node (never full tower root), convert target world direction to pivot parent coordinates, keep enemy full-body yaw unchanged. Missing socket warns and stays stationary. Fallback primitives separate fixed foundation/support from turning attachment. Newly placed imported tower animation speed follows current run. Native smoke checks fixed mesh global transforms and attachment movement on actual starter model/fallback, plus star lifecycle. CI pending; verify actual visual orientation and all remaining tower attachment assets later. No gameplay/save changes.


## M04.03 — connect manufacturing allocation and durable credits

Run 47161595035 on 858f4f81 passed both platforms; actual starter/fallback fixed-base aim and tier-star lifecycle verified in editor/export, P0 and expansion package checks and persistence/crash recovery passed. Manual appearance still open. Connect isolated proportional/credit planner to current ordinary workshop only; collect due batches, derive explicit foundational reserves, plan against immutable inventory, prepare all updated records then publish exact production/credit state. Carry nonzero bounded credits across temporary stalls and non-due work (no accrual while blocked), discard on changed production order, quantity completion or demolition. This intentionally differs from isolated planner's pruning when no demand is submitted, ensuring online/offline idle-skip equivalence and avoiding loss of a denied factory's priority during a temporary shortage. Save schema 6 stores validated nonzero manufacturing credits keyed by existing active workshop IDs, accepts schemas 2–5 with empty credit; fingerprints include ledger. No additional recipes, material types, unlocks or power rules. Shared target proportional ideal and full multi-recipe balance still open. Added real earned HQ2/two-workshop contention, nonzero ledger roundtrip, online/offline, pause/removal and schema-5 migration regression. New CI pending.


## M04.03 — first P1 production facility

Run 47164092354 on fe2c6fb2 passed SteamOS and Windows (10,643 core checks; tier stars, fixed aim, native persistence/crash recovery). Activate Stone Processing Plant and processed-stone resource using validated P1 catalog art, existing model fitting and primitive fallback. Provisional HQ1, construction 3 wood + 2 stone, 2 stone -> 1 processed stone per 8 work, base storage 4 with standard crafted warehouse expansion. Same manufacturing/order/upgrade/relocation/demolition reducer, no power rule yet. No new consumer recipe; processed stone is preparation for later content. Keep workshop and lumber mill separate. Schema 7, inventory v3 and industry v12 migrate exact schemas 2–6 historical v2 inventory by adding zero processed stone and preserving all other state. Reject future plant/stock in old schemas. HUD names, inventory pin and build icon, native smoke for actual imported plant or fallback, regression finite/target/storage and save roundtrip. No HQ/tower balance or final recipe approval. CI pending; prior P1 proposal remains non-release art, only explicit gameplay activation for this one building.


## M04.03 — target allocation and generic construction UI

Run 47167377734 on 89721b5d passed SteamOS, 10,660 assertions, actual P1 stone plant imports and native persistence/crash recovery; Windows was still running at initial review. No previous failures observed. Generalize building cost/refund and selected build material display to all authored ingredients, including processed materials and empty refunds; native smoke tests mixed-resource strings. No price changes. Add nested shared-inventory target budgets to proportional manufacturing ideals, target scarcity remainder cursor and gross-output guard against reopening same-round target headroom by consumption. Preserve projected-stock validation, atomic batches and initial input/output budgets. Test equal/higher target limits, credit carry and same-round consumption. These are bounded one-batch scheduling rules; globally optimal mixed continuous/target allocation remains open. No new resources, recipes, save fields or world geometry. Coal/oil deposit rollout must preserve occupied saved tiles and existing extraction access, rather than overwrite a built tile. CI pending.

Prior workflow 47167377734 subsequently completed successfully on both platforms. Source review qualified System.Array in new smoke fixture to match Main.cs import conventions; no logic change.


## M04.03 — safe coal and oil deposit rollout

Run 47168259438 on 27fcb89e passed both native platforms, 10,672 assertions and generic construction UI smoke. Region v4 converts two previously permanently unsuitable rock tiles (0,14 coal; 15,0 oil) into protected deposits; never occupy previously buildable/clearable tiles, preserve original four deposit IDs and neighboring RNG selection. Coal Mine is first new extraction facility, provisional 3 wood + 2 stone construction, 5 work seconds per coal, 6 base raw capacity, existing raw warehouse and one extractor per deposit. Extraction limit 5 instead of 4 permits all five current resource types. Oil deposit is visual/protected only until liquid storage/pumping is implemented. P1 assets mapped explicitly with fallback. Schema 8, industry v13, material v4 migrate v7 and earlier sequentially, adding zero coal and preserving existing construction and other stock, rejecting future coal mine/deposit in historical saves. New native and core tests for coal production, adjacency, asset loading, storage and migration. CI pending; no final balancing approval or liquid behavior.


## M04.03 — oil extraction and separate liquid storage

Run 47170956672 on 3478d5db passed SteamOS, 10,698 core assertions, coal model/production, migration and native crash recovery; Windows in progress at inspection. Add liquid category (append enum value to retain old categories), oil zero initial capacity, Oil Pump and Liquid Storage Tank. Provisional pump 3 wood + 3 stone + 1 processed stone, 6 seconds per unit; tank 4 wood + 2 stone, 8 capacity + 4 per upgrade, no energy requirement or consumer yet. Existing solid warehouses never contribute liquid capacity, removal retains legitimate overcapacity. Extraction limit rises to 6 to allow all six current deposit types. Explicit P1 model/icon mapping and primitive fallback. Generalize building animation state/selected manufacturing refresh and indicate blocked extraction capacity. Schema 9 migrates exact older catalogs through v8 then adds zero oil, rejects future pump/tank in pre-v9 saves. Actual paid production, missing tank, upgrade, demolition, offline parity, migration, native model checks added. Costs/capacity and zero-base storage are provisional developer choices. No final oil refinery/power balance. CI pending.


## M04.03 — selectable smelter recipes

Run 47171505465 on d11ac126 passed both native platforms, 10,724 assertions, oil storage smoke and crash recovery. Activate P1 Smelter with two compiled recipes and actual P1 model/icon. Provisional HQ1 construction 4 wood + 2 processed stone; copper 2 ore + 1 coal -> 1 copper ingot / 10 work; iron 2 ore + 1 coal -> 1 iron ingot / 12 work; base crafted capacity 4 each. One selected recipe per facility, order applied atomically, switching resets unpaid work/credit without charging stock; completed products and total lifetime output retained. Default recipe stored as empty selection, alternate as stable recipe ID. UI recipe selector only for multi-recipe facilities, generic active recipe display. Schema 10/industry v15/material v6 migrates exact v9 and older snapshots adding zero ingots and retaining default recipe semantics. Validate saved recipe identity, category, HQ eligibility and work bound. Real paid construction, switching/invalid recipe/idempotency, partial save, target, offline parity and native imported model/fallback tests added. No ingot consumer, electricity rule, final cost balance or recipe unlocking policy yet. CI pending.


## M04.03 — smelter localization QC repair

Run 47172762045 on c4631f30 failed the strict bootstrap translation audit on both SteamOS and Windows before compilation: settlement.plank_recipe and settlement.processed_stone_recipe were unused after switching to the generic compiled-recipe display. Remove only those obsolete CSV entries; keep strict translation key equality and all existing generic recipe localization intact. No recipe, economy, save schema or gameplay changes. Native schema-10 migration, smelter production, model and UI verification remain pending on this correction. Do not advance to refinery/manufacturing content until native CI succeeds. No owner action required for this repair.


## M04.03 — manufacturing recipe interface QC

Verified run 47176385036 on 51204547 passed SteamOS and Windows: 10,757 core assertions, 279 translation keys, native smelter production/model smoke, persistence/crash recovery and 194-file exports. Add a compact draft recipe input/output preview only when selection differs from the active recipe; keep actual production stats separate. Clear draft on deselection, guard hidden/locked Apply, retain draft on stock refresh. Actual settlement smoke now covers paid smelter construction, selecting alternate recipe without changing state, preview/refresh, hidden Apply refusal, explicit pause+recipe Apply and single-/multi-recipe reselection. No recipe values, save schema or economy changes. Native CI and physical layout review pending. Next refinery/manufacturing chains only after this QC.


## M04.03 — first refinery recipe and liquid production chain

Run 47185149550 on 7da95489 passed both native platforms; SteamOS 10,757 core assertions, actual recipe UI smoke, export and crash recovery. Activate P1 Oil Refinery with provisional HQ1, construction 4 wood + 2 processed stone + 1 iron ingot, one recipe 2 oil -> 1 refined fuel / 10 work. Fuel is liquid with zero starting storage/stock; existing tanks add per-material liquid capacity exactly as for oil. No power generation, refined fuel consumers, final unlock thresholds or shared aggregate tank volume changes. Reuse compiled recipe, atomic production and allocation logic. Schema 11/industry v16/material v7 migrates exact v10 after sequential older migrations; preserve selected smelter recipes, add zero fuel and reject older refinery records. Add inventory name, icon/model mapping, native paid refinery smoke and core exact input/output, capacity removal, blocked output, partial save, migration and online/offline checks. Native CI pending. Next Manufacturing Plant after verified refinery QC.


## M04.03 — first Manufacturing Plant component recipes

Run 47188178414 on 4c1f8ebd passed both native platforms; SteamOS 10,785 core checks, refinery native smoke, persistence/crash recovery and 194-file export. Activate existing P1 Manufacturing Plant model/icon with provisional HQ1 construction 5 wood + 3 processed stone; one copper ingot -> one copper wire / 8 work, or one iron ingot -> one iron plate / 10 work. Both new crafted materials start empty with base capacity 4 and existing crafted warehouse expansion. One selected recipe, existing atomic batch and allocation rules. Schema 12/industry v17/material v8 migrates exact v11 (and sequential earlier saves), adds zero components, rejects historical plant records. Add paid-chain native smoke and core exact debit, recipe selection, target, partial save, migration and online/offline checks. No component consumers or electricity yet. Costs, capacities and HQ threshold provisional. Native CI pending; next consolidate industrial QC before power integration.


## M04.03 — consolidated industry QC

Run 47189755086 on 71baa3f4 passed native SteamOS and Windows, 10,808 core assertions, manufacturing plant and recipe UI smoke, persistence/crash recovery. Add combined actual extraction/smelting/refining/component production test with simultaneous active orders, target capacity, preserved prior products, offline elapsed/idle skip, full-material report, exact online/offline state and durable checkpoint. Bound the expanded inventory list in a scroll container with focus-follow and viewport-aware height; keep existing pin behavior, layout review on physical device remains pending. No schema, balance, recipes or reward changes. Native CI pending. After green QC, prepare isolated electricity allocation and dispatch under G-04–G-09 before activating generators/consumers.


## M04.03 — isolated electricity foundation

Run 47191317905 on 11f377fb passed both native platforms, 10,825 core assertions, inventory-scroll smoke, mixed industrial chain parity and crash recovery. Add pure SettlementPower capacity ledger and conservative common efficiency, renewable-first residual fuel request, and fixed-denominator fractional work arithmetic. Validate zero demand, shortage, restoration, surplus, ordering, extreme integer bounds and partition invariance. No live power requirement, resource debit, generator or save format change. Native CI pending. Next fuel dispatch accounting before live integration, following G-04–G-09. Physical inventory layout review still outstanding.


## M04.03 — isolated generator dispatch and fuel accounting

Run 47197931965 on c03db935 passed SteamOS and Windows, 10,861 core assertions, inventory scroll and native recovery. Add pure renewable-first residual load dispatch, stable generator ID order, shared opening fuel and protected reserves, exact whole-unit debit with generator-local remaining fuel equivalent. Test idle, renewable-covered demand, partial load, depleted fuel, distinct fuels, shared stock, cumulative conservation, ordering and extreme arithmetic. No live generators, save schema, balance or fuel consumption changes. Native CI pending. Next reconcile industrial contention, active demand and powered work with this dispatcher before live activation.


## M04.03 — shared industrial power admission

Run 47200763344 on 6fe12bac passed both platforms, 10,910 assertions, native manufacturing and recovery. Add isolated potential-batch admission combining the current proportional planner with fuel dispatch using protected recipe ingredients and opening inventory. Tests cover mixed powered/unpowered candidates, blocked/paused operations, shared coal, protected stock, renewable priority, stable ordering, scarce fuel and circular refinery dependency. Conservative policy may underutilize scarce fuel; final fairness and actual atomic powered completion remain pending. No live state, schema, balance or building changes. Native CI pending. Next powered work/completion projection.


## M04.03 — isolated atomic powered production

Run 47201703274 on 120b5592 passed both native platforms, 10,946 core assertions and native crash recovery. Add single-second immutable powered tick projection, actual fuel debit, common fractional work, real batch completion, finite-order cleanup, paused/blocked freeze, and ordinary fuel recovery. Tests cover shortage, blackout, restoration, exact ingredient accounting, finite/target orders and prior-tick fuel. Conservative admission and provisional actual-completion cursor remain isolated; no final fairness, live generator/consumer, schema or balance changes. Native CI pending. Next persistent integration design and contention QC.


## M04.03 — isolated power carry checkpoint

Run 47202847754 on cec9a2ba passed both platforms, 10,986 assertions and native crash recovery. Add serializable sparse carry checkpoint adapter with identity validation, removal, canonical ordering and JSON resume parity for both fractional work and unused fuel. Include scarce input completion rotation test. Existing settlement saves remain schema 12, no live electricity state yet. Remaining blockers: legacy due-progress representation, conservative contention/liveness, live definitions and atomic persistence. Native CI pending. Next resolve powered scheduling and integrate real settlement state with compatible migration.


## M04.03 — powered scheduling compatibility and contention QC

Run 47204667936 on 892a458a passed both platforms, 11,016 core assertions and native recovery. Correct legacy due progress support (including excess work and zero new demand), reject invalid due fractions, and preserve scarce-group rotation against unrelated completions. Add twenty replenished contention rounds with equal actual wins, blocked/finite due tests and exact recipe debit. No live save schema or content changes. Native CI pending. Next activate a minimal live downstream powered chain while preserving unpowered recovery; integrate atomic durable carries, no final cross-class balance yet.


## M04.03 — first live electricity chain
Run 47206539609 on 295299cc passed both platforms, 11,110 assertions. Activate basic coal generator and optional powered gears recipe; preserve existing unpowered recipe chain. Schema13 adds zero gears and empty carry for old saves; validate generator/recipe identities, persist carry and separate cursor, clear on replacement/removal. Live test actual paid construction, blackout, half power, restart and offline parity. Minimal power category/inspection and fallback model; generator art and full monitoring pending. Provisional rates and phase priority not final. Native CI pending.


## M04.03 — mixed generation and civilization models
Run 47209333090 on 213c8185 passed SteamOS and Windows (11,129 assertions, schema13, live half-power and offline parity, crash recovery). Earlier run canceled by correction. Add solar and oil generation, P4.01 verified civilization catalog staging and basic/solar/oil model/icon mapping, schema14 migration retaining coal state, mixed power save/offline tests and native paid generation smoke. Provisional rates/recipes/footprints. Asset catalog 47065844257 technically validated candidate; full physical review still needed. Native CI pending. Next actual power monitoring and offline stall QC.


## M04.03 — mixed generation corrective QC
Run 47237704377 on b0158675 failed on both platforms in core fixture: paid solar alongside oil expected Allowed, actual InsufficientMaterials. Replenish via existing unpowered chain before purchases; assert combined affordability and unchanged blackout order/whole/fractional work, retain all exact debit and persistence checks. Add native smoke refill after factory construction. No production rule or save changes. Corrected native CI pending; do not proceed to monitoring until green.


## M04.03 — mixed generation tick boundary follow-up
No workflow/check registered for e353c473 at inspection; previous failure 47237704377 remains latest completed. Retain fixture replenishment correction and fix live refined-fuel same-second handoff by protecting newly produced fuel until next second. Add explicit zero-stock save boundary fixture with exact no-work/no-debit then recovery assertions. Current save schema and provisional balance unchanged. Native verification pending; monitoring deferred until green.


## M04.03 — electricity monitoring
Run 47241234356 on 2241a567 passed Windows/SteamOS (11,166 assertions, P4 generation, 36 models/icons, 76 clips, recovery/export). Add compact grid summary in inventory and per-generator inspection, separate actual last tick from current projection, verify idle no fuel, refinery boundary telemetry, immutable preview and load reset. No save schema or balancing changes. Native CI pending. Next offline stall optimization/QC.


## M04.03 — offline electricity optimization
Run 47246275276 on bb0f899e verified both platforms (11,183 core assertions, TOWER_POWER_MONITOR_OK, 36 model/icon package and crash recovery). Add stable blackout fast-forward and exact admitted shortage duration in welcome-back report; test full-state online/offline parity, 24-hour blackout with zero simulated ticks, refinery recovery and paid-fuel continuation. Native verification pending. Owner supplied six physical playtest screenshots Dec 3; see docs/PLAYTEST_VISUAL_REFERENCE_2026-12-03.md for observed UI/art issues and proposed later design acceptance checks. No design rewrite or source image publication. Next consolidated electricity QC; UI issues tracked for separate targeted design pass.


## M04.03 — offline electricity verified; concurrent visual compile correction
Run 47248690179 on beed2892 passed both native platforms, 11,205 core assertions, native monitor and crash recovery. Stable blackout skip, exact shortage duration and physical playtest notes verified/recorded. Concurrent visual run 47249074072 on 27602aab failed both game compilations despite core passing 11,205 checks; correct spawn portal local names without reverting visual changes. Native verification pending. Consolidated electricity QC remains next, no further features until main green.


## M04.03 — consolidated prototype electricity QC
Run 47249846527 on 1c90e32a passed both native platforms, 11,205 core assertions, P4 assets, power monitor and native recovery. New mixed-generation conservation, management lifecycle and split offline durable parity witness added. CI pending. No new balance or schema changes. After green, scoped starter electricity is ready for prototype acceptance review; M04 owner acceptance, UI clipping and physical visual/control verification remain open. M05 formal expansion remains gated by M04 owner acceptance; additional industrial work must not imply full milestone acceptance.


## M04.03 — electricity acceptance evidence and bounded expedition sidebar
The consolidated electricity witness at f2f6b249 was included unchanged in later main commit 3ad51168, native workflow [47254582422](https://github.com/pixel375/thetower/actions/runs/47254582422). Both SteamOS self-hosted and Windows passed 11,830 core assertions, native power-monitor smoke, persistence, forced termination recovery and export. The earlier run 47253762701 was cancelled during Windows export; its Linux job and Windows core checks passed, and the descendant green workflow supersedes it. Scoped starter electricity automated QC is verified; final cross-class allocation, balance, sustained-active performance and M04 owner acceptance remain open.
P7.13 documentation checkpoint 72c0bb96 preserves visual acceptance as a separate physical gate. Main-game change f03c54cf replaces the top-right auto-growing expedition panel with a vertically bounded, focus-following scroll region and fixed Return/Save & quit footer; selected details and status wrap. Existing callbacks, withdrawal confirmation, combat and save semantics unchanged. Native validation and physical viewport/focus verification pending. Next: check the new workflow and confirm control reachability at 1280x800, then review integrated M04 acceptance and inventory readability. No broad P8/P9 redesign or formal M05 entry.


## M04.03 — inventory and idle power readability
Sidebar workflow 47255503225 passed SteamOS and Windows, 11,830 core assertions, native power monitoring, crash recovery and export. Physical viewport and focus checks remain open. Change inventory heading to Inventory; show explicit Power idle and installed capacity when admitted demand is zero instead of misleading 0/0 at 100%; compact non-idle preview and last-second labels, retain distinction between projected supply and actual previous tick. Native fixture checks idle before and after finite gears order and active 40/40 preview with unchanged telemetry. No economic or persistence changes. New native validation pending. Next integrated M04.03 acceptance and outstanding usability checks; M05 and P8/P9 remain gated.


## M04.03 — integrated powered settlement and expedition recovery QC
Inventory/idle power run 47260780022 on 79f08ca5 passed both native platforms (11,830 core assertions, power monitor, crash recovery and export). Add a combined regression starting from the already-paid mixed generation fixture: bank a real first wave, save an active second wave, enforce settlement management lock, compare 120 actual industrial seconds with offline catch-up through a durable checkpoint, verify finite gear output, frozen battle and no passive or duplicate reward, reload again and withdraw/return with exact settlement parity. No gameplay, save schema, economy or UI design changes. Native validation pending; next review integrated acceptance and physical playtest blockers before formal M05. P8/P9 remain separate.


## M04.03 — integrated QC nullable-flow correction
Run 47262648074 on 511c61b0 failed both platforms at deterministic core compilation (CS8602, Program.cs:2849). The new fixture compared a null-suppressed expedition reference with null using a custom assertion; the compiler cannot infer the assertion guarantees non-null. Replace with explicit null-coalescing throw at entry, and assert successful start of each wave. Preserve the complete paid-industry/owned-expedition, offline, persistence and reward checks. No production changes or weakened compiler settings. Corrective native CI pending; do not advance M04 acceptance until runtime results are verified.


## M04.03 — integrated QC verified; shared power-display projection
Corrective run 47268329006 on 9f4aac71 passed SteamOS and Windows, 11,856 core assertions on SteamOS, native persistence and crash recovery. Integrated powered industry/banked and frozen expedition/repeated checkpoint/withdrawal test accepted in automated prototype scope. Concurrent P7.14 visual workflow 47268940881 on e2b7d66c also passed; preserve its changes. Reduce repeated read-only power projection calls during a stock refresh: share one current projection between inventory and inspected facility; independent management refresh still computes fresh values if needed. Selected powered recipe explicitly reports idle grid when demand is zero and distinguishes nominal recipe power from current grid load. Native smoke exercises idle/active display and read-only fingerprint. No simulation changes, measured performance claim, or M04 owner acceptance. Next verify native workflow and review physical acceptance gates before M05; P8/P9 separate.


## M04.03 — native acceptance baseline and industrial benchmark
Latest native run [47269442289](https://github.com/pixel375/thetower/actions/runs/47269442289) on c16b5d4b passed SteamOS self-hosted Linux X64 and Windows, 11,856 assertions each, power monitor, persistence, externally forced termination recovery and export (194 files each). All recent scoped automated electricity, integrated expedition, HUD and P7.14 visual changes are green. Add opt-in CI --benchmark measurement using two existing paid prototype snapshots (mixed generation and stable blackout), one hour each: measure direct live simulation and offline catch-up elapsed milliseconds and thread allocation bytes, record demand/shortage seconds and simulated/skipped time, assert exact final fingerprint and shortage/time parity. Timing is observational, not a pass threshold; small fixtures may stall and do not represent sustained active large settlements or rendered frame-time. Native results pending. M04 explicit owner approval remains outstanding; do not enter formal M05 or approve P8/P9. Owner can playtest the last verified build now; new benchmark does not change runtime gameplay.


## M04.03 — verified benchmark and owner acceptance handoff (2026-12-04)
Native run [47272101159](https://github.com/pixel375/thetower/actions/runs/47272101159) on 5bb1e04a passed both platforms and aggregate, 11,862 core assertions each, persistence/crash recovery and 194-file export each. P7.15 successor 32157b5c changes only the visual review document; the tested executable sources are identical. No repair needed.

| Paid prototype scenario | Platform | Live 3600 ticks (ms) | Offline 3600s (ms) | Live allocations (bytes) | Offline allocations (bytes) | Simulated / skipped |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Mixed generation, 14 buildings | SteamOS | 209.660 | 10.116 | 112515384 | 1804256 | 34 / 3566 |
| Mixed generation, 14 buildings | Windows | 302.595 | 10.247 | 112515384 | 1804504 | 34 / 3566 |
| Stable blackout, 13 buildings | SteamOS | 608.317 | 0.213 | 175227760 | 55008 | 0 / 3600 |
| Stable blackout, 13 buildings | Windows | 473.604 | 0.187 | 175113288 | 55232 | 0 / 3600 |

Each scenario had identical online/offline and cross-platform final fingerprints. Mixed generation: 11 demand seconds, zero shortage; stable blackout: 3600 demand/shortage seconds. Timings are individual observational samples; thread allocations are cumulative allocations, not retained RAM. Results support existing stall fast-forward, not a late-game FPS or sustained-active scalability claim. No timing threshold or further speculative optimization justified by these samples.

**Automated M04.03 prototype scope verified; awaiting explicit owner approval.** Latest owner screenshots in P7.15 show improved lighting, grid, HQ era, construction controls and accessible expedition exit; they do not establish exact binary, controller interaction, physical save/resume, frame-time or gameplay acceptance. See docs/P7_CONSOLIDATED_VISUAL_REVIEW.md. Owner should use the existing launcher to update, check mining/building/research, powered production, tower placement and wave banking, save/quit/reopen and return, and report blockers or explicitly approve provisional M04 gameplay for M05. No demand for final art/UI approval. P8/P9 remain deferred. Final balance, physical suspend/power loss, cloud/multi-civilization and large active industry benchmarks remain tracked future work. Avoid repeated speculative prototype changes while the owner gate remains open; repair concrete defects, or proceed to M05.01 only on explicit approval.


## M04 approval and M05.01 entry (2026-12-04)
Owner explicitly approved the M04 prototype foundation and authorized M05 industrial expansion, retaining all outstanding improvements and redesign plans in TODO. M04 scoped milestone accepted on verified native baseline 5bb1e04a / run 47272101159 (11,862 assertions on each platform). No final art/UI, physical suspend/power-loss, cloud, balance or large-settlement performance approval inferred. M05.01 starts with isolated deterministic territory ledger reusing all eight existing neighboring preview deposits, cardinal adjacency, provisional gem/level and special victory gates, management lock, offline warning acknowledgement, immutable debit/ownership, stable hidden richness and one opportunity identity per plot. No live settlement purchase, currency spend, save/schema change, extraction multiplier, rare reward issuance or new UI yet. Next after green: durable ownership/seed migration and live settlement/placement integration, then purchase UI and beneficial event foundation. P8/P9 and every other open TODO retained.
