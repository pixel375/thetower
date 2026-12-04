using System.Numerics;

namespace Tower.Core;

/// <summary>Explicit hypothetical research coefficients for ONE facility.
/// No coefficients are inferred from its displayed level or speed nodes.
/// This is a calculation seam only: no purchase, entitlement or saved state.</summary>
public readonly record struct IndustrialEfficiencyRates(int MaterialSavingsBasisPoints,int PowerSavingsBasisPoints);

public static class IndustrialEfficiency
{
    public const int BasisPoints=10_000;

    // Conservative whole-unit rounding for the first integer-only spike.
    // Every positive authored ingredient or power demand remains positive.
    // A one-unit input therefore cannot be discounted by this policy.
    // Fractional carry and final coefficients require separate design.
    public static long Discount(long authored,int savingsBasisPoints)
    {
        if(authored<0 || savingsBasisPoints<0 || savingsBasisPoints>=BasisPoints)
            throw new ArgumentOutOfRangeException();
        return (long)(((BigInteger)authored*(BasisPoints-savingsBasisPoints)+BasisPoints-1)/BasisPoints);
    }

    /// <summary>Read-only projection of an authored recipe under hypothetical
    /// facility-local research. Does not change output, work or HQ gate, and
    /// does not add new recipe graph edges. Power research uses the purchased
    /// instance rate in live production; material rates remain hypothetical.</summary>
    public static ManufacturingRecipe Project(string buildingId,string recipeId,IndustrialEfficiencyRates rates)
    {
        if(string.IsNullOrEmpty(recipeId))throw new ArgumentException("Explicit authored recipe required.",nameof(recipeId));
        var recipe=SettlementManufacturing.FindRecipe(buildingId,recipeId)
            ??throw new ArgumentException("Unknown facility recipe.",nameof(recipeId));
        // Validate both rates, even for an unpowered recipe.
        _=Discount(0,rates.MaterialSavingsBasisPoints);
        _=Discount(0,rates.PowerSavingsBasisPoints);
        if(rates==default)return recipe;
        var inputs=recipe.Inputs.Select(i=>new MaterialAmount(i.ResourceId,
            Discount(i.Quantity,rates.MaterialSavingsBasisPoints))).ToArray();
        return new ManufacturingRecipe(recipe.Id,recipe.BuildingId,recipe.Work,
            Array.AsReadOnly(inputs),recipe.Output,recipe.MinimumHeadquartersLevel)
        {
            RequiredPower=Discount(recipe.RequiredPower,rates.PowerSavingsBasisPoints)
        };
    }
}
