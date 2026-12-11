namespace Tower.Core;

public sealed record TransportPlacementIssue(SettlementTile Tile,PlacementResult Status);
public sealed record TransportFacilityConnection(long FacilityId,bool Connected);
public sealed record RoadRemovalImpact(int DisconnectedRoads,int ExtractorsLosingBonus,int ManufacturersLosingBonus);
// Cosmetic presentation only: not a civilization age, unlock or economic rule.
public enum TransportVehicleStyle { Cart,IndustrialHauler,ElectricCarrier }

/// <summary>Read-only preview of a proposed or installed road layout.</summary>
public sealed record TransportLayoutPreview(IReadOnlyList<SettlementTile> Roads,
    IReadOnlyList<TransportPlacementIssue> Issues,
    IReadOnlyList<SettlementTile> HeadquartersConnectedRoads,
    IReadOnlyList<TransportFacilityConnection> Facilities)
{
    public bool Valid=>Issues.Count==0;
}

/// <summary>Provisional first transport technology: one-tile roads on suitable
/// owned land. Orthogonal road connectivity from any edge of the existing
/// HQ footprint; diagonal contact does not count. Industrial extractors and
/// manufacturing facilities adjoining that component are potential bonus
/// recipients. No mandatory routes or logistics simulation.</summary>
public static class OptionalTransport
{
    internal static IEnumerable<SettlementTile> Neighbors(SettlementTile tile)
    {
        yield return new(tile.X-1,tile.Z);
        yield return new(tile.X+1,tile.Z);
        yield return new(tile.X,tile.Z-1);
        yield return new(tile.X,tile.Z+1);
    }

    public static bool CanTraverse(StartingRegion region,SettlementTile a,SettlementTile b)
    {
        // Wet deck lanes continue along the crossing only. Parallel bridges
        // must not create a lateral junction over the channel.
        if(Math.Abs((long)a.X-b.X)+Math.Abs((long)a.Z-b.Z)!=1)return false;
        return a.X==b.X || (!region.IsRiverTile(a) && !region.IsRiverTile(b));
    }

    internal static HashSet<SettlementTile> ConnectedRoads(StartingRegion region,HashSet<SettlementTile> roadSet)
    {
        var connected=new HashSet<SettlementTile>();
        var queue=new Queue<SettlementTile>();
        foreach(var tile in roadSet)
            if(Neighbors(tile).Any(n=>region.ManagementBuildingAt(n)=="hq") && connected.Add(tile))
                queue.Enqueue(tile);
        while(queue.Count>0)
        {
            var current=queue.Dequeue();
            foreach(var n in Neighbors(current))
                if(roadSet.Contains(n) && CanTraverse(region,current,n) && connected.Add(n))queue.Enqueue(n);
        }
        return connected;
    }

    public static TransportLayoutPreview Inspect(SettlementSession session,IEnumerable<SettlementTile> proposed)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(proposed);
        // Layout is a set, so duplicate brush samples never multiply a road
        // or future costs/bonuses. Validate every distinct cell against the preview.
        var roads=proposed.Distinct().OrderBy(t=>t.Z).ThenBy(t=>t.X).ToArray();
        var issues=roads.Select(t=>new TransportPlacementIssue(t,session.CheckRoadTerrain(t)))
            .Where(x=>x.Status!=PlacementResult.Allowed).ToArray();
        var network=roads.Concat(session.Bridges.SelectMany(SettlementSession.BridgeFootprint)).ToHashSet();
        var connected=new HashSet<SettlementTile>();
        // Reject a malformed plan as a whole rather than accidentally
        // granting connections through an illegal or unowned tile.
        if(issues.Length==0)
        {
            connected=ConnectedRoads(session.Region,network);
        }
        var facilities=session.Buildings.Where(b=>
        {
            var def=SettlementSession.Definition(b.TypeId);
            return def.IsExtraction || def.IsManufacturing;
        }).OrderBy(b=>b.Id).Select(b=>new TransportFacilityConnection(b.Id,
            Neighbors(b.Tile).Any(connected.Contains))).ToArray();
        return new(Array.AsReadOnly(network.OrderBy(t=>t.Z).ThenBy(t=>t.X).ToArray()),Array.AsReadOnly(issues),
            Array.AsReadOnly(connected.OrderBy(t=>t.Z).ThenBy(t=>t.X).ToArray()),
            Array.AsReadOnly(facilities));
    }
}


