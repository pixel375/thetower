namespace Tower.Core;

/// <summary>
/// Prototype internal command envelope. Tick is the number of completed ticks.
/// Commands at the same boundary execute in monotonically increasing sequence order,
/// including while paused. Payload and command legality are validated by the reducer.
/// This is not the final save format, wire protocol or trusted online verification.
/// </summary>
public sealed record OrderedCommand<T>(long Tick, long Sequence, T Payload);

/// <summary>Deterministic ordering validation independent of the renderer and wall clock.</summary>
public sealed class CommandCursor
{
    public long CompletedTicks { get; private set; }
    public long NextSequence { get; private set; }

    public CommandCursor(long completedTicks = 0, long nextSequence = 0)
    {
        if (completedTicks < 0) throw new ArgumentOutOfRangeException(nameof(completedTicks));
        if (nextSequence < 0) throw new ArgumentOutOfRangeException(nameof(nextSequence));
        CompletedTicks = completedTicks;
        NextSequence = nextSequence;
    }

    /// <summary>
    /// Accept ordering only. Callers must separately validate and atomically apply gameplay.
    /// Invalid input never mutates the cursor. No sorting or silently skipping sequence gaps.
    /// </summary>
    public bool CanAccept<T>(OrderedCommand<T> command)
        => command is not null && command.Tick == CompletedTicks &&
           command.Sequence == NextSequence && NextSequence < long.MaxValue;

    public void Accept<T>(OrderedCommand<T> command)
    {
        if (!CanAccept(command)) throw new InvalidOperationException("Invalid command order or tick boundary.");
        NextSequence = checked(NextSequence + 1);
    }

    /// <summary>Call only after one deterministic tick has successfully executed.</summary>
    public void CompleteTick() => CompletedTicks = checked(CompletedTicks + 1);
}
