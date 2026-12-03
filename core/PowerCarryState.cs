namespace Tower.Core;

/// <summary>Serializable nonzero carries only. Whole work, active order,
/// stock, and instance ownership remain in the enclosing settlement snapshot.
/// Identity fields prevent moving paid fuel/work to an unrelated operation.</summary>
public sealed record PoweredWorkCarry(long FacilityId,string RecipeId,ProductionMode Mode,long OrderUnits,int Remainder);
public sealed record GeneratorFuelCarry(long FacilityId,string FuelId,long OutputPerFuelUnit,long Credit);
public sealed record PowerCarryCheckpoint(PoweredWorkCarry[] Work,GeneratorFuelCarry[] Fuel);
public sealed record PowerCarryTick(IndustrialPoweredTickPlan Tick,PowerCarryCheckpoint Checkpoint);

/// <summary>Checkpoint adapter for the isolated powered tick. No live save
/// schema change: a future owner must commit inventory, whole progress,
/// orders, cursor and this checkpoint as one generation.</summary>
public static class PowerCarryState
{
    public static PowerCarryCheckpoint Empty()=>new([],[]);

    // Clear on explicit order replacement, removal or incompatible rate
    // change. Never refund a fraction or transfer it to another instance.
    public static PowerCarryCheckpoint WithoutFacility(PowerCarryCheckpoint state,long id)
    {
        ArgumentNullException.ThrowIfNull(state);
        if(id<=0 || state.Work==null || state.Fuel==null)
            throw new ArgumentException("Invalid carry removal.");
        return new(state.Work.Where(x=>x.FacilityId!=id).ToArray(),
            state.Fuel.Where(x=>x.FacilityId!=id).ToArray());
    }

    public static PowerCarryTick Advance(SettlementInventory inventory,
        IEnumerable<PoweredOperation> operations,long renewableAvailable,
        IEnumerable<FuelGenerator> generators,PowerCarryCheckpoint checkpoint,long cursor=0,
        IReadOnlyDictionary<long,int>? fairnessCredits=null,
        IReadOnlyDictionary<string,long>? inputReserves=null)
    {
        ArgumentNullException.ThrowIfNull(operations);
        ArgumentNullException.ThrowIfNull(generators);
        ArgumentNullException.ThrowIfNull(checkpoint);
        if(checkpoint.Work==null || checkpoint.Fuel==null)
            throw new ArgumentException("Missing carry ledger.",nameof(checkpoint));
        var rows=operations.ToArray();var plants=generators.ToArray();
        if(rows.Any(x=>x==null || x.Candidate==null || x.Candidate.Batch==null ||
                x.Candidate.Batch.Recipe==null || x.Remainder!=0) ||
            plants.Any(x=>x==null || x.Credit!=0))
            throw new ArgumentException("Carry must originate only from checkpoint.");
        var byId=rows.ToDictionary(x=>x.Candidate.Batch.FacilityId);
        var byPlant=plants.ToDictionary(x=>x.FacilityId);
        var work=new Dictionary<long,int>();var fuel=new Dictionary<long,long>();
        foreach(var entry in checkpoint.Work)
        {
            if(entry==null || !byId.TryGetValue(entry.FacilityId,out var row) ||
                row.Candidate.RequiredPower<=0 || row.Candidate.Batch.Recipe.Id!=entry.RecipeId ||
                row.Candidate.Batch.Mode!=entry.Mode || row.Candidate.Batch.Units!=entry.OrderUnits ||
                entry.Mode==ProductionMode.Paused ||
                (entry.Mode==ProductionMode.Quantity && entry.OrderUnits==0) ||
                entry.Remainder<=0 || entry.Remainder>=SettlementPower.FullEfficiency ||
                !work.TryAdd(entry.FacilityId,entry.Remainder))
                throw new ArgumentException("Invalid or stale powered work carry.",nameof(checkpoint));
        }
        foreach(var entry in checkpoint.Fuel)
        {
            if(entry==null || !byPlant.TryGetValue(entry.FacilityId,out var plant) ||
                plant.FuelId!=entry.FuelId || plant.OutputPerFuelUnit!=entry.OutputPerFuelUnit ||
                entry.Credit<=0 || entry.Credit>=plant.OutputPerFuelUnit ||
                !fuel.TryAdd(entry.FacilityId,entry.Credit))
                throw new ArgumentException("Invalid or stale generator fuel carry.",nameof(checkpoint));
        }
        var tick=IndustrialPoweredTick.Plan(inventory,
            rows.Select(x=>x with {Remainder=work.GetValueOrDefault(x.Candidate.Batch.FacilityId)}),
            renewableAvailable,plants.Select(x=>x with {Credit=fuel.GetValueOrDefault(x.FacilityId)}),
            cursor,fairnessCredits,inputReserves);
        var nextWork=tick.Operations.Where(x=>x.Remainder!=0).Select(x=>
        {
            var b=byId[x.FacilityId].Candidate.Batch;
            return new PoweredWorkCarry(x.FacilityId,b.Recipe.Id,b.Mode,x.OrderUnits,x.Remainder);
        }).OrderBy(x=>x.FacilityId).ToArray();
        var nextFuel=tick.Admission.Fuel.Generators.Where(x=>x.NextCredit!=0).Select(x=>
            new GeneratorFuelCarry(x.FacilityId,x.FuelId,byPlant[x.FacilityId].OutputPerFuelUnit,x.NextCredit))
            .OrderBy(x=>x.FacilityId).ToArray();
        return new(tick,new(nextWork,nextFuel));
    }
}
