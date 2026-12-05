namespace Tower.Core;

public enum RegionalSpecialization { Extraction, Manufacturing }
public sealed record RegionalCenterProposal(SettlementTile Tile,RegionalSpecialization Specialization);
public sealed record RegionalCenterIssue(SettlementTile Tile,PlacementResult Status);
public sealed record RegionalFacilityBenefit(long FacilityId,int BonusPercent);
public sealed record RegionalCoveragePreview(IReadOnlyList<RegionalCenterProposal> Centers,
    IReadOnlyList<RegionalCenterIssue> Issues,IReadOnlyList<RegionalFacilityBenefit> Facilities)
{
    public bool Valid=>Issues.Count==0;
}

/// <summary>Provisional D-07 coverage rules only. Does not install centers,
/// spend resources, grant bonuses, or change settlement/save state.
/// Each center is a one-tile proposal on suitable owned land; overlap of
/// the same specialization does not stack. Ordinary facilities need no coverage.</summary>
public static class RegionalCommandPreview
{
    public const int MinimumHeadquartersLevel=4;
    public const int Radius=4;
    public const int BonusPercent=10;
    public static IReadOnlyList<MaterialAmount> ProposedCost {get;}=
        Array.AsReadOnly(new MaterialAmount[]{new("wood",8),new("processed-stone",4),new("iron-ingot",2)});
    public static bool Covers(SettlementTile center,SettlementTile facility)=>
        Math.Abs((long)center.X-facility.X)+Math.Abs((long)center.Z-facility.Z)<=Radius;

    public static RegionalCoveragePreview Inspect(SettlementSession session,IEnumerable<RegionalCenterProposal> proposed)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(proposed);
        var centers=proposed.Distinct().OrderBy(c=>c.Tile.Z).ThenBy(c=>c.Tile.X)
            .ThenBy(c=>c.Specialization).ToArray();
        if(centers.Any(c=>!Enum.IsDefined(c.Specialization)))
            throw new ArgumentException("Unknown regional specialization.",nameof(proposed));
        var duplicates=centers.GroupBy(c=>c.Tile).Where(g=>g.Count()>1).Select(g=>g.Key).ToHashSet();
        var issues=centers.Select(c=>new RegionalCenterIssue(c.Tile,
            duplicates.Contains(c.Tile)||session.BuildingAt(c.Tile)!=null||session.HasRoad(c.Tile)
                ?PlacementResult.Occupied:session.Region.CheckPlacement(c.Tile,1,1)))
            .Where(i=>i.Status!=PlacementResult.Allowed).Distinct().ToArray();
        var facilities=session.Buildings.Where(b=>
        {
            var def=SettlementSession.Definition(b.TypeId);
            return def.IsExtraction||def.IsManufacturing;
        }).OrderBy(b=>b.Id).Select(b=>
        {
            var def=SettlementSession.Definition(b.TypeId);
            var specialization=def.IsExtraction?RegionalSpecialization.Extraction:RegionalSpecialization.Manufacturing;
            int bonus=issues.Length==0 && centers.Any(c=>c.Specialization==specialization&&Covers(c.Tile,b.Tile))
                ?BonusPercent:0;
            return new RegionalFacilityBenefit(b.Id,bonus);
        }).ToArray();
        return new(Array.AsReadOnly(centers),Array.AsReadOnly(issues),Array.AsReadOnly(facilities));
    }
}
