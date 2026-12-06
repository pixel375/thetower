# The Tower — Development roadmap

Status: DEVELOPMENT AUTHORIZED — M01 COMPLETE (foundation scope); M02.01 scoped foundation complete; M02.02 scoped foundation complete; M02.03 scoped foundation complete; M02.04 scoped foundation complete; M02.05 scoped native acceptance; M02.06 native HUD verified; M02 scoped foundation ACCEPTED; M03.01 scoped battlefield foundation verified; M03.02 structural specialization verified; permanent crafting open; M03 scoped combat verified; M04.01–02 scoped verification complete; M04.03 prototype foundation ACCEPTED by owner; M05.01 industrial expansion IN PROGRESS. Baseline: [GAME_PLAN.md](GAME_PLAN.md), 204 decision IDs; see [BLUEPRINT_REVIEW.md](BLUEPRINT_REVIEW.md) for reconciliation and open gates, [TODO.md](TODO.md) for the task ledger. Last planning review: 2026-12-01.
The approved S-02 sequence is retained; these pass subdivisions and acceptance checks are a proposed execution breakdown, not new gameplay rules. M01 foundation acceptance verified at pass 16; M02 scoped QC verified at 3e662d28; M03.01 started. No dates, staffing estimates, paid subscriptions, new hosting, public release or implementation authorization implied.

## Rules of execution

1. Owner authorization obtained. Observe accepted public-repository policy (REV-01); Q-07 practical criterion confirmed (REV-04/A), suspension scope confirmed (REV-06/B); production feasibility remains gated. Other open choices are stage-gated (review register); no need to finalize all content numbers before prototype.
2. Work on main for internal prototyping in the owner-approved public repository; do not treat this as a public release. Owner decision (post-review): retain public repository visibility for now to conserve GitHub Actions compute allowance; use standard free GitHub-hosted runners, avoid paid/larger runners and unnecessary artifact retention. Revisit visibility before sensitive or production-ready material is committed. Public development source and history are accessible to others; this is not permission for public marketing, publication of builds, open-source licensing, or disclosure of credentials, signing keys, production secrets or private user data. Keep secrets outside the repository and workflow logs. No spending authorized. GitHub billing reference: https://docs.github.com/en/billing/concepts/product-billing/github-actions. Review previous pass and dependencies; select next bounded pass; implement only approved behavior; test and correct; commit; verify readback and actual test evidence; update TODO and roadmap. Do not report tests that were not run. Keep source, build and test references reproducible.
3. Every pass includes relevant regression, content validation, save/data-integrity, security boundary, accessible UI/Help and performance checks as applicable. Preserve local ordinary offline play. Use isolated mock trusted service before real authority gates; no real collectible issuance or public collectible testing without M09 readiness.
4. Every milestone ends with consolidated QC, outstanding blockers and owner hands-on acceptance at major playable milestones (M04, integrated alpha/beta and release). Critical defects block progression; minor known issues require explicit acceptance if carried forward.
5. The listed primary requirement mapping prevents omission, not a one-time-only implementation rule; cross-cutting requirements recur in later tests and gate checks. Superseding decisions control. Numeric examples are provisional unless specifically approved. Material deviations, feature cuts, spending and external publication require owner approval.
6. Feasibility work in M01 must assess provenance + shared hosting, not simply move the security problem to M09. If independently secure verification is infeasible, stop restricted issuance and obtain a revised owner decision; do not weaken P-12. Feature freeze before final beta; release candidate changes essential only.

## Milestones

| Milestone | Focus | Entry dependency | Deliverable | Exit acceptance |
|---|---|---|---|---|
| M01 | Technical foundation | Owner authorization; Q-07 practical criterion review; accepted public-repository policy | Buildable deterministic core and early technical-risk evidence; no production infrastructure. | Owner authorizes implementation; clean checkout builds on supported Linux/Windows; tests run; schemas and service boundaries documented; security/hosting spike results recorded (not assumed solved). |
| M02 | Playable settlement | M01 | Small settlement with player construction, extraction, inventory, basic recipes and individual upgrades. | Starting region permits first unlocks without deadlock; resource conservation, placement/limits, capacity, upgrade ownership and UI tested. |
| M03 | Playable expedition | M01; M02 interfaces | One complete standard expedition with readable tower defense and valid progression constraints. | L1T1-style 10 ordinary waves and final boss encounter; placement, targeting, pause/speeds, upgrades, rewards, win/fail/withdraw tests; no double banking. |
| M04 | Interconnected first playable prototype | M02 and M03 | First end-to-end playable milestone; owner playtest required. | S-01/S-03: mining→unlock→fight→bank→reinvest; saves, offline production, commander and two-way progression; native builds and hands-on owner gate. |
| M05 | Industrial expansion | M04 owner acceptance | Expanded land, production chains, infrastructure and economic monitoring. | Deterministic active/offline equivalence and conservation; proportional multi-input/power allocation; no circular recipe or inaccessible progression; no passive collectibles. |
| M06 | Combat expansion | M04; M05 dependencies as needed | Expanded expedition levels, maps, enemy/tower variants and endless. | All configured tiers follow approved wave/encounter rules; deterministic replay, damage/status/LOS tests; meaningful difficulty/reward niches and performance stress. |
| M07 | Commanders and collectibles | M04, M06; authority interfaces from M01 | Full internal collectible mechanics with isolated mock service. | All six rarity definitions, compatible mods, roles, fusion, chests, ownership/transfers/deletion invariants and probability tests; no test economy leakage. |
| M08 | Long-term progression | M05–M07 | Research/capabilities, industrial contracts, milestones and integrated progression. | Dependency graph, repeatability, gem/key/XP and trade-cycle invariants tested; no duplicate research paths or forced wait; owner reviews pacing. |
| M09 | Trusted online infrastructure | M01 feasibility work, M07/M08; owner approval before real hosting | Production-ready verified issuance, authentication and ownership operations within budget. | Independent progression provenance, deterministic verifier parity, invalid state rejection, concurrent/idempotent transactions, disconnect/recovery, host load, privacy/support and real Steam auth verified; no issuance if gate fails. |
| M10 | Visual and interface refinement | M04 onward; full pass after M05–M09 | Original assets, animations, audio, accessible UI, performance and Help. | Representative late-game Deck/desktop runtime evidence, readability, licensed asset register, localization-ready UI, approved interface and input checks. |
| M11 | Alpha/beta quality control | M05–M10; M09 required for public collectible tests | Feature-complete private alpha then approved closed beta; feature freeze before final beta. | Full regression/security/performance/compatibility matrix; owner playtest; no critical issues; isolated test data; frozen scope and documented residual defects. |
| M12 | Commercial preparation | M10; M11 readiness; owner approval for public activity | Approved brand, pre-release translations, demo and Steam distribution preparation. | Verified entitlement/import, demo restrictions, translations, cloud/Steam features, store materials and legal/asset checks; pricing and publication approved separately. |
| M13 | Release candidate | M11, M12 and all required gates | Consolidated traceability, final go/no-go and sustainable support. | Every required decision verified or explicitly revised by owner; critical issues closed; release artifacts, migration/recovery and explicit commercial authorization. |

## Bounded implementation passes

### M01 — Technical foundation

#### M01.01 — Repository, toolchain and repeatable native builds

- Status: COMPLETE — scoped bootstrap/native CI acceptance at 2c8f449; release obligations remain open.
- Dependencies: Authorization
- Primary decision IDs: Q-01, Q-02, Q-12, S-02
- Deliverable and acceptance evidence: Pin Godot .NET and SDK; document repository structure, dependency/asset licenses, SteamOS pull/build/run, Linux/Windows export and CI cost limits; test clean builds and report failures.
- Evidence: Bootstrap source and workflow committed at 2054006748e12bbf30aa53b2b3bd826d9bc1a986; all 11 new files read back. Godot 4.7.2 .NET editor + Godot.NET.Sdk 4.7.2 selected; .NET 10 SDK feature-band roll-forward allows serviced SDK patches, not a bit-for-bit reproducible toolchain. GL Compatibility renderer is a provisional startup choice, not the final Q-03 visual decision. No actual native builds verified yet: current execution environment lacks Godot and dotnet; GitHub combined status returned no statuses, and the available workflow-run lookup is PR-only. CI is configured, not proven successful. Review Actions run/logs and fix any failures before closing M01.01; no change to security/provenance or suspended-run requirements.
- Follow-up evidence: Follow-up source pass at 5ff393bc2b578a24cc9d9a4a75844a73dd5585ab: explicit Godot solution and independent Tower.Core project/reference; provisional SplitMix64 seeded RNG and unbiased bounded draw; integer elapsed-time tick-budget utility (0/1/2/4x, exact fractional carry, explicit overflow); no final tick rate or authoritative command protocol selected. Dependency-free .NET regression console added to Linux/Windows CI; bootstrap smoke now constructs actual UI, checks four English translation keys and invokes referenced core RNG; update helpers tolerate untracked generated Godot sidecars while refusing tracked edits, with fast-forward-only pull. All 14 changed/new source paths read back on main; independent JavaScript BigInt reference calculation matched 3 RNG golden vectors and 30-tick fragmented-time fixture, translation key sets and project references matched. These are static/reference checks, not C# execution. No dotnet/Godot in current container; outbound git unavailable; connected GitHub combined status empty and PR-only run lookup cannot confirm push-triggered Actions. Public web run lookup inaccessible. Native build, C# test, exported startup and actual SteamOS hardware evidence remain pending. M01.01 remains IN PROGRESS; M01.02 reversible preparation only, not accepted. Q-07 conditional security acceptance, authoritative content packaging/command ordering and REV-06 save policy remain unresolved; no gameplay or trusted issuance implemented. Smoke argument is internal and must be removed or excluded before commercial builds.
- Acceptance evidence: 2026-12-02 verification: tower/native-validation success at 2c8f4498421985cc91bd41bebcdbd2013475db76, Actions run 46819203614. Both native matrix jobs and aggregate report completed successfully. Job logs (Linux 143248522225, Windows 143248521838) report TOWER_CORE_CHECKS_OK (6080 assertions) on each platform, zero warnings/errors on Debug builds, editor smoke and native export/startup checks passed. M01.01 bootstrap/toolchain acceptance COMPLETE at this tested baseline; actual Steam Deck hardware, performance and release-specific checks remain later gates. The previous superseded run's error status is not counted as a pass. M01.02 existing prototype core fixtures are now compiled and verified at the same baseline; final gameplay content, command rules, packaging acceptance and Q-07 practical integrity gates remain open.

#### M01.02 — Independent deterministic core and content contracts

- Status: COMPLETE — scoped foundation contracts and owner criterion verified; gameplay/release gates remain.
- Dependencies: M01.01
- Primary decision IDs: Q-04, Q-07, Q-11
- Deliverable and acceptance evidence: Define versioned IDs, schemas, ordered commands, RNG streams, fixed numeric conventions, packaged-release content boundary and localization keys; repeat fixtures across platforms; no loose gameplay overrides or shipping developer tools.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).
- Preliminary evidence: see M01.01 follow-up. Final content contracts, ordering, localization and release-integrity acceptance remain open.
- Follow-up evidence: 2026-12-02 source pass at 676bac83bc72687ad90b1d2427345baba6e5f6f2: provisional StableId grammar, strict versioned resource/recipe JSON parser, empty bootstrap manifest embedded in Tower.Core, ordinal read-only catalogs, LF-normalized SHA-256 source fingerprint, ordered command cursor (completed-tick boundary plus monotonic sequence; rejects duplicate/gapped/late/future commands), regression fixtures, bootstrap content load smoke and CI content/line-ending triggers. Added docs/CORE_CONTRACTS.md. All 10 affected source/documentation paths read back. Seven independent source/reference checks passed (manifest shape, sample recipe references, embedding name, bootstrap hook, newline normalization, command-order reference trace, CI paths). C# fixtures and native exports NOT executed in this environment: dotnet and Godot unavailable, DNS for GitHub API failed, connected combined status empty and PR-filtered run lookup provides no push-run evidence. No gameplay reducer, permanent save schema, actual resource/tower balance, production content integrity proof or trusted rewards implemented. Q-07 and REV-02–06 remain unresolved. M01.01 acceptance still pending; M01.02 remains reversible preparation.
- Follow-up evidence: 2026-12-02 source follow-up at 2c8f4498421985cc91bd41bebcdbd2013475db76: immutable named local RNG stream banks with domain-separated SHA-256/LE64 seed derivation, canonical little-endian length-prefixed diagnostic hashing, and generic immutable-frame transitions validating command order before a pure reducer and advancing ticks only on successful transition. Added regression fixtures for stream isolation, rejected/failed commands and tick RNG rollback, ordinal map ordering, version-sensitive replay fingerprints and independent golden vectors. Python reference computation independently confirmed seed 1591e17af19d2263, binary digest dc9fa0fe27033c59b6c94d6c3de5ff125a3b3b0ce9ad338d9c06fe3ca4b4d0a3, replay counter 88 and frame digest 7241ec2359f533b49b38b56bf7fb62f5e829532db6a631703a47a96d7024b33b. Source readback and static checks passed; these are not executed C# tests. Container still lacks .NET/Godot and GitHub DNS; previous workflow status empty. Added standard Ubuntu CI reporting job with narrowly scoped statuses:write to write tower/native-validation success/failure/error on exact tested commit after Linux/Windows matrix; no artifact publication. Reporting mechanism itself is unverified; status can be absent if canceled, not triggered or permission fails. All versions/encoding/stream IDs and immutable-frame interface are provisional, not final save/wire schemas or gameplay reducer. Generic T must be immutable and reducers side-effect free; no automatic rollback for mutable objects/external side effects. No production authority/collectible issuance, no new gameplay mechanics, no spending. M01.01 native build acceptance remains open; M01.02 reversible preparation only.
- Compiled verification: 2026-12-02 verification: tower/native-validation success at 2c8f4498421985cc91bd41bebcdbd2013475db76, Actions run 46819203614. Both native matrix jobs and aggregate report completed successfully. Job logs (Linux 143248522225, Windows 143248521838) report TOWER_CORE_CHECKS_OK (6080 assertions) on each platform, zero warnings/errors on Debug builds, editor smoke and native export/startup checks passed. M01.01 bootstrap/toolchain acceptance COMPLETE at this tested baseline; actual Steam Deck hardware, performance and release-specific checks remain later gates. The previous superseded run's error status is not counted as a pass. M01.02 existing prototype core fixtures are now compiled and verified at the same baseline; final gameplay content, command rules, packaging acceptance and Q-07 practical integrity gates remain open.

#### M01.03 — Persistence, authority interfaces and save model

