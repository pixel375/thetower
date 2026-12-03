using System.Numerics;
using System.Collections.ObjectModel;

namespace Tower.Core;

/// <summary>Ideal normalized share of one batch per facility, expressed in
/// fixed-point units. Progressive filling gives each active demand the same
/// fraction of its requested ingredients; bottlenecked demands freeze and
/// unconstrained demands can use the remainder. No material is reserved.
/// Whole-batch rounding and durable fairness are separate decisions.</summary>
public static class ProportionalBatchShares
{
    public const int FullShare=1_000_000;

    public static IReadOnlyDictionary<long,int> Calculate(
        IReadOnlyDictionary<long,IReadOnlyDictionary<string,long>> demands,
        IReadOnlyDictionary<string,long> budgets)
    {
        ArgumentNullException.ThrowIfNull(demands);
        ArgumentNullException.ThrowIfNull(budgets);
        if(budgets.Any(x=>string.IsNullOrEmpty(x.Key) || x.Value<0))
            throw new ArgumentException("Invalid constraint budget.",nameof(budgets));
        var active=new SortedSet<long>(demands.Keys);
        if(active.Any(id=>id<=0))throw new ArgumentException("Invalid facility ID.",nameof(demands));
        foreach(var demand in demands.Values)
            if(demand.Count==0 || demand.Any(x=>x.Value<=0 || !budgets.ContainsKey(x.Key)))
                throw new ArgumentException("Invalid demand constraints.",nameof(demands));
        var shares=active.ToDictionary(id=>id,_=>0);
        var remaining=budgets.ToDictionary(x=>x.Key,x=>(BigInteger)x.Value*FullShare,StringComparer.Ordinal);
        while(active.Count>0)
        {
            // All active requests receive equal increments of their own
            // full request. BigInteger prevents overflow even for long stocks.
            var rates=new Dictionary<string,BigInteger>(StringComparer.Ordinal);
            int step=FullShare;
            foreach(long id in active)
            {
                step=Math.Min(step,FullShare-shares[id]);
                foreach(var constraint in demands[id])
                {
                    rates.TryGetValue(constraint.Key,out var rate);
                    rates[constraint.Key]=rate+constraint.Value;
                }
            }
            foreach(var rate in rates)
            {
                var limit=remaining[rate.Key]/rate.Value;
                if(limit<step)step=(int)limit;
            }
            foreach(long id in active)shares[id]+=step;
            foreach(var rate in rates)remaining[rate.Key]-=rate.Value*step;
            // At this precision a constrained group has no further common
            // increment. Freeze that group, not independent facilities.
            var bottlenecks=rates.Where(x=>remaining[x.Key]<x.Value)
                .Select(x=>x.Key).ToHashSet(StringComparer.Ordinal);
            int removed=active.RemoveWhere(id=>shares[id]==FullShare ||
                demands[id].Keys.Any(bottlenecks.Contains));
            if(removed==0)throw new InvalidOperationException("Proportional fill did not converge.");
        }
        return new ReadOnlyDictionary<long,int>(shares);
    }
}
