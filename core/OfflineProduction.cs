namespace Tower.Core;

public readonly record struct OfflineMaterialChange(string MaterialId,long Before,long After)
{
    public long NetChange=>After-Before;
}
public readonly record struct OfflineWorkshopStatus(long BuildingId,ManufacturingStatus Status);
public sealed record OfflineProductionReport(long ElapsedSeconds,long SimulatedSeconds,long SkippedIdleSeconds,
    IReadOnlyList<OfflineMaterialChange> MaterialChanges,IReadOnlyList<OfflineWorkshopStatus> Workshops,
    IReadOnlyList<string> FullMaterials)
{
    // Counts industrial seconds with admitted demand exceeding actual supply,
    // including provably stalled blackout intervals. Not a persisted ledger.
    public long PowerShortageSeconds {get;init;}
    public IReadOnlyList<IndustrialMaterialFlow> GrossMaterialFlow {get;init;}=Array.Empty<IndustrialMaterialFlow>();
}

/// <summary>In-memory UTC high-water clock for ordinary offline production.
/// Persist the returned anchor atomically with the resulting settlement in
/// the later save layer. Never use this for combat ticks or restricted grants.</summary>
public sealed class OfflineProductionClock
{
    public DateTimeOffset AnchorUtc { get; private set; }
    public OfflineProductionClock(DateTimeOffset anchor)=>AnchorUtc=anchor.ToUniversalTime();

    public OfflineProductionReport CatchUp(SettlementSession settlement,DateTimeOffset observed)
    {
        ArgumentNullException.ThrowIfNull(settlement);
        var now=observed.ToUniversalTime();
        long seconds=now<=AnchorUtc?0:(now-AnchorUtc).Ticks/TimeSpan.TicksPerSecond;
        var report=settlement.AdvanceOffline(seconds);
        // Preserve fractional seconds and never rewind on a clock rollback.
        AnchorUtc=AnchorUtc.AddTicks(checked(seconds*TimeSpan.TicksPerSecond));
        return report;
    }
}