- Status: COMPLETE — scoped persistence foundation and activity guard verified; gameplay integration remains M04/later.
- Dependencies: M01.02
- Primary decision IDs: Q-05
- Deliverable and acceptance evidence: Define civilization identity, revision ancestry, atomic local snapshots, transactions, checkpoint and cloud boundaries, ownership references, tombstones and clock policy; crash/retry fixtures and explicit multi-civilization suspension decision REV-06.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).
- Preparation evidence: M01.03 reversible preparation at source commit 0ddf16345c4e8df775a8e29c4177b594e0e3ceae: LocalSnapshot and LocalSnapshotStore provide a provisional opaque local payload envelope with scope UUID, version, monotonic revision, parent fingerprint, SHA-256 corruption check, length bound, immutable copies, optimistic expected-current fingerprint, cooperative file lock, same-directory staged flush and replace, one prior backup and explicit recovery-candidate read. Refuse stale writes, wrong scope, unsupported format and writes over recovery state; do not silently restore or create over corrupted state. Added disposable-directory regression fixtures for three revisions, rotation, stale writes, malformed/truncated data, missing/corrupt primary, incompatible version and abandoned stage files. Readback confirmed source and test files exist; new compiled fixtures/exports not yet verified. Prototype 16 MiB limit, binary format, one backup and storage implementation are reversible technical choices, not finalized game save policy. No actual game saves, durable repair UI, cloud synchronization, offline time accounting, tombstones, verified ownership or multi-civilization session policy implemented; REV-06 and Q-07 remain open. Power-loss/filesystem durability and authoritative transaction semantics require later testing. See docs/PERSISTENCE_CONTRACTS.md.
- Compiled verification: Previous persistence source commit 0ddf16345c4e8df775a8e29c4177b594e0e3ceae verified by successful native-validation status and Actions run 46820880886. Both Linux and Windows matrix jobs, regression console (6,108 assertions per platform), editor startup/native export/startup steps and aggregate report succeeded; build logs showed zero warnings/errors. This is evidence for that revision only.
- Follow-up evidence: Follow-up source commit 9df4ac4fee56551f5a7c5649970ef1cdf9d0c8e3 adds guarded RepairFromBackup, shared staged install and SnapshotRelations comparison. Repair checks expected backup fingerprint under the cooperative lease, refuses healthy/incompatible/wrong-scope primary, restores exact backup revision rather than creating new progression, retains valid backup and quarantines damaged primary separately. Direct ancestry requires both adjacent revision and exact parent fingerprint; identical revisions, same-revision forks, different scopes and unproven ancestry are distinguished. No automatic cloud winner selection. Added disposable-directory regression fixtures for healthy-primary rejection, wrong fingerprint, corrupt/missing-primary repair, evidence preservation, repeated repair refusal, resumed commits and forks, incompatible format and scope. Five source consistency checks passed; latest C# tests and native exports still require CI. Repair requires caller-side ordinary payload validation and independent authority reconciliation; it is not exposed in game UI, does not prevent deliberately induced offline rollback, and does not certify legitimate progression. Quarantine retention, full ancestry history, actual power-loss durability, save schema, clock accounting, cloud conflict UI, deletion tombstones and REV-06/Q-07 remain open. No gameplay, external deployment, collectible issuance or spending.
- Latest compiled verification: 2026-12-02: source 9df4ac4fee56551f5a7c5649970ef1cdf9d0c8e3 passed native validation, Actions run 46821974046. Inspected both platform jobs/logs: 6,133 assertions per platform including guarded repair and revision comparison, zero build warnings/errors, native export/startup and aggregate reporting succeeded. Evidence applies to that tested revision only.

#### M01.04 — Trusted reward feasibility spike (no production deployment)

- Status: COMPLETE — preliminary feasibility evidence recorded; production authority/hosting NO-GO until M09 verification.
- Dependencies: M01.02–03
- Primary decision IDs: Q-06
- Deliverable and acceptance evidence: Assess independently validated start-state provenance and eligible sessions, PHP/MariaDB verifier parity or permitted portable runtime, request budget, concurrency and provider limits; document measured or untested evidence, options and go/no-go. REV-02/03/04/05. No paid infrastructure.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).
- Preparation evidence: M01.04 preliminary feasibility experiment: source ee9be01ef5eae97bf24a3b460fadbc7efcbb0b11 adds development-only PHP CLI primitive parity script and matching C# 10,000-draw digest fixture plus Linux CI step. Exact PHP blob f6408cc306934921120eb4ae8687cb2c96bbc276 matches local executed file. PHP 8.4.24 CLI lint and three runs passed three existing SplitMix64 outputs, named-stream seed, canonical binary digest and independent Python 10,000 raw-draw SHA-256 reference; 35.653–36.846 ms, PHP allocator peak 2 MiB. Not a full replay/hosting benchmark; no bounded-draw parity, actual gameplay rules, database, network, concurrency or hosting limits tested. Extended C# and CI result pending. docs/TRUSTED_VERIFICATION_SPIKE.md records official reference review, proposed bounded PHP verifier and trusted-start provenance, alternatives, single authority and transaction constraints, offline proof limitations and future test matrix. GO internal investigation only; NO-GO real restricted issuance/production, no scope or spending approved. Q-07 and REV-02–06 remain open; M01.02 and M01.03 still require acceptance, M01.04 reversible preparation only.

#### M01.05 — Regression harness, diagnostics and milestone QC

- Status: COMPLETE — foundation diagnostic, benchmark and regression harness verified at pass 16; gameplay metrics and release checks later.
- Dependencies: M01.01–04
- Primary decision IDs: Q-10
- Deliverable and acceptance evidence: Unit/integration/headless simulation harness, deterministic fixtures, consent-based sanitized JSON diagnostics, test isolation, benchmark instrumentation and automated validation; demonstrate reproducible tests.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

**Milestone QC:** Owner authorizes implementation; clean checkout builds on supported Linux/Windows; tests run; schemas and service boundaries documented; security/hosting spike results recorded (not assumed solved). Record actual evidence, unresolved issues, and owner approval where applicable before advancing.

### M02 — Playable settlement

#### M02.01 — Settlement terrain, grid and starting region

- Status: IN PROGRESS — terrain foundation verified; graphical/Deck and land economy follow-up retained.
- Dependencies: M01
- Primary decision IDs: D-01, D-02, D-05, D-06, D-07, D-10, Q-03
- Deliverable and acceptance evidence: Initial authored region, stable plot/deposit identities, protected deposits, no depletion, fixed HQ, valid owned-tile placement, basic clearing only, fixed-angle 2.5D camera; compare original assets/readability with reference.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M02.02 — Starting civilization and material registry

- Status: COMPLETE — scoped starting centers and inventory verified; actual entitlement and recipe integration later.
- Dependencies: M02.01
- Primary decision IDs: E-01, E-10, E-12, F-10
- Deliverable and acceptance evidence: HQ + Tower Research Center + Commanders Center preplaced; starter stock and capacity rules; raw vs crafted warehouses, uncapped expedition materials; validate starting progression graph and over-capacity retention.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M02.03 — Extraction, building construction and limits

- Status: IN PROGRESS — scoped extraction, warehouse and management verified; multi-move UI and later modifiers retained.
- Dependencies: M02.02
- Primary decision IDs: F-01, F-02, F-03, F-04, F-06, F-07, F-08, F-09, F-11, F-12, D-08
- Deliverable and acceptance evidence: Instant purchase, extraction deposit/player cap vs non-extraction HQ cap; automatic collection, relocation retains upgrades, safe demolition; linear purchased-node production and additive bonuses/richness; validate conservation and refund behavior.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M02.04 — Building progression and management centers

- Status: IN PROGRESS — initial individual nodes and HQ eligibility verified; full XP/combat attributes and expanded UI retained.
- Dependencies: M02.03
- Primary decision IDs: N-02, N-03, N-04, N-05, N-06, N-07, N-09, N-12, H-10
- Deliverable and acceptance evidence: HQ <= player; ten-level upgrade tier bands; derived level 1 + purchased nodes; independent branches, HQ-only recipe/building availability, no center stat gate; resolve HQ tab presentation and show accurate next costs.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M02.05 — Basic manufacturing and input/storage conservation

- Status: IN PROGRESS — continuous woodworking verified; finite/target orders native matrix successful; multi-facility allocation follow-up retained.
- Dependencies: M02.02–04
- Primary decision IDs: G-01, G-02, G-03
- Deliverable and acceptance evidence: One active recipe/facility, continuous first then order/target modes, deterministic partial batches and output reservation; use early proportional allocation interface (G-09) and no required roads/power for primitive content.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M02.06 — Settlement interaction, HUD and construction UX

- Status: IN PROGRESS — native HUD and catalog verified; consolidated QC pending; manual/controller/persistence obligations open.
- Dependencies: M02.01–05
- Primary decision IDs: O-01, O-02, O-03, O-04, O-08
- Deliverable and acceptance evidence: World-first corner controls, three center shortcuts, ordinary buildings selected physically, resource pins/inventory detail, contextual upgrades and placement previews; mouse/controller input foundations.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

**Milestone QC:** Scoped native foundation acceptance verified at 3e662d28 (8,273 assertions/platform). Actual remaining obligations remain open in [M02 QC](docs/M02_QC.md); no full game or manual validation claim.

### M03 — Playable expedition

#### M03.01 — Battlefield, movement paths and wave scheduler

- Status: IN PROGRESS — deterministic route/wave and isolated battlefield preview verified; persistent preferences and manual validation remain.
- Dependencies: M01
- Primary decision IDs: C-01, C-02, C-03, C-04, C-05, C-06, C-07, C-11, C-12, M-04, M-05
- Deliverable and acceptance evidence: Compact fixed map, predetermined path and waves, 10 ordinary waves + final encounter, manual default/persisted auto, pause/1x/2x/4x, preview, remaining-HP breach damage; deterministic ordered spawn completion.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M03.02 — Tower content and permanent crafting interface

- Status: IN PROGRESS — preview placement verified; specialization core pending CI; tower-specific balancing discussion required before final thresholds.
- Dependencies: M02; M03.01
- Primary decision IDs: I-01, I-02, I-03, I-04, I-05, I-06, I-07, I-08, C-08, C-09, C-10, E-06, N-10
- Deliverable and acceptance evidence: Base vs branch IDs, deterministic recipes, limited distinct loadout, unlimited affordable fit, 5–2–0, run coins, instant placement/upgrade/sell including paused; no direct relocation, no profitable sell loops.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M03.03 — Targeting, damage and foundational enemy roles

- Status: VERIFIED — scoped foundational combat reducers, native exports and regression suite passed on bad3c697; final balance and content expansion remain later work.
- Dependencies: M03.01–02
- Primary decision IDs: I-09, I-10, I-11, I-12, L-01, L-02, L-03, L-04, L-05
- Deliverable and acceptance evidence: First/Last/Strongest/Weakest/Closest, LOS and attack eligibility, defined defenses, status stacking and three movement types; implement basic subset first and extend at M06; deterministic ordering and attribution tests.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M03.04 — HQ base and combat attribute framework

- Status: VERIFIED — scoped HQ combat, paid attributes and management UI passed 46954310869; durable saves and final balance deferred
- Dependencies: M02; M03.03
- Primary decision IDs: H-01, H-02, H-03, H-04, H-05, H-06, H-07, H-08, H-09, H-12
- Deliverable and acceptance evidence: Persistent HQ snapshot, passive base, HP/regen active-wave delay, seven permanent attributes, additive applicable boosts, no run-local repairs; zero-health failure and correct damage/regen timing.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M03.05 — Boss encounters, standard reward settlement and HUD

- Status: VERIFIED — scoped M03.05 and consolidated QC passed 46958150289; durable integration and later content deferred
- Dependencies: M03.01–04
- Primary decision IDs: L-06, L-07, L-08, L-09, L-10, L-11, B-02, B-03, O-09
- Deliverable and acceptance evidence: Mandatory final boss defeat and encounter resolution, mini-boss breach survival, ordinary kill coins only, wave/encounter banking, final payout once, proper unfinished forfeiture, persistent top HUD and contextual bottom/sidebar; mock restricted eligibility only.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

**Milestone QC:** L1T1-style 10 ordinary waves and final boss encounter; placement, targeting, pause/speeds, upgrades, rewards, win/fail/withdraw tests; no double banking. Record actual evidence, unresolved issues, and owner approval where applicable before advancing.

### M04 — Interconnected first playable prototype

#### M04.01 — Connect the two gameplay systems

- Status: VERIFIED — authored connected campaign QC passed 46961628382 on 7272bb4f (10,047 assertions each platform)
- Dependencies: M02/M03
- Primary decision IDs: A-01, A-02, B-01, H-11, E-02, E-04, E-05, E-07
- Deliverable and acceptance evidence: Separate screens, no settlement management while active/suspended, production continues, HQ level gates combat; prove both directional resource dependencies, earned-only currencies and non-passive XP; initial sources/sinks with no random tower unlock.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M04.02 — Starter commander, ordinary offline production and recovery

- Status: VERIFIED (current single-civilization prototype scope) — 46985082316 on a130d7e6, both native platforms, 10,223 assertions, native persistence and forced termination
- Dependencies: M04.01; M01.03
- Primary decision IDs: J-01, J-11, P-02, F-05, B-06, O-11, O-12
- Deliverable and acceptance evidence: Fixed identical starter zero mods and role exclusivity, one free deployment and no duplicate entitlement; offline catch-up, wave checkpoints, resume/quit and cloud-ready revisions; simulate crash, overcapacity, clock change, duplicate receipts and safe report.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M04.03 — First playable prototype acceptance

- Status: ACCEPTED (prototype foundation) — explicit owner approval 2026-12-04 after verified 5bb1e04a / 47272101159; physical and later release-quality checks remain tracked. See docs/M04_PROTOTYPE_ACCEPTANCE.md.
- Dependencies: M04.01–02
- Primary decision IDs: S-01, S-03, O-05, O-06
- Deliverable and acceptance evidence: One playable region and expedition, small distinct tower/enemy roster (provisional), core Help without tutorial, readable pan/zoom/controls; native builds, diagnostic export, balance tests, owner playtest and explicit approval before expanded gameplay.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

**Milestone QC:** S-01/S-03: mining→unlock→fight→bank→reinvest; saves, offline production, commander and two-way progression; native builds and hands-on owner gate. Record actual evidence, unresolved issues, and owner approval where applicable before advancing.

### M05 — Industrial expansion

#### M05.01 — Land expansion, biomes and settlement events

- Status: VERIFIED — scoped territory/event prototype; run 47385264661. Broader world generation, trusted discovery, final balancing and physical visual review remain open.
- Dependencies: M04
- Primary decision IDs: D-03, D-04, D-11, D-12
- Deliverable and acceptance evidence: Adjacent gem/player-level gates, special victory gates, stable seeded plots, hidden richness, beneficial events only; stable opportunity ID and offline warning seam, no actual collectible issuance; guaranteed early resources.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M05.02 — Expanded manufacturing chains and facility upgrades

- Status: IN PROGRESS — G-10 prototype verified; G-11 dependency inspection and reachability verified, staged unlock pacing and final balance remain open.
- Dependencies: M04; M05.01
- Primary decision IDs: G-10, G-11
- Deliverable and acceptance evidence: Raw→refined→components with HQ-only availability and purchased node effects, dependency inspection; no unreachable ingredients or duplicate displayed-level bonus.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M05.03 — Electricity and deterministic proportional allocation

- Status: VERIFIED — scoped shared-grid, allocation and fuel research prototype; run 47467684969. Final balance and M05.02 dependency signoff remain open.
- Dependencies: M05.02
- Primary decision IDs: G-04, G-05, G-06, G-07, G-08, G-09
- Deliverable and acceptance evidence: Shared grid, proportional shortage, renewable-first fuel dispatch, no battery mechanic initially; one recipe mode, multi-input allocation, output-blocked consumption, active/offline parity and no negative stock.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M05.04 — Optional transport, regional benefits and industry statistics

- Status: IN PROGRESS — G-12 monitoring, advice and offline reports verified; D-09/N-11 topology preview validation pending.
- Dependencies: M05.01–03
- Primary decision IDs: D-09, N-11, G-12
- Deliverable and acceptance evidence: Optional connections and visual transport, unconnected production works, localized bonuses without mandatory routing, actual supply/demand and bottleneck dashboard, gross/net offline reports.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

**Milestone QC:** Deterministic active/offline equivalence and conservation; proportional multi-input/power allocation; no circular recipe or inaccessible progression; no passive collectibles. Record actual evidence, unresolved issues, and owner approval where applicable before advancing.

### M06 — Combat expansion

#### M06.01 — Expedition levels, five tiers and map variety

- Status: VERIFIED — scoped playable L1/L2 catalog, all ten earned tiers and exported restart/recovery; run 47621383988. Physical playtest, L2-specific forced termination and final balance carried forward.
- Dependencies: M04
- Primary decision IDs: B-04, B-05, M-01, M-02, M-03, M-09
- Deliverable and acceptance evidence: HQ sole ordinary level gate plus tier victories, independent higher-level T1 interpretation, five tiers and fixed maps, meaningful short/long choices; specialized modes deferred.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M06.02 — Expanded towers, enemies and encounter content

