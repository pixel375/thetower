# The Tower — Master implementation TODO

Status: DEVELOPMENT AUTHORIZED — M01 COMPLETE (foundation scope); M02.01 scoped foundation complete; M02.02 scoped foundation complete; M02.03 scoped foundation complete; M02.04 scoped foundation complete; M02.05 scoped native acceptance; M02.06 native HUD verified; M02 scoped foundation ACCEPTED; M03.01 scoped battlefield foundation verified; M03.02 structural specialization verified; permanent crafting open; M03.03 IN PROGRESS.
Canonical requirements: [GAME_PLAN.md](GAME_PLAN.md). Sequence and pass acceptance: [DEVELOPMENT_ROADMAP.md](DEVELOPMENT_ROADMAP.md). Findings and decisions: [BLUEPRINT_REVIEW.md](BLUEPRINT_REVIEW.md). Baseline commit 689e08e00e0e4d0bf493684e2185741d297df818. All 204 unique decisions mapped exactly once to a primary task/pass; cross-cutting regression remains mandatory. Every unchecked item is pending, not an assertion that it is feasible or implemented.

## Current status and session handoff

- [x] A–S design interview recorded (204 specifications/log entries; Q-07 conditional).
- [x] Consolidated documentation audit and reconciliation register prepared.
- [x] Primary requirement coverage mapped to roadmap passes.
- [ ] Owner review of remaining findings.
- [x] Repository visibility decision (REV-01): retain public for now to conserve Actions allowance.
- [x] Explicit owner authorization to start development obtained.
- [x] Practical Q-07 criterion confirmed (REV-04/A); production reward provenance/authority and hosting remain open.
- [x] Resolve active/suspended civilization policy (REV-06/B); local guard verified at pass 16, integration later.
- Current pass: M03.02 — placement verified, specialization core CI pending; balancing discussion open.
- Prior native builds and 6,133 assertions per platform verified, including expanded recovery/conflict fixtures. Pass 8 native CI passed (6,152 assertions each), including C#/PHP replay parity. Pass 9 mock transactions passed on both platforms (6,181 assertions each). Pass 11 PHP/MariaDB fixture passed. Pass 14 both native builds verified; pass 15 both native jobs and witness verified; pass 16 CI passed; M02.01 terrain preview started. No real backend or Steam integration.

## Decision/risk queue

All findings remain tracked until evidenced/resolved; precedence items can be normalized without changing decisions. See review for details and gates. Do not consider an unresolved finding closed just because its pass is checked.

- [x] REV-01 — Owner accepted public visibility for now; revisit before sensitive or production-ready material. Owner decision (post-review): retain public repository visibility for now to conserve GitHub Actions compute allowance; prefer the owner’s SteamOS self-hosted runner for compatible work; use standard free hosted runners only for unavailable/incompatible work (including native Windows); avoid paid/larger runners and unnecessary artifact retention. Revisit visibility before sensitive or production-ready material is committed. Public development source and history are accessible to others; this is not permission for public marketing, publication of builds, open-source licensing, or disclosure of credentials, signing keys, production secrets or private user data. Keep secrets outside the repository and workflow logs. No spending authorized. GitHub billing reference: https://docs.github.com/en/billing/concepts/product-billing/github-actions.
- [ ] REV-02 — Authoritative start-state provenance (architecture/production gate)
- [ ] REV-03 — Shared-hosting/C# verifier parity and capacity (feasibility gate)
- [x] REV-04 — Owner criterion confirmed; technical release acceptance remains open at M09/M13.
- [ ] REV-05 — Single authority and cross-service transactions
- [x] REV-06 — Owner policy confirmed; lifecycle/save integration verification remains open.
- [ ] REV-07 — HQ/expedition access precedence
- [ ] REV-08 — Deterministic tower and gem sink precedence
- [ ] REV-09 — Building levels and HQ-only recipes precedence
- [ ] REV-10 — Wave/boss/endless settlement precedence
- [ ] REV-11 — Base vs branch tiers and demo cap
- [ ] REV-12 — HQ Mining/Combat tab placement
- [ ] REV-13 — General capability ownership/location
- [ ] REV-14 — Relocation/refund/clearing precedence
- [ ] REV-15 — Online discovery and offline first-victory rules
- [ ] REV-16 — Economy/recycling/contract exploits
- [ ] REV-17 — Deterministic industrial allocation and clock
- [ ] REV-18 — Storage overflow/recipe dependencies
- [ ] REV-19 — Starter/fusion/commander sale details
- [ ] REV-20 — Chest reward and probability contracts
- [ ] REV-21 — Deterministic combat ordering and targeting
- [ ] REV-22 — Save/cloud/ownership reconciliation
- [ ] REV-23 — Demo eligibility/import/deletion
- [ ] REV-24 — Platform, licensing and name clearance
- [ ] REV-25 — Scale and numeric overflow
- [ ] REV-26 — Historical wording and status cleanup
- [ ] REV-27 — Operational security/privacy/support
- [ ] REV-28 — Cross-cutting scope and gates

## Implementation ledger

Status convention: unchecked = NOT STARTED unless explicitly marked BLOCKED or IN PROGRESS. Mark complete only when pass acceptance and relevant verification are evidenced. For a revised ID, implement its controlling later decision, not an obsolete rule. Link commits and test evidence after each pass; flag user-dependent checks separately.

### M01 — Technical foundation

#### M01.01 — Repository, toolchain and repeatable native builds

Dependencies: Authorization. Acceptance: Pin Godot .NET and SDK; document repository structure, dependency/asset licenses, SteamOS pull/build/run, Linux/Windows export and CI cost limits; test clean builds and report failures.

- [ ] Q-01 — Game engine and primary technology. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Q-02 — Target platforms and development priorities. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Q-12 — Simplified development and controlled commercial releases. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] S-02 — Dependency-based milestones and incremental quality control. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- [x] Create Godot .NET bootstrap project, build presets, scripts, third-party register and CI workflow; verify repository readback.
- [x] Verify actual Linux and Windows editor build, startup smoke, export and exported startup smoke; see pass 15 evidence.
- Evidence: Bootstrap source and workflow committed at 2054006748e12bbf30aa53b2b3bd826d9bc1a986; all 11 new files read back. Godot 4.7.2 .NET editor + Godot.NET.Sdk 4.7.2 selected; .NET 10 SDK feature-band roll-forward allows serviced SDK patches, not a bit-for-bit reproducible toolchain. GL Compatibility renderer is a provisional startup choice, not the final Q-03 visual decision. No actual native builds verified yet: current execution environment lacks Godot and dotnet; GitHub combined status returned no statuses, and the available workflow-run lookup is PR-only. CI is configured, not proven successful. Review Actions run/logs and fix any failures before closing M01.01; no change to security/provenance or suspended-run requirements.
- [x] Harden solution/project references, localization smoke, update scripts and CI core-test gate; static readback checks.
- Evidence follow-up: Follow-up source pass at 5ff393bc2b578a24cc9d9a4a75844a73dd5585ab: explicit Godot solution and independent Tower.Core project/reference; provisional SplitMix64 seeded RNG and unbiased bounded draw; integer elapsed-time tick-budget utility (0/1/2/4x, exact fractional carry, explicit overflow); no final tick rate or authoritative command protocol selected. Dependency-free .NET regression console added to Linux/Windows CI; bootstrap smoke now constructs actual UI, checks four English translation keys and invokes referenced core RNG; update helpers tolerate untracked generated Godot sidecars while refusing tracked edits, with fast-forward-only pull. All 14 changed/new source paths read back on main; independent JavaScript BigInt reference calculation matched 3 RNG golden vectors and 30-tick fragmented-time fixture, translation key sets and project references matched. These are static/reference checks, not C# execution. No dotnet/Godot in current container; outbound git unavailable; connected GitHub combined status empty and PR-only run lookup cannot confirm push-triggered Actions. Public web run lookup inaccessible. Native build, C# test, exported startup and actual SteamOS hardware evidence remain pending. M01.01 remains IN PROGRESS; M01.02 reversible preparation only, not accepted. Q-07 conditional security acceptance, authoritative content packaging/command ordering and REV-06 save policy remain unresolved; no gameplay or trusted issuance implemented. Smoke argument is internal and must be removed or excluded before commercial builds.
- [x] Native bootstrap acceptance: 2026-12-02 verification: tower/native-validation success at 2c8f4498421985cc91bd41bebcdbd2013475db76, Actions run 46819203614. Both native matrix jobs and aggregate report completed successfully. Job logs (Linux 143248522225, Windows 143248521838) report TOWER_CORE_CHECKS_OK (6080 assertions) on each platform, zero warnings/errors on Debug builds, editor smoke and native export/startup checks passed. M01.01 bootstrap/toolchain acceptance COMPLETE at this tested baseline; actual Steam Deck hardware, performance and release-specific checks remain later gates. The previous superseded run's error status is not counted as a pass. M01.02 existing prototype core fixtures are now compiled and verified at the same baseline; final gameplay content, command rules, packaging acceptance and Q-07 practical integrity gates remain open.
- Primary decision tasks below/above remain open for their full cross-cutting release obligations; this is completion of the bounded M01.01 pass, not all of Q-01/Q-02/Q-12/S-02.

#### M01.02 — Independent deterministic core and content contracts

Dependencies: M01.01. Acceptance: Define versioned IDs, schemas, ordered commands, RNG streams, fixed numeric conventions, packaged-release content boundary and localization keys; repeat fixtures across platforms; no loose gameplay overrides or shipping developer tools.

- [ ] Q-04 — Hybrid deterministic simulation architecture. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Q-07 — Data-driven content and protected release builds (CONDITIONALLY APPROVED; apply controlling current rule). Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Q-11 — Localization-ready English-first architecture. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.
- [x] Reversible preliminary core utilities and regression fixtures committed; independent reference calculations checked, C# execution pending. No affected Q-07 decisions finalized.
- [x] Complete M01.01 bootstrap acceptance at tested source baseline.
- [ ] Finalize M01.02 content schema, versioned gameplay commands, integrity boundary and localization architecture after remaining gates.
- [x] Add preliminary embedded content manifest, strict structural parser, stable ID validation, ordered command cursor, cross-platform text normalization and regression fixtures; verify source and independent reference checks.
- [ ] Run actual C# fixtures and native content smoke; complete semantic catalog validation, command reducer/atomic state transitions, RNG stream assignments, canonical state hashes and final release-content acceptance after prerequisite gates.
- Evidence follow-up: 2026-12-02 source pass at 676bac83bc72687ad90b1d2427345baba6e5f6f2: provisional StableId grammar, strict versioned resource/recipe JSON parser, empty bootstrap manifest embedded in Tower.Core, ordinal read-only catalogs, LF-normalized SHA-256 source fingerprint, ordered command cursor (completed-tick boundary plus monotonic sequence; rejects duplicate/gapped/late/future commands), regression fixtures, bootstrap content load smoke and CI content/line-ending triggers. Added docs/CORE_CONTRACTS.md. All 10 affected source/documentation paths read back. Seven independent source/reference checks passed (manifest shape, sample recipe references, embedding name, bootstrap hook, newline normalization, command-order reference trace, CI paths). C# fixtures and native exports NOT executed in this environment: dotnet and Godot unavailable, DNS for GitHub API failed, connected combined status empty and PR-filtered run lookup provides no push-run evidence. No gameplay reducer, permanent save schema, actual resource/tower balance, production content integrity proof or trusted rewards implemented. Q-07 and REV-02–06 remain unresolved. M01.01 acceptance still pending; M01.02 remains reversible preparation.
- [x] Add provisional named RNG streams, immutable in-memory transition wrapper and canonical diagnostic hash encoding; verify independent reference fixtures and add CI commit-status reporting bridge.
- [ ] Verify CI bridge and actual C# golden fixtures; define full gameplay state/reducers, per-system RNG assignments and final content/command contracts only after relevant gates.
- Evidence follow-up: 2026-12-02 source follow-up at 2c8f4498421985cc91bd41bebcdbd2013475db76: immutable named local RNG stream banks with domain-separated SHA-256/LE64 seed derivation, canonical little-endian length-prefixed diagnostic hashing, and generic immutable-frame transitions validating command order before a pure reducer and advancing ticks only on successful transition. Added regression fixtures for stream isolation, rejected/failed commands and tick RNG rollback, ordinal map ordering, version-sensitive replay fingerprints and independent golden vectors. Python reference computation independently confirmed seed 1591e17af19d2263, binary digest dc9fa0fe27033c59b6c94d6c3de5ff125a3b3b0ce9ad338d9c06fe3ca4b4d0a3, replay counter 88 and frame digest 7241ec2359f533b49b38b56bf7fb62f5e829532db6a631703a47a96d7024b33b. Source readback and static checks passed; these are not executed C# tests. Container still lacks .NET/Godot and GitHub DNS; previous workflow status empty. Added standard Ubuntu CI reporting job with narrowly scoped statuses:write to write tower/native-validation success/failure/error on exact tested commit after Linux/Windows matrix; no artifact publication. Reporting mechanism itself is unverified; status can be absent if canceled, not triggered or permission fails. All versions/encoding/stream IDs and immutable-frame interface are provisional, not final save/wire schemas or gameplay reducer. Generic T must be immutable and reducers side-effect free; no automatic rollback for mutable objects/external side effects. No production authority/collectible issuance, no new gameplay mechanics, no spending. M01.01 native build acceptance remains open; M01.02 reversible preparation only.
- [x] Verify prior core transition/hash fixtures on Linux and Windows at tested baseline; see M01.01 evidence.

#### M01.03 — Persistence, authority interfaces and save model

Dependencies: M01.02. Acceptance: Define civilization identity, revision ancestry, atomic local snapshots, transactions, checkpoint and cloud boundaries, ownership references, tombstones and clock policy; crash/retry fixtures and explicit multi-civilization suspension decision REV-06.

- [ ] Q-05 — Layered save architecture and synchronization. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.
- [x] Implement provisional single-scope snapshot envelope/store and regression fixtures; no finalized save schema.
- [ ] Verify new C# persistence fixtures and native exports, address failures, implement controlled repair and resolve remaining authority/save gates before final schema.
- Evidence follow-up: M01.03 reversible preparation at source commit 0ddf16345c4e8df775a8e29c4177b594e0e3ceae: LocalSnapshot and LocalSnapshotStore provide a provisional opaque local payload envelope with scope UUID, version, monotonic revision, parent fingerprint, SHA-256 corruption check, length bound, immutable copies, optimistic expected-current fingerprint, cooperative file lock, same-directory staged flush and replace, one prior backup and explicit recovery-candidate read. Refuse stale writes, wrong scope, unsupported format and writes over recovery state; do not silently restore or create over corrupted state. Added disposable-directory regression fixtures for three revisions, rotation, stale writes, malformed/truncated data, missing/corrupt primary, incompatible version and abandoned stage files. Readback confirmed source and test files exist; new compiled fixtures/exports not yet verified. Prototype 16 MiB limit, binary format, one backup and storage implementation are reversible technical choices, not finalized game save policy. No actual game saves, durable repair UI, cloud synchronization, offline time accounting, tombstones, verified ownership or multi-civilization session policy implemented; REV-06 and Q-07 remain open. Power-loss/filesystem durability and authoritative transaction semantics require later testing. See docs/PERSISTENCE_CONTRACTS.md.
- [x] Verify initial snapshot fixtures/native builds on both platforms. Previous persistence source commit 0ddf16345c4e8df775a8e29c4177b594e0e3ceae verified by successful native-validation status and Actions run 46820880886. Both Linux and Windows matrix jobs, regression console (6,108 assertions per platform), editor startup/native export/startup steps and aggregate report succeeded; build logs showed zero warnings/errors. This is evidence for that revision only.
- [x] Add guarded repair and conservative revision comparison with regression fixtures; static readback checks passed.
- [x] Verify repair/conflict fixtures in native CI. 2026-12-02: source 9df4ac4fee56551f5a7c5649970ef1cdf9d0c8e3 passed native validation, Actions run 46821974046. Inspected both platform jobs/logs: 6,133 assertions per platform including guarded repair and revision comparison, zero build warnings/errors, native export/startup and aggregate reporting succeeded. Evidence applies to that tested revision only.
- [ ] Implement caller reconciliation and remaining persistence/authority gates.
- Follow-up evidence: Follow-up source commit 9df4ac4fee56551f5a7c5649970ef1cdf9d0c8e3 adds guarded RepairFromBackup, shared staged install and SnapshotRelations comparison. Repair checks expected backup fingerprint under the cooperative lease, refuses healthy/incompatible/wrong-scope primary, restores exact backup revision rather than creating new progression, retains valid backup and quarantines damaged primary separately. Direct ancestry requires both adjacent revision and exact parent fingerprint; identical revisions, same-revision forks, different scopes and unproven ancestry are distinguished. No automatic cloud winner selection. Added disposable-directory regression fixtures for healthy-primary rejection, wrong fingerprint, corrupt/missing-primary repair, evidence preservation, repeated repair refusal, resumed commits and forks, incompatible format and scope. Five source consistency checks passed; latest C# tests and native exports still require CI. Repair requires caller-side ordinary payload validation and independent authority reconciliation; it is not exposed in game UI, does not prevent deliberately induced offline rollback, and does not certify legitimate progression. Quarantine retention, full ancestry history, actual power-loss durability, save schema, clock accounting, cloud conflict UI, deletion tombstones and REV-06/Q-07 remain open. No gameplay, external deployment, collectible issuance or spending.

#### M01.04 — Trusted reward feasibility spike (no production deployment)

Dependencies: M01.02–03. Acceptance: Assess independently validated start-state provenance and eligible sessions, PHP/MariaDB verifier parity or permitted portable runtime, request budget, concurrency and provider limits; document measured or untested evidence, options and go/no-go. REV-02/03/04/05. No paid infrastructure.

- [ ] Q-06 — Steam-assisted shared-hosting-first trusted service. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.
- [x] Preliminary PHP/C# primitive parity investigation, local PHP benchmark and documented feasibility/security direction.
- [ ] Verify extended native CI and PHP parity; implement bounded synthetic replay with trusted initial anchor, then representative workload and transaction benchmarks; resolve owner-dependent policies and hosting constraints before acceptance.
- Preparation evidence: M01.04 preliminary feasibility experiment: source ee9be01ef5eae97bf24a3b460fadbc7efcbb0b11 adds development-only PHP CLI primitive parity script and matching C# 10,000-draw digest fixture plus Linux CI step. Exact PHP blob f6408cc306934921120eb4ae8687cb2c96bbc276 matches local executed file. PHP 8.4.24 CLI lint and three runs passed three existing SplitMix64 outputs, named-stream seed, canonical binary digest and independent Python 10,000 raw-draw SHA-256 reference; 35.653–36.846 ms, PHP allocator peak 2 MiB. Not a full replay/hosting benchmark; no bounded-draw parity, actual gameplay rules, database, network, concurrency or hosting limits tested. Extended C# and CI result pending. docs/TRUSTED_VERIFICATION_SPIKE.md records official reference review, proposed bounded PHP verifier and trusted-start provenance, alternatives, single authority and transaction constraints, offline proof limitations and future test matrix. GO internal investigation only; NO-GO real restricted issuance/production, no scope or spending approved. Q-07 and REV-02–06 remain open; M01.02 and M01.03 still require acceptance, M01.04 reversible preparation only.

#### M01.05 — Regression harness, diagnostics and milestone QC

Dependencies: M01.01–04. Acceptance: Unit/integration/headless simulation harness, deterministic fixtures, consent-based sanitized JSON diagnostics, test isolation, benchmark instrumentation and automated validation; demonstrate reproducible tests.

- [ ] Q-10 — Comprehensive testing, balancing and diagnostics. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

- [x] M01 consolidated QC and acceptance (foundation scope; see pass 16 evidence): Owner authorizes implementation; clean checkout builds on supported Linux/Windows; tests run; schemas and service boundaries documented; security/hosting spike results recorded (not assumed solved).

### M02 — Playable settlement

#### M02.01 — Settlement terrain, grid and starting region

Dependencies: M01. Acceptance: Initial authored region, stable plot/deposit identities, protected deposits, no depletion, fixed HQ, valid owned-tile placement, basic clearing only, fixed-angle 2.5D camera; compare original assets/readability with reference.

- [ ] D-01 — Settlement visual perspective. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] D-02 — Settlement map and expansion structure. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] D-05 — Natural resource depletion. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] D-06 — Settlement building placement. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] D-07 — Settlement headquarters. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] D-10 — Terrain modification and land preparation (REVISED BY N-10; apply controlling current rule). Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Q-03 — Rendering architecture and visual reference. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M02.02 — Starting civilization and material registry

Dependencies: M02.01. Acceptance: HQ + Tower Research Center + Commanders Center preplaced; starter stock and capacity rules; raw vs crafted warehouses, uncapped expedition materials; validate starting progression graph and over-capacity retention.

- [ ] E-01 — Resource categories and economy complexity. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] E-10 — Resource storage capacity. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] E-12 — Starting inventory and economy. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] F-10 — Warehouse buildings and upgrades. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M02.03 — Extraction, building construction and limits

