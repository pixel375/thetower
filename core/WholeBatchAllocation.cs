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
    ProductionMode Mode,long Units)
{
    // Only the eventual trusted settlement owner may attach a paid epoch.
    // No live owner supplies one yet. The planner does not grant research.
    public MaterialEfficiencyEpoch? MaterialEpoch {get;init;}

    internal MaterialEfficiencyBatch? MaterialQuote()
    {
        if(MaterialEpoch is not MaterialEfficiencyEpoch epoch)return null;
        var authored=SettlementManufacturing.FindRecipe(Recipe.BuildingId,Recipe.Id);
        if(authored==null || !Recipe.Inputs.SequenceEqual(authored.Inputs) ||
            Recipe.Output!=authored.Output || !Recipe.Outputs.SequenceEqual(authored.Outputs) ||
            Recipe.Work!=authored.Work || Recipe.MinimumHeadquartersLevel!=authored.MinimumHeadquartersLevel)
            throw new ArgumentException("Prepaid demand requires authored material recipe.");
        return IndustrialMaterialAccounting.Next(epoch,FacilityId,Recipe.BuildingId,Recipe.Id,epoch.SavingsBasisPoints);
    }

    internal IReadOnlyList<MaterialAmount> CompletionInputs()=>MaterialQuote()?.Debits??Recipe.Inputs;
}
public sealed record ManufacturingBatchPlan(IReadOnlyList<long> SelectedIds,
    SettlementInventory ProjectedInventory,long NextCursor,
    IReadOnlyDictionary<long,int> IdealShares,
    IReadOnlyDictionary<long,int> NextFairnessCredits)
{
    // Contains only actual selected batch completions for this material-only
    // plan. Power admission treats this plan as hypothetical and discards it.
    public IReadOnlyDictionary<long,MaterialEfficiencyEpoch> CompletedMaterialEpochs {get;init;}=
        new System.Collections.ObjectModel.ReadOnlyDictionary<long,MaterialEfficiencyEpoch>(new Dictionary<long,MaterialEfficiencyEpoch>());
}

/// <summary>Pure whole-batch planning seam for future competing recipes.
/// Fully funded demands need no rationing. Oversubscribed input/output groups
/// require fractional shares rounded to whole batches; rotate the remainder
/// priority among contested candidates. No ingredients are held for a blocked
/// batch, no same-round reuse of newly produced ingredients, and no state changes.
/// Optional bounded carry credits improve whole-batch rounding across rounds.
/// Connected to the current one-recipe settlement. General multi-batch
/// scheduling, power and globally optimal mixed-order scheduling remain open.</summary>
public static class ManufacturingBatchPlanner
{
    // Fractional entitlement carried between planning rounds, never actual
    // material or currency. Bound stored credit to two batches in either
    // direction: whole-batch feasibility can make ideal shares unattainable.
    public const int CreditLimit=2*ProportionalBatchShares.FullShare;

