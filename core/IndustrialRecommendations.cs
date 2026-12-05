namespace Tower.Core;

public enum IndustrialRecommendationKind
{
    ReviewInputSupply, ReviewStorage, ProtectStartingReserve, ReviewSharedOrders,
    ReviewPower, ReviewFuelSupply
}
public sealed record IndustrialRecommendation(IndustrialRecommendationKind Kind,string? MaterialId,
    IReadOnlyList<long> FacilityIds);

/// <summary>Informational suggestions based solely on the current inspection.
/// Group identical advice; no claim of construction affordability, placement,
/// unlock eligibility, or guaranteed improvement. Never mutates the economy.</summary>
public static class IndustrialRecommendations
{
    public static IReadOnlyList<IndustrialRecommendation> Inspect(IndustrialMonitorSnapshot snapshot)
    {
        var groups=new Dictionary<(IndustrialRecommendationKind Kind,string? Material),HashSet<long>>();
        void Add(IndustrialRecommendationKind kind,string? material,long facility)
        {
            var key=(kind,material);
            if(!groups.TryGetValue(key,out var ids))groups.Add(key,ids=new());
            ids.Add(facility);
        }
        foreach(var row in snapshot.Facilities)
        {
            switch(row.Condition)
            {
                case IndustrialFacilityCondition.MissingInputs:
                    foreach(string id in row.MissingMaterialIds)
                        Add(IndustrialRecommendationKind.ReviewInputSupply,id,row.FacilityId);
                    break;
                case IndustrialFacilityCondition.StorageFull:
                    string? output=row.RecipeId==null?SettlementSession.Definition(row.TypeId).ResourceId:
                        SettlementManufacturing.FindRecipe(row.TypeId,row.RecipeId)?.Output.ResourceId;
                    Add(IndustrialRecommendationKind.ReviewStorage,output,row.FacilityId);
                    break;
                case IndustrialFacilityCondition.StartingReserve:
                    Add(IndustrialRecommendationKind.ProtectStartingReserve,null,row.FacilityId);
                    break;
                case IndustrialFacilityCondition.SharedMaterialConstraint:
                    Add(IndustrialRecommendationKind.ReviewSharedOrders,null,row.FacilityId);
                    break;
                case IndustrialFacilityCondition.PowerShortage:
                    Add(IndustrialRecommendationKind.ReviewPower,null,row.FacilityId);
                    break;
                case IndustrialFacilityCondition.FuelUnavailable:
                    foreach(string id in row.MissingMaterialIds)
                        Add(IndustrialRecommendationKind.ReviewFuelSupply,id,row.FacilityId);
                    break;
            }
        }
        return Array.AsReadOnly(groups.OrderBy(x=>x.Key.Kind).ThenBy(x=>x.Key.Material,StringComparer.Ordinal)
            .Select(x=>new IndustrialRecommendation(x.Key.Kind,x.Key.Material,Array.AsReadOnly(x.Value.OrderBy(id=>id).ToArray())))
            .ToArray());
    }
}
