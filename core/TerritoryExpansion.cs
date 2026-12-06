namespace Tower.Core;

// M05.01 territory ownership foundation. Live local gem debit and durable
// checkpoints are connected; terrain access, UI and trusted issuance are not yet.
public enum TerritoryBiome { Grassland, Woodland, RockyUplands, Frozen, Arid }
// Integer weights sum to 10,000. Visual sampling only; never changes deposits or placement.
public readonly record struct BiomeBlend(int Grassland,int Woodland,int RockyUplands,int Frozen=0,int Arid=0);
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
    public const string BiomeRichnessVersion = "territory-biome-richness-v2";
    public const string SpecializedBiomeVersion = "territory-specialized-biomes-v3";
    public const string ExpandedWorldVersion="territory-expanded-world-v4";
    public bool ExpandedWorld=>PolicyVersion==ExpandedWorldVersion;
    public bool SpecializedResources=>PolicyVersion==SpecializedBiomeVersion || ExpandedWorld;
    public int PlotRadius=>ExpandedWorld?OuterWorldGeneration.MaximumRadius:1;
    public ulong Seed=>seed;
    public string PolicyVersion {get;}
    public static readonly SettlementTile Home = new(0,0);
    private readonly IReadOnlyList<TerritoryPreview> plots;
    private readonly HashSet<SettlementTile> owned;
    private readonly ulong seed;
    public IReadOnlyList<TerritoryPreview> Plots => plots;
    public IReadOnlyList<SettlementTile> OwnedPlots => Array.AsReadOnly(owned.OrderBy(p=>p.Z).ThenBy(p=>p.X).ToArray());

    private TerritoryLedger(IReadOnlyList<TerritoryPreview> plots, HashSet<SettlementTile> owned, ulong seed,string policyVersion)
    {
        this.plots=plots; this.owned=owned; this.seed=seed;PolicyVersion=policyVersion;
    }

    public static TerritoryLedger Create(ulong seed=1000,bool biomeRichness=false,bool specializedResources=false,bool expandedWorld=false)
    {
        specializedResources|=expandedWorld;
        var region=new StartingRegion(specializedResources);
        var previews=region.PreviewDeposits.Where(d=>!StartingRegion.Owned(d.Tile)).Select(d=>
        {
            var plot=StartingRegion.PlotOf(d.Tile);
            int index=(plot.Z+1)*3+plot.X+1;
            bool special=plot==new SettlementTile(1,1);
            // Provisional corner climates extend visual variety. Keep the
            // existing deposit identity, richness roll, terrain and eligibility
            // intact: previously owned plots must not become ineligible.
            var biome=plot switch
            {
                {X:-1,Z:-1}=>TerritoryBiome.Frozen,
                {X:-1,Z:1}=>TerritoryBiome.Arid,
                _=>d.ResourceId switch
                {
                    "wood"=>TerritoryBiome.Woodland,
                    "stone" or "iron"=>TerritoryBiome.RockyUplands,
                    _=>TerritoryBiome.Grassland
                }
            };
            // New-world-only candidate progression. No HQ age cutoff;
            // unusual corners require earned player progression and victory.
            bool frozen=specializedResources && biome==TerritoryBiome.Frozen;
            bool arid=specializedResources && biome==TerritoryBiome.Arid;
            return new TerritoryPreview("plot.preview-"+index.ToString(System.Globalization.CultureInfo.InvariantCulture),
                plot,biome,d,arid?3:frozen||special?2:1,arid?5:frozen?4:special?3:2,
                frozen||arid||special?1:0);
        }).ToList();
        if(expandedWorld)
            previews.AddRange(OuterWorldGeneration.Coordinates().Select(p=>OuterWorldGeneration.Generate(seed,p).Preview));
        var ordered=previews.OrderBy(p=>p.Plot.Z).ThenBy(p=>p.Plot.X).ToArray();
        return new TerritoryLedger(Array.AsReadOnly(ordered),new HashSet<SettlementTile>{Home},seed,
            expandedWorld?ExpandedWorldVersion:specializedResources?SpecializedBiomeVersion:biomeRichness?BiomeRichnessVersion:Version);
    }

    public bool Owns(SettlementTile plot)=>owned.Contains(plot);

    public TerritoryBiome BiomeAtPlot(SettlementTile plot)
    {
        if(plot==Home)return TerritoryBiome.Grassland;
        return plots.FirstOrDefault(p=>p.Plot==plot)?.Biome
            ??throw new ArgumentOutOfRangeException(nameof(plot));
    }

    // Sample shared world vertices, not per-plot random colors. Blend over an
    // eight-tile band centered on each plot boundary; clamp at world edges.
    // Ownership, discovery and building/clearing operations cannot affect this.
    public BiomeBlend BiomeAtVertex(int x,int z)
    {
        int radius=PlotRadius,plotSize=StartingRegion.PlotSize;
        if(x< -radius*plotSize || x>(radius+1)*plotSize ||
            z< -radius*plotSize || z>(radius+1)*plotSize)
            throw new ArgumentOutOfRangeException(nameof(x));
        static (int Lower,int Upper,int Weight) Axis(int coordinate,int radius)
        {
            int size=StartingRegion.PlotSize;
            int shifted=Math.Clamp(coordinate,-radius*size+size/2,radius*size+size/2)+radius*size-size/2;
            int lower=shifted/size-radius;
            return (lower,Math.Min(radius,lower+1),Math.Clamp((shifted%size-size/4)*100/(size/2),0,100));
        }
        var ax=Axis(x,radius);var az=Axis(z,radius);
        int grass=0,wood=0,rock=0,frozen=0,arid=0;
        void Add(int px,int pz,int weight)
        {
            switch(BiomeAtPlot(new(px,pz)))
            {
                case TerritoryBiome.Grassland:grass+=weight;break;
                case TerritoryBiome.Woodland:wood+=weight;break;
                case TerritoryBiome.RockyUplands:rock+=weight;break;
                case TerritoryBiome.Frozen:frozen+=weight;break;
                case TerritoryBiome.Arid:arid+=weight;break;
            }
        }
        Add(ax.Lower,az.Lower,(100-ax.Weight)*(100-az.Weight));
        Add(ax.Upper,az.Lower,ax.Weight*(100-az.Weight));
        Add(ax.Lower,az.Upper,(100-ax.Weight)*az.Weight);
        Add(ax.Upper,az.Upper,ax.Weight*az.Weight);
        return new(grass,wood,rock,frozen,arid);
    }

    public TerritoryCheckpoint Capture()=>new(PolicyVersion,seed,OwnedPlots.ToArray());

    public static TerritoryLedger Restore(TerritoryCheckpoint checkpoint,int playerLevel,int highestVictory)
    {
        ArgumentNullException.ThrowIfNull(checkpoint);
        int maxPlots=checkpoint.Version==ExpandedWorldVersion?25:9;
        if((checkpoint.Version!=Version && checkpoint.Version!=BiomeRichnessVersion && checkpoint.Version!=SpecializedBiomeVersion && checkpoint.Version!=ExpandedWorldVersion) || checkpoint.OwnedPlots==null ||
            checkpoint.OwnedPlots.Length<1 || checkpoint.OwnedPlots.Length>maxPlots || playerLevel<1 || highestVictory<0)
            throw new FormatException("Invalid territory checkpoint.");
        var ledger=Create(checkpoint.Seed,checkpoint.Version==BiomeRichnessVersion,checkpoint.Version==SpecializedBiomeVersion,checkpoint.Version==ExpandedWorldVersion);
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
        return new(status,new TerritoryLedger(plots,next,seed,PolicyVersion),gems-target.GemCost);
    }

    // Ordinary resource type/location is visible in the preview. Richness is
    // exposed only after ownership, never used as authority for rare rewards.
    public TerritoryReveal? Reveal(SettlementTile plot)
    {
        if(!Owns(plot))return null;
        var target=plots.FirstOrDefault(p=>p.Plot==plot);
        if(target==null)return null; // Starting deposits retain existing rates.
        ulong index=OuterWorldGeneration.Contains(plot)?(ulong)(9+(plot.Z+2)*5+plot.X+2):(ulong)((plot.Z+1)*3+plot.X+1);
        var rng=new DeterministicRandom(unchecked(seed+index*0x9E3779B97F4A7C15UL));
        // The version is durable. Existing settlements preserve their
        // exact original roll; new settlements have provisional localized
        // richness bands. Do not reveal an individual roll before purchase.
        var (minimum,maximum)=PolicyVersion!=Version?target.Biome switch
        {
            TerritoryBiome.Woodland or TerritoryBiome.RockyUplands=>(110,150),
            TerritoryBiome.Frozen or TerritoryBiome.Arid=>(120,150),
            _=>(100,130)
        }:(100,150);
        return new("discovery."+target.Id,minimum+(int)rng.NextBelow((ulong)(maximum-minimum+1)));
    }
}
