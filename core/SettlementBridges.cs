namespace Tower.Core;

/// <summary>Owned, paid north/south river crossings. A whole span is one
/// atomic structure, but all its cells participate in the road network.</summary>
public sealed partial class SettlementSession
{
    private readonly HashSet<SettlementTile> bridges=new();
    public static IReadOnlyList<MaterialAmount> BridgeCost {get;}=
        Array.AsReadOnly(new MaterialAmount[]{new("wood",4),new("stone",2)});
    public IReadOnlyList<SettlementTile> Bridges=>Array.AsReadOnly(bridges.OrderBy(t=>t.X).ToArray());

    public const int BridgeDeckWidth=StartingRegion.FrontierRiverEndZ-StartingRegion.FrontierRiverStartZ;
    // Legacy straight-channel helper retained for historical callers.
    public static bool BridgeDeckRow(int z)=>IsBridgeDeckRow(new(0,StartingRegion.FrontierRiverStartZ),z);
    public static bool IsBridgeDeckRow(SettlementTile anchor,int z)=>z>=anchor.Z && (long)z<(long)anchor.Z+BridgeDeckWidth;

    public static IEnumerable<SettlementTile> BridgeFootprint(SettlementTile anchor)
    {
        if(anchor.Z==int.MinValue || anchor.Z>int.MaxValue-BridgeDeckWidth)yield break;
        for(int offset=-1;offset<=BridgeDeckWidth;offset++)
            yield return new(anchor.X,anchor.Z+offset);
    }

    // Resolve clicks and previews against the channel, including unsuitable
    // bend stations so the normal placement gate can show them as invalid.
    public bool TryGetBridgeCandidate(SettlementTile tile,out SettlementTile anchor)
    {
        anchor=default;
        if(!Region.TryGetRiverCrossSection(tile.X,out int north,out int south) ||
            south-north!=BridgeDeckWidth || tile.Z<north || tile.Z>=south)return false;
        anchor=new(tile.X,north);
        return true;
    }

    public SettlementTile? BridgeAt(SettlementTile tile)
    {
        if(!Region.TryGetRiverCrossSection(tile.X,out int north,out int south) ||
            tile.Z<north-1 || tile.Z>south)return null;
        var anchor=new SettlementTile(tile.X,north);
        return bridges.Contains(anchor)?anchor:null;
    }
    public bool HasBridge(SettlementTile tile)=>BridgeAt(tile).HasValue;
    public bool HasOrdinaryRoad(SettlementTile tile)=>roads.Contains(tile);
    private IEnumerable<SettlementTile> InstalledTransport()=>roads.Concat(bridges.SelectMany(BridgeFootprint));

    private BuildResult CheckBridgeFootprint(SettlementTile anchor)
    {
        if(!TryGetBridgeCandidate(anchor,out var actual) || actual!=anchor ||
            !Region.IsStraightRiverStation(anchor.X))
            return BuildResult.InvalidTerrain;
        foreach(var tile in BridgeFootprint(anchor))
        {
            if(!Region.OwnsTile(tile))return BuildResult.InvalidTerrain;
            if(HasRoad(tile) || HydroOccupies(tile) || BuildingAt(tile)!=null || HasRegionalCenter(tile))
                return BuildResult.Occupied;
            if(IsBridgeDeckRow(anchor,tile.Z))
            {
                if(Region.TerrainAt(tile)!=SettlementTerrain.Water)return BuildResult.InvalidTerrain;
            }
            else if(Region.CheckPlacement(tile,1,1)!=PlacementResult.Allowed)
                return BuildResult.InvalidTerrain;
        }
        return BuildResult.Allowed;
    }
    public BuildResult CheckBridge(SettlementTile tile)
    {
        if(ManagementLocked)return BuildResult.ExpeditionInProgress;
        if(!TryGetBridgeCandidate(tile,out var anchor))return BuildResult.InvalidTerrain;
        var gate=CheckBridgeFootprint(anchor);
        if(gate!=BuildResult.Allowed)return gate;
        var next=Inventory.TryBatch(BridgeCost,[]);
        if(next==null)return BuildResult.InsufficientMaterials;
        return PreservesStartingAccess(next,buildings.Select(b=>b.TypeId))?
            BuildResult.Allowed:BuildResult.StartingAccess;
    }
    public BuildResult TryBuildBridge(SettlementTile tile)
    {
        var gate=CheckBridge(tile);
        if(gate!=BuildResult.Allowed)return gate;
        if(!TryGetBridgeCandidate(tile,out var anchor))return BuildResult.InvalidTerrain;
        bridges.Add(anchor);
        Inventory=Inventory.TryBatch(BridgeCost,[])!;
        connectedRoadCache=null;
        return gate;
    }

    // Like an ordinary road, removal is non-refundable. No part of the
    // crossing can survive an individual-tile removal.
    private bool TryRemoveBridgeAt(SettlementTile tile)
    {
        if(BridgeAt(tile) is not SettlementTile anchor || !bridges.Remove(anchor))return false;
        connectedRoadCache=null;
        return true;
    }
}
