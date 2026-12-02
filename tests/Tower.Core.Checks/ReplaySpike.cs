using Tower.Core;

// Synthetic internal experiment only. No gameplay rules, client parser, or issuance.
internal static class ReplaySpike
{
    internal const string Version = "test.replay.v1";
    internal const string Anchor = "test.anchor.v1";
    internal const string Golden = "c33fc4716c427914c94bb5d4704cdc16e86077a853631e77ba4fed54e11f69df";
    internal static string Replay(string version, string anchor, long ticks,
        IReadOnlyList<OrderedCommand<long>> commands)
    {
        // Initial state is fixture-owned, never supplied by the journal.
        if (version != Version || anchor != Anchor || ticks < 0 || ticks > 128 ||
            commands.Count > 256)
            throw new InvalidOperationException("Invalid fixture envelope.");
        var cursor = new CommandCursor();
        var rng = new DeterministicRandom(123);
        long stock = 10, spent = 0;
        int next = 0;
        while (cursor.CompletedTicks < ticks)
        {
            while (next < commands.Count && commands[next].Tick <= cursor.CompletedTicks)
            {
                var command = commands[next];
                if (!cursor.CanAccept(command) || command.Payload < 1 ||
                    command.Payload > 16 || command.Payload > stock)
                    throw new InvalidOperationException("Illegal fixture command.");
                stock -= command.Payload;
                spent += command.Payload;
                cursor.Accept(command);
                next++;
            }
            stock += (long)rng.NextBelow(16);
            cursor.CompleteTick();
        }
        if (next != commands.Count)
            throw new InvalidOperationException("Command beyond replay boundary.");
        return CanonicalState.Digest(w =>
        {
            w.Id(Version); w.Id(Anchor); w.Int64(cursor.CompletedTicks);
            w.Int64(cursor.NextSequence); w.Int64(stock); w.Int64(spent);
            w.UInt64(rng.State);
        });
    }
    internal static bool Matches(string version, string anchor, long ticks,
        IReadOnlyList<OrderedCommand<long>> commands, string claimed)
        => string.Equals(Replay(version, anchor, ticks, commands), claimed, StringComparison.Ordinal);
}
