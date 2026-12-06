namespace Tower.Core;

/// <summary>Isolated per-operation state. Work is accrued but unpaid recipe
/// progress; fractional remainder is expressed in millionths of work.
/// Caller owns the authored recipe, upgrade rate and durable identity.</summary>
public sealed record PoweredOperation(IndustrialPowerCandidate Candidate,int NominalWork,
    int Progress=0,int Remainder=0)
{
    public int RoadBonusPercent {get;init;}
    public int RegionalBonusPercent {get;init;}
}
public sealed record PoweredOperationResult(long FacilityId,bool Admitted,bool Completed,
    int Progress,int Remainder,long OrderUnits);
public sealed record IndustrialPoweredTickPlan(IndustrialPowerAdmissionPlan Admission,
    IReadOnlyList<PoweredOperationResult> Operations,SettlementInventory ProjectedInventory,long NextCursor)
{
    public IReadOnlyDictionary<long,MaterialEfficiencyEpoch> CompletedMaterialEpochs {get;init;}=
        new System.Collections.ObjectModel.ReadOnlyDictionary<long,MaterialEfficiencyEpoch>(new Dictionary<long,MaterialEfficiencyEpoch>());
}

/// <summary>Pure atomic single-second projection. Admission is conservative:
/// potential complete batches fit opening inputs, capacity and order targets.
/// Dispatch protects their ingredients. Only actual completed work exchanges
/// ingredients for output. No live mutation or persistent credit changes.
/// </summary>
public static class IndustrialPoweredTick
{
    public static IndustrialPoweredTickPlan Plan(SettlementInventory inventory,
        IEnumerable<PoweredOperation> operations,long renewableAvailable,
        IEnumerable<FuelGenerator> generators,long cursor=0,
        IReadOnlyDictionary<long,int>? fairnessCredits=null,
        IReadOnlyDictionary<string,long>? inputReserves=null)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(operations);
        ArgumentNullException.ThrowIfNull(generators);
        var rows=operations.ToArray();
        foreach(var row in rows)
        {
            if(row==null || row.Candidate==null || row.Candidate.Batch==null ||
                row.Candidate.Batch.Recipe==null || row.NominalWork is <1 or >3 ||
                row.RoadBonusPercent is not (0 or SettlementSession.RoadManufacturingBonusPercent) ||
                row.RegionalBonusPercent is not (0 or RegionalCommandPreview.BonusPercent) ||
                (row.Candidate.RequiredPower==0 && (row.RoadBonusPercent!=0 || row.RegionalBonusPercent!=0)) ||
                row.Candidate.Batch.Recipe.Work<row.NominalWork ||
                row.Candidate.RequiredPower<0 || row.Progress<0 ||
                (long)row.Progress>(long)row.Candidate.Batch.Recipe.Work+2 ||
                (row.Progress>=row.Candidate.Batch.Recipe.Work && row.Remainder!=0) ||
                row.Remainder<0 || row.Remainder>=SettlementPower.FullEfficiency ||
                (row.Candidate.RequiredPower==0 && row.Remainder!=0) ||
                (row.Candidate.Batch.Mode==ProductionMode.Quantity &&
                 row.Candidate.Batch.Units==0 && (row.Progress!=0 || row.Remainder!=0)))
                throw new ArgumentException("Invalid powered operation state.",nameof(operations));
        }
        var byId=rows.ToDictionary(x=>x.Candidate.Batch.FacilityId);
        // A previously worked batch waiting for ingredients/output space
        // needs no additional electricity. Preserve legacy Work..Work+2
        // progress exactly; do not rework it or charge for its completion.
        var admission=IndustrialPowerAdmission.Plan(inventory,rows.Select(x=>
            x.Progress>=x.Candidate.Batch.Recipe.Work ?
                x.Candidate with {RequiredPower=0} : x.Candidate),
            renewableAvailable,generators,cursor,fairnessCredits,inputReserves);
        var results=new Dictionary<long,PoweredOperationResult>();
        var completedEpochs=new Dictionary<long,MaterialEfficiencyEpoch>();
        var projected=admission.Fuel.ProjectedInventory;
        long nextCursor=cursor;
        bool rotated=false;
        var contested=admission.ContestedIds.ToHashSet();
        // Retain admission order for the actual subset. Admission proves
        // aggregate affordability against opening stock; do not read newly
        // manufactured output as an ingredient or use reopened output space.
        foreach(long id in admission.AdmittedIds)
        {
            var row=byId[id];var batch=row.Candidate.Batch;
            int efficiency=row.Candidate.RequiredPower==0?SettlementPower.FullEfficiency:
                admission.Fuel.Delivery.Efficiency;
            // Bonus scales delivered power only, flooring sub-millionth work.
            long scaled=(long)row.NominalWork*efficiency*(100+row.RoadBonusPercent+row.RegionalBonusPercent)/100+row.Remainder;
            var work=row.Progress>=batch.Recipe.Work?new PoweredWork(0,0):
                new PoweredWork(scaled/SettlementPower.FullEfficiency,(int)(scaled%SettlementPower.FullEfficiency));
            long total=(long)row.Progress+work.Completed;
            bool completed=total>=batch.Recipe.Work;
            long units=batch.Units;
            int remainder=work.Remainder;
            if(completed)
            {
                var materialQuote=batch.MaterialQuote();
                projected=projected.TryBatch(materialQuote?.Debits??batch.Recipe.Inputs,batch.Recipe.Outputs) ??
                    throw new InvalidOperationException("Admitted recipe became unaffordable.");
                if(materialQuote!=null)completedEpochs.Add(id,materialQuote.NextEpoch);
                total-=batch.Recipe.Work;
                if(batch.Mode==ProductionMode.Quantity && --units==0)
                {total=0;remainder=0;}
                // Only actual contested output may rotate the cursor.
                // Independent completions must not overwrite scarcity priority.
                // Fractional fairness across power and materials remains open.
                if(!rotated && contested.Contains(id)){nextCursor=id;rotated=true;}
            }
            results.Add(id,new(id,true,completed,(int)total,remainder,units));
        }
        foreach(long id in admission.DeferredIds)
        {
            var row=byId[id];
            results.Add(id,new(id,false,false,row.Progress,row.Remainder,row.Candidate.Batch.Units));
        }
        return new IndustrialPoweredTickPlan(admission,
            Array.AsReadOnly(results.Values.OrderBy(x=>x.FacilityId).ToArray()),projected,nextCursor)
        {CompletedMaterialEpochs=new System.Collections.ObjectModel.ReadOnlyDictionary<long,MaterialEfficiencyEpoch>(completedEpochs)};
    }
}
