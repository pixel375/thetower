namespace Tower.Core;
public sealed partial class SettlementSession
{
    partial void QueryHydroBridgeOccupancy(SettlementTile tile,ref bool occupied)
        => occupied=HasBridge(tile);
}
