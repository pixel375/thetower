namespace Tower.Core;

/// <summary>Provisional independent manufacturing efficiency branches.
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
    public static int MaterialSavings(int nodes)=>nodes switch
    {
        0=>0,1=>1000,2=>2000,
        _=>throw new ArgumentOutOfRangeException(nameof(nodes))
    };
    public static IReadOnlyList<MaterialAmount> MaterialNodeCost(int tier)=>SettlementProgression.NodeCost(tier);
    public static bool ValidMaterialOwnership(ExtractionBuilding b,int hqLevel)=>
        b.MaterialEfficiencyNodes>=0 && b.MaterialEfficiencyNodes<=2 &&
        b.MaterialEfficiencyNodes<=SettlementProgression.MaximumTier(hqLevel) &&
        b.MaterialEpochBatches>=0 && b.MaterialEpochBatches<=b.LifetimeOutput &&
        (b.MaterialEfficiencyNodes==0?b.MaterialEpochBatches==0:
            SettlementManufacturing.FindRecipe(b.TypeId,b.RecipeId)!=null);
    public static ManufacturingBatchDemand BatchDemand(ExtractionBuilding b)
    {
        var recipe=SettlementManufacturing.ActiveRecipe(b);
        return new(b.Id,recipe,b.Mode,b.OrderUnits)
        {
            MaterialEpoch=b.MaterialEfficiencyNodes==0?null:
                new MaterialEfficiencyEpoch(b.Id,b.TypeId,recipe.Id,MaterialSavings(b.MaterialEfficiencyNodes),b.MaterialEpochBatches)
        };
    }
    public static IReadOnlyList<MaterialAmount> NextMaterialCosts(ExtractionBuilding b)=>BatchDemand(b).CompletionInputs();
    // Provisional yield bonus, NOT an identical percentage fuel-cost discount.
    public static int FuelYieldBonus(int nodes)=>nodes switch
    {
        0=>0,1=>10,2=>20,
        _=>throw new ArgumentOutOfRangeException(nameof(nodes))
    };
    public static long FuelYield(long authored,int nodes)
    {
        int bonus=FuelYieldBonus(nodes);
        if(authored<0 || (authored==0 && nodes!=0))throw new ArgumentOutOfRangeException(nameof(authored));
        return checked((long)((System.Numerics.BigInteger)authored*(100+bonus)/100));
    }
    public static IReadOnlyList<MaterialAmount> FuelNodeCost(int tier)=>SettlementProgression.NodeCost(tier);
    public static bool ValidFuelOwnership(ExtractionBuilding b,int hqLevel)=>
        b.FuelEfficiencyNodes>=0 && b.FuelEfficiencyNodes<=2 &&
        b.FuelEfficiencyNodes<=SettlementProgression.MaximumTier(hqLevel) &&
        (b.FuelEfficiencyNodes==0 || SettlementSession.GeneratorFuel(b.TypeId)!=null);
    public static int DisplayLevel(ExtractionBuilding b)=>
        checked(SettlementProgression.DisplayLevel(b.PurchasedNodes)+b.PowerEfficiencyNodes+b.MaterialEfficiencyNodes+b.FuelEfficiencyNodes);
}