public sealed partial class SettlementSession
{
    private readonly HashSet<SettlementTile> roads=new();
    private HashSet<SettlementTile>? connectedRoadCache;
    public const int RoadExtractionBonusPercent=10;
    // Derived from road topology, not saved or recomputed on each work tick.
    // Buildings can move without invalidating the road graph.
    public const int RoadManufacturingBonusPercent=10;
    private bool HasConnectedRoad(ExtractionBuilding building)
    {
        if(roads.Count==0 && bridges.Count==0)return false;
        connectedRoadCache??=OptionalTransport.ConnectedRoads(Region,InstalledTransport().ToHashSet());
        return OptionalTransport.Neighbors(building.Tile).Any(connectedRoadCache.Contains);
    }
    public int ExtractionTransportBonus(ExtractionBuilding building)=>
        Definition(building.TypeId).IsExtraction && HasConnectedRoad(building)?RoadExtractionBonusPercent:0;
    public int ManufacturingTransportBonus(ExtractionBuilding building)=>
        Definition(building.TypeId).IsManufacturing && HasConnectedRoad(building)?RoadManufacturingBonusPercent:0;
    internal int OrdinaryWorkHundredths(ExtractionBuilding building)=>
        SettlementManufacturing.WorkPerSecond(building.PurchasedNodes)*(100+ManufacturingTransportBonus(building)+RegionalProductionBonus(building));
    public IReadOnlyList<SettlementTile> Roads=>Array.AsReadOnly(roads.OrderBy(t=>t.Z).ThenBy(t=>t.X).ToArray());
    public static IReadOnlyList<MaterialAmount> RoadCost {get;}=
        Array.AsReadOnly(new MaterialAmount[]{new("wood",1),new("stone",1)});
    public const int MaxRoadRunLength=16;
    public enum RoadRunTurn { None, RowFirst, ColumnFirst }
    public sealed record RoadRunPreview(BuildResult Result,IReadOnlyList<SettlementTile> Cells,
        IReadOnlyList<SettlementTile> NewTiles,IReadOnlyList<MaterialAmount> Cost,
        SettlementTile? BlockedTile=null,PlacementResult? BlockedPlacement=null);

    // Runs share prices, terrain and reserve with ordinary single roads.
    // A corner is opt-in and deterministic; never choose an alternate route
    // on behalf of the caller, or count the shared corner twice.
    public RoadRunPreview PreviewRoadRun(SettlementTile start,SettlementTile end,RoadRunTurn turn=RoadRunTurn.None)
    {
        long dx=(long)end.X-start.X,dz=(long)end.Z-start.Z;
        long count=Math.Abs(dx)+Math.Abs(dz)+1;
        if(!Enum.IsDefined(turn) || (dx!=0 && dz!=0 && turn==RoadRunTurn.None) || count>MaxRoadRunLength)
            return new(BuildResult.InvalidTerrain,[],[],[]);
        int xLength=(int)Math.Abs(dx),zLength=(int)Math.Abs(dz);
        var cells=Enumerable.Range(0,(int)count).Select(i=>
        {
            int alongRow=turn==RoadRunTurn.ColumnFirst?Math.Max(0,i-zLength):Math.Min(i,xLength);
            int alongColumn=i-alongRow;
            return new SettlementTile(start.X+alongRow*Math.Sign(dx),start.Z+alongColumn*Math.Sign(dz));
        }).ToArray();
        var fresh=cells.Where(t=>!HasOrdinaryRoad(t)).ToArray();
        var cost=fresh.Length==0 ? Array.Empty<MaterialAmount>() :
            RoadCost.Select(c=>new MaterialAmount(c.ResourceId,c.Quantity*fresh.Length)).ToArray();
        if(ManagementLocked)return new(BuildResult.ExpeditionInProgress,cells,fresh,cost);
        foreach(var tile in fresh)
        {
            if(HasBridge(tile))return new(BuildResult.Occupied,cells,fresh,cost,tile,PlacementResult.Occupied);
            var placement=CheckRoadTerrain(tile);
            if(placement!=PlacementResult.Allowed)
                return new(placement==PlacementResult.Occupied?BuildResult.Occupied:BuildResult.InvalidTerrain,
                    cells,fresh,cost,tile,placement);
        }
        if(fresh.Length==0)return new(BuildResult.NoSelection,cells,fresh,cost);
        var next=Inventory.TryBatch(cost,[]);
        if(next==null)return new(BuildResult.InsufficientMaterials,cells,fresh,cost);
        return new(PreservesStartingAccess(next,buildings.Select(b=>b.TypeId))?
            BuildResult.Allowed:BuildResult.StartingAccess,cells,fresh,cost);
    }

