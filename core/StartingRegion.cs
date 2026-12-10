namespace Tower.Core;

public readonly record struct SettlementTile(int X, int Z);
public readonly record struct SettlementDeposit(string Id, string ResourceId, SettlementTile Tile);
public enum SettlementTerrain { Grass, Vegetation, Rock, Deposit, Headquarters, ManagementCenter, Water }
public enum PlacementResult { Allowed, OutsidePreview, Unowned, Occupied, ProtectedDeposit, Unsuitable, NeedsClearing, InvalidFootprint }

/// <summary>Versioned authored starting-region prototype. Dimensions, deposit positions and
/// footprint limits are provisional; no economy, land purchase or permanent save schema.</summary>
public sealed class StartingRegion
{
    public const int PlotSize = 16;
    public const string Version = "settlement-region-v4";
    public const string RiverLayoutVersion = "settlement-region-river-v1";
    public const string RiverBendLayoutVersion = "settlement-region-river-v2";
    // This corridor straddles the northern frontier plot boundary. Deposits
    // are generated 3+ cells in from every edge so their cardinal approaches
    // remain dry. Never apply this overlay to an existing layout version.
    public const int FrontierRiverStartZ=-18, FrontierRiverEndZ=-14;
    public bool HasRiverFrontier {get;}
    private readonly bool[]? offsetColumns;
    public string LayoutVersion=>offsetColumns!=null?RiverBendLayoutVersion:HasRiverFrontier?RiverLayoutVersion:Version;

    /// <summary>Authoritative half-open wet interval for one X column. Absent on dry layouts or outside the map.</summary>
    public bool TryGetRiverCrossSection(int x,out int northZ,out int southZ)
    {
        northZ=southZ=0;
        if(!HasRiverFrontier || x<MinimumTile || x>=MaximumTileExclusive)return false;
        int offset=offsetColumns?[x-MinimumTile]==true?1:0;
        northZ=FrontierRiverStartZ+offset;
        southZ=FrontierRiverEndZ+offset;
        return true;
    }

    public bool IsRiverTile(SettlementTile tile)=>TryGetRiverCrossSection(tile.X,out int north,out int south)
        && tile.Z>=north && tile.Z<south;

    public bool IsStraightRiverStation(int x)
    {
        if(!TryGetRiverCrossSection(x,out int north,out int south))return false;
        bool NeighborMatches(int neighbor)=>!TryGetRiverCrossSection(neighbor,out int n,out int s)||(n==north&&s==south);
        return NeighborMatches(x-1) && NeighborMatches(x+1);
    }

    public bool TryGetRiverSpan(SettlementTile plot,out int startZ,out int endZ)
    {
        startZ=endZ=0;
        if(plot.X < -PlotRadius || plot.X > PlotRadius || plot.Z < -PlotRadius || plot.Z > PlotRadius ||
            !TryGetRiverCrossSection(plot.X*PlotSize,out int north,out int south))return false;
        // Only the legacy renderer uses whole-plot strips. Do not silently
        // draw a new layout with the legacy rectangular geometry.
        if(offsetColumns!=null)throw new InvalidOperationException("Bend layout requires cell-based river rendering.");
        int baseZ=plot.Z*PlotSize;
        startZ=Math.Max(baseZ,north);
        endZ=Math.Min(baseZ+PlotSize,south);
        return endZ>startZ;
    }
    public static readonly SettlementTile HeadquartersOrigin = new(7, 7);
    private readonly Dictionary<SettlementTile, SettlementTerrain> terrain = new();
    private TerritoryLedger? territories;
    internal void SetTerritories(TerritoryLedger ledger)=>territories=ledger;
    public int PlotRadius {get;}
    public int MinimumTile=>-PlotRadius*PlotSize;
    public int MaximumTileExclusive=>(PlotRadius+1)*PlotSize;
    public int MaximumPlotCount=>(2*PlotRadius+1)*(2*PlotRadius+1);
    public bool ContainsTile(SettlementTile tile)=>tile.X>=MinimumTile && tile.X<MaximumTileExclusive && tile.Z>=MinimumTile && tile.Z<MaximumTileExclusive;
    public bool OwnsTile(SettlementTile tile)=>ContainsTile(tile) && (territories?.Owns(PlotOf(tile))??Owned(tile));
    public IEnumerable<SettlementDeposit> OwnedDeposits=>PreviewDeposits.Where(d=>OwnsTile(d.Tile));
    public static readonly SettlementTile TowerResearchOrigin = new(4, 7);
    public static readonly SettlementTile CommandersOrigin = new(10, 7);
    public string? ManagementBuildingAt(SettlementTile tile)
    {
        if (tile.X >= 7 && tile.X <= 8 && tile.Z >= 7 && tile.Z <= 8) return "hq";
        if (tile.X >= 4 && tile.X <= 5 && tile.Z >= 7 && tile.Z <= 8) return "tower-research";
        if (tile.X >= 10 && tile.X <= 11 && tile.Z >= 7 && tile.Z <= 8) return "commanders";
        return null;
    }
    public IReadOnlyList<SettlementDeposit> Deposits { get; } = Array.AsReadOnly(new[]
    {
        new SettlementDeposit("deposit.wood-1", "wood", new(3, 3)),
        new SettlementDeposit("deposit.stone-1", "stone", new(12, 3)),
        new SettlementDeposit("deposit.copper-1", "copper", new(3, 12)),
        new SettlementDeposit("deposit.iron-1", "iron", new(12, 12)),
        // Former protected rock tiles: no historical legal building or clearing
        // can occupy either location. Do not move the four original deposits.
        new SettlementDeposit("deposit.coal-1", "coal", new(0,14)),
        new SettlementDeposit("deposit.oil-1", "oil", new(15,0))
    });