- Status: IN PROGRESS — controlled baseline and earned economy accounting, then candidate content and balance; final thresholds remain owner-gated.
- Dependencies: M03; M06.01
- Primary decision IDs: M-06, M-07
- Deliverable and acceptance evidence: Expand tower specializations, aerial/LOS/defense variety, predefined boss/ordinary spawns and resource-specific level/tier reward curves; validate all I/L/C requirements as well as M-04/05, no new modes or random wave promises.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M06.03 — Endless and expedition selection/results/records

- Status: NOT STARTED
- Dependencies: M06.01–02
- Primary decision IDs: M-08, M-10, M-11, M-12
- Deliverable and acceptance evidence: Voluntary resource-only continuation, multiplicative bounded difficulty, no bosses or XP/gems/keys/chests; persistent records and victory counted once, preview/selection/results, correct ordinary vs encounter counters.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

**Milestone QC:** All configured tiers follow approved wave/encounter rules; deterministic replay, damage/status/LOS tests; meaningful difficulty/reward niches and performance stress. Record actual evidence, unresolved issues, and owner approval where applicable before advancing.

### M07 — Commanders and collectibles

#### M07.01 — Commander instance definitions, rarities, paths and assignments

- Status: NOT STARTED
- Dependencies: M04; M01.03
- Primary decision IDs: J-02, J-03, J-04, J-06, J-07, J-08, J-09, J-10
- Deliverable and acceptance evidence: Six rarity model, fixed immutable original rolls, rarity ceilings, three unrestricted paths, paid run upgrades and local unlocks, slot/compatibility and role semantics; no unapproved rerolls.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M07.02 — Chests, keys, discovery sources and probability tables

- Status: NOT STARTED
- Dependencies: M07.01
- Primary decision IDs: E-08, E-09, K-01, K-02, K-03, K-04, K-08, K-09, K-10, L-12
- Deliverable and acceptance evidence: One key type, six ordinary chest types available regardless of level, found chest pays once, one mod per mod chest, fixed definitions, source-weighting, final boss/first victory rolls, physical stable treasure and bounds; finalize numerical tables before trusted issuance.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M07.03 — Commander fusion, recycling and mod management

- Status: NOT STARTED
- Dependencies: M07.01–02
- Primary decision IDs: J-05, J-12, K-05, K-06, K-11, K-12
- Deliverable and acceptance evidence: Three matching commanders→next rarity; weighted random inheritance, destroyed inputs/new ID/default unlocks, irreversible mods, favorites/confirmation, no mod tier fusion or pity; test compatibility, expected-value loops and exact transactions in mock.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M07.04 — Account storage, civilization binding and ownership model

- Status: NOT STARTED
- Dependencies: M07.01–03; M01.03
- Primary decision IDs: P-01, P-03, P-04, P-05, P-06
- Deliverable and acceptance evidence: Stable ownership generation; regular items transferable internally, chests bound, no duplicate instance, preserve eligible items atomically on deletion, reset unlocks on external sale; mock only; market not implemented.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

**Milestone QC:** All six rarity definitions, compatible mods, roles, fusion, chests, ownership/transfers/deletion invariants and probability tests; no test economy leakage. Record actual evidence, unresolved issues, and owner approval where applicable before advancing.

### M08 — Long-term progression

#### M08.01 — Material exchange, contracts and industrial milestones

- Status: NOT STARTED
- Dependencies: M05–M07
- Primary decision IDs: E-03, E-11, K-07
- Deliverable and acceptance evidence: Trade rates/rounding/circular exchange tests, generated obtainable contracts consume materials, reroll/XP/gem/key safeguards, no passive chest rolls; restricted rewards use mock trusted criteria only.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M08.02 — Research, capabilities and long-term technological pacing

- Status: NOT STARTED
- Dependencies: M08.01
- Primary decision IDs: N-01, N-08, A-03, A-05
- Deliverable and acceptance evidence: Resolve general capability ownership/location, no duplicate universal research or formal ages; keep old content useful; achievements and milestone definitions, progression graph and pacing; random rewards reserved to approved commander system.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

**Milestone QC:** Dependency graph, repeatability, gem/key/XP and trade-cycle invariants tested; no duplicate research paths or forced wait; owner reviews pacing. Record actual evidence, unresolved issues, and owner approval where applicable before advancing.

### M09 — Trusted online infrastructure

#### M09.01 — Authentication and independent eligibility validation

- Status: NOT STARTED
- Dependencies: M01.04; M07/M08; owner approval
- Primary decision IDs: P-07, P-08, Q-08
- Deliverable and acceptance evidence: Verify Steam identity/entitlement, approved build/rules versions, server-owned starting eligibility and independently validated actions; reject stale, forged, replayed and modified inputs; no insecure client-trust fallback.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M09.02 — Authoritative transactions and production isolation

- Status: NOT STARTED
- Dependencies: M09.01; M07.04
- Primary decision IDs: P-11, P-12
- Deliverable and acceptance evidence: Choose one authority per record, PHP/MariaDB/Steam integration where feasible, secure credentials, issuance, keys, chests, fusion, moves, deletion, idempotency/receipts, failure/retry/reconciliation; separate environments; no real issuance until acceptance.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M09.03 — Connectivity, discoveries and cloud conflict recovery

- Status: NOT STARTED
- Dependencies: M09.01–02
- Primary decision IDs: P-09, P-10
- Deliverable and acceptance evidence: Verified disconnect pauses, reconnect same validated session or permanently downgrade; endless not interrupted; explicit offline plot warning and later independently verified unused opportunity; no auto retrocredits, protect banked rewards, restore/deletion/ownership conflict tests.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M09.04 — Hosting/security/operational acceptance

- Status: NOT STARTED
- Dependencies: M09.01–03
- Primary decision IDs: Cross-cutting validation only; Q-06 (cross-cutting)
- Deliverable and acceptance evidence: Actual host CPU/RAM/request/DB/concurrency measurements, parity/security tests, backup/restore, privacy, logging, support, abuse policy; Q-07 conditional requirement tested; block public collectible tests/release on failure. No spending or insecure fallback.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

**Milestone QC:** Independent progression provenance, deterministic verifier parity, invalid state rejection, concurrent/idempotent transactions, disconnect/recovery, host load, privacy/support and real Steam auth verified; no issuance if gate fails. Record actual evidence, unresolved issues, and owner approval where applicable before advancing.

### M10 — Visual and interface refinement

#### M10.01 — Production art, visual consistency and atmosphere

- Status: NOT STARTED
- Dependencies: M04 onward
- Primary decision IDs: A-04, A-06
- Deliverable and acceptance evidence: Original stylized industrial assets, tech evolution, animation and sound; minimal story, no copied assets; readability at zoom and licensing register.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M10.02 — Usability, accessibility, notifications and settings

- Status: NOT STARTED
- Dependencies: M04 onward
- Primary decision IDs: O-07, O-10
- Deliverable and acceptance evidence: Nonintrusive alerts, configurable settings, UI scale, reduced motion, readable status labels, remapping, safe display changes; update Help and test on Deck.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M10.03 — Scalability, performance and final presentation QC

- Status: NOT STARTED
- Dependencies: M05–M09
- Primary decision IDs: Q-09
- Deliverable and acceptance evidence: Representative and stress scenes, 60 FPS target ordinary/30 exceptional, frame-time/memory/tick throughput, no altered authoritative simulation or arbitrary gameplay caps; real Deck validation.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

**Milestone QC:** Representative late-game Deck/desktop runtime evidence, readability, licensed asset register, localization-ready UI, approved interface and input checks. Record actual evidence, unresolved issues, and owner approval where applicable before advancing.

### M11 — Alpha/beta quality control

#### M11.01 — Alpha/beta acceptance and feature freeze

- Status: NOT STARTED
- Dependencies: M05–M10
- Primary decision IDs: Cross-cutting validation only; R-08 (cross-cutting)
- Deliverable and acceptance evidence: All required implemented systems verified against task ledger; private alpha, closed beta with approval; no public collectible testing before M09, no critical issues, explicit freeze, owner playtest; document noncritical risks.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

**Milestone QC:** Full regression/security/performance/compatibility matrix; owner playtest; no critical issues; isolated test data; frozen scope and documented residual defects. Record actual evidence, unresolved issues, and owner approval where applicable before advancing.

### M12 — Commercial preparation

#### M12.01 — Private codename to cleared commercial brand

- Status: NOT STARTED
- Dependencies: Owner-led naming session; M10
- Primary decision IDs: R-05, R-07
- Deliverable and acceptance evidence: Separate owner-approved name research and clearance; configurable title, authentic screenshots/trailer, organic marketing, no publication or paid outreach without approval.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M12.02 — Free demo and validated entitlement/save transfer

- Status: NOT STARTED
- Dependencies: M11; M09 boundary
- Primary decision IDs: R-03
- Deliverable and acceptance evidence: Starter only, no keys/regular collectibles, T2 ceiling, curated content, full-game-only labels, unlimited playtime, validated ordinary import, no duplicate rewards; resolve exact caps/deletion.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M12.03 — Localization and Steam features

- Status: NOT STARTED
- Dependencies: M10/M11
- Primary decision IDs: R-04, R-06
- Deliverable and acceptance evidence: English initial, reviewed multilingual release, accurate store declarations; Steam Cloud/auth/achievements/stats/Input/presence; conditional cards/market deferred; native compatibility and offline tests.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

#### M12.04 — Commercial price, revenue model and materials

- Status: NOT STARTED
- Dependencies: M12.01–03
- Primary decision IDs: R-01, R-02
- Deliverable and acceptance evidence: Owner approves final price at/below provisional USD 14.99, 30–40% eligible sale target, regional policy, free updates, no microtransactions/paid DLC, no market dependence; verify platform eligibility and assets.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

**Milestone QC:** Verified entitlement/import, demo restrictions, translations, cloud/Steam features, store materials and legal/asset checks; pricing and publication approved separately. Record actual evidence, unresolved issues, and owner approval where applicable before advancing.

### M13 — Release candidate

#### M13.01 — Release readiness and scope compliance

- Status: NOT STARTED
- Dependencies: All M01–M12
- Primary decision IDs: R-08, S-04
- Deliverable and acceptance evidence: Consolidated A–S acceptance, approved changes only, freeze, all required gates and regression evidence, save migration/recovery, owner authorization, no paid Early Access initially; post-launch free updates and sustainable support.
- Evidence: pending (commit, test command/results, runtime/owner validation where required).

**Milestone QC:** Every required decision verified or explicitly revised by owner; critical issues closed; release artifacts, migration/recovery and explicit commercial authorization. Record actual evidence, unresolved issues, and owner approval where applicable before advancing.

## Explicitly deferred / excluded

Conditional: Steam Community Market and Trading Cards, competitive online leaderboards, multiplayer/co-op/PvP, additional platforms, optional future technologies and specialized expedition modes. No initial Workshop/gameplay modding, paid DLC, microtransactions, paid Early Access initially, mandatory online ordinary gameplay, mandatory tutorial, story campaign, direct tower relocation, advanced land preparation, functional construction timers/workers, formal ages, mandatory logistics, passive collectible farming, mod tier fusion, pity rolls or additional movement categories. Do not turn conditional work into a launch dependency. Review actual exclusions in GAME_PLAN.md.

## Completion tracking

M01 accepted at pass 16; M02.01 in progress. See latest evidence below; no later milestone accepted.

### M01 development pass 8 evidence

Previous pass verified: Actions run 46822606242 at ee9be01ef5eae97bf24a3b460fadbc7efcbb0b11 passed Linux/Windows native builds, 6,134 assertions each, zero build warnings/errors, editor/export startup and aggregate reporting; Linux PHP 10,000-draw parity passed (148.434 ms, allocator peak 2,097,152 bytes).

Development pass 8: test-only bounded synthetic command replay in C# regression project and PHP CLI fixture. Fixture-owned anchor, exact version and sequence checks, bounded 128 ticks/256 commands, legal spending, deterministic power-of-two RNG and canonical state digest. Independent Python reference: final tick 8, sequence 4, stock 55, spent 18, RNG state f1bbcdcbfa53e123, digest c33fc4716c427914c94bb5d4704cdc16e86077a853631e77ba4fed54e11f69df. Rejection cases cover wrong anchor/version, excessive budgets, duplicate/gapped/late/boundary commands, invalid amounts, insufficient stock and mismatched claims. New CI execution pending. Limits and rules are test-only; no network parser, authenticated anchor, production game rules, receipt transaction, real hosting or restricted reward issuance. Q-07 and REV-02–06 remain open.

### M01 development pass 9 evidence

Pass 8 verified at 4fa5856c0226c07064c2a1b8a512a970919b243c, Actions run 46824998596: Linux and Windows each passed 6,152 assertions, zero build warnings/errors, editor smoke, native export/startup, and aggregate reporting. Linux PHP replay passed with the expected digest (0.244 ms fixture runtime); 10,000-draw parity passed (167.276 ms, PHP allocator peak 2,097,152 bytes). Independent Python recomputation in pass 9 confirmed stock 55, spent 18, RNG state f1bbcdcbfa53e123 and the documented digest. No full-game or hosting throughput conclusion.

Development pass 9: isolated C# in-memory transaction fixture under tests/Tower.Core.Checks only. Server-owned synthetic actor/session/opportunity and expected revision; snapshot journal input and bind exact request plus canonical journal fingerprint to a receipt. Independently replay outside the lock, then recheck eligibility and idempotency within the commit lock. Publish balance, consumed opportunity, receipt and revision together as one state replacement; simulated precommit failure leaves all unchanged. Regression cases exercise wrong actor/session/revision, false or ineligible outcomes, exact/lost-response retry, changed body/journal, duplicate opportunities under different request/session IDs, stale progression, later valid progression, injected rollback, and 32-way parallel identical/competing claims. New CI pending. Mock one-unit counter, fixed anchor and revision sequence, lock and in-memory copying are test choices only; no actual item, database, network/authentication, persistence, process-crash safety, cross-worker uniqueness, real Steam or hosting validation. No approved gameplay rule changed.

Next: validate pass 9 CI; extend the mock experiment to durable SQL transactions, uniqueness constraints and retry/disconnect/crash tests in isolated disposable local storage only if available. Actual MariaDB/Hostinger deployment requires separate evidence and approval. Q-07 and REV-02–06 remain open. M01.01 complete, M01.02 in progress, M01.03–04 preparation only.

### M01 development pass 10 evidence

Pass 9 verified at 3af2bf0dbc8e808fc1be5f6ecd34fc5b2599bf3c, Actions run 46825600901: 6,181 assertions per platform, zero build warnings/errors, both editor/native export/startup checks, Linux PHP parity/replay and aggregate reporting succeeded. Includes 32-way in-memory identical and competing reward claim tests.

Development pass 10: isolated Python standard-library SQLite transaction experiment at tools/verification-spike/sql_spike.py, using only synthetic preverified inputs and disposable temporary database. Database primary/unique constraints bind request and opportunity per actor; revision compare-and-update plus receipt insert in one transaction; full synchronous setting, prepared statements, connection reopen and process termination before/after commit. 16 competing requests and 16 identical retries are launched via independent subprocesses (up to 8 concurrently). Local Python 3.13.5 / SQLite 3.46.1: two full runs passed 18 checks each; py_compile passed. Initial connection context/explicit close conflict was fixed before successful runs. Added Linux CI execution; new CI pending. This is a generic transaction mechanics experiment, not a replay-to-SQL integration, MariaDB schema, actual authentication, production receipt or real issuance. Local filesystem process termination is not power-loss proof. SQLite chosen as available dependency-free development fixture, not as the game's backend or a replacement for MariaDB.

Next: verify pass 10 CI, consolidate the M01 technical feasibility evidence and remaining decision gates; investigate actual MariaDB/PHP transaction semantics in isolated CI or local tooling before real hosting. Representative workload, provenance, Q-07 and REV-02–06 remain unresolved; no new infrastructure or spending authorized.

### M01 development pass 11 evidence

Pass 10 verified at 75dfc8c1256a8f6adc33767fca1ab331a39247db, Actions run 46826156226: 6,181 C# assertions on both platforms, zero warnings/errors, native editor/export/startup and aggregate status passed; Linux PHP primitive/replay parity and SQLite process recovery (18 checks, SQLite 3.45.1) passed.

