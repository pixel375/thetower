namespace Tower.Core;

/// <summary>Exact gross physical material flow from one completed industrial
/// second. Excludes construction, research, refunds, rewards and management
/// actions. No inventory mutation, save entitlement or forecast.</summary>
public sealed record IndustrialMaterialFlow(string MaterialId,long Produced,long Consumed)
{
    public long Net=>checked(Produced-Consumed);
}
public sealed record IndustrialFlowSample(long ElapsedSecond,IReadOnlyList<IndustrialMaterialFlow> Materials);

/// <summary>Transient accounting from committed reducer operations only.</summary>
internal sealed class IndustrialFlowAccumulator
{
    private readonly Dictionary<string,long> produced=new(StringComparer.Ordinal);
    private readonly Dictionary<string,long> consumed=new(StringComparer.Ordinal);
    private static void Add(Dictionary<string,long> ledger,string id,long amount)
    {
        if(amount<=0)throw new ArgumentOutOfRangeException(nameof(amount));
        ledger[id]=checked(ledger.GetValueOrDefault(id)+amount);
    }
    public void Produce(string id,long amount)=>Add(produced,id,amount);
    public void Consume(string id,long amount)=>Add(consumed,id,amount);
    public IndustrialFlowSample Snapshot(long elapsedSecond,SettlementInventory opening,SettlementInventory closing)
    {
        // Verify conservation independently against immutable stock snapshots.
        // Include zero-net nonzero gross flow (extraction and consumption can
        // happen in the same second), but omit materials with no activity.
        var rows=new List<IndustrialMaterialFlow>();
        foreach(var stock in closing.Materials.Values)
        {
            long gained=produced.GetValueOrDefault(stock.Id);
            long spent=consumed.GetValueOrDefault(stock.Id);
            if(checked(stock.Quantity-opening.Get(stock.Id).Quantity)!=checked(gained-spent))
                throw new InvalidOperationException("Industrial flow does not reconcile: "+stock.Id);
            if(gained!=0 || spent!=0)rows.Add(new(stock.Id,gained,spent));
        }
        return new(elapsedSecond,Array.AsReadOnly(rows.ToArray()));
    }
}


/// <summary>Gross totals over known simulated time, including proven idle
/// seconds. Rates are derived from the actual observed duration, not a
/// hypothetical maximum or an assumed full window.</summary>
public sealed record IndustrialFlowWindow(long ObservedSeconds,IReadOnlyList<IndustrialMaterialFlow> Materials);

internal sealed class IndustrialFlowTotals
{
    private readonly SortedDictionary<string,(long Produced,long Consumed)> totals=new(StringComparer.Ordinal);
    public void Apply(IndustrialFlowSample sample,bool remove=false)
    {
        foreach(var row in sample.Materials)
        {
            var previous=totals.GetValueOrDefault(row.MaterialId);
            long produced=checked(previous.Produced+(remove?-row.Produced:row.Produced));
            long consumed=checked(previous.Consumed+(remove?-row.Consumed:row.Consumed));
            if(produced<0 || consumed<0)throw new InvalidOperationException("Invalid flow window removal.");
            if(produced==0 && consumed==0)totals.Remove(row.MaterialId);
            else totals[row.MaterialId]=(produced,consumed);
        }
    }
    public IndustrialFlowWindow Snapshot(long seconds)=>new(seconds,
        Array.AsReadOnly(totals.Select(x=>new IndustrialMaterialFlow(x.Key,x.Value.Produced,x.Value.Consumed)).ToArray()));
}

/// <summary>Bounded trailing 60 industrial seconds. Keep only nonempty
/// samples and expire them by elapsed time; a huge offline idle interval
/// requires no per-second allocations or loop. Never persisted.</summary>
internal sealed class IndustrialRollingFlow
{
    public const int WindowSeconds=60;
    private readonly Queue<IndustrialFlowSample> samples=new();
    private readonly IndustrialFlowTotals totals=new();
    private long observed;
    private long end;
    public void Advance(long elapsedSecond,long seconds,IndustrialFlowSample? sample=null)
    {
        if(seconds<=0 || elapsedSecond<seconds ||
            (observed!=0 && elapsedSecond-end!=seconds) ||
            (sample!=null && (seconds!=1 || sample.ElapsedSecond!=elapsedSecond)))
            throw new ArgumentException("Invalid flow observation.");
        end=elapsedSecond;
        observed=Math.Min(WindowSeconds,observed+Math.Min(seconds,WindowSeconds));
        long cutoff=end-WindowSeconds;
        while(samples.Count>0 && samples.Peek().ElapsedSecond<=cutoff)
            totals.Apply(samples.Dequeue(),remove:true);
        if(sample!=null && sample.Materials.Count!=0)
        {
            samples.Enqueue(sample);
            totals.Apply(sample);
        }
    }
    public IndustrialFlowWindow Snapshot()=>totals.Snapshot(observed);
}
