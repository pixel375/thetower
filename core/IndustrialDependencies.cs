namespace Tower.Core;

/// <summary>Read-only authored material dependency tree. Quantities are for
/// one batch at each node, not cumulative resource estimates. Construction,
/// fuel dispatch and storage remain separate operational requirements.</summary>
public sealed record IndustrialDependency(string MaterialId,long Quantity,string? RecipeId,
    string FacilityId,int MinimumHeadquartersLevel,long RequiredPower,int Work,
    IReadOnlyList<IndustrialDependency> Inputs);

public static class IndustrialDependencies
{
    public static IndustrialDependency Inspect(string materialId,long quantity=1)
    {
        var stock=SettlementInventory.CreateNew();
        return Inspect(materialId,quantity,stock,SettlementSession.Definitions,
            SettlementManufacturing.Recipes,new HashSet<string>(StringComparer.Ordinal));
    }

    private static IndustrialDependency Inspect(string id,long quantity,SettlementInventory stock,
        IReadOnlyList<ExtractionDefinition> definitions,IReadOnlyList<ManufacturingRecipe> recipes,
        HashSet<string> path)
    {
        if(quantity<=0)throw new ArgumentOutOfRangeException(nameof(quantity));
        if(!stock.Materials.TryGetValue(id,out var material) || material.Category==MaterialCategory.Expedition)
            throw new ArgumentException("Unknown or nonindustrial material.",nameof(id));
        if(!path.Add(id))throw new InvalidOperationException("Circular industrial recipe: "+id);
        try
        {
            var sources=definitions.Where(d=>d.IsExtraction && d.ResourceId==id).ToArray();
            var producers=recipes.Where(r=>r.Output.ResourceId==id).ToArray();
            if(sources.Length+producers.Length!=1)
                throw new InvalidOperationException("Expected one authored industrial source: "+id);
            if(sources.Length==1)
            {
                var source=sources[0];
                if(source.IntervalSeconds<=0)throw new InvalidOperationException("Invalid extraction interval: "+id);
                return new(id,quantity,null,source.Id,1,0,source.IntervalSeconds,Array.Empty<IndustrialDependency>());
            }
            var recipe=producers[0];
            if(recipe.Work<=0 || recipe.MinimumHeadquartersLevel<1 || recipe.RequiredPower<0 ||
                recipe.Output.Quantity<=0 || recipe.Inputs.Count==0 ||
                recipe.Inputs.Select(i=>i.ResourceId).Distinct(StringComparer.Ordinal).Count()!=recipe.Inputs.Count ||
                !definitions.Any(d=>d.Id==recipe.BuildingId && d.IsManufacturing))
                throw new InvalidOperationException("Invalid industrial recipe: "+recipe.Id);
            var inputs=recipe.Inputs.Select(i=>Inspect(i.ResourceId,i.Quantity,stock,definitions,recipes,path)).ToArray();
            return new(id,quantity,recipe.Id,recipe.BuildingId,recipe.MinimumHeadquartersLevel,
                recipe.RequiredPower,recipe.Work,Array.AsReadOnly(inputs));
        }
        finally{path.Remove(id);}
    }

    // A pure catalog witness. Starting reserves are not a permanent source,
    // and gold cannot be manufactured. The broader construction/power chain
    // needs separate reachability and live economy tests.
    public static IReadOnlyList<IndustrialDependency> InspectCatalog()
    {
        var stock=SettlementInventory.CreateNew();
        return Array.AsReadOnly(stock.Materials.Values.Where(s=>s.Category!=MaterialCategory.Expedition)
            .Select(s=>Inspect(s.Id,1)).ToArray());
    }
}