Pass 11 adds a CLI-only PHP PDO/InnoDB fixture with actor-row locking, unique receipt/opportunity constraints, conditional revision update, transactional receipt insertion, disconnect before/after commit, exact/conflicting retry, stale/unknown session rejection, eight competing and eight identical subprocess requests, and direct unique-constraint check. Linux CI uses a disposable MariaDB 11.8 container on a random loopback-only port, creates only fixture tables, masks ephemeral passwords and removes the container on exit. Floating 11.8 patch tag is a feasibility choice; actual version logged. Local environment has PHP but lacks MariaDB, Docker and PDO MySQL; new test execution pending. Synthetic preverified inputs only; no real authentication, gameplay, hosting, power-loss proof, production authority or spending.

After CI validation prioritize M01.05 sanitized diagnostics and milestone QC rather than speculative backend implementation. M01.02 practical integrity criterion and M01.03 suspension policy require owner decision before affected architecture. Real gameplay verification, provider capacity and production authority remain unproven. M02 entry remains gated by M01 acceptance.

See [M01 foundation QC and entry gates](docs/M01_QUALITY_CONTROL.md).

### M01 development pass 12 evidence

Pass 11 verified at 6517963199af7f2d2642e8681bdc3884bbd82353, Actions run 46827143916: 6,181 C# assertions per platform, zero warnings/errors, native startup/export, PHP parity, SQLite 18 checks and PHP/PDO MariaDB 18 checks on 11.8.10-MariaDB-ubu2404. Production host capacity and gameplay provenance are not established.

Pass 12 begins M01.05 reversible preparation: allowlisted opt-in bootstrap JSON diagnostics with schema/game/content/rules versions, catalog counts/fingerprint and fixed RNG probe; local-only explicit button, disclosure and success/failure text. No account IDs, raw logs, device info, saves or uploads. Adds eight core assertions, English translation/source consistency checks, game reference audit, exported executable/PCK and loose development-file audit, and named resource absence checks in runtime smoke. Current fixed filename overwrites prior report; game version is provisional and guarded by source check. Full PCK inventory, user-driven UI test, diagnostic write failure simulation, gameplay metrics, benchmark harness, accessibility and commercial release checks remain open. New C# and native CI execution pending.

Next: verify pass 12, address failures, finish bounded foundation QC and present concrete Q-07/REV-06 decisions before affected commitments. Do not expand speculative backend until gameplay reducers exist. No change to approved gameplay, no real reward issuance or spending.

### M01 development pass 13 evidence

Pass 12 source eabd0a2f360ce3f5a77f900d4e9de505cc15f617, Actions run 46827598363: both native matrix jobs completed successfully with 6,189 assertions per platform, eight English keys, 194 exported files inspected on each platform, zero build warnings/errors, editor/export startup, PHP parity, SQLite 18 checks and MariaDB 18 checks. Aggregate report completed successfully.

Pass 13: fix report truncation risk by generating consent-gated JSON before filesystem work, staging with a unique same-directory file, flushing and replacing only when ready. Ten new disposable-directory regression assertions cover creation, no-consent behavior, overwrite, failed replacement and temporary cleanup. Add optional test-only reproducible 100,000-draw RNG benchmark (warmup, fixed seed, repeated checksum, elapsed times with no timing threshold), enabled in CI. No actual gameplay metrics, disk power-loss guarantee, full PCK inventory or commercial acceptance. New CI pending.

Next: verify pass 13 CI and aggregate report; obtain owner decisions on Q-07 and REV-06; complete remaining M01 acceptance or identify precise follow-up. Prepare settlement entry requirements without committing unresolved save or security policy. No change to approved gameplay, no production deployment or spending.

### M01 development pass 14 evidence

Pass 13 at 37bf1a5630c919ab439539319124ac0aa91814ad, run 46827976943: 6,199 C# assertions on both platforms, benchmark checksum d9ee7db1845951d9 on each; Linux PHP parity, SQLite 18 and MariaDB 18 checks passed. Windows editor/export/startup and 194-file audit passed, zero build warnings/errors. Linux failed at unauthenticated GitHub release metadata API rate limit before Godot installation; no Linux native build/export acceptance for this revision. Aggregate report job succeeded in recording the failed matrix.

Pass 14 removes unauthenticated release metadata API lookup from native CI. Direct official release URLs with mandatory pinned SHA-256 hashes for Linux/Windows editors and .NET templates, obtained from official godot-builds 4.7.2-stable release metadata. Bounded three attempts with timeout and partial file cleanup, no unverified download accepted. No additional jobs, cache storage, paid runners or game code changes. New CI pending. Existing actions/checkout and setup-dotnet v4 runner Node.js deprecation warning remains a separate maintenance item; not the failure cause.

[M02 settlement entry preparation](docs/M02_SETTLEMENT_ENTRY.md) is planning only. Next: verify the pass 14 native CI fix, resolve REV-04/Q-07 and REV-06 with owner, complete foundation acceptance, then implement M02.01 from the settlement entry plan. No unapproved gameplay policy assumed.

### M01 development pass 15 evidence

Pass 14 at 4fa156e9c3183bbe56778844cc6f6f0d50bd7698, Actions run 46828412481: both platform jobs and aggregate completed successfully. 6,199 C# assertions each, identical benchmark checksum d9ee7db1845951d9, 8 English keys, 194 loose exported files per platform, zero compiler warnings/errors, native startup/export, Linux PHP primitive/replay parity, SQLite 18 and MariaDB 18 checks. Direct pinned toolchain downloads verified; prior Linux metadata API failure resolved. Actions Node.js 20 deprecation warning remains distinct from compiler warnings.

Pass 15 adds tests/settlement_entry_checks.py, a standalone development-only constructive starting-economy witness, and executes it on the existing native matrix. Local Python execution passed 24 checks and a 12-step witness. Provisional synthetic resources, capacities, costs and explicit action batches exercise initial affordability across multiple facilities, required deposits, HQ and facility prerequisites, duplicate fixture construction, missing goal, storage blocking, no consumption on rejected output and over-capacity consumption. This validates one supplied path, not a general solver, terrain placement test, production clock, proof of all real starting configurations, or finalized gameplay balance. Test file only, outside the game project; no changes to runtime, save/online policy or approved decisions. New CI pending.

Technical work independent of REV-04/Q-07 and REV-06 is now substantially prepared. Verify pass 15 CI; obtain explicit owner decisions before finalizing the affected architecture and formally entering M02. Do not extend speculative backend or invented gameplay policy in place of approval. Actual terrain and settlement implementation are not started.

### M01 development pass 16 evidence

Pass 15 verified at 27c9969a731b375ad34206ed65790ad6d61fe088, Actions run 46829028326: both native jobs and aggregate success, 6,199 C# assertions each, 24 starting-economy witness checks each, 8 English keys, 194 exported files per platform, zero compiler warnings/errors, Linux PHP parity/replay and SQLite/MariaDB 18 checks each.

Pass 16 records explicit owner approvals REV-04/A and REV-06/B in the authoritative blueprint, risk register and current tracking. Adds an immutable, local-only civilization activity policy guard with 36 regression assertions: multiple suspended civilizations, only one running, no switching/settlement management during combat, suspended civilization management and participating loadout locks, resume/withdraw/complete transitions and invalid restored activity rejection. It is not yet wired into a game, durable session lease, save payload or reward settlement; caller must coordinate state, checkpoints and authority. No cross-device security claim. New CI pending.

M01 foundation exit review: authorization, clean native builds, deterministic content/command primitives, local snapshot/recovery and documented identity/authority boundaries, opt-in diagnostics, regression/benchmark harness and measured synthetic PHP/SQL feasibility are evidenced at the prior baseline. Owner decisions now recorded. Pass 16 policy guard requires CI before closing M01 and entering M02. M01 acceptance is scoped to prototype foundations, not full Q-05/Q-06/Q-07/Q-10/Q-11 release requirements. Production provenance/host capacity/authority remain REV-02/03/05 at M09; actual checkpoint/cloud/offline clock/payload integration M04 and later; Deck/manual testing and final package/tamper audits later. No restricted issuance.

Next: verify pass 16 CI, formally record scoped M01 exit if green, and implement M02.01 starting terrain/grid/HQ placement with provisional data and original 2.5D visuals. Reconcile remaining requirements before their affected features, not as a reason to block unrelated terrain work.

### M02.01 development pass 1 evidence

M01 accepted at 6740e5fb3efa674e62b7f35859111c7b011737de, Actions run 46835265889: 6,235 C# assertions per platform (including 36 activity-policy assertions), 24 settlement witness checks each, 8 English keys, 194 loose export files per platform, zero compiler warnings/errors, native editor/export/startup and aggregate success, Linux PHP parity and SQLite/MariaDB 18 checks each. REV-04/A and REV-06/B owner approved. Scope is foundation only: actual gameplay persistence, cloud/clock/reward settlement, production authority/hosting, Deck hardware and commercial security gates remain later.

M02.01 development pass 1 begins: pure authored StartingRegion with provisional 16x16 owned central plot, eight neighboring unowned preview plots, fixed 2x2 HQ, four stable non-depleting deposit identities, vegetation/rock restrictions, footprint rotation and overflow-safe placement checks; original primitive-mesh Godot 3D terrain, orthographic fixed-angle camera, keyboard pan, wheel zoom, reset, click tile inspection and localized result feedback. No construction purchase, actual clearing, extraction, land expansion or saves yet; neighboring plots are flat placeholders, no procedural generation yet. Added 33 C# assertions and extended smoke to check scene/deposit creation and localization. CI pending; no manual graphical verification in current environment. Dimensions, positions, colors and camera settings provisional.

Next: verify M02.01 pass 1 CI and fix any regressions; refine terrain visibility, camera/selection and protected-resource placement, add clearing/placement state only within approved mechanics, and prepare M02.02 starting inventory and management centers. No production deployment or spending.

### M02.01 development pass 2 evidence

M02.01 pass 1 at 4a35e34f9cf08bef8f59f6569719e6e6e51da5e5, Actions run 46835879557: both native matrix jobs succeeded, 6,270 C# assertions each (35 new), 24 settlement witness checks each, 18 keys, 194 exported files each, zero compiler warnings/errors, editor/export startup and Linux PHP/SQL checks passed. Aggregate success. Initial clean editor import logged missing generated translation before CSV import; later startup passed. Addressed in pass 2; not a zero-engine-error claim.

M02.01 pass 2 adds deterministic visible neighboring terrain (eight unowned preview plots with stable ordinary deposit identities and sparse vegetation/rocks; fixed prototype seeds, no land purchases or richness/discovery), safe in-memory clearing of owned ordinary vegetation only, 1x1/2x1 footprint inspection with rotation and amber clearing feedback, resource-name inspection, middle-button camera drag, original low-poly tree meshes, and runtime translation registration after import. Clearing is explicitly a preview action with no cost, yield or persistence until inventory integration; not finalized balance. Added 40 core assertions (including loop cases), smoke exercises clearing and rotation on disposable scene state, no disk writes. New CI pending; no manual graphics or Deck verification.

Next: verify pass 2 CI and translation import/export, refine any failures, then start M02.02 preplaced management centers and initial resource inventory/capacity model. Preserve later land purchase/discovery, clearing cost and gameplay save requirements.

### M02.02 development pass 1 evidence

M02.01 pass 2 verified at 9272007c44661fd4641c961eb177766a6f14b749, Actions run 46836322535: native matrix and aggregate success, 6,310 C# assertions each, 24 witness checks each, 25 English keys, 194 export files per platform, zero compiler warnings/errors and no prior translation-loading error in inspected logs. Scoped terrain foundation accepted; graphical/Deck validation and later land expansion/clearing economy remain open.

M02.02 pass 1: preplace HQ, Tower Research Center and Commanders Center with protected 2x2 footprints and shared physical selection/shortcut inspection; original distinguishable primitive meshes. Embedded starting-material manifest v1 (wood 4/12, stone 2/12, copper 0/6, iron 0/6, plank 0/4), same provisional values as starting-economy witness. Immutable shared inventory supports independent raw/crafted warehouse capacity, overcapacity retention, atomic ordinary batch debit/credit, validation and overflow rejection; uncapped expedition category tested with synthetic zero-stock fixture, no production mint or actual expedition catalog. Toggleable read-only inventory panel. No real construction, warehouse purchase, production, management menus, durable new-civilization entitlement or starter commander implemented. New CI pending; values/layout provisional.

Next: verify native CI and resolve regressions; finish M02.02 with starting catalog/recipe graph validation and initial civilization state, then begin M02.03 purchase/extraction. Preserve starter commander integration at appropriate milestone and no duplicate entitlement; no real trusted reward issuance.

### M02.03 development pass 1 evidence

M02.02 pass 1 verified at cc024df64cc9f12a0fc6a328df0f4e4950972f19, Actions run 46837182830: both native jobs and aggregate successful; 6,366 C# assertions each, 24 witness checks, 41 English keys, 194 exported files per platform, zero compiler warnings/errors, native scene startup/export, PHP/SQL feasibility regression. Starting inventory and protected centers verified.

M02.03 initial construction/extraction pass: shared single-threaded SettlementSession owns region, immutable material inventory, extraction instances and active industrial second transitions. Four compiled provisional extraction definitions; 1x1 footprint, orthogonal adjacency to matching owned deposit, one facility per deposit, four extraction facilities at player level 1; instant atomic costs, no duplicate placement or invalid terrain, automatic 1-unit production every 2 seconds (wood/stone) or 4 seconds (copper/iron), per-resource capacity blocks output without affecting others. Build selector and explicit Construct button, dynamic affordability/placement feedback, live inventory labels and original facility meshes; new smoke builds lumber and checks automatic credit. Added 35 runtime-core assertions validating the actual path from starting stock to all four extraction facilities and capacity. No finalized balance, upgrade/player progression, offline timing, construction persistence, manufacturing, warehouse construction, relocation/refunds, animation or production bonuses. Clearing remains provisional no-cost preview. New CI pending. M02.02 foundation accepted; full recipe and starter entitlement integration later.

Next: verify CI and test real rendered layout; complete construction/extraction limits/feedback, warehouse construction and inventory refresh, then manufacturing and upgrades. Use real gameplay reducers for future reachability checks. Preserve offline production and reward restrictions for later integration.

### M02.03 development pass 2 evidence

M02.03 pass 1 verified at e4708af9f05c3a7b4d6dfca901e3cfa220661169, Actions run 46838090351: both native jobs and aggregate successful; 6,401 C# assertions each, 24 witness checks, 55 English keys, 194 export files per platform, zero compiler warnings/errors, scene build/extraction smoke and Linux PHP/SQL checks.

Pass 5 / M02.03 pass 2: raw and crafted warehouses with separate per-material capacity increases, provisional 4 wood + 2 stone cost each, +12 raw/+8 crafted capacity, one of each per HQ level; no extraction slots consumed. Added stable monotonic instance IDs, lifetime credited output, atomic validated multi-building relocation core (UI single-building move/confirm/cancel), partial demolition refund floor(50%) per paid material, confirmed UI demolition and preservation of over-capacity holdings including legitimate refunds. No free production from warehouses, no refund twice, no reuse of IDs. Rendering tracks per-instance nodes. Added 34 regression assertions and move/demolition smoke; live selection feedback refreshes after credited output. Values and single-tile footprint provisional; no upgrades or full multi-move UI yet; actual rendered layout and native CI pending. Offline/save and advanced modifiers remain open.

Next: verify pass 5 CI; fix regressions; add building upgrade and HQ-level gated progression with legitimate player progression dependency, preserve no duplicate level purchase and no new management center gate. Complete staged multi-building editor and production/clearing economy follow-up as applicable.

### M02.04 development pass 1 evidence

Pass 5 verified at 3af11abaa6b5a001199a82ccae74e5709d30b75f, Actions run 46840579514: both native jobs and aggregate success; 6,434 C# assertions each, 24 witness checks each, 67 English keys, 194 export files per platform, zero compiler warnings/errors, native relocation/demolition smoke and Linux PHP/SQL checks.

