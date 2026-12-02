# M01 — Foundation quality-control and entry gates

Final foundation review after successful pass 15 CI; owner decisions confirmed; pass 16 CI pending.

| Subpass | Verified evidence | Remaining work |
| --- | --- | --- |
| M01.01 | Native Linux/Windows build, export/startup, free CI | Actual Deck hardware and release checks later |
| M01.02 | Embedded bootstrap content, deterministic ticks/RNG/commands/hashes, cross-runtime synthetic parity | Q-07 criterion confirmed; commercial package/tamper checks later |
| M01.03 | Snapshot integrity, staged writes, revision comparison, guarded repair | REV-06 policy confirmed; guard CI pending; payload/checkpoint/clock/cloud/ownership integration later |
| M01.04 | PHP/C# parity, C# mock concurrency, SQLite process recovery | PDO/InnoDB CI verified; actual gameplay provenance, representative workload, provider capacity and production authority |
| M01.05 | Repeatable core regression console and native smoke CI | Initial sanitized opt-in JSON diagnostics and export audit added in pass 12; benchmark conventions, test isolation, consolidated QC remain |

## Original owner decision questions (resolved in pass 16; see latest record)

- REV-04 / Q-07: proposed practical criterion is no loose editable gameplay overrides in shipped builds; no claim of absolute local tamper prevention; independently verified restricted online rewards. Confirm before closing M01.02.
- REV-06: decide whether a suspended expedition in one civilization blocks starting or resuming an expedition in another. Preserve one active expedition and explicitly protect suspended loadouts; no implicit policy.
- REV-02/03/05: candidate bounded independent PHP verification from server-owned validated progression, one authority per restricted record, deny restricted grants absent proof. Ordinary offline play remains available. Production validation and approval separate at M09.

## M02 entry

Complete M01 QC and unresolved prerequisite decisions first; then build settlement prototype within approved blueprint. Reconcile HQ/research placement, starter role, base/branch tier terminology and minimum starting recipe graph before implementing affected features. Do not make production deployment a prerequisite for ordinary local prototype gameplay. No release, scope, budget or hosting commitment.

Pass 11 verified at 6517963199af7f2d2642e8681bdc3884bbd82353, Actions run 46827143916: 6,181 C# assertions per platform, zero warnings/errors, native startup/export, PHP parity, SQLite 18 checks and PHP/PDO MariaDB 18 checks on 11.8.10-MariaDB-ubu2404. Production host capacity and gameplay provenance are not established.

Pass 12 begins M01.05 reversible preparation: allowlisted opt-in bootstrap JSON diagnostics with schema/game/content/rules versions, catalog counts/fingerprint and fixed RNG probe; local-only explicit button, disclosure and success/failure text. No account IDs, raw logs, device info, saves or uploads. Adds eight core assertions, English translation/source consistency checks, game reference audit, exported executable/PCK and loose development-file audit, and named resource absence checks in runtime smoke. Current fixed filename overwrites prior report; game version is provisional and guarded by source check. Full PCK inventory, user-driven UI test, diagnostic write failure simulation, gameplay metrics, benchmark harness, accessibility and commercial release checks remain open. New C# and native CI execution pending.

Pass 12 source eabd0a2f360ce3f5a77f900d4e9de505cc15f617, Actions run 46827598363: both native matrix jobs completed successfully with 6,189 assertions per platform, eight English keys, 194 exported files inspected on each platform, zero build warnings/errors, editor/export startup, PHP parity, SQLite 18 checks and MariaDB 18 checks. Aggregate report completed successfully.

Pass 13: fix report truncation risk by generating consent-gated JSON before filesystem work, staging with a unique same-directory file, flushing and replacing only when ready. Ten new disposable-directory regression assertions cover creation, no-consent behavior, overwrite, failed replacement and temporary cleanup. Add optional test-only reproducible 100,000-draw RNG benchmark (warmup, fixed seed, repeated checksum, elapsed times with no timing threshold), enabled in CI. No actual gameplay metrics, disk power-loss guarantee, full PCK inventory or commercial acceptance. New CI pending.

## Historical decision options (owner selected A and B in pass 16)

1. Q-07 / REV-04: accept the practical security criterion already described in the approved blueprint (packaged non-editable gameplay definitions for normal use, no loose stat override, no local tamper-proof guarantee, no trusted reward without independent verification). Recommended: confirm this criterion. Alternative: require stronger local protection and revisit feasibility before final architecture. No condition waived.
2. REV-06: recommended permit each civilization to retain its own suspended expedition, but only one running at any time; the suspended civilization cannot manage its settlement until resume/withdraw, and its participating loadout remains locked against ordinary transfer. Another independent civilization may play; no reward rerolls or duplication. Alternative: one unfinished expedition account-wide, requiring resume/withdraw before another begins. Neither choice has been implemented or approved here.

M02 preparation may document provisional data and scenarios without implementing policy-dependent gameplay. Formal milestone transition requires owner resolution and acceptance under current roadmap. Do not spend more passes on synthetic backend expansion; M09 retains actual provenance and hosting validation.

Pass 13 at 37bf1a5630c919ab439539319124ac0aa91814ad, run 46827976943: 6,199 C# assertions on both platforms, benchmark checksum d9ee7db1845951d9 on each; Linux PHP parity, SQLite 18 and MariaDB 18 checks passed. Windows editor/export/startup and 194-file audit passed, zero build warnings/errors. Linux failed at unauthenticated GitHub release metadata API rate limit before Godot installation; no Linux native build/export acceptance for this revision. Aggregate report job succeeded in recording the failed matrix.

