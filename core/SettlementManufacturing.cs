namespace Tower.Core;

public enum ManufacturingStatus { Ready, MissingInputs, OutputFull, StartingAccess, OrderComplete, TargetReached, Paused }
public enum ProductionMode { Continuous, Quantity, TargetInventory, Paused }

/// <summary>Authored one-output-unit batch. This is a compiled recipe, not a
/// player-supplied input or a production entitlement. One active recipe per
/// facility; multi-output batches are not supported yet.</summary>
public sealed record ManufacturingRecipe(string Id,string BuildingId,int Work,
    IReadOnlyList<MaterialAmount> Inputs,MaterialAmount Output,int MinimumHeadquartersLevel)
{
    public IReadOnlyList<MaterialAmount> Outputs {get;} = Array.AsReadOnly(new[]{Output});
    public long RequiredPower {get;init;}
}

/// <summary>Compiled, provisional starter recipe. Work is integer simulation work, not real-world time.
/// Inputs and outputs commit together at completion, with no pre-consumed ingredients.</summary>
public static class SettlementManufacturing
{
    public const string WorkshopId = "workshop";
    public const string RecipeId = "make-plank";
    public const int RequiredWork = 6;
    public const int MinimumHeadquartersLevel = 1;
    public static IReadOnlyList<MaterialAmount> Inputs { get; } =
        Array.AsReadOnly(new MaterialAmount[] { new("wood", 2) });
    public static IReadOnlyList<MaterialAmount> Outputs { get; } =
        Array.AsReadOnly(new MaterialAmount[] { new("plank", 1) });

    public static ManufacturingRecipe WorkshopRecipe {get;} =
        new(RecipeId,WorkshopId,RequiredWork,Inputs,Outputs[0],MinimumHeadquartersLevel);
    public const string StonePlantId="stone-processing-plant";
    public const string ProcessedStoneId="processed-stone";
    public static ManufacturingRecipe StoneRecipe {get;} =
        new("process-stone",StonePlantId,8,Array.AsReadOnly(new MaterialAmount[]{new("stone",2)}),
            new MaterialAmount(ProcessedStoneId,1),1);
    public const string SmelterId="smelter";
    public static ManufacturingRecipe CopperRecipe {get;} =
        new("smelt-copper",SmelterId,10,Array.AsReadOnly(new MaterialAmount[]{new("copper",2),new("coal",1)}),
            new MaterialAmount("copper-ingot",1),1);
    public static ManufacturingRecipe IronRecipe {get;} =
        new("smelt-iron",SmelterId,12,Array.AsReadOnly(new MaterialAmount[]{new("iron",2),new("coal",1)}),
            new MaterialAmount("iron-ingot",1),1);
    public const string RefineryId="oil-refinery";
    public const string RefinedFuelId="refined-fuel";
    public static ManufacturingRecipe FuelRecipe {get;} =
        new("refine-fuel",RefineryId,10,Array.AsReadOnly(new MaterialAmount[]{new("oil",2)}),
            new MaterialAmount(RefinedFuelId,1),1);
    public const string FactoryId="manufacturing-plant";
    public static ManufacturingRecipe WireRecipe {get;} =
        new("make-copper-wire",FactoryId,8,Array.AsReadOnly(new MaterialAmount[]{new("copper-ingot",1)}),
            new MaterialAmount("copper-wire",1),1);
    public static ManufacturingRecipe PlateRecipe {get;} =
        new("make-iron-plate",FactoryId,10,Array.AsReadOnly(new MaterialAmount[]{new("iron-ingot",1)}),
            new MaterialAmount("iron-plate",1),1);
    public static ManufacturingRecipe GearRecipe {get;} =
        new ManufacturingRecipe("make-gears",FactoryId,12,Array.AsReadOnly(new MaterialAmount[]{new("iron-plate",1)}),
            new MaterialAmount("gears",1),1){RequiredPower=40};
    public static IReadOnlyList<ManufacturingRecipe> Recipes {get;} =
        Array.AsReadOnly(new[]{WorkshopRecipe,StoneRecipe,CopperRecipe,IronRecipe,FuelRecipe,WireRecipe,PlateRecipe,GearRecipe});
    public static ManufacturingRecipe? FindRecipe(string buildingId) =>
        Recipes.FirstOrDefault(r=>r.BuildingId==buildingId);
    public static ManufacturingRecipe RecipeFor(string buildingId) =>
        FindRecipe(buildingId) ?? throw new ArgumentException("Unknown manufacturing recipe.",nameof(buildingId));
    public static IReadOnlyList<ManufacturingRecipe> EligibleRecipes(string buildingId,int hqLevel)=>
        Array.AsReadOnly(Recipes.Where(r=>r.BuildingId==buildingId && r.MinimumHeadquartersLevel<=hqLevel).ToArray());
    // Empty ID is canonical storage for the first authored recipe; old saves
    // therefore retain their original recipe without synthetic orders.
    public static ManufacturingRecipe? FindRecipe(string buildingId,string recipeId)=>
        recipeId==""?FindRecipe(buildingId):Recipes.FirstOrDefault(r=>r.BuildingId==buildingId && r.Id==recipeId);
    public static ManufacturingRecipe ActiveRecipe(ExtractionBuilding building)
    {
        var recipe=FindRecipe(building.TypeId,building.RecipeId)
            ??throw new ArgumentException("Unknown active manufacturing recipe.");
        return building.PowerEfficiencyNodes==0 || recipe.RequiredPower==0?recipe:
            IndustrialEfficiency.Project(recipe.BuildingId,recipe.Id,
                new IndustrialEfficiencyRates(0,IndustrialResearch.PowerSavings(building.PowerEfficiencyNodes)));
    }