Pass 6 / M02.04 initial progression: provisional individual sequential T1/T2 upgrade nodes, derived ordinary level 1 + purchased nodes, HQ ten-level bands, linear extraction +1 unit per cycle per node, warehouse +4 capacity per eligible material per node; partial batch capped by remaining storage. Upgrades preserve identity/progress on relocation and refund floor(50%) of total actually invested materials on demolition, remove full upgraded warehouse capacity. Add HQ purchase/eligibility core and UI preview; player level remains 1 until real approved XP sources are implemented, no debug level grant. Reserve essential starting materials against construction/upgrade/demolition deadlocks. Selection upgrade button, next cost/level/lock feedback and small visual marker. Added regression checks and adapted native smoke for protected demolition. No finalized balance, no combat stats, no full HQ Mining/Combat tabs or multi-branch UI yet. CI pending; manual visuals not verified.

Next: verify CI, address any regression, reconcile progression UI and actual capacity/production feedback, then implement first manufacturing recipe with real input/output conservation. Full player XP, HQ combat attributes, expanded branch content, save/offline and production gate follow-up remain.

### M02.05 development pass 1 evidence

Pass 6 verified at 20119bb09b9d696570964accd318d45302e803bf, Actions run 46842582974: both native jobs and aggregate success; 6,472 C# assertions each, 24 witness checks, 76 English keys, 194 exported files per platform, zero compiler warnings/errors, native startup/export and Linux PHP/SQL checks.

Pass 7 / M02.05 initial manufacturing: compiled woodworking workshop (2 wood + 2 stone, HQ1, provisional one per HQ level, no deposit or power prerequisite), continuous plank recipe (2 wood -> 1 plank, 6 work units, +1 work/second per purchased upgrade node). Whole batches consume inputs and credit outputs atomically on completion; missing ingredients, full output and protected starting stock pause work without consuming materials or stockpiling blocked work. Workshop shares existing construction, relocation, demolition, upgrade and inventory lifecycle, independent HQ allowance and actual credited lifetime output. UI shows recipe, work progress and blocked state; added 32 regression assertions and native smoke. Single recipe and only one workshop at HQ1; order/target mode, proportional multi-facility allocation, input reservations for general competing recipes, durable saves/offline, additional recipes, final balance and manual visuals remain open. HQ tier and player-level integration remains gated on actual XP; no fabricated progression. CI pending.

Next: verify pass 7 CI, fix regressions, implement quantity/target production modes with exact batch accounting and progress preservation; plan deterministic fair shared-input allocation before enabling multiple competing workshops. Then refine HUD and begin M04 persistence/integration only at roadmap gates.

### M02.05 development pass 2 evidence

Pass 7 verified at 19fd63dbc3d93f127ea7770eccd1d62fc525c22e, Actions run 46845791583: both native jobs and aggregate success; 6,503 C# assertions each, 24 witness checks, 82 English keys, 194 exported files per platform, zero compiler warnings/errors, native manufacturing startup smoke and Linux PHP/SQL checks.

Pass 8 / M02.05 pass 2: per-workshop continuous, quantity order, inventory target and explicit pause/cancel modes; finite orders decrement only when whole output batches actually commit, target compares actual shared stock each tick, capacity and ingredient blocking preserve remaining work/order, relocation retains mode and progress. Explicit replacement resets uncommitted work without material loss; same unchanged mode/remaining amount is idempotent. Provisional numeric request bound 1..1,000,000 units. UI mode selector, quantity/target field and Apply order, live order/blocked/completion labels; drafts not overwritten by live inventory refresh. 45 new regression assertions and native finite-order smoke. Target consumption-resume checked in pure goal helper; no current plank consumer in live catalog. Single workshop at current HQ1; multi-facility proportional allocation and general reservations, recipe selection/catalog expansion, actual consumption of crafted inputs, durable saves/offline and manual graphical/Deck verification remain open. Pause cancels current order and unpaid progress, not a suspend/resume of an order. CI pending.

Next: verify pass 8 CI, resolve regressions, finish scoped M02.05 single-workshop acceptance and prioritize M02.06 world-first compact HUD, construction and management interaction. Retain G-09 proportional allocation as required before enabling multiple workshops in playable progression; no need to fabricate XP or add unapproved recipes.

### M02.06 development pass 1 evidence

Pass 8 at 6a6e8a21268f5d129d239405e4172f9f0d071aea, Actions run 46846540356: both native matrix and aggregate successful; Windows 6,548 C# assertions, 91 keys, zero compiler warnings/errors, 194 loose export files; Linux job success (full log review pending). No claim of manual visual verification.

Pass 9 / M02.06 first HUD pass: compact top-left inventory/statistics and player level, collapsible selected material pins (default wood/stone; session-only), contextual right building/deposit/clearing panel with close, top-right management shortcuts/menu, bottom-left Build toggle with category-filtered selectable facility list and owned/required costs, closed details by default. Preserve live construction, upgrades, manufacturing and relocation controls. Basic Help reference in menu, no tutorial or additional onboarding gate. Statistics are actual lifetime outputs of currently existing facilities, not aggregate history or instantaneous rates. Arrow focus guards; text editing does not pan camera, clicking world releases focus. Native smoke checks clean HUD, contextual manufacturing, pin data and close behavior. No finished visual cards/icons, persistent pin preferences, XP/gem/key values, controller cursor, remapping, final UI polish, manual graphical validation or platform certification. New native CI pending. No economic rule changes.

Next: verify pass 8 aggregate if still pending and pass 9 native CI; fix visual/interaction regressions and improve compact responsive layout, category cards, contextual upgrades and controller navigation. Keep later M03 combat, M04 saves/offline and restricted authority gates separate.

### M02.06 development pass 2 evidence

Pass 9 at 17f1da77dcf5b5048a1f96c63019d4b92753f60f, Actions run 46847061874: Windows native success (6,548 assertions, 108 keys, 194 export files, no compiler warnings/errors); Linux 6,548 assertions, source/witness, PHP parity/replay and SQLite checks passed; MariaDB Docker Hub TLS handshake timeout before test execution stopped Linux native export. Aggregate failed; not a gameplay failure or full matrix pass. Bounded pull retries added in pass 10, still fail closed on exhausted retries.

Pass 10 / M02.06 pass 2: category-filtered selectable two-column building buttons with readable costs/tooltips and muted unaffordable state (still inspectable); explicit Construct confirmation retained. Expand/collapse individual upgrade detail, next-node benefits and identity-bound view; pure nonmutating relocation preview shares exact commit validator; valid/invalid destination feedback and visible tile-edge outline, disabled invalid move confirmation. Nine new regression assertions and expanded native HUD smoke. CI image pull retries (3 x 90-second bound with backoff, no implicit second pull, 8-minute step limit); retain MariaDB test. No economy changes. Cards use text/colored preliminary styling, not final visual assets; full hover/controller interaction, persistent pins, viewport/manual graphics, full HQ tabs and other milestone obligations still open. New CI pending.

Next: verify native matrix including MariaDB retry and UI smoke, then consolidated M02 QC. Resolve scope gaps explicitly before accepting a limited playable settlement foundation and proceeding to M03; no claim of complete game/Steam Deck readiness.

### M02 consolidated QC pass 11

Pass 10 verified at 16a6f183e3699dfc7676ba8d8ec87313ef397c9e, Actions run 46847868411: both native jobs/aggregate success, 6,557 C# assertions per platform, 24 entry witness checks, 114 English keys, 194 export files each, zero compiler warnings/errors; Linux PHP parity/replay, SQLite18 and MariaDB18 success. Previous external registry failure did not recur; retry path not exercised.

Pass 11 consolidated M02 QC: real deterministic settlement state fingerprint including region, inventory, building/order/upgrade/progress, IDs and allocation cursor (diagnostic only); integrated actual reducer replay from start to 4 extraction facilities, workshop, crafted warehouse, finite order, relocation and upgrade with per-second material conservation and capacity checks. Separate extraction phase then whole-batch same-recipe allocation; stable rotating remainder priority among equal due demands, material and output bounds, per-commit goal revalidation, no consumption on blocked output. Pure allocator fairness tested; multiple workshops remain inaccessible at current HQ1, general multi-recipe proportional allocation NOT complete. Inventory/build panels mutually exclusive to avoid overlap; native smoke exercises actual button signals. New CI pending.

See [M02 consolidated review](docs/M02_QC.md) for explicit outstanding obligations.

Next: verify pass 11 native CI and integrated conservation/replay, correct regressions, then start M03.01 battlefield path and deterministic wave scheduler; retain M02 open obligations in explicit review. Do not treat scoped foundation as final acceptance.

### M03.01 development pass 1

M02 consolidated QC verified at 3e662d281f5e40e30d58306a708724b50f48efbe, Actions run 46849084227: both native jobs and aggregate successful, 8,273 C# assertions each (+1,716), 24 witness checks, 114 English keys, 194 exported files per platform, zero compiler warnings/errors, native startup/export, PHP parity/replay, SQLite18 and MariaDB18. Scoped M02 foundation accepted; unresolved obligations in docs/M02_QC.md retained.

**Owner revision I-06 (2026-12-02; tower tier balancing pending):** Upgrade-tier eligibility must not use one universal HQ-level-to-tier mapping across all towers. Newer/later-unlocked tower types must not inherit the same available upgrade-tier range as earlier towers merely because HQ level is high. Keep each tower's permanent base unlock and branch-tier recipes independently defined; tower-specific progression requirements and potentially branch-specific requirements are to be discussed and balanced with the owner before finalizing tower crafting/upgrade content. Existing I-02–I-05 deterministic crafting, sequential prerequisites, reusable unlocks and run-local 5–2–0 specialization remain in force. Do not infer a finalized curve, universal tier offset, exact HQ threshold, additional gate or price. This clarification concerns towers; ordinary settlement/HQ attribute ten-level tier bands N-05/H-04 are unchanged unless separately revised. M03.01 battlefield/scheduler may proceed without deciding tower unlock requirements. M03.02 must not hard-code a universal tier mapping or finalize the thresholds before the planned balancing discussion.

M03.01 pass 1: immutable integer-mm starter route and validated authored level-one tier-one plan (10 ordinary encounters + mandatory final boss accompanied by ordinary enemies). Pure fixed 10Hz expedition run reducer with scheduled ordered spawns, integer path movement, manual preparation, automatic subsequent wave transitions, wave enemy-count preview, pause and 1/2/4x clock, proportional remaining-health breach damage (provisional ceiling), zero-health and final-boss-breach failure, completion only after all scheduled/active enemies resolved. Explicit damage reducer seam used by test fixtures; no user-facing damage action, tower targeting, rewards, XP, save, or expedition entitlement. This is actual core gameplay scheduling, not a playable screen yet. Starter path, stats, compositions and tick rate provisional. Tests cover gaps, speed, pause, breach, final failure, completed encounters and manual/auto. Native smoke verifies starter plan is accessible from the packaged core. No new tower balancing decisions implemented; new CI pending.

Next: verify new M03.01 CI; add separate original 2.5D battlefield view with route and enemy movement, wave preview and manual/auto/speed controls in a clearly isolated development preview; integrate legitimate expedition entry and tower placement at appropriate gates. Discuss tower tier balancing before finalizing M03.02 content. Preserve M02 carryovers, active/suspended policy and earned-only rewards.

### M03.01 development pass 2

M03.01 pass 1 verified at 4c6418d32057604fc34f28e0e4d4d19f4f837acf, Actions run 46850618961: both native jobs and aggregate success; 8,321 assertions per platform, 24 entry witness checks, 114 keys, 194 export files each, zero compiler warnings/errors, PHP parity/replay, SQLite18 and MariaDB18.

M03.01 pass 2 adds isolated Godot 2.5D battlefield preview, authored route segments, enemy instance meshes and health bars synchronized to actual core movement, HQ health/wave top HUD, upcoming enemy quantities, manual/auto, pause/resume and 1/2/4x buttons, fit/pan/zoom, return to settlement. Settlement interaction and HUD hidden during preview while industrial time continues independently; no real expedition entitlement, reward, tower deployment, player progression, or suspended-run save. Preview is explicitly disposable; no coins fabricated. Native smoke exercises actual screen switch, spawning, pause, speed, position, settlement fingerprint isolation and return. Source localization scan expanded across game C# scripts. Provisional meshes/camera; no visual/Deck verification or persisted auto preference yet. No tower tier balancing finalized.

Next: verify pass 2 native CI; fix regressions, inspect battlefield interaction and timing. Discuss tower-specific tier progression before finalizing M03.02 thresholds. Structural tower placement and upgrade eligibility work can remain threshold-independent pending owner balancing; no fabricated rewards or unlocks.

### M03.02 structural pass 1

M03.01 pass 2 verified at 91848282f16d75a9c9d45de10f93d9e41e5557bb, Actions run 46854813995: both native jobs and aggregate success, 8,321 assertions per platform, 136 English keys, 24 entry witness checks, 194 export files each, zero compiler warnings/errors, native battlefield transition and movement smoke, PHP/SQLite/MariaDB checks.

M03.02 structural pass 1: provisional preview-only starter projectile tower, immutable captured loadout, free integer-coordinate square footprint, optional metre snapping, path/entry/HQ/boundary/overlap checks, nonmutating preview and atomic confirmed placement, run-local starting allowance 120 and cost 30, floor 50% actual-investment sale, no direct relocation, no artificial quantity cap, placement/sale during preparation/active/paused and terminal rejection. Render primitive tower, hover validity indicator, bottom construction controls, physical selection and sale, live coins. No attacks, kill income, permanent recipe unlocks or actual entitlement. All costs, geometry and refund rates provisional. Owner tier balancing still open; no universal HQ mapping introduced. New native CI pending.

Next verify CI and discuss tower-specific tier thresholds before finalizing permanent tower progression; continue threshold-independent specialization validation and/or targeting foundation as appropriate. No finalized permanent crafting content or rewards until relevant gates.

### M03.02 structural pass 2

M03.02 structural pass 1 verified at 4ce00e90fe9ef52cb0c752d0ee0f2660fb148572, Actions run 46858836154: both native jobs and aggregate success, 8,350 assertions/platform, 149 keys, 24 witness checks, 194 export files/platform, zero compiler warnings/errors, native placement/refund smoke and Linux PHP/SQL checks.

M03.02 structural pass 2 core: defensive copy of per-tower independent permanent eligibility snapshot; missing eligibility locks upgrades. Approved three sequential branches and 5-2-0 deployment constraints, no universal HQ mapping. Atomic run-local upgrade purchases, paused purchases, investment-inclusive refunds, terminal rejection. Exhaustive 216 vectors and valid transitions plus transaction regression tests. Preview-only price 5×tier; no real permanent recipes, HQ thresholds or combat effects. Core CI pending; UI integration next.

Pass 4 UI follow-up: explicit preview-only 5/5/5 eligibility fixture; selecting a tower switches bottom bar to independent branch upgrades, contextual progress/sell and temporary colored tier markers. Invalid next tiers disabled with reasons; exact upgraded investment refund. Native smoke checks selected upgrade transaction and sale. No attack effects, permanent crafting or actual tier unlocks. New CI pending; owner balancing remains open.

### M03.03 pass 1

M03.02 structural pass 2 verified at fb6fb10c9c422ba00d6e9bf7ef241067b2ddd4f9, Actions run 46860249869: both native jobs and aggregate success, 8,793 assertions/platform, 159 keys, 24 witness checks, 194 export files/platform, zero warnings/errors, native upgrade smoke and PHP/SQLite/MariaDB checks.

M03.03 first combat core: deterministic ground physical attacks after movement/breach in stable tower ID order; eligible range, First/Last/Strongest/Weakest/Closest, stable enemy ID ties, cooldown, actual damage/kill/coin attribution, ordinary scout 2 and guard 4 coins, final boss zero, no breach coins or unattributed test-damage coin credit. Preview A damage +2/tier, B attack interval -1 tick/tier, C range +400mm/tier; base damage4, interval8 ticks, radius3600mm. All values provisional. No LOS obstacles, armor/shields/regeneration, aerial, status effects, wave bonus or permanent rewards yet. No permanent tower thresholds decided. New CI pending.