Dependencies: M02.02. Acceptance: Instant purchase, extraction deposit/player cap vs non-extraction HQ cap; automatic collection, relocation retains upgrades, safe demolition; linear purchased-node production and additive bonuses/richness; validate conservation and refund behavior.

- [ ] F-01 — Resource extraction buildings. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] F-02 — Extraction building limits. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] F-03 — Construction and upgrade timing. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] F-04 — Extraction building upgrade structure. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] F-06 — Resource collection and production feedback. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] F-07 — Construction and upgrade cost scaling. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] F-08 — Extraction production rate scaling. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] F-09 — Maximum building levels. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] F-11 — General building quantity limits. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] F-12 — Production bonus stacking. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] D-08 — Building relocation and demolition. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M02.04 — Building progression and management centers

Dependencies: M02.03. Acceptance: HQ <= player; ten-level upgrade tier bands; derived level 1 + purchased nodes; independent branches, HQ-only recipe/building availability, no center stat gate; resolve HQ tab presentation and show accurate next costs.

- [ ] N-02 — Location and purpose of technological unlocks. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] N-03 — Individual building upgrade scope. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] N-04 — Building levels and upgrade tiers. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] N-05 — HQ requirements for building upgrade tiers. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] N-06 — Individual building upgrade tree structure. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] N-07 — Displayed building level calculation. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] N-09 — Building and manufacturing recipe availability. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] N-12 — Management center progression. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] H-10 — Headquarters management interface. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M02.05 — Basic manufacturing and input/storage conservation

Dependencies: M02.02–04. Acceptance: One active recipe/facility, continuous first then order/target modes, deterministic partial batches and output reservation; use early proportional allocation interface (G-09) and no required roads/power for primitive content.

- [ ] G-01 — Manufacturing and processing model. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] G-02 — Manufacturing facility specialization. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] G-03 — Simultaneous manufacturing recipes. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M02.06 — Settlement interaction, HUD and construction UX

Dependencies: M02.01–05. Acceptance: World-first corner controls, three center shortcuts, ordinary buildings selected physically, resource pins/inventory detail, contextual upgrades and placement previews; mouse/controller input foundations.

- [ ] O-01 — Main settlement interface and navigation. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] O-02 — Resource display and inventory visibility. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] O-03 — Individual building management interface. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] O-04 — Construction menu and placement workflow. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] O-08 — Inventory interface and material inspection. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

- [ ] M02 consolidated QC and acceptance: Starting region permits first unlocks without deadlock; resource conservation, placement/limits, capacity, upgrade ownership and UI tested.

### M03 — Playable expedition

#### M03.01 — Battlefield, movement paths and wave scheduler

Dependencies: M01. Acceptance: Compact fixed map, predetermined path and waves, 10 ordinary waves + final encounter, manual default/persisted auto, pause/1x/2x/4x, preview, remaining-HP breach damage; deterministic ordered spawn completion.

- [ ] C-01 — Battlefield perspective. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] C-02 — Camera navigation and battlefield size. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] C-03 — Tower placement system. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] C-04 — Enemy paths and route manipulation. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] C-05 — Enemy spawning and wave composition. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] C-06 — Wave initiation and preparation. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] C-07 — Battle speed and pause controls. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] C-11 — Upcoming wave information. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] C-12 — Enemy damage to the base. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] M-04 — Wave counts and mini-boss intervals. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] M-05 — Enemy spawn pacing. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M03.02 — Tower content and permanent crafting interface

Dependencies: M02; M03.01. Acceptance: Base vs branch IDs, deterministic recipes, limited distinct loadout, unlimited affordable fit, 5–2–0, run coins, instant placement/upgrade/sell including paused; no direct relocation, no profitable sell loops.

- [ ] I-01 — Foundational tower system. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] I-02 — Permanent tower acquisition. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] I-03 — Permanent tower tiers and expedition upgrades. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] I-04 — Tower specialization branch structure. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] I-05 — Number of branches, tiers and cross-path limits. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] I-06 — Permanent tower crafting requirements. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] I-07 — Expedition tower loadouts. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] I-08 — Tower deployment quantity limits. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] C-08 — Construction during combat. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] C-09 — Tower selling (REVISED BY N-10; apply controlling current rule). Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] C-10 — Starting battle conditions. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] E-06 — Temporary battle coin generation. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] N-10 — General capability upgrades (APPROVED, custom; follow-up pending; apply controlling current rule). Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M03.03 — Targeting, damage and foundational enemy roles

Dependencies: M03.01–02. Acceptance: First/Last/Strongest/Weakest/Closest, LOS and attack eligibility, defined defenses, status stacking and three movement types; implement basic subset first and extend at M06; deterministic ordering and attribution tests.

- [ ] I-09 — Tower targeting controls. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] I-10 — Tower range and terrain interaction. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] I-11 — Damage types and enemy resistances. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] I-12 — Status effects and effect stacking. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] L-01 — Enemy identity and technological progression. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] L-02 — Enemy archetypes and combat roles. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] L-03 — Enemy difficulty scaling. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] L-04 — Ground, flying and specialized enemy movement. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] L-05 — Enemy shields and regeneration. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M03.04 — HQ base and combat attribute framework

Dependencies: M02; M03.03. Acceptance: Persistent HQ snapshot, passive base, HP/regen active-wave delay, seven permanent attributes, additive applicable boosts, no run-local repairs; zero-health failure and correct damage/regen timing.

- [ ] H-01 — Defensive base identity. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] H-02 — Headquarters permanent expedition attributes. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] H-03 — Permanent stat upgrade costs. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] H-04 — Permanent attribute upgrade limits. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] H-05 — Headquarters level bonuses. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] H-06 — Headquarters health regeneration mechanics. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] H-07 — Headquarters offensive capabilities. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] H-08 — Temporary headquarters upgrades during expeditions. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] H-09 — Combat bonus stacking. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] H-12 — In-combat headquarters information. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M03.05 — Boss encounters, standard reward settlement and HUD

Dependencies: M03.01–04. Acceptance: Mandatory final boss defeat and encounter resolution, mini-boss breach survival, ordinary kill coins only, wave/encounter banking, final payout once, proper unfinished forfeiture, persistent top HUD and contextual bottom/sidebar; mock restricted eligibility only.

- [ ] L-06 — Boss encounter frequency. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] L-07 — Boss combat mechanics and abilities. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] L-08 — Boss breach consequences and victory requirements. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] L-09 — Boss encounter composition. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] L-10 — Enemy health bars and combat information. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] L-11 — Individual enemy defeat rewards. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] B-02 — Expedition structure (APPROVED, refined by B-03; apply controlling current rule). Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] B-03 — Defeat, withdrawal and reward retention. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] O-09 — Expedition HUD and combat interface. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

- [ ] M03 consolidated QC and acceptance: L1T1-style 10 ordinary waves and final boss encounter; placement, targeting, pause/speeds, upgrades, rewards, win/fail/withdraw tests; no double banking.

### M04 — Interconnected first playable prototype

#### M04.01 — Connect the two gameplay systems

Dependencies: M02/M03. Acceptance: Separate screens, no settlement management while active/suspended, production continues, HQ level gates combat; prove both directional resource dependencies, earned-only currencies and non-passive XP; initial sources/sinks with no random tower unlock.

- [ ] A-01 — Primary gameplay focus. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] A-02 — Accessibility and gameplay depth. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] B-01 — Simultaneous gameplay / main world. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] H-11 — Expedition access restrictions. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] E-02 — Resource acquisition and exclusivity. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] E-04 — Gem acquisition. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] E-05 — Gem spending. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] E-07 — Player XP acquisition. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M04.02 — Starter commander, ordinary offline production and recovery

Dependencies: M04.01; M01.03. Acceptance: Fixed identical starter zero mods and role exclusivity, one free deployment and no duplicate entitlement; offline catch-up, wave checkpoints, resume/quit and cloud-ready revisions; simulate crash, overcapacity, clock change, duplicate receipts and safe report.

- [ ] J-01 — Commander role and battlefield presence. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] J-11 — Passive bonus activation and commander assignments. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] P-02 — Starter commander entitlement and transfer eligibility. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] F-05 — Offline resource production. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] B-06 — Expedition saving and resuming. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] O-11 — Save slots and main menu. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] O-12 — Offline production summary. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M04.03 — First playable prototype acceptance

Dependencies: M04.01–02. Acceptance: One playable region and expedition, small distinct tower/enemy roster (provisional), core Help without tutorial, readable pan/zoom/controls; native builds, diagnostic export, balance tests, owner playtest and explicit approval before expanded gameplay.

- [ ] S-01 — First playable prototype: interconnected miniature gameplay loop. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] S-03 — Combined prototype acceptance criteria and playtesting feedback. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] O-05 — Camera navigation and controls. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] O-06 — Onboarding and tutorials. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

- [x] M04 consolidated prototype QC and acceptance: S-01/S-03; owner explicitly approved foundation 2026-12-04. Remaining physical playtest, final balance and redesign tasks remain open.

### M05 — Industrial expansion

#### M05.01 — Land expansion, biomes and settlement events

Dependencies: M04. Acceptance: Adjacent gem/player-level gates, special victory gates, stable seeded plots, hidden richness, beneficial events only; stable opportunity ID and offline warning seam, no actual collectible issuance; guaranteed early resources.

- [ ] D-03 — Land expansion requirements. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] D-04 — Land visibility and exploration. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] D-11 — Settlement safety and environmental threats. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] D-12 — Environmental variety and biomes. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M05.02 — Expanded manufacturing chains and facility upgrades

Dependencies: M04; M05.01. Acceptance: Raw→refined→components with HQ-only availability and purchased node effects, dependency inspection; no unreachable ingredients or duplicate displayed-level bonus.

- [ ] G-10 — Manufacturing upgrade benefits. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] G-11 — Production chain complexity. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M05.03 — Electricity and deterministic proportional allocation

Dependencies: M05.02. Acceptance: Shared grid, proportional shortage, renewable-first fuel dispatch, no battery mechanic initially; one recipe mode, multi-input allocation, output-blocked consumption, active/offline parity and no negative stock.

- [ ] G-04 — Electricity and industrial power. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] G-05 — Electricity shortages and power allocation. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] G-06 — Power generation and fuel consumption. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] G-07 — Power generation demand management. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] G-08 — Electrical energy storage. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] G-09 — Shared resource allocation. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M05.04 — Optional transport, regional benefits and industry statistics

Dependencies: M05.01–03. Acceptance: Optional connections and visual transport, unconnected production works, localized bonuses without mandatory routing, actual supply/demand and bottleneck dashboard, gross/net offline reports.

- [ ] D-09 — Roads and transportation infrastructure. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] N-11 — Construction and transportation infrastructure. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] G-12 — Industrial monitoring and bottleneck management. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

- [ ] M05 consolidated QC and acceptance: Deterministic active/offline equivalence and conservation; proportional multi-input/power allocation; no circular recipe or inaccessible progression; no passive collectibles.

**M05 prototype acceptance review (pass 43, last verified native run 47594852086 / 51ef247):** The following evidence establishes implemented prototype scope, not full specification completion or owner acceptance. Keep the original full-scope checkboxes open.
- M05.01 D-03/D-04/D-11/D-12: bounded nine-plot territory purchase, ordinary and special eligibility, hidden stable richness/opportunity ID, safe beneficial event and offline parity, three blended biome types, real native earned purchase. Prior scoped closure documented in M05 industrial pass 1 (47385264661). Broader procedural environment progression, distinct additional biome/resource concentrations, richer discovery content and final balancing remain open. No trusted collectible issuance.
- M05.02 G-10/G-11: 17 current facilities/eight recipes, paid individual research, dependency tree, staged HQ1–4 and earned gear witness verified in passes 29–33 and later regression runs. Catalog breadth, pacing, balance and old unrestricted prototype-save policy remain open; do not infer migration to staged unlocks for legacy saves.
- M05.03 G-04–G-09: shared grid, constrained production, fuel dispatch and renewable priority, material/power/fuel research, actual flow, save/restart parity and no battery system. Verified by consolidated core/native regression through 47594852086; broader economic tuning and real scene performance remain open.
- M05.04 D-07/D-09/N-11/G-12: optional roads with small efficiency bonus, capped cosmetic carts, two regional specializations with live additive modifiers, paid construction/relocation/removal, persisted ownership, coverage markers and contextual UI, dashboard/advice and gross/net offline report. Native regional UI verified 47594852086. Technologically evolving transport infrastructure/vehicles, mature regional/transport assets, physical readability and controller/performance review remain open. No claim that the basic road network implements all approved future transport progression.
- Consolidated QC: earned mixed production, actual resource bounds, conservation and split-restart parity verified pass 33; regional production and native controls verified pass 38/42. Pass 43 extends actual overlapping regional ownership and checksummed semantic save rejection with a positive control; validation pending.
- Before full acceptance: finish remaining implementation or obtain explicit owner deferral of outstanding full-scope items; physical Steam Deck review and final balance remain separate from automated green checks. Do not silently advance into M06. The earlier native finalizer/runner failure cause remains unconfirmed.


### M06 — Combat expansion

#### M06.01 — Expedition levels, five tiers and map variety

Dependencies: M04. Acceptance: HQ sole ordinary level gate plus tier victories, independent higher-level T1 interpretation, five tiers and fixed maps, meaningful short/long choices; specialized modes deferred.

- [ ] B-04 — Expedition selection and unlocks. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] B-05 — Expedition duration. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] M-01 — Expedition difficulty and tier structure. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] M-02 — Expedition unlock requirements. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] M-03 — Expedition maps and environments. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] M-09 — Specialized expedition modes. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M06.02 — Expanded towers, enemies and encounter content

Dependencies: M03; M06.01. Acceptance: Expand tower specializations, aerial/LOS/defense variety, predefined boss/ordinary spawns and resource-specific level/tier reward curves; validate all I/L/C requirements as well as M-04/05, no new modes or random wave promises.

- [ ] M-06 — Expedition reward scaling. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] M-07 — Combat resource distribution. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M06.03 — Endless and expedition selection/results/records

Dependencies: M06.01–02. Acceptance: Voluntary resource-only continuation, multiplicative bounded difficulty, no bosses or XP/gems/keys/chests; persistent records and victory counted once, preview/selection/results, correct ordinary vs encounter counters.

- [ ] M-08 — Endless continuation scaling. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] M-10 — Expedition selection interface. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] M-11 — Expedition statistics and personal records. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] M-12 — Expedition results and post-battle interface. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

- [ ] M06 consolidated QC and acceptance: All configured tiers follow approved wave/encounter rules; deterministic replay, damage/status/LOS tests; meaningful difficulty/reward niches and performance stress.

### M07 — Commanders and collectibles

#### M07.01 — Commander instance definitions, rarities, paths and assignments

Dependencies: M04; M01.03. Acceptance: Six rarity model, fixed immutable original rolls, rarity ceilings, three unrestricted paths, paid run upgrades and local unlocks, slot/compatibility and role semantics; no unapproved rerolls.

- [ ] J-02 — Commander identities and random generation. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] J-03 — Commander rarity hierarchy. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] J-04 — Commander chest availability and probabilities. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] J-06 — Permanent and temporary commander upgrades; fused mods. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] J-07 — Commander upgrade path ownership. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] J-08 — Commander upgrade branches and cross-path restrictions. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] J-09 — Commander modification slots and compatibility. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] J-10 — Inherent commander attribute modification. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M07.02 — Chests, keys, discovery sources and probability tables

Dependencies: M07.01. Acceptance: One key type, six ordinary chest types available regardless of level, found chest pays once, one mod per mod chest, fixed definitions, source-weighting, final boss/first victory rolls, physical stable treasure and bounds; finalize numerical tables before trusted issuance.

- [ ] E-08 — Commander unlock keys and chests. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] E-09 — Universal key acquisition. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] K-01 — Rare item discovery sources. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] K-02 — Mod chest opening requirements and contents. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] K-03 — Mod chest reward quantities. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] K-04 — Modification tiers and statistical variation. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] K-08 — Expedition discovery eligibility. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] K-09 — Territory treasure discoveries. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] K-10 — Commander reward and discovery bonuses. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] L-12 — Final boss rare collectible rewards. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M07.03 — Commander fusion, recycling and mod management

Dependencies: M07.01–02. Acceptance: Three matching commanders→next rarity; weighted random inheritance, destroyed inputs/new ID/default unlocks, irreversible mods, favorites/confirmation, no mod tier fusion or pity; test compatibility, expected-value loops and exact transactions in mock.

- [ ] J-05 — Commander rarity advancement (APPROVED; REVISED 2026-12-01 alongside K-04; apply controlling current rule). Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] J-12 — Unwanted and duplicate commanders. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] K-05 — Commander fusion inheritance. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] K-06 — Mod and chest inventory management. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] K-11 — Modification application and protection. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] K-12 — Randomness and bad-luck protection. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M07.04 — Account storage, civilization binding and ownership model

Dependencies: M07.01–03; M01.03. Acceptance: Stable ownership generation; regular items transferable internally, chests bound, no duplicate instance, preserve eligible items atomically on deletion, reset unlocks on external sale; mock only; market not implemented.

- [ ] P-01 — Collectible ownership across civilizations. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] P-03 — Commander progression across civilizations. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] P-04 — Unopened chest transferability. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] P-05 — Shared storage and civilization deletion. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] P-06 — Conditional marketplace collectible eligibility. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

- [ ] M07 consolidated QC and acceptance: All six rarity definitions, compatible mods, roles, fusion, chests, ownership/transfers/deletion invariants and probability tests; no test economy leakage.

### M08 — Long-term progression

#### M08.01 — Material exchange, contracts and industrial milestones

Dependencies: M05–M07. Acceptance: Trade rates/rounding/circular exchange tests, generated obtainable contracts consume materials, reroll/XP/gem/key safeguards, no passive chest rolls; restricted rewards use mock trusted criteria only.

- [ ] E-03 — Material trading system. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] E-11 — Industrial contracts and objectives. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] K-07 — Passive and offline rare discoveries. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M08.02 — Research, capabilities and long-term technological pacing

Dependencies: M08.01. Acceptance: Resolve general capability ownership/location, no duplicate universal research or formal ages; keep old content useful; achievements and milestone definitions, progression graph and pacing; random rewards reserved to approved commander system.

- [ ] N-01 — Research system structure (APPROVED, qualified by owner; apply controlling current rule). Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] N-08 — Technological ages. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] A-03 — World setting and technological identity. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] A-05 — Signature gameplay hook. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

- [ ] M08 consolidated QC and acceptance: Dependency graph, repeatability, gem/key/XP and trade-cycle invariants tested; no duplicate research paths or forced wait; owner reviews pacing.

### M09 — Trusted online infrastructure

#### M09.01 — Authentication and independent eligibility validation

Dependencies: M01.04; M07/M08; owner approval. Acceptance: Verify Steam identity/entitlement, approved build/rules versions, server-owned starting eligibility and independently validated actions; reject stale, forged, replayed and modified inputs; no insecure client-trust fallback.

- [ ] P-07 — Online-only collectible acquisition. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] P-08 — Online-only keys and offline reward transparency. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Q-08 — Layered integrity protection and graduated enforcement. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M09.02 — Authoritative transactions and production isolation

Dependencies: M09.01; M07.04. Acceptance: Choose one authority per record, PHP/MariaDB/Steam integration where feasible, secure credentials, issuance, keys, chests, fusion, moves, deletion, idempotency/receipts, failure/retry/reconciliation; separate environments; no real issuance until acceptance.

- [ ] P-11 — Offline collectible gameplay and ownership management. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] P-12 — Trusted collectible service development and release gates. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M09.03 — Connectivity, discoveries and cloud conflict recovery

Dependencies: M09.01–02. Acceptance: Verified disconnect pauses, reconnect same validated session or permanently downgrade; endless not interrupted; explicit offline plot warning and later independently verified unused opportunity; no auto retrocredits, protect banked rewards, restore/deletion/ownership conflict tests.

- [ ] P-09 — Expedition connectivity loss and reconnection. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] P-10 — Offline territory expansion and one-time discoveries. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M09.04 — Hosting/security/operational acceptance

Dependencies: M09.01–03. Acceptance: Actual host CPU/RAM/request/DB/concurrency measurements, parity/security tests, backup/restore, privacy, logging, support, abuse policy; Q-07 conditional requirement tested; block public collectible tests/release on failure. No spending or insecure fallback.

- [ ] Execute cross-cutting validation against previously mapped Q/R/P requirements.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

- [ ] M09 consolidated QC and acceptance: Independent progression provenance, deterministic verifier parity, invalid state rejection, concurrent/idempotent transactions, disconnect/recovery, host load, privacy/support and real Steam auth verified; no issuance if gate fails.

### M10 — Visual and interface refinement

#### M10.01 — Production art, visual consistency and atmosphere

Dependencies: M04 onward. Acceptance: Original stylized industrial assets, tech evolution, animation and sound; minimal story, no copied assets; readability at zoom and licensing register.

