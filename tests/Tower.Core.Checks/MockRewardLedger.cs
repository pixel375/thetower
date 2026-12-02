using Tower.Core;

// Test-only, single-process, single-account fixture. Not a backend or an inventory.
internal sealed class MockRewardLedger
{
    internal const string Actor = "test.actor";
    internal sealed record Request(string Id, string Session, long Revision, long Ticks, string ClaimedDigest);
    internal sealed record Receipt(string RequestId, string Opportunity, long Revision, long Units, string OutcomeDigest);
    private sealed record Session(string Opportunity, long Revision);
    private sealed record Entry(Request Request, string JournalDigest, Receipt Receipt);
    private sealed record State(long Revision, long Balance, Dictionary<string, Entry> Entries, HashSet<string> Consumed);

    private readonly object gate = new();
    // The fixture server owns these sessions, opportunity identities and anchor revisions.
    private readonly Dictionary<string, Session> sessions = new(StringComparer.Ordinal)
    {
        ["test.session-a"] = new("test.opportunity-a", 1),
        ["test.session-alias"] = new("test.opportunity-a", 1),
        ["test.session-stale"] = new("test.opportunity-stale", 1),
        ["test.session-b"] = new("test.opportunity-b", 2)
    };
    private State state = new(1, 0, new(StringComparer.Ordinal), new(StringComparer.Ordinal));

    internal (long Revision, long Balance, int Receipts, int Consumed) Inspect()
    {
        lock (gate) return (state.Revision, state.Balance, state.Entries.Count, state.Consumed.Count);
    }

    private Receipt? Existing(Request request, string journalDigest)
    {
        if (!state.Entries.TryGetValue(request.Id, out var entry)) return null;
        if (entry.Request != request || entry.JournalDigest != journalDigest)
            throw new InvalidOperationException("Idempotency key reused with different input.");
        return entry.Receipt;
    }

    private void RequireEligible(Request request, Session session)
    {
        if (state.Consumed.Contains(session.Opportunity))
            throw new InvalidOperationException("Opportunity already consumed.");
        if (request.Revision != session.Revision || state.Revision != session.Revision)
            throw new InvalidOperationException("Stale or mismatched anchor.");
    }

    internal Receipt Claim(string actor, Request request, IReadOnlyList<OrderedCommand<long>> commands,
        bool failBeforeCommit = false)
    {
        if (actor != Actor || !StableId.IsValid(request.Id) || !sessions.TryGetValue(request.Session, out var session)
            || commands.Count > 256 || request.Ticks < 0 || request.Ticks > 128)
            throw new InvalidOperationException("Invalid mock claim envelope.");
        // Snapshot the input before hashing or running the verifier.
        var journal = commands.ToArray();
        if (journal.Length > 256) throw new InvalidOperationException("Journal too long.");
        string journalDigest = CanonicalState.Digest(w =>
        {
            w.Id("test.journal.v1"); w.Count(journal.Length);
            foreach (var command in journal)
            {
                w.Int64(command.Tick); w.Int64(command.Sequence); w.Int64(command.Payload);
            }
        });

        lock (gate)
        {
            var prior = Existing(request, journalDigest);
            if (prior is not null) return prior;
            RequireEligible(request, session);
        }

        // Never hold the transaction lock while performing replay. The server recomputes
        // the outcome and applies a synthetic eligibility condition, not a client reward amount.
        string outcome = ReplaySpike.Replay(ReplaySpike.Version, ReplaySpike.Anchor, request.Ticks, journal);
        if (outcome != request.ClaimedDigest || outcome != ReplaySpike.Golden)
            throw new InvalidOperationException("Unverified or ineligible outcome.");

        lock (gate)
        {
            // Recheck after verification: another claimant may have won the race.
            var prior = Existing(request, journalDigest);
            if (prior is not null) return prior;
            RequireEligible(request, session);

            const long units = 1; // Mock counter only; no actual keys or collectibles.
            long revision = checked(state.Revision + 1);
            var receipt = new Receipt(request.Id, session.Opportunity, revision, units, outcome);
            var entries = new Dictionary<string, Entry>(state.Entries, StringComparer.Ordinal)
            {
                [request.Id] = new(request, journalDigest, receipt)
            };
            var consumed = new HashSet<string>(state.Consumed, StringComparer.Ordinal) { session.Opportunity };
            var next = new State(revision, checked(state.Balance + units), entries, consumed);

            if (failBeforeCommit) throw new InvalidOperationException("Injected failure before publication.");
            // One in-memory publication: receipt, consumed opportunity, balance and revision.
            state = next;
            return receipt;
        }
    }
}