Pass 5 UI follow-up: selected tower displays actual damage, attack interval/range, credited kills/damage/coins, five targeting modes and range ring; provisional damage/speed/range branch names. Bounded 24-node shot tracer pool shows actual attack events, visual-only. Native smoke tests real damage and visible shot. Added actual tower-driven 11-encounter tiny fixture proving final boss kills grant zero coins. New native CI pending; manual graphics and final balance unverified.

### M03.03 pass 2

Pass 5 at e64fdb2752a9458a2da135b317c42b8d173b4e5f, run 46861728757: both platforms failed the actual-kills assertion. Base tower fired but fast scouts escaped range before sufficient hits. Corrected test to explicitly buy two damage tiers and use First targeting after the original paused/base-shot assertions; no weakening of kill/coin checks or base stat change. CI rerun required; previous pass NOT accepted.

M03.03 pass 2 core: provisional flat physical armor (minimum one damage), non-recharging shield absorption and overflow, per-enemy active-tick health regeneration capped at max, health-only breach damage, actual shield+HP damage attribution and no kill coins until defeated. Starter guard armor1/shield6; final guardian armor2/shield20/regen1 HP per second; scout unchanged. Existing raw ApplyDamage is test-only health reducer, not player-facing or attributed income. New helper and integrated defense fixtures; existing attack fixture corrected. All numerical values/mitigation order provisional. No aerial, LOS or other damage/status mechanics. Native CI pending.

Pass 6 UI follow-up: independent blue shield bar on shielded enemies, visible depletion and armor band; real native guard attack fixture checks shield absorption and disappearing bar after shield exhaustion. No new permanent rewards, no final balance. Test-only plan configuration before scene entry, no player-facing damage or arbitrary plan controls. New native CI pending.

### M03.03 pass 3

Pass 6 verified at 5f4f5b64fbe16ff1cf140b8b5560b26d62a825da, Actions 46862288736: both native jobs and aggregate successful, 8,845 assertions/platform, 166 keys, 194 export files/platform, zero compiler warnings/errors, native attack/defense smoke, SQLite18 and MariaDB18.

M03.03 pass 3 core: authored solid obstacle footprint validation and placement collision; height-aware segment/box direct-fire LOS with closed edge contact; indirect bypass capability seam; three approved movement categories, ordinary flight follows path and advanced flight directly approaches HQ at configured speed. Ground-only and dual-purpose catalog eligibility; First/Last use actual remaining distance. Explicit dual-purpose preview test catalog not granted in starter run; aerial threats only exercised in fixtures until suitable loadout/progression content exists. Starter adds one provisional off-path solid obstacle. Geometry and attack fixtures; no final artwork, real permanent thresholds, mutual tower occlusion or complete terrain catalog. New CI pending.

Pass 7 UI follow-up: render authored obstacle meshes, ground-path sampled coverage markers (green clear/red obstructed) during valid placement and selected tower inspection, cached per location/range; flight positions and shot elevation follow core. Coverage samples are illustrative ground coverage, not a continuous visibility polygon or full aerial coverage. Correct fixture obstacle placement to remain outside route's protected width. Native smoke checks obstacle rendering and selected coverage. No live aerial waves or final tower unlock changes. Native CI pending.

### M03.03 pass 4

Pass 7 at eb781fc9235d8e58f79e97cb04abdc6302bf5f94, Actions 46863496175: both platforms failed test line1253 because tower footprint overlapped obstacle by 50mm, then test indexed empty tower list. Corrected fixture geometry, explicitly assert placement success; no relaxation of collision/LOS. Prior pass not accepted. New CI pending.

Pass 8 / M03.03 core: bounded strongest-only burn, poison, slow per kind; equal-strength refresh retains source/cadence, weaker ignored, distinct types coexist. Provisional durations 30 active ticks, damage pulses every10 ticks at 2 damage each, shield first, bypass physical armor; slow 30% capped50%, minimum movement1. Pulse before movement after regeneration, deterministic burn then poison, source damage/kill/coin attribution, no double reward; sold sources retain effects/run income but no live instance stats. Explicit test-only status tower catalog, not granted to starter loadout. No final status balancing or permanent thresholds. New regression fixtures and corrected obstacle test; CI pending.

Pass 8 visual follow-up: lazy status markers per enemy (orange burn, green poison, blue slow), hide on expiry, dispose with enemy; native test-only burn tower fixture verifies marker appears after real attack and expires after selling source. Starter preview remains unchanged in available tower types. No final visuals or player-facing status tower unlocks. New CI pending.


## M03.03 consolidated QC — development pass 9

Main at 1f1eca31 contains pass 8 core and visual changes. The latest registered native CI at time of review remains failed run 46863496175 (eb781fc9); no push workflow returned for 1f1eca31. Corrected obstacle fixture verified by source inspection only. Pass 9 adds live pulse-only kills, post-sale shield/armor pulse and single-credit reward checks, simultaneous burn/poison priority and overkill checks, full 11-encounter replay across coarse/fractional frames and 4x speed with state and run-coin conservation at each checkpoint, and terminal command rejection. Reject authored expedition plans whose maximum cumulative kill rewards plus initial allowance exceed Int32 capacity, before any play. This is a technical invariant, not a balance change. Visual shot tails are deliberately excluded from replay comparisons. Native build/test results and manual graphics still pending; M03.03 not yet accepted, M03.04 remains gated. Tower-specific permanent tier thresholds and actual reward settlement unchanged.


## Owner-approved SteamOS-first development policy — 2026-12-02

- Prefer the registered runner labels `[self-hosted, Linux, X64]` for all compatible game and asset development, compilation, exports and automated tests. SteamOS is Arch-based; use Bash, Python 3, user-local tools and rootless Podman, not Ubuntu apt, sudo, or read-only system partition modifications.
- Native Windows compilation/export/executable smoke stays on a Windows GitHub-hosted runner unless a compatible Windows runner becomes available. Linux hosted fallback is exceptional: only confirmed offline/unavailable or incompatible self-hosted execution. Use the native workflow manual `hosted_linux` input or temporary repository variable `TOWER_HOSTED_LINUX=true`; reset the variable after recovery. The ordinary token cannot query repository runner administration, and queued jobs do not automatically fail over. Do not treat an actual game test failure as a reason to bypass SteamOS.
- Hosted status-only reporting remains isolated from the personal runner's read-only token. It is a small control-plane job, not a Linux development/build job.
- Repository is currently public. Never run pull_request/pull_request_target, arbitrary forks or unreviewed branches on the persistent personal runner. Trusted main and the separately maintained assets/development branch only. Prefer private visibility or an isolated dedicated runner account/machine; do not change repository visibility without owner approval. No secrets, production DBs, signing credentials or elevated host privileges.
- Reuse the existing asset toolchain in `~/Applications/TowerToolchain` and `~/tower-build-cache`. Maintain separate fast-forward-only managed gameplay and asset checkouts; never overwrite personal work or auto-prune unrelated data. Keep gameplay on main and asset work on assets/development until explicitly integrated. See [docs/STEAMOS_RUNNER.md](docs/STEAMOS_RUNNER.md). This is a development-infrastructure revision, not a gameplay decision or modification of A–S decision IDs.


## M03.04 initial HQ combat foundation — development pass 10

Pass 9 game code bad3c697 verified in hosted run 46929205534 (both platforms), and SteamOS run 46934995403 passed all substantive game, PHP/SQLite/MariaDB and native export checks: 9,638 assertions, 24 entry checks, 167 keys, 194 export files per platform. Only the latter run's temporary Podman cleanup failed; isolated storage correction 64a96711 awaits full validation. M03.03 scoped combat foundation accepted; no final tower or status balance, permanent crafting or manual graphics acceptance. M03.04 initial core captures HQ level and seven independent tier values in an immutable run snapshot from the actual settlement at preview entry. No free purchased tiers, no temporary repairs/attacks, no permanent damage. Provisional HQ scaling: 100 HP plus 5 per additional HQ level and 10 per HP tier; regeneration 1 HP/sec plus 1 per additional level and regen tier; 20 active-tick damage-free delay followed by full 10-tick pulses; breach tick resets delay and cannot heal. Preparation/pause freeze; speed scales ticks. Provisional +25% direct damage, attack speed and coin value per corresponding tier, +5% resource yield captured but no issuance, +5 percentage points refund (50% baseline, capped 100%). Integer floor damage/coin/refund, ceil interval, min 1 tick. Compatible future percentage sources sum before scaling; current tower branch modifiers remain base stat changes. Existing status pulse magnitudes remain fixed provisional effects (coin bonus applies to kills). Modified coin capacity checked before play; selected tower stats and refund text use actual snapshot. Existing legacy fixtures retain zero regen; real entry captures actual HQ. New tests include gates, no level-granted other bonuses, active tick healing, second breach reset, pause/preparation, lethal damage and actual boosted coin/refund. Settlement fingerprint includes tiers; no durable persistence, purchase costs, paid progression, HQ Combat tab, actual resource reward application or commander integration yet. Native CI pending. Values explicitly provisional.


## M03.04 development pass 11 — paid HQ progression and management

Pass 10 SteamOS run 46947696493 passed 9,679 assertions and native export, database and cleanup; Windows core passed but native job cancelled. Infrastructure correction fully passed both native jobs and status in 46948054824. Added atomic independent HQ attribute purchases using settlement stock and existing starting-access reserve. Provisional T1 3 wood/2 stone; T2 6 wood/4 stone/2 plank/1 copper; later recipes not authored, not a final tier cap. HQ tier eligibility remains ten-level bands; no level grant, no free upgrades, no changes to tower-tier balancing. Mining/Combat tabs in shared physical/shortcut HQ inspection; seven purchase cards with current tier, cost, benefit, gate and calculated stats; commander-exclusive gem/rare-drop note and unissued resource yield. Actual native smoke exercises selection and paid resource-yield upgrade, then captured run bonus; deterministic core checks atomic rejection, exact cost, independence and snapshot isolation. No durable save, actual XP level-up, final recipes, commander integration or reward issuance. New native CI pending; graphical layout and controller navigation not manually verified.


## M03.04 development pass 12 — native compile correction and consolidated HQ QC

Run 46949818076 on eb990db8: both platforms passed 9,702 core assertions and 185 localization keys; SteamOS provisioning, cached database tests, SQLite and cleanup passed. Both native builds failed CS0165 in Main.cs because HQ purchase lambdas registered before RefreshStock's captured controls were definitely assigned. Moved both callback registrations after complete control initialization; require visible active HQ tab and no relocation. Native smoke now covers wrong-tab, repeated locked-tier and hidden-panel purchase rejection with unchanged settlement fingerprint. Added all-seven actual paid attribute purchase tests, refund cap/no coin mint, minimum attack interval and fragmented-vs-coarse HQ regeneration replay. No new gameplay balancing decisions or reward issuance. Full native CI on corrected source is required before scoped M03.04 acceptance; durable persistence, actual player XP and final recipes remain deferred. M03.05 not started.


## M03.05 development pass 13 — boss sets and reward preview

M03.04 scoped acceptance: run 46954310869 on d4645926 passed 9,734 assertions per platform, both native smoke/exports (194 files), SteamOS DB checks and cleanup, aggregate status. M03.05 generalizes standard plan validation to ten ordinary waves per set plus intermediate mini-boss/final encounter; boss must have accompanying ordinary enemies; one final boss, no final boss kill coins, mini-boss breach survives if HQ remains alive. Starter stays one set. Adds explicitly opt-in, isolated preview reward totals for actual settlement preview entry: ordinary wave completion 20 abstract resources/5 XP, mini-boss kill stages 20 resources/1 key/1 gem until encounter completion; final attributed kill plus full victory grants one integrated 40 resource/20 XP/1 key/3 gem preview bonus. Resource modifier applied only to resource quantities, integer floor; values and scope provisional. No persistent inventory/currency/XP issuance, receipt, actual rare chest roll, wave coin bonus or endless mode. Test-only direct damage does not grant attributed boss loot. Withdraw clears unfinished rewards, preserves bank, terminal commands rejected; preview return button first withdraws into summary, then returns to settlement. Top active boss health bar, dynamic wave count and reward status text. Tests cover two-set authoring, actual tower mini/final kills, breach, withdrawal, reward preservation and final payout once. New CI and manual visual validation pending; do not treat preview rewards as permanent entitlements.


## M03.05 development pass 14 — wave coin bonuses, receipts and damage feedback

Pass 13 verified run 46956324156 on aadf57d3: both native platforms passed 9,763 assertions, smoke/export, SteamOS DB/cleanup and aggregate status. Add authored non-final encounter completion coin bonus (starter preview 5 per wave, explicitly provisional, no final encounter coin bonus); reward-enabled preview only, no new bonus in legacy isolated fixtures. Include bonuses in plan and captured modified coin capacity; record ordered immutable in-memory per-encounter preview receipts and cumulative wave coins, no durable or authoritative payout. Final pending victory reward visible at risk, cleared by terminal state. Direct test damage disabled entirely in reward-enabled runs. Added bounded damage feedback tail for actual direct and status damage and pooled 32 floating numbers (0.55s visual lifetime, no simulation effect); native smoke tests actual damage text visibility and final boss bar. Extra regression cases for receipt conservation, no early or duplicate bank, withdrawal/pause, authored overflow and test seam isolation. No permanent grant, rare roll, endless mode or final reward balance; new native CI and visual/controller review pending.


## M03.05 development pass 15 — regression repair and milestone QC

Run 46957457086 on f83809b2 failed both core-check compilations (CS1061) because the new damage feedback fixture called SellTower rather than TrySellTower. SteamOS setup and cleanup succeeded; native game validation was not reached. Corrected the test call and assert sale success. Added full 22-encounter reward replay (coarse vs fragmented auto and earlier manual bank oracle), ordered receipt equality, no post-terminal ticks, and final-boss defeat followed by withdrawal or lethal accompanying enemy breach, proving pending victory loot is discarded while the previous bank remains intact. Native smoke now uses the actual return button twice (withdrawal summary first, then settlement), checks at-risk zero, disabled wave start, cleared damage numbers, unchanged settlement fingerprint; auto control disabled in terminal state. No additional balance decisions. Full corrected native CI required before scoped M03 acceptance; permanent reward grants, XP, chest discovery, endless, finalized tower unlock balancing, durable saves and manual graphics/controller remain separate. M04 is not yet started.


## M04.01 development pass 1 — owned starter expedition and two-way progression

M03 scoped acceptance: 46958150289 on 94b5db30 passed 9,817 core assertions per platform, native smoke/export (194 files), SteamOS cleanup and aggregate. New in-memory owned L1T1 expedition only; live completed wave receipts consumed once by the owning settlement, victory aggregate once, unfinished rewards never credited. No arbitrary external receipt or amount input. Abstract preview resource maps to expedition-only gold, no passive generation; XP/keys/gems earned only, provisional level every 10 XP. Gold is uncapped and zero at start. Actual starter base access, no pre-granted 5/5/5; one provisional deterministic starter damage T1 research recipe (2 wood,1 stone,10 gold) provides first two-way dependency, later tower-specific gates and full catalog pending. Research consumes permanent stock, actual combat upgrades still cost battle coins. Settlement management locked until owned terminal run returned; industrial ticking remains available. Gold inventory and earned currency HUD, real research purchase and connected entry integrated; native smoke tests actual wave grant, return, research, reentry captured eligibility. In-memory only; no save/Steam/cloud, no authoritative online grants, no rare chest roll or higher expedition selection yet. Numerical choices are temporary development values, not final balancing. New native CI pending.


## M04.01 development pass 2 — capacity regression, earned research XP and connected HUD QC

