namespace Tower.Core;

public enum IndustrialFacilityCondition
{
    Ready, MissingInputs, StorageFull, StartingReserve, Paused, OrderComplete,
    TargetReached, SharedMaterialConstraint, PowerShortage, GeneratorIdle,
    Generating, FuelUnavailable, StorageProvider
}

/// <summary>Read-only current-state inspection, not a next-tick promise.
/// Nominal material rates are unconstrained configured long-run rates;
/// generator fuel has no fixed nominal consumption because dispatch is demand-led.
/// Actual rates are sampled gross flow, not hypothetical capacity.</summary>
public sealed record IndustrialResourceMonitor(string MaterialId,long Stock,long Capacity,
    decimal NominalProductionPerMinute,decimal NominalRecipeConsumptionPerMinute,
    decimal? ActualProductionPerMinute,decimal? ActualConsumptionPerMinute,
    decimal? SecondsToFull,decimal? SecondsToEmpty)
{
    public decimal? ActualNetPerMinute=>ActualProductionPerMinute-ActualConsumptionPerMinute;
}
public sealed record IndustrialFacilityMonitor(long FacilityId,string TypeId,
    string? RecipeId,IndustrialFacilityCondition Condition,IReadOnlyList<string> MissingMaterialIds,
    long RequestedPower,long? ProjectedGeneration);
public sealed record IndustrialMonitorSnapshot(long ElapsedSecond,long ObservedSeconds,
    IReadOnlyList<IndustrialResourceMonitor> Resources,IReadOnlyList<IndustrialFacilityMonitor> Facilities,
    long InstalledCapacity,PowerBalance CurrentPower,SettlementSession.PowerTickReport? LastPower);