Pass 14 removes unauthenticated release metadata API lookup from native CI. Direct official release URLs with mandatory pinned SHA-256 hashes for Linux/Windows editors and .NET templates, obtained from official godot-builds 4.7.2-stable release metadata. Bounded three attempts with timeout and partial file cleanup, no unverified download accepted. No additional jobs, cache storage, paid runners or game code changes. New CI pending. Existing actions/checkout and setup-dotnet v4 runner Node.js deprecation warning remains a separate maintenance item; not the failure cause.

See [M02 settlement entry preparation](M02_SETTLEMENT_ENTRY.md). Next: verify the pass 14 native CI fix, resolve REV-04/Q-07 and REV-06 with owner, complete foundation acceptance, then implement M02.01 from the settlement entry plan. No unapproved gameplay policy assumed.

Pass 14 at 4fa156e9c3183bbe56778844cc6f6f0d50bd7698, Actions run 46828412481: both platform jobs and aggregate completed successfully. 6,199 C# assertions each, identical benchmark checksum d9ee7db1845951d9, 8 English keys, 194 loose exported files per platform, zero compiler warnings/errors, native startup/export, Linux PHP primitive/replay parity, SQLite 18 and MariaDB 18 checks. Direct pinned toolchain downloads verified; prior Linux metadata API failure resolved. Actions Node.js 20 deprecation warning remains distinct from compiler warnings.

Pass 15 adds tests/settlement_entry_checks.py, a standalone development-only constructive starting-economy witness, and executes it on the existing native matrix. Local Python execution passed 24 checks and a 12-step witness. Provisional synthetic resources, capacities, costs and explicit action batches exercise initial affordability across multiple facilities, required deposits, HQ and facility prerequisites, duplicate fixture construction, missing goal, storage blocking, no consumption on rejected output and over-capacity consumption. This validates one supplied path, not a general solver, terrain placement test, production clock, proof of all real starting configurations, or finalized gameplay balance. Test file only, outside the game project; no changes to runtime, save/online policy or approved decisions. New CI pending.

Technical work independent of REV-04/Q-07 and REV-06 is now substantially prepared. Verify pass 15 CI; obtain explicit owner decisions before finalizing the affected architecture and formally entering M02. Do not extend speculative backend or invented gameplay policy in place of approval. Actual terrain and settlement implementation are not started.

## Pass 16 — final foundation review

Pass 15 verified at 27c9969a731b375ad34206ed65790ad6d61fe088, Actions run 46829028326: both native jobs and aggregate success, 6,199 C# assertions each, 24 starting-economy witness checks each, 8 English keys, 194 exported files per platform, zero compiler warnings/errors, Linux PHP parity/replay and SQLite/MariaDB 18 checks each.

Owner clarification REV-04/A (2026-12-02): the practical integrity criterion is accepted. Ordinary editing of distributed configuration files must not grant gameplay advantages; packaged gameplay definitions and independent verification of restricted online rewards remain mandatory. Absolute prevention of offline executable, memory or save tampering is not required or promised. No release acceptance or security test is waived.

Owner clarification REV-06/B (2026-12-02): each civilization may retain its own suspended expedition, but only one expedition may be running at a time. While an expedition is running, settlement management and civilization switching are unavailable. Once suspended, the player may switch to and play another independent civilization; the suspended civilization's settlement management stays locked until its expedition is resumed and finished or explicitly withdrawn. Suspended participating loadouts remain locked against ordinary transfers. Preserve automatic production, checkpoints, already banked rewards, no rerolls, no unfinished-wave reward on suspension, and authoritative deletion/ownership reconciliation. Cross-device enforcement for restricted online rewards remains an M09 requirement; ordinary offline play remains available.

Pass 16 records explicit owner approvals REV-04/A and REV-06/B in the authoritative blueprint, risk register and current tracking. Adds an immutable, local-only civilization activity policy guard with 36 regression assertions: multiple suspended civilizations, only one running, no switching/settlement management during combat, suspended civilization management and participating loadout locks, resume/withdraw/complete transitions and invalid restored activity rejection. It is not yet wired into a game, durable session lease, save payload or reward settlement; caller must coordinate state, checkpoints and authority. No cross-device security claim. New CI pending.

M01 foundation exit review: authorization, clean native builds, deterministic content/command primitives, local snapshot/recovery and documented identity/authority boundaries, opt-in diagnostics, regression/benchmark harness and measured synthetic PHP/SQL feasibility are evidenced at the prior baseline. Owner decisions now recorded. Pass 16 policy guard requires CI before closing M01 and entering M02. M01 acceptance is scoped to prototype foundations, not full Q-05/Q-06/Q-07/Q-10/Q-11 release requirements. Production provenance/host capacity/authority remain REV-02/03/05 at M09; actual checkpoint/cloud/offline clock/payload integration M04 and later; Deck/manual testing and final package/tamper audits later. No restricted issuance.

Next: verify pass 16 CI, formally record scoped M01 exit if green, and implement M02.01 starting terrain/grid/HQ placement with provisional data and original 2.5D visuals. Reconcile remaining requirements before their affected features, not as a reason to block unrelated terrain work.

## Scoped foundation acceptance — M02 entry

M01 accepted at 6740e5fb3efa674e62b7f35859111c7b011737de, Actions run 46835265889: 6,235 C# assertions per platform (including 36 activity-policy assertions), 24 settlement witness checks each, 8 English keys, 194 loose export files per platform, zero compiler warnings/errors, native editor/export/startup and aggregate success, Linux PHP parity and SQLite/MariaDB 18 checks each. REV-04/A and REV-06/B owner approved. Scope is foundation only: actual gameplay persistence, cloud/clock/reward settlement, production authority/hosting, Deck hardware and commercial security gates remain later.

M01 exit accepted for the technical foundation scope. Preserve later gate requirements; this does not certify full blueprint compliance or release readiness.