    public IReadOnlyList<SettlementDeposit> PreviewDeposits { get; }

    public StartingRegion(bool specializedResources=false,bool expandedWorld=false,ulong worldSeed=1000,bool riverFrontier=false,bool riverBends=false)
    {
        if(riverBends && !riverFrontier)throw new ArgumentException("Bend layout requires a river.",nameof(riverBends));
        if(riverFrontier && !expandedWorld)throw new ArgumentException("River layout requires the expanded region.",nameof(riverFrontier));
        HasRiverFrontier=riverFrontier;
        PlotRadius=expandedWorld?OuterWorldGeneration.MaximumRadius:1;
        specializedResources|=expandedWorld;
        foreach (var deposit in Deposits) terrain.Add(deposit.Tile, SettlementTerrain.Deposit);
        for (int z = 7; z <= 8; z++)
            for (int x = 7; x <= 8; x++)
                terrain.Add(new(x, z), SettlementTerrain.Headquarters);
        foreach (var origin in new[] { TowerResearchOrigin, CommandersOrigin })
            for (int z = origin.Z; z < origin.Z + 2; z++)
                for (int x = origin.X; x < origin.X + 2; x++)
                    terrain.Add(new(x, z), SettlementTerrain.ManagementCenter);
        foreach (var tile in new SettlementTile[] { new(1, 5), new(2, 5), new(5, 13), new(13, 7), new(14, 7) })
            terrain.Add(tile, SettlementTerrain.Vegetation);
        foreach (var tile in new SettlementTile[] { new(0, 15), new(1, 15), new(14, 0) })
            terrain.Add(tile, SettlementTerrain.Rock);

        // Provisional reproducible neighboring terrain. No purchases, discoveries or richness rolls.
        var preview = new List<SettlementDeposit>(Deposits);
        for (int pz = -1; pz <= 1; pz++)
            for (int px = -1; px <= 1; px++)
            {
                if (px == 0 && pz == 0) continue;
                int index = (pz + 1) * 3 + px + 1;
                var rng = new DeterministicRandom(1000UL + (ulong)index);
                int ox = px * PlotSize, oz = pz * PlotSize;
                var tile = new SettlementTile(ox + 3 + (int)rng.NextBelow(10), oz + 3 + (int)rng.NextBelow(10));
                // Preserve all neighboring preview identities and RNG calls from v3.
                string resource = Deposits[(int)rng.NextBelow(4UL)].ResourceId;
                // Versioned resource specialization only. Preserve the
                // original RNG calls, identities, positions and terrain.
                if(specializedResources)
                {
                    if(px==-1 && pz==-1)resource="coal";
                    if(px==-1 && pz==1)resource="oil";
                }
                var deposit = new SettlementDeposit("deposit.preview-" + index.ToString(System.Globalization.CultureInfo.InvariantCulture), resource, tile);
                preview.Add(deposit);
                terrain.Add(tile, SettlementTerrain.Deposit);
                for (int i = 0; i < 20; i++)
                {
                    var feature = new SettlementTile(ox + (int)rng.NextBelow(PlotSize), oz + (int)rng.NextBelow(PlotSize));
                    terrain.TryAdd(feature, i < 14 ? SettlementTerrain.Vegetation : SettlementTerrain.Rock);
                }
            }
        if(expandedWorld)
            foreach(var plot in OuterWorldGeneration.Coordinates())
            {
                var generated=OuterWorldGeneration.Generate(worldSeed,plot);
                preview.Add(generated.Preview.Deposit);
                foreach(var feature in generated.Features)terrain.Add(feature.Key,feature.Value);
            }
        PreviewDeposits = preview.AsReadOnly();
        // Experimental topology exercised directly in tests, not selected by
        // SettlementSession or accepted by save loading before native art fits.
        if(riverBends)offsetColumns=CreateBendColumns(preview);
    }

