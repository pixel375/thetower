# M01 — Foundation quality-control and entry gates

Working review after verified pass 11; pass 12 diagnostics and export tests pending. Not milestone acceptance.

| Subpass | Verified evidence | Remaining work |
| --- | --- | --- |
| M01.01 | Native Linux/Windows build, export/startup, free CI | Actual Deck hardware and release checks later |
| M01.02 | Embedded bootstrap content, deterministic ticks/RNG/commands/hashes, cross-runtime synthetic parity | Q-07 practical criterion; finalize prototype contracts/localization and inspect export boundary |
| M01.03 | Snapshot integrity, staged writes, revision comparison, guarded repair | REV-06 owner policy; civilization identity, payload/checkpoint/clock/cloud/ownership boundaries |
| M01.04 | PHP/C# parity, C# mock concurrency, SQLite process recovery | PDO/InnoDB CI verified; actual gameplay provenance, representative workload, provider capacity and production authority |
| M01.05 | Repeatable core regression console and native smoke CI | Initial sanitized opt-in JSON diagnostics and export audit added in pass 12; benchmark conventions, test isolation, consolidated QC remain |

## Owner decisions before affected architecture commitments

- REV-04 / Q-07: proposed practical criterion is no loose editable gameplay overrides in shipped builds; no claim of absolute local tamper prevention; independently verified restricted online rewards. Confirm before closing M01.02.
- REV-06: decide whether a suspended expedition in one civilization blocks starting or resuming an expedition in another. Preserve one active expedition and explicitly protect suspended loadouts; no implicit policy.
- REV-02/03/05: candidate bounded independent PHP verification from server-owned validated progression, one authority per restricted record, deny restricted grants absent proof. Ordinary offline play remains available. Production validation and approval separate at M09.

## M02 entry

Complete M01 QC and unresolved prerequisite decisions first; then build settlement prototype within approved blueprint. Reconcile HQ/research placement, starter role, base/branch tier terminology and minimum starting recipe graph before implementing affected features. Do not make production deployment a prerequisite for ordinary local prototype gameplay. No release, scope, budget or hosting commitment.

Pass 11 verified at 6517963199af7f2d2642e8681bdc3884bbd82353, Actions run 46827143916: 6,181 C# assertions per platform, zero warnings/errors, native startup/export, PHP parity, SQLite 18 checks and PHP/PDO MariaDB 18 checks on 11.8.10-MariaDB-ubu2404. Production host capacity and gameplay provenance are not established.

Pass 12 begins M01.05 reversible preparation: allowlisted opt-in bootstrap JSON diagnostics with schema/game/content/rules versions, catalog counts/fingerprint and fixed RNG probe; local-only explicit button, disclosure and success/failure text. No account IDs, raw logs, device info, saves or uploads. Adds eight core assertions, English translation/source consistency checks, game reference audit, exported executable/PCK and loose development-file audit, and named resource absence checks in runtime smoke. Current fixed filename overwrites prior report; game version is provisional and guarded by source check. Full PCK inventory, user-driven UI test, diagnostic write failure simulation, gameplay metrics, benchmark harness, accessibility and commercial release checks remain open. New C# and native CI execution pending.
