namespace Tower.Core;

/// <summary>Owned, paid north/south river crossings. A whole span is one
/// atomic structure, but all its cells participate in the road network.</summary>
public sealed partial class SettlementSession
{
    private readonly HashSet<SettlementTile> bridges=new();
    public static IReadOnlyList<MaterialAmount> BridgeCost {get;}=
        Array.AsReadOnly(new MaterialAmount[]{new("wood",4),new("stone",2)});
    public IReadOnlyList<SettlementTile> Bridges=>Array.AsReadOnly(bridges.OrderBy(t=>t.X).ToArray());

    public static bool BridgeDeckRow(int z)=>z>=StartingRegion.FrontierRiverStartZ &&
        z<StartingRegion.FrontierRiverEndZ;
    public static IEnumerable<SettlementTile> BridgeFootprint(SettlementTile anchor)
    {
        for(int z=StartingRegion.FrontierRiverStartZ-1;z<=StartingRegion.FrontierRiverEndZ;z++)
            yield return new(anchor.X,z);
    }
    public SettlementTile? BridgeAt(SettlementTile tile)
    {
        var anchor=new SettlementTile(tile.X,StartingRegion.FrontierRiverStartZ);
        return tile.Z>=StartingRegion.FrontierRiverStartZ-1 && tile.Z<=StartingRegion.FrontierRiverEndZ &&
            bridges.Contains(anchor)?anchor:null;
    }
    public bool HasBridge(SettlementTile tile)=>BridgeAt(tile).HasValue;
    public bool HasOrdinaryRoad(SettlementTile tile)=>roads.Contains(tile);
    private IEnumerable<SettlementTile> InstalledTransport()=>roads.Concat(bridges.SelectMany(BridgeFootprint));

    private BuildResult CheckBridgeFootprint(SettlementTile anchor)
    {
        if(!Region.HasRiverFrontier || anchor.Z!=StartingRegion.FrontierRiverStartZ)
            return BuildResult.InvalidTerrain;
        foreach(var tile in BridgeFootprint(anchor))
        {
            if(!Region.OwnsTile(tile))return BuildResult.InvalidTerrain;
            if(HasRoad(tile) || HydroOccupies(tile) || BuildingAt(tile)!=null || HasRegionalCenter(tile))
                return BuildResult.Occupied;
            if(BridgeDeckRow(tile.Z))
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
        if(!BridgeDeckRow(tile.Z))return BuildResult.InvalidTerrain;
        var gate=CheckBridgeFootprint(new(tile.X,StartingRegion.FrontierRiverStartZ));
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
        bridges.Add(new(tile.X,StartingRegion.FrontierRiverStartZ));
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
