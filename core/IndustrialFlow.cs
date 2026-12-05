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
