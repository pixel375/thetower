namespace Tower.Core;

/// <summary>Paid optional regional centers. Tile is the identity in this
/// first implementation; specialization is chosen at construction. The
/// coverage provides a nonstacking bonus to matching nearby facilities.</summary>
public sealed partial class SettlementSession
{
    private readonly Dictionary<SettlementTile,RegionalCenterProposal> regionalCenters=new();
    public IReadOnlyList<RegionalCenterProposal> RegionalCenters=>Array.AsReadOnly(
        regionalCenters.Values.OrderBy(c=>c.Tile.Z).ThenBy(c=>c.Tile.X).ToArray());
    public bool HasRegionalCenter(SettlementTile tile)=>regionalCenters.ContainsKey(tile);
    public RegionalCenterProposal? RegionalCenterAt(SettlementTile tile)=>regionalCenters.GetValueOrDefault(tile);
    public bool CanRelocateRegionalCenter(SettlementTile from,SettlementTile to)=>
        !ManagementLocked && regionalCenters.ContainsKey(from) &&
        (from==to || CheckPlacement(to,1,1,false)==PlacementResult.Allowed);
    public int RegionalProductionBonus(ExtractionBuilding building)
    {
        if(regionalCenters.Count==0)return 0;
        var def=Definition(building.TypeId);
        if(!def.IsExtraction && !def.IsManufacturing)return 0;
        var specialization=def.IsExtraction?RegionalSpecialization.Extraction:RegionalSpecialization.Manufacturing;
        foreach(var center in regionalCenters.Values)
            if(center.Specialization==specialization && RegionalCommandPreview.Covers(center.Tile,building.Tile))
                return RegionalCommandPreview.BonusPercent;
        return 0;
    }
    public RegionalCoveragePreview InspectRegionalCoverage()=>RegionalCommandPreview.Inspect(this,RegionalCenters);

    public BuildResult CheckRegionalCenter(SettlementTile tile,RegionalSpecialization specialization)
    {
        if(!Enum.IsDefined(specialization))throw new ArgumentException("Unknown regional specialization.",nameof(specialization));
        if(ManagementLocked)return BuildResult.ExpeditionInProgress;
        if(HeadquartersLevel<RegionalCommandPreview.MinimumHeadquartersLevel)return BuildResult.HeadquartersUnlock;
        var placement=CheckPlacement(tile,1,1,false);
        if(placement==PlacementResult.Occupied)return BuildResult.Occupied;
        if(placement!=PlacementResult.Allowed)return BuildResult.InvalidTerrain;
        // Shared allowance across specializations; no extra permanent gate.
        if(regionalCenters.Count>=HeadquartersLevel)return BuildResult.HeadquartersLimit;
        var next=Inventory.TryBatch(RegionalCommandPreview.ProposedCost,[]);
        if(next==null)return BuildResult.InsufficientMaterials;
        return PreservesStartingAccess(next,buildings.Select(b=>b.TypeId))?BuildResult.Allowed:BuildResult.StartingAccess;
    }
    public BuildResult TryBuildRegionalCenter(SettlementTile tile,RegionalSpecialization specialization)
    {
        var gate=CheckRegionalCenter(tile,specialization);
        if(gate!=BuildResult.Allowed)return gate;
        var next=Inventory.TryBatch(RegionalCommandPreview.ProposedCost,[])!;
        regionalCenters.Add(tile,new(tile,specialization));
        Inventory=next;
        return gate;
    }
    public bool TryRelocateRegionalCenter(SettlementTile from,SettlementTile to)
    {
        if(!CanRelocateRegionalCenter(from,to) || !regionalCenters.TryGetValue(from,out var center))return false;
        if(from==to)return true;
        regionalCenters.Remove(from);
        regionalCenters.Add(to,center with {Tile=to});
        return true;
    }
    // Provisional removal without a refund, matching roads. Rebuilding
    // incurs the normal cost; relocation is free and retains specialization.
    public bool TryRemoveRegionalCenter(SettlementTile tile)=>!ManagementLocked && regionalCenters.Remove(tile);
}