Run 46959104504 on 69091f1c failed both core checks at Program.cs:905 (Nullable.Value on uncapped expedition gold); setup and cleanup passed. Correct storage invariant to distinguish capped industrial materials from uncapped expedition materials; add explicit gold category, uncapped, warehouse isolation and ordinary production checks. Research awards one provisional 5 XP once, atomic with paid materials and unlock; duplicate action cannot earn XP; live HUD refreshed. Native smoke tests background industry while combat paused, real gold settlement, research XP and level, and HQ health bar. Connected reward ledger uses explicit gold rather than abstract resources and removes stale research-placeholder/preview upgrade text. Added batch receipt synchronization/idempotency across automatic waves and return, background industry while paused. Same balance assumptions otherwise unchanged; no new tower tier gate decisions, no persistent or server-side settlement yet. Corrected full native CI pending.


## M04.01 development pass 3 — expedition access and independent starter branches

Pass 2 SteamOS run 46959983240 on 8f2499b4 passed 9,884 assertions, native smoke/export and cleanup; Windows was still in progress at initial inspection. Add L1T2 authored 20 ordinary waves, one intermediate mini-boss and one final boss; L1T1 stays replayable. HQ threshold prototype 1, T2 requires T1 victory, tiers 3–5 visibly content-pending, no duplicate player-level check. Highest completed tier tracked only by owned successful completion; failed/withdrawn runs never advance it. Restrict standard plans to approved five sets. Settlement selector shows locked reason, entry reducer independently rejects invalid launch. Starter damage/speed/range T1 recipes separately purchasable (provisional 2/1/10, 1/2/10, 3/1/10 wood/stone/gold, each 5 XP), no uniform HQ tier grants; higher branch recipes and new tower-specific unlock balancing not decided. Native smoke checks locked T2 entry bypass; core covers gate, schedule, branch payments, duplicate research and cross-path. End-to-end owned T1 victory playtest and T2 content balancing remain pending; no durable save yet. New native CI pending.


## M04.01 development pass 4 — authored campaign acceptance witness

Run 46960626157 on 5f339cef verified both native platforms: 9,910 core assertions, smoke/export (194 files), SteamOS DB and cleanup, aggregate success. Added deterministic end-to-end campaign witness using actual owned L1T1/L1T2 authored plans, legitimate passive extraction, initial completed waves, paid branch research, paid HQ upgrades, ordinary placement and combat (no test damage or fabricated receipts). Asserts full victory, exact bank plus victory settlement, mini-boss and victory currencies, next-tier access, retained progress after replay withdrawal and duplicate receipt prevention. Ready/replay selector distinguishes previously completed tiers and displays current/required HQ; victory advancement also requires nonempty actual completion reward. No new balance values or external grant mechanisms. Full CI pending; do not mark M04.01 verified until witness passes. M04.02 next, with save/recovery and commander scope still open.


## M04.02 development pass 1 — fixed starter commander

M04.01 scoped acceptance: 46961628382 on 7272bb4f passed 10,047 assertions on each platform, full actual L1T1/L1T2 victories with earned resources, exact currencies and tier progression, native smoke/exports (194 files), SteamOS DB/cleanup and aggregate. Start M04.02 with one identical bound starter entitlement per civilization, zero mod slots, no collectible manipulation interfaces. Available/mining/expedition roles exclusive; mining assignment blocks expedition entry until released (only commander currently exists). Initial preparation allows one free distinct commander placement, no resale, ordinary loadout bypass or duplicate deployment. Prototype mining bonus one extra extraction work second every five assigned seconds, no manufacturing acceleration, passive XP or combat-time mining bonus; combat unit +2 base damage, no commander upgrade recipes yet. Both effects are provisional, not 50% multipliers. Commanders center assignment/release controls, expedition free commander button and distinct placeholder color; underlying guards and native smoke, real combat and mining regression cases. Durable save, offline elapsed-time reducer, suspension/recovery, multi-civilization, collectible economy, starter upgrade path decisions and full visual review remain pending. New CI pending.


## M04.02 development pass 2 — localization repair and exact offline industry reducer

Run 46962944335 on 0c18b4f0 failed both bootstrap localization audits before compilation: four commander keys were passed through dynamic conditional Tr arguments not recognized by the explicit-key validator. Rewrite to static literal calls, improve checker to identify missing/unused keys without weakening equality. Introduce ordinary offline production reducer using the same per-second industrial path as active play; fast-forward only when all extraction is storage-blocked and workshops are non-ready, retaining exact extraction phase and commander fractional work. No duration cap, no combat advancement, XP, currency or collectible rewards. Return informational elapsed, simulated/idle seconds, actual net industrial stock changes, workshop statuses and full storage. UTC high-water clock credits whole elapsed seconds once per in-memory anchor, preserves fraction and refuses backward time; persistence must atomically save both anchor and state later. Regression compares online/offline exact fingerprints with and without mining commander, billion-second capacity saturation, repeated/rollback clock observations and frozen owned expedition. No live startup catch-up yet, no save file or recovery UI; avoid claiming crash-safe once-only accrual until persistence exists. Native CI pending.


## M04.02 development pass 3 — durable settlement save foundation

Pass 2 run 46966690443 on d78f709a passed both native builds and 10,135 core assertions each; commander and offline reducer verified. Add local versioned settlement snapshot (terrain clearings, building state/order/phase/IDs, recomputed capacity, inventory quantities including legitimate overcapacity, earned progression, HQ, research, starter commander assignment/phase). Restore rejects invalid placement, duplicate IDs/deposits, unsupported content versions and inconsistent progression; recompute authored capacity and preserve starting-access guard. Save store embeds UTC offline high-water anchor and monotonically increasing revision in checksummed payload, uses exclusive local file lock, flushed same-directory temporary replacement, one previous validated backup, stale revision/clock rollback/conflicting revision rejection, corrupt-primary fallback and fail-closed double corruption. Checksums detect corruption only, not authentication; no directory fsync or Steam Cloud sync guarantee. Explicitly reject saves with owned active or terminal-but-unreturned expedition until combined checkpoint serialization exists. Regression includes exact state roundtrip, earned campaign restore, offline timestamp idempotency, stale/rollback refusal, backup fallback and both-corrupt refusal. Not connected to live UI/startup yet; no production save migration or real cross-device conflict resolution. Native CI pending.


## M04.02 development pass 4 — combined expedition checkpoints

Pass 3 run 46975217230 on d1e699be passed both native platforms (10,159 core assertions, smoke/export 194 files, SteamOS cleanup). Schema 2 adds owned authored expedition checkpoint, exact active/terminal phase, tick fraction, spawn and instance cursors, HQ health/regeneration, towers/upgrades/cooldowns/statistics, enemies, speed/auto, coins, pending and banked rewards and settlement cursors. Capture settles completed receipts first; one atomic save contains both currencies and receipt cursor. Restore validates authored plan, geometry, captured HQ/research, commander uniqueness, receipt sums and reward phase, retains management lock; no visual-only transient effects. Current authored loadout has no status-effect towers, so reject nondefault status effects until supported content expands. Old schema 1 is explicitly unsupported (no live save integration existed). Tests exercise active mid-wave roundtrip, exact deterministic continuation, offline mining with frozen battle, duplicate commander and reward prevention, terminal withdrawal and return. Automatic checkpoints, safe exit, restored scene rendering and actual startup loading remain outstanding. Local checksums are not authoritative; no Steam Cloud integration. New native CI pending.


## M04.02 development pass 5 — runtime save integration

Pass 4 run 46977156241 failed both core test compilations on duplicate local variable battle (CS0136); rename scoped fixture. Wire schema-2 single civilization file in Godot user data, startup load + offline catch-up and commit before playing; fail closed on load/write refusal. Periodic 15-second saves, entry/return and completed-receipt/terminal saves, window close and expedition Save & exit (not withdrawal); active restored run starts paused. Rebuild saved buildings with tier markers, towers with tier markers and enemy visuals from core state. Show basic elapsed/net/full-storage summary and backup recovery notice. Smoke remains disposable and skips personal save store; full two-process native startup/quit test, manual UI, notification history, summary preferences, precise checkpoint boundary under huge host delta, multi-civilization and cloud synchronization still pending. Live time anchoring uses UTC high-water minus pending industrial frame time; further clock/suspend testing needed. Native CI pending.


## M04.02 development pass 6 — native restart and recovery QC

Run 46978859936 on d012ebd passed both platforms (10,210 core assertions, native smoke/export 194 files, SteamOS cleanup). Correct runtime time-anchor handling: advance saved UTC anchor by each actual industrial second, retain initial fractional remainder from the same observed startup timestamp, do not derive save time from wall clock minus frame backlog. Add exported-game headless QA with unique separate test file and deterministic elapsed-time observation; seed starts real settlement and expedition, banks a wave, saves mid-wave via real Save & exit, resume asserts eight hours of offline stock, paused exact checkpoint and restored visuals, no duplicate reward/commander, completes next wave and returns; recovery deliberately corrupts only the unique QA primary and verifies valid backup progress. CI invokes three separate exported processes on SteamOS and Windows; no ordinary civilization writes. QA guards headless and safe unique filename; hosted fallback uses same Linux test. Test logs in runner temp. New native QA pending. Limitations: this is controlled corruption/restart rather than real process-kill or power-loss test; offline forward wall-clock tampering remains indistinguishable from ordinary elapsed time; runtime suspend and multi-civilization/cloud work still pending.


## M04.02 development pass 7 — exact wave checkpoints and forced termination QA

Run 46980858034 on 355e902 passed both platforms (10,210 core assertions, native three-process seed/resume/corruption recovery, exports 194 files, SteamOS cleanup). Add optional core host-boundary callback invoked immediately after every completed encounter or terminal tick, before next automatic tick, synchronizing rewards and saving actual boundary state. A failed boundary write pauses nonterminal battle. Keep ordinary frame reward/withdraw handler as fallback. Add regression for coarse host crossing multiple auto-wave checkpoints and write failure pause. Native crash QA separate unique disposable file: exported process auto-completes first wave, saves exact next wave tick zero, advances unsaved ticks, pauses scene and emits readiness; Python kills actual process externally, launches fresh process with deterministic eight-hour elapsed timestamp, asserts restored tick zero and banked XP/gold once, resumes and returns. No personal saves touched. CI on self-hosted SteamOS and Windows. Native forced termination and boundary regression pending. No real power interruption, SteamOS suspend, cloud or multi-civilization acceptance yet. M04.03 remains gated on latest QC.


## M04.02 development pass 8 — forced termination handshake correction

Run 46982274102 on 9403cff7 passed 10,223 core assertions and all three normal persistence launches on both platforms, but failed the new forced termination handshake: neither runner observed the Godot log marker while the paused process remained alive. Log buffering is a likely cause, not proven by the old diagnostics. Replace polling buffered log with explicit flushed CreateNew readiness file, exact disposable QA ID/basename and absolute path from runner environment; kill only the launched fixture process after a matching signal, preserve useful console and engine log tails on failure, clean readiness file. No gameplay changes or personal save modifications. M04.02 remains open until native forced termination passes. Begin preparation of M04.03 owner acceptance checklist without advancing the milestone gate.


## M04.03 development pass 1 — usability and camera controls

M04.02 native acceptance run 46985082316 on a130d7e6 succeeded both platforms: 10,223 assertions, three-process persistence, actual externally forced termination and recovery, export 194 files, SteamOS cleanup. Close scoped single-civilization prototype recovery; carry full cloud/multiple civilizations, OS suspend, power-loss durability and summary preferences as outstanding. Enter M04.03. Add shared camera-only gamepad right-stick analog pan with radial deadzone and shoulder zoom, no trigger/face-button remapping or pointer emulation; both settlement/expedition retain keyboard/mouse. Add contextual expedition Help, pause active combat when opened, explain rewards/safe exit and current provisional commander, update settlement Help. Hide unavailable branch upgrade controls when fixed commander selected but preserve back/deselect, use captured HQ/type for placement range. No content/economic changes or new tower unlock thresholds. Actual controller and screen layout require owner playtest; gamepad world interaction still depends on pointer/Steam Input. Native CI pending.


## M04.03 development pass 2 — second owned tower

Run 46988156996 on c02da9be passed both native platforms (10,223 assertions, restart/forced-kill recovery, exports 194 files, SteamOS cleanup). Introduce provisional heavy ballista base recipe (4 wood, 2 stone, 1 plank, 20 earned gold; once-only 5 XP), independent of HQ/other tower upgrade tiers. Base 60 battle coins, 8 damage, 0.8-second interval, 4.8m ground-only direct range; starter unchanged. Persist permanent unlock, capture owned loadout, validate checkpoint against restored entitlement, expose research and contextual build/inspect UI, distinct temporary mesh. No ballista upgrade recipes or tier thresholds yet. Save schema 3 accepts schema 2 with missing entitlement default false; preserve existing filename, legacy migration verification still needed. New regression covers locked placement, actual earned recipe, no repeated purchase, independent tiers, real damage and checkpoint. No enemy plan changes; current tower stats/costs provisional, actual balance and owner playtest pending. CI pending.


## M04.03 development pass 3 — crowd-control tower

Run 46988771156 on 868bd8f passed both native platforms (10,246 assertions, restart/forced-kill recovery, exports 194 files, SteamOS cleanup). Add provisional slowing tower base recipe (2 wood, 3 stone, 1 plank, 20 earned gold; once-only 5 XP). Base 45 battle coins, 2 damage, 0.8-second interval, 3.6m ground range; 30% slow for 3 seconds using existing strongest-only reducer. Independent permanent unlock, schema 4 accepts schema 2 and 3, save validates owned slowing effects and allows sold-source attribution with valid monotonic ID; no unsupported burn/poison grants. Research/build/inspection UI and distinct placeholder; split placement controls onto second row. Added owned combat, sold-source checkpoint, deterministic movement and expiry regressions. Upgrade tiers remain intentionally pending. Enemy plans unchanged to preserve active saves; air specialization/content versioning and actual owner playtest outstanding. Native CI pending.


## M04.03 development pass 4 — air specialization and versioned encounters

Run 46991946224 on 3fdcfdf passed both platforms (10,264 assertions, native persistence and forced termination, 194 export files, SteamOS cleanup). Add provisional anti-air-only base tower (3 wood, 3 stone, 20 earned gold, one-time 5 XP; 50 battle coins, 6 damage, 0.8s interval, 4.8m range). Introduce winged scouts along path and swift fliers direct flight in L1T2 ordinary waves 11–20; early T1 and first ten T2 waves unchanged. New T2 content version v6-air, retain exact old T2 v5 schedule for existing checkpoints; save schema 5 accepts 2/3/4 and restores version-specific plan. UI research, construction, model and air-only route coverage with LOS, distinguish flying visuals and names. Tests extend real T2 campaign with paid air defense, targeting, legacy plan selection and checkpoint. Values and names provisional; no forced anti-air research gate, final tower-tier thresholds still pending. Old schema fixture migration and mixed-wave checkpoint QC remain outstanding; CI pending.


Owner visual progression revision (2026-12-03): prioritize one base model per building/tower identity and above-entity tier stars for initial higher-tier presentation. Defer tier-specific meshes and branch variants; retain distinct HQ-era art as later scope. Implement state-derived indicators when the relevant tier presentation is defined; do not invent tier gates or change the existing 5–2–0 branch rules. See GAME_PLAN.md visual progression revision.


M04.03 electricity scope checkpoint (2026-12-03): native offline optimization and visual compile correction verified (47249846527, 11,205 assertions). Consolidated paid mixed generation conservation, management lifecycle and durable split-offline tests pending native verification. Starter electricity is provisional, not the full M05.03 acceptance: final balancing, cross-class allocation, further generators, sustained active performance and owner physical review remain open. Next review M04.03 acceptance and recorded interaction-blocking UI issues before claiming M04 complete or entering formal M05.


P7 visual stabilization checkpoint: main 3ad51168c1f2dd22e3c5e4b49616aef0823f20ed passed native workflow 47254582422 on both platforms; 23 foundation audits, 18 recessed. P7.13 technical review documented in docs/P7_CONSOLIDATED_VISUAL_REVIEW.md. Physical visual acceptance remains open. P8 major artistic redesign and P9 game-like UI/inventory redesign are deferred, separate owner-directed phases; no change to M04/M05 gameplay acceptance or balance.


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


