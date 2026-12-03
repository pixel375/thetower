using System.Numerics;

namespace Tower.Core;

/// <summary>One eligible powered operation's nominal demand for this industrial
/// second. The caller excludes paused, blocked and unpowered operations.</summary>
public sealed record PowerDemand(long FacilityId,long Requested);

/// <summary>Capacity-only projection, not a fuel debit or a production grant.
/// Available fuel-backed capacity must already be bounded by a future dispatcher.</summary>
public sealed record PowerBalance(long Demand,long RenewableAvailable,long FuelAvailable,
    long RenewableUsed,long FuelRequested,int Efficiency)
{
    public long Served=>checked(RenewableUsed+FuelRequested);
    public long Unserved=>Demand-Served;
    public bool Shortage=>Unserved>0;
    public long RenewableUnused=>RenewableAvailable-RenewableUsed;
    public long FuelUnused=>FuelAvailable-FuelRequested;
}

public readonly record struct PoweredWork(long Completed,int Remainder);

/// <summary>Pure deterministic capacity and work arithmetic for G-04--G-08.
/// No saved state, generator definitions, fuel reservation, time advancement
/// or live settlement effects. Demand and capacity use the same integer units.</summary>
public static class SettlementPower
{
    public const int FullEfficiency=1_000_000;

    public static PowerBalance Balance(IEnumerable<PowerDemand> activeDemands,
        long renewableAvailable,long fuelAvailable)
    {
        ArgumentNullException.ThrowIfNull(activeDemands);
        if(renewableAvailable<0 || fuelAvailable<0)throw new ArgumentOutOfRangeException();
        var ids=new HashSet<long>();
        long demand=0;
        foreach(var operation in activeDemands)
        {
            if(operation==null || operation.FacilityId<=0 || operation.Requested<=0 ||
                !ids.Add(operation.FacilityId))
                throw new ArgumentException("Invalid or duplicate active power demand.",nameof(activeDemands));
            demand=checked(demand+operation.Requested);
        }
        long renewableUsed=Math.Min(demand,renewableAvailable);
        long fuelRequested=Math.Min(demand-renewableUsed,fuelAvailable);
        long served=renewableUsed+fuelRequested; // bounded by demand
        int efficiency=demand==0?FullEfficiency:
            (int)((BigInteger)served*FullEfficiency/demand);
        return new PowerBalance(demand,renewableAvailable,fuelAvailable,
            renewableUsed,fuelRequested,efficiency);
    }

    // Fixed denominator carries fractional work across changing efficiencies.
    // Floor conservatively: never credit more than the represented supply.
    // A future live reducer owns, validates and persists the per-operation
    // remainder, and clears it on order replacement or removal as appropriate.
    public static PoweredWork ScaleWork(long nominalWork,int efficiency,int remainder=0)
    {
        if(nominalWork<0 || efficiency<0 || efficiency>FullEfficiency ||
            remainder<0 || remainder>=FullEfficiency)throw new ArgumentOutOfRangeException();
        BigInteger total=(BigInteger)nominalWork*efficiency+remainder;
        return new PoweredWork((long)(total/FullEfficiency),(int)(total%FullEfficiency));
    }
}
