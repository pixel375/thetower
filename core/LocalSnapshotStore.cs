namespace Tower.Core;

public enum SnapshotOrigin { Missing, Primary, RecoveryBackup }
public sealed record SnapshotRead(SnapshotOrigin Origin, LocalSnapshot? Snapshot);

/// <summary>
/// Single local snapshot scope, with one previous valid revision. Cooperative exclusive
/// lock, optimistic expected fingerprint, same-directory staged write/flush and replace.
/// No save-slot UI, cloud sync, collectible authority or recovery rollback interface.
/// Filesystem guarantees (especially power-loss durability) require platform testing.
/// </summary>
public sealed class LocalSnapshotStore
{
    private readonly string _directory;
    private readonly Guid _scope;
    private string Primary => Path.Combine(_directory, "current.snapshot");
    private string Backup => Path.Combine(_directory, "previous.snapshot");

    public LocalSnapshotStore(string directory, Guid scope)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        if (scope == Guid.Empty) throw new ArgumentException("Empty snapshot scope.", nameof(scope));
        _directory = Path.GetFullPath(directory);
        _scope = scope;
    }

    public SnapshotRead Read()
    {
        using var lease = Acquire();
        return ReadUnderLease();
    }

    /// <summary>
    /// Null expectedFingerprint only creates an empty store. Refuse stale writes,
    /// corrupt/missing-primary recovery state and unknown formats. Recovery is surfaced,
    /// not silently committed as a new revision. Caller must reconcile before repair.
    /// </summary>
    public LocalSnapshot Commit(string? expectedFingerprint, ReadOnlySpan<byte> payload)
    {
        using var lease = Acquire();
        var current = ReadUnderLease();
        if (current.Origin == SnapshotOrigin.RecoveryBackup)
            throw new InvalidOperationException("Recovery required before committing.");
        if (!string.Equals(current.Snapshot?.Fingerprint, expectedFingerprint, StringComparison.Ordinal))
            throw new InvalidOperationException("Snapshot revision changed.");
        LocalSnapshot next = current.Snapshot is null
            ? LocalSnapshot.Initial(_scope, payload)
            : current.Snapshot.Next(payload);
        string stage = Path.Combine(_directory, "stage-" + Guid.NewGuid().ToString("N") + ".tmp");
        bool ownsStage = false;
        try
        {
            using (var stream = new FileStream(stage, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                ownsStage = true;
                stream.Write(next.CopyEncoded());
                stream.Flush(flushToDisk: true);
            }
            if (current.Origin == SnapshotOrigin.Primary)
                File.Replace(stage, Primary, Backup);
            else
                File.Move(stage, Primary);
            return next;
        }
        finally
        {
            // Only our own staging file; never delete another writer's or recovery files.
            if (ownsStage && File.Exists(stage)) File.Delete(stage);
        }
    }

    private FileStream Acquire()
    {
        Directory.CreateDirectory(_directory);
        // Persistent lock file; do not delete it, which could split concurrent lock holders.
        return new FileStream(Path.Combine(_directory, "store.lock"), FileMode.OpenOrCreate,
            FileAccess.ReadWrite, FileShare.None);
    }

    private SnapshotRead ReadUnderLease()
    {
        bool primaryCorrupt = false;
        try
        {
            var primary = ReadCandidate(Primary);
            if (primary is not null) return new SnapshotRead(SnapshotOrigin.Primary, primary);
        }
        catch (FormatException) { primaryCorrupt = true; }

        // Only ordinary missing/corrupt primary falls back. Incompatible schema, wrong
        // scope and I/O/permission errors propagate rather than hide a real problem.
        var backup = ReadCandidate(Backup);
        if (backup is not null) return new SnapshotRead(SnapshotOrigin.RecoveryBackup, backup);
        if (primaryCorrupt) throw new FormatException("Primary corrupt; no valid recovery backup.");
        return new SnapshotRead(SnapshotOrigin.Missing, null);
    }

    private LocalSnapshot? ReadCandidate(string path)
    {
        FileStream stream;
        try { stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read); }
        catch (FileNotFoundException) { return null; }
        using (stream)
        {
            if (stream.Length > LocalSnapshot.MaxEncodedBytes)
                throw new FormatException("Snapshot exceeds prototype size bound.");
            byte[] data = new byte[checked((int)stream.Length)];
            try { stream.ReadExactly(data); }
            catch (EndOfStreamException ex) { throw new FormatException("Truncated snapshot.", ex); }
            if (stream.ReadByte() != -1) throw new FormatException("Snapshot length changed.");
            return LocalSnapshot.Decode(data, _scope);
        }
    }
}
