namespace Tower.Core;

/// <summary>Provisional run-of-river plant rules. A raised bridge can pass
/// over flowing water, but may not occupy the same footprint as a plant.</summary>
public static class SettlementHydro
{
    public const int Width=2;
    public const int Depth=2;
    public const int MinimumHeadquartersLevel=3;
    public const long Capacity=24;
    public static IReadOnlyList<MaterialAmount> Cost {get;}=Array.AsReadOnly(new[]{
        new MaterialAmount("wood",4),new MaterialAmount("processed-stone",2),
        new MaterialAmount("copper-wire",1)});
    public static IReadOnlyList<MaterialAmount> Refund {get;}=Array.AsReadOnly(Cost
        .Select(x=>new MaterialAmount(x.ResourceId,x.Quantity/2)).Where(x=>x.Quantity>0).ToArray());

    public static bool Contains(SettlementTile anchor,SettlementTile tile)
        => tile.X>=anchor.X && (long)tile.X-anchor.X<Width &&
            tile.Z>=anchor.Z && (long)tile.Z-anchor.Z<Depth;

    /// <summary>Compatibility overload for the original straight river.</summary>
    public static bool HasBypass(IEnumerable<SettlementTile> anchors)
    {
        int left=-OuterWorldGeneration.MaximumRadius*StartingRegion.PlotSize;
        int right=(OuterWorldGeneration.MaximumRadius+1)*StartingRegion.PlotSize;
        return HasBypass(left,right,anchors,_=>(StartingRegion.FrontierRiverStartZ,StartingRegion.FrontierRiverEndZ));
    }

    /// <summary>Follow the cardinal wet-cell path from the upstream map edge to
    /// the downstream edge. Plants must sit within one uninterrupted reach.</summary>
    public static bool HasBypass(StartingRegion region,IEnumerable<SettlementTile> anchors)
        => HasBypass(region.MinimumTile,region.MaximumTileExclusive,anchors,x=>
            region.TryGetRiverCrossSection(x,out int north,out int south)
                ?(Math.Max(north,region.MinimumTile),Math.Min(south,region.MaximumTileExclusive))
                :default);

    private static bool HasBypass(int left,int right,IEnumerable<SettlementTile> anchors,
        Func<int,(int North,int South)> section)
    {
        var spans=new (int North,int South)[right-left];
        for(int x=left;x<right;x++)
        {
            var span=section(x);
            if(span.North>=span.South)return false;
            spans[x-left]=span;
        }

        var blockedOrVisited=new HashSet<SettlementTile>();
        foreach(var anchor in anchors)
        {
            if(anchor.X<left||anchor.X>right-Width)return false;
            var footprintSpan=spans[anchor.X-left];
            if(anchor.Z<footprintSpan.North||(long)anchor.Z+Depth>footprintSpan.South)return false;
            for(int dx=0;dx<Width;dx++)
            {
                if(spans[anchor.X-left+dx]!=footprintSpan)return false;
                for(int dz=0;dz<Depth;dz++)blockedOrVisited.Add(new(anchor.X+dx,anchor.Z+dz));
            }
        }

        var pending=new Queue<SettlementTile>();
        void Add(int x,int z)
        {
            if(x<left||x>=right)return;
            var span=spans[x-left];
            if(z>=span.North&&z<span.South&&blockedOrVisited.Add(new(x,z)))pending.Enqueue(new(x,z));
        }
        for(int z=spans[0].North;z<spans[0].South;z++)Add(left,z);
        while(pending.TryDequeue(out var tile))
        {
            if(tile.X==right-1)return true;
            Add(tile.X-1,tile.Z);Add(tile.X+1,tile.Z);
            Add(tile.X,tile.Z-1);Add(tile.X,tile.Z+1);
        }
        return false;
    }
}

public sealed partial class SettlementSession
{
    private readonly HashSet<SettlementTile> hydroPlants=new();
    public IReadOnlyList<SettlementTile> HydroPlants=>Array.AsReadOnly(
        hydroPlants.OrderBy(t=>t.Z).ThenBy(t=>t.X).ToArray());
    public long HydroPowerCapacity=>hydroPlants.Count*SettlementHydro.Capacity;

