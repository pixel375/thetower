namespace Tower.Core;

public enum UpgradeResult { Allowed, UnknownBuilding, Complete, HeadquartersTier, PlayerLevel, InsufficientMaterials, StartingAccess, UnknownAttribute, RecipeUnavailable, ExpeditionInProgress }

public enum IndustrialEffectKind { Extraction, Manufacturing, Storage, Generation }

/// <summary>Nominal effect of this facility's purchased nodes, not a
/// prediction of actual throughput. A next effect does not imply affordability
/// or eligibility. Richness, available inputs, power and capacity still apply.</summary>
public sealed record IndustrialUpgradeEffect(IndustrialEffectKind Kind,long Current,long? Next);

/// <summary>Provisional individual two-node linear branch; actual nodes, costs and presentation
/// can expand without introducing an independent purchased ordinary building level.</summary>
public static class SettlementProgression
{
    public static int MaximumTier(int headquartersLevel)
    {
        if (headquartersLevel < 1) throw new ArgumentOutOfRangeException(nameof(headquartersLevel));
        return 1 + (headquartersLevel - 1) / 10;
    }

    public static IReadOnlyList<MaterialAmount> NodeCost(int tier) => tier switch
    {
        1 => Array.AsReadOnly(new MaterialAmount[] { new("wood", 3), new("stone", 2) }),
        2 => Array.AsReadOnly(new MaterialAmount[] { new("wood", 6), new("stone", 4) }),
        _ => throw new ArgumentOutOfRangeException(nameof(tier))
    };

    public static int DisplayLevel(int purchasedNodes) => checked(1 + purchasedNodes);
    public static long ExtractionOutput(int purchasedNodes) => checked(1L + purchasedNodes);
    public static long WarehouseBonus(ExtractionDefinition definition, int purchasedNodes)
        => checked(definition.CapacityBonus + 4L * purchasedNodes);

    public static IndustrialUpgradeEffect InspectEffect(ExtractionBuilding building)
    {
        int nodes=building.PurchasedNodes;
        if(nodes is < 0 or > 2)throw new ArgumentOutOfRangeException(nameof(building));
        var def=SettlementSession.Definition(building.TypeId);
        IndustrialEffectKind kind=def.IsManufacturing?IndustrialEffectKind.Manufacturing:
            def.IsGenerator?IndustrialEffectKind.Generation:
            def.WarehouseCategory!=null?IndustrialEffectKind.Storage:IndustrialEffectKind.Extraction;
        long Value(int n)=>kind switch
        {
            IndustrialEffectKind.Manufacturing=>SettlementManufacturing.WorkPerSecond(n),
            IndustrialEffectKind.Generation=>SettlementSession.GeneratorCapacity(building with {PurchasedNodes=n}),
            IndustrialEffectKind.Storage=>WarehouseBonus(def,n),
            _=>ExtractionOutput(n)
        };
        return new(kind,Value(nodes),nodes==2?null:Value(nodes+1));
    }

    public static UpgradeResult CheckNode(int purchasedNodes, int headquartersLevel)
    {
        if (purchasedNodes is < 0 or > 2) throw new ArgumentOutOfRangeException(nameof(purchasedNodes));
        if (purchasedNodes == 2) return UpgradeResult.Complete;
        return purchasedNodes + 1 > MaximumTier(headquartersLevel)
            ? UpgradeResult.HeadquartersTier : UpgradeResult.Allowed;
    }

    // No player-level grant here: the future expedition/achievement/contract reducer
    // supplies legitimate progression. This helper only checks the ceiling.
    public static UpgradeResult CheckHeadquarters(int headquartersLevel, int playerLevel)
    {
        if (headquartersLevel < 1 || playerLevel < headquartersLevel)
            throw new ArgumentOutOfRangeException(nameof(headquartersLevel));
        return headquartersLevel == playerLevel ? UpgradeResult.PlayerLevel : UpgradeResult.Allowed;
    }

    public static IReadOnlyList<MaterialAmount> HeadquartersCost(int currentLevel)
    {
        if (currentLevel < 1) throw new ArgumentOutOfRangeException(nameof(currentLevel));
        return Array.AsReadOnly(new MaterialAmount[] { new("wood", checked(4L * currentLevel)), new("stone", checked(3L * currentLevel)) });
    }
}
