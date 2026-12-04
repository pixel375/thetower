# M01.03 — Local persistence preparation

Status: provisional single-scope, local-only snapshot utilities. Owner resolved REV-06/B in pass 16; local policy guard added, CI pending. No durable civilization schema, real collectible authority, Steam Cloud, clock policy or autosave/restore gameplay integration has been finalized.

## Prototype envelope and store

- Binary envelope v1: ASCII TWRLOC01 (8 bytes), little-endian signed int32 version, 16-byte .NET Guid encoding, little-endian signed int64 revision, 32-byte previous snapshot SHA-256 (all zeros for revision 1), signed int32 payload length, opaque payload, SHA-256 of all preceding bytes. Prototype payload limit 16 MiB, not a gameplay content or save-size commitment.
- Snapshot scope is a caller-supplied nonempty UUID. It is not yet the final civilization/account ID model. Byte payloads are copied; expected fingerprint compares the exact current revision. No timestamps decide conflict winners. A fingerprint is corruption/compatibility metadata, never authentication or trusted provenance.
- Single directory: current.snapshot, previous.snapshot, persistent store.lock, unique stage files. Cooperating callers take an exclusive file lock. Save stages in the same directory, flushes the file, then uses File.Replace to retain the prior primary (or File.Move for first write). Do not automatically treat abandoned temporary files as committed.
- Read returns primary, missing, or recovery backup. Only missing/corrupt primary permits reading the backup; future envelope formats, wrong scope and I/O failures fail closed. Recovery is surfaced internally, not silently installed or exposed as manual rollback. Writes refuse recovery state and stale expected fingerprints. Preserve corrupt evidence. Explicit RepairFromBackup now revalidates the expected backup under the store lease, refuses healthy or incompatible primary, restores the identical backup revision and retains damaged bytes in a unique corrupt-*.snapshot file when replacing a corrupt primary. The existing previous.snapshot stays valid. Caller-side payload validation and authority reconciliation remain prerequisites; no player rollback UI.
- These are prototype file-level semantics, not proven filesystem/power-loss durability. Test on supported Windows/Linux filesystems and Steam Deck; multi-file transactions, directory fsync/OS crash behavior, longer rotating backups, migration, verified reward receipts and deletion tombstones remain open.
- Final design must separate ordinary civilization progression, portable preferences, device settings, local recovery data, and cached references to server-owned collectibles. Do not store authoritative keys, item ownership or issue receipts in local saves as proof. No cloud merge by summing rewards; divergent revisions require explicit conflict resolution. A stale local backup must never resurrect deleted civilizations or consumed/transferred items.
- No gameplay save payload, authoritative reward mutation, cloud sync, suspension policy or restore UI is implemented by these utilities. Never put real personal save data or credentials in this public repository.

## Acceptance follow-up

Initial snapshot fixtures verified on both platforms (0ddf163, run 46820880886, 6,108 assertions per platform); expanded repair/conflict fixtures await CI. Define stable civilization/account identities and revision ancestry graph with owner-approved REV-06; select versioned gameplay payload and migration policy; complete recovery integration, quarantine/backup retention, autosave/checkpoints, offline time accounting, tombstones and authoritative reconciliation. Gate real collectible flows on M09. No release claims.

## Conservative comparison

SnapshotRelations.Compare distinguishes DifferentScope, Identical, LeftIsDirectParent, RightIsDirectParent, DifferentAtSameRevision, and UnprovenAncestry. A direct parent requires adjacent revisions plus matching parent fingerprint; a higher revision number or a gap does not prove ancestry. Restore of a lost local revision can produce a detectable fork if a device retains the former branch. Full history, cloud selection and conflict resolution remain separate tasks; the local hash cannot authenticate gameplay. The guarded repair is local plumbing only, not a guarantee against user-induced corruption or rollback. Never restore authoritative keys, receipts or collectible ownership from these snapshots.

Previous persistence source commit 0ddf16345c4e8df775a8e29c4177b594e0e3ceae verified by successful native-validation status and Actions run 46820880886. Both Linux and Windows matrix jobs, regression console (6,108 assertions per platform), editor startup/native export/startup steps and aggregate report succeeded; build logs showed zero warnings/errors. This is evidence for that revision only.

Follow-up source commit 9df4ac4fee56551f5a7c5649970ef1cdf9d0c8e3 adds guarded RepairFromBackup, shared staged install and SnapshotRelations comparison. Repair checks expected backup fingerprint under the cooperative lease, refuses healthy/incompatible/wrong-scope primary, restores exact backup revision rather than creating new progression, retains valid backup and quarantines damaged primary separately. Direct ancestry requires both adjacent revision and exact parent fingerprint; identical revisions, same-revision forks, different scopes and unproven ancestry are distinguished. No automatic cloud winner selection. Added disposable-directory regression fixtures for healthy-primary rejection, wrong fingerprint, corrupt/missing-primary repair, evidence preservation, repeated repair refusal, resumed commits and forks, incompatible format and scope. Five source consistency checks passed; latest C# tests and native exports still require CI. Repair requires caller-side ordinary payload validation and independent authority reconciliation; it is not exposed in game UI, does not prevent deliberately induced offline rollback, and does not certify legitimate progression. Quarantine retention, full ancestry history, actual power-loss durability, save schema, clock accounting, cloud conflict UI, deletion tombstones and REV-06/Q-07 remain open. No gameplay, external deployment, collectible issuance or spending.

2026-12-02: source 9df4ac4fee56551f5a7c5649970ef1cdf9d0c8e3 passed native validation, Actions run 46821974046. Inspected both platform jobs/logs: 6,133 assertions per platform including guarded repair and revision comparison, zero build warnings/errors, native export/startup and aggregate reporting succeeded. Evidence applies to that tested revision only.

