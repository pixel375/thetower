using System.Numerics;

namespace Tower.Core;

/// <summary>Prototype material-only accounting for a particular facility,
/// authored recipe and research rate. CompletedBatches counts actual paid
/// completions in this accounting epoch, never attempts or accrued work.
/// A new epoch starts at zero (forfeits any old prepayment, never refunds it).
/// Not a persisted or live-production entitlement in this pass.</summary>
public sealed record MaterialEfficiencyEpoch(long FacilityId,string BuildingId,string RecipeId,
    int SavingsBasisPoints,long CompletedBatches=0);

public sealed record MaterialEfficiencyBatch(IReadOnlyList<MaterialAmount> Debits,
    MaterialEfficiencyEpoch NextEpoch);

/// <summary>Whole inventory units with cumulative ceiling. On completion n,
/// debit ceil(n * effective cost) - ceil((n-1) * effective cost).
/// Each prefix pays at least its exact fractional requirement; an individual
/// zero-debit ingredient is covered by earlier prepayment, not a free grant.
/// No fractional inventory, transferable credit or new recipe graph edges.</summary>
public static class IndustrialMaterialAccounting
{
    // Temporary test cap, not approved balance. Positive effective cost
    // remains at least 80% of each authored quantity.
    public const int PrototypeMaximumSavings=2000;
    private static ManufacturingRecipe Validate(MaterialEfficiencyEpoch epoch)
    {
        ArgumentNullException.ThrowIfNull(epoch);
        if(epoch.FacilityId<=0 || string.IsNullOrEmpty(epoch.RecipeId) ||
            epoch.CompletedBatches<0 || epoch.SavingsBasisPoints<0 ||
            epoch.SavingsBasisPoints>PrototypeMaximumSavings)
            throw new ArgumentException("Invalid material efficiency epoch.",nameof(epoch));
        return SettlementManufacturing.FindRecipe(epoch.BuildingId,epoch.RecipeId)
            ??throw new ArgumentException("Unknown authored recipe.",nameof(epoch));
    }

    private static BigInteger Cumulative(long quantity,int savings,long completed)
    {
        if(quantity<=0)throw new ArgumentOutOfRangeException(nameof(quantity));
        return ((BigInteger)quantity*completed*(IndustrialEfficiency.BasisPoints-savings)
            +IndustrialEfficiency.BasisPoints-1)/IndustrialEfficiency.BasisPoints;
    }

    /// <summary>Read-only next completion quote. Caller must independently
    /// verify facility ownership, recipe/order, output capacity, actual work,
    /// energy, material allocation and stock, then commit stock AND epoch
    /// together only on success. Attach the epoch to the authored demand
    /// rather than submitting a synthetic zero-input recipe to the planner.</summary>
    public static MaterialEfficiencyBatch Next(MaterialEfficiencyEpoch epoch,
        long expectedFacilityId,string expectedBuildingId,string expectedRecipeId,int expectedSavings)
    {
        var recipe=Validate(epoch);
        if(epoch.FacilityId!=expectedFacilityId || epoch.BuildingId!=expectedBuildingId ||
            epoch.RecipeId!=expectedRecipeId || epoch.SavingsBasisPoints!=expectedSavings)
            throw new ArgumentException("Mismatched material efficiency epoch.");
        long count=checked(epoch.CompletedBatches+1);
        var debits=new List<MaterialAmount>();
        foreach(var input in recipe.Inputs)
        {
            long amount=(long)(Cumulative(input.Quantity,epoch.SavingsBasisPoints,count)-
                Cumulative(input.Quantity,epoch.SavingsBasisPoints,epoch.CompletedBatches));
            if(amount>0)debits.Add(new(input.ResourceId,amount));
        }
        return new(Array.AsReadOnly(debits.ToArray()),epoch with {CompletedBatches=count});
    }
}
