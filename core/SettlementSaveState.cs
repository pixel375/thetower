namespace Tower.Core;

/// <summary>Versioned local settlement snapshot with optional owned expedition.</summary>
public sealed record SettlementSaveState(string Rules,string RegionVersion,string InventoryVersion,
    long Experience,long Keys,long Gems,int HeadquartersLevel,HeadquartersCombatTiers CombatTiers,
    TowerTiers StarterUnlocks,int HighestStarterVictory,bool StarterMiningAssigned,int StarterMiningSeconds,
    long NextId,long LastWorkshopServed,ExtractionBuilding[] Buildings,SettlementTile[] ClearedTiles,
    Dictionary<string,long> Quantities,OwnedExpeditionCheckpoint? Expedition)
{
    public Dictionary<int,int> HigherExpeditionVictories {get;init;}=new();
    public bool StagedIndustrialUnlocks {get;init;}
    public bool BallistaUnlocked { get; init; }
    public bool SlowingUnlocked { get; init; }
    public bool AntiAirUnlocked { get; init; }
    public Dictionary<long,int> ManufacturingCredits { get; init; } = new();
    public PowerCarryCheckpoint PowerCarry { get; init; } = PowerCarryState.Empty();
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public SettlementTile[]? HydroPlants {get;init;}
    public long PoweredCursor {get;init;}
    public TerritoryCheckpoint? Territory {get;init;}
    public long? EventElapsedSeconds {get;init;}
    public SettlementTile[] Roads {get;init;}=Array.Empty<SettlementTile>();
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public SettlementTile[]? BridgeAnchors {get;init;}
    public RegionalCenterProposal[] RegionalCenters {get;init;}=Array.Empty<RegionalCenterProposal>();
}

public sealed partial class SettlementSession
{
    internal SettlementSaveState CaptureSaveState()
    {
        // Bank completed receipts before capturing both sides in one generation.
        SyncExpeditionRewards();
        var original=new StartingRegion(Territories.SpecializedResources,Territories.ExpandedWorld,Territories.Seed,
            Region.HasRiverFrontier,Region.LayoutVersion==StartingRegion.RiverBendLayoutVersion);
        var cleared=new List<SettlementTile>();
        for(int z=Region.MinimumTile;z<Region.MaximumTileExclusive;z++)
            for(int x=Region.MinimumTile;x<Region.MaximumTileExclusive;x++)
            {
                var tile=new SettlementTile(x,z);
                if(Region.OwnsTile(tile) && original.TerrainAt(tile)==SettlementTerrain.Vegetation && Region.TerrainAt(tile)==SettlementTerrain.Grass)
                    cleared.Add(tile);
            }
        return new(RulesVersion,Region.LayoutVersion,Inventory.Version,Experience,Keys,Gems,HeadquartersLevel,
            CombatTiers,StarterUnlocks,HighestStarterVictory,starterMiningAssigned,starterMiningSeconds,
            nextId,lastWorkshopServed,buildings.ToArray(),cleared.ToArray(),
            Inventory.Materials.Values.ToDictionary(s=>s.Id,s=>s.Quantity,StringComparer.Ordinal),
            OwnedExpedition==null?null:new OwnedExpeditionCheckpoint(OwnedExpeditionTier,settledWaveCount,settledVictory,OwnedExpedition.CaptureCheckpoint()){Level=OwnedExpeditionLevel}) {HigherExpeditionVictories=higherExpeditionVictories.OrderBy(x=>x.Key).ToDictionary(x=>x.Key,x=>x.Value),StagedIndustrialUnlocks=StagedIndustrialUnlocks,BallistaUnlocked=BallistaUnlocked,SlowingUnlocked=SlowingUnlocked,AntiAirUnlocked=AntiAirUnlocked,
                ManufacturingCredits=manufacturingCredits.OrderBy(x=>x.Key).ToDictionary(x=>x.Key,x=>x.Value),
                PowerCarry=PowerCarry,PoweredCursor=poweredCursor,Territory=Territories.Capture(),EventElapsedSeconds=EventElapsedSeconds,Roads=Roads.ToArray(),BridgeAnchors=bridges.Count==0?null:Bridges.ToArray(),HydroPlants=hydroPlants.Count==0?null:this.HydroPlants.ToArray(),RegionalCenters=RegionalCenters.ToArray()};
    }

