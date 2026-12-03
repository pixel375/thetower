using System.Numerics;

namespace Tower.Core;

/// <summary>Isolated generator input, not a live catalog or ownership claim.
/// Credit is remaining usable fuel equivalent from a previously debited unit,
/// never stored grid electricity. It is bound to this generator and fuel rate.</summary>
public sealed record FuelGenerator(long FacilityId,string FuelId,long Capacity,long OutputPerFuelUnit,long Credit=0);
public sealed record FuelGeneratorDispatch(long FacilityId,string FuelId,long NameplateCapacity,
    long AffordableAtTurn,long Generated,long FuelDebited,long NextCredit);
public sealed record FuelDispatchPlan(PowerBalance Delivery,IReadOnlyList<FuelGeneratorDispatch> Generators,
    IReadOnlyList<MaterialAmount> Debits,SettlementInventory ProjectedInventory);

/// <summary>Pure single-industrial-second fuel dispatch. Renewables first;
/// stable generator ID order for remaining load (provisional policy).
/// Shared opening fuel stock is debited once and reserves are protected.
/// No live state changes or same-tick manufactured fuel.</summary>
public static class PowerFuelDispatch
{
    public static FuelDispatchPlan Plan(SettlementInventory inventory,IEnumerable<PowerDemand> activeDemands,
        long renewableAvailable,IEnumerable<FuelGenerator> generators,
        IReadOnlyDictionary<string,long>? reserves=null)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(activeDemands);
        ArgumentNullException.ThrowIfNull(generators);
        var demands=activeDemands.ToArray();
        var opening=SettlementPower.Balance(demands,renewableAvailable,0);
        if(reserves!=null && reserves.Any(x=>x.Value<0 ||
            inventory.Get(x.Key).Category==MaterialCategory.Expedition))
            throw new ArgumentException("Invalid protected fuel reserve.",nameof(reserves));
        var candidates=generators.ToArray();
        var ids=new HashSet<long>();
        foreach(var g in candidates)
        {
            if(g==null || g.FacilityId<=0 || !ids.Add(g.FacilityId) ||
                string.IsNullOrEmpty(g.FuelId) || g.Capacity<=0 || g.OutputPerFuelUnit<=0 ||
                g.Credit<0 || g.Credit>=g.OutputPerFuelUnit ||
                inventory.Get(g.FuelId).Category==MaterialCategory.Expedition)
                throw new ArgumentException("Invalid or duplicate fuel generator.",nameof(generators));
        }
        var remaining=inventory.Materials.Values.ToDictionary(x=>x.Id,
            x=>Math.Max(0,x.Quantity-(reserves?.GetValueOrDefault(x.Id)??0)),StringComparer.Ordinal);
        var debits=new SortedDictionary<string,long>(StringComparer.Ordinal);
        var rows=new List<FuelGeneratorDispatch>();
        long outstanding=opening.Unserved;
        foreach(var g in candidates.OrderBy(x=>x.FacilityId))
        {
            // BigInteger is required for stock × yield and rounded debit at
            // extreme values. Clamp to nameplate before conversion to long.
            BigInteger affordable=(BigInteger)remaining[g.FuelId]*g.OutputPerFuelUnit+g.Credit;
            long capacity=(long)BigInteger.Min(affordable,g.Capacity);
            long generated=Math.Min(outstanding,capacity);
            BigInteger uncovered=BigInteger.Max(0,(BigInteger)generated-g.Credit);
            long debit=(long)((uncovered+g.OutputPerFuelUnit-1)/g.OutputPerFuelUnit);
            long nextCredit=(long)((BigInteger)g.Credit+(BigInteger)debit*g.OutputPerFuelUnit-generated);
            if(debit>0)
            {
                remaining[g.FuelId]-=debit;
                debits[g.FuelId]=checked(debits.GetValueOrDefault(g.FuelId)+debit);
            }
            outstanding-=generated;
            rows.Add(new(g.FacilityId,g.FuelId,g.Capacity,capacity,generated,debit,nextCredit));
        }
        var costs=debits.Select(x=>new MaterialAmount(x.Key,x.Value)).ToArray();
        var projected=costs.Length==0?inventory:inventory.TryBatch(costs,[]) ??
            throw new InvalidOperationException("Fuel dispatch exceeded opening stock.");
        // Delivery reports actual dispatched fuel-backed capacity, not the
        // hypothetical total affordable capacity of competing generators.
        var delivery=SettlementPower.Balance(demands,renewableAvailable,opening.Unserved-outstanding);
        return new FuelDispatchPlan(delivery,rows.AsReadOnly(),Array.AsReadOnly(costs),projected);
    }
}
