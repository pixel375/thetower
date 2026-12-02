namespace Tower.Core;

/// <summary>
/// Converts elapsed host time to a budget of whole simulation ticks with an exact
/// integer remainder. The caller executes every due tick in order; a render frame
/// may not discard ticks. This is a prototype utility, not a final tick-rate decision.
/// Paused commands and authoritative command ordering belong to later simulation work.
/// </summary>
public sealed class SimulationTicks
{
    public int TicksPerSecond { get; }
    public long FractionalUnits { get; private set; }

    public SimulationTicks(int ticksPerSecond, long fractionalUnits = 0)
    {
        if (ticksPerSecond <= 0) throw new ArgumentOutOfRangeException(nameof(ticksPerSecond));
        if (fractionalUnits < 0 || fractionalUnits >= TimeSpan.TicksPerSecond)
            throw new ArgumentOutOfRangeException(nameof(fractionalUnits));
        TicksPerSecond = ticksPerSecond;
        FractionalUnits = fractionalUnits;
    }

    /// <summary>Elapsed is explicit; no wall clock, engine or rendering dependency.</summary>
    public long Accumulate(TimeSpan elapsed, int speed)
    {
        if (elapsed < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(elapsed));
        if (speed is not (0 or 1 or 2 or 4)) throw new ArgumentOutOfRangeException(nameof(speed));
        if (speed == 0) return 0;

        // Compute before assigning state, so overflow cannot partially update the clock.
        long units = checked(elapsed.Ticks * TicksPerSecond * speed + FractionalUnits);
        long wholeTicks = units / TimeSpan.TicksPerSecond;
        FractionalUnits = units % TimeSpan.TicksPerSecond;
        return wholeTicks;
    }
}
