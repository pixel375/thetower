namespace Tower.Core;

/// <summary>Result of a pure prototype transition. Payload must be immutable.</summary>
public sealed record Transition<T>(T State, RandomStreams Streams) where T : notnull;

/// <summary>
/// Reversible in-memory transition foundation. State T and reducer must be immutable
/// and side-effect free. This type does NOT make a mutable reference type atomic,
/// persist a journal, or establish an authoritative session.
/// </summary>
public sealed class DeterministicFrame<T> where T : notnull
{
    public T State { get; }
    public RandomStreams Streams { get; }
    public long CompletedTicks { get; }
    public long NextSequence { get; }

    public DeterministicFrame(T state, RandomStreams streams, long completedTicks = 0, long nextSequence = 0)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(streams);
        if (completedTicks < 0) throw new ArgumentOutOfRangeException(nameof(completedTicks));
        if (nextSequence < 0) throw new ArgumentOutOfRangeException(nameof(nextSequence));
        State = state;
        Streams = streams;
        CompletedTicks = completedTicks;
        NextSequence = nextSequence;
    }

    public DeterministicFrame<T> Apply<TCommand>(OrderedCommand<TCommand> command,
        Func<T, RandomStreams, TCommand, Transition<T>> reducer)
    {
        ArgumentNullException.ThrowIfNull(reducer);
        var cursor = new CommandCursor(CompletedTicks, NextSequence);
        cursor.Accept(command); // Validate order before calling the pure reducer.
        var result = reducer(State, Streams, command.Payload);
        ArgumentNullException.ThrowIfNull(result);
        return new DeterministicFrame<T>(result.State, result.Streams,
            cursor.CompletedTicks, cursor.NextSequence);
    }

    public DeterministicFrame<T> Advance(Func<T, RandomStreams, Transition<T>> reducer)
    {
        ArgumentNullException.ThrowIfNull(reducer);
        long nextTick = checked(CompletedTicks + 1);
        var result = reducer(State, Streams);
        ArgumentNullException.ThrowIfNull(result);
        return new DeterministicFrame<T>(result.State, result.Streams, nextTick, NextSequence);
    }

    /// <summary>Diagnostic snapshot fingerprint; caller supplies canonical payload encoding.</summary>
    public string Fingerprint(PrototypeContent content, string stateSchema,
        Action<CanonicalState, T> encodeState)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(encodeState);
        StableId.Require(stateSchema, nameof(stateSchema));
        return CanonicalState.Digest(writer =>
        {
            writer.Id("tower.local-frame.v1");
            writer.Id(stateSchema);
            writer.Int64(PrototypeContent.SchemaVersion);
            writer.Id(content.RulesVersion);
            writer.Id(content.ContentVersion);
            // Prefix because a hex digest can start with a digit.
            writer.Id("sha256." + content.SourceSha256);
            writer.Id(DeterministicRandom.AlgorithmId);
            writer.Id(RandomStreams.DerivationId);
            writer.Int64(CompletedTicks);
            writer.Int64(NextSequence);
            writer.UInt64(Streams.RootSeed);
            writer.Count(Streams.States.Count);
            // Explicit order even if the underlying collection changes in future.
            foreach (var pair in Streams.States.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                writer.Id(pair.Key);
                writer.UInt64(pair.Value);
            }
            encodeState(writer, State);
        });
    }
}