- [ ] A-04 — Atmosphere and personality. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] A-06 — Story and world lore. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M10.02 — Usability, accessibility, notifications and settings

Dependencies: M04 onward. Acceptance: Nonintrusive alerts, configurable settings, UI scale, reduced motion, readable status labels, remapping, safe display changes; update Help and test on Deck.

- [ ] O-07 — Notifications and alerts. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] O-10 — Game settings and accessibility. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M10.03 — Scalability, performance and final presentation QC

Dependencies: M05–M09. Acceptance: Representative and stress scenes, 60 FPS target ordinary/30 exceptional, frame-time/memory/tick throughput, no altered authoritative simulation or arbitrary gameplay caps; real Deck validation.

- [ ] Q-09 — Performance, scalability and adaptive optimization. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

- [ ] M10 consolidated QC and acceptance: Representative late-game Deck/desktop runtime evidence, readability, licensed asset register, localization-ready UI, approved interface and input checks.

### M11 — Alpha/beta quality control

#### M11.01 — Alpha/beta acceptance and feature freeze

Dependencies: M05–M10. Acceptance: All required implemented systems verified against task ledger; private alpha, closed beta with approval; no public collectible testing before M09, no critical issues, explicit freeze, owner playtest; document noncritical risks.

- [ ] Execute cross-cutting validation against previously mapped Q/R/P requirements.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

- [ ] M11 consolidated QC and acceptance: Full regression/security/performance/compatibility matrix; owner playtest; no critical issues; isolated test data; frozen scope and documented residual defects.

### M12 — Commercial preparation

#### M12.01 — Private codename to cleared commercial brand

Dependencies: Owner-led naming session; M10. Acceptance: Separate owner-approved name research and clearance; configurable title, authentic screenshots/trailer, organic marketing, no publication or paid outreach without approval.

- [ ] R-05 — Private development codename and deferred commercial naming. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] R-07 — Gradual organic marketing and community growth. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M12.02 — Free demo and validated entitlement/save transfer

Dependencies: M11; M09 boundary. Acceptance: Starter only, no keys/regular collectibles, T2 ceiling, curated content, full-game-only labels, unlimited playtime, validated ordinary import, no duplicate rewards; resolve exact caps/deletion.

- [ ] R-03 — Free progression-limited demo with save transfer. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M12.03 — Localization and Steam features

Dependencies: M10/M11. Acceptance: English initial, reviewed multilingual release, accurate store declarations; Steam Cloud/auth/achievements/stats/Input/presence; conditional cards/market deferred; native compatibility and offline tests.

- [ ] R-04 — Phased international localization before release. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] R-06 — Selective phased Steam platform integration. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

#### M12.04 — Commercial price, revenue model and materials

Dependencies: M12.01–03. Acceptance: Owner approves final price at/below provisional USD 14.99, 30–40% eligible sale target, regional policy, free updates, no microtransactions/paid DLC, no market dependence; verify platform eligibility and assets.

- [ ] R-01 — Premium purchase-only business model. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] R-02 — Base-game pricing and seasonal discounts. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

- [ ] M12 consolidated QC and acceptance: Verified entitlement/import, demo restrictions, translations, cloud/Steam features, store materials and legal/asset checks; pricing and publication approved separately.

### M13 — Release candidate

#### M13.01 — Release readiness and scope compliance

Dependencies: All M01–M12. Acceptance: Consolidated A–S acceptance, approved changes only, freeze, all required gates and regression evidence, save migration/recovery, owner authorization, no paid Early Access initially; post-launch free updates and sustainable support.

- [ ] R-08 — Phased testing, polished full release and sustainable support. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] S-04 — Controlled launch scope and phased feature freezes. Implement or establish documented compliance with the full specification in GAME_PLAN.md; verify in this pass and applicable later gates.
- [ ] Relevant regression tests, Help/UX/data validation, commit and verified readback; record remaining issues.
- Evidence: pending.

- [ ] M13 consolidated QC and acceptance: Every required decision verified or explicitly revised by owner; critical issues closed; release artifacts, migration/recovery and explicit commercial authorization.

## Requirement coverage check

| Section | Unique primary decision tasks |
|---|---:|
| A | 6 |
| B | 6 |
| C | 12 |
| D | 12 |
| E | 12 |
| F | 12 |
| G | 12 |
| H | 12 |
| I | 12 |
| J | 12 |
| K | 12 |
| L | 12 |
| M | 12 |
| N | 12 |
| O | 12 |
| P | 12 |
| Q | 12 |
| R | 8 |
| S | 4 |
| Total | 204 |

Verified complete requirements: 0/204; planning traceability: 204/204. M01.01 scoped native bootstrap acceptance complete; no full release requirement closed. Runtime and security gates remain open.

## Deferred/conditional backlog (not launch tasks)

- [ ] Steam Community Market — only after approval, trusted provenance and Valve feasibility; never substitute for P-12.
- [ ] Steam Trading Cards — conditional eligibility; separate from game collectibles.
- [ ] Competitive leaderboards, co-op, multiplayer/PvP — separate design and independently trusted scoring if ever approved.
- [ ] Additional platforms, specialized expedition modes, advanced content — separate approval; free updates.
- [ ] Deferred alternatives documented in GAME_PLAN.md (controlled random waves, batteries, alternate building construction/production systems etc.) — revisit only with owner approval.
- Excluded initial features are not tasks; see roadmap and S-04. No paid DLC/direct microtransactions, compulsory tutorials, story campaigns or gameplay mods.

## Pass report template

Pass / status / commit SHA / completed decision IDs / exact tests and results / actual runtime or owner checks / untested or blocked / deviations approved by owner / next pass. Preserve evidence and known issues, never report false completion.


### M01 development pass 8 handoff

- [x] Previous pass verified: Actions run 46822606242 at ee9be01ef5eae97bf24a3b460fadbc7efcbb0b11 passed Linux/Windows native builds, 6,134 assertions each, zero build warnings/errors, editor/export startup and aggregate reporting; Linux PHP 10,000-draw parity passed (148.434 ms, allocator peak 2,097,152 bytes).
- [x] Development pass 8: test-only bounded synthetic command replay in C# regression project and PHP CLI fixture. Fixture-owned anchor, exact version and sequence checks, bounded 128 ticks/256 commands, legal spending, deterministic power-of-two RNG and canonical state digest. Independent Python reference: final tick 8, sequence 4, stock 55, spent 18, RNG state f1bbcdcbfa53e123, digest c33fc4716c427914c94bb5d4704cdc16e86077a853631e77ba4fed54e11f69df. Rejection cases cover wrong anchor/version, excessive budgets, duplicate/gapped/late/boundary commands, invalid amounts, insufficient stock and mismatched claims. New CI execution pending. Limits and rules are test-only; no network parser, authenticated anchor, production game rules, receipt transaction, real hosting or restricted reward issuance. Q-07 and REV-02–06 remain open.
- [x] Verify pass 8 C# and PHP synthetic replay in CI; see pass 9 evidence.


### M01 development pass 9 handoff

- [x] Pass 8 verified at 4fa5856c0226c07064c2a1b8a512a970919b243c, Actions run 46824998596: Linux and Windows each passed 6,152 assertions, zero build warnings/errors, editor smoke, native export/startup, and aggregate reporting. Linux PHP replay passed with the expected digest (0.244 ms fixture runtime); 10,000-draw parity passed (167.276 ms, PHP allocator peak 2,097,152 bytes). Independent Python recomputation in pass 9 confirmed stock 55, spent 18, RNG state f1bbcdcbfa53e123 and the documented digest. No full-game or hosting throughput conclusion.
- [x] Development pass 9: isolated C# in-memory transaction fixture under tests/Tower.Core.Checks only. Server-owned synthetic actor/session/opportunity and expected revision; snapshot journal input and bind exact request plus canonical journal fingerprint to a receipt. Independently replay outside the lock, then recheck eligibility and idempotency within the commit lock. Publish balance, consumed opportunity, receipt and revision together as one state replacement; simulated precommit failure leaves all unchanged. Regression cases exercise wrong actor/session/revision, false or ineligible outcomes, exact/lost-response retry, changed body/journal, duplicate opportunities under different request/session IDs, stale progression, later valid progression, injected rollback, and 32-way parallel identical/competing claims. New CI pending. Mock one-unit counter, fixed anchor and revision sequence, lock and in-memory copying are test choices only; no actual item, database, network/authentication, persistence, process-crash safety, cross-worker uniqueness, real Steam or hosting validation. No approved gameplay rule changed.
- [x] Pass 9 CI verified and disposable SQLite experiment implemented and tested locally; see pass 10 evidence. Actual MariaDB/Hostinger deployment requires separate evidence and approval. Q-07 and REV-02–06 remain open. M01.01 complete, M01.02 in progress, M01.03–04 preparation only.


### M01 development pass 10 handoff

- [x] Pass 9 verified at 3af2bf0dbc8e808fc1be5f6ecd34fc5b2599bf3c, Actions run 46825600901: 6,181 assertions per platform, zero build warnings/errors, both editor/native export/startup checks, Linux PHP parity/replay and aggregate reporting succeeded. Includes 32-way in-memory identical and competing reward claim tests.
- [x] Development pass 10: isolated Python standard-library SQLite transaction experiment at tools/verification-spike/sql_spike.py, using only synthetic preverified inputs and disposable temporary database. Database primary/unique constraints bind request and opportunity per actor; revision compare-and-update plus receipt insert in one transaction; full synchronous setting, prepared statements, connection reopen and process termination before/after commit. 16 competing requests and 16 identical retries are launched via independent subprocesses (up to 8 concurrently). Local Python 3.13.5 / SQLite 3.46.1: two full runs passed 18 checks each; py_compile passed. Initial connection context/explicit close conflict was fixed before successful runs. Added Linux CI execution; new CI pending. This is a generic transaction mechanics experiment, not a replay-to-SQL integration, MariaDB schema, actual authentication, production receipt or real issuance. Local filesystem process termination is not power-loss proof. SQLite chosen as available dependency-free development fixture, not as the game's backend or a replacement for MariaDB.
- [ ] Next: verify pass 10 CI, consolidate the M01 technical feasibility evidence and remaining decision gates; investigate actual MariaDB/PHP transaction semantics in isolated CI or local tooling before real hosting. Representative workload, provenance, Q-07 and REV-02–06 remain unresolved; no new infrastructure or spending authorized.


### M01 development pass 11 handoff

- [x] Pass 10 verified at 75dfc8c1256a8f6adc33767fca1ab331a39247db, Actions run 46826156226: 6,181 C# assertions on both platforms, zero warnings/errors, native editor/export/startup and aggregate status passed; Linux PHP primitive/replay parity and SQLite process recovery (18 checks, SQLite 3.45.1) passed.
- [x] Pass 11 adds a CLI-only PHP PDO/InnoDB fixture with actor-row locking, unique receipt/opportunity constraints, conditional revision update, transactional receipt insertion, disconnect before/after commit, exact/conflicting retry, stale/unknown session rejection, eight competing and eight identical subprocess requests, and direct unique-constraint check. Linux CI uses a disposable MariaDB 11.8 container on a random loopback-only port, creates only fixture tables, masks ephemeral passwords and removes the container on exit. Floating 11.8 patch tag is a feasibility choice; actual version logged. Local environment has PHP but lacks MariaDB, Docker and PDO MySQL; new test execution pending. Synthetic preverified inputs only; no real authentication, gameplay, hosting, power-loss proof, production authority or spending.
- [x] Record [foundation QC and entry gates](docs/M01_QUALITY_CONTROL.md).
- [ ] After CI validation prioritize M01.05 sanitized diagnostics and milestone QC rather than speculative backend implementation. M01.02 practical integrity criterion and M01.03 suspension policy require owner decision before affected architecture. Real gameplay verification, provider capacity and production authority remain unproven. M02 entry remains gated by M01 acceptance.


### M01 development pass 12 handoff

- [x] Pass 11 verified at 6517963199af7f2d2642e8681bdc3884bbd82353, Actions run 46827143916: 6,181 C# assertions per platform, zero warnings/errors, native startup/export, PHP parity, SQLite 18 checks and PHP/PDO MariaDB 18 checks on 11.8.10-MariaDB-ubu2404. Production host capacity and gameplay provenance are not established.
- [x] Pass 12 begins M01.05 reversible preparation: allowlisted opt-in bootstrap JSON diagnostics with schema/game/content/rules versions, catalog counts/fingerprint and fixed RNG probe; local-only explicit button, disclosure and success/failure text. No account IDs, raw logs, device info, saves or uploads. Adds eight core assertions, English translation/source consistency checks, game reference audit, exported executable/PCK and loose development-file audit, and named resource absence checks in runtime smoke. Current fixed filename overwrites prior report; game version is provisional and guarded by source check. Full PCK inventory, user-driven UI test, diagnostic write failure simulation, gameplay metrics, benchmark harness, accessibility and commercial release checks remain open. New C# and native CI execution pending.
- [ ] Next: verify pass 12, address failures, finish bounded foundation QC and present concrete Q-07/REV-06 decisions before affected commitments. Do not expand speculative backend until gameplay reducers exist. No change to approved gameplay, no real reward issuance or spending.

### M01 development pass 13 handoff

- [x] Pass 12 source eabd0a2f360ce3f5a77f900d4e9de505cc15f617, Actions run 46827598363: both native matrix jobs completed successfully with 6,189 assertions per platform, eight English keys, 194 exported files inspected on each platform, zero build warnings/errors, editor/export startup, PHP parity, SQLite 18 checks and MariaDB 18 checks. Aggregate report completed successfully.
- [x] Pass 13: fix report truncation risk by generating consent-gated JSON before filesystem work, staging with a unique same-directory file, flushing and replacing only when ready. Ten new disposable-directory regression assertions cover creation, no-consent behavior, overwrite, failed replacement and temporary cleanup. Add optional test-only reproducible 100,000-draw RNG benchmark (warmup, fixed seed, repeated checksum, elapsed times with no timing threshold), enabled in CI. No actual gameplay metrics, disk power-loss guarantee, full PCK inventory or commercial acceptance. New CI pending.
- [ ] Next: verify pass 13 CI and aggregate report; obtain owner decisions on Q-07 and REV-06; complete remaining M01 acceptance or identify precise follow-up. Prepare settlement entry requirements without committing unresolved save or security policy. No change to approved gameplay, no production deployment or spending.

### M01 development pass 14 handoff

- [x] Pass 13 at 37bf1a5630c919ab439539319124ac0aa91814ad, run 46827976943: 6,199 C# assertions on both platforms, benchmark checksum d9ee7db1845951d9 on each; Linux PHP parity, SQLite 18 and MariaDB 18 checks passed. Windows editor/export/startup and 194-file audit passed, zero build warnings/errors. Linux failed at unauthenticated GitHub release metadata API rate limit before Godot installation; no Linux native build/export acceptance for this revision. Aggregate report job succeeded in recording the failed matrix.
- [x] Pass 14 removes unauthenticated release metadata API lookup from native CI. Direct official release URLs with mandatory pinned SHA-256 hashes for Linux/Windows editors and .NET templates, obtained from official godot-builds 4.7.2-stable release metadata. Bounded three attempts with timeout and partial file cleanup, no unverified download accepted. No additional jobs, cache storage, paid runners or game code changes. New CI pending. Existing actions/checkout and setup-dotnet v4 runner Node.js deprecation warning remains a separate maintenance item; not the failure cause.
- [x] Prepare [M02 settlement entry plan](docs/M02_SETTLEMENT_ENTRY.md), planning only.
- [ ] Next: verify the pass 14 native CI fix, resolve REV-04/Q-07 and REV-06 with owner, complete foundation acceptance, then implement M02.01 from the settlement entry plan. No unapproved gameplay policy assumed.

### M01 development pass 15 handoff

- [x] Pass 14 at 4fa156e9c3183bbe56778844cc6f6f0d50bd7698, Actions run 46828412481: both platform jobs and aggregate completed successfully. 6,199 C# assertions each, identical benchmark checksum d9ee7db1845951d9, 8 English keys, 194 loose exported files per platform, zero compiler warnings/errors, native startup/export, Linux PHP primitive/replay parity, SQLite 18 and MariaDB 18 checks. Direct pinned toolchain downloads verified; prior Linux metadata API failure resolved. Actions Node.js 20 deprecation warning remains distinct from compiler warnings.
- [x] Pass 15 adds tests/settlement_entry_checks.py, a standalone development-only constructive starting-economy witness, and executes it on the existing native matrix. Local Python execution passed 24 checks and a 12-step witness. Provisional synthetic resources, capacities, costs and explicit action batches exercise initial affordability across multiple facilities, required deposits, HQ and facility prerequisites, duplicate fixture construction, missing goal, storage blocking, no consumption on rejected output and over-capacity consumption. This validates one supplied path, not a general solver, terrain placement test, production clock, proof of all real starting configurations, or finalized gameplay balance. Test file only, outside the game project; no changes to runtime, save/online policy or approved decisions. New CI pending.
- [ ] Technical work independent of REV-04/Q-07 and REV-06 is now substantially prepared. Verify pass 15 CI; obtain explicit owner decisions before finalizing the affected architecture and formally entering M02. Do not extend speculative backend or invented gameplay policy in place of approval. Actual terrain and settlement implementation are not started.

### M01 development pass 16 handoff

- [x] Pass 15 verified at 27c9969a731b375ad34206ed65790ad6d61fe088, Actions run 46829028326: both native jobs and aggregate success, 6,199 C# assertions each, 24 starting-economy witness checks each, 8 English keys, 194 exported files per platform, zero compiler warnings/errors, Linux PHP parity/replay and SQLite/MariaDB 18 checks each.
- [x] Owner clarification REV-04/A (2026-12-02): the practical integrity criterion is accepted. Ordinary editing of distributed configuration files must not grant gameplay advantages; packaged gameplay definitions and independent verification of restricted online rewards remain mandatory. Absolute prevention of offline executable, memory or save tampering is not required or promised. No release acceptance or security test is waived.
- [x] Owner clarification REV-06/B (2026-12-02): each civilization may retain its own suspended expedition, but only one expedition may be running at a time. While an expedition is running, settlement management and civilization switching are unavailable. Once suspended, the player may switch to and play another independent civilization; the suspended civilization's settlement management stays locked until its expedition is resumed and finished or explicitly withdrawn. Suspended participating loadouts remain locked against ordinary transfers. Preserve automatic production, checkpoints, already banked rewards, no rerolls, no unfinished-wave reward on suspension, and authoritative deletion/ownership reconciliation. Cross-device enforcement for restricted online rewards remains an M09 requirement; ordinary offline play remains available.
- [x] Pass 16 records explicit owner approvals REV-04/A and REV-06/B in the authoritative blueprint, risk register and current tracking. Adds an immutable, local-only civilization activity policy guard with 36 regression assertions: multiple suspended civilizations, only one running, no switching/settlement management during combat, suspended civilization management and participating loadout locks, resume/withdraw/complete transitions and invalid restored activity rejection. It is not yet wired into a game, durable session lease, save payload or reward settlement; caller must coordinate state, checkpoints and authority. No cross-device security claim. New CI pending.
- [ ] M01 foundation exit review: authorization, clean native builds, deterministic content/command primitives, local snapshot/recovery and documented identity/authority boundaries, opt-in diagnostics, regression/benchmark harness and measured synthetic PHP/SQL feasibility are evidenced at the prior baseline. Owner decisions now recorded. Pass 16 policy guard requires CI before closing M01 and entering M02. M01 acceptance is scoped to prototype foundations, not full Q-05/Q-06/Q-07/Q-10/Q-11 release requirements. Production provenance/host capacity/authority remain REV-02/03/05 at M09; actual checkpoint/cloud/offline clock/payload integration M04 and later; Deck/manual testing and final package/tamper audits later. No restricted issuance.
- [ ] Next: verify pass 16 CI, formally record scoped M01 exit if green, and implement M02.01 starting terrain/grid/HQ placement with provisional data and original 2.5D visuals. Reconcile remaining requirements before their affected features, not as a reason to block unrelated terrain work.

### M02.01 development pass 1 handoff

- [x] M01 accepted at 6740e5fb3efa674e62b7f35859111c7b011737de, Actions run 46835265889: 6,235 C# assertions per platform (including 36 activity-policy assertions), 24 settlement witness checks each, 8 English keys, 194 loose export files per platform, zero compiler warnings/errors, native editor/export/startup and aggregate success, Linux PHP parity and SQLite/MariaDB 18 checks each. REV-04/A and REV-06/B owner approved. Scope is foundation only: actual gameplay persistence, cloud/clock/reward settlement, production authority/hosting, Deck hardware and commercial security gates remain later.
- [x] M02.01 development pass 1 begins: pure authored StartingRegion with provisional 16x16 owned central plot, eight neighboring unowned preview plots, fixed 2x2 HQ, four stable non-depleting deposit identities, vegetation/rock restrictions, footprint rotation and overflow-safe placement checks; original primitive-mesh Godot 3D terrain, orthographic fixed-angle camera, keyboard pan, wheel zoom, reset, click tile inspection and localized result feedback. No construction purchase, actual clearing, extraction, land expansion or saves yet; neighboring plots are flat placeholders, no procedural generation yet. Added 33 C# assertions and extended smoke to check scene/deposit creation and localization. CI pending; no manual graphical verification in current environment. Dimensions, positions, colors and camera settings provisional.
- [ ] Next: verify M02.01 pass 1 CI and fix any regressions; refine terrain visibility, camera/selection and protected-resource placement, add clearing/placement state only within approved mechanics, and prepare M02.02 starting inventory and management centers. No production deployment or spending.

