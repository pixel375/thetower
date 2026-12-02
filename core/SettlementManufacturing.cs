namespace Tower.Core;

public enum ManufacturingStatus { Ready, MissingInputs, OutputFull, StartingAccess }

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

    public static int WorkPerSecond(int purchasedNodes)
    {
        if (purchasedNodes is < 0 or > 2) throw new ArgumentOutOfRangeException(nameof(purchasedNodes));
        return 1 + purchasedNodes;
    }

    public static ManufacturingStatus CheckMaterials(SettlementInventory inventory)
    {
        foreach (var input in Inputs)
            if (inventory.Get(input.ResourceId).Quantity < input.Quantity) return ManufacturingStatus.MissingInputs;
        foreach (var output in Outputs)
        {
            var stock = inventory.Get(output.ResourceId);
            if (stock.Capacity is long cap && (stock.Quantity > cap || output.Quantity > cap - stock.Quantity))
                return ManufacturingStatus.OutputFull;
        }
        return ManufacturingStatus.Ready;
    }
}