## M05.01 pass 2 — durable territory ledger and earned gem spending
Pass 1 run 47272906510 passed both native platforms, 11,907 SteamOS core assertions and native crash recovery. Schema 15 persists versioned ownership and deterministic seed; legacy schemas 2–14 migrate to home-only territory and reject non-null future territory state. Validate unique bounded connected ownership, home, level and special-victory prerequisites; fingerprint includes checkpoint. Local settlement purchase API debits actual gems once, requires offline warning acknowledgement (no trusted online path), obeys expedition lock, issues no XP/keys/gold/chests. New tests copy the legitimately earned T1/T2 campaign, purchase ordinary/special plots, reload, reject duplicate/malformed ownership and migrate schema14. No player-facing purchase UI or construction access yet: region ownership, cleared terrain and extraction integration next after green. Existing terrain, economy and outstanding TODO/P8/P9 unchanged. Schema 15 is a forward migration; older executable versions cannot read it, retain backups. Native validation pending.


## M05.01 pass 3 — owned land utilization
Run 47273761772 passed both native platforms, 11,930 SteamOS core assertions and forced termination recovery. Connect durable territory ledger to region tile ownership, per-crossed-plot footprint guards, owned deposit lookup, clearing and restore before placement checks. Keep original preview layout, central deposits, rates and schema 15 shape. Initial extractor limit grows one per acquired deposit (provisional); individual deposit limit unchanged. Expand save bounds to actual owned land and record clearing on all owned plots. Native settlement draws owned plot ground/grid at startup, including restored territory; dynamic visual refresh and purchase controls remain next. Earned-campaign fixture exercises real paid extraction construction and clearing on acquired land, resource availability, durable identity, other locked plots and existing currency/save checks. No richness multiplier, rewards or final balancing. Prior schema15 build cannot restore expanded construction; use current launcher and backups. Native CI pending. Outstanding improvements and P8/P9 preserved.


## M05.01 pass 4 — territory inspection and purchase UI
Run 47275901438 passed both native platforms, 11,947 core assertions on SteamOS, native crash recovery. Add contextual selection of neighboring plots with visible resource/biome, gem price, level and special victory requirements; locked status and hidden richness before purchase. Confirmation explicitly explains local/offline restricted discovery and retained unused opportunity; capture target, clear pending on cancel and revalidate selection/management/eligibility at confirmation. Real purchase updates HUD, owned ground/grid and placement immediately, invokes existing save path. Restored plots use the same idempotent ground/grid refresh. UI smoke covers locked initial and diagonal special plots, no hidden richness, disabled/forged confirmation, stale target rejection and deselection. Core earned purchase/reload was verified in prior pass; successful native click-through and physical viewport still require follow-up. No balance changes, no XP/collectible issuance, richness remains metadata until next reducer. Save failure uses existing visible error/autosave retry; no claim of new transactional rollback. Native verification pending. All deferred improvements retained.


## M05.01 pass 5 — native earned purchase end-to-end QC
Run 47276974656 passed both native platforms, 11,947 core assertions, TOWER_TERRITORY_UI_GUARDS_OK and crash recovery. Add native success witness at end of disposable smoke: replay known authored T1 campaign from new settlement, using paid upgrades, real combat, legitimate 3 gems; no artificial grants. Rebind existing selection and inventory handlers to an isolated fresh rendered world after earlier smoke checks; exercise actual purchase button and confirmation/cancel signals, stale selection rejection, one gem debit, owned terrain/grid, visible richness, refreshed currency HUD, duplicate confirmation and idempotent visual refresh. No personal saves, no gameplay or schema changes. Tests use signal dispatch, not real device/controller interaction. Physical viewport and complete native persistence across purchase still separate; existing core durable purchase tests remain green. Native verification pending. Next richness production reducer and exact online/offline parity after green; preserve P8/P9 and all outstanding plans.


## M05.01 pass 6 — deterministic deposit richness output
Run 47278849970 passed both native platforms, 11,947 assertions on SteamOS and TOWER_TERRITORY_PURCHASE_OK across native smoke launches. Activate previously provisional 100–150% owned preview deposit richness in actual extraction: integer hundredths of a material per admitted production cycle; carry between cycles, freeze carry when storage is full, discard blocked whole output, retain carry on same-deposit relocation and clear on different deposit. Starting six deposits stay exactly 100%, no depletion, no restricted rewards. Schema 16 / industry v20 persist and fingerprint the bounded carry, migrate earlier schemas with no retroactive accrual and reject nonzero future carry in old schema. Fixture uses actual paid southeast iron extractor at 126%, 4 cycles yield 5 units + 4 hundredths, save/reload and offline parity, full capacity and migration tests. UI distinguishes base output and deposit productivity. Provisional richness, capacity and move behavior not final balance; no final art/UI changes. Native validation pending. Next biome/event foundation and consolidated QC. Preserve all outstanding TODOs.


## M05.01 pass 7 — continuous provisional biome ground
Run 47362483845 passed SteamOS self-hosted and Windows, 11,965 core assertions on SteamOS, native earned territory purchase and forced termination recovery. Existing resource-emphasis labels now drive deterministic public ground blending: grassland, woodland and rocky uplands, normalized integer weights sampled in world coordinates across eight-tile border bands. One small vertex-colored surface per plot (2-tile mesh subdivisions), preserve owned/unowned tint and existing grid, only rebuild the changed plot on purchase, no per-tile scene nodes. Tests cover all 2,401 world vertex samples, known centers/border, ownership-invariant blend and native nine-surface creation/one purchase rebuild/idempotence. No changed deposits, collision/clearing, geometry topology, terrain save data, richness, progression gates or schema. Colors/transition width are provisional P8-compatible presentation choices, not final art. Existing nine plots retain their stable resource distribution; broader biomes, specialized new terrain generation and further progression gates remain open. Native validation and actual visual review pending. Next beneficial settlement event foundation after green. All outstanding TODOs and redesign plans preserved.


## M05.01 pass 8 — biome regression compile repair
Run 47363768591 on b2f88208 failed deterministic core compilation on both self-hosted SteamOS and Windows (Program.cs line 564, CS0315: TerritoryBiome enum does not satisfy Equal<T>'s IEquatable<T> constraint). Compare integer enum values as existing core checks do. Keep the assertion, 2,401 blend samples, surface creation and purchase refresh tests intact. No terrain, save, production, balance or art changes. Native validation pending; hold beneficial event implementation until biome regression/native smoke pass. No runner maintenance needed. All outstanding TODOs and P8/P9 retained.


## M05.01 pass 9 — beneficial-only settlement event clock
Run 47366874139 on 475a388d passed both native platforms, 16,774 SteamOS core assertions, earned territory purchase and crash recovery. D-11 foundation: pure deterministic industrial-time schedule, first favorable extraction window after 3,600 simulated seconds, 120-second duration, one extra extraction work second per five active seconds (24 opportunities per window). Stable event ordinal, automatic start/end, no claim, cost, threat, negative effect, restricted currency or collectible; ordinary production/stock constraints still mandatory. Explicitly provisional frequency, duration and effect, not final balance. O(1) interval accounting with checked elapsed advancement, exact per-second/split/batched parity and long-boundary tests. This pass is intentionally isolated from live settlement, save schema and UI; no actual production bonuses awarded yet. Next integrate persistent event clock with active/offline extraction and idle skip, then contextual HUD and native tests. Current nine-plot biome presentation is verified technically, physical visual review and expanded biome generation remain open. Preserve every outstanding improvement and P8/P9 redesign. Native validation pending.


## M05.01 pass 10 — integrate beneficial event work and persistence
Run 47370122273 passed both native platforms, 38,393 SteamOS core assertions and crash recovery. Connect the deterministic event clock to live extraction (one extra extraction work second on every fifth active event second, before manufacturing, additive with starter commander). Actual stock caps, richness carry, extraction phase and no XP/keys/gems remain enforced by the ordinary reducer. Offline idle skip uses closed-form event opportunities to advance extraction phases with no new stock/carry when fully blocked, preserving exact active/offline parity across expiry. Schema 17 / industry v21 persist nonnegative elapsed event time, old schemas migrate to zero without retroactive events, reject explicit future clock and invalid/missing current clock. Default fingerprint includes version/clock; diagnostic legacy-only comparison omits clock while asserting migrated clock zero and retaining all other state. New real paid lumber witness verifies active yield, cap/expiry, restart, commander/skip parity, historical migration, large idle overflow guards. Frequency/bonus/duration remain provisional. No player-facing event HUD yet; next after native green. Native validation pending; older builds cannot read schema17. All outstanding TODOs retained.


## M05.01 pass 12 — compact beneficial event HUD
Run 47380700525 on f0e40137 succeeded on self-hosted SteamOS and Windows: 38,429 core assertions, regular smoke, seed/resume/backup recovery, forced-termination recovery and cleanup. The earlier native finalizer crash did not reproduce; crash containment and tracing remain, root cause unproven. Add passive green event status in existing settlement HUD only while active, extraction percentage and mm:ss remaining, refreshed on every industrial second (even when no inventory credit), initial restored state and expedition return. Hidden with settlement HUD during battle and cleared at expiry. No claim, upcoming countdown, popup, reward or save change. Native disposable fixture exercises pre-boundary, start, second-by-second countdown, read-only refresh, hidden parent, last second and expiry; no real-time waits or personal saves. Event timing/balance provisional, physical layout review and broader P9 redesign remain open. Native verification pending. Next consolidated M05.01 QC. Preserve all outstanding TODOs.


## M05.01 pass 13 — consolidated earned territory/event quality control
Run 47383693921 on c0fa8c40 passed both platforms, 38,429 SteamOS core assertions, four TOWER_SETTLEMENT_EVENT_UI_OK native launches, crash recovery and cleanup; second consecutive green following containment. Add independent real earned campaign QC combining ordinary and victory-gated special purchases, deterministic 126% iron richness and automatic favorable extraction (24 work seconds in 20 elapsed), exact material and fractional carry, event checkpoint/reload, same-deposit relocation retains carry, different central deposit relocation resets carry and restores 100% rate, split offline parity through expiry and caps, and no XP/keys/gold/gem issuance. Final checkpoint exact. No new balance, save or production rules. Native verification pending. If green, record scoped M05.01 prototype acceptance and enter M05.02 raw/refined/component progression audit, retaining wider world generation, P8/P9, physical visual/controller review, trusted discovery and all other TODOs. Finalizer root cause remains unproven; keep diagnostics, no additional runner maintenance.


## M05.01 pass 14 — QC fixture correction and core abort containment
Run 47384776667 failed at the same assertion on Windows (exit 1) and SteamOS (exit 134/SIGABRT), before the native Godot phase: combined twenty-second iron yield expected seven, actual six. Starting iron capacity is six; ordinary extraction correctly capped output. Fix independent earned campaign fixture by purchasing a raw warehouse with normal materials before the event, assert capacity 18 and adequate headroom, retain exact 7 units plus 56 hundredths and subsequent full-storage assertion. No production rule or balancing change. Linux core checks now inherit zero soft/hard core limits and disabled .NET minidump generation, just like native QA, with a logged core limit. Preserve failing exit codes and all assertions; no retries, no deletion of host dump files, no test suppression. Runner completed cleanup and uploaded logs; owner's separately reported host service crash is unverified by CI logs. Earlier native finalizer crash not conclusively resolved. Native validation pending. Hold M05.02 until green. All outstanding TODOs retained.


## M05.02 pass 1 — scoped M05.01 closure and industrial dependency audit
Run 47385264661 on 0f661f57 passed both native platforms, 38,460 SteamOS core assertions, TOWER_M05_TERRITORY_EVENT_QC_OK, core dump limit 0, forced-termination recovery and clean runner cleanup. Scoped M05.01 prototype acceptance: territory, placement, purchase warning, stable richness, blended existing biomes, beneficial events, durable offline parity and native HUD. No broader world generation, physical visual/controller approval, final costs or trusted discovery issuance inferred. Enter M05.02 under existing owner approval. Current 17 facilities, six extraction types, eight recipes, 14 non-expedition materials and existing two purchased nodes are provisional. Add read-only compiled dependency tree for all ordinary materials: explicit producer, per-batch quantities, work, power, HQ minimum, raw leaves, cycle detection, unknown/zero/nonindustrial source rejection. One producer per material is current catalog assumption, not permanent design. Tests validate full catalog and gear/fuel chains and construction ingredient sources; no new recipe, economy, save or UI changes. This is a recipe graph audit, not proof of construction/power/storage reachability; next validate whole-chain buildability then expose contextual dependency inspection and purchased node effects. G-10 efficiency research and final G-11 unlock progression remain open. Native validation pending, retain runner diagnostics and all outstanding TODOs.

## M05.02 pass 13 / M05.03 preparatory work — generator fuel-efficiency ownership
Run 47449081453 on 12ab57ab passed both native jobs and aggregate, SteamOS 47,436 assertions, TOWER_M05_LIVE_MATERIAL_RESEARCH_OK, TOWER_MATERIAL_RESEARCH_UI_OK across native smoke, ordinary native exits 0, forced recovery and cleanup. Eleventh consecutive green SteamOS native run since lifetime mitigation; original crash root cause remains unconfirmed. Scoped M05.02 review: G-10 manufacturing speed, material and electricity research, individual paid nodes, persistence, UI and offline equivalence validated at prototype scale. G-11 dependency graph and legal fresh HQ1 reachability validated for all current 17 facilities and eight recipes, but every current recipe/facility is still available at HQ1; staged unlock pacing and final catalog/costs remain open, not a full G-11 closure. Continue bounded M05.03 preparatory implementation rather than claim final M05.02 signoff or skip M05.03 into monitoring. G-06 missing independent fuel-efficiency branch: add paid fuel generator research T1/T2 with provisional +10%/+20% usable output per future fuel unit (not identical percentage fuel-cost reductions), existing node costs and HQ/management gates. Existing absolute prepaid fuel credit unchanged when yield increases, update checkpoint rate identity atomically; capacity/renewable priority unchanged. Persist instance ownership, validate supported generator and tier, include refund/display level/star semantics, schema20/rules v24 migrate prior schemas with zero fuel nodes and reject old-schema nonzero claims. Core API only; UI purchase control and dedicated malformed save fixtures next. Add legal purchase witness with nonzero paid fuel credit, no cross-instance inheritance, exact debit, lock, save/load, online/offline and renewable priority. No graphics settings or final balancing changes. Native validation pending. G-11 progression balancing, broader M05.03 QC, physical visual/controller review and M05.04 monitoring remain open.

## Pass 21 — optional transport topology foundation and milestone review
Run 47467684969 on 235aff41 passed both native jobs and aggregate; SteamOS 48,067 assertions, TOWER_INDUSTRIAL_MONITOR_UI_OK across native smoke, normal native exits 0, forced recovery and cleanup. Eighteen successful executed native runtime runs since crash mitigation with an intervening compile-only failure; original root cause remains unconfirmed. Scoped G-04–09 shared power, renewable-first fuel dispatch, generator research, no battery mechanic, deterministic batch allocation and parity verified at prototype scale. G-12 snapshot dashboard, gross/net reports, estimates and advice verified at prototype scale. No claim of full milestone closure: G-11/N-09 staged unlocks remain pending, and full balancing/physical interface review remain open. Begin D-09/N-11 optional roads with pure read-only topology preview: one-cell proposed roads, legal suitable owned land, no collision with existing buildings, deduplicated cells, orthogonal connection to any edge of existing HQ footprint, deterministic flood fill and eligible extraction/manufacturing neighbor flags. Invalid layouts fail closed; disconnected roads and unconnected production remain permitted. Legal fixture covers branched and disconnected routes, disconnection, duplicate/reversed order, invalid terrain/ownership/occupancy, diagonal exclusion and fingerprint nonmutation. No live construction, occupancy reservation, save schema, actual production bonus, vehicles, costs or graphics changes yet. HQ-root connectivity and eligibility are provisional implementation choices, not finalized balance. Native validation pending. Next paid road placement/removal persistence and integration with placement, followed by contextual presentation and capped nonstacking bonuses; no mandatory delivery routing.
