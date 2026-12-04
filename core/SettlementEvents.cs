namespace Tower.Core;

/// <summary>Provisional beneficial-only industrial event schedule. Pure elapsed
/// industrial time; no wall-clock dependency, destructive outcomes, manual claim,
/// or collectible issuance. Integrated with the live and offline industry reducer.</summary>
public readonly record struct SettlementEventWindow(long EventOrdinal,bool Active,int SecondsUntilChange,bool BonusWorkNextSecond);
public readonly record struct SettlementEventAdvance(long ElapsedSeconds,long BonusExtractionWork);
public static class SettlementEvents
{
    public const string Version="settlement-events-v1";
    public const int IntervalSeconds=3600;
    public const int DurationSeconds=120;
    public const int BonusWorkInterval=5;

    // The first event starts after one complete hour of simulated industry.
    // At a boundary the next second belongs to the new interval.
    public static SettlementEventWindow Inspect(long elapsedSeconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(elapsedSeconds);
        int phase=(int)(elapsedSeconds%IntervalSeconds);
        long ordinal=elapsedSeconds/IntervalSeconds;
        bool active=ordinal>0 && phase<DurationSeconds;
        return new(active?ordinal:0,active,
            active?DurationSeconds-phase:IntervalSeconds-phase,
            active && (phase+1)%BonusWorkInterval==0);
    }

    // Counts productive opportunities, not guaranteed materials. The live
    // extraction reducer must still enforce ownership and stock capacity.
    // Arithmetic is bounded even at long.MaxValue: at most 24 ticks/hour.
    private static long BonusBefore(long elapsedSeconds)
    {
        if(elapsedSeconds<=IntervalSeconds)return 0;
        long afterFirst=elapsedSeconds-IntervalSeconds;
        return afterFirst/IntervalSeconds*(DurationSeconds/BonusWorkInterval)
            +Math.Min(afterFirst%IntervalSeconds,DurationSeconds)/BonusWorkInterval;
    }

    public static SettlementEventAdvance Advance(long elapsedSeconds,long seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(elapsedSeconds);
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        long end=checked(elapsedSeconds+seconds);
        return new(end,BonusBefore(end)-BonusBefore(elapsedSeconds));
    }
}
