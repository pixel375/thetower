# M01.04 — Trusted reward feasibility spike

Status: preliminary, no production service or security approval. References Q-04–Q-08, P-07–P-12, REV-02–05 and REV-06. Do not treat this document as approval of a new gameplay progression policy.

## Findings and boundaries

Steam authentication can identify an account and Steam Inventory can support trusted-server inventory operations. Neither verifies this game's local progression or battle outcome. Steam Cloud is save synchronization, not collectible authority. See official Steamworks documentation:
- https://partner.steamgames.com/doc/features/auth
- https://partner.steamgames.com/doc/features/inventory

Hostinger plan limits cover CPU, memory, processes, PHP workers, execution time and database resources; limits and actual available capacity must be checked in the owner's account, considering other hosted websites:
- https://www.hostinger.com/support/6976044-parameters-and-limits-of-hosting-plans-in-hostinger/
- https://www.hostinger.com/support/1583532-what-to-do-if-your-hosting-plan-limits-are-reached-in-hostinger/
- https://www.hostinger.com/support/2436138-how-to-check-resource-usage-in-hostinger/
No live hosting access, workload test, Steam partner credentials, actual application entitlement or MariaDB deployment was used in this spike.

## Local cross-language primitive experiment

Development-only tools/verification-spike/parity.php (Git blob f6408cc306934921120eb4ae8687cb2c96bbc276) requires 64-bit PHP CLI, refuses non-CLI execution, accepts no client requests, and issues no rewards. It exercises:
- SplitMix64 exact wraparound multiplication/addition and logical shifts using four 16-bit limbs instead of PHP signed integer overflow or float coercion.
- Three existing C# golden outputs from seed zero; SHA-256 named-stream derivation for root seed 123/test.combat; canonical length-prefixed binary digest with signed and unsigned integer fields.
- 10,000 raw 64-bit draws from the maximum unsigned seed, hashed in little-endian order; independent Python integer reference digest 93bddfd47aad3685494c680b612627a069ec3cd2e1cc57f9f9eabbfb1975838a. Added identical C# digest fixture and PHP CLI check in Linux native workflow.
- Actual local PHP 8.4.24 CLI lint and three runs passed. Times 36.846, 35.653, 36.072 ms; PHP reported allocator peak 2,097,152 bytes in each run. This is a primitive microbenchmark on the development container only; excludes rule execution, bounded RNG draw parity, parsing, I/O, HTTP, authentication, SQL and concurrency. Peak is PHP allocator usage, not process RSS or host memory demand. CI cross-platform C# and Linux PHP execution of the newly extended fixture is pending. Do not extrapolate to whole-battle duration or player capacity.

Run from repository root: `php tools/verification-spike/parity.php`. No network, credentials, production dependency, endpoint or test item issuance. Keep the tool outside shipped game and web document root.

## Candidate verification direction (not finalized)

1. Trusted identity and eligibility: authenticate account with Steam on backend; backend owns validated progression anchor, entitlement, civilization identity and versioned rule/content references. Never accept an arbitrary client-supplied starting state, locally declared XP/gems/unlocks, checksum, time elapsed, or a Steam achievement as proof.
2. Server opens a bounded session from an eligible anchor. Client may simulate/render immediately. Server independently applies only validated command inputs and deterministic ticks to trusted start state with legal rules, authenticated session binding, bounded resource use and sequence/checkpoint validation. Intermediate anchors must derive from validated predecessor, not the client's snapshot. Keep secrets and restricted reward entropy server-side, separate from local SplitMix64.
3. Server derives reward from validated outcome, not client claims; one session/encounter/opportunity identity and idempotency receipt per mutation. Repeated requests must return same committed result, mismatched retries fail. Verify ownership and eligibility inside transaction; use DB uniqueness constraints and concurrency control. Never keep a DB transaction open during long verification; recheck anchor/version when committing.
4. For collectible operations use one authority per record. A possible initial authority is MariaDB for game-specific keys, chests, item instances and mod/ownership records; Steam identity is authenticated separately. Steam Inventory integration and any external trade require a separately reviewed mapping and reconciliation/outbox strategy. Do not issue independently in both systems. No production schema is approved by this document.
5. Offline ordinary gameplay remains usable. Offline-earned progress can affect restricted eligibility only if independently validated; no automatic credit, no offline key spend or grant, no retroactive rewards. Replaying a legal offline journal from a server anchor might validate deterministic transitions but cannot establish elapsed time, actual human play, or prevent repeated local exploration by itself. Long unbounded histories, offline clock manipulation, replay/reroll, automated play, arbitrary local save edits and alternate branches require explicit policy and feasibility review. Do not impose a separate online civilization, reset ordinary progression, add compulsory connectivity or weaken the approved design without owner approval.
6. Preserve banked rewards, one-way offline downgrade, and authoritative deletion/ownership records across local repair or Steam Cloud conflicts. If eligibility cannot be proven, deny restricted issuance and retain ordinary play as approved.

