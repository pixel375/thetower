namespace Tower.Core;

// M05.01 territory ownership foundation. Live local gem debit and durable
// checkpoints are connected; terrain access, UI and trusted issuance are not yet.
public enum TerritoryBiome { Grassland, Woodland, RockyUplands }
public enum TerritoryPurchaseStatus
{
    Allowed, UnknownPlot, AlreadyOwned, NotAdjacent, PlayerLevel, ExpeditionVictory,
    InsufficientGems, ManagementLocked, OfflineWarningRequired
}
public sealed record TerritoryPreview(string Id, SettlementTile Plot, TerritoryBiome Biome,
    SettlementDeposit Deposit, long GemCost, int RequiredLevel, int RequiredVictory);
public sealed record TerritoryReveal(string OpportunityId, int RichnessPercent);
public sealed record TerritoryCheckpoint(string Version,ulong Seed,SettlementTile[] OwnedPlots);
public sealed record TerritoryPurchase(TerritoryPurchaseStatus Status, TerritoryLedger Ledger, long GemsRemaining);

// Immutable bounded ownership model over existing preview plots. The current
// requirements/richness are provisional fixtures, not final balance or loot odds.
public sealed class TerritoryLedger
{
    public const string Version = "territory-preview-v1";
    public static readonly SettlementTile Home = new(0,0);
    private readonly IReadOnlyList<TerritoryPreview> plots;
    private readonly HashSet<SettlementTile> owned;
    private readonly ulong seed;
    public IReadOnlyList<TerritoryPreview> Plots => plots;
    public IReadOnlyList<SettlementTile> OwnedPlots => Array.AsReadOnly(owned.OrderBy(p=>p.Z).ThenBy(p=>p.X).ToArray());

    private TerritoryLedger(IReadOnlyList<TerritoryPreview> plots, HashSet<SettlementTile> owned, ulong seed)
    {
        this.plots=plots; this.owned=owned; this.seed=seed;
    }

    public static TerritoryLedger Create(ulong seed=1000)
    {
        var region=new StartingRegion();
        var previews=region.PreviewDeposits.Where(d=>!StartingRegion.Owned(d.Tile)).Select(d=>
        {
            var plot=StartingRegion.PlotOf(d.Tile);
            int index=(plot.Z+1)*3+plot.X+1;
            bool special=plot==new SettlementTile(1,1);
            // Biome labels describe prototype resource emphasis; actual terrain
            // transitions and additional resources are later authored/generation work.
            var biome=d.ResourceId switch
            {
                "wood"=>TerritoryBiome.Woodland,
                "stone" or "iron"=>TerritoryBiome.RockyUplands,
                _=>TerritoryBiome.Grassland
            };
            return new TerritoryPreview("plot.preview-"+index.ToString(System.Globalization.CultureInfo.InvariantCulture),
                plot,biome,d,special?2:1,special?3:2,special?1:0);
        }).OrderBy(p=>p.Plot.Z).ThenBy(p=>p.Plot.X).ToArray();
        return new TerritoryLedger(Array.AsReadOnly(previews),new HashSet<SettlementTile>{Home},seed);
    }

    public bool Owns(SettlementTile plot)=>owned.Contains(plot);

    public TerritoryCheckpoint Capture()=>new(Version,seed,OwnedPlots.ToArray());

    public static TerritoryLedger Restore(TerritoryCheckpoint checkpoint,int playerLevel,int highestVictory)
    {
        ArgumentNullException.ThrowIfNull(checkpoint);
        if(checkpoint.Version!=Version || checkpoint.OwnedPlots==null ||
            checkpoint.OwnedPlots.Length is <1 or >9 || playerLevel<1 || highestVictory<0)
            throw new FormatException("Invalid territory checkpoint.");
        var ledger=Create(checkpoint.Seed);
        var remaining=new HashSet<SettlementTile>(checkpoint.OwnedPlots);
        if(remaining.Count!=checkpoint.OwnedPlots.Length || !remaining.Remove(Home))
            throw new FormatException("Invalid territory ownership.");
        foreach(var plot in remaining)
        {
            var target=ledger.plots.FirstOrDefault(p=>p.Plot==plot);
            if(target==null || playerLevel<target.RequiredLevel || highestVictory<target.RequiredVictory)
                throw new FormatException("Ineligible saved territory.");
        }
        // Validate a connected cardinal path from home, independent of purchase order.
        while(remaining.Count>0)
        {
            var adjacent=remaining.Where(p=>ledger.owned.Any(o=>Math.Abs(o.X-p.X)+Math.Abs(o.Z-p.Z)==1)).ToArray();
            if(adjacent.Length==0)throw new FormatException("Disconnected saved territory.");
            foreach(var plot in adjacent){ledger.owned.Add(plot);remaining.Remove(plot);}
        }
        return ledger;
    }

    public TerritoryPurchaseStatus Check(SettlementTile plot,int playerLevel,int highestVictory,long gems,
        bool managementLocked=false)
    {
        if(playerLevel<1 || highestVictory<0 || gems<0)throw new ArgumentOutOfRangeException(nameof(playerLevel));
        if(managementLocked)return TerritoryPurchaseStatus.ManagementLocked;
        if(Owns(plot))return TerritoryPurchaseStatus.AlreadyOwned;
        var target=plots.FirstOrDefault(p=>p.Plot==plot);
        if(target==null)return TerritoryPurchaseStatus.UnknownPlot;
        if(!owned.Any(p=>Math.Abs(p.X-plot.X)+Math.Abs(p.Z-plot.Z)==1))
            return TerritoryPurchaseStatus.NotAdjacent;
        if(playerLevel<target.RequiredLevel)return TerritoryPurchaseStatus.PlayerLevel;
        if(highestVictory<target.RequiredVictory)return TerritoryPurchaseStatus.ExpeditionVictory;
        if(gems<target.GemCost)return TerritoryPurchaseStatus.InsufficientGems;
        return TerritoryPurchaseStatus.Allowed;
    }

    // A successful ordinary purchase never issues keys/chests/mods, even if online.
    // Future trusted discovery transactions may consume the stable opportunity ID.
    public TerritoryPurchase Purchase(SettlementTile plot,int playerLevel,int highestVictory,long gems,
        bool online,bool offlineWarningAcknowledged=false,bool managementLocked=false)
    {
        var status=Check(plot,playerLevel,highestVictory,gems,managementLocked);
        if(status==TerritoryPurchaseStatus.Allowed && !online && !offlineWarningAcknowledged)
            status=TerritoryPurchaseStatus.OfflineWarningRequired;
        if(status!=TerritoryPurchaseStatus.Allowed)return new(status,this,gems);
        var target=plots.Single(p=>p.Plot==plot);
        var next=new HashSet<SettlementTile>(owned){plot};
        return new(status,new TerritoryLedger(plots,next,seed),gems-target.GemCost);
    }

    // Ordinary resource type/location is visible in the preview. Richness is
    // exposed only after ownership, never used as authority for rare rewards.
    public TerritoryReveal? Reveal(SettlementTile plot)
    {
        if(!Owns(plot))return null;
        var target=plots.FirstOrDefault(p=>p.Plot==plot);
        if(target==null)return null; // Starting deposits retain existing rates.
        ulong index=(ulong)((plot.Z+1)*3+plot.X+1);
        var rng=new DeterministicRandom(unchecked(seed+index*0x9E3779B97F4A7C15UL));
        return new("discovery."+target.Id,100+(int)rng.NextBelow(51));
    }
}
