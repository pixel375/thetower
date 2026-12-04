namespace Tower.Core;

/// <summary>Provisional dedicated power research branch. The material branch
/// stays disabled until fractional ingredient accounting is resolved.
/// All research belongs to an individual facility, never its type.</summary>
public static class IndustrialResearch
{
    public static bool SupportsPower(string typeId)=>SettlementManufacturing.Recipes.Any(r=>
        r.BuildingId==typeId && r.RequiredPower>0);
    public static int PowerSavings(int nodes)=>nodes switch
    {
        0=>0,1=>1000,2=>2000,
        _=>throw new ArgumentOutOfRangeException(nameof(nodes))
    };
    public static IReadOnlyList<MaterialAmount> PowerNodeCost(int tier)=>SettlementProgression.NodeCost(tier);
    public static bool ValidPowerOwnership(ExtractionBuilding b,int hqLevel)=>
        b.PowerEfficiencyNodes>=0 && b.PowerEfficiencyNodes<=2 &&
        b.PowerEfficiencyNodes<=SettlementProgression.MaximumTier(hqLevel) &&
        (b.PowerEfficiencyNodes==0 || SupportsPower(b.TypeId));
    public static int DisplayLevel(ExtractionBuilding b)=>
        checked(SettlementProgression.DisplayLevel(b.PurchasedNodes)+b.PowerEfficiencyNodes);
}