### M02.01 development pass 2 handoff

- [x] M02.01 pass 1 at 4a35e34f9cf08bef8f59f6569719e6e6e51da5e5, Actions run 46835879557: both native matrix jobs succeeded, 6,270 C# assertions each (35 new), 24 settlement witness checks each, 18 keys, 194 exported files each, zero compiler warnings/errors, editor/export startup and Linux PHP/SQL checks passed. Aggregate success. Initial clean editor import logged missing generated translation before CSV import; later startup passed. Addressed in pass 2; not a zero-engine-error claim.
- [x] M02.01 pass 2 adds deterministic visible neighboring terrain (eight unowned preview plots with stable ordinary deposit identities and sparse vegetation/rocks; fixed prototype seeds, no land purchases or richness/discovery), safe in-memory clearing of owned ordinary vegetation only, 1x1/2x1 footprint inspection with rotation and amber clearing feedback, resource-name inspection, middle-button camera drag, original low-poly tree meshes, and runtime translation registration after import. Clearing is explicitly a preview action with no cost, yield or persistence until inventory integration; not finalized balance. Added 40 core assertions (including loop cases), smoke exercises clearing and rotation on disposable scene state, no disk writes. New CI pending; no manual graphics or Deck verification.
- [ ] Next: verify pass 2 CI and translation import/export, refine any failures, then start M02.02 preplaced management centers and initial resource inventory/capacity model. Preserve later land purchase/discovery, clearing cost and gameplay save requirements.

### M02.02 development pass 1 handoff

- [x] M02.01 pass 2 verified at 9272007c44661fd4641c961eb177766a6f14b749, Actions run 46836322535: native matrix and aggregate success, 6,310 C# assertions each, 24 witness checks each, 25 English keys, 194 export files per platform, zero compiler warnings/errors and no prior translation-loading error in inspected logs. Scoped terrain foundation accepted; graphical/Deck validation and later land expansion/clearing economy remain open.
- [x] M02.02 pass 1: preplace HQ, Tower Research Center and Commanders Center with protected 2x2 footprints and shared physical selection/shortcut inspection; original distinguishable primitive meshes. Embedded starting-material manifest v1 (wood 4/12, stone 2/12, copper 0/6, iron 0/6, plank 0/4), same provisional values as starting-economy witness. Immutable shared inventory supports independent raw/crafted warehouse capacity, overcapacity retention, atomic ordinary batch debit/credit, validation and overflow rejection; uncapped expedition category tested with synthetic zero-stock fixture, no production mint or actual expedition catalog. Toggleable read-only inventory panel. No real construction, warehouse purchase, production, management menus, durable new-civilization entitlement or starter commander implemented. New CI pending; values/layout provisional.
- [ ] Next: verify native CI and resolve regressions; finish M02.02 with starting catalog/recipe graph validation and initial civilization state, then begin M02.03 purchase/extraction. Preserve starter commander integration at appropriate milestone and no duplicate entitlement; no real trusted reward issuance.

### M02.03 development pass 1 handoff

- [x] M02.02 pass 1 verified at cc024df64cc9f12a0fc6a328df0f4e4950972f19, Actions run 46837182830: both native jobs and aggregate successful; 6,366 C# assertions each, 24 witness checks, 41 English keys, 194 exported files per platform, zero compiler warnings/errors, native scene startup/export, PHP/SQL feasibility regression. Starting inventory and protected centers verified.
- [x] M02.03 initial construction/extraction pass: shared single-threaded SettlementSession owns region, immutable material inventory, extraction instances and active industrial second transitions. Four compiled provisional extraction definitions; 1x1 footprint, orthogonal adjacency to matching owned deposit, one facility per deposit, four extraction facilities at player level 1; instant atomic costs, no duplicate placement or invalid terrain, automatic 1-unit production every 2 seconds (wood/stone) or 4 seconds (copper/iron), per-resource capacity blocks output without affecting others. Build selector and explicit Construct button, dynamic affordability/placement feedback, live inventory labels and original facility meshes; new smoke builds lumber and checks automatic credit. Added 35 runtime-core assertions validating the actual path from starting stock to all four extraction facilities and capacity. No finalized balance, upgrade/player progression, offline timing, construction persistence, manufacturing, warehouse construction, relocation/refunds, animation or production bonuses. Clearing remains provisional no-cost preview. New CI pending. M02.02 foundation accepted; full recipe and starter entitlement integration later.
- [ ] Next: verify CI and test real rendered layout; complete construction/extraction limits/feedback, warehouse construction and inventory refresh, then manufacturing and upgrades. Use real gameplay reducers for future reachability checks. Preserve offline production and reward restrictions for later integration.

### M02.03 development pass 2 handoff

- [x] M02.03 pass 1 verified at e4708af9f05c3a7b4d6dfca901e3cfa220661169, Actions run 46838090351: both native jobs and aggregate successful; 6,401 C# assertions each, 24 witness checks, 55 English keys, 194 export files per platform, zero compiler warnings/errors, scene build/extraction smoke and Linux PHP/SQL checks.
- [x] Pass 5 / M02.03 pass 2: raw and crafted warehouses with separate per-material capacity increases, provisional 4 wood + 2 stone cost each, +12 raw/+8 crafted capacity, one of each per HQ level; no extraction slots consumed. Added stable monotonic instance IDs, lifetime credited output, atomic validated multi-building relocation core (UI single-building move/confirm/cancel), partial demolition refund floor(50%) per paid material, confirmed UI demolition and preservation of over-capacity holdings including legitimate refunds. No free production from warehouses, no refund twice, no reuse of IDs. Rendering tracks per-instance nodes. Added 34 regression assertions and move/demolition smoke; live selection feedback refreshes after credited output. Values and single-tile footprint provisional; no upgrades or full multi-move UI yet; actual rendered layout and native CI pending. Offline/save and advanced modifiers remain open.
- [ ] Next: verify pass 5 CI; fix regressions; add building upgrade and HQ-level gated progression with legitimate player progression dependency, preserve no duplicate level purchase and no new management center gate. Complete staged multi-building editor and production/clearing economy follow-up as applicable.

### M02.04 development pass 1 handoff

- [x] Pass 5 verified at 3af11abaa6b5a001199a82ccae74e5709d30b75f, Actions run 46840579514: both native jobs and aggregate success; 6,434 C# assertions each, 24 witness checks each, 67 English keys, 194 export files per platform, zero compiler warnings/errors, native relocation/demolition smoke and Linux PHP/SQL checks.
- [x] Pass 6 / M02.04 initial progression: provisional individual sequential T1/T2 upgrade nodes, derived ordinary level 1 + purchased nodes, HQ ten-level bands, linear extraction +1 unit per cycle per node, warehouse +4 capacity per eligible material per node; partial batch capped by remaining storage. Upgrades preserve identity/progress on relocation and refund floor(50%) of total actually invested materials on demolition, remove full upgraded warehouse capacity. Add HQ purchase/eligibility core and UI preview; player level remains 1 until real approved XP sources are implemented, no debug level grant. Reserve essential starting materials against construction/upgrade/demolition deadlocks. Selection upgrade button, next cost/level/lock feedback and small visual marker. Added regression checks and adapted native smoke for protected demolition. No finalized balance, no combat stats, no full HQ Mining/Combat tabs or multi-branch UI yet. CI pending; manual visuals not verified.
- [ ] Next: verify CI, address any regression, reconcile progression UI and actual capacity/production feedback, then implement first manufacturing recipe with real input/output conservation. Full player XP, HQ combat attributes, expanded branch content, save/offline and production gate follow-up remain.

### M02.05 development pass 1 handoff

- [x] Pass 6 verified at 20119bb09b9d696570964accd318d45302e803bf, Actions run 46842582974: both native jobs and aggregate success; 6,472 C# assertions each, 24 witness checks, 76 English keys, 194 exported files per platform, zero compiler warnings/errors, native startup/export and Linux PHP/SQL checks.
- [x] Pass 7 / M02.05 initial manufacturing: compiled woodworking workshop (2 wood + 2 stone, HQ1, provisional one per HQ level, no deposit or power prerequisite), continuous plank recipe (2 wood -> 1 plank, 6 work units, +1 work/second per purchased upgrade node). Whole batches consume inputs and credit outputs atomically on completion; missing ingredients, full output and protected starting stock pause work without consuming materials or stockpiling blocked work. Workshop shares existing construction, relocation, demolition, upgrade and inventory lifecycle, independent HQ allowance and actual credited lifetime output. UI shows recipe, work progress and blocked state; added 32 regression assertions and native smoke. Single recipe and only one workshop at HQ1; order/target mode, proportional multi-facility allocation, input reservations for general competing recipes, durable saves/offline, additional recipes, final balance and manual visuals remain open. HQ tier and player-level integration remains gated on actual XP; no fabricated progression. CI pending.
- [ ] Next: verify pass 7 CI, fix regressions, implement quantity/target production modes with exact batch accounting and progress preservation; plan deterministic fair shared-input allocation before enabling multiple competing workshops. Then refine HUD and begin M04 persistence/integration only at roadmap gates.

### M02.05 development pass 2 handoff

- [x] Pass 7 verified at 19fd63dbc3d93f127ea7770eccd1d62fc525c22e, Actions run 46845791583: both native jobs and aggregate success; 6,503 C# assertions each, 24 witness checks, 82 English keys, 194 exported files per platform, zero compiler warnings/errors, native manufacturing startup smoke and Linux PHP/SQL checks.
- [x] Pass 8 / M02.05 pass 2: per-workshop continuous, quantity order, inventory target and explicit pause/cancel modes; finite orders decrement only when whole output batches actually commit, target compares actual shared stock each tick, capacity and ingredient blocking preserve remaining work/order, relocation retains mode and progress. Explicit replacement resets uncommitted work without material loss; same unchanged mode/remaining amount is idempotent. Provisional numeric request bound 1..1,000,000 units. UI mode selector, quantity/target field and Apply order, live order/blocked/completion labels; drafts not overwritten by live inventory refresh. 45 new regression assertions and native finite-order smoke. Target consumption-resume checked in pure goal helper; no current plank consumer in live catalog. Single workshop at current HQ1; multi-facility proportional allocation and general reservations, recipe selection/catalog expansion, actual consumption of crafted inputs, durable saves/offline and manual graphical/Deck verification remain open. Pause cancels current order and unpaid progress, not a suspend/resume of an order. CI pending.
- [ ] Next: verify pass 8 CI, resolve regressions, finish scoped M02.05 single-workshop acceptance and prioritize M02.06 world-first compact HUD, construction and management interaction. Retain G-09 proportional allocation as required before enabling multiple workshops in playable progression; no need to fabricate XP or add unapproved recipes.

### M02.06 development pass 1 handoff

- [x] Pass 8 at 6a6e8a21268f5d129d239405e4172f9f0d071aea, Actions run 46846540356: both native matrix and aggregate successful; Windows 6,548 C# assertions, 91 keys, zero compiler warnings/errors, 194 loose export files; Linux job success (full log review pending). No claim of manual visual verification.
- [x] Pass 9 / M02.06 first HUD pass: compact top-left inventory/statistics and player level, collapsible selected material pins (default wood/stone; session-only), contextual right building/deposit/clearing panel with close, top-right management shortcuts/menu, bottom-left Build toggle with category-filtered selectable facility list and owned/required costs, closed details by default. Preserve live construction, upgrades, manufacturing and relocation controls. Basic Help reference in menu, no tutorial or additional onboarding gate. Statistics are actual lifetime outputs of currently existing facilities, not aggregate history or instantaneous rates. Arrow focus guards; text editing does not pan camera, clicking world releases focus. Native smoke checks clean HUD, contextual manufacturing, pin data and close behavior. No finished visual cards/icons, persistent pin preferences, XP/gem/key values, controller cursor, remapping, final UI polish, manual graphical validation or platform certification. New native CI pending. No economic rule changes.
- [ ] Next: verify pass 8 aggregate if still pending and pass 9 native CI; fix visual/interaction regressions and improve compact responsive layout, category cards, contextual upgrades and controller navigation. Keep later M03 combat, M04 saves/offline and restricted authority gates separate.

### M02.06 development pass 2 handoff

- [x] Pass 9 at 17f1da77dcf5b5048a1f96c63019d4b92753f60f, Actions run 46847061874: Windows native success (6,548 assertions, 108 keys, 194 export files, no compiler warnings/errors); Linux 6,548 assertions, source/witness, PHP parity/replay and SQLite checks passed; MariaDB Docker Hub TLS handshake timeout before test execution stopped Linux native export. Aggregate failed; not a gameplay failure or full matrix pass. Bounded pull retries added in pass 10, still fail closed on exhausted retries.
- [x] Pass 10 / M02.06 pass 2: category-filtered selectable two-column building buttons with readable costs/tooltips and muted unaffordable state (still inspectable); explicit Construct confirmation retained. Expand/collapse individual upgrade detail, next-node benefits and identity-bound view; pure nonmutating relocation preview shares exact commit validator; valid/invalid destination feedback and visible tile-edge outline, disabled invalid move confirmation. Nine new regression assertions and expanded native HUD smoke. CI image pull retries (3 x 90-second bound with backoff, no implicit second pull, 8-minute step limit); retain MariaDB test. No economy changes. Cards use text/colored preliminary styling, not final visual assets; full hover/controller interaction, persistent pins, viewport/manual graphics, full HQ tabs and other milestone obligations still open. New CI pending.
- [ ] Next: verify native matrix including MariaDB retry and UI smoke, then consolidated M02 QC. Resolve scope gaps explicitly before accepting a limited playable settlement foundation and proceeding to M03; no claim of complete game/Steam Deck readiness.

### M02 consolidated QC pass 11 handoff

- [x] Pass 10 verified at 16a6f183e3699dfc7676ba8d8ec87313ef397c9e, Actions run 46847868411: both native jobs/aggregate success, 6,557 C# assertions per platform, 24 entry witness checks, 114 English keys, 194 export files each, zero compiler warnings/errors; Linux PHP parity/replay, SQLite18 and MariaDB18 success. Previous external registry failure did not recur; retry path not exercised.
- [x] Pass 11 consolidated M02 QC: real deterministic settlement state fingerprint including region, inventory, building/order/upgrade/progress, IDs and allocation cursor (diagnostic only); integrated actual reducer replay from start to 4 extraction facilities, workshop, crafted warehouse, finite order, relocation and upgrade with per-second material conservation and capacity checks. Separate extraction phase then whole-batch same-recipe allocation; stable rotating remainder priority among equal due demands, material and output bounds, per-commit goal revalidation, no consumption on blocked output. Pure allocator fairness tested; multiple workshops remain inaccessible at current HQ1, general multi-recipe proportional allocation NOT complete. Inventory/build panels mutually exclusive to avoid overlap; native smoke exercises actual button signals. New CI pending.
- [ ] Next: verify pass 11 native CI and integrated conservation/replay, correct regressions, then start M03.01 battlefield path and deterministic wave scheduler; retain M02 open obligations in explicit review. Do not treat scoped foundation as final acceptance.
- [ ] Retain all outstanding obligations in [M02 consolidated review](docs/M02_QC.md); do not mark full requirements complete on scoped acceptance.

### M03.01 development pass 1 handoff

- [x] M02 consolidated QC verified at 3e662d281f5e40e30d58306a708724b50f48efbe, Actions run 46849084227: both native jobs and aggregate successful, 8,273 C# assertions each (+1,716), 24 witness checks, 114 English keys, 194 exported files per platform, zero compiler warnings/errors, native startup/export, PHP parity/replay, SQLite18 and MariaDB18. Scoped M02 foundation accepted; unresolved obligations in docs/M02_QC.md retained.
- [x] Record owner tower-tier clarification in GAME_PLAN.md and BLUEPRINT_REVIEW.md.
- [ ] Discuss and balance tower-specific tier requirements before final M03.02 content. **Owner revision I-06 (2026-12-02; tower tier balancing pending):** Upgrade-tier eligibility must not use one universal HQ-level-to-tier mapping across all towers. Newer/later-unlocked tower types must not inherit the same available upgrade-tier range as earlier towers merely because HQ level is high. Keep each tower's permanent base unlock and branch-tier recipes independently defined; tower-specific progression requirements and potentially branch-specific requirements are to be discussed and balanced with the owner before finalizing tower crafting/upgrade content. Existing I-02–I-05 deterministic crafting, sequential prerequisites, reusable unlocks and run-local 5–2–0 specialization remain in force. Do not infer a finalized curve, universal tier offset, exact HQ threshold, additional gate or price. This clarification concerns towers; ordinary settlement/HQ attribute ten-level tier bands N-05/H-04 are unchanged unless separately revised. M03.01 battlefield/scheduler may proceed without deciding tower unlock requirements. M03.02 must not hard-code a universal tier mapping or finalize the thresholds before the planned balancing discussion.
- [x] M03.01 pass 1: immutable integer-mm starter route and validated authored level-one tier-one plan (10 ordinary encounters + mandatory final boss accompanied by ordinary enemies). Pure fixed 10Hz expedition run reducer with scheduled ordered spawns, integer path movement, manual preparation, automatic subsequent wave transitions, wave enemy-count preview, pause and 1/2/4x clock, proportional remaining-health breach damage (provisional ceiling), zero-health and final-boss-breach failure, completion only after all scheduled/active enemies resolved. Explicit damage reducer seam used by test fixtures; no user-facing damage action, tower targeting, rewards, XP, save, or expedition entitlement. This is actual core gameplay scheduling, not a playable screen yet. Starter path, stats, compositions and tick rate provisional. Tests cover gaps, speed, pause, breach, final failure, completed encounters and manual/auto. Native smoke verifies starter plan is accessible from the packaged core. No new tower balancing decisions implemented; new CI pending.
- [ ] Next: verify new M03.01 CI; add separate original 2.5D battlefield view with route and enemy movement, wave preview and manual/auto/speed controls in a clearly isolated development preview; integrate legitimate expedition entry and tower placement at appropriate gates. Discuss tower tier balancing before finalizing M03.02 content. Preserve M02 carryovers, active/suspended policy and earned-only rewards.

### M03.01 development pass 2 handoff

- [x] M03.01 pass 1 verified at 4c6418d32057604fc34f28e0e4d4d19f4f837acf, Actions run 46850618961: both native jobs and aggregate success; 8,321 assertions per platform, 24 entry witness checks, 114 keys, 194 export files each, zero compiler warnings/errors, PHP parity/replay, SQLite18 and MariaDB18.
- [x] M03.01 pass 2 adds isolated Godot 2.5D battlefield preview, authored route segments, enemy instance meshes and health bars synchronized to actual core movement, HQ health/wave top HUD, upcoming enemy quantities, manual/auto, pause/resume and 1/2/4x buttons, fit/pan/zoom, return to settlement. Settlement interaction and HUD hidden during preview while industrial time continues independently; no real expedition entitlement, reward, tower deployment, player progression, or suspended-run save. Preview is explicitly disposable; no coins fabricated. Native smoke exercises actual screen switch, spawning, pause, speed, position, settlement fingerprint isolation and return. Source localization scan expanded across game C# scripts. Provisional meshes/camera; no visual/Deck verification or persisted auto preference yet. No tower tier balancing finalized.
- [ ] Next: verify pass 2 native CI; fix regressions, inspect battlefield interaction and timing. Discuss tower-specific tier progression before finalizing M03.02 thresholds. Structural tower placement and upgrade eligibility work can remain threshold-independent pending owner balancing; no fabricated rewards or unlocks.

### M03.02 structural pass 1 handoff

- [x] M03.01 pass 2 verified at 91848282f16d75a9c9d45de10f93d9e41e5557bb, Actions run 46854813995: both native jobs and aggregate success, 8,321 assertions per platform, 136 English keys, 24 entry witness checks, 194 export files each, zero compiler warnings/errors, native battlefield transition and movement smoke, PHP/SQLite/MariaDB checks.
- [x] M03.02 structural pass 1: provisional preview-only starter projectile tower, immutable captured loadout, free integer-coordinate square footprint, optional metre snapping, path/entry/HQ/boundary/overlap checks, nonmutating preview and atomic confirmed placement, run-local starting allowance 120 and cost 30, floor 50% actual-investment sale, no direct relocation, no artificial quantity cap, placement/sale during preparation/active/paused and terminal rejection. Render primitive tower, hover validity indicator, bottom construction controls, physical selection and sale, live coins. No attacks, kill income, permanent recipe unlocks or actual entitlement. All costs, geometry and refund rates provisional. Owner tier balancing still open; no universal HQ mapping introduced. New native CI pending.
- [ ] Next verify CI and discuss tower-specific tier thresholds before finalizing permanent tower progression; continue threshold-independent specialization validation and/or targeting foundation as appropriate. No finalized permanent crafting content or rewards until relevant gates.