## Confirmed activity boundary

Owner clarification REV-06/B (2026-12-02): each civilization may retain its own suspended expedition, but only one expedition may be running at a time. While an expedition is running, settlement management and civilization switching are unavailable. Once suspended, the player may switch to and play another independent civilization; the suspended civilization's settlement management stays locked until its expedition is resumed and finished or explicitly withdrawn. Suspended participating loadouts remain locked against ordinary transfers. Preserve automatic production, checkpoints, already banked rewards, no rerolls, no unfinished-wave reward on suspension, and authoritative deletion/ownership reconciliation. Cross-device enforcement for restricted online rewards remains an M09 requirement; ordinary offline play remains available.

CivilizationActivityPolicy is a pure immutable transition guard keyed by provisional nonempty civilization UUIDs. Reject duplicates, unknown/invalid states and more than one running expedition when constructing an activity view. This does not establish durable atomic multi-civilization persistence or a cross-device lease. A coordinating layer must serialize activity transitions with actual checkpoint and reward settlement, validate restored payloads and reconcile authoritative restricted ownership before enabling restricted online actions. No automatic cloud merge or deletion/transfer bypass. The transition Complete/Withdraw only changes the activity view; it grants nothing. Actual checkpoint, clock, save schema and UI integration remain M04/later work.


### Schema 6 — manufacturing allocation credit
The same atomic payload now includes ManufacturingCredits (facility ID → bounded signed fixed-point scheduling credit). Credits are not stock or currency. Reject zero entries, out-of-range credits, orphan/non-manufacturing IDs, paused/completed quantity orders. Schemas 2–5 load with an empty ledger and cannot claim nonempty future credits. Carry valid credits while production temporarily stalls; order replacement, completion and demolition clear the corresponding entry. No new resource or building identities; all existing content versions retained. Schema 6 verification pending.


### Schema 7 — first P1 manufacturing content
Historical schemas 2–6 must have industry v11 and material catalog v2 with exact six stock IDs and no stone-processing plant or processed-stone entry. Migrate by adding zero processed-stone stock and replacing versions with industry v12/material catalog v3; capacity recomputed from actual authored warehouses. Schema 7 contains the new facility and stock in the same atomic snapshot. Existing ledger and all expedition checkpoints retained. CI pending.


### Schema 8 — coal and protected deposit conversion
Region v4 reuses two former permanently protected rock tiles; schema 7 and earlier must contain region v3, no coal stock/facilities and no occupancy on the converted rock tiles. After prior schema migration, add zero coal to the exact v3 inventory, update industry v13/material v4/region v4, derive coal capacity from restored raw warehouses. Preserve all existing deposit IDs and neighboring preview generation. Oil remains nonextractable. Native verification pending.


### Schema 9 — liquid storage and oil
Preserve enum identities Raw/Crafted/Expedition; append Liquid. Migrate exact schema-8 industry v13/material v4/region v4 (including sequential older migrations) by adding zero oil and moving to industry v14/material v5, unchanged region v4. Reject future oil pump, tank, oil binding or stock in older schemas. Liquid capacity derived only from actual tank records; base zero, overcapacity stock retained. No new separate save ledger. Verification pending.


### Schema 10 — selected manufacturing recipe and ingots
Add optional RecipeId on building records (empty is canonical default). Non-manufacturing records must have empty selection; alternate must match compiled facility recipe and HQ, and active recipe defines work bound. Schema 9 and earlier cannot contain nonempty RecipeId, smelter or ingot entries; migrate exact v9 catalog by adding zero ingots and updating industry v15/material v6, unchanged region. Persist selection with existing order, credit, inventory and offline anchor. Verification pending.


Schema 10 verification: native run 47176385036 on 51204547 passed both platforms (10,757 core checks, smelter production, native persistence and forced termination recovery). This is scoped prototype verification; no cloud or production authority claim.


### Schema 11 — refined fuel and refinery
Exact historical schema 10 industry v15/material v6 (or sequentially migrated earlier state) adds zero refined fuel, moves to industry v16/material v7, region unchanged. Reject historical refinery records and future fuel stock. Existing RecipeId, orders, credits, oil and ingots remain intact. Fuel capacity is derived per liquid material from current tanks, retaining overcapacity after demolition. Native verification pending.


Schema 11 verified: run 47188178414 passed both platforms, 10,785 core assertions, native refinery and crash recovery.

### Schema 12 — first manufactured components
Exact schema 11 industry v16/material v7 migrates to industry v17/material v8 with zero copper wire and iron plate, preserving selected recipes, fuel stock, credits and existing industry. Reject historical factory records or future component stock; capacity derived from authored crafted stock and warehouses. Native verification pending.


Schema 12 verified on native run 47189755086, both platforms (10,808 core assertions, manufacturing plant, native persistence and crash recovery). Consolidated mixed-chain save/online/offline test added; verification pending. No schema change in QC pass.


### Schema 13 — live electricity
Exact v12 industry v17/material v8 migrates to industry v18/material v9 with zero gears and empty power carry/cursor; reject earlier generator/gear records or nonempty power state. New snapshots bind fractional work to actual powered recipe/order and prepaid fuel to generator/coal/yield. Persist sorted carries and cursor with inventory and whole progress. Native CI pending.


Schema14: exact industry v18/material v9 schema13 migrates to v19, no new quantities or credits; reject oil/solar records in historical schemas. Validate fuel identity and rate against actual generator type; renewables cannot hold fuel carry. Native CI pending.