public sealed partial class SettlementSession
{
    /// <summary>On-demand monitoring only. Never advances work, changes
    /// order settings, spends resources or persists analytical state.
    /// Power is projected from current stock, without future extraction or
    /// manufacturing handoffs. Ready means locally eligible, not guaranteed
    /// admission in the next shared allocation round.</summary>
    public IndustrialMonitorSnapshot InspectIndustry()
    {
        var recent=RecentIndustrialFlow();
        var actual=recent.Materials.ToDictionary(x=>x.MaterialId,StringComparer.Ordinal);
        var production=new Dictionary<string,decimal>(StringComparer.Ordinal);
        var consumption=new Dictionary<string,decimal>(StringComparer.Ordinal);
        void Add(Dictionary<string,decimal> values,string id,decimal rate)
            =>values[id]=values.GetValueOrDefault(id)+rate;
        var powerTick=ProjectPowered(Inventory,Inventory.Get("iron-plate").Quantity,
            Inventory.Get("refined-fuel").Quantity)?.Tick;
        var power=powerTick?.Admission.Fuel.Delivery ??
            SettlementPower.Balance(Array.Empty<PowerDemand>(),0,0);
        var operations=powerTick?.Operations.ToDictionary(x=>x.FacilityId);
        var generators=powerTick?.Admission.Fuel.Generators.ToDictionary(x=>x.FacilityId);
        // Use the ordinary batch planner with the same opening-stock,
        // reserves and fairness rules as the live reducer. This is a
        // current-stock projection, without the next extraction handoff.
        var due=buildings.Where(b=>Definition(b.TypeId).IsManufacturing &&
            CheckManufacturing(b.Id)==ManufacturingStatus.Ready).Where(b=>
            {
                var recipe=SettlementManufacturing.ActiveRecipe(b);
                return recipe.RequiredPower==0 &&
                    (long)b.ElapsedSeconds+(OrdinaryWorkHundredths(b)+b.ManufacturingTransportCarry)/100>=recipe.Work;
            }).Select(IndustrialResearch.BatchDemand).ToArray();
        var deferredOrdinary=new HashSet<long>();
        if(due.Length>0)
        {
            var types=buildings.Select(b=>b.TypeId).ToHashSet(StringComparer.Ordinal);
            bool wood=types.Contains("lumber"),stone=types.Contains("quarry");
            var reserves=new Dictionary<string,long>();
            if(!wood)reserves["wood"]=stone?2:4;
            if(!stone)reserves["stone"]=wood?1:2;
            var plan=ManufacturingBatchPlanner.Plan(Inventory,due,lastWorkshopServed,
                stock=>PreservesStartingAccess(stock,types),manufacturingCredits,reserves);
            var selected=plan.SelectedIds.ToHashSet();
            foreach(var demand in due)
                if(!selected.Contains(demand.FacilityId))deferredOrdinary.Add(demand.FacilityId);
        }
        var facilities=new List<IndustrialFacilityMonitor>();
        foreach(var b in buildings.OrderBy(x=>x.Id))
        {
            var def=Definition(b.TypeId);
            string? recipeId=null;
            long requested=0;
            long? generated=null;
            string[] missing=[];
            IndustrialFacilityCondition condition;
            if(def.IsExtraction)
            {
                var stock=Inventory.Get(def.ResourceId);
                Add(production,def.ResourceId,60m*SettlementProgression.ExtractionOutput(b.PurchasedNodes)*
                    DepositRichnessPercent(b.DepositId)/100m*
                    (100+ExtractionTransportBonus(b)+RegionalProductionBonus(b))/100m/def.IntervalSeconds);
                condition=stock.Quantity>=stock.Capacity!.Value?
                    IndustrialFacilityCondition.StorageFull:IndustrialFacilityCondition.Ready;
            }
            else if(def.IsManufacturing)
            {
                var recipe=SettlementManufacturing.ActiveRecipe(b);
                recipeId=recipe.Id;
                var status=CheckManufacturing(b.Id);
                var goal=SettlementManufacturing.CheckGoal(b.Mode,b.OrderUnits,Inventory.Get(recipe.Output.ResourceId).Quantity);
                if(goal==ManufacturingStatus.Ready)
                {
                    decimal batches=60m*SettlementManufacturing.WorkPerSecond(b.PurchasedNodes)*
                        (100+ManufacturingTransportBonus(b)+RegionalProductionBonus(b))/100m/recipe.Work;
                    Add(production,recipe.Output.ResourceId,batches*recipe.Output.Quantity);
                    decimal factor=1m-IndustrialResearch.MaterialSavings(b.MaterialEfficiencyNodes)/10000m;
                    foreach(var ingredient in recipe.Inputs)
                        Add(consumption,ingredient.ResourceId,batches*ingredient.Quantity*factor);
                    if(b.ElapsedSeconds<recipe.Work)requested=recipe.RequiredPower;
                }
                condition=status switch
                {
                    ManufacturingStatus.MissingInputs=>IndustrialFacilityCondition.MissingInputs,
                    ManufacturingStatus.OutputFull=>IndustrialFacilityCondition.StorageFull,
                    ManufacturingStatus.StartingAccess=>IndustrialFacilityCondition.StartingReserve,
                    ManufacturingStatus.Paused=>IndustrialFacilityCondition.Paused,
                    ManufacturingStatus.OrderComplete=>IndustrialFacilityCondition.OrderComplete,
                    ManufacturingStatus.TargetReached=>IndustrialFacilityCondition.TargetReached,
                    _=>IndustrialFacilityCondition.Ready
                };
                if(status==ManufacturingStatus.MissingInputs)
                    missing=IndustrialResearch.NextMaterialCosts(b).Where(x=>Inventory.Get(x.ResourceId).Quantity<x.Quantity)
                        .Select(x=>x.ResourceId).ToArray();
                if(status==ManufacturingStatus.Ready && deferredOrdinary.Contains(b.Id))
                    condition=IndustrialFacilityCondition.SharedMaterialConstraint;
                if(status==ManufacturingStatus.Ready && recipe.RequiredPower>0 && operations!=null &&
                    operations.TryGetValue(b.Id,out var op))
                {
                    if(!op.Admitted)condition=IndustrialFacilityCondition.SharedMaterialConstraint;
                    else if(requested>0 && power.Shortage)condition=IndustrialFacilityCondition.PowerShortage;
                }
            }
            else if(def.IsGenerator)
            {
                var fuel=GeneratorFuel(b.TypeId);
                if(fuel==null)
                {
                    // Present renewable generation at grid level, not an
                    // invented per-station dispatch split.
                    condition=power.RenewableUsed>0?IndustrialFacilityCondition.Ready:IndustrialFacilityCondition.GeneratorIdle;
                }
                else if(generators!=null && generators.TryGetValue(b.Id,out var dispatch))
                {
                    generated=dispatch.Generated;
                    condition=dispatch.Generated>0?IndustrialFacilityCondition.Generating:
                        power.Shortage && dispatch.AffordableAtTurn==0?
                        IndustrialFacilityCondition.FuelUnavailable:IndustrialFacilityCondition.GeneratorIdle;
                    if(condition==IndustrialFacilityCondition.FuelUnavailable)missing=[fuel];
                }
                else condition=IndustrialFacilityCondition.GeneratorIdle;
            }
            else condition=IndustrialFacilityCondition.StorageProvider;
            facilities.Add(new(b.Id,b.TypeId,recipeId,condition,Array.AsReadOnly(missing),requested,generated));
        }
        var resources=new List<IndustrialResourceMonitor>();
        foreach(var stock in Inventory.Materials.Values.Where(x=>x.Capacity.HasValue))
        {
            var row=actual.GetValueOrDefault(stock.Id);
            decimal? produced=recent.ObservedSeconds==0?null:60m*(row?.Produced??0)/recent.ObservedSeconds;
            decimal? consumed=recent.ObservedSeconds==0?null:60m*(row?.Consumed??0)/recent.ObservedSeconds;
            decimal? full=null,empty=null;
            // Conditional linear extrapolation only after a complete
            // window. No prediction for stable net, full or empty stores.
            if(recent.ObservedSeconds>=60)
            {
                long net=row?.Net??0;
                if(net>0 && stock.Quantity<stock.Capacity!.Value)
                    full=60m*(stock.Capacity.Value-stock.Quantity)/net;
                else if(net<0 && stock.Quantity>0)
                    empty=60m*stock.Quantity/(-((decimal)net));
            }
            resources.Add(new(stock.Id,stock.Quantity,stock.Capacity!.Value,
                production.GetValueOrDefault(stock.Id),consumption.GetValueOrDefault(stock.Id),
                produced,consumed,full,empty));
        }
        return new(EventElapsedSeconds,recent.ObservedSeconds,Array.AsReadOnly(resources.ToArray()),
            Array.AsReadOnly(facilities.ToArray()),InstalledPowerCapacity,power,LastPowerTick);
    }
}