## Alternatives and gates

| Approach | Assessment |
|---|---|
| Bounded PHP verifier, generated or independently implemented from common rules/content | First candidate. Primitive parity established locally, full-rule parity and safe throughput not yet demonstrated. Cross-language divergence is a major risk; require golden replays and adversarial validation. |
| Portable compiled verifier in a permitted shared-host runtime | Evaluate actual host permissions and request limits; no assumed native executable, .NET runtime or always-running worker support. |
| Dedicated authoritative service | Potential fallback if shared hosting fails, but new spending/hosting needs owner approval. |
| Steam inventory drops based on reported play, client-signed checksums, client claims or trusting replay from unverified starting state | Not acceptable for restricted rewards. |

Next experimental work: implement a small bounded synthetic command replay in both runtimes with trusted initial anchor, command-order/eligibility validation and matching final state; test wrong versions, invalid/duplicate commands, replay budgets and mismatched claims. Then test representative actual deterministic combat/industry workloads once implemented; measure PHP/SQL timing, memory, request rate, queue/backpressure and impact on other sites under owner-approved isolated test conditions. Test authoritative receipt concurrency, retry, rollback, stale snapshot, discovery and disconnect cases before public collectible flows. Limits must be measured and configured with headroom rather than guessed from this microbenchmark.

Decision: GO for internal technical investigation and mock-only interfaces; NO-GO for real restricted issuance, production deployment or claim of secure/adequate shared-host verification at this time. REV-02–05 and Q-07 conditional acceptance remain open. No budget commitment or gameplay change.

## Development pass 8 — bounded synthetic replay

Previous pass verified: Actions run 46822606242 at ee9be01ef5eae97bf24a3b460fadbc7efcbb0b11 passed Linux/Windows native builds, 6,134 assertions each, zero build warnings/errors, editor/export startup and aggregate reporting; Linux PHP 10,000-draw parity passed (148.434 ms, allocator peak 2,097,152 bytes).

Development pass 8: test-only bounded synthetic command replay in C# regression project and PHP CLI fixture. Fixture-owned anchor, exact version and sequence checks, bounded 128 ticks/256 commands, legal spending, deterministic power-of-two RNG and canonical state digest. Independent Python reference: final tick 8, sequence 4, stock 55, spent 18, RNG state f1bbcdcbfa53e123, digest c33fc4716c427914c94bb5d4704cdc16e86077a853631e77ba4fed54e11f69df. Rejection cases cover wrong anchor/version, excessive budgets, duplicate/gapped/late/boundary commands, invalid amounts, insufficient stock and mismatched claims. New CI execution pending. Limits and rules are test-only; no network parser, authenticated anchor, production game rules, receipt transaction, real hosting or restricted reward issuance. Q-07 and REV-02–06 remain open.

The digest encodes length-prefixed ASCII version and anchor IDs followed by signed little-endian int64 ticks, next sequence, stock, spent and unsigned little-endian RNG state. Commands apply before the corresponding tick; end-boundary commands are rejected. The anchor is a constant synthetic identifier, not authentication. The PHP fixture accepts only internal typed arrays and does not parse untrusted network input. Next: validate cross-runtime replay in CI; investigate transaction/idempotency semantics in mock isolation and representative workload only when real reducers exist.

## Development pass 9 — mock transaction and retry semantics

Pass 8 verified at 4fa5856c0226c07064c2a1b8a512a970919b243c, Actions run 46824998596: Linux and Windows each passed 6,152 assertions, zero build warnings/errors, editor smoke, native export/startup, and aggregate reporting. Linux PHP replay passed with the expected digest (0.244 ms fixture runtime); 10,000-draw parity passed (167.276 ms, PHP allocator peak 2,097,152 bytes). Independent Python recomputation in pass 9 confirmed stock 55, spent 18, RNG state f1bbcdcbfa53e123 and the documented digest. No full-game or hosting throughput conclusion.