- [x] M03.02 structural pass 1 verified at 4ce00e90fe9ef52cb0c752d0ee0f2660fb148572, Actions run 46858836154: both native jobs and aggregate success, 8,350 assertions/platform, 149 keys, 24 witness checks, 194 export files/platform, zero compiler warnings/errors, native placement/refund smoke and Linux PHP/SQL checks.
- [x] M03.02 structural pass 2 core: defensive copy of per-tower independent permanent eligibility snapshot; missing eligibility locks upgrades. Approved three sequential branches and 5-2-0 deployment constraints, no universal HQ mapping. Atomic run-local upgrade purchases, paused purchases, investment-inclusive refunds, terminal rejection. Exhaustive 216 vectors and valid transitions plus transaction regression tests. Preview-only price 5×tier; no real permanent recipes, HQ thresholds or combat effects. Core CI pending; UI integration next.
- [ ] Verify CI and wire specialization UI; tower-specific balancing before permanent crafting.

- [x] Pass 4 UI follow-up: explicit preview-only 5/5/5 eligibility fixture; selecting a tower switches bottom bar to independent branch upgrades, contextual progress/sell and temporary colored tier markers. Invalid next tiers disabled with reasons; exact upgraded investment refund. Native smoke checks selected upgrade transaction and sale. No attack effects, permanent crafting or actual tier unlocks. New CI pending; owner balancing remains open.
- [ ] Verify latest CI, then threshold-independent attack/targeting foundation; discuss tower progression before permanent recipes.

- [x] M03.02 structural pass 2 verified at fb6fb10c9c422ba00d6e9bf7ef241067b2ddd4f9, Actions run 46860249869: both native jobs and aggregate success, 8,793 assertions/platform, 159 keys, 24 witness checks, 194 export files/platform, zero warnings/errors, native upgrade smoke and PHP/SQLite/MariaDB checks.
- [x] M03.03 first combat core: deterministic ground physical attacks after movement/breach in stable tower ID order; eligible range, First/Last/Strongest/Weakest/Closest, stable enemy ID ties, cooldown, actual damage/kill/coin attribution, ordinary scout 2 and guard 4 coins, final boss zero, no breach coins or unattributed test-damage coin credit. Preview A damage +2/tier, B attack interval -1 tick/tier, C range +400mm/tier; base damage4, interval8 ticks, radius3600mm. All values provisional. No LOS obstacles, armor/shields/regeneration, aerial, status effects, wave bonus or permanent rewards yet. No permanent tower thresholds decided. New CI pending.
- [ ] Verify CI; add visual shots, selected targeting/stats/range, basic defenses. Permanent tier balancing still required.

- [x] Pass 5 UI follow-up: selected tower displays actual damage, attack interval/range, credited kills/damage/coins, five targeting modes and range ring; provisional damage/speed/range branch names. Bounded 24-node shot tracer pool shows actual attack events, visual-only. Native smoke tests real damage and visible shot. Added actual tower-driven 11-encounter tiny fixture proving final boss kills grant zero coins. New native CI pending; manual graphics and final balance unverified.
- [ ] Verify latest native CI; basic armor and other foundational defenses, LOS and aerial eligibility before scoped M03.03 acceptance. Permanent tower balancing remains open.

- [x] Pass 5 at e64fdb2752a9458a2da135b317c42b8d173b4e5f, run 46861728757: both platforms failed the actual-kills assertion. Base tower fired but fast scouts escaped range before sufficient hits. Corrected test to explicitly buy two damage tiers and use First targeting after the original paused/base-shot assertions; no weakening of kill/coin checks or base stat change. CI rerun required; previous pass NOT accepted.
- [x] M03.03 pass 2 core: provisional flat physical armor (minimum one damage), non-recharging shield absorption and overflow, per-enemy active-tick health regeneration capped at max, health-only breach damage, actual shield+HP damage attribution and no kill coins until defeated. Starter guard armor1/shield6; final guardian armor2/shield20/regen1 HP per second; scout unchanged. Existing raw ApplyDamage is test-only health reducer, not player-facing or attributed income. New helper and integrated defense fixtures; existing attack fixture corrected. All numerical values/mitigation order provisional. No aerial, LOS or other damage/status mechanics. Native CI pending.
- [ ] Verify both native platforms and defense visuals; LOS/aerial still open.

- [x] Pass 6 UI follow-up: independent blue shield bar on shielded enemies, visible depletion and armor band; real native guard attack fixture checks shield absorption and disappearing bar after shield exhaustion. No new permanent rewards, no final balance. Test-only plan configuration before scene entry, no player-facing damage or arbitrary plan controls. New native CI pending.
- [ ] Verify latest matrix and fix any failures before expanding line-of-sight/aerial mechanics.

- [x] Pass 6 verified at 5f4f5b64fbe16ff1cf140b8b5560b26d62a825da, Actions 46862288736: both native jobs and aggregate successful, 8,845 assertions/platform, 166 keys, 194 export files/platform, zero compiler warnings/errors, native attack/defense smoke, SQLite18 and MariaDB18.
- [x] M03.03 pass 3 core: authored solid obstacle footprint validation and placement collision; height-aware segment/box direct-fire LOS with closed edge contact; indirect bypass capability seam; three approved movement categories, ordinary flight follows path and advanced flight directly approaches HQ at configured speed. Ground-only and dual-purpose catalog eligibility; First/Last use actual remaining distance. Explicit dual-purpose preview test catalog not granted in starter run; aerial threats only exercised in fixtures until suitable loadout/progression content exists. Starter adds one provisional off-path solid obstacle. Geometry and attack fixtures; no final artwork, real permanent thresholds, mutual tower occlusion or complete terrain catalog. New CI pending.
- [ ] Verify geometry and native CI; add obstacle visibility and coverage preview; preserve pending tower-specific balancing.

- [x] Pass 7 UI follow-up: render authored obstacle meshes, ground-path sampled coverage markers (green clear/red obstructed) during valid placement and selected tower inspection, cached per location/range; flight positions and shot elevation follow core. Coverage samples are illustrative ground coverage, not a continuous visibility polygon or full aerial coverage. Correct fixture obstacle placement to remain outside route's protected width. Native smoke checks obstacle rendering and selected coverage. No live aerial waves or final tower unlock changes. Native CI pending.
- [ ] Verify latest native matrix; address failures, then continue foundational status effects and combat QC.

- [x] Pass 7 at eb781fc9235d8e58f79e97cb04abdc6302bf5f94, Actions 46863496175: both platforms failed test line1253 because tower footprint overlapped obstacle by 50mm, then test indexed empty tower list. Corrected fixture geometry, explicitly assert placement success; no relaxation of collision/LOS. Prior pass not accepted. New CI pending.
- [x] Pass 8 / M03.03 core: bounded strongest-only burn, poison, slow per kind; equal-strength refresh retains source/cadence, weaker ignored, distinct types coexist. Provisional durations 30 active ticks, damage pulses every10 ticks at 2 damage each, shield first, bypass physical armor; slow 30% capped50%, minimum movement1. Pulse before movement after regeneration, deterministic burn then poison, source damage/kill/coin attribution, no double reward; sold sources retain effects/run income but no live instance stats. Explicit test-only status tower catalog, not granted to starter loadout. No final status balancing or permanent thresholds. New regression fixtures and corrected obstacle test; CI pending.
- [ ] Verify native CI; finish combat QC, UI status cues and owner balancing before permanent unlock content.

- [x] Pass 8 visual follow-up: lazy status markers per enemy (orange burn, green poison, blue slow), hide on expiry, dispose with enemy; native test-only burn tower fixture verifies marker appears after real attack and expires after selling source. Starter preview remains unchanged in available tower types. No final visuals or player-facing status tower unlocks. New CI pending.
- [ ] Verify pass 8 full CI before consolidated combat QC and M03.04.


## Owner-approved SteamOS-first development policy — 2026-12-02

- Prefer the registered runner labels `[self-hosted, Linux, X64]` for all compatible game and asset development, compilation, exports and automated tests. SteamOS is Arch-based; use Bash, Python 3, user-local tools and rootless Podman, not Ubuntu apt, sudo, or read-only system partition modifications.
- Native Windows compilation/export/executable smoke stays on a Windows GitHub-hosted runner unless a compatible Windows runner becomes available. Linux hosted fallback is exceptional: only confirmed offline/unavailable or incompatible self-hosted execution. Use the native workflow manual `hosted_linux` input or temporary repository variable `TOWER_HOSTED_LINUX=true`; reset the variable after recovery. The ordinary token cannot query repository runner administration, and queued jobs do not automatically fail over. Do not treat an actual game test failure as a reason to bypass SteamOS.
- Hosted status-only reporting remains isolated from the personal runner's read-only token. It is a small control-plane job, not a Linux development/build job.
- Repository is currently public. Never run pull_request/pull_request_target, arbitrary forks or unreviewed branches on the persistent personal runner. Trusted main and the separately maintained assets/development branch only. Prefer private visibility or an isolated dedicated runner account/machine; do not change repository visibility without owner approval. No secrets, production DBs, signing credentials or elevated host privileges.
- Reuse the existing asset toolchain in `~/Applications/TowerToolchain` and `~/tower-build-cache`. Maintain separate fast-forward-only managed gameplay and asset checkouts; never overwrite personal work or auto-prune unrelated data. Keep gameplay on main and asset work on assets/development until explicitly integrated. See [docs/STEAMOS_RUNNER.md](docs/STEAMOS_RUNNER.md). This is a development-infrastructure revision, not a gameplay decision or modification of A–S decision IDs.

- [x] SteamOS-first routing and provisioning workflow implemented in main.
- [x] SteamOS game, workspace synchronization, PHP/PDO, MariaDB, SQLite and Windows checks passed in run 46934995403; final cleanup failed due to Podman storage inheriting disposable XDG data.
- [x] Asset Studio and Blender migration verified on SteamOS (46934912923, 46934912904).
- [x] Corrected persistent Podman storage, exact legacy cleanup and aggregate native workflow verified (46947696493 and 46948054824).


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


## M04.03 acceptance checkpoint — pass 16

Current detailed record: [M04 prototype acceptance](docs/M04_PROTOTYPE_ACCEPTANCE.md). Verified native diagnostic build d11bfe94, run 47034979990, both platforms; SteamOS 10,491 assertions, native recovery and export. Pass 16 contextual combat sidebar implementation pending native verification. Owner decision B-03/A (full survived ordinary-wave rewards including zero kills) verified. Local persistent Auto preference and controller reticle implemented and native tested. Open: physical SteamOS/Windows playtest, controller mappings/display usability, asset integration, independent tower-specific branch requirements and pacing, explicit M04 owner acceptance. No expansion into M05 yet.


## M04.03 playtest feedback — results screen

Owner confirmed SteamOS launch on 55894f6b (native run 47037855127 passed). Reported missing victory screen and very poor placeholder visuals. Terminal result screen implemented in pass 20; native CI pending. Art production and integration remain priority; keep M04 open until owner explicitly accepts the prototype.

- P1/P2 resource registry verified in 47045293572 (27 models/icons, 55 clips). Manufacturing descriptor groundwork in next pass: current workshop only; general competing recipe allocation, P1 resource/deposit migration and approved/provisional recipe table remain outstanding. No P1/P2 live content yet.

- Isolated competing-recipe batch planner added; verify deterministic fixtures and design full G-09 proportional redistribution/per-resource remainder handling before enabling new recipes. Windows descriptor build passed; SteamOS runner queued. No live economy changes.

- Proportional manufacturing fractional planning added, independent of live settlement. Verify and then implement durable whole-batch rounding of shares and explicit reserve/target constraints. Do not enable expansion recipes before allocation/save integration.

- Bounded carried manufacturing fairness credits and explicit input reserves implemented in isolated planner. Next verify native tests, add target-aware demand constraints and plan atomic save/online/offline integration; owner balance choices remain open.

- [ ] Replace temporary upgrade mesh markers with compact above-entity tier stars, using actual attained state, including restoration/upgrade/removal and readability checks. Confirm base/unupgraded and multi-branch display convention before implementation. Reuse each base model initially; defer tier-specific model variants (owner revision 2026-12-03, GAME_PLAN.md). No change to gameplay unlocks.

- Implemented initial tier stars for ordinary buildings and towers; provisional highest applied branch convention, base zero stars. Native smoke and manual visual review pending. HQ era stars deferred.

- [ ] Verify stationary tower foundation / aim_pivot attachment only on native P0 and primitive fallback; retain asset contract for P2+ models. Corrected tier-star smoke fixture in same pass. Manual visual review pending.

- Live workshop proportional batch allocation and durable schema-6 credits implemented, CI pending. Next verify real two-workshop contention, migrations, offline parity; then target-aware shared constraints and P1 content expansion. P4 assets not a dependency.

- First P1 Stone Processing Plant enabled with provisional recipe and material, real P1 asset/fallback, schema 7 historical inventory migration. Verify both native builds before extending resource/deposit catalog. Processed stone consumers, balance and power rules pending.

- Generic construction cost/refund UI and proportional target constraints implemented. Verify then design safe coal/oil deposit placement and saved-region migration; avoid overwriting existing occupied tiles. No economic value changes.

- Coal Mine and coal resource enabled with safe former-rock deposit migration; oil deposit present but pumping deferred until liquid storage. Schema 8 CI pending. Provisional extraction balance and locations subject to future world-generation design.

- Oil Pump and Liquid Storage Tank activated provisionally, oil separate from solid storage. Schema 9 native verification pending; refinery and electricity not yet implemented. Next smelter and recipe selection foundation.

- P1 Smelter active with provisional copper/iron recipes, one selected per facility, coal consumed at completion. Schema 10 migration and native smoke pending. Next generic recipe selection UI review and refinery/manufacturing chains; final balance and power deferred.

- Smelter run 47172762045 failed both bootstrap audits before compilation; remove the two retired recipe labels without weakening validation. Native schema-10 and smelter acceptance remain pending. See M04 prototype acceptance notes; do not advance content before green native QC.

- [x] Smelter localization repair and scoped schema-10/production verification: 47176385036 passed both native platforms, 10,757 assertions. Manufacturing recipe draft/Apply/reselection QC added in next pass; native verification pending before further facility activation.

- Manufacturing recipe UI run 47185149550 passed both platforms (10,757 core checks, actual dropdown/draft/apply smoke). Oil Refinery provisionally enabled with refined fuel, schema 11 migration and liquid capacity reuse; native CI pending. Manufacturing Plant and electricity remain open.

- Refinery run 47188178414 passed both platforms (10,785 core assertions, native refinery smoke and recovery). Manufacturing Plant provisionally activated with copper wire and iron plate, schema 12; native verification pending. Next consolidated industrial QC, then electricity preparation. Final costs, technology levels and component consumers remain open.

- Manufacturing Plant run 47189755086 passed both native platforms (10,808 assertions). Consolidated industrial mixed-chain test and bounded scrolling inventory committed; native verification pending. Next isolated electricity model and dispatch preparation, not yet live generation.

- Industrial QC 47191317905 passed both platforms (10,825 assertions; combined chain, inventory-scroll smoke, persistence). Isolated electricity capacity/efficiency foundation implemented; native verification pending. Next fuel dispatch, shared stock contention, powered work state and integration; no live generators yet.

- Electricity foundation 47197931965 passed both native platforms (10,861 assertions). Isolated fuel dispatch with exact debit/carry, shared stock and protected reserves added; native verification pending. Next industrial contention and integrated powered production state. No live generator definitions or save changes yet.

- Generator dispatch 47200763344 verified both platforms (10,910 assertions). Conservative shared industrial power admission implemented; native CI pending. Next reconcile actual powered work and batch completion, then persistent state and live generation. No final cross-class fuel priority or schema change.

- Shared power admission 47201703274 verified both platforms (10,946 assertions). Atomic isolated powered work/completion projection added; native CI pending. Next persistent state, contention/liveness QC and live integration. Existing industry remains unchanged.

- Atomic powered tick 47202847754 verified both platforms (10,986 assertions). Serializable isolated power carry checkpoint adapter and restart/contested completion tests added; native verification pending. Next reconcile actual scheduling with live due progress, then integrate durable generator/consumer definitions and save migration. No live save changes in this pass.

- Power carry checkpoint 47204667936 passed both native platforms (11,016 assertions). Legacy due work and actual contested completion cursor QC implemented; native verification pending. Next live minimal generator/downstream consumer integration with unpowered recovery and schema migration. Final allocation balance remains open.

- Electricity scheduling QC 47206539609 passed both platforms (11,110 assertions). First live Basic Generator + powered gears recipe, schema13, live save/offline tests and minimal power inspection implemented; native verification pending. Next generator asset integration, renewable supply, monitoring and full contention QC. Rates and priority provisional.

- Live electricity run 47209333090 passed both platforms (11,129 assertions). Add solar and refined-fuel oil generation and verified P4.01 catalog staging, native model/production smoke and schema14 mixed generation migration/parity tests; CI pending. Next power monitoring and offline stall optimization/QC. Provisional balancing remains open.

- Mixed generation 47237704377 failed both platforms because regression fixture lacked construction stock for solar after oil. Corrected earned-stock preparation, retained paid costs and added blackout progress/affordability assertions; native smoke refill added. Corrective workflow pending; monitoring remains gated.

- e353c473 corrective commit had no workflow registered at inspection. Fix live refinery-to-oil generation same-second fuel handoff, test explicit empty-tank boundary and subsequent recovery; retain stock-preparation fix. New native verification required before monitoring.

- Refined fuel timing run 47241234356 passed both platforms (11,166 assertions, verified P4 model integration). Electricity monitoring and actual-vs-projected telemetry added, native CI pending. Next offline stall optimization and consolidated power QC. No save/balance changes.

- Monitoring run 47246275276 passed both platforms (11,183 assertions). Stable blackout fast-forward and offline shortage reporting implemented; CI pending. Next consolidated power QC. Owner screenshots 2026-12-03 recorded in docs/PLAYTEST_VISUAL_REFERENCE_2026-12-03.md: build-menu overlap/icon clipping, HQ visual era, inventory readability and expedition overflow/terrain seams. Later design pass; no screenshot binaries in public repo.

- Offline optimization 47248690179 passed both platforms (11,205 assertions). Concurrent P7 visual run 47249074072 failed game compilation due to spawn portal local naming collisions; corrected in ExpeditionView without reverting visuals or altering gameplay. Native verification pending. Next consolidated electricity QC.

- [x] P7.09 corrected native workflow 47249846527 passed; owner visual verification still open. P7.10 scoped build-catalog fix: bounded focus-following scroll, fixed 24px icons, ellipsis with full tooltips, all four category smoke checks; native run 47250374996 passed. No gameplay changes.

## P9 — Complete game UI and inventory redesign (owner request, 2026-12-03)
- [ ] Dedicated later design/implementation pass, after prototype visual stabilization and coordinated P8 art direction. Do not start a full redesign during P7 functional fixes.
- [ ] Replace dashboard-like panels with coherent game-oriented settlement and expedition HUDs, world-first presentation, consistent icons, visual hierarchy, contextual actions and compact management surfaces. Preserve always-visible HQ health/coins/wave, existing building/tower functions and progression rules.
- [ ] Redesign inventory and resource presentation: readable resource icons, quantities/capacity, category navigation, tracked/pinned resources, production and power feedback, responsive scrolling; retain actual inventory semantics and save data.
- [ ] Design and review alternatives with owner before committing to theme/layout; validate desktop and Steam Deck 1280x800, mouse/keyboard/controller navigation, focus, readable localization, no overflow or obscured battlefield. Major art/UI direction and precise inventory interaction remain open decisions.

- Visual corrective run 47249846527 passed both platforms (11,205 assertions). Consolidated electricity QC adds live per-tick/cumulative conservation, order/relocation lifecycle and 120s split offline restart parity. Native CI pending. Next M04.03 acceptance review and recorded interaction-blocking UI issues; do not mark M05 accepted or final balance.

## P7.13 — Visual stabilization checkpoint
- [x] Lighting 47253957846 and foundation 47254582422 passed both platforms; 23 structures audited, 18 recessed. P7.01–P7.12 technical checks complete. Consolidated evidence and owner checklist: `docs/P7_CONSOLIDATED_VISUAL_REVIEW.md`.
- [ ] Owner physical playtest of latest build: settlement ground contact/lighting/grid/HQ, construction menu, expedition camera/path/reticle/muzzle. Capture current screenshots; report actual visual or interaction issues. No final visual approval or M04 acceptance inferred.
- [ ] Keep P8 art direction and P9 full UI/inventory redesign deferred until review and owner direction. Continue unrelated gameplay development independently.


