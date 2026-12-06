namespace Tower.Core;

/// <summary>Candidate outer-world generation for D-02/D-12. Pure, bounded
/// and order-independent; not yet an authority for live placement or saves.
/// The existing authored 3x3 region is deliberately outside this generator.
/// A future versioned policy may expose these plots through the territory ledger.</summary>
public static class OuterWorldGeneration
{
    public const string Version="outer-world-generation-v1";
    public const int MinimumRadius=2;
    public const int MaximumRadius=2;

    public sealed record GeneratedPlot(TerritoryPreview Preview,
        IReadOnlyDictionary<SettlementTile,SettlementTerrain> Features);

    public static bool Contains(SettlementTile plot)=>
        Math.Max(Math.Abs((long)plot.X),Math.Abs((long)plot.Z)) is >=MinimumRadius and <=MaximumRadius;

    public static IReadOnlyList<SettlementTile> Coordinates()
    {
        var plots=new List<SettlementTile>();
        for(int z=-MaximumRadius;z<=MaximumRadius;z++)
            for(int x=-MaximumRadius;x<=MaximumRadius;x++)
                if(Contains(new(x,z)))plots.Add(new(x,z));
        return plots.AsReadOnly();
    }

    private static string CoordinateId(int value)=>
        (value<0?"n":"p")+Math.Abs(value).ToString(System.Globalization.CultureInfo.InvariantCulture);

    // Coordinate-addressed streams are independent of traversal order, and
    // do not depend on the dimensions of a later expanded world.
    private static ulong PlotSeed(ulong seed,SettlementTile plot)
    {
        unchecked
        {
            return seed ^ 0xD1B54A32D192ED03UL ^
                ((ulong)(uint)plot.X*0x9E3779B97F4A7C15UL) ^
                ((ulong)(uint)plot.Z*0x94D049BB133111EBUL);
        }
    }

    public static GeneratedPlot Generate(ulong seed,SettlementTile plot)
    {
        if(!Contains(plot))throw new ArgumentOutOfRangeException(nameof(plot));
        var rng=new DeterministicRandom(PlotSeed(seed,plot));
        // Continue the inner world's frozen northwest and arid southwest;
        // retain mixed temperate terrain across the eastern frontier.
        // These are candidate resource distributions, not final balance.
        var biome=plot.X<0 && plot.Z<0?TerritoryBiome.Frozen:
            plot.X<0 && plot.Z>0?TerritoryBiome.Arid:
            plot.X>0 && plot.Z>0?TerritoryBiome.RockyUplands:
            plot.X>0 && plot.Z<=0?TerritoryBiome.Woodland:TerritoryBiome.Grassland;
        string[] resources=biome switch
        {
            TerritoryBiome.Frozen=>new[]{"coal","coal","coal","iron"},
            TerritoryBiome.Arid=>new[]{"oil","oil","oil","stone"},
            TerritoryBiome.RockyUplands=>new[]{"iron","stone","iron","copper"},
            TerritoryBiome.Woodland=>new[]{"wood","wood","wood","stone"},
            _=>new[]{"wood","stone","copper","iron"}
        };
        string resource=resources[(int)rng.NextBelow((ulong)resources.Length)];
        int size=StartingRegion.PlotSize,ox=plot.X*size,oz=plot.Z*size;
        var tile=new SettlementTile(ox+3+(int)rng.NextBelow(10),oz+3+(int)rng.NextBelow(10));
        string suffix=CoordinateId(plot.X)+"."+CoordinateId(plot.Z);
        var deposit=new SettlementDeposit("deposit.outer."+suffix,resource,tile);
        // Reserve the four cardinal approaches so every resource has a legal
        // extractor site after purchase, regardless of terrain RNG.
        var features=new Dictionary<SettlementTile,SettlementTerrain>{{tile,SettlementTerrain.Deposit}};
        int vegetation=biome switch
        {
            TerritoryBiome.Woodland=>28,
            TerritoryBiome.Grassland=>16,
            TerritoryBiome.RockyUplands=>8,
            TerritoryBiome.Frozen=>6,
            _=>3
        };
        int rock=biome is TerritoryBiome.RockyUplands or TerritoryBiome.Frozen?20:10;
        for(int i=0;i<vegetation+rock;i++)
        {
            var candidate=new SettlementTile(ox+(int)rng.NextBelow((ulong)size),oz+(int)rng.NextBelow((ulong)size));
            if(Math.Abs(candidate.X-tile.X)+Math.Abs(candidate.Z-tile.Z)<=1)continue;
            features.TryAdd(candidate,i<vegetation?SettlementTerrain.Vegetation:SettlementTerrain.Rock);
        }
        bool unusual=biome is TerritoryBiome.Frozen or TerritoryBiome.Arid;
        var preview=new TerritoryPreview("plot.outer."+suffix,plot,biome,deposit,unusual?4:3,unusual?7:6,2);
        return new(preview,new System.Collections.ObjectModel.ReadOnlyDictionary<SettlementTile,SettlementTerrain>(features));
    }

    public static string Fingerprint(GeneratedPlot plot)=>CanonicalState.Digest(w=>
    {
        w.Id(Version);
        var p=plot.Preview;
        w.Id(p.Id);w.Int64(p.Plot.X);w.Int64(p.Plot.Z);w.Int64((int)p.Biome);
        w.Id(p.Deposit.Id);w.Id(p.Deposit.ResourceId);w.Int64(p.Deposit.Tile.X);w.Int64(p.Deposit.Tile.Z);
        w.Int64(p.GemCost);w.Int64(p.RequiredLevel);w.Int64(p.RequiredVictory);
        w.Count(plot.Features.Count);
        foreach(var pair in plot.Features.OrderBy(x=>x.Key.Z).ThenBy(x=>x.Key.X))
        {w.Int64(pair.Key.X);w.Int64(pair.Key.Z);w.Int64((int)pair.Value);}
    });
}