    // A temporary numeric UI/validation bound, not a final economic limit.
    public const long MaximumRequestedUnits = 1_000_000;

    public static bool ValidOrder(ProductionMode mode, long units) => mode switch
    {
        ProductionMode.Continuous or ProductionMode.Paused => units == 0,
        ProductionMode.Quantity or ProductionMode.TargetInventory => units >= 1 && units <= MaximumRequestedUnits,
        _ => false
    };

    public static ManufacturingStatus CheckGoal(ProductionMode mode, long remainingOrTarget, long stock)
    {
        if (stock < 0 || remainingOrTarget < 0) throw new ArgumentOutOfRangeException();
        return mode switch
        {
            ProductionMode.Continuous => ManufacturingStatus.Ready,
            ProductionMode.Paused => ManufacturingStatus.Paused,
            ProductionMode.Quantity => remainingOrTarget == 0 ? ManufacturingStatus.OrderComplete : ManufacturingStatus.Ready,
            ProductionMode.TargetInventory => stock >= remainingOrTarget ? ManufacturingStatus.TargetReached : ManufacturingStatus.Ready,
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };
    }

    public static int WorkPerSecond(int purchasedNodes)
    {
        if (purchasedNodes is < 0 or > 2) throw new ArgumentOutOfRangeException(nameof(purchasedNodes));
        return 1 + purchasedNodes;
    }

    public static ManufacturingStatus CheckMaterials(SettlementInventory inventory) =>
        CheckMaterials(inventory,WorkshopRecipe);

    public static ManufacturingStatus CheckMaterials(SettlementInventory inventory,ManufacturingRecipe recipe)
    {
        foreach (var input in recipe.Inputs)
            if (inventory.Get(input.ResourceId).Quantity < input.Quantity) return ManufacturingStatus.MissingInputs;
        foreach (var output in recipe.Outputs)
        {
            var stock = inventory.Get(output.ResourceId);
            if (stock.Capacity is long cap && (stock.Quantity > cap || output.Quantity > cap - stock.Quantity))
                return ManufacturingStatus.OutputFull;
        }
        return ManufacturingStatus.Ready;
    }
}