    private bool[] CreateBendColumns(List<SettlementDeposit> deposits)
    {
        var protectedCells=deposits.SelectMany(d=>OptionalTransport.Neighbors(d.Tile).Append(d.Tile)).ToHashSet();
        var columns=new bool[MaximumTileExclusive-MinimumTile];
        int runStart=MinimumTile;
        for(int x=MinimumTile;x<=MaximumTileExclusive;x++)
        {
            // Step one cell south. Keep short interrupted runs straight so
            // each shifted reach has room for crossings beside the bends.
            int phase=((x+9)%32+32)%32;
            bool shift=x>MinimumTile && x<MaximumTileExclusive-1 && phase<18 &&
                !protectedCells.Contains(new(x,FrontierRiverEndZ));
            if(shift)continue;
            if(x-runStart>=6)Array.Fill(columns,true,runStart-MinimumTile,x-runStart);
            runStart=x+1;
        }
        return columns;
    }

    public bool TryClearVegetation(SettlementTile tile)
    {
        if (!OwnsTile(tile) || TerrainAt(tile) != SettlementTerrain.Vegetation) return false;
        return terrain.Remove(tile);
    }

    public static bool InPreview(SettlementTile tile) =>
        tile.X >= -PlotSize && tile.X < 2 * PlotSize && tile.Z >= -PlotSize && tile.Z < 2 * PlotSize;
    public static bool Owned(SettlementTile tile) =>
        tile.X >= 0 && tile.X < PlotSize && tile.Z >= 0 && tile.Z < PlotSize;

    public static SettlementTile PlotOf(SettlementTile tile) =>
        new(FloorPlot(tile.X), FloorPlot(tile.Z));

    private static int FloorPlot(int coordinate) =>
        coordinate / PlotSize - (coordinate % PlotSize < 0 ? 1 : 0);

    public SettlementTerrain TerrainAt(SettlementTile tile)
    {
        if (!ContainsTile(tile)) throw new ArgumentOutOfRangeException(nameof(tile));
        if(IsRiverTile(tile))
            return SettlementTerrain.Water;
        return terrain.TryGetValue(tile, out var kind) ? kind : SettlementTerrain.Grass;
    }

    public PlacementResult CheckPlacement(SettlementTile origin, int width, int depth, bool rotated = false)
    {
        if (width is < 1 or > PlotSize || depth is < 1 or > PlotSize)
            return PlacementResult.InvalidFootprint;
        if (rotated) (width, depth) = (depth, width);
        // Long arithmetic prevents wrapping invalid extreme origins into owned land.
        long endX = (long)origin.X + width - 1, endZ = (long)origin.Z + depth - 1;
        if (!ContainsTile(origin) || endX >= MaximumTileExclusive || endZ >= MaximumTileExclusive)
            return PlacementResult.OutsidePreview;
        // Check every crossed plot, including corners; never bridge an unowned plot.
        for(int pz=FloorPlot(origin.Z);pz<=FloorPlot((int)endZ);pz++)
            for(int px=FloorPlot(origin.X);px<=FloorPlot((int)endX);px++)
                if(!OwnsTile(new(px*PlotSize,pz*PlotSize)))return PlacementResult.Unowned;
        bool clearing = false;
        for (int z = origin.Z; z <= endZ; z++)
            for (int x = origin.X; x <= endX; x++)
                switch (TerrainAt(new(x, z)))
                {
                    case SettlementTerrain.Headquarters:
                    case SettlementTerrain.ManagementCenter: return PlacementResult.Occupied;
                    case SettlementTerrain.Deposit: return PlacementResult.ProtectedDeposit;
                    case SettlementTerrain.Water:
                    case SettlementTerrain.Rock: return PlacementResult.Unsuitable;
                    case SettlementTerrain.Vegetation: clearing = true; break;
                }
        return clearing ? PlacementResult.NeedsClearing : PlacementResult.Allowed;
    }

    public string Fingerprint() => CanonicalState.Digest(w =>
    {
        w.Id(LayoutVersion); w.Count(PlotSize);
        for (int z = MinimumTile; z < MaximumTileExclusive; z++)
            for (int x = MinimumTile; x < MaximumTileExclusive; x++)
                w.Int64((int)TerrainAt(new(x, z)));
        w.Count(PreviewDeposits.Count);
        foreach (var deposit in PreviewDeposits.OrderBy(d => d.Id, StringComparer.Ordinal))
        {
            w.Id(deposit.Id); w.Id(deposit.ResourceId);
            w.Int64(deposit.Tile.X); w.Int64(deposit.Tile.Z);
        }
    });
}