Development pass 9: isolated C# in-memory transaction fixture under tests/Tower.Core.Checks only. Server-owned synthetic actor/session/opportunity and expected revision; snapshot journal input and bind exact request plus canonical journal fingerprint to a receipt. Independently replay outside the lock, then recheck eligibility and idempotency within the commit lock. Publish balance, consumed opportunity, receipt and revision together as one state replacement; simulated precommit failure leaves all unchanged. Regression cases exercise wrong actor/session/revision, false or ineligible outcomes, exact/lost-response retry, changed body/journal, duplicate opportunities under different request/session IDs, stale progression, later valid progression, injected rollback, and 32-way parallel identical/competing claims. New CI pending. Mock one-unit counter, fixed anchor and revision sequence, lock and in-memory copying are test choices only; no actual item, database, network/authentication, persistence, process-crash safety, cross-worker uniqueness, real Steam or hosting validation. No approved gameplay rule changed.

Next: validate pass 9 CI; extend the mock experiment to durable SQL transactions, uniqueness constraints and retry/disconnect/crash tests in isolated disposable local storage only if available. Actual MariaDB/Hostinger deployment requires separate evidence and approval. Q-07 and REV-02–06 remain open. M01.01 complete, M01.02 in progress, M01.03–04 preparation only.

## Development pass 10 — disposable SQL transactions

Pass 9 verified at 3af2bf0dbc8e808fc1be5f6ecd34fc5b2599bf3c, Actions run 46825600901: 6,181 assertions per platform, zero build warnings/errors, both editor/native export/startup checks, Linux PHP parity/replay and aggregate reporting succeeded. Includes 32-way in-memory identical and competing reward claim tests.

Development pass 10: isolated Python standard-library SQLite transaction experiment at tools/verification-spike/sql_spike.py, using only synthetic preverified inputs and disposable temporary database. Database primary/unique constraints bind request and opportunity per actor; revision compare-and-update plus receipt insert in one transaction; full synchronous setting, prepared statements, connection reopen and process termination before/after commit. 16 competing requests and 16 identical retries are launched via independent subprocesses (up to 8 concurrently). Local Python 3.13.5 / SQLite 3.46.1: two full runs passed 18 checks each; py_compile passed. Initial connection context/explicit close conflict was fixed before successful runs. Added Linux CI execution; new CI pending. This is a generic transaction mechanics experiment, not a replay-to-SQL integration, MariaDB schema, actual authentication, production receipt or real issuance. Local filesystem process termination is not power-loss proof. SQLite chosen as available dependency-free development fixture, not as the game's backend or a replacement for MariaDB.

Next: verify pass 10 CI, consolidate the M01 technical feasibility evidence and remaining decision gates; investigate actual MariaDB/PHP transaction semantics in isolated CI or local tooling before real hosting. Representative workload, provenance, Q-07 and REV-02–06 remain unresolved; no new infrastructure or spending authorized.

## Development pass 11 — PHP/MariaDB compatibility

Pass 10 verified at 75dfc8c1256a8f6adc33767fca1ab331a39247db, Actions run 46826156226: 6,181 C# assertions on both platforms, zero warnings/errors, native editor/export/startup and aggregate status passed; Linux PHP primitive/replay parity and SQLite process recovery (18 checks, SQLite 3.45.1) passed.

Pass 11 adds a CLI-only PHP PDO/InnoDB fixture with actor-row locking, unique receipt/opportunity constraints, conditional revision update, transactional receipt insertion, disconnect before/after commit, exact/conflicting retry, stale/unknown session rejection, eight competing and eight identical subprocess requests, and direct unique-constraint check. Linux CI uses a disposable MariaDB 11.8 container on a random loopback-only port, creates only fixture tables, masks ephemeral passwords and removes the container on exit. Floating 11.8 patch tag is a feasibility choice; actual version logged. Local environment has PHP but lacks MariaDB, Docker and PDO MySQL; new test execution pending. Synthetic preverified inputs only; no real authentication, gameplay, hosting, power-loss proof, production authority or spending.

After CI validation prioritize M01.05 sanitized diagnostics and milestone QC rather than speculative backend implementation. M01.02 practical integrity criterion and M01.03 suspension policy require owner decision before affected architecture. Real gameplay verification, provider capacity and production authority remain unproven. M02 entry remains gated by M01 acceptance.

Pass 11 verified at 6517963199af7f2d2642e8681bdc3884bbd82353, Actions run 46827143916: 6,181 C# assertions per platform, zero warnings/errors, native startup/export, PHP parity, SQLite 18 checks and PHP/PDO MariaDB 18 checks on 11.8.10-MariaDB-ubu2404. Production host capacity and gameplay provenance are not established.