## M04.03 — main-game continuation checkpoint
- [x] Consolidated live starter electricity automated QC: f2f6b249 tests carried unchanged into green descendant 3ad51168, workflow 47254582422, 11,830 assertions on each native platform; actual monitoring, persistence and forced termination recovery passed. Earlier cancelled 47253762701 superseded, not a failure requiring rerun. Scope only; M04 owner gate, final balance, cross-class allocation, sustained active performance and M05 remain open.
- [ ] Expedition sidebar overflow fix f03c54cf: bounded focus-following vertical scroll and fixed return/save footer, wrapping status/tower details. Native workflow 47255503225 pending; physically verify 1280x800, selected/unselected and active wave, mouse/controller focus and safe exit. No save/combat semantics changed. See docs/M04_PROTOTYPE_ACCEPTANCE.md.
- [ ] Next after green: review integrated M04 acceptance, remaining idle-grid/inventory readability and interaction blockers; do not duplicate P7.13 or begin P8/P9 without direction.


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


## SteamOS native crash containment and diagnosis — 2026-12-04
Run 47379247729 attempts 1 and 2, commit 70a2317d: both Linux jobs (145202567600, 145204930359) passed 38,429 core assertions and all regular native smoke launches; reproducibly crashed with signal 11/exit 139 at first persistence launch, after export. Windows passed. Runner uploaded logs and completed disposable cleanup both times; owner separately reports runner service crashing, host-side cause unverified. dev.sh disabled core dumps only within its child shell; direct exported native QA previously inherited the parent core limit. Set soft and hard core limits to zero across the Linux native workflow step and disable .NET minidumps, including crash recovery children. Add phase-specific exit/log tail, bounded timeout kill grace, RAM/disk/cgroup snapshots and flushed managed persistence startup traces (no save contents). Keep all original checks and failure codes; no retry masking, no elevated permissions or deletion of host crash data, no hosted fallback. No claim that signal 11 or runner service cause is fixed until fresh validation and host status. If runner actually offline, owner may need to restart its existing service and inspect journal/OOM/disk; connector cannot control the host service. Hold feature development pending green. All outstanding TODOs retained.


## M05.01 pass 12 — compact beneficial event HUD
Run 47380700525 on f0e40137 succeeded on self-hosted SteamOS and Windows: 38,429 core assertions, regular smoke, seed/resume/backup recovery, forced-termination recovery and cleanup. The earlier native finalizer crash did not reproduce; crash containment and tracing remain, root cause unproven. Add passive green event status in existing settlement HUD only while active, extraction percentage and mm:ss remaining, refreshed on every industrial second (even when no inventory credit), initial restored state and expedition return. Hidden with settlement HUD during battle and cleared at expiry. No claim, upcoming countdown, popup, reward or save change. Native disposable fixture exercises pre-boundary, start, second-by-second countdown, read-only refresh, hidden parent, last second and expiry; no real-time waits or personal saves. Event timing/balance provisional, physical layout review and broader P9 redesign remain open. Native verification pending. Next consolidated M05.01 QC. Preserve all outstanding TODOs.


## M05.01 pass 13 — consolidated earned territory/event quality control
Run 47383693921 on c0fa8c40 passed both platforms, 38,429 SteamOS core assertions, four TOWER_SETTLEMENT_EVENT_UI_OK native launches, crash recovery and cleanup; second consecutive green following containment. Add independent real earned campaign QC combining ordinary and victory-gated special purchases, deterministic 126% iron richness and automatic favorable extraction (24 work seconds in 20 elapsed), exact material and fractional carry, event checkpoint/reload, same-deposit relocation retains carry, different central deposit relocation resets carry and restores 100% rate, split offline parity through expiry and caps, and no XP/keys/gold/gem issuance. Final checkpoint exact. No new balance, save or production rules. Native verification pending. If green, record scoped M05.01 prototype acceptance and enter M05.02 raw/refined/component progression audit, retaining wider world generation, P8/P9, physical visual/controller review, trusted discovery and all other TODOs. Finalizer root cause remains unproven; keep diagnostics, no additional runner maintenance.


## M05.01 pass 14 — QC fixture correction and core abort containment
Run 47384776667 failed at the same assertion on Windows (exit 1) and SteamOS (exit 134/SIGABRT), before the native Godot phase: combined twenty-second iron yield expected seven, actual six. Starting iron capacity is six; ordinary extraction correctly capped output. Fix independent earned campaign fixture by purchasing a raw warehouse with normal materials before the event, assert capacity 18 and adequate headroom, retain exact 7 units plus 56 hundredths and subsequent full-storage assertion. No production rule or balancing change. Linux core checks now inherit zero soft/hard core limits and disabled .NET minidump generation, just like native QA, with a logged core limit. Preserve failing exit codes and all assertions; no retries, no deletion of host dump files, no test suppression. Runner completed cleanup and uploaded logs; owner's separately reported host service crash is unverified by CI logs. Earlier native finalizer crash not conclusively resolved. Native validation pending. Hold M05.02 until green. All outstanding TODOs retained.


## M05.02 pass 1 — scoped M05.01 closure and industrial dependency audit
Run 47385264661 on 0f661f57 passed both native platforms, 38,460 SteamOS core assertions, TOWER_M05_TERRITORY_EVENT_QC_OK, core dump limit 0, forced-termination recovery and clean runner cleanup. Scoped M05.01 prototype acceptance: territory, placement, purchase warning, stable richness, blended existing biomes, beneficial events, durable offline parity and native HUD. No broader world generation, physical visual/controller approval, final costs or trusted discovery issuance inferred. Enter M05.02 under existing owner approval. Current 17 facilities, six extraction types, eight recipes, 14 non-expedition materials and existing two purchased nodes are provisional. Add read-only compiled dependency tree for all ordinary materials: explicit producer, per-batch quantities, work, power, HQ minimum, raw leaves, cycle detection, unknown/zero/nonindustrial source rejection. One producer per material is current catalog assumption, not permanent design. Tests validate full catalog and gear/fuel chains and construction ingredient sources; no new recipe, economy, save or UI changes. This is a recipe graph audit, not proof of construction/power/storage reachability; next validate whole-chain buildability then expose contextual dependency inspection and purchased node effects. G-10 efficiency research and final G-11 unlock progression remain open. Native validation pending, retain runner diagnostics and all outstanding TODOs.


## M05.02 pass 2 — native finalizer resource-lifetime hardening
Run 47386897097 on 5f4dc1bc: Windows passed, SteamOS core passed 38,518 assertions, native smoke passed; persistence seed failed exit 139 after seed-expedition-ready, before success marker. ~5 GiB available RAM and 36 GiB disk; cleanup completed. Earlier kernel logs showed .NET Finalizer thread native segfaults. Target plausible lifetime/churn contributors without changing gameplay or graphics: use deterministic disposal of temporary SurfaceTool and icon source Image, traverse scene nodes by GetChildCount/GetChild rather than allocating native-backed GetChildren arrays, dispose transient Node.Name StringName wrappers after comparison. Do not dispose shared assets, scene nodes, cached resources or suppress finalizers globally. Add detailed flushed seed placement/wave/save-exit traces. Upstream Godot issues 106494, 125198 describe related finalizer/native-call races; not proof of same fault. Core limits retained; piped host crash collectors may still run despite ulimit, host-level configuration not changed. Root cause and host runner service status remain unverified; no test bypass or blind retry, validation pending. Hold feature changes until green and retain all TODOs.

## M05.02 pass 3 — fresh-settlement industrial reachability and managed failure containment
Run 47387492754 on 31cd3134 passed both native platforms; actual steamdeck runner recorded 38,518 assertions, all seed/resume/recover phases exited 0, forced termination recovery and disposable cleanup passed. Owner journal: core checks SIGABRT at 12:14:27 and native .NET Finalizer SIGSEGV in libc at 12:26:51 Winnipeg time, before the 12:29 commit; no direct runner-service crash or OOM kill shown. DrKonqi may still receive piped crash notifications despite core limits. One successful run is not proof of native root-cause resolution. Add top-level managed test exception boundary: log full exception, exit 1, never mark failed assertions successful; does not catch or mask native signals. Resume scoped M05.02 with one bounded fresh HQ1 legal construction/production witness for all 17 facilities, all eight recipes, six extraction sites, all three generators, oil storage gating, blackout, paid power, exact construction charges and bounded inventory. No grants, edited saves, progression, economy, graphics, CI runner routing or gameplay rules changed. Current all-at-HQ1 reachability is provisional, not final G-11 balancing approval. Native validation pending; next contextual dependency inspection/purchased node effects after green. Retain prior crash diagnostics and outstanding TODOs.

## M05.02 pass 4 — contextual production dependency inspection
Run 47388698969 on b3ad3288 passed both native build jobs, with actual SteamOS 38,653 assertions, TOWER_M05_INDUSTRIAL_REACHABILITY_OK facilities=17 recipes=8 power=80, ordinary native exit 0, forced recovery and cleanup. Second consecutive SteamOS success after finalizer mitigation; native root cause still not proven fixed. Add optional read-only Production chain button for selected manufacturing facilities, bounded dialog, selected draft recipe (before Apply), recursively localized material and source facility, per-batch quantities, stock/capacity, installed facility count, minimum HQ, authored work/interval and required recipe power. Snapshot on explicit open, not a per-frame native allocation or economy projection. Explain that construction, storage and fuel are separate; count does not promise a producer is ready. Native smoke asserts actual copper and iron draft dialog content, unchanged fingerprint, gear multi-hop/power display, no stale open after deselection. No economy, graphics, save or unlock changes; final G-10/G-11 balancing and physical visual/controller review remain open. Native validation pending; next purchased-node effect inspection. All prior TODOs and crash diagnostics retained.

## M05.02 pass 5 — individual facility upgrade effect inspection
Run 47389261666 on f358c35f passed both native jobs and aggregate, SteamOS 38,653 assertions, TOWER_INDUSTRIAL_DEPENDENCY_UI_OK across editor/export smoke, native ordinary exits 0, forced recovery and cleanup. Third consecutive successful SteamOS native run since lifetime mitigation; root cause not conclusively established. Add pure nominal current/next effect descriptor for extraction, manufacturing, warehouse contribution and installed generation, derived from existing reducer functions. Show actual current -> next effect, owned/required costs, completion and lock state, explain nominal versus delivered output; no new upgrade mechanics or balance values. Guard ordinary upgrade button against hidden/disabled/stale selection and management lock. Extend fresh legal settlement witness after initial reachability to purchase first node on all 17 facilities with exact debits, compare effect, storage and installed generation, verify second remains HQ-gated and rejected atomically; complete-node preview only synthetic descriptor, not a grant. Native UI smoke checks workshop before/after preview, other effect formatting and hidden purchase rejection. Current existing HQ gate and two-node policy preserved; G-10/G-11 final design and physical visual/controller review remain outstanding. Native validation pending. All outstanding TODOs and crash diagnostics retained.

## M05.02 pass 6 — conservative facility-local efficiency calculation seam
Run 47390163730 on 978da70f passed both native jobs and aggregate, SteamOS 38,855 assertions, TOWER_M05_INDUSTRIAL_UPGRADE_EFFECTS_OK facilities=17, TOWER_INDUSTRIAL_UPGRADE_UI_OK, ordinary native exit 0, forced recovery and cleanup. Fourth consecutive successful SteamOS run after native-lifetime mitigation; root cause not conclusively resolved. G-10/N-03/N-06 require individual dedicated efficiency research, not shared building-type benefits or automatic displayed-level discounts. Add isolated explicit hypothetical material and power savings basis-point projection for authored facility/recipe pairs. Conservative integer ceiling with positive ingredient and powered demand floors; one-unit inputs cannot be reduced by this spike, fractional accounting/rounding, caps and balance remain open. Zero research returns original recipe, speed/work, output, HQ gate and graph edges unchanged; no new cycles. Tests cover all eight recipes, invalid rates, overflow, neutral parity, mixed-instance batch allocation and power admission using projected costs. No live discounts, purchase grants, persisted research, UI or gameplay rule changes. Future integration must bind authored independently purchased branches to each facility and atomically persist/validate effects across save, online/offline, demolition and relocation; verify allocator and anti-arbitrage behavior before enabling. No final coefficient or branch cost selected. Native validation pending; all prior TODOs retained.

## M05.02 pass 7 — paid facility-local electricity research and durable ownership
Run 47397080674 on 68cbe19f passed both native jobs and aggregate; SteamOS 39,048 assertions, TOWER_M05_EFFICIENCY_FOUNDATION_OK, all ordinary native phases exit 0, forced recovery and cleanup. Fifth consecutive green SteamOS native run; root cause not proven resolved. Implement first separate manufacturing power research branch for facilities with authored powered recipes (currently manufacturing plant), provisional T1/T2 reductions 10%/20% and existing node costs (3 wood/2 stone, 6 wood/4 stone). These are temporary development coefficients, not final balancing. HQ tier, payment, starting access and expedition lock enforced; power research never increases speed or discounts material. Individual instance state retained on relocation, new buildings inherit none, demolition refund includes actual paid nodes, displayed level sums both branches. Active recipe uses purchased power reduction across existing planner/online/offline; previously earned work retained, no refund of power already spent. Schema 18/rules v22 migrate older saves with zero research and reject old schema nonzero ownership; validate facility and HQ tier. Core API and tests only for purchases; no player-facing purchase button yet, no material research until rounding/accounting designed. Native validation pending. Next expose contextual branch controls and verify migration rejection with dedicated fixtures. Retain all outstanding TODOs and crash diagnostics.

## M05.02 pass 8 — electricity research contextual purchase UI
Run 47399378648 on 09369108 passed both native jobs and aggregate, SteamOS 39,077 assertions, TOWER_M05_POWER_RESEARCH_OK, all ordinary native phases exit 0, forced recovery and cleanup. Sixth consecutive green SteamOS native run; root cause not proven resolved. Expose independent processing speed / electricity efficiency branch selector only for facilities with powered recipes, use existing expanded upgrade panel and guarded purchase button, show current and next savings, owned/required cost and HQ lock. Reset selected branch on building change. Display level remains total purchased nodes; world star marker represents highest purchased branch tier (not sum), including restoration and immediate purchase. Reuse validated industrial native fixture for UI smoke: hidden and locked purchase rejection, real payment, power demand display, star and selection reset. Add checksummed schema17 zero research migration and rejection of old schema nonzero and invalid schema18 tier states. No new coefficients, graphics settings or save schema changes. Material efficiency and G-11 final progression remain open. Physical visual/controller review and new native validation pending. Retain outstanding TODOs.

## M05.02 pass 9 — cumulative prepaid material accounting foundation
Run 47406045675 on a20bd591 passed both native jobs and aggregate; SteamOS 39,083 assertions, TOWER_POWER_RESEARCH_UI_OK across native smoke, ordinary native exits 0, forced recovery and cleanup. Seventh consecutive green SteamOS native run since resource-lifetime mitigation; original root cause remains unconfirmed. Introduce isolated facility/recipe/rate accounting epoch; cumulative ceiling of discounted ingredient costs minus prior cumulative ceiling produces exact whole-unit incremental debits with positive total effective material cost. A first completion always pays, every prefix is fully prepaid, a subsequent zero-debit ingredient may only be backed by previous paid rounding surplus. Temporary test cap 20%, no finalized coefficient. Epoch changes forfeit old rounding surplus rather than issue refunds; ownership, completion and durable epoch validation must precede live integration. Tests span all eight recipes, four rates, 100 prefixes each, identity mismatch, overflow, blocked stock/storage, ten gear material exchanges paying nine plates and neutral parity. Test exchanges use isolated fixture stock, not gameplay grants. Current whole-batch planner requires positive nonempty ingredient lists; no zero-debit quote is passed to it in this pass. Next design validated prepaid admission and atomic commit of stock plus epoch for selected actual completions, with power, order switching, research, save, demolition, relocation and offline parity. No player material research, save changes, graphics changes or live economy changes. G-10/G-11 remain open; native validation pending. Retain all outstanding TODOs.

## M05.02 pass 10 — prepaid material admission and actual completion seam
Run 47408304480 on 8c9c5571 passed both native jobs and aggregate; SteamOS 47,336 assertions, TOWER_M05_MATERIAL_ACCOUNTING_OK, ordinary native exits 0, forced recovery and cleanup. Eighth consecutive green SteamOS native run; original root cause remains unconfirmed. Extend existing whole-batch demand with optional facility-owned accounting epoch, validate authored material recipe identity and derive actual incremental debits without allowing arbitrary empty-input recipes. Use quoted inputs consistently in proportional constraints, reserves, selection, projected exchanges, fuel protection and powered completion. Return next epochs only for selected actual material-only completions or genuinely completed powered work; hypothetical power admission discards material-only next epochs. Zero-debit prepaid input is not a bypass of storage, target orders, power or work. Add mixed paid/prepaid, storage/target/pause, owner/recipe rejection, blackout/partial power and completion tests; test epoch fixture is hypothetical, not a grant. Live session still supplies no epochs; durable purchase/ownership, bounded save validation and atomic reducer integration remain next. No live research coefficients, save schema or graphics changes. Native validation pending; retain outstanding TODOs.

## M05.02 pass 11 — live facility-local material research and durable prepaid epoch
Run 47410588620 on 4269d4a1 passed both native jobs and aggregate; SteamOS 47,349 assertions, TOWER_M05_PREPAID_ALLOCATION_OK, all ordinary native phases exit 0, forced recovery and cleanup. Ninth consecutive green SteamOS native run since lifetime mitigation; original root cause not proven resolved. Add paid independent material research T1/T2 (provisional 10%/20% and existing node costs), HQ and management gates, actual next debit in readiness and both live production phases, epoch advancement only on actual output. Persist purchased nodes and epoch completion count on the building record; validate count <= lifetime output, zero without research, supported facility and HQ tier. Same recipe order replacement/pause and relocation retain paid rounding; recipe or rate change forfeits remainder without refund. Include researched costs in demolition refund and derived display level, highest branch in star markers. Schema 19/rules v23 migrate older saves with zero material research and reject future nonzero claims in old schemas. Tests buy research with earned resources and complete five planks plus ten gears for nine plates, save/reload before prepaid gear and compare online/offline, reject impossible count and reset epoch on recipe change. Core purchase API only: contextual material purchase UI, explicit prepaid/draft cost display and further schema19 invalid-state fixtures remain next. No graphics changes. Research values provisional; native validation pending; retain outstanding TODOs.

## M05.02 pass 12 — material research contextual controls and cost presentation
Run 47448480445 on a996e9a7 passed both native jobs and aggregate; SteamOS 47,428 assertions, TOWER_M05_LIVE_MATERIAL_RESEARCH_OK, ordinary native phases exit 0, forced recovery and cleanup. Tenth consecutive green SteamOS native run since lifetime mitigation; original root cause remains unconfirmed. Expose existing independent material research purchases in contextual manufacturing upgrade selector; power branch disabled on unpowered-only facilities, branch reset on selection changes. Show current/next average savings, costs and eligibility, immediate derived level and highest branch star, exact next ingredient debit or prepaid text, draft recipe fresh epoch and effective power, label dependency tree as base recipe requirements. No changes to research values, graphics, or save schema. Reuse earned native plant fixture for actual UI material purchase, hidden/locked rejection, independent power ownership, cost text, draft nonmutation and unpowered facility branch checks. Add checksummed legacy schema18 zero-material migration and invalid schema19 negative, excessive, unowned, HQ-gated epoch/tier rejection tests. Physical visual/controller review and native validation pending. Next review G-10 acceptance, remaining provisional G-11 unlock pacing and industrial monitoring milestone. Retain all outstanding TODOs.

## M05.02 pass 13 / M05.03 preparatory work — generator fuel-efficiency ownership
Run 47449081453 on 12ab57ab passed both native jobs and aggregate, SteamOS 47,436 assertions, TOWER_M05_LIVE_MATERIAL_RESEARCH_OK, TOWER_MATERIAL_RESEARCH_UI_OK across native smoke, ordinary native exits 0, forced recovery and cleanup. Eleventh consecutive green SteamOS native run since lifetime mitigation; original crash root cause remains unconfirmed. Scoped M05.02 review: G-10 manufacturing speed, material and electricity research, individual paid nodes, persistence, UI and offline equivalence validated at prototype scale. G-11 dependency graph and legal fresh HQ1 reachability validated for all current 17 facilities and eight recipes, but every current recipe/facility is still available at HQ1; staged unlock pacing and final catalog/costs remain open, not a full G-11 closure. Continue bounded M05.03 preparatory implementation rather than claim final M05.02 signoff or skip M05.03 into monitoring. G-06 missing independent fuel-efficiency branch: add paid fuel generator research T1/T2 with provisional +10%/+20% usable output per future fuel unit (not identical percentage fuel-cost reductions), existing node costs and HQ/management gates. Existing absolute prepaid fuel credit unchanged when yield increases, update checkpoint rate identity atomically; capacity/renewable priority unchanged. Persist instance ownership, validate supported generator and tier, include refund/display level/star semantics, schema20/rules v24 migrate prior schemas with zero fuel nodes and reject old-schema nonzero claims. Core API only; UI purchase control and dedicated malformed save fixtures next. Add legal purchase witness with nonzero paid fuel credit, no cross-instance inheritance, exact debit, lock, save/load, online/offline and renewable priority. No graphics settings or final balancing changes. Native validation pending. G-11 progression balancing, broader M05.03 QC, physical visual/controller review and M05.04 monitoring remain open.