    internal static SettlementSession RestoreSaveState(SettlementSaveState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        bool riverBends=state.RegionVersion==StartingRegion.RiverBendLayoutVersion;
        bool rivers=riverBends || state.RegionVersion==StartingRegion.RiverLayoutVersion;
        if(rivers && state.Territory?.Version!=TerritoryLedger.ExpandedWorldVersion)
            throw new FormatException("River layout requires expanded territory.");
        var s=new SettlementSession(state.StagedIndustrialUnlocks,
            biomeRichness:state.Territory?.Version==TerritoryLedger.BiomeRichnessVersion,
            specializedResources:state.Territory?.Version==TerritoryLedger.SpecializedBiomeVersion,
            expandedWorld:state.Territory?.Version==TerritoryLedger.ExpandedWorldVersion,
            worldSeed:state.Territory?.Seed??1000,riverFrontier:rivers,riverBends:riverBends);
        if(state.Rules!=RulesVersion || state.RegionVersion!=s.Region.LayoutVersion || state.InventoryVersion!=s.Inventory.Version)
            throw new NotSupportedException("Unsupported settlement content version.");
        if(state.Experience<0 || state.Keys<0 || state.Gems<0 || state.HeadquartersLevel<1 ||
            state.HeadquartersLevel>Math.Min(int.MaxValue,1+state.Experience/10) ||
            state.HighestStarterVictory is <0 or >ExpeditionCatalog.TiersPerLevel || state.HigherExpeditionVictories==null || state.StarterMiningSeconds<0 ||
            state.StarterMiningSeconds>=StarterCommander.MiningExtraWorkInterval || state.NextId<1 ||
            state.LastWorkshopServed<0 || state.LastWorkshopServed>=state.NextId ||
            !state.StarterUnlocks.IsValidUnlock || state.StarterUnlocks.A>1 || state.StarterUnlocks.B>1 || state.StarterUnlocks.C>1 ||
            !state.CombatTiers.IsEligible(state.HeadquartersLevel) ||
            state.Buildings==null || state.ClearedTiles==null || state.Quantities==null ||
            state.Buildings.Length>s.Region.MaximumPlotCount*StartingRegion.PlotSize*StartingRegion.PlotSize)
            throw new FormatException("Invalid settlement progression.");
        bool ValidProgress(int level,int tier)=>tier>0 && Enumerable.Range(1,tier).All(t=>
            ExpeditionCatalog.Find(new(level,t)) is {ContentReady:true} entry && state.HeadquartersLevel>=entry.RequiredHeadquartersLevel);
        if((state.HighestStarterVictory>0 && !ValidProgress(1,state.HighestStarterVictory)) ||
            state.HigherExpeditionVictories.Count>ExpeditionCatalog.Entries.Count/ExpeditionCatalog.TiersPerLevel-1 ||
            state.HigherExpeditionVictories.Any(p=>p.Key<=1 || p.Value is <1 or >ExpeditionCatalog.TiersPerLevel || !ValidProgress(p.Key,p.Value)))
            throw new FormatException("Invalid level-tier victory ledger.");
        foreach(var attribute in Enum.GetValues<HeadquartersAttribute>())
            if(state.CombatTiers.At(attribute)>2) throw new FormatException("Unavailable HQ combat tier.");
        _=HeadquartersCombatSnapshot.Capture(state.HeadquartersLevel,state.CombatTiers);
        if(state.EventElapsedSeconds is not long eventElapsed || eventElapsed<0)
            throw new FormatException("Invalid settlement event clock.");
        s.EventElapsedSeconds=eventElapsed;
        if(state.Territory==null)throw new FormatException("Missing territory checkpoint.");
        s.Territories=TerritoryLedger.Restore(state.Territory,(int)Math.Min(int.MaxValue,1+state.Experience/10),state.HighestStarterVictory);
        s.Region.SetTerritories(s.Territories);
        if(state.Buildings.Length>s.Territories.OwnedPlots.Count*StartingRegion.PlotSize*StartingRegion.PlotSize)
            throw new FormatException("Saved building count exceeds owned land.");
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
                b.LifetimeOutput<0 || b.ElapsedSeconds<0 || b.DepositId==null || b.RecipeId==null ||
                b.RichnessCarry is <0 or >99 || b.TransportCarry is <0 or >99 || b.ExtractionBonusSubCarry is <0 or >99 ||
                b.ManufacturingTransportCarry is <0 or >90 || b.ManufacturingTransportCarry%10!=0)
                throw new FormatException("Invalid saved building.");
            var def=Definition(b.TypeId);
            if(state.HeadquartersLevel<s.MinimumBuildingHeadquartersLevel(b.TypeId))
                throw new FormatException("Saved facility is not unlocked.");
            if(!IndustrialResearch.ValidFuelOwnership(b,state.HeadquartersLevel))throw new FormatException("Invalid saved fuel research.");
            if(!IndustrialResearch.ValidMaterialOwnership(b,state.HeadquartersLevel))throw new FormatException("Invalid saved material research.");
            if(!IndustrialResearch.ValidPowerOwnership(b,state.HeadquartersLevel))throw new FormatException("Invalid saved efficiency research.");
            if(!def.IsManufacturing && b.RecipeId!="")throw new FormatException("Non-manufacturing recipe selection.");
            if(!def.IsExtraction && (b.RichnessCarry!=0 || b.TransportCarry!=0 || b.ExtractionBonusSubCarry!=0))throw new FormatException("Non-extractor production carry.");
            if(!def.IsManufacturing && b.ManufacturingTransportCarry!=0)
                throw new FormatException("Non-manufacturer work carry.");
            if(def.IsExtraction)
            {
                var deposit=s.EligibleDeposit(def,b.Tile);
                if(deposit==null || deposit.Value.Id!=b.DepositId || !deposits.Add(b.DepositId) ||
                    b.ElapsedSeconds>=def.IntervalSeconds || b.Mode!=ProductionMode.Continuous || b.OrderUnits!=0 ||
                    (s.DepositRichnessPercent(b.DepositId)==100 && b.RichnessCarry!=0))
                    throw new FormatException("Invalid saved extraction.");
            }
            else if(def.IsManufacturing)
            {
                var recipe=SettlementManufacturing.FindRecipe(b.TypeId,b.RecipeId);
                if(recipe==null || state.HeadquartersLevel<s.MinimumRecipeHeadquartersLevel(recipe) ||
                    (b.RecipeId!="" && recipe.Id==SettlementManufacturing.RecipeFor(b.TypeId).Id))
                    throw new FormatException("Invalid manufacturing recipe selection.");
                bool validOrder=SettlementManufacturing.ValidOrder(b.Mode,b.OrderUnits) ||
                    (b.Mode==ProductionMode.Quantity && b.OrderUnits==0 && b.ElapsedSeconds==0);
                if(b.DepositId!="" || !validOrder || b.ElapsedSeconds>recipe.Work+(recipe.RequiredPower==0?3:2) ||
                    (b.ManufacturingTransportCarry!=0 && (recipe.RequiredPower!=0 || b.Mode==ProductionMode.Paused ||
                    (b.Mode==ProductionMode.Quantity && b.OrderUnits==0))))
                    throw new FormatException("Invalid saved workshop.");
            }
            else
            {
                if(b.DepositId!="" || b.ElapsedSeconds!=0 || b.LifetimeOutput!=0 ||
                    b.Mode!=ProductionMode.Continuous || b.OrderUnits!=0)
                    throw new FormatException("Invalid saved warehouse.");
                if(def.WarehouseCategory is MaterialCategory category)
                    s.Inventory=s.Inventory.AddWarehouseCapacity(category,SettlementProgression.WarehouseBonus(def,b.PurchasedNodes));
                else if(!def.IsGenerator)throw new FormatException("Unknown passive building.");
            }
            s.buildings.Add(b);
        }
        if(s.buildings.Count(b=>Definition(b.TypeId).IsExtraction)>s.ExtractionLimit ||
            s.buildings.Where(b=>!Definition(b.TypeId).IsExtraction).GroupBy(b=>b.TypeId)
                .Any(g=>g.Count()>state.HeadquartersLevel))
            throw new FormatException("Saved building limit exceeded.");
        if(state.Roads==null || state.Roads.Length>s.Territories.OwnedPlots.Count*StartingRegion.PlotSize*StartingRegion.PlotSize)
            throw new FormatException("Invalid road count.");
        foreach(var tile in state.Roads)
            if(s.CheckRoadTerrain(tile)!=PlacementResult.Allowed || !s.roads.Add(tile))
                throw new FormatException("Invalid or duplicate saved road.");
        if(state.RegionalCenters==null || state.RegionalCenters.Length>state.HeadquartersLevel ||
            state.RegionalCenters.Length>s.Territories.OwnedPlots.Count*StartingRegion.PlotSize*StartingRegion.PlotSize ||
            (state.RegionalCenters.Length>0 && state.HeadquartersLevel<RegionalCommandPreview.MinimumHeadquartersLevel))
            throw new FormatException("Invalid regional center count or HQ gate.");
        foreach(var center in state.RegionalCenters)
        {
            if(center==null || !Enum.IsDefined(center.Specialization) ||
                s.CheckPlacement(center.Tile,1,1,false)!=PlacementResult.Allowed ||
                !s.regionalCenters.TryAdd(center.Tile,center))
                throw new FormatException("Invalid saved regional center.");
        }
        if(state.BridgeAnchors is { } spans)
        {
            if(spans.Length>s.Region.MaximumTileExclusive-s.Region.MinimumTile)
                throw new FormatException("Invalid saved bridge count.");
            foreach(var anchor in spans)
                if(s.CheckBridgeFootprint(anchor)!=BuildResult.Allowed || !s.bridges.Add(anchor))
                    throw new FormatException("Invalid or duplicate saved bridge.");
        }
        s.Inventory=s.Inventory.RestoreQuantities(state.Quantities);
        if(!PreservesStartingAccess(s.Inventory,s.buildings.Select(b=>b.TypeId)))
            throw new FormatException("Saved settlement cannot restore starting access.");
        s.Experience=state.Experience;s.Keys=state.Keys;s.Gems=state.Gems;

        s.HeadquartersLevel=state.HeadquartersLevel;s.CombatTiers=state.CombatTiers;
        s.StarterUnlocks=state.StarterUnlocks;s.HighestStarterVictory=state.HighestStarterVictory;
        foreach(var pair in state.HigherExpeditionVictories)s.higherExpeditionVictories.Add(pair.Key,pair.Value);
        s.BallistaUnlocked=state.BallistaUnlocked;s.SlowingUnlocked=state.SlowingUnlocked;s.AntiAirUnlocked=state.AntiAirUnlocked;
        s.starterMiningAssigned=state.StarterMiningAssigned;s.starterMiningSeconds=state.StarterMiningSeconds;
        s.nextId=state.NextId;s.lastWorkshopServed=state.LastWorkshopServed;
        if(state.ManufacturingCredits==null || state.ManufacturingCredits.Count>s.buildings.Count)
            throw new FormatException("Invalid manufacturing credit ledger.");
        foreach(var pair in state.ManufacturingCredits)
        {
            var b=s.buildings.FirstOrDefault(x=>x.Id==pair.Key);
            if(b==null || !Definition(b.TypeId).IsManufacturing || b.Mode==ProductionMode.Paused ||
                (b.Mode==ProductionMode.Quantity && b.OrderUnits==0) || pair.Value==0 ||
                pair.Value < -ManufacturingBatchPlanner.CreditLimit || pair.Value > ManufacturingBatchPlanner.CreditLimit)
                throw new FormatException("Invalid manufacturing credit.");
            s.manufacturingCredits.Add(pair.Key,pair.Value);
        }
        if(state.PowerCarry==null || state.PowerCarry.Work==null || state.PowerCarry.Fuel==null ||
            state.PoweredCursor<0 || state.PoweredCursor>=state.NextId ||
            state.PowerCarry.Work.Length>ids.Count || state.PowerCarry.Fuel.Length>ids.Count)
            throw new FormatException("Invalid power checkpoint.");
        var workIds=new HashSet<long>();var fuelIds=new HashSet<long>();
        foreach(var entry in state.PowerCarry.Work)
        {
            var b=entry==null?null:s.buildings.FirstOrDefault(x=>x.Id==entry.FacilityId);
            if(entry==null || b==null || !Definition(b.TypeId).IsManufacturing ||
                !workIds.Add(entry.FacilityId) || entry.Remainder<=0 || entry.Remainder>=SettlementPower.FullEfficiency ||
                b.Mode==ProductionMode.Paused || (b.Mode==ProductionMode.Quantity && b.OrderUnits==0) ||
                entry.Mode!=b.Mode || entry.OrderUnits!=b.OrderUnits)
                throw new FormatException("Invalid powered work checkpoint.");
            var recipe=SettlementManufacturing.ActiveRecipe(b);
            if(recipe.RequiredPower<=0 || recipe.Id!=entry.RecipeId || b.ElapsedSeconds>=recipe.Work)
                throw new FormatException("Invalid powered recipe checkpoint.");
        }
        foreach(var entry in state.PowerCarry.Fuel)
        {
            var b=entry==null?null:s.buildings.FirstOrDefault(x=>x.Id==entry.FacilityId);
            if(entry==null || b==null || !Definition(b.TypeId).IsGenerator || !fuelIds.Add(entry.FacilityId) ||
                GeneratorFuel(b.TypeId)==null || entry.FuelId!=GeneratorFuel(b.TypeId) ||
                entry.OutputPerFuelUnit!=GeneratorFuelYield(b) ||
                entry.Credit<=0 || entry.Credit>=GeneratorFuelYield(b))
                throw new FormatException("Invalid generator checkpoint.");
        }
        s.powerCarry=new(state.PowerCarry.Work.OrderBy(x=>x.FacilityId).ToArray(),
            state.PowerCarry.Fuel.OrderBy(x=>x.FacilityId).ToArray());
        s.poweredCursor=state.PoweredCursor;
        if(state.Expedition is { } owned)
        {
            var identity=new ExpeditionIdentity(owned.Level,owned.Tier);
            if(state.StarterMiningAssigned || owned.Run==null ||
                s.CheckExpeditionAccess(identity)!=ExpeditionAccess.Allowed)
                throw new FormatException("Invalid owned expedition.");
            var restored=ExpeditionRun.RestoreCheckpoint(ExpeditionCatalog.RestorePlan(identity,owned.Run.ContentVersion),
                s.CaptureCombatHeadquarters(),s.StarterUnlocks,owned.Run,s.OwnedTowerLoadout());
            bool victory=restored.Phase==ExpeditionPhase.Completed;
            var total=restored.BankedRewards+restored.CompletionRewards;
            if(owned.SettledWaveCount!=restored.WaveReceipts.Count || owned.SettledVictory!=victory ||
                (victory && s.HighestExpeditionVictory(owned.Level)<owned.Tier) ||
                state.Experience<total.Xp || state.Keys<total.Keys || state.Gems<total.Gems ||
                s.Inventory.Get("gold").Quantity<total.Resources)
                throw new FormatException("Inconsistent owned reward settlement.");
            s.OwnedExpedition=restored;s.OwnedExpeditionLevel=owned.Level;s.OwnedExpeditionTier=owned.Tier;
            s.settledWaveCount=owned.SettledWaveCount;s.settledVictory=owned.SettledVictory;
        }
        s.RestoreHydroPlants(state.HydroPlants);
        return s;
    }
}