    public BuildResult TryBuildRoadRun(SettlementTile start,SettlementTile end,RoadRunTurn turn=RoadRunTurn.None)
    {
        var preview=PreviewRoadRun(start,end,turn);
        if(preview.Result!=BuildResult.Allowed)return preview.Result;
        // Validate the final ledger before installing any cell.
        var next=Inventory.TryBatch(preview.Cost,[])!;
        roads.UnionWith(preview.NewTiles);
        connectedRoadCache=null;
        Inventory=next;
        return BuildResult.Allowed;
    }
    public bool HasRoad(SettlementTile tile)=>HasOrdinaryRoad(tile)||HasBridge(tile);
    // Existing roads are legal members of a topology preview; actual
    // construction checks duplicate occupancy separately.
    internal PlacementResult CheckRoadTerrain(SettlementTile tile)
    {
        var result=Region.CheckPlacement(tile,1,1);
        return result==PlacementResult.Allowed && (BuildingAt(tile)!=null || HasRegionalCenter(tile))?PlacementResult.Occupied:result;
    }
    public BuildResult CheckRoad(SettlementTile tile)
    {
        if(ManagementLocked)return BuildResult.ExpeditionInProgress;
        if(HasRoad(tile) || BuildingAt(tile)!=null || HasRegionalCenter(tile))return BuildResult.Occupied;
        if(CheckRoadTerrain(tile)!=PlacementResult.Allowed)return BuildResult.InvalidTerrain;
        var next=Inventory.TryBatch(RoadCost,[]);
        if(next==null)return BuildResult.InsufficientMaterials;
        return PreservesStartingAccess(next,buildings.Select(b=>b.TypeId))?
            BuildResult.Allowed:BuildResult.StartingAccess;
    }
    public BuildResult TryBuildRoad(SettlementTile tile)
    {
        var gate=CheckRoad(tile);
        if(gate!=BuildResult.Allowed)return gate;
        var next=Inventory.TryBatch(RoadCost,[])!;
        roads.Add(tile);
        connectedRoadCache=null;
        Inventory=next;
        return gate;
    }
    // No refund in the first provisional implementation; no resource grants
    // or storage interactions. The road can be rebuilt normally.
    public bool TryRemoveRoad(SettlementTile tile)
    {
        if(ManagementLocked || (!roads.Remove(tile) && !TryRemoveBridgeAt(tile)))return false;
        connectedRoadCache=null;
        return true;
    }
    public TransportLayoutPreview InspectTransport()=>OptionalTransport.Inspect(this,Roads);
    public TransportVehicleStyle InspectTransportVehicleStyle()
    {
        // Actual installed facilities, not HQ or player level. No permanent
        // research tree or mandatory transport prerequisite. Losing a facility
        // changes only the cosmetic fleet, not road topology or efficiency.
        bool factory=buildings.Any(b=>b.TypeId==SettlementManufacturing.FactoryId);
        bool solar=buildings.Any(b=>b.TypeId==ExtractionDefinition.SolarGeneratorId);
        if(factory && solar)return TransportVehicleStyle.ElectricCarrier;
        return buildings.Any(b=>b.TypeId==SettlementManufacturing.SmelterId ||
            b.TypeId==SettlementManufacturing.FactoryId || Definition(b.TypeId).IsGenerator)
            ?TransportVehicleStyle.IndustrialHauler:TransportVehicleStyle.Cart;
    }

    // On-demand preview only, never modify the installed roads, topology
    // cache, inventory or production state. Count remaining roads which lose
    // HQ access (not the removed cell itself) and unique affected facilities.
    public RoadRemovalImpact? PreviewRoadRemoval(SettlementTile tile)
    {
        if(ManagementLocked || !HasRoad(tile))return null;
        var network=InstalledTransport().ToHashSet();
        var before=OptionalTransport.ConnectedRoads(Region,network);
        var removed=(BridgeAt(tile) is SettlementTile anchor?BridgeFootprint(anchor):new[]{tile}).ToHashSet();
        var remaining=network.Except(removed).ToHashSet();
        var after=OptionalTransport.ConnectedRoads(Region,remaining);
        int disconnected=before.Count(t=>!removed.Contains(t) && !after.Contains(t));
        int extraction=0,manufacturing=0;
        foreach(var b in buildings)
        {
            var def=Definition(b.TypeId);
            if(!def.IsExtraction && !def.IsManufacturing)continue;
            if(!OptionalTransport.Neighbors(b.Tile).Any(before.Contains) ||
                OptionalTransport.Neighbors(b.Tile).Any(after.Contains))continue;
            if(def.IsExtraction)extraction++;
            else manufacturing++;
        }
        return new(disconnected,extraction,manufacturing);
    }
}
