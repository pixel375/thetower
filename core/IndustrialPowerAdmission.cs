using System.Collections.ObjectModel;

namespace Tower.Core;

/// <summary>A potential one-batch manufacturing operation for admission.
/// RequiredPower zero denotes an ordinary unpowered candidate. Caller owns
/// work progress, authored rates and eligibility outside material/order checks.</summary>
public sealed record IndustrialPowerCandidate(ManufacturingBatchDemand Batch,long RequiredPower);
public sealed record IndustrialPowerAdmissionPlan(IReadOnlyList<long> AdmittedIds,
    IReadOnlyList<long> DeferredIds,IReadOnlyDictionary<string,long> ProtectedInputs,
    FuelDispatchPlan Fuel,IReadOnlyList<long> ContestedIds);

/// <summary>Isolated conservative shared-stock admission, not a live tick.
/// First select feasible potential batches with the existing proportional
/// whole-batch planner. Protect their ingredients, then dispatch from opening
/// stock only. Hypothetical batch outputs and fairness changes are discarded.
/// Actual work/completion and credit updates belong to a future atomic reducer.</summary>
public static class IndustrialPowerAdmission
{
    public static IndustrialPowerAdmissionPlan Plan(SettlementInventory inventory,
        IEnumerable<IndustrialPowerCandidate> candidates,long renewableAvailable,
        IEnumerable<FuelGenerator> generators,long cursor=0,
        IReadOnlyDictionary<long,int>? fairnessCredits=null,
        IReadOnlyDictionary<string,long>? inputReserves=null)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(generators);
        var rows=candidates.ToArray();
        if(rows.Any(x=>x==null || x.Batch==null || x.RequiredPower<0))
            throw new ArgumentException("Invalid industrial power candidate.",nameof(candidates));
        var plants=generators.ToArray();
        var byId=rows.ToDictionary(x=>x.Batch.FacilityId);
        if(plants.Any(x=>x!=null && byId.ContainsKey(x.FacilityId)))
            throw new ArgumentException("Generator and manufacturing IDs overlap.",nameof(generators));
        var admission=ManufacturingBatchPlanner.Plan(inventory,rows.Select(x=>x.Batch),
            cursor,fairnessCredits:fairnessCredits,inputReserves:inputReserves);
        // Copy reserves; never mutate the caller's ledger. These are transient
        // planning constraints, not durable material reservations or debits.
        var protectedStock=new SortedDictionary<string,long>(StringComparer.Ordinal);
        if(inputReserves!=null)
            foreach(var pair in inputReserves)protectedStock.Add(pair.Key,pair.Value);
        foreach(long id in admission.SelectedIds)
            foreach(var ingredient in byId[id].Batch.CompletionInputs())
                protectedStock[ingredient.ResourceId]=checked(
                    protectedStock.GetValueOrDefault(ingredient.ResourceId)+ingredient.Quantity);
        var active=admission.SelectedIds.Where(id=>byId[id].RequiredPower>0)
            .Select(id=>new PowerDemand(id,byId[id].RequiredPower));
        var fuel=PowerFuelDispatch.Plan(inventory,active,renewableAvailable,plants,protectedStock);
        var admitted=admission.SelectedIds.ToHashSet();
        return new IndustrialPowerAdmissionPlan(admission.SelectedIds,
            Array.AsReadOnly(byId.Keys.Where(id=>!admitted.Contains(id)).OrderBy(id=>id).ToArray()),
            new ReadOnlyDictionary<string,long>(protectedStock),fuel,
            Array.AsReadOnly(admission.IdealShares.Where(x=>x.Value<ProportionalBatchShares.FullShare)
                .Select(x=>x.Key).OrderBy(id=>id).ToArray()));
    }
}