## M05.03 preparatory development pass 14 — generator fuel research UI and save validation
Run 47449708085 on 1b4d1477 passed both native jobs and aggregate; SteamOS 47,461 assertions, TOWER_M05_FUEL_RESEARCH_OK, all ordinary native exits 0, forced recovery and cleanup. Twelfth consecutive green SteamOS native run since lifetime mitigation; original cause remains unconfirmed. Expose contextual generation capacity and fuel-efficiency branches for fuel-powered generators, disable incompatible choices and hide branch selector for renewable-only generation. Show effective current/next output per fuel unit, cost, HQ eligibility and no retroactive change to prepaid fuel; purchase updates building star, inventory and selected stats through the existing guarded interface. Reuse native industrial fixture for actual paid fuel research, hidden/locked rejection, independent capacity, stat refresh and solar exclusion. Add schema19 zero-fuel-research migration with existing credit, malformed schema20 ownership/rate/credit rejection and old schema future research rejection. No graphics, save schema or balancing changes. Native validation and physical visual/controller review pending. G-11 staged unlocks and broader M05.03 QC remain open. Next audit combined material/power contention and begin read-only industrial monitoring/actual flow foundation without claiming milestone completion.

## M05.03 preparatory pass 15 — combined allocation QC and actual industrial flow telemetry
Run 47451873410 on 123e742f passed both native jobs and aggregate; SteamOS 47,469 assertions, TOWER_FUEL_RESEARCH_UI_OK across native smoke, ordinary native exits 0, forced recovery and cleanup. Thirteenth consecutive green SteamOS native run since lifetime mitigation; original root cause remains unconfirmed. Add combined material-prepayment, scarce plate allocation, researched power demand, proportional half supply, renewable-first dispatch and researched fuel conservation fixture. Begin G-12 monitoring foundation with transient per-completed-industrial-second gross material production/consumption and net flow. Capture actual extraction gains, selected ordinary and completed powered recipes' actual ingredient debits and output, and generator fuel debits; reconcile independently against immutable opening/closing inventory. Exclude management, construction, research, refunds and rewards; include simultaneous production and consumption even at zero net. No telemetry save or fingerprint changes, unknown after restoration or skipped offline tail. Legal industrial fixture verifies measured flow, actual researched debits, fuel inclusion, stock conservation and active/offline parity. No dashboard or offline aggregate totals yet; benchmark telemetry overhead and add bounded rolling averages, offline gross totals, bottleneck classification and UI in later passes. Native validation pending. G-11 staged unlock balancing and physical interface review remain open. No graphics, research rates or save schema changes; no final milestone closure claimed.

## M05.03 preparatory pass 16 — rolling industrial statistics and offline gross totals
Run 47454974667 on ed493bc0 passed both native jobs and aggregate; SteamOS 48,037 assertions, TOWER_M05_INDUSTRIAL_FLOW_OK and TOWER_M05_COMBINED_RESEARCH_ALLOCATION_OK, ordinary native exits 0, forced recovery and cleanup. Fourteenth consecutive green SteamOS native run since lifetime mitigation; original root cause remains unconfirmed. Existing industrial benchmarks passed: mixed-generation 3600s simulated 34/skipped 3566, 3.329ms offline; stable blackout 3600s entirely skipped, 0.169ms offline (single run, not a controlled comparison). Add bounded trailing 60-industrial-second gross flow window, actual observed duration on startup, incrementally accumulated production and consumption and expiry; proven idle offline intervals advance observed time without per-second iteration. Offline report now returns exact gross material flows alongside net stock change and shortage duration, excluding management costs and rewards. No telemetry persistence or fingerprint changes. Tests reconstruct totals from individual online ticks, verify offline split parity, zero-duration behavior, partial and full trailing windows, and expiration after long idle catch-up. Dashboard, bottleneck classification, nominal rates, conditional reserve estimates and offline report presentation remain next. No graphics, balancing or schema changes; native validation pending. Staged unlock balancing and physical controller/visual review remain open.

## M05.03 preparatory pass 17 — read-only industry monitoring snapshot
Run 47457669758 on 9cc9c9fd passed both native jobs and aggregate; SteamOS 48,044 assertions, TOWER_M05_INDUSTRIAL_FLOW_OK, ordinary native exits 0, forced recovery and cleanup. Fifteenth consecutive green SteamOS native run since lifetime mitigation; original cause remains unconfirmed. Existing industrial benchmarks passed (mixed-generation 3600 seconds offline 3.053ms; stable blackout 0.144ms, single-run samples). Add on-demand read-only InspectIndustry snapshot: physical stock/capacity, configured nominal extraction and active-order manufacturing rates including paid speed/material research and deposit richness, observed gross per-minute rates from actual observed duration, conditional time to fill/deplete only after full 60-second window and nonzero net rate. Nominal recipe consumption excludes demand-led generator fuel; actual consumption includes it. Classify locally blocked/idle/paused/completed/target orders, storage providers, powered current-stock shared admission constraints and grid shortages, fuel-starved generators; show requested power, projected per-fuel-generator dispatch, installed capacity and separate last actual power tick. Current-stock projection is not guaranteed next-tick admission; ordinary shared contention and per-renewable-plant dispatch are not claimed. No mutation, automatic recommendations/actions, schema, balancing or graphics changes. Add legal fixture tests for unknown versus measured idle, blackout/half supply, exact missing ingredient, nominal researched demand and fingerprint stability. Native validation pending. Next expose bounded scrollable dashboard and offline gross report, then improve diagnostics/recommendations; G-11 staged unlock balancing and physical visual/controller review remain open.

## M05.03 preparatory pass 18 — industry statistics dashboard and offline report
Run 47459483888 on 67153424 passed both native jobs and aggregate; SteamOS 48,057 assertions, TOWER_M05_INDUSTRIAL_MONITOR_OK, native phases exit 0, forced recovery and cleanup. Sixteenth consecutive green SteamOS native run since lifetime mitigation; original cause remains unconfirmed. Replace existing Statistics popup with bounded scrollable snapshot tabs (Overview, Resources, Facilities, Lifetime); preserve existing lifetime output; on-demand refresh, current projection versus actual power, observed duration, actual gross/net per minute, nominal recipe demand, conditional storage estimates, facility conditions and exact missing inputs. Reuse existing HUD button; guard opening during management lock/movement and hide on expedition entry. Expand offline summary with localized gross production/consumption and net including zero-net activity, full storage and shortage duration; bounded scrolling. Native smoke checks opening, tabs, explicit refresh, hidden refresh rejection, nonmutation and formatted zero-net offline fixture. No per-tick monitor refresh, automatic spending/actions, graphics, balancing or save schema changes. Native validation and physical controller/visual review pending. Next informational recommendations and ordinary shared allocation diagnostics; staged HQ unlock balancing, optional transport and full milestone closure remain open.

## Pass 19 — isolated dashboard compilation correction
Run 47462895380 on dfba7a91 failed Linux and Windows native game compilation (CS0103, Main.cs lines 2669–2670, three unqualified Array.Empty calls in the new offline report UI fixture). Both core runs passed 48,057 assertions and SteamOS cleanup succeeded. No native runtime test reached, so this is not evidence of recurrence of the earlier intermittent SteamOS crash. Last confirmed native success remains 47459483888 (sixteen consecutive green native runs before this compile failure). Qualify the three fixture calls with System.Array, consistent with Main.cs explicit namespace style. Keep fix isolated; require successful native dashboard and offline report smoke before adding recommendations or changing allocation diagnostics. No simulation, UI behavior, graphics, save format or balancing changes. Validation pending.

## Pass 20 — industrial advice and ordinary shared allocation diagnostics
Run 47465886437 on 10222037 passed both native jobs and aggregate; SteamOS 48,057 assertions, TOWER_INDUSTRIAL_MONITOR_UI_OK across native smoke, normal native exits 0, forced recovery and cleanup. Dashboard compilation correction validated; seventeen consecutive executed native runtime runs successful, with intervening compile-only failure, original SteamOS crash root cause remains unconfirmed. Add ordinary due-batch current-stock projection using existing planner, reserve constraints and fairness ledger without mutating stock or cursor; distinguish deferred shared input/output/target capacity from locally ready conditions. Projection does not include future extraction or unpowered/powered handoff, not a guaranteed next-tick outcome. Add grouped deterministic informational advice for missing inputs, full storage, protected starter reserve, competing orders, power and fuel constraints, with affected facility counts. No automatic construction, spending or recipe changes, no eligibility/affordability promises. Add fifth Advice tab to existing bounded dashboard and native refresh/nonmutation checks. Extend legal HQ2 two-workshop contention fixture and missing-input/blackout/idle diagnostics. Native validation pending. No save schema, graphics, balancing or gameplay reducer changes. Next review M05.03/04 residual acceptance, optional transport and staged HQ unlock pacing; physical visual/controller review remains open.

## Pass 21 — optional transport topology foundation and milestone review
Run 47467684969 on 235aff41 passed both native jobs and aggregate; SteamOS 48,067 assertions, TOWER_INDUSTRIAL_MONITOR_UI_OK across native smoke, normal native exits 0, forced recovery and cleanup. Eighteen successful executed native runtime runs since crash mitigation with an intervening compile-only failure; original root cause remains unconfirmed. Scoped G-04–09 shared power, renewable-first fuel dispatch, generator research, no battery mechanic, deterministic batch allocation and parity verified at prototype scale. G-12 snapshot dashboard, gross/net reports, estimates and advice verified at prototype scale. No claim of full milestone closure: G-11/N-09 staged unlocks remain pending, and full balancing/physical interface review remain open. Begin D-09/N-11 optional roads with pure read-only topology preview: one-cell proposed roads, legal suitable owned land, no collision with existing buildings, deduplicated cells, orthogonal connection to any edge of existing HQ footprint, deterministic flood fill and eligible extraction/manufacturing neighbor flags. Invalid layouts fail closed; disconnected roads and unconnected production remain permitted. Legal fixture covers branched and disconnected routes, disconnection, duplicate/reversed order, invalid terrain/ownership/occupancy, diagonal exclusion and fingerprint nonmutation. No live construction, occupancy reservation, save schema, actual production bonus, vehicles, costs or graphics changes yet. HQ-root connectivity and eligibility are provisional implementation choices, not finalized balance. Native validation pending. Next paid road placement/removal persistence and integration with placement, followed by contextual presentation and capped nonstacking bonuses; no mandatory delivery routing.

## Pass 22 — paid road placement, removal and durable occupancy
Run 47468904436 on c4522b39 passed both native jobs and aggregate; SteamOS 48,076 assertions, TOWER_M05_TRANSPORT_TOPOLOGY_OK, ordinary native exits 0, forced recovery and cleanup. Nineteen successful executed native runtime runs since crash mitigation (intervening compile-only failure); original crash cause remains unconfirmed. Add settlement-owned one-cell road set, paid placement with provisional cost 1 wood + 1 stone, suitable owned terrain, no occupied or duplicate cells, protected starting-access reserve, expedition management lock, removal with no refund provisionally. Roads block ordinary building placement/relocation, do not occupy building count allowances; inspect installed network separately from hypothetical preview. No bonus, mandatory routing or production reducer changes. Save schema 21 / rules v25 stores sorted road cells, includes them in fingerprint; migrate schemas through 20 with empty road set only, reject duplicates, illegal terrain and building overlaps, future roads in historical schemas. Extend old migration fixtures and actual paid road construction/removal/collision/lock/roundtrip tests. No UI/visual road construction yet, no vehicle animation; cost and no-refund decision provisional, not owner-approved final balance. Native validation pending. Next contextual road placement and rendering, then capped nonstacking optional bonuses and offline parity. Staged unlocks and full balance remain open.

## Pass 23 — optional road construction interface and lightweight visual
Run 47473130268 on dcecb3df passed both native jobs and aggregate; SteamOS 48,095 assertions, TOWER_M05_ROAD_PERSISTENCE_OK, native exits 0, forced recovery and cleanup. Twenty successful executed native runtime runs since crash mitigation (intervening compile-only failure); original cause remains unconfirmed. Add Transport build category with Basic road card, existing single-cell build selection, actual resource cost, placement and affordability checks; use dedicated road build dispatch without adding pseudo-buildings to the industrial catalog. Render installed/restored road cells using shared primitive mesh/material, flat earth color and disabled shadows; remove corresponding node on successful removal. Context inspection shows HQ-connected versus disconnected status, with confirmed removal in inspection mode only and expected-tile/expedition guards. Native smoke exercises actual catalog build, exact debit, occupied duplicate rejection, contextual removal and render counts. No bonuses, vehicle animation, new asset dependencies, save schema or graphics configuration changes. Native validation and physical visual/controller review pending. Next capped nonstacking optional production benefit with exact accounting and active/offline parity. Staged unlocks/final balance remain open.

## Pass 24 — isolate Godot Mono shutdown abort
Run 47475279785 on 88d0e0b1: Windows passed; SteamOS core 48,095 assertions, TOWER_ROAD_UI_OK and TOWER_BOOTSTRAP_SMOKE_OK reached, then Linux headless Godot smoke aborted at _instance_binding_free_callback (modules/mono/csharp_script.cpp:1220), csharp_lang && !csharp_lang->script_bindings.is_empty(), followed by leaked BoxMesh/StandardMaterial3D/ArrayMesh references. Owner SteamOS logs Dec 4 22:49:38 CST: Godot PID 654653 SIGABRT, core limit suppressed full dump; SteamOS handler reported .NET Finalizer minidump, runner remained active, kernel search no OOM/GPU reset/segfault. RAM available 4.9 GiB, /home 36 GiB free. Not evidence of road logic failure; exact lifetime trigger unknown. Isolate successful smoke-only shutdown experiment: pause simulation, allow detached QueueFree nodes two process frames to drain, clear main save-exit delegate and queue root scene release, let additional frames complete before collecting unreachable managed wrappers and waiting for finalizers while C# engine still active. Distinct shutdown markers identify whether failure precedes scene release, managed finalizer drain or engine exit. Do not skip assertions, suppress errors, force exit, alter real save/exit path or modify SteamOS settings. Windows/native persistence and ordinary smoke regression still required. Root-cause correction not claimed; further investigation if failure persists. Defer transport bonus work until native gate passes.

## Pass 25 — optional extraction road benefit
Run 47475864626 on 60cc1c41 passed both platforms; SteamOS 48,095 assertions, road UI and all three staged smoke shutdown markers in four executions, ordinary native exits 0, recovery and temp cleanup; no recorded leaked unsafe refs in Linux log. First clean run after the latest Godot Mono shutdown abort, not proof of permanent resolution. Resume limited D-09/N-11 production work: connected extractors receive provisional +10% of base output per productive cycle, additive with independent deposit richness; adjacent road cells do not stack, unconnected extractors remain functional, no routing requirement. Derive cached HQ-connected road set, invalidate on build/removal, evaluate current facility position. Separate fractional road carry, exact integer credit, no accrual when storage full, never bank blocked whole units; carry remains earned across relocation/disconnection. Save schema 22/rules v26 persists carry; migrate through schema 21 with zero carry and existing roads preserved, validate range/multiple and extractor-only ownership. Nominal resource rate includes active road benefit, contextual extractor stats show bonus. Tests exercise real paid 11-cell route, 5-cycle carry, 10-cycle extra unit, capped stock, online/offline parity, save roundtrip, disconnection, idle skip, schema 21 road migration. No manufacturing bonus yet, vehicle visuals, mandatory delivery routing, graphics or system configuration changes. Native validation pending. Next test/fix then manufacturing work benefit and regional/visual review, staged unlock pacing remains open.

## Pass 26 — optional manufacturing road work
Run 47482617624 on 120e3461 passed SteamOS self-hosted, Windows, native smoke/export and aggregate; second consecutive successful native run after shutdown mitigation, exact crash cause remains unconfirmed. Connected manufacturing gains provisional +10% nominal work, nonstacking; unchanged recipe costs and power demand. Ordinary work uses hundredths carry, saved in schema 23/rules v27 with schema 22 migration; powered work scales delivered efficiency using existing millionths ledger (floor sub-millionth fractions). Explicit order replacement or completed finite order clears unpaid carry; blocked facilities accrue no new work. Monitor and contextual stats reflect bonus. Added paid route ordinary live/offline/save witness and pure powered partial/blackout checks. Native validation pending; no graphics, vehicle or system changes. Next validate and review unlock pacing/transport UX.

## Pass 27 — road removal impact preview
Run 47486027593 on d7cca7a passed both native jobs, deterministic core checks, editor smoke/export, cleanup and aggregate; third consecutive successful native run after shutdown mitigation. Exact intermittent Mono crash cause remains unconfirmed. Add on-demand read-only removal impact: count remaining road cells losing HQ connectivity and unique extractors/manufacturers losing their optional bonus, accounting for alternate paths. Display in the existing confirmation dialog before actual removal; no mandatory routes, cost/refund changes, save schema, unlock, visual asset or graphics changes. Existing placement and management guards remain. Extend paid road fixture with root/tip, extraction branch, absent/locked and nonmutation checks; native UI smoke verifies the preview appears before removal. Native validation pending. Staged HQ unlocks and broader physical UI review remain open; review dependency-safe unlock pacing next without breaking earned saves or starter progression.

## Pass 28 — proposed dependency-safe industrial unlock schedule
Run 47487483405 on 9a5b421 passed SteamOS, Windows and aggregate; fourth consecutive native success after shutdown mitigation, root cause remains unconfirmed. N-09/G-11: add isolated read-only candidate schedule covering all 17 facilities and eight recipes: HQ1 foundational extraction/storage/plank/stone; HQ2 metal/coal extraction, smelting and basic generation; HQ3 liquids, refinery, factory wire/plate and oil generation; HQ4 solar and powered gears. Exact thresholds provisional, not finalized owner balance. Structural fixed-point audit checks construction ingredients, sustainable input sources, storage and fuel availability at every proposed level, assumes paid wood/stone bootstrap verified by prior live witness; does not prove quantities, actual power capacity, legal placement or earned XP reachability. Negative tests for delayed liquid storage, coal, premature gear and incomplete catalog. No live unlock enforcement, saved-state changes, graphics or new economic prerequisites. Next validate candidate, prove earned HQ progression and decide migration/availability UI before activating gates; preserve existing saves. Native validation pending.

## Pass 29 — earned HQ1–4 staged industry witness
Run 47489706699 on a125684 passed SteamOS and Windows native jobs and aggregate; fifth consecutive native success after shutdown mitigation. Root cause remains unconfirmed. Add independent fresh settlement witness constrained by proposed building/recipe HQ thresholds: construct all 17 facilities and complete all eight recipes at their respective stages using actual resources, exact paid costs, actual starter expeditions (two completed waves per advancement, bank once and withdraw), real player-level gates and paid HQ upgrades. Test no passive XP, management lock, inventory caps, actual powered gear, save roundtrip and offline parity. No modified save, injected resources, free research or live availability changes. The witness is one legal progression route, not final pacing or proof of all possible strategies. Thresholds remain provisional; next confirm run and implement live gates with explicit handling of historical settlements and UI, retaining existing prototype regression coverage. Native validation pending; no graphics/system changes.

## Pass 30 — persisted staged industrial availability policy
Run 47491186666 on 8a14b82 passed native platforms and aggregate; sixth consecutive native success since shutdown mitigation, root cause remains unconfirmed. Add immutable per-civilization staged policy, schema 24/rules v28, explicit construction HQ unlock result, recipe selection and eligible-list guards, saved ownership validation and policy fingerprint. Staged witness now executes actual locks, rejected build and gear order nonmutation, automatic gear eligibility at HQ4, save roundtrip and malformed staged snapshot rejection. Older schema through 23 keeps the unrestricted prototype policy and all earned buildings/orders; no removal, reset, free resources or forced upgrade. Legacy policy remains the default constructor for existing game/smoke fixtures in this pass. This is a provisional compatibility choice, not a new player setting. Next switch new ordinary game creation to staged mode, keep smoke fixtures explicit, integrate lock labels and recipe list refresh, verify actual user-facing behavior. No graphics/system changes. Native validation pending.

