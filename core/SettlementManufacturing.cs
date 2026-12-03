namespace Tower.Core;

public enum ManufacturingStatus { Ready, MissingInputs, OutputFull, StartingAccess, OrderComplete, TargetReached, Paused }
public enum ProductionMode { Continuous, Quantity, TargetInventory, Paused }

/// <summary>Authored one-output-unit batch. This is a compiled recipe, not a
/// player-supplied input or a production entitlement. Multi-output recipes and
/// recipe selection are not supported yet.</summary>
public sealed record ManufacturingRecipe(string Id,string BuildingId,int Work,
    IReadOnlyList<MaterialAmount> Inputs,MaterialAmount Output,int MinimumHeadquartersLevel)
{
    public IReadOnlyList<MaterialAmount> Outputs {get;} = Array.AsReadOnly(new[]{Output});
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
    public static IReadOnlyList<ManufacturingRecipe> Recipes {get;} =
        Array.AsReadOnly(new[]{WorkshopRecipe,StoneRecipe});
    public static ManufacturingRecipe? FindRecipe(string buildingId) =>
        Recipes.FirstOrDefault(r=>r.BuildingId==buildingId);
    public static ManufacturingRecipe RecipeFor(string buildingId) =>
        FindRecipe(buildingId) ?? throw new ArgumentException("Unknown manufacturing recipe.",nameof(buildingId));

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