    public static ManufacturingBatchPlan Plan(SettlementInventory inventory,
        IEnumerable<ManufacturingBatchDemand> demands,long cursor,
        Func<SettlementInventory,bool>? preservesReserve=null,
        IReadOnlyDictionary<long,int>? fairnessCredits=null,
        IReadOnlyDictionary<string,long>? inputReserves=null)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(demands);
        if(fairnessCredits!=null && fairnessCredits.Any(x=>x.Key<=0 || x.Value < -CreditLimit || x.Value > CreditLimit))
            throw new ArgumentException("Invalid fairness credit.",nameof(fairnessCredits));
        if(inputReserves!=null && inputReserves.Any(x=>x.Value<0 ||
            inventory.Get(x.Key).Category==MaterialCategory.Expedition))
            throw new ArgumentException("Invalid material reserve.",nameof(inputReserves));
        long InputBudget(string id)
        {
            long quantity=inventory.Get(id).Quantity;
            long reserve=inputReserves!=null && inputReserves.TryGetValue(id,out long value)?value:0;
            return Math.Max(0,quantity-reserve);
        }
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
        var quotes=requested.ToDictionary(d=>d.FacilityId,d=>d.MaterialQuote());
        IReadOnlyList<MaterialAmount> Costs(ManufacturingBatchDemand d)=>quotes[d.FacilityId]?.Debits??d.Recipe.Inputs;
        bool Eligible(ManufacturingBatchDemand d,SettlementInventory stock)
        {
            var r=d.Recipe;
            if(SettlementManufacturing.CheckGoal(d.Mode,d.Units,stock.Get(r.Output.ResourceId).Quantity)!=ManufacturingStatus.Ready ||
                Costs(d).Any(i=>stock.Get(i.ResourceId).Quantity<i.Quantity))
                return false;
            var next=stock.TryBatch(Costs(d),r.Outputs);
            return next!=null && (preservesReserve?.Invoke(next)??true);
        }
        var eligible=ordered.Select(id=>byId[id]).Where(d=>
            Costs(d).All(i=>InputBudget(i.ResourceId)>=i.Quantity) && Eligible(d,inventory)).ToArray();
        var inputDemand=eligible.SelectMany(d=>Costs(d)).GroupBy(x=>x.ResourceId,StringComparer.Ordinal)
            .ToDictionary(g=>g.Key,g=>g.Sum(x=>(decimal)x.Quantity),StringComparer.Ordinal);
        var outputDemand=eligible.GroupBy(d=>d.Recipe.Output.ResourceId,StringComparer.Ordinal)
            .ToDictionary(g=>g.Key,g=>(decimal)g.Count(),StringComparer.Ordinal);
        // Nested constraints for inventory-target orders. For each output,
        // requests with targets at or below T cannot collectively produce
        // more than T minus opening stock. Higher targets may use remaining
        // capacity; continuous/quantity orders do not have a target ceiling.
        var targetGroups=eligible.Where(d=>d.Mode==ProductionMode.TargetInventory)
            .GroupBy(d=>d.Recipe.Output.ResourceId,StringComparer.Ordinal)
            .ToDictionary(g=>g.Key,g=>g.Select(d=>d.Units).Distinct().OrderBy(x=>x)
                .Select(target=>(Target:target,
                    Budget:Math.Max(0,target-inventory.Get(g.Key).Quantity),
                    Count:g.Count(d=>d.Units<=target))).ToArray(),StringComparer.Ordinal);
        bool Contested(ManufacturingBatchDemand d)
        {
            if(Costs(d).Any(x=>inputDemand[x.ResourceId]>InputBudget(x.ResourceId)))return true;
            var stock=inventory.Get(d.Recipe.Output.ResourceId);
            if(stock.Capacity is long capacity && outputDemand[stock.Id]>(decimal)capacity-stock.Quantity)return true;
            return d.Mode==ProductionMode.TargetInventory &&
                targetGroups.TryGetValue(stock.Id,out var groups) &&
                groups.Any(g=>g.Target>=d.Units && g.Count>g.Budget);
        }
        // Fractional ideals are scheduling weights, not reservations or a grant.
        // Input and output constraints have separate budgets so generated
        // output cannot fund same-round input and consumption cannot enlarge
        // the initial output-capacity estimate.
        var budgets=new Dictionary<string,long>(StringComparer.Ordinal);
        var requests=new Dictionary<long,IReadOnlyDictionary<string,long>>();
        foreach(var demand in eligible)
        {
            var constraints=new Dictionary<string,long>(StringComparer.Ordinal);
            foreach(var input in Costs(demand))
            {
                string key="in/"+input.ResourceId;
                budgets[key]=InputBudget(input.ResourceId);
                constraints.Add(key,input.Quantity);
            }
            var output=inventory.Get(demand.Recipe.Output.ResourceId);
            if(output.Capacity is long limit)
            {
                string key="out/"+output.Id;
                budgets[key]=Math.Max(0,limit-output.Quantity);
                constraints.Add(key,1);
            }
            if(demand.Mode==ProductionMode.TargetInventory && targetGroups.TryGetValue(output.Id,out var targetLimits))
                foreach(var group in targetLimits)
                {
                    if(group.Target<demand.Units)continue;
                    string key="target/"+output.Id+"/"+group.Target.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    budgets[key]=group.Budget;
                    constraints.Add(key,1);
                }
            requests.Add(demand.FacilityId,constraints);
        }
        var ideal=ProportionalBatchShares.Calculate(requests,budgets);
        var remaining=inventory.Materials.Values.ToDictionary(s=>s.Id,s=>InputBudget(s.Id),StringComparer.Ordinal);
        var remainingCapacity=inventory.Materials.Values.Where(s=>s.Capacity.HasValue)
            .ToDictionary(s=>s.Id,s=>Math.Max(0,s.Capacity!.Value-s.Quantity),StringComparer.Ordinal);
        // Optional credit-based rounding. Keep legacy rotation for callers
        // without a credit ledger; with a ledger, prefer largest accumulated
        // fractional entitlement and retain rotating order for equal scores.
        var scores=eligible.ToDictionary(d=>d.FacilityId,d=>
            (fairnessCredits!=null && fairnessCredits.TryGetValue(d.FacilityId,out int credit)?credit:0)+ideal[d.FacilityId]);
        var priority=fairnessCredits==null?eligible:eligible.OrderByDescending(d=>scores[d.FacilityId]).ToArray();
        var selected=new List<long>();
        // Gross production, separate from projected net stock. Consuming
        // existing stock during this round cannot reopen target headroom.
        var producedThisRound=new Dictionary<string,long>(StringComparer.Ordinal);
        var projected=inventory;
        long nextCursor=cursor;
        bool advanced=false;
        foreach(var d in priority)
        {
            var recipe=d.Recipe;
            long produced=producedThisRound.GetValueOrDefault(recipe.Output.ResourceId);
            if(Costs(d).Any(i=>remaining[i.ResourceId]<i.Quantity) ||
                (remainingCapacity.TryGetValue(recipe.Output.ResourceId,out long space) && space<recipe.Output.Quantity) ||
                (d.Mode==ProductionMode.TargetInventory &&
                    Math.Max(0,d.Units-inventory.Get(recipe.Output.ResourceId).Quantity)-produced<recipe.Output.Quantity) ||
                !Eligible(d,projected))continue;
            var next=projected.TryBatch(Costs(d),recipe.Outputs)!;
            foreach(var i in Costs(d))remaining[i.ResourceId]-=i.Quantity;
            if(remainingCapacity.ContainsKey(recipe.Output.ResourceId))
                remainingCapacity[recipe.Output.ResourceId]-=recipe.Output.Quantity;
            producedThisRound[recipe.Output.ResourceId]=checked(produced+recipe.Output.Quantity);
            projected=next;selected.Add(d.FacilityId);
            // An unrelated fully-funded facility must not overwrite the
            // remainder cursor. Advance to the first contested winner.
            if(!advanced && Contested(d)){nextCursor=d.FacilityId;advanced=true;}
        }
        var winners=selected.ToHashSet();
        // Credit only currently eligible demand; no indefinite hoarding
        // while paused, removed, or blocked. A caller owns the returned
        // ledger and must persist it atomically with production when live.
        var nextCredits=scores.ToDictionary(x=>x.Key,x=>Math.Clamp(
            x.Value-(winners.Contains(x.Key)?ProportionalBatchShares.FullShare:0),-CreditLimit,CreditLimit));
        return new ManufacturingBatchPlan(selected.AsReadOnly(),projected,nextCursor,ideal,
            new System.Collections.ObjectModel.ReadOnlyDictionary<long,int>(nextCredits))
        {
            CompletedMaterialEpochs=new System.Collections.ObjectModel.ReadOnlyDictionary<long,MaterialEfficiencyEpoch>(
                selected.Where(id=>quotes[id]!=null).ToDictionary(id=>id,id=>quotes[id]!.NextEpoch))
        };
    }
}