    public SettlementTile? HydroAt(SettlementTile tile)
    {
        foreach(var anchor in hydroPlants)
            if(SettlementHydro.Contains(anchor,tile))return anchor;
        return null;
    }

    public bool HydroOccupies(SettlementTile tile)=>HydroAt(tile).HasValue;

    // The bridge partial implements this hook once both batches are combined.
    // It is optional in an isolated hydro build, which has no bridge state.
    partial void QueryHydroBridgeOccupancy(SettlementTile tile,ref bool occupied);

    private BuildResult CheckHydroFootprint(SettlementTile anchor)
    {
        if(!Region.HasRiverFrontier || !Region.ContainsTile(anchor) ||
            anchor.X>Region.MaximumTileExclusive-SettlementHydro.Width ||
            anchor.Z>Region.MaximumTileExclusive-SettlementHydro.Depth)return BuildResult.InvalidTerrain;
        for(int dx=0;dx<SettlementHydro.Width;dx++)
        for(int dz=0;dz<SettlementHydro.Depth;dz++)
        {
            var tile=new SettlementTile(anchor.X+dx,anchor.Z+dz);
            if(!Region.OwnsTile(tile)||Region.TerrainAt(tile)!=SettlementTerrain.Water)return BuildResult.InvalidTerrain;
            bool bridge=false;
            QueryHydroBridgeOccupancy(tile,ref bridge);
            if(bridge||HydroOccupies(tile)||BuildingAt(tile)!=null||HasRoad(tile)||HasRegionalCenter(tile))
                return BuildResult.Occupied;
        }
        return SettlementHydro.HasBypass(Region,hydroPlants.Append(anchor))?BuildResult.Allowed:BuildResult.InvalidTerrain;
    }

    public BuildResult CheckHydro(SettlementTile anchor)
    {
        if(ManagementLocked)return BuildResult.ExpeditionInProgress;
        var placement=CheckHydroFootprint(anchor);
        if(placement!=BuildResult.Allowed)return placement;
        if(HeadquartersLevel<SettlementHydro.MinimumHeadquartersLevel)return BuildResult.HeadquartersUnlock;
        if(hydroPlants.Count>=HeadquartersLevel)return BuildResult.HeadquartersLimit;
        var next=Inventory.TryBatch(SettlementHydro.Cost,[]);
        if(next==null)return BuildResult.InsufficientMaterials;
        return PreservesStartingAccess(next,buildings.Select(b=>b.TypeId))
            ?BuildResult.Allowed:BuildResult.StartingAccess;
    }

    public BuildResult TryBuildHydro(SettlementTile anchor)
    {
        var check=CheckHydro(anchor);
        if(check!=BuildResult.Allowed)return check;
        var next=Inventory.TryBatch(SettlementHydro.Cost,[])!;
        hydroPlants.Add(anchor);
        Inventory=next;
        return BuildResult.Allowed;
    }

    public bool TryRemoveHydro(SettlementTile footprintTile)
    {
        if(ManagementLocked || HydroAt(footprintTile) is not SettlementTile anchor)return false;
        Inventory=Inventory.RefundInvestedMaterials(SettlementHydro.Refund);
        return hydroPlants.Remove(anchor);
    }

    private void RestoreHydroPlants(SettlementTile[]? anchors)
    {
        if(anchors==null || anchors.Length==0)return;
        if(anchors.Length>HeadquartersLevel || HeadquartersLevel<SettlementHydro.MinimumHeadquartersLevel)
            throw new FormatException("Invalid hydro plant count or HQ unlock.");
        foreach(var anchor in anchors)
        {
            if(CheckHydroFootprint(anchor)!=BuildResult.Allowed || !hydroPlants.Add(anchor))
                throw new FormatException("Hydro plant has an invalid or occupied river footprint.");
        }
    }

    private void EncodeHydroPlants(CanonicalState writer)
    {
        // Do not change the historical fingerprint when there are no plants.
        if(hydroPlants.Count==0)return;
        writer.Id("settlement-hydro-v1");writer.Count(hydroPlants.Count);
        foreach(var plant in HydroPlants){writer.Int64(plant.X);writer.Int64(plant.Z);}
    }
}