## Pass 31 — new civilization staged availability UI
Run 47492250655 on f182dfa initially failed SteamOS after ten minutes with no job steps/log accessible (GitHub BlobNotFound); Windows passed. Retry attempt 2 passed both native jobs, deterministic core checks, export and cleanup on identical commit without configuration changes. Exact transient runner failure and previous Mono crash causes remain unconfirmed. Enable staged policy for ordinary fresh civilizations and disposable native persistence QA; loaded civilizations retain their persisted policy, including unrestricted historical saves. Legacy comprehensive smoke fixture remains explicit. Show muted locked catalog labels with required HQ and tooltip, selected locked build status even without selected land, enforce existing core guard; recipe picker uses policy-aware eligibility and lists upcoming outputs with HQ levels, refreshes on HQ change, dependency display reports actual policy thresholds. Native QA seed tests locked catalog and rejected build nonmutation, restore/recovery asserts staged policy, final smoke uses earned HQ2 staged land fixture to check copper available and oil locked. No new balancing, save schema or graphics configuration changes. UI recipe display still requires dedicated staged HQ3/HQ4 native smoke and physical visual/controller review. Native validation pending.

## Pass 32 — native staged recipe unlock witness
Run 47570379985 on e060b1c passed Windows and SteamOS core, persistence QA, native smoke/export, cleanup and aggregate. Add native smoke on existing earned-victory staged territory fixture (no additional scene, grants or save edits): pay HQ3 and HQ4 via actual HQ purchase handler, build real prerequisites with mined materials, verify HQ3 recipe picker excludes gears and shows upcoming HQ4, reject premature order without mutation, apply eligible plate recipe, verify HQ4 automatically exposes gear and retains selected active recipe, inspect dependency tree, apply gear via UI and complete powered production. One bounded test route, no changes to gameplay, balance, save schema, assets or graphics. Native validation pending. Next consolidated milestone acceptance review, performance evidence and remaining physical playtest/balance gaps. Earlier runner startup failure and intermittent Mono crash causes remain unconfirmed.

## Pass 33 — consolidated staged industry conservation and restart QC
Run 47576357728 on 5524e68 passed SteamOS, Windows and aggregate, including the native HQ3/HQ4 recipe unlock witness. Extend earned HQ4 staged core fixture with paid connected extractor and manufacturer roads, unconnected baseline, second factory, paid material/power/fuel research and continuous smelting/refining/plate/gear orders. Check physical stock and gross net conservation for every material on every tick; compare 120 active seconds against 37+83 seconds offline with persisted restart and exact combined gross totals, verify actual industrial activity and no passive XP, gold, keys or gems. No gameplay, balance, graphics or configuration changes. Native validation pending. Scope review: M05.01 territory/event foundation, M05.02 staged production/research and M05.03 shared electricity/allocation implemented and previously green at prototype scale; M05.04 basic road bonus and monitoring implemented, but visual transport activity and regional benefit implementation remain open. Final balancing, physical Deck controls/readability and real scene performance remain outstanding. Do not mark full milestone accepted or advance to M06 without addressing remaining scope or an explicit deferral. Earlier transient runner and Mono failure causes unconfirmed.

## Pass 34 — bounded cosmetic transportation activity
Run 47577455837 on 6fe5f30 passed SteamOS and Windows and aggregate, including consolidated earned staged industry conservation/split restart QC. Implement provisional ambient cart activity on disjoint orthogonal edges of installed HQ-connected roads: at most three small shared primitive carts, reused across layout changes; no animation on single cells, disconnected roads or hidden/expedition world. Refresh only on successful road placement/removal and restored world creation, update positions/facing visually only. No vehicle economy, cargo, route dependency, fuel, traffic or delivery timing. Native smoke pays for two roads, checks motion without fingerprint mutation, hidden-world pause and removal cleanup. The placeholder cart is not approved final art or technological evolution; longer route animation, production asset integration and physical readability/performance remain open. Regional command centers D-07 are approved but exact coverage/cost/stacking remain open; address separately. No graphics settings, save schema or economy changes. Native validation pending. Original runner/Mono causes remain unconfirmed.

## Pass 35 — provisional regional command coverage foundation
Run 47579492869 on 91ef0da passed SteamOS, Windows and aggregate, including cosmetic road activity smoke. D-07 coverage/cost/specialization/stacking unspecified; choose test-only proposed HQ4, 8 wood + 4 processed stone + 2 iron ingots, one-cell center, Manhattan radius four, separate extraction and manufacturing specializations with a 10% nonstacking matching bonus, no mandatory coverage. Implement pure deterministic coverage inspection with duplicate deduplication, conflicting specialization/occupied/road/unsuitable/unowned placement rejection and fail-closed invalid plans; test against real paid facilities including overlap, exact radius boundary, order independence and no mutation. No live building, spending, unlock, bonus, UI or save changes yet. Next decide live integration into ordinary catalog and persistence, verify actual production/monitoring and relocation, handle F-12 stacking including existing separate richness and road carries (not fully multiplicative today); no silently changing earlier balance in this pass. Provisional costs/coefficients not final. Native validation pending. Physical visual/controller and performance review outstanding; no graphics settings changed.

## Pass 36 — paid regional centers and durable ownership
Run 47581178349 on f7db019 passed both native platforms and aggregate, including pure regional coverage audit. Add core paid regional-center ledger with HQ4 gate for all civilizations, shared HQ-level count limit, costs from provisional proposal, suitable land/occupancy protection (ordinary placement, roads, relocation), free center relocation retaining specialization, removal without refund, expedition management lock. Dedicated tile-keyed ledger avoids reclassifying existing 17 industrial facilities before UI/economy integration. Schema25/rules v29 migrates older saves with empty centers, rejects invalid future ownership, count, specialization, HQ and occupancy; fingerprint includes centers. Earned staged witness tests paid costs, lock, collision, coverage projection, relocation and save roundtrip. Coverage is still informational only; centers do not yet affect production or appear in the native construction UI. Next live additive benefit, UI and monitor integration; no graphics or balance changes. Provisional limit and removal refund policy are development choices, not owner-finalized. Native validation pending.

## Pass 37 — live regional industrial benefits
Run 47581541883 on 174a882 passed SteamOS, Windows and aggregate, including paid center persistence. Apply provisional nonstacking 10% matching regional modifier to extraction and ordinary/powered manufacturing; roads and regional modifiers add, deposit richness multiplies external extraction bonus. Preserve existing base-richness and external fractional accounting buckets and prior road carry; add sub-hundredth external carry for exact richness-scaled bonus, schema26/rules v30 migration and validation, allow bounded 3-work overshoot for combined powered work. Industry nominal production/consumption reflects live modifiers. Earned staged fixture checks actual regional coverage, 33/min wood baseline, simultaneous road and regional eligibility, powered activity and save/offline parity. Existing road output at 100% richness remains unchanged; rich-deposit road bonus now follows F-12. No center UI or new assets yet. Values provisional, remaining physical review and native validation pending. No graphics/system configuration changes.

## Pass 38 — preserve powered work validation boundary
Run 47582070984 on 9e22aaa failed both deterministic core jobs at the existing out-of-range work rejection assertion (Progress=13, copper work=10). SteamOS cleanup passed; no evidence of a native crash. Correct prior overly broad powered progress allowance: restore Work+2 in planner and saved powered facility validation, retaining ordinary Work+3. Combined 20% bonus on maximum 3 base work with existing fractional carry can produce four work in a tick, but admitted powered completions immediately subtract recipe work and carry only the remainder to the next batch, so no wider input bound is required. Add direct combined full-power and blackout witnesses for 3 whole plus 0.5 fractional excess, one output, zero blackout progress and rejection of invalid stored work even with both bonuses. Keep all previous assertions. No balance, schema, graphics or runner changes. Feature/UI development held until green. Native validation pending.

## Pass 39 — native regional center construction and removal
Run 47585551908 on b2189bb passed SteamOS and Windows including corrected powered work validation and live regional production. Expose two regional center choices in dedicated Regional catalog category, policy-aware HQ4 status and material costs, normal paid build action, restored and newly built placeholder mesh visuals, contextual matching facility count/radius/bonus, regional bonus on affected facility stats, guarded confirmation and cancellation for removal. Reuse earned HQ4 staged native smoke to test locked/unlocked catalog, paid construction, coverage inspection and removal. Core relocation supported but native relocation controls, coverage overlay and production-quality asset integration remain pending. No changes to economy, schema, graphics configuration or runner. Native validation pending; provisional assets and physical visual review outstanding.

## Pass 40 — regional relocation controls and bounded coverage overlay
Run 47587177888 on e1624d1 passed Windows, SteamOS and aggregate, including native regional construction/removal. Reuse normal move/confirm/cancel control with separate regional-origin identity and shared move guards, read-only core destination validation, free visual-node relocation retaining specialization, context refresh and cancellation. Selected regional center or valid destination displays a lazy fixed 41-cell diamond of small shared primitive markers, limited to owned tiles; hidden when inspecting other facilities, selecting build type or invalid move, no authoritative change or per-frame regeneration. Native smoke checks coverage, invalid/valid preview, cancel, exact free relocation, updated bonus and removal. No gameplay coefficients, save schema, lighting, graphics config or runner changes. Overlay/center art provisional; physical readability and performance not yet confirmed. Native validation pending. Next milestone acceptance audit and remaining regional edge cases.

## Pass 41 — correct native regional overlay boundary fixture
Run 47587930892 on 8573dfd failed editor native smoke on both platforms after successful core tests (SteamOS 52,046 assertions) at the new composite regional coverage inspection check. SteamOS process exited 1 and cleanup passed; no native crash evidence. Fixture center (6,3) has an unowned northern tile (6,-1) in its 41-cell Manhattan diamond; the implemented overlay correctly excludes unowned cells by design. Correct expected count to 40, add explicit unowned fixture assertion and separate diagnostics for control visibility versus marker count. Destination (6,2) clips four cells (37 visible); assert exact count before and after confirmation, and zero after removal. Keep existing relocation, cancel, payment, specialization, bonus and fingerprint assertions. No production code, economy, schema, graphics or system changes. Native validation pending; full M05 acceptance held until green.

## Pass 42 — current-world control binding correction
Run 47590000913 on 897c78f failed Windows and SteamOS native smoke after core success (52,046 assertions) at regional cancel is atomic. Earlier boundary and invalid destination checks passed. Identified stale method-group delegate: cancelMove.Pressed subscribed to original SettlementView while native earned HQ4 fixture replaces world twice; other controls already resolve the current captured variable through lambdas. Change cancel, footprint, rotate and reset bindings to current-world lambdas (all four direct world method-group subscriptions). Keep cancellation regression and split assertion into actual current-world move/preview clearing plus unchanged settlement fingerprint. No fixture bypass, mechanics, assets, schema, graphics or system settings changes. Native revalidation pending; milestone acceptance held until green.

## Pass 44 — construction-driven cosmetic transport evolution
Run 47596125699 on dab953a passed SteamOS, Windows and aggregate, including regional ownership QC. N-08/N-11 forbid formal age stages or separate transport upgrade trees. Derive provisional ambient vehicle appearance from actual installed facilities: early cart, smelter/factory/generator industrial hauler, factory plus solar electric carrier. HQ alone does not change style, removing facilities can revert style, no required fuel or delivery, no automatic economic bonus change or new persisted state. Bounded three-vehicle fleet uses shared primitive visuals, rebuild on road changes, restoration or actual appearance transition, preserve nodes otherwise. Earned staged witness covers early, industrial, HQ-only nontransition, electric and restored nonmutation; native road smoke checks rendered style against live profile. These are visual placeholders and not final transportation upgrade infrastructure. Dedicated native transition/restoration visual checks and broader technology progression remain open. No balance/schema/lighting/graphics configuration or runner changes. Native validation pending.

## Pass 45 — native transportation transition and restoration QC
Run 47597127187 on 5d14622 passed Windows, SteamOS and aggregate. Extend existing earned HQ native fixture with real paid connected road pair before industrial construction: cart, HQ-only unchanged, installed smelter hauler, HQ4 still hauler, actual copper smelting and powered wire output pay for solar, electric carrier. Recreate native view from same authoritative settlement (core save/restoration already tested), assert exact vehicle style/count and unchanged fingerprint; demolish solar to revert, remove connecting road to hide fleet, remove isolated road. No fabricated grants or edited state. Ensure world reactivation positions vehicles immediately after hidden refresh. Existing economic road bonuses, technology policy, schema, lighting, graphics configuration and runner unchanged. Provisional primitive fleet; physical art and motion review outstanding. Native validation pending; broader biome progression next after green, advanced infrastructure still open.

## Pass 46 — native fleet fixture compile correction
Run 47600273912 on bdee627 failed native compilation on both platforms; SteamOS core passed 52,064 assertions, cleanup passed. Main.cs line 3237 CS0136: new fleet solar demolition local solarId conflicts with an enclosing local. Rename only new fixture variable to fleetSolarId, preserve all assertions and production code. No native runtime reached in failed run; no evidence of native crash recurrence. Last verified full native success 47597127187. Hold biome development until transportation transition smoke passes. No mechanics, asset, schema, graphics or runner changes. Native validation pending.

## Pass 47 — bounded five-biome visual expansion
Run 47602149702 on 81ab06c passed SteamOS, Windows and aggregate, including complete native fleet transition QC. Extend existing nine-plot world with provisional frozen northwest and arid southwest corner climate profiles, preserving prior biome enum values, starting grassland, east woodland, southeast rocky, all authored deposits/terrain, current gem/player/victory gates, opportunity identity/richness, ownership and fingerprints. Blend five integer color weights on existing shared vertex samples, no additional meshes or terrain nodes, no lighting/render settings changes. Localized previews and native smoke inspect both unowned corner climates; core tests exact centers, shared borders, normalized nonnegative blend, five profiles, actual adjacent purchase and restoration. Existing saves acquire visual climates only; no economic changes or schema migration. This does not yet implement broader procedural generation or distinct biome resource concentrations/technology gates; future work needs compatible versioned world expansion. Visual palette provisional, physical review and native validation pending.

## Pass 48 — biome regression assertion compilation correction
Run 47603589424 on e2fa547 failed both core test compilations (CS0315 enum types do not satisfy Equal<T> IEquatable<T>, CS8631 nullable TerritoryReveal constraint, secondary CS8422). Native tests not reached. Restore existing assertion conventions with explicit enum integer comparisons and nonnullable discovery witnesses that fail explicitly if either purchased/restored reveal is missing. Preserve all five-biome regression checks, no helper relaxation or production changes. Last full native green 47602149702. Hold new biome resource distribution work until five-biome foundation passes. No mechanics, schema, graphics, asset or runner changes. Validation pending.

## Pass 49 — versioned biome richness foundation
Run 47604442867 on 928843e passed Windows, SteamOS and aggregate including five-biome core/native tests. Introduce opt-in territory-biome-richness-v2 in the existing versioned territory checkpoint; legacy territory-preview-v1 keeps exact previous RNG and 100–150 range. Fresh nonsmoke game selects v2; restored saves reconstruct the captured policy, not fresh defaults. Provisional bands: grassland 100–130%, woodland/rocky 110–150%, frozen/arid 120–150%. All start deposits remain 100%, identical terrain/deposit IDs and placement, purchase gates/costs and discovery identities; hidden individual rolls remain hidden before ownership. Existing extraction reducer already uses revealed richness. No outer save schema change (existing territory subversion is authoritative); older executables may reject v2 saves. Tests cover multiple seeds including overflow edge, normalized ranges, unchanged public layout, stable opportunity identity, policy restore, unknown version rejection, guaranteed start and hidden richness. Tests use ledger-only all-owned checkpoints for range sampling, not live grants. Provisional balance values for new games only; actual new deposit concentrations, wider world generation, paid v2 extraction/save witness, native preview and physical review still pending. No graphics/lighting/runner changes. Native validation pending.

## Pass 50 — earned live biome richness and split-restart quality control
Run 47604755510 on 8a8e64b passed Windows, SteamOS and aggregate. Add independent fresh v2 staged core settlement, paid starter research/HQ/combat upgrades, actual authored T1 win, exact earned three gems and paid east/southeast territory acquisitions. Paid iron mine on revealed rocky deposit, exact fractional output and carry, full save roundtrip including territory version and reveal, 12 active seconds compared with 5+7 offline split across real save/reload; no unearned XP, keys, gold or gems. Keep all earlier v1 live production, migration and exact 126% witness intact. Existing earned native territory witness opts into v2 and verifies exact revealed localized richness after UI purchase. No gameplay, coefficients, save format, assets, graphics, runner or configuration changes. Validation pending; actual biome-specific resource types/concentrations and broader world progression remain open.

## Pass 51 — specialized resource world policy and corner progression
Run 47605102168 on 16b65b6 passed Windows, SteamOS and aggregate, including live v2 extraction/save parity. Introduce separately versioned territory-specialized-biomes-v3 for fresh game entry: frozen northwest coal, arid southwest oil; provisional cost/level/victory requirements respectively 2 gems/player4/T1 and 3 gems/player5/T1. Retain original seed calls, terrain, plot/deposit IDs, positions, starting resources, other plot rules, v2 richness bands and discovery identities; v1/v2 retain exact previous resource types, gates, and rates. Restore correct StartingRegion resource policy before placement/deposit validation and derive original clearing reference from same policy. Existing territory checkpoint subversion remains authority; older builds cannot read v3 saves. Core tests all 2304 terrain cells unchanged, public geometry, resource/gate invariants, actual ledger debits, invalid eligibility rejection, live initial construction/save/restore, legacy v2 layout; earned native preview fixture opts into v3 and checks coal/oil and unchanged east acquisition. Live paid corner extraction and further map expansion remain next; no new material types or wider map yet. Provisional resource/gate/cost choices, not final balance. No graphics/lighting/runner settings changes. Native validation pending.

## Pass 52 — pristine biome geometry regression correction
Run 47605495680 on 7cd2cc0 failed deterministic core regression on SteamOS and Windows; native smoke not reached. The v3 geometry assertion compared against previewRegion after the earlier test deliberately cleared vegetation at (1,5), causing grass versus vegetation (0 versus 1). Use an independent pristine legacy region and retain all 2304 exact terrain comparisons with coordinate diagnostics; assert the original mutated fixture and pristine baseline separately. Extend the real v3 save roundtrip with actual vegetation clearing and an untouched adjacent vegetation witness. No production code, terrain, balance, schema, art, graphics, lighting or runner changes. SteamOS cleanup passed. Last full native green 47605102168. Native validation pending; hold live paid corner extraction and broader world expansion until green.

## Pass 53 — earned specialized corner extraction and restart QC
Run 47605813447 on 2cdfd104 passed SteamOS, Windows and aggregate. Add independent fresh staged v3 settlement with actual paid starter research and HQ combat improvements, authored T1/T2 combat victories and seven earned gems. Pay for west approach, frozen coal and arid oil (one gem remains), check diagonal rejection and offline acknowledgement, HQ2 oil gate, earned HQ3 and paid warehouse/stone processing/tank, real extraction on specialized deposits. Check exact 12/30-second coal and oil output/carry, versioned save/reveal/deposit binding and 18-second active versus 7+11 offline split restart; no passive gold, XP, keys or gems. Reuse authored T2 campaign driver with explicit settlement parameter; keep legacy/v2 witnesses. No gameplay, economy, schema, graphics, lighting, assets or runner changes. Validation pending; further biome/world expansion held until green. Physical playtest and balance still outstanding.

## Pass 54 — coordinate-addressed outer world generation foundation
Run 47606550760 on 91a8dcb passed SteamOS, Windows and aggregate, including earned live v3 coal/oil and restart parity. Implement a pure candidate generator for sixteen additional plots in the next 5x5 ring. Coordinate-keyed seeded streams, stable separate plot/deposit identities, five climate profiles with biome-weighted existing resources and terrain features, four guaranteed clear in-plot cardinal extractor approaches, bounded coordinates and canonical diagnostics. Provisional outer gates: T2 victory, level 6/3 gems temperate or level 7/4 gems frozen/arid. Core tests cover deterministic traversal order, seed variation, extreme coordinates, unique identities, local terrain, access, resource pools and isolation from existing inner world. Not exposed to live ownership, placement, saves, UI or camera yet; existing v1-v3 worlds unchanged. Next: integrate versioned expansion bounds and durable policy before native rendering. This is a bounded foundation, not final procedural scale or balance. No graphics, lighting, runner or asset changes. Native validation pending.

## Pass 55 — opt-in expanded world ownership and persistence
Run 47606871486 on 34cf51d passed SteamOS, Windows and aggregate. Integrate explicit territory-expanded-world-v4 for core-only opt-in: 25 plots, generated outer terrain/deposits, version-aware instance placement bounds, normalized biome interpolation and stable outer richness namespace. Preserve all legacy v1-v3 inner generation, gates, fingerprint encoding and bounds; v4 inherits v3 inner specialization. Reconstruct region from saved policy and seed before placement/clearing validation; use versioned region bounds for clearing capture and building count. Keep save envelope size and native entry unchanged. Core checks include exact inner terrain, 81x81 normalized vertices, eligibility/connected restore, legacy rejection of outer ownership, independent earned T1/T2 v4 settlement with nondefault seed, paid outer land/extractor, real production, cleared outer tile, full save and offline parity. No new graphics, lighting, art, runner or native activation. Native rendering/camera/boundary audit remains next after green; provisional gates and balance retained. Validation pending.
