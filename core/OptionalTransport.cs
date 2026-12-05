namespace Tower.Core;

public sealed record TransportPlacementIssue(SettlementTile Tile,PlacementResult Status);
public sealed record TransportFacilityConnection(long FacilityId,bool Connected);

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
    private static IEnumerable<SettlementTile> Neighbors(SettlementTile tile)
    {
        yield return new(tile.X-1,tile.Z);
        yield return new(tile.X+1,tile.Z);
        yield return new(tile.X,tile.Z-1);
        yield return new(tile.X,tile.Z+1);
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
        var connected=new HashSet<SettlementTile>();
        // Reject a malformed plan as a whole rather than accidentally
        // granting connections through an illegal or unowned tile.
        if(issues.Length==0)
        {
            var roadSet=roads.ToHashSet();
            var queue=new Queue<SettlementTile>();
            foreach(var tile in roads)
                if(Neighbors(tile).Any(n=>session.Region.ManagementBuildingAt(n)=="hq") && connected.Add(tile))
                    queue.Enqueue(tile);
            while(queue.Count>0)
                foreach(var n in Neighbors(queue.Dequeue()))
                    if(roadSet.Contains(n) && connected.Add(n))queue.Enqueue(n);
        }
        var facilities=session.Buildings.Where(b=>
        {
            var def=SettlementSession.Definition(b.TypeId);
            return def.IsExtraction || def.IsManufacturing;
        }).OrderBy(b=>b.Id).Select(b=>new TransportFacilityConnection(b.Id,
            Neighbors(b.Tile).Any(connected.Contains))).ToArray();
        return new(Array.AsReadOnly(roads),Array.AsReadOnly(issues),
            Array.AsReadOnly(connected.OrderBy(t=>t.Z).ThenBy(t=>t.X).ToArray()),
            Array.AsReadOnly(facilities));
    }
}


public sealed partial class SettlementSession
{
    private readonly HashSet<SettlementTile> roads=new();
    public IReadOnlyList<SettlementTile> Roads=>Array.AsReadOnly(roads.OrderBy(t=>t.Z).ThenBy(t=>t.X).ToArray());
    public static IReadOnlyList<MaterialAmount> RoadCost {get;}=
        Array.AsReadOnly(new MaterialAmount[]{new("wood",1),new("stone",1)});
    public bool HasRoad(SettlementTile tile)=>roads.Contains(tile);
    // Existing roads are legal members of a topology preview; actual
    // construction checks duplicate occupancy separately.
    internal PlacementResult CheckRoadTerrain(SettlementTile tile)
    {
        var result=Region.CheckPlacement(tile,1,1);
        return result==PlacementResult.Allowed && BuildingAt(tile)!=null?PlacementResult.Occupied:result;
    }
    public BuildResult CheckRoad(SettlementTile tile)
    {
        if(ManagementLocked)return BuildResult.ExpeditionInProgress;
        if(HasRoad(tile) || BuildingAt(tile)!=null)return BuildResult.Occupied;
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
        Inventory=next;
        return gate;
    }
    // No refund in the first provisional implementation; no resource grants
    // or storage interactions. The road can be rebuilt normally.
    public bool TryRemoveRoad(SettlementTile tile)=>!ManagementLocked && roads.Remove(tile);
    public TransportLayoutPreview InspectTransport()=>OptionalTransport.Inspect(this,Roads);
}
