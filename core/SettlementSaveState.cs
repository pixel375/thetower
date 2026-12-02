namespace Tower.Core;

/// <summary>Versioned, local-only settlement snapshot. Active expedition
/// checkpoint state is intentionally not yet supported.</summary>
public sealed record SettlementSaveState(string Rules,string RegionVersion,string InventoryVersion,
    long Experience,long Keys,long Gems,int HeadquartersLevel,HeadquartersCombatTiers CombatTiers,
    TowerTiers StarterUnlocks,int HighestStarterVictory,bool StarterMiningAssigned,int StarterMiningSeconds,
    long NextId,long LastWorkshopServed,ExtractionBuilding[] Buildings,SettlementTile[] ClearedTiles,
    Dictionary<string,long> Quantities);

public sealed partial class SettlementSession
{
    internal SettlementSaveState CaptureSaveState()
    {
        if(ManagementLocked) throw new InvalidOperationException("Active expedition requires a combined checkpoint.");
        var original=new StartingRegion();
        var cleared=new List<SettlementTile>();
        for(int z=0;z<StartingRegion.PlotSize;z++)
            for(int x=0;x<StartingRegion.PlotSize;x++)
            {
                var tile=new SettlementTile(x,z);
                if(original.TerrainAt(tile)==SettlementTerrain.Vegetation && Region.TerrainAt(tile)==SettlementTerrain.Grass)
                    cleared.Add(tile);
            }
        return new(RulesVersion,StartingRegion.Version,Inventory.Version,Experience,Keys,Gems,HeadquartersLevel,
            CombatTiers,StarterUnlocks,HighestStarterVictory,starterMiningAssigned,starterMiningSeconds,
            nextId,lastWorkshopServed,buildings.ToArray(),cleared.ToArray(),
            Inventory.Materials.Values.ToDictionary(s=>s.Id,s=>s.Quantity,StringComparer.Ordinal));
    }

    internal static SettlementSession RestoreSaveState(SettlementSaveState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var s=new SettlementSession();
        if(state.Rules!=RulesVersion || state.RegionVersion!=StartingRegion.Version || state.InventoryVersion!=s.Inventory.Version)
            throw new NotSupportedException("Unsupported settlement content version.");
        if(state.Experience<0 || state.Keys<0 || state.Gems<0 || state.HeadquartersLevel<1 ||
            state.HeadquartersLevel>Math.Min(int.MaxValue,1+state.Experience/10) ||
            state.HighestStarterVictory is <0 or >2 || state.StarterMiningSeconds<0 ||
            state.StarterMiningSeconds>=StarterCommander.MiningExtraWorkInterval || state.NextId<1 ||
            state.LastWorkshopServed<0 || state.LastWorkshopServed>=state.NextId ||
            !state.StarterUnlocks.IsValidUnlock || state.StarterUnlocks.A>1 || state.StarterUnlocks.B>1 || state.StarterUnlocks.C>1 ||
            !state.CombatTiers.IsEligible(state.HeadquartersLevel) ||
            state.Buildings==null || state.ClearedTiles==null || state.Quantities==null ||
            state.Buildings.Length>StartingRegion.PlotSize*StartingRegion.PlotSize)
            throw new FormatException("Invalid settlement progression.");
        foreach(var attribute in Enum.GetValues<HeadquartersAttribute>())
            if(state.CombatTiers.At(attribute)>2) throw new FormatException("Unavailable HQ combat tier.");
        _=HeadquartersCombatSnapshot.Capture(state.HeadquartersLevel,state.CombatTiers);
        foreach(var tile in state.ClearedTiles)
            if(!s.Region.TryClearVegetation(tile)) throw new FormatException("Invalid or duplicate cleared tile.");
        var ids=new HashSet<long>();
        var tiles=new HashSet<SettlementTile>();
        var deposits=new HashSet<string>(StringComparer.Ordinal);
        foreach(var b in state.Buildings)
        {
            if(b==null || b.Id<1 || b.Id>=state.NextId || !ids.Add(b.Id) || !tiles.Add(b.Tile) ||
                s.Region.CheckPlacement(b.Tile,1,1)!=PlacementResult.Allowed ||
                b.PurchasedNodes<0 || b.PurchasedNodes>2 || b.PurchasedNodes>SettlementProgression.MaximumTier(state.HeadquartersLevel) ||
                b.LifetimeOutput<0 || b.ElapsedSeconds<0 || b.DepositId==null)
                throw new FormatException("Invalid saved building.");
            var def=Definition(b.TypeId);
            if(def.IsExtraction)
            {
                var deposit=s.EligibleDeposit(def,b.Tile);
                if(deposit==null || deposit.Value.Id!=b.DepositId || !deposits.Add(b.DepositId) ||
                    b.ElapsedSeconds>=def.IntervalSeconds || b.Mode!=ProductionMode.Continuous || b.OrderUnits!=0)
                    throw new FormatException("Invalid saved extraction.");
            }
            else if(def.IsManufacturing)
            {
                bool validOrder=SettlementManufacturing.ValidOrder(b.Mode,b.OrderUnits) ||
                    (b.Mode==ProductionMode.Quantity && b.OrderUnits==0 && b.ElapsedSeconds==0);
                if(b.DepositId!="" || !validOrder || b.ElapsedSeconds>SettlementManufacturing.RequiredWork+2)
                    throw new FormatException("Invalid saved workshop.");
            }
            else
            {
                if(b.DepositId!="" || b.ElapsedSeconds!=0 || b.LifetimeOutput!=0 ||
                    b.Mode!=ProductionMode.Continuous || b.OrderUnits!=0)
                    throw new FormatException("Invalid saved warehouse.");
                s.Inventory=s.Inventory.AddWarehouseCapacity(def.WarehouseCategory!.Value,SettlementProgression.WarehouseBonus(def,b.PurchasedNodes));
            }
            s.buildings.Add(b);
        }
        if(s.buildings.Count(b=>Definition(b.TypeId).IsExtraction)>StartingExtractionLimit ||
            s.buildings.Where(b=>!Definition(b.TypeId).IsExtraction).GroupBy(b=>b.TypeId)
                .Any(g=>g.Count()>state.HeadquartersLevel))
            throw new FormatException("Saved building limit exceeded.");
        s.Inventory=s.Inventory.RestoreQuantities(state.Quantities);
        if(!PreservesStartingAccess(s.Inventory,s.buildings.Select(b=>b.TypeId)))
            throw new FormatException("Saved settlement cannot restore starting access.");
        s.Experience=state.Experience;s.Keys=state.Keys;s.Gems=state.Gems;
        s.HeadquartersLevel=state.HeadquartersLevel;s.CombatTiers=state.CombatTiers;
        s.StarterUnlocks=state.StarterUnlocks;s.HighestStarterVictory=state.HighestStarterVictory;
        s.starterMiningAssigned=state.StarterMiningAssigned;s.starterMiningSeconds=state.StarterMiningSeconds;
        s.nextId=state.NextId;s.lastWorkshopServed=state.LastWorkshopServed;
        return s;
    }
}
