namespace Tower.Core;

/// <summary>Proposed N-09 thresholds, not live gates. Structural audit does
/// not prove quantities, placement, power capacity or earned XP reachability.</summary>
public static class IndustrialUnlockSchedule
{
    public static IReadOnlyDictionary<string,int> Buildings {get;}=
        new System.Collections.ObjectModel.ReadOnlyDictionary<string,int>(new Dictionary<string,int>(StringComparer.Ordinal)
        {
            ["lumber"]=1,["quarry"]=1,["raw-warehouse"]=1,["crafted-warehouse"]=1,
            ["workshop"]=1,["stone-processing-plant"]=1,
            ["copper-mine"]=2,["iron-mine"]=2,["coal-mine"]=2,["smelter"]=2,["basic-generator"]=2,
            ["oil-pump"]=3,["liquid-storage-tank"]=3,["oil-refinery"]=3,
            ["manufacturing-plant"]=3,["oil-power-plant"]=3,["solar-panel-station"]=4
        });
    public static IReadOnlyDictionary<string,int> Recipes {get;}=
        new System.Collections.ObjectModel.ReadOnlyDictionary<string,int>(new Dictionary<string,int>(StringComparer.Ordinal)
        {
            ["make-plank"]=1,["process-stone"]=1,
            ["smelt-copper"]=2,["smelt-iron"]=2,
            ["refine-fuel"]=3,["make-copper-wire"]=3,["make-iron-plate"]=3,["make-gears"]=4
        });
    public static int BuildingLevel(string id)=>Buildings[id];
    public static int RecipeLevel(string id)=>Recipes[id];

    // Derive sustainable sources without finite grants, except the two
    // foundational extractors paid from the separately tested starting kit.
    public static IReadOnlyList<string> Audit(IReadOnlyDictionary<string,int> buildingLevels,
        IReadOnlyDictionary<string,int> recipeLevels)
    {
        var definitions=SettlementSession.Definitions;
        var recipes=SettlementManufacturing.Recipes;
        var issues=new List<string>();
        if(!buildingLevels.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(definitions.Select(d=>d.Id)) ||
            !recipeLevels.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(recipes.Select(r=>r.Id)) ||
            buildingLevels.Values.Any(x=>x is <1 or >100) || recipeLevels.Values.Any(x=>x is <1 or >100))
            return Array.AsReadOnly(new[]{"Incomplete or invalid unlock catalog."});
        if(buildingLevels["lumber"]!=1 || buildingLevels["quarry"]!=1)
            issues.Add("Both foundational extractors must be available at HQ1.");
        var initial=SettlementInventory.CreateNew();
        foreach(int level in buildingLevels.Values.Concat(recipeLevels.Values).Distinct().OrderBy(x=>x))
        {
            var facilities=new HashSet<string>(StringComparer.Ordinal);
            var materials=new HashSet<string>(StringComparer.Ordinal);
            var availableRecipes=new HashSet<string>(StringComparer.Ordinal);
            bool HasStorage(string id)
            {
                var stock=initial.Get(id);
                return stock.Capacity.GetValueOrDefault()>0 || definitions.Any(d=>d.WarehouseCategory==stock.Category && facilities.Contains(d.Id));
            }
            bool changed;
            do
            {
                changed=false;
                foreach(var def in definitions.Where(d=>buildingLevels[d.Id]<=level))
                {
                    if(facilities.Contains(def.Id))continue;
                    if(def.Id is "lumber" or "quarry" || def.Costs.All(c=>materials.Contains(c.ResourceId)))
                        changed|=facilities.Add(def.Id);
                }
                foreach(var def in definitions.Where(d=>d.IsExtraction && facilities.Contains(d.Id)))
                    if(HasStorage(def.ResourceId))changed|=materials.Add(def.ResourceId);
                bool power=definitions.Where(d=>d.IsGenerator && facilities.Contains(d.Id)).Any(d=>
                    SettlementSession.GeneratorFuel(d.Id) is not string fuel || materials.Contains(fuel));
                foreach(var recipe in recipes.Where(r=>recipeLevels[r.Id]<=level))
                {
                    if(!facilities.Contains(recipe.BuildingId) || !HasStorage(recipe.Output.ResourceId) ||
                        (recipe.RequiredPower>0 && !power) || !recipe.Inputs.All(x=>materials.Contains(x.ResourceId)))continue;
                    changed|=availableRecipes.Add(recipe.Id);
                    changed|=materials.Add(recipe.Output.ResourceId);
                }
            }while(changed);
            foreach(var def in definitions.Where(d=>buildingLevels[d.Id]<=level))
            {
                if(!facilities.Contains(def.Id) || (def.IsExtraction && !materials.Contains(def.ResourceId)))
                    issues.Add($"HQ{level}: unreachable facility or output {def.Id}");
                if(def.IsGenerator && SettlementSession.GeneratorFuel(def.Id) is string fuel && !materials.Contains(fuel))
                    issues.Add($"HQ{level}: unavailable fuel for {def.Id}");
            }
            foreach(var recipe in recipes.Where(r=>recipeLevels[r.Id]<=level))
                if(!availableRecipes.Contains(recipe.Id))issues.Add($"HQ{level}: unreachable recipe {recipe.Id}");
        }
        return Array.AsReadOnly(issues.ToArray());
    }
}
