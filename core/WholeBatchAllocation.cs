namespace Tower.Core;

/// <summary>Equal whole-batch demands for one recipe: allocate a proportional share
/// with deterministic rotating remainder priority. No reservation/consumption here.
/// General multi-recipe, multi-input allocation is a separate later requirement.</summary>
public static class WholeBatchAllocation
{
    public static IReadOnlyList<long> Select(IEnumerable<long> eligibleIds, long availableBatches, long lastServed)
    {
        ArgumentNullException.ThrowIfNull(eligibleIds);
        if (availableBatches < 0 || lastServed < 0) throw new ArgumentOutOfRangeException();
        var ids = eligibleIds.OrderBy(id => id).ToArray();
        if (ids.Any(id => id <= 0) || ids.Distinct().Count() != ids.Length)
            throw new ArgumentException("Invalid or duplicate facility id.", nameof(eligibleIds));
        return ids.Where(id => id > lastServed).Concat(ids.Where(id => id <= lastServed))
            .Take((int)Math.Min(availableBatches, ids.Length)).ToArray();
    }
}


/// <summary>One due batch per facility. Prototype planning only: callers must
/// supply authored recipes and real production state; this is not an entitlement.</summary>
public sealed record ManufacturingBatchDemand(long FacilityId, ManufacturingRecipe Recipe,
    ProductionMode Mode,long Units);
public sealed record ManufacturingBatchPlan(IReadOnlyList<long> SelectedIds,
    SettlementInventory ProjectedInventory,long NextCursor,
    IReadOnlyDictionary<long,int> IdealShares);

/// <summary>Pure whole-batch planning seam for future competing recipes.
/// Fully funded demands need no rationing. Oversubscribed input/output groups
/// require fractional shares rounded to whole batches; rotate the remainder
/// priority among contested candidates. No ingredients are held for a blocked
/// batch, no same-round reuse of newly produced ingredients, and no state changes.
/// General proportional multi-batch scheduling, power and persistent per-resource
/// fairness remain open; not yet connected to the live settlement reducer.</summary>
public static class ManufacturingBatchPlanner
{
    public static ManufacturingBatchPlan Plan(SettlementInventory inventory,
        IEnumerable<ManufacturingBatchDemand> demands,long cursor,
        Func<SettlementInventory,bool>? preservesReserve=null)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(demands);
        var requested=demands.ToArray();
        var ordered=WholeBatchAllocation.Select(requested.Select(d=>d.FacilityId),requested.Length,cursor);
        var byId=requested.ToDictionary(d=>d.FacilityId);
        foreach(var d in requested)
        {
            var r=d.Recipe;
            if(r.Work<=0 || r.Output.Quantity!=1 || r.Inputs.Count==0 ||
                r.Inputs.Any(x=>x.Quantity<=0) ||
                r.Inputs.Select(x=>x.ResourceId).Distinct(StringComparer.Ordinal).Count()!=r.Inputs.Count ||
                r.Inputs.Any(x=>x.ResourceId==r.Output.ResourceId) ||
                inventory.Get(r.Output.ResourceId).Category==MaterialCategory.Expedition ||
                r.Inputs.Any(x=>inventory.Get(x.ResourceId).Category==MaterialCategory.Expedition) ||
                (!SettlementManufacturing.ValidOrder(d.Mode,d.Units) &&
                 !(d.Mode==ProductionMode.Quantity && d.Units==0)))
                throw new ArgumentException("Invalid batch demand.",nameof(demands));
        }
        bool Eligible(ManufacturingBatchDemand d,SettlementInventory stock)
        {
            var r=d.Recipe;
            if(SettlementManufacturing.CheckGoal(d.Mode,d.Units,stock.Get(r.Output.ResourceId).Quantity)!=ManufacturingStatus.Ready ||
                SettlementManufacturing.CheckMaterials(stock,r)!=ManufacturingStatus.Ready)
                return false;
            var next=stock.TryBatch(r.Inputs,r.Outputs);
            return next!=null && (preservesReserve?.Invoke(next)??true);
        }
        var eligible=ordered.Select(id=>byId[id]).Where(d=>Eligible(d,inventory)).ToArray();
        var inputDemand=eligible.SelectMany(d=>d.Recipe.Inputs).GroupBy(x=>x.ResourceId,StringComparer.Ordinal)
            .ToDictionary(g=>g.Key,g=>g.Sum(x=>(decimal)x.Quantity),StringComparer.Ordinal);
        var outputDemand=eligible.GroupBy(d=>d.Recipe.Output.ResourceId,StringComparer.Ordinal)
            .ToDictionary(g=>g.Key,g=>(decimal)g.Count(),StringComparer.Ordinal);
        bool Contested(ManufacturingBatchDemand d)
        {
            if(d.Recipe.Inputs.Any(x=>inputDemand[x.ResourceId]>inventory.Get(x.ResourceId).Quantity))return true;
            var stock=inventory.Get(d.Recipe.Output.ResourceId);
            return stock.Capacity is long capacity && outputDemand[stock.Id]>(decimal)capacity-stock.Quantity;
        }
        // Fractional ideals are diagnostics, not reservations or a grant.
        // Input and output constraints have separate budgets so generated
        // output cannot fund same-round input and consumption cannot enlarge
        // the initial output-capacity estimate.
        var budgets=new Dictionary<string,long>(StringComparer.Ordinal);
        var requests=new Dictionary<long,IReadOnlyDictionary<string,long>>();
        foreach(var demand in eligible)
        {
            var constraints=new Dictionary<string,long>(StringComparer.Ordinal);
            foreach(var input in demand.Recipe.Inputs)
            {
                string key="in/"+input.ResourceId;
                budgets[key]=inventory.Get(input.ResourceId).Quantity;
                constraints.Add(key,input.Quantity);
            }
            var output=inventory.Get(demand.Recipe.Output.ResourceId);
            if(output.Capacity is long limit)
            {
                string key="out/"+output.Id;
                budgets[key]=Math.Max(0,limit-output.Quantity);
                constraints.Add(key,1);
            }
            requests.Add(demand.FacilityId,constraints);
        }
        var ideal=ProportionalBatchShares.Calculate(requests,budgets);
        var remaining=inventory.Materials.Values.ToDictionary(s=>s.Id,s=>s.Quantity,StringComparer.Ordinal);
        var selected=new List<long>();
        var projected=inventory;
        long nextCursor=cursor;
        bool advanced=false;
        foreach(var d in eligible)
        {
            var recipe=d.Recipe;
            if(recipe.Inputs.Any(i=>remaining[i.ResourceId]<i.Quantity) || !Eligible(d,projected))continue;
            var next=projected.TryBatch(recipe.Inputs,recipe.Outputs)!;
            foreach(var i in recipe.Inputs)remaining[i.ResourceId]-=i.Quantity;
            projected=next;selected.Add(d.FacilityId);
            // An unrelated fully-funded facility must not overwrite the
            // remainder cursor. Advance to the first contested winner.
            if(!advanced && Contested(d)){nextCursor=d.FacilityId;advanced=true;}
        }
        return new ManufacturingBatchPlan(selected.AsReadOnly(),projected,nextCursor,ideal);
    }
}
