# M01.03 — Local persistence preparation

Status: provisional single-scope, local-only snapshot utilities. The owner has not resolved REV-06 (cross-civilization active/suspended run policy). No durable civilization schema, real collectible authority, Steam Cloud, clock policy or autosave/restore gameplay integration has been finalized.

## Prototype envelope and store

- Binary envelope v1: ASCII TWRLOC01 (8 bytes), little-endian signed int32 version, 16-byte .NET Guid encoding, little-endian signed int64 revision, 32-byte previous snapshot SHA-256 (all zeros for revision 1), signed int32 payload length, opaque payload, SHA-256 of all preceding bytes. Prototype payload limit 16 MiB, not a gameplay content or save-size commitment.
- Snapshot scope is a caller-supplied nonempty UUID. It is not yet the final civilization/account ID model. Byte payloads are copied; expected fingerprint compares the exact current revision. No timestamps decide conflict winners. A fingerprint is corruption/compatibility metadata, never authentication or trusted provenance.
- Single directory: current.snapshot, previous.snapshot, persistent store.lock, unique stage files. Cooperating callers take an exclusive file lock. Save stages in the same directory, flushes the file, then uses File.Replace to retain the prior primary (or File.Move for first write). Do not automatically treat abandoned temporary files as committed.
- Read returns primary, missing, or recovery backup. Only missing/corrupt primary permits reading the backup; future envelope formats, wrong scope and I/O failures fail closed. Recovery is surfaced internally, not silently installed or exposed as manual rollback. Writes refuse recovery state and stale expected fingerprints. Preserve corrupt evidence; controlled repair and reconciliation remain pending.
- These are prototype file-level semantics, not proven filesystem/power-loss durability. Test on supported Windows/Linux filesystems and Steam Deck; multi-file transactions, directory fsync/OS crash behavior, longer rotating backups, migration, verified reward receipts and deletion tombstones remain open.
- Final design must separate ordinary civilization progression, portable preferences, device settings, local recovery data, and cached references to server-owned collectibles. Do not store authoritative keys, item ownership or issue receipts in local saves as proof. No cloud merge by summing rewards; divergent revisions require explicit conflict resolution. A stale local backup must never resurrect deleted civilizations or consumed/transferred items.
- No gameplay save payload, authoritative reward mutation, cloud sync, suspension policy or restore UI is implemented by these utilities. Never put real personal save data or credentials in this public repository.

## Acceptance follow-up

Verify actual .NET fixtures on both platforms. Define stable civilization/account identities and revision ancestry graph with owner-approved REV-06; select versioned gameplay payload and migration policy; implement recoverable repair, backup retention, autosave/checkpoints, offline time accounting, tombstones and authoritative reconciliation. Gate real collectible flows on M09. No release claims.
