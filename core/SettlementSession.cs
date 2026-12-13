namespace Tower.Core;

public sealed record ExtractionDefinition(string Id, string ResourceId, int IntervalSeconds, IReadOnlyList<MaterialAmount> Costs, MaterialCategory? WarehouseCategory = null, long CapacityBonus = 0)
{
    public bool IsManufacturing => SettlementManufacturing.FindRecipe(Id)!=null;
    public bool IsGenerator => Id is BasicGeneratorId or OilGeneratorId or SolarGeneratorId;
    public const string OilGeneratorId="oil-power-plant", SolarGeneratorId="solar-panel-station";
    public const string BasicGeneratorId="basic-generator";
    public bool IsExtraction => WarehouseCategory is null && !IsManufacturing && !IsGenerator;
}
public sealed record ExtractionBuilding(long Id, string TypeId, SettlementTile Tile, string DepositId, int ElapsedSeconds, long LifetimeOutput = 0, int PurchasedNodes = 0, ProductionMode Mode = ProductionMode.Continuous, long OrderUnits = 0)
{
    public string RecipeId { get; init; } = "";
    public int PowerEfficiencyNodes { get; init; }
    public int MaterialEfficiencyNodes { get; init; }
    public int FuelEfficiencyNodes { get; init; }
    public long MaterialEpochBatches { get; init; }
    // Hundredths of one material earned by an admitted extraction cycle.
    public int RichnessCarry {get;init;}
    // Hundredths of base extraction output earned from optional roads.
    public int TransportCarry {get;init;}
    // Remainder below one hundredth of material from external extraction bonuses.
    public int ExtractionBonusSubCarry {get;init;}
    // Fractional unpaid work for an ordinary manufacturing order.
    public int ManufacturingTransportCarry {get;init;}
}
public enum BuildResult { Allowed, NoSelection, InvalidTerrain, Occupied, NoEligibleDeposit, DepositLimit, PlayerLimit, InsufficientMaterials, HeadquartersLimit, StartingAccess, ExpeditionInProgress, HeadquartersUnlock }

/// <summary>Single-threaded, in-memory settlement prototype. Values are provisional, not durable save schema.
/// All ordinary construction and extraction mutate the same inventory and occupancy state.</summary>
public sealed partial class SettlementSession
{
    public const string RulesVersion = "settlement-industry-v31";
    // Historical prototype civilizations retain the original catalog.
    // The game entry switch and lock presentation follow in a later pass.
    public SettlementSession(bool stagedIndustrialUnlocks=false,bool biomeRichness=false,bool specializedResources=false,bool expandedWorld=false,ulong worldSeed=1000,bool riverFrontier=false,bool riverBends=false)
    {
        StagedIndustrialUnlocks=stagedIndustrialUnlocks;
        Territories=TerritoryLedger.Create(worldSeed,biomeRichness,specializedResources,expandedWorld);
        Region=new StartingRegion(Territories.SpecializedResources,Territories.ExpandedWorld,Territories.Seed,riverFrontier,riverBends);
        Region.SetTerritories(Territories);
    }
    public bool StagedIndustrialUnlocks {get;}
    public int MinimumBuildingHeadquartersLevel(string typeId)
    {
        var def=Definition(typeId);
        return StagedIndustrialUnlocks?IndustrialUnlockSchedule.BuildingLevel(typeId):
            def.IsManufacturing?SettlementManufacturing.RecipeFor(typeId).MinimumHeadquartersLevel:1;
    }
    public int MinimumRecipeHeadquartersLevel(ManufacturingRecipe recipe)=>
        StagedIndustrialUnlocks?IndustrialUnlockSchedule.RecipeLevel(recipe.Id):recipe.MinimumHeadquartersLevel;
    public IReadOnlyList<ManufacturingRecipe> EligibleManufacturingRecipes(string typeId)=>
        Array.AsReadOnly(SettlementManufacturing.Recipes.Where(r=>r.BuildingId==typeId &&
            MinimumRecipeHeadquartersLevel(r)<=HeadquartersLevel).ToArray());
    public long EventElapsedSeconds {get;private set;}
    public SettlementEventWindow EventWindow=>SettlementEvents.Inspect(EventElapsedSeconds);
    private PowerCarryCheckpoint powerCarry=PowerCarryState.Empty();
    public PowerCarryCheckpoint PowerCarry=>new(powerCarry.Work.ToArray(),powerCarry.Fuel.ToArray());
    public const int StartingExtractionLimit = 6;
    // Initial six protected resource deposits plus one per acquired preview plot.
    public int ExtractionLimit=>StartingExtractionLimit+Territories.OwnedPlots.Count-1;
    public const int StartingDepositLimit = 1;
    public StartingRegion Region { get; }
    public TerritoryLedger Territories { get; private set; }

    // Until trusted online discovery exists, local purchases always require the
    // offline warning acknowledgement. No restricted rewards or XP are issued.
    public TerritoryPurchaseStatus TryPurchaseTerritory(SettlementTile plot,bool offlineWarningAcknowledged=false)
    {
        var purchase=Territories.Purchase(plot,PlayerLevel,HighestStarterVictory,Gems,
            online:false,offlineWarningAcknowledged:offlineWarningAcknowledged,managementLocked:ManagementLocked);
        if(purchase.Status!=TerritoryPurchaseStatus.Allowed)return purchase.Status;
        Territories=purchase.Ledger;Region.SetTerritories(Territories);Gems=purchase.GemsRemaining;
        return purchase.Status;
    }
    public SettlementInventory Inventory { get; private set; } = SettlementInventory.CreateNew();
    private readonly List<ExtractionBuilding> buildings = new();
    private long nextId = 1;
    private long lastWorkshopServed;
    private readonly Dictionary<long,int> manufacturingCredits=new();
    public IReadOnlyDictionary<long,int> ManufacturingFairnessCredits=>new System.Collections.ObjectModel.ReadOnlyDictionary<long,int>(manufacturingCredits);
    public const int StartingWarehouseLimit = 1;
    public const int StartingWorkshopLimit = 1;
    public IReadOnlyList<ExtractionBuilding> Buildings => buildings.AsReadOnly();
    public long Experience { get; private set; }
    public long Keys { get; private set; }
    public long Gems { get; private set; }
    // Temporary development curve: ten earned XP per level, no passive XP.
    public int PlayerLevel => (int)Math.Min(int.MaxValue,1+Experience/10);
    public TowerTiers StarterUnlocks { get; private set; }
    public bool BallistaUnlocked { get; private set; }
    public bool SlowingUnlocked { get; private set; }
    public bool AntiAirUnlocked { get; private set; }
    internal string[] OwnedTowerLoadout()
    {
        var ids=new List<string>{BattleTowerCatalog.Starter.Id};
        if(BallistaUnlocked) ids.Add(BattleTowerCatalog.Ballista.Id);
        if(SlowingUnlocked) ids.Add(BattleTowerCatalog.Slowing.Id);
        if(AntiAirUnlocked) ids.Add(BattleTowerCatalog.AntiAir.Id);
        return ids.ToArray();
    }
    public int HighestStarterVictory { get; private set; }
    private readonly Dictionary<int,int> higherExpeditionVictories=new();
    public int HighestExpeditionVictory(int level)=>level==1?HighestStarterVictory:higherExpeditionVictories.GetValueOrDefault(level);
    public IReadOnlyDictionary<int,int> ExpeditionVictories
    {
        get
        {
            var progress=new Dictionary<int,int>(higherExpeditionVictories);
            if(HighestStarterVictory>0)progress.Add(1,HighestStarterVictory);
            return new System.Collections.ObjectModel.ReadOnlyDictionary<int,int>(progress);
        }
    }
    public bool StarterVictory => HighestStarterVictory>=1;
    public int OwnedExpeditionLevel { get; private set; }
    public int OwnedExpeditionTier { get; private set; }
    public ExpeditionRun? OwnedExpedition { get; private set; }
    private int settledWaveCount;
    private bool settledVictory;
    public bool ManagementLocked => OwnedExpedition!=null;
    private bool starterMiningAssigned;
    private int starterMiningSeconds;
    public StarterCommanderRole CommanderRole=>ManagementLocked?StarterCommanderRole.Expedition:
        starterMiningAssigned?StarterCommanderRole.Mining:StarterCommanderRole.Available;
    public bool TryAssignStarterMining(bool assigned)
    {
        if(ManagementLocked) return false;
        starterMiningAssigned=assigned;
        return true;
    }

    public ExpeditionAccess CheckExpeditionAccess(int tier)=>
        StarterExpeditions.Check(tier,HeadquartersLevel,HighestStarterVictory,ManagementLocked,starterMiningAssigned);

    public ExpeditionRun? BeginStarterExpedition(int tier=1)
    {
        if(CheckExpeditionAccess(tier)!=ExpeditionAccess.Allowed) return null;
        return BeginOwnedExpedition(new(1,tier),StarterExpeditions.Plan(tier));
    }

    // Core-only candidate entry until native selection and results are updated.
    public ExpeditionAccess CheckExpeditionAccess(ExpeditionIdentity identity)=>
        ExpeditionCatalog.Check(identity,HeadquartersLevel,ExpeditionVictories,ManagementLocked,starterMiningAssigned);

    public ExpeditionRun? BeginExpedition(ExpeditionIdentity identity)
    {
        if(CheckExpeditionAccess(identity)!=ExpeditionAccess.Allowed)return null;
        return BeginOwnedExpedition(identity,ExpeditionCatalog.Find(identity)!.Plan!);
    }

    private ExpeditionRun BeginOwnedExpedition(ExpeditionIdentity identity,ExpeditionPlan plan)
    {
        var run=new ExpeditionRun(plan,selectedLoadout:OwnedTowerLoadout(),
            permanentTierSnapshot:new Dictionary<string,TowerTiers>{[BattleTowerCatalog.Starter.Id]=StarterUnlocks},
            headquarters:CaptureCombatHeadquarters(),previewRewards:true,starterCommander:true);
        settledWaveCount=0;
        settledVictory=false;
        OwnedExpeditionLevel=identity.Level;
        OwnedExpeditionTier=identity.Tier;
        OwnedExpedition=run;
        return run;
    }

    // Only the currently owned simulation can be consumed. There is no public
    // reward amount/receipt input. All completed waves bank before return.
    public bool SyncExpeditionRewards()
    {
        var run=OwnedExpedition;
        if(run==null) return false;
        var sum=default(PreviewRewards);
        for(int i=settledWaveCount;i<run.WaveReceipts.Count;i++)
            sum+=run.WaveReceipts[i].Rewards;
        bool victory=run.Phase==ExpeditionPhase.Completed && !settledVictory && run.CompletionRewards!=default;
        if(victory) sum+=run.CompletionRewards;
        if(settledWaveCount==run.WaveReceipts.Count && !victory) return false;
        var inventory=Inventory.CreditExpeditionGold(sum.Resources);
        long xp=checked(Experience+sum.Xp),keys=checked(Keys+sum.Keys),gems=checked(Gems+sum.Gems);
        Inventory=inventory;
        Experience=xp;Keys=keys;Gems=gems;
        settledWaveCount=run.WaveReceipts.Count;
        if(victory)
        {
            settledVictory=true;
            if(OwnedExpeditionLevel==1)HighestStarterVictory=Math.Max(HighestStarterVictory,OwnedExpeditionTier);
            else higherExpeditionVictories[OwnedExpeditionLevel]=Math.Max(HighestExpeditionVictory(OwnedExpeditionLevel),OwnedExpeditionTier);
        }
        return true;
    }

    public bool FinishExpedition()
    {
        if(OwnedExpedition==null || !OwnedExpedition.IsTerminal) return false;
        SyncExpeditionRewards();
        OwnedExpedition=null;
        OwnedExpeditionLevel=0;
        OwnedExpeditionTier=0;
        settledWaveCount=0;settledVictory=false;
        return true;
    }

    // One explicitly provisional deterministic recipe, not an HQ-to-tier
    // mapping or a final tower-specific balance table. Base starter is free.
    public UpgradeResult CheckStarterResearch(int branch=0)
    {
        if(ManagementLocked) return UpgradeResult.ExpeditionInProgress;
        if(branch is <0 or >2) return UpgradeResult.RecipeUnavailable;
        if(StarterUnlocks.At(branch)>=1) return UpgradeResult.Complete;
        var next=Inventory.TryBatch(StarterResearchRecipe(branch),[]);
        if(next==null) return UpgradeResult.InsufficientMaterials;
        return PreservesStartingAccess(next,buildings.Select(b=>b.TypeId))?UpgradeResult.Allowed:UpgradeResult.StartingAccess;
    }
    public const long StarterResearchXp=5;
    public static IReadOnlyList<MaterialAmount> StarterResearchCost { get; } =
        Array.AsReadOnly(new MaterialAmount[]{new("wood",2),new("stone",1),new("gold",10)});
    public static IReadOnlyList<MaterialAmount> StarterResearchRecipe(int branch)=>branch switch
    {
        0=>StarterResearchCost,
        1=>Array.AsReadOnly(new MaterialAmount[]{new("wood",1),new("stone",2),new("gold",10)}),
        2=>Array.AsReadOnly(new MaterialAmount[]{new("wood",3),new("stone",1),new("gold",10)}),
        _=>throw new ArgumentOutOfRangeException(nameof(branch))
    };
    public UpgradeResult TryResearchStarter(int branch=0)
    {
        var result=CheckStarterResearch(branch);
        if(result!=UpgradeResult.Allowed) return result;
        var next=Inventory.TryBatch(StarterResearchRecipe(branch),[])!;
        long nextXp=checked(Experience+StarterResearchXp);
        Inventory=next;
        Experience=nextXp;
        StarterUnlocks=StarterUnlocks.With(branch,1);
        return UpgradeResult.Allowed;
    }
    // Provisional base-tower recipe, independent of HQ tier and starter upgrades.
    public static IReadOnlyList<MaterialAmount> BallistaResearchCost { get; } =
        Array.AsReadOnly(new MaterialAmount[]{new("wood",4),new("stone",2),new("plank",1),new("gold",20)});
    public UpgradeResult CheckBallistaResearch()
    {
        if(ManagementLocked) return UpgradeResult.ExpeditionInProgress;
        if(BallistaUnlocked) return UpgradeResult.Complete;
        var next=Inventory.TryBatch(BallistaResearchCost,[]);
        if(next==null) return UpgradeResult.InsufficientMaterials;
        return PreservesStartingAccess(next,buildings.Select(b=>b.TypeId))?UpgradeResult.Allowed:UpgradeResult.StartingAccess;
    }
    public UpgradeResult TryResearchBallista()
    {
        var result=CheckBallistaResearch();
        if(result!=UpgradeResult.Allowed) return result;
        var next=Inventory.TryBatch(BallistaResearchCost,[])!;
        long xp=checked(Experience+StarterResearchXp);
        Inventory=next;Experience=xp;BallistaUnlocked=true;
        return UpgradeResult.Allowed;
    }

    // Provisional crowd-control base recipe; no branch tier grant.
    public static IReadOnlyList<MaterialAmount> SlowingResearchCost { get; } =
        Array.AsReadOnly(new MaterialAmount[]{new("wood",2),new("stone",3),new("plank",1),new("gold",20)});
    public UpgradeResult CheckSlowingResearch()
    {
        if(ManagementLocked) return UpgradeResult.ExpeditionInProgress;
        if(SlowingUnlocked) return UpgradeResult.Complete;
        var next=Inventory.TryBatch(SlowingResearchCost,[]);
        if(next==null) return UpgradeResult.InsufficientMaterials;
        return PreservesStartingAccess(next,buildings.Select(b=>b.TypeId))?UpgradeResult.Allowed:UpgradeResult.StartingAccess;
    }
    public UpgradeResult TryResearchSlowing()
    {
        var result=CheckSlowingResearch();
        if(result!=UpgradeResult.Allowed) return result;
        var next=Inventory.TryBatch(SlowingResearchCost,[])!;
        long xp=checked(Experience+StarterResearchXp);
        Inventory=next;Experience=xp;SlowingUnlocked=true;
        return UpgradeResult.Allowed;
    }

    // Provisional base air defense, no final tier requirements.
    public static IReadOnlyList<MaterialAmount> AntiAirResearchCost { get; } =
        Array.AsReadOnly(new MaterialAmount[]{new("wood",3),new("stone",3),new("gold",20)});
    public UpgradeResult CheckAntiAirResearch()
    {
        if(ManagementLocked) return UpgradeResult.ExpeditionInProgress;
        if(AntiAirUnlocked) return UpgradeResult.Complete;
        var next=Inventory.TryBatch(AntiAirResearchCost,[]);
        if(next==null) return UpgradeResult.InsufficientMaterials;
        return PreservesStartingAccess(next,buildings.Select(b=>b.TypeId))?UpgradeResult.Allowed:UpgradeResult.StartingAccess;
    }
    public UpgradeResult TryResearchAntiAir()
    {
        var result=CheckAntiAirResearch();
        if(result!=UpgradeResult.Allowed) return result;
        var next=Inventory.TryBatch(AntiAirResearchCost,[])!;
        long xp=checked(Experience+StarterResearchXp);
        Inventory=next;Experience=xp;AntiAirUnlocked=true;
        return UpgradeResult.Allowed;
    }

    public int HeadquartersLevel { get; private set; } = 1;
    public int MaximumUpgradeTier => SettlementProgression.MaximumTier(HeadquartersLevel);
    // Independent paid tier state belongs to the settlement; durable save integration is pending.
    public HeadquartersCombatTiers CombatTiers { get; private set; }
    public HeadquartersCombatSnapshot CaptureCombatHeadquarters() => HeadquartersCombatSnapshot.Capture(HeadquartersLevel,CombatTiers);

    public static IReadOnlyList<ExtractionDefinition> Definitions { get; } = Array.AsReadOnly(new[]
    {
        new ExtractionDefinition("lumber", "wood", 2, Array.AsReadOnly(new MaterialAmount[] { new("wood", 2), new("stone", 1) })),
        new ExtractionDefinition("quarry", "stone", 2, Array.AsReadOnly(new MaterialAmount[] { new("wood", 2), new("stone", 1) })),
        new ExtractionDefinition("copper-mine", "copper", 4, Array.AsReadOnly(new MaterialAmount[] { new("wood", 2), new("stone", 2) })),
        new ExtractionDefinition("iron-mine", "iron", 4, Array.AsReadOnly(new MaterialAmount[] { new("wood", 2), new("stone", 2) })),
        new ExtractionDefinition("coal-mine", "coal", 5, Array.AsReadOnly(new MaterialAmount[] { new("wood", 3), new("stone", 2) })),
        new ExtractionDefinition("oil-pump", "oil", 6, Array.AsReadOnly(new MaterialAmount[]{new("wood",3),new("stone",3),new("processed-stone",1)})),
        new ExtractionDefinition("liquid-storage-tank", "", 0, Array.AsReadOnly(new MaterialAmount[]{new("wood",4),new("stone",2)}), MaterialCategory.Liquid, 8),
        new ExtractionDefinition("raw-warehouse", "", 0, Array.AsReadOnly(new MaterialAmount[] { new("wood", 4), new("stone", 2) }), MaterialCategory.Raw, 12),
        new ExtractionDefinition("crafted-warehouse", "", 0, Array.AsReadOnly(new MaterialAmount[] { new("wood", 4), new("stone", 2) }), MaterialCategory.Crafted, 8),
        new ExtractionDefinition(SettlementManufacturing.WorkshopId, "plank", SettlementManufacturing.RequiredWork, Array.AsReadOnly(new MaterialAmount[] { new("wood", 2), new("stone", 2) })),
        new ExtractionDefinition(SettlementManufacturing.StonePlantId, SettlementManufacturing.ProcessedStoneId,
            SettlementManufacturing.StoneRecipe.Work, Array.AsReadOnly(new MaterialAmount[]{new("wood",3),new("stone",2)})),
        new ExtractionDefinition(SettlementManufacturing.SmelterId,"copper-ingot",SettlementManufacturing.CopperRecipe.Work,
            Array.AsReadOnly(new MaterialAmount[]{new("wood",4),new("processed-stone",2)})),
        new ExtractionDefinition(SettlementManufacturing.RefineryId,SettlementManufacturing.RefinedFuelId,
            SettlementManufacturing.FuelRecipe.Work,Array.AsReadOnly(new MaterialAmount[]{
                new("wood",4),new("processed-stone",2),new("iron-ingot",1)})),
        new ExtractionDefinition(SettlementManufacturing.FactoryId,"copper-wire",SettlementManufacturing.WireRecipe.Work,
            Array.AsReadOnly(new MaterialAmount[]{new("wood",5),new("processed-stone",3)})),
        new ExtractionDefinition(ExtractionDefinition.BasicGeneratorId,"",0,
            Array.AsReadOnly(new MaterialAmount[]{new("wood",4),new("processed-stone",2)})),
        new ExtractionDefinition(ExtractionDefinition.OilGeneratorId,"",0,
            Array.AsReadOnly(new MaterialAmount[]{new("wood",5),new("processed-stone",2)})),
        new ExtractionDefinition(ExtractionDefinition.SolarGeneratorId,"",0,
            Array.AsReadOnly(new MaterialAmount[]{new("wood",4),new("processed-stone",2),new("copper-wire",1)}))
    });

    public static ExtractionDefinition Definition(string id) => Definitions.FirstOrDefault(d => d.Id == id)
        ?? throw new ArgumentException("Unknown extraction type.", nameof(id));

    public ExtractionBuilding? BuildingAt(SettlementTile tile) => buildings.FirstOrDefault(b => b.Tile == tile);

    public PlacementResult CheckPlacement(SettlementTile tile, int width, int depth, bool rotated)
    {
        var result = Region.CheckPlacement(tile, width, depth, rotated);
        if (result != PlacementResult.Allowed) return result;
        if (rotated) (width, depth) = (depth, width);
        return buildings.Any(b => b.Tile.X >= tile.X && b.Tile.X < tile.X + width &&
            b.Tile.Z >= tile.Z && b.Tile.Z < tile.Z + depth) || InstalledTransport().Any(t=>t.X>=tile.X && t.X<tile.X+width &&
            t.Z>=tile.Z && t.Z<tile.Z+depth) || regionalCenters.Keys.Any(t=>t.X>=tile.X && t.X<tile.X+width &&
            t.Z>=tile.Z && t.Z<tile.Z+depth) ? PlacementResult.Occupied : result;
    }

    private SettlementDeposit? EligibleDeposit(ExtractionDefinition def, SettlementTile tile)
    {
        foreach (var deposit in Region.OwnedDeposits)
            if (deposit.ResourceId == def.ResourceId &&
                Math.Abs((long)deposit.Tile.X - tile.X) + Math.Abs((long)deposit.Tile.Z - tile.Z) == 1)
                return deposit;
        return null;
    }

    public BuildResult CheckBuild(string typeId, SettlementTile tile)
    {
        if(ManagementLocked) return BuildResult.ExpeditionInProgress;
        var def = Definition(typeId);
        if(HeadquartersLevel<MinimumBuildingHeadquartersLevel(typeId))return BuildResult.HeadquartersUnlock;
        if (BuildingAt(tile) != null || HasRoad(tile) || HasRegionalCenter(tile)) return BuildResult.Occupied;
        if (Region.CheckPlacement(tile, 1, 1) != PlacementResult.Allowed) return BuildResult.InvalidTerrain;
        if (!def.IsExtraction)
        {
            int allowance = def.IsManufacturing ? StartingWorkshopLimit : StartingWarehouseLimit;
            if (buildings.Count(b => b.TypeId == typeId) >= allowance * HeadquartersLevel)
                return BuildResult.HeadquartersLimit;
        }
        else
        {
            var deposit = EligibleDeposit(def, tile);
            if (deposit is null) return BuildResult.NoEligibleDeposit;
            if (buildings.Count(b => b.DepositId == deposit.Value.Id) >= StartingDepositLimit) return BuildResult.DepositLimit;
            if (buildings.Count(b => Definition(b.TypeId).IsExtraction) >= ExtractionLimit)
                return BuildResult.PlayerLimit;
        }
        var next = Inventory.TryBatch(def.Costs, []);
        if (next is null) return BuildResult.InsufficientMaterials;
        return PreservesStartingAccess(next, buildings.Select(b => b.TypeId).Append(typeId))
            ? BuildResult.Allowed : BuildResult.StartingAccess;
    }

    public BuildResult TryBuild(string typeId, SettlementTile tile)
    {
        var result = CheckBuild(typeId, tile);
        if (result != BuildResult.Allowed) return result;
        var definition = Definition(typeId);
        var deposit = definition.IsExtraction ? EligibleDeposit(definition, tile)!.Value.Id : "";
        var next = Inventory.TryBatch(definition.Costs, [])!;
        if (definition.WarehouseCategory is MaterialCategory category)
            next = next.AddWarehouseCapacity(category, definition.CapacityBonus);
        long id = nextId;
        long followingId = checked(id + 1);
        buildings.Add(new ExtractionBuilding(id, typeId, tile, deposit, 0));
        nextId = followingId;
        Inventory = next;
        return BuildResult.Allowed;
    }

    // One active industrial second, stable instance order. Full storage blocks output,
    // not other resources; blocked batches do not accumulate an unlimited backlog.
    public long AdvanceOneSecond()
    {
        workThisSecond.Clear();
        var eventAdvance=SettlementEvents.Advance(EventElapsedSeconds,1);
        var opening=Inventory;
        var flow=new IndustrialFlowAccumulator();
        long credited = AdvanceExtractionSecond();
        if(starterMiningAssigned && ++starterMiningSeconds==StarterCommander.MiningExtraWorkInterval)
        {
            starterMiningSeconds=0;
            credited=checked(credited+AdvanceExtractionSecond());
        }
        if(eventAdvance.BonusExtractionWork!=0)
            credited=checked(credited+AdvanceExtractionSecond());
        // All extraction credits are available before manufacturing work in this second.
        // Collect equal-sized eligible whole-batch demands before committing any of them.
        foreach(var stock in Inventory.Materials.Values)
        {
            long gained=stock.Quantity-opening.Get(stock.Id).Quantity;
            if(gained>0)flow.Produce(stock.Id,gained);
        }
        long openingPlates=Inventory.Get("iron-plate").Quantity;
        long openingFuel=Inventory.Get("refined-fuel").Quantity;
        var due = new List<long>();
        for (int i = 0; i < buildings.Count; i++)
        {
            var building = buildings[i];
            if (!Definition(building.TypeId).IsManufacturing ||
                CheckManufacturing(building.Id) != ManufacturingStatus.Ready) continue;
            var recipe=SettlementManufacturing.ActiveRecipe(building);
            if(recipe.RequiredPower>0)continue;
            int work=building.ElapsedSeconds;
            int carry=building.ManufacturingTransportCarry;
            if(work<recipe.Work)
            {
                int hundredths=OrdinaryWorkHundredths(building)+carry;
                work+=hundredths/100;
                carry=hundredths%100;
                if(building.TypeId==SettlementManufacturing.RefineryId)
                    workThisSecond.Add(building.Id);
            }
            buildings[i]=building with {ElapsedSeconds=work,ManufacturingTransportCarry=carry};
            if (work >= recipe.Work) due.Add(building.Id);
        }
        if (due.Count != 0)
        {
            var demands=due.Select(id=>
            {
                var b=buildings.First(x=>x.Id==id);
                return IndustrialResearch.BatchDemand(b);
            }).ToArray();
            var types=buildings.Select(b=>b.TypeId).ToHashSet(StringComparer.Ordinal);
            bool wood=types.Contains("lumber"),stone=types.Contains("quarry");
            var reserves=new Dictionary<string,long>();
            if(!wood)reserves["wood"]=stone?2:4;
            if(!stone)reserves["stone"]=wood?1:2;
            var plan=ManufacturingBatchPlanner.Plan(Inventory,demands,lastWorkshopServed,
                stock=>PreservesStartingAccess(stock,types),manufacturingCredits,reserves);
            // Prepare all updated records before publishing inventory or credits.
            var updates=new List<(int Index,ExtractionBuilding Building)>();
            foreach(long id in plan.SelectedIds)
            {
                int index=buildings.FindIndex(x=>x.Id==id);
                var b=buildings[index];var recipe=SettlementManufacturing.ActiveRecipe(b);
                bool complete=b.Mode==ProductionMode.Quantity && b.OrderUnits==1;
                foreach(var ingredient in IndustrialResearch.NextMaterialCosts(b))flow.Consume(ingredient.ResourceId,ingredient.Quantity);
                flow.Produce(recipe.Output.ResourceId,recipe.Output.Quantity);
                if(b.TypeId==SettlementManufacturing.RefineryId)
                    workThisSecond.Add(id);
                updates.Add((index,b with
                {
                    LifetimeOutput=checked(b.LifetimeOutput+recipe.Output.Quantity),
                    MaterialEpochBatches=plan.CompletedMaterialEpochs.TryGetValue(id,out var epoch)?epoch.CompletedBatches:b.MaterialEpochBatches,
                    OrderUnits=b.Mode==ProductionMode.Quantity?b.OrderUnits-1:b.OrderUnits,
                    ElapsedSeconds=complete?0:b.ElapsedSeconds-recipe.Work,
                    ManufacturingTransportCarry=complete?0:b.ManufacturingTransportCarry
                }));
            }
            long nextCredited=checked(credited+plan.SelectedIds.Count);
            foreach(var update in updates)buildings[update.Index]=update.Building;
            Inventory=plan.ProjectedInventory;
            lastWorkshopServed=plan.NextCursor;
            // Carry bounded credits across ordinary wait/blocked seconds, not
            // across explicit order replacements, completed orders or demolition.
            // Non-due facilities do not accrue new credit. Zero entries omitted.
            foreach(var demand in demands)
            {
                manufacturingCredits.Remove(demand.FacilityId);
                var b=buildings.First(x=>x.Id==demand.FacilityId);
                if(b.Mode==ProductionMode.Quantity && b.OrderUnits==0)continue;
                if(plan.NextFairnessCredits.TryGetValue(b.Id,out int credit) && credit!=0)
                    manufacturingCredits.Add(b.Id,credit);
            }
            credited=nextCredited;
        }
        // Preserve the existing unpowered chain and its fairness ledger.
        // Its actual debits settle first. Newly produced plates and refined
        // fuel cannot feed the powered phase until the next second. Coal
        // extraction before manufacturing is intentionally available.
        var powered=ProjectPowered(Inventory,openingPlates,openingFuel);
        if(powered!=null)
        {
            var updates=new List<(int Index,ExtractionBuilding Building)>();
            foreach(var result in powered.Tick.Operations)
            {
                int index=buildings.FindIndex(x=>x.Id==result.FacilityId);
                var b=buildings[index];
                if(result.Completed)
                {
                    foreach(var ingredient in IndustrialResearch.NextMaterialCosts(b))flow.Consume(ingredient.ResourceId,ingredient.Quantity);
                    var recipe=SettlementManufacturing.ActiveRecipe(b);
                    flow.Produce(recipe.Output.ResourceId,recipe.Output.Quantity);
                }
                updates.Add((index,b with {ElapsedSeconds=result.Progress,OrderUnits=result.OrderUnits,
                    LifetimeOutput=checked(b.LifetimeOutput+(result.Completed?1:0)),
                    MaterialEpochBatches=powered.Tick.CompletedMaterialEpochs.TryGetValue(b.Id,out var epoch)?epoch.CompletedBatches:b.MaterialEpochBatches}));
            }
            long nextCredited=checked(credited+powered.Tick.Operations.Count(x=>x.Completed));
            foreach(var update in updates)buildings[update.Index]=update.Building;
            Inventory=powered.Tick.ProjectedInventory;
            powerCarry=powered.Checkpoint;
            poweredCursor=powered.Tick.NextCursor;
            credited=nextCredited;
        }
        var dispatch=powered?.Tick.Admission.Fuel;
        if(dispatch!=null)
            foreach(var fuel in dispatch.Debits)flow.Consume(fuel.ResourceId,fuel.Quantity);
        LastIndustrialFlow=flow.Snapshot(eventAdvance.ElapsedSeconds,opening,Inventory);
        rollingIndustrialFlow.Advance(eventAdvance.ElapsedSeconds,1,LastIndustrialFlow);
        LastPowerTick=new PowerTickReport(dispatch?.Delivery ?? SettlementPower.Balance(Array.Empty<PowerDemand>(),0,0),
            InstalledPowerCapacity,dispatch?.Generators ?? Array.Empty<FuelGeneratorDispatch>(),
            dispatch?.Debits ?? Array.Empty<MaterialAmount>());
        EventElapsedSeconds=eventAdvance.ElapsedSeconds;
        return credited;
    }

    // Presentation-only telemetry: never part of the saved economy or fingerprint.
    // Last actual tick and current projection are distinct; load starts unknown.
    public sealed record PowerTickReport(PowerBalance Delivery,long InstalledCapacity,
        IReadOnlyList<FuelGeneratorDispatch> Generators,IReadOnlyList<MaterialAmount> FuelDebits);
    public PowerTickReport? LastPowerTick {get;private set;}
    private readonly HashSet<long> workThisSecond=new();
    public static bool TracksExtractionActivity(string typeId)=>typeId is "lumber" or "quarry" or "copper-mine" or "oil-pump";
    public bool WorkedProductionLastSecond(long facilityId)=>workThisSecond.Contains(facilityId);
    public IndustrialFlowSample? LastIndustrialFlow {get;private set;}
    private readonly IndustrialRollingFlow rollingIndustrialFlow=new();
    public IndustrialFlowWindow RecentIndustrialFlow()=>rollingIndustrialFlow.Snapshot();
    public long InstalledPowerCapacity=>buildings.Where(b=>Definition(b.TypeId).IsGenerator).Sum(GeneratorCapacity)+HydroPowerCapacity;
    private long poweredCursor;
    public static long GeneratorCapacity(ExtractionBuilding b)=>(b.TypeId==ExtractionDefinition.OilGeneratorId?40L:20L)*(1+b.PurchasedNodes);
    public const long GeneratorYield=120;
    public static string? GeneratorFuel(string typeId)=>typeId switch
    {
        ExtractionDefinition.BasicGeneratorId=>"coal",
        ExtractionDefinition.OilGeneratorId=>"refined-fuel",
        _=>null
    };
    public static long GeneratorFuelYield(string typeId)=>typeId switch
    {
        ExtractionDefinition.BasicGeneratorId=>GeneratorYield,
        ExtractionDefinition.OilGeneratorId=>240,
        _=>0
    };
    public static long GeneratorFuelYield(ExtractionBuilding b)=>IndustrialResearch.FuelYield(GeneratorFuelYield(b.TypeId),b.FuelEfficiencyNodes);
    private PowerCarryTick? ProjectPowered(SettlementInventory stock,long openingPlates,long openingFuel)
    {
        var operations=buildings.Where(b=>Definition(b.TypeId).IsManufacturing)
            .Select(b=>(Building:b,Recipe:SettlementManufacturing.ActiveRecipe(b)))
            .Where(x=>x.Recipe.RequiredPower>0)
            .Select(x=>new PoweredOperation(new IndustrialPowerCandidate(
                IndustrialResearch.BatchDemand(x.Building),
                x.Recipe.RequiredPower),SettlementManufacturing.WorkPerSecond(x.Building.PurchasedNodes),
                x.Building.ElapsedSeconds){RoadBonusPercent=ManufacturingTransportBonus(x.Building),RegionalBonusPercent=RegionalProductionBonus(x.Building)}).ToArray();
        var generators=buildings.Where(b=>Definition(b.TypeId).IsGenerator && GeneratorFuel(b.TypeId)!=null)
            .Select(b=>new FuelGenerator(b.Id,GeneratorFuel(b.TypeId)!,GeneratorCapacity(b),GeneratorFuelYield(b))).ToArray();
        long renewable=buildings.Where(b=>b.TypeId==ExtractionDefinition.SolarGeneratorId).Sum(GeneratorCapacity)+HydroPowerCapacity;
        if(operations.Length==0 && generators.Length==0 && renewable==0)return null;
        var reserves=new Dictionary<string,long>{
            {"iron-plate",Math.Max(0,stock.Get("iron-plate").Quantity-openingPlates)},
            {"refined-fuel",Math.Max(0,stock.Get("refined-fuel").Quantity-openingFuel)}};

        return PowerCarryState.Advance(stock,operations,renewable,generators,powerCarry,poweredCursor,inputReserves:reserves);
    }
    // Read-only next-tick estimate, not accumulated generation or a debit.
    public PowerBalance PowerPreview()=>ProjectPowered(Inventory,Inventory.Get("iron-plate").Quantity,
        Inventory.Get("refined-fuel").Quantity)?.Tick.Admission.Fuel.Delivery
        ?? SettlementPower.Balance(Array.Empty<PowerDemand>(),0,0);

    // Offline industrial time uses exactly the same reducer as online time.
    // Once all extractors are blocked by capacity and every workshop is
    // blocked, no material or order can change without a management action.
    // Skip the remaining idle seconds while preserving extraction phases.
    public OfflineProductionReport AdvanceOffline(long seconds)
    {
        if(seconds<0) throw new ArgumentOutOfRangeException(nameof(seconds));
        _=checked(EventElapsedSeconds+seconds); // reject overflow before mutating any industry
        var before=Inventory.Materials.Values.ToDictionary(s=>s.Id,s=>s.Quantity,StringComparer.Ordinal);
        long remaining=seconds, simulated=0, skipped=0, shortageSeconds=0;
        var gross=new IndustrialFlowTotals();
        while(remaining>0)
        {
            if(IndustryStalled(out bool stalledShortage))
            {
                SkipStalledIndustry(remaining);
                // Extraction phases still advance, but no material, work,
                // credit or cursor can change. A stalled demand may remain
                // entirely unserved throughout this skipped interval.
                LastPowerTick=null;
                LastIndustrialFlow=null;
                rollingIndustrialFlow.Advance(EventElapsedSeconds,remaining);
                if(stalledShortage)shortageSeconds=checked(shortageSeconds+remaining);
                skipped=remaining;
                break;
            }
            AdvanceOneSecond();
            gross.Apply(LastIndustrialFlow!);
            if(LastPowerTick?.Delivery.Shortage==true)shortageSeconds++;
            remaining--;
            simulated++;
        }
        var changes=Inventory.Materials.Values.Where(s=>s.Category!=MaterialCategory.Expedition)
            .Select(s=>new OfflineMaterialChange(s.Id,before[s.Id],s.Quantity))
            .Where(s=>s.Before!=s.After).ToArray();
        var blocked=buildings.Where(b=>Definition(b.TypeId).IsManufacturing)
            .Select(b=>new OfflineWorkshopStatus(b.Id,CheckManufacturing(b.Id))).ToArray();
        var full=Inventory.Materials.Values.Where(s=>s.Capacity is long limit && s.Quantity>=limit)
            .Select(s=>s.Id).ToArray();
        var totals=gross.Snapshot(seconds);
        return new OfflineProductionReport(seconds,simulated,skipped,Array.AsReadOnly(changes),
            Array.AsReadOnly(blocked),Array.AsReadOnly(full)){PowerShortageSeconds=shortageSeconds,GrossMaterialFlow=totals.Materials};
    }

    private bool IndustryStalled(out bool powerShortage)
    {
        powerShortage=false;
        bool poweredReady=false;
        foreach(var building in buildings)
        {
            var def=Definition(building.TypeId);
            if(def.IsExtraction)
            {
                var stock=Inventory.Get(def.ResourceId);
                if(stock.Quantity<stock.Capacity!.Value) return false;
            }
            else if(def.IsManufacturing && CheckManufacturing(building.Id)==ManufacturingStatus.Ready)
            {
                if(SettlementManufacturing.ActiveRecipe(building).RequiredPower==0)return false;
                poweredReady=true;
            }
        }
        // With extraction full and no ready ordinary recipe, opening stock
        // is invariant. A pure projected powered tick proves whether any
        // paid fuel, whole/fractional work or actual completion can change.
        // Do not skip due work that needs no new electricity, partial supply,
        // renewable recovery, or unused prepaid fuel capable of dispatch.
        if(!poweredReady)return true;
        var tick=ProjectPowered(Inventory,Inventory.Get("iron-plate").Quantity,
            Inventory.Get("refined-fuel").Quantity)?.Tick;
        if(tick==null)return false;
        var delivery=tick.Admission.Fuel.Delivery;
        if(delivery.Served!=0 || tick.Operations.Any(x=>x.Completed))return false;
        powerShortage=delivery.Shortage;
        return true;
    }

    private void SkipStalledIndustry(long seconds)
    {
        var eventAdvance=SettlementEvents.Advance(EventElapsedSeconds,seconds);
        // Calculate the extra work without adding unbounded seconds together.
        long extra=0;
        if(starterMiningAssigned)
        {
            int interval=StarterCommander.MiningExtraWorkInterval;
            int partial=(int)(seconds%interval)+starterMiningSeconds;
            extra=seconds/interval+partial/interval;
            starterMiningSeconds=partial%interval;
        }
        for(int i=0;i<buildings.Count;i++)
        {
            var b=buildings[i];
            var def=Definition(b.TypeId);
            if(!def.IsExtraction) continue;
            int interval=def.IntervalSeconds;
            int phase=(int)((b.ElapsedSeconds+seconds%interval+extra%interval+eventAdvance.BonusExtractionWork%interval)%interval);
            buildings[i]=b with {ElapsedSeconds=phase};
        }
        EventElapsedSeconds=eventAdvance.ElapsedSeconds;
    }

    public int DepositRichnessPercent(string depositId)
    {
        var plot=Territories.Plots.FirstOrDefault(p=>p.Deposit.Id==depositId);
        return plot==null?100:Territories.Reveal(plot.Plot)?.RichnessPercent??100;
    }

    private long AdvanceExtractionSecond()
    {
        long credited=0;
        for(int i=0;i<buildings.Count;i++)
        {
            var building = buildings[i];
            var def = Definition(building.TypeId);
            if (!def.IsExtraction) continue;
            if(TracksExtractionActivity(building.TypeId) && Inventory.Get(def.ResourceId) is { } cachedStock &&
                cachedStock.Quantity<cachedStock.Capacity!.Value)
                workThisSecond.Add(building.Id);
            int elapsed = building.ElapsedSeconds + 1;
            if (elapsed >= def.IntervalSeconds)
            {
                var stock = Inventory.Get(def.ResourceId);
                long remaining = Math.Max(0, stock.Capacity!.Value - stock.Quantity);
                // A full or over-capacity store performs no productive work.
                // Preserve prior fractional carry; never bank blocked whole units.
                long units=0;
                if(remaining>0)
                {
                    long hundredths=SettlementProgression.ExtractionOutput(building.PurchasedNodes)*
                        DepositRichnessPercent(building.DepositId)+building.RichnessCarry;
                    long bonusUnits=SettlementProgression.ExtractionOutput(building.PurchasedNodes)*
                        DepositRichnessPercent(building.DepositId)*(ExtractionTransportBonus(building)+RegionalProductionBonus(building))
                        +building.TransportCarry*100L+building.ExtractionBonusSubCarry;
                    units=Math.Min(remaining,checked(hundredths/100+bonusUnits/10000));
                    building=building with {RichnessCarry=(int)(hundredths%100),
                        TransportCarry=(int)(bonusUnits%10000/100),ExtractionBonusSubCarry=(int)(bonusUnits%100)};
                }
                if (units > 0)
                {
                    var next = Inventory.TryBatch([], [new MaterialAmount(def.ResourceId, units)])!;
                    building = building with { LifetimeOutput = checked(building.LifetimeOutput + units) };
                    Inventory = next;
                    credited += units;
                }
                elapsed = 0;
            }
            buildings[i] = building with { ElapsedSeconds = elapsed };
        }
        return credited;
    }

    // Reproducibility witness only: no signature, durable save or reward proof.
    public string Fingerprint()=>Fingerprint(true);
    // Diagnostic comparison for pre-event save migration only. Default witness includes clock.
    public string Fingerprint(bool includeEventClock) => CanonicalState.Digest(w =>
    {
        w.Id(RulesVersion); w.Id("region-" + Region.Fingerprint()); w.Id(Inventory.Version);
        w.Int64(StagedIndustrialUnlocks?1:0);
        if(includeEventClock){w.Id(SettlementEvents.Version);w.Int64(EventElapsedSeconds);}
        w.Int64(PlayerLevel); w.Int64(HeadquartersLevel); w.Int64(nextId); w.Int64(lastWorkshopServed);
        w.Int64(poweredCursor);
        w.Count(powerCarry.Work.Length);
        foreach(var x in powerCarry.Work.OrderBy(x=>x.FacilityId)){w.Int64(x.FacilityId);w.Id(x.RecipeId);w.Int64((int)x.Mode);w.Int64(x.OrderUnits);w.Int64(x.Remainder);}
        w.Count(powerCarry.Fuel.Length);
        foreach(var x in powerCarry.Fuel.OrderBy(x=>x.FacilityId)){w.Int64(x.FacilityId);w.Id(x.FuelId);w.Int64(x.OutputPerFuelUnit);w.Int64(x.Credit);}
        w.Count(manufacturingCredits.Count);
        foreach(var pair in manufacturingCredits.OrderBy(x=>x.Key)){w.Int64(pair.Key);w.Int64(pair.Value);}
        w.Int64(Experience); w.Int64(Keys); w.Int64(Gems); w.Int64(HighestStarterVictory);
        w.Count(higherExpeditionVictories.Count);
        foreach(var pair in higherExpeditionVictories.OrderBy(x=>x.Key)){w.Int64(pair.Key);w.Int64(pair.Value);}
        var territory=Territories.Capture();
        w.Id(territory.Version);w.UInt64(territory.Seed);w.Count(territory.OwnedPlots.Length);
        foreach(var plot in territory.OwnedPlots){w.Int64(plot.X);w.Int64(plot.Z);}
        w.Int64(starterMiningAssigned?1:0); w.Int64(starterMiningSeconds);
        w.Int64(StarterUnlocks.A); w.Int64(StarterUnlocks.B); w.Int64(StarterUnlocks.C); w.Int64(BallistaUnlocked?1:0); w.Int64(SlowingUnlocked?1:0); w.Int64(AntiAirUnlocked?1:0);
        foreach(var attribute in Enum.GetValues<HeadquartersAttribute>()) w.Int64(CombatTiers.At(attribute));
        w.Count(Inventory.Materials.Count);
        foreach (var stock in Inventory.Materials.Values.OrderBy(x => x.Id, StringComparer.Ordinal))
        {
            w.Id(stock.Id); w.Int64((int)stock.Category); w.Int64(stock.Quantity);
            w.Int64(stock.Capacity ?? -1);
        }
        w.Count(roads.Count);
        foreach(var tile in Roads){w.Int64(tile.X);w.Int64(tile.Z);}
        if(bridges.Count>0)
        {
            w.Id("river-bridges-v1");w.Count(bridges.Count);
            foreach(var anchor in Bridges){w.Int64(anchor.X);w.Int64(anchor.Z);}
        }
        w.Count(regionalCenters.Count);
        foreach(var center in RegionalCenters){w.Int64(center.Tile.X);w.Int64(center.Tile.Z);w.Int64((int)center.Specialization);}
        EncodeHydroPlants(w);
        w.Count(buildings.Count);
        foreach (var building in buildings.OrderBy(x => x.Id))
        {
            w.Int64(building.Id); w.Id(building.TypeId);
            w.Int64(building.Tile.X); w.Int64(building.Tile.Z);
            w.Int64(building.DepositId.Length == 0 ? 0 : 1);
            if (building.DepositId.Length != 0) w.Id(building.DepositId);
            w.Int64(building.ElapsedSeconds); w.Int64(building.LifetimeOutput); w.Int64(building.RichnessCarry); w.Int64(building.TransportCarry); w.Int64(building.ExtractionBonusSubCarry); w.Int64(building.ManufacturingTransportCarry);
            w.Int64(building.PurchasedNodes); w.Int64(building.PowerEfficiencyNodes); w.Int64(building.MaterialEfficiencyNodes); w.Int64(building.FuelEfficiencyNodes); w.Int64(building.MaterialEpochBatches); w.Int64((int)building.Mode); w.Int64(building.OrderUnits);
            w.Int64(building.RecipeId.Length==0?0:1);
            if(building.RecipeId.Length!=0)w.Id(building.RecipeId);
        }
    });

    // Read-only explanation for a single extractor destination on valid
    // ground. Moving the extractor frees its old slot; batch relocation
    // still validates the complete final placement through PlanRelocation.
    public BuildResult InspectRelocationDeposit(long id, SettlementTile tile)
    {
        var building=buildings.FirstOrDefault(b=>b.Id==id);
        if(building==null)return BuildResult.NoSelection;
        var definition=Definition(building.TypeId);
        if(!definition.IsExtraction)return BuildResult.Allowed;
        var deposit=EligibleDeposit(definition,tile);
        if(deposit==null)return BuildResult.NoEligibleDeposit;
        return buildings.Count(b=>b.Id!=id && b.DepositId==deposit.Value.Id)>=StartingDepositLimit
            ? BuildResult.DepositLimit : BuildResult.Allowed;
    }

    // Atomic layout edits: validate the complete final arrangement, not intermediate moves.
    public bool CanRelocate(IReadOnlyDictionary<long, SettlementTile> destinations) => PlanRelocation(destinations) != null;

    public bool TryRelocate(IReadOnlyDictionary<long, SettlementTile> destinations)
    {
        var final = PlanRelocation(destinations);
        if (final is null) return false;
        buildings.Clear();
        buildings.AddRange(final);
        return true;
    }

    private List<ExtractionBuilding>? PlanRelocation(IReadOnlyDictionary<long, SettlementTile> destinations)
    {
        if(ManagementLocked) return null;
        if (destinations.Count == 0 || destinations.Keys.Any(id => !buildings.Any(b => b.Id == id))) return null;
        var final = new List<ExtractionBuilding>(buildings.Count);
        var occupied = new HashSet<SettlementTile>();
        var deposits = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var b in buildings)
        {
            var tile = destinations.TryGetValue(b.Id, out var target) ? target : b.Tile;
            if (Region.CheckPlacement(tile, 1, 1) != PlacementResult.Allowed || HasRoad(tile) || HasRegionalCenter(tile) || !occupied.Add(tile)) return null;
            var def = Definition(b.TypeId);
            string depositId = "";
            if (def.IsExtraction)
            {
                var deposit = EligibleDeposit(def, tile);
                if (deposit is null) return null;
                depositId = deposit.Value.Id;
                int count = deposits.GetValueOrDefault(depositId) + 1;
                if (count > StartingDepositLimit) return null;
                deposits[depositId] = count;
            }
            final.Add(b with { Tile = tile, DepositId = depositId,
                RichnessCarry=b.DepositId==depositId?b.RichnessCarry:0 });
        }
        return final;
    }

    public IReadOnlyList<MaterialAmount> DemolitionRefund(long id)
    {
        var building = buildings.FirstOrDefault(b => b.Id == id);
        if (building is null) return Array.Empty<MaterialAmount>();
        // Refund based on all actually purchased nodes and original construction.
        var invested = Definition(building.TypeId).Costs.ToList();
        for (int tier = 1; tier <= building.PurchasedNodes; tier++)
            invested.AddRange(SettlementProgression.NodeCost(tier));
        for(int tier=1;tier<=building.PowerEfficiencyNodes;tier++)
            invested.AddRange(IndustrialResearch.PowerNodeCost(tier));
        for(int tier=1;tier<=building.MaterialEfficiencyNodes;tier++)
            invested.AddRange(IndustrialResearch.MaterialNodeCost(tier));
        for(int tier=1;tier<=building.FuelEfficiencyNodes;tier++)
            invested.AddRange(IndustrialResearch.FuelNodeCost(tier));
        return invested.GroupBy(c => c.ResourceId, StringComparer.Ordinal)
            .Select(group => new MaterialAmount(group.Key, group.Sum(c => c.Quantity) / 2))
            .Where(c => c.Quantity > 0).OrderBy(c => c.ResourceId, StringComparer.Ordinal).ToArray();
    }

    public bool TryDemolish(long id)
    {
        if(ManagementLocked) return false;
        int index = buildings.FindIndex(b => b.Id == id);
        if (index < 0) return false;
        var def = Definition(buildings[index].TypeId);
        var next = Inventory.RefundInvestedMaterials(DemolitionRefund(id));
        if (def.WarehouseCategory is MaterialCategory category)
            foreach (var stock in next.Materials.Values.Where(s => s.Category == category).ToArray())
                next = next.WithCapacity(stock.Id, checked(stock.Capacity!.Value - SettlementProgression.WarehouseBonus(def, buildings[index].PurchasedNodes)));
        if (!PreservesStartingAccess(next, buildings.Where(b => b.Id != id).Select(b => b.TypeId))) return false;
        buildings.RemoveAt(index);
        powerCarry=PowerCarryState.WithoutFacility(powerCarry,id);
        manufacturingCredits.Remove(id);
        Inventory = next;
        return true;
    }

    // Before both foundational sources exist, reserve any missing non-producible inputs.
    // Once lumber and quarry both exist, ordinary production can replenish costs.
    private static bool PreservesStartingAccess(SettlementInventory stock, IEnumerable<string> types)
    {
        var present = types.ToHashSet(StringComparer.Ordinal);
        bool wood = present.Contains("lumber"), stone = present.Contains("quarry");
        if (!wood && !stone) return stock.Get("wood").Quantity >= 4 && stock.Get("stone").Quantity >= 2;
        if (!wood) return stock.Get("wood").Quantity >= 2;
        if (!stone) return stock.Get("stone").Quantity >= 1;
        return true;
    }

    // Explicitly replace a production order; uncommitted work has no material value.
    // Reapplying an unchanged setting is idempotent. No material transfers occur here.
    public bool TrySetProductionMode(long id, ProductionMode mode, long units)
    {
        var b=buildings.FirstOrDefault(x=>x.Id==id);
        return b!=null && TrySetManufacturingOrder(id,b.RecipeId,mode,units);
    }

    // Validate the recipe and order together, then replace both atomically.
    // Switching recipes discards unpaid work and old order/credit; completed
    // output and lifetime total remain. Reapplying identical settings is a no-op.
    public bool TrySetManufacturingOrder(long id,string recipeId,ProductionMode mode,long units)
    {
        if(ManagementLocked || recipeId==null || !SettlementManufacturing.ValidOrder(mode,units))return false;
        int index=buildings.FindIndex(b=>b.Id==id);
        if(index<0)return false;
        var b=buildings[index];
        var recipe=SettlementManufacturing.FindRecipe(b.TypeId,recipeId);
        if(recipe==null || MinimumRecipeHeadquartersLevel(recipe)>HeadquartersLevel)return false;
        string canonical=recipe.Id==SettlementManufacturing.RecipeFor(b.TypeId).Id?"":recipe.Id;
        if(b.RecipeId==canonical && b.Mode==mode && b.OrderUnits==units)return true;
        buildings[index]=b with {RecipeId=canonical,Mode=mode,OrderUnits=units,ElapsedSeconds=0,ManufacturingTransportCarry=0,
            MaterialEpochBatches=b.RecipeId==canonical?b.MaterialEpochBatches:0};
        powerCarry=PowerCarryState.WithoutFacility(powerCarry,id);
        manufacturingCredits.Remove(id);
        return true;
    }

    public ManufacturingStatus CheckManufacturing(long id)
    {
        var building = buildings.FirstOrDefault(b => b.Id == id);
        if (building is null || !Definition(building.TypeId).IsManufacturing)
            throw new ArgumentException("Unknown manufacturing instance.", nameof(id));
        var recipe=SettlementManufacturing.ActiveRecipe(building);
        var goal = SettlementManufacturing.CheckGoal(building.Mode, building.OrderUnits, Inventory.Get(recipe.Output.ResourceId).Quantity);
        if (goal != ManufacturingStatus.Ready) return goal;
        var costs=IndustrialResearch.BatchDemand(building).CompletionInputs();
        if(costs.Any(i=>Inventory.Get(i.ResourceId).Quantity<i.Quantity))return ManufacturingStatus.MissingInputs;
        var next=Inventory.TryBatch(costs,recipe.Outputs);
        if(next==null)return ManufacturingStatus.OutputFull;
        return PreservesStartingAccess(next, buildings.Select(b => b.TypeId))
            ? ManufacturingStatus.Ready : ManufacturingStatus.StartingAccess;
    }

    public UpgradeResult CheckUpgrade(long id)
    {
        if(ManagementLocked) return UpgradeResult.ExpeditionInProgress;
        var b = buildings.FirstOrDefault(x => x.Id == id);
        if (b is null) return UpgradeResult.UnknownBuilding;
        var gate = SettlementProgression.CheckNode(b.PurchasedNodes, HeadquartersLevel);
        if (gate != UpgradeResult.Allowed) return gate;
        var next = Inventory.TryBatch(SettlementProgression.NodeCost(b.PurchasedNodes + 1), []);
        if (next is null) return UpgradeResult.InsufficientMaterials;
        return PreservesStartingAccess(next, buildings.Select(x => x.TypeId)) ? UpgradeResult.Allowed : UpgradeResult.StartingAccess;
    }

    public UpgradeResult TryUpgrade(long id)
    {
        var result = CheckUpgrade(id);
        if (result != UpgradeResult.Allowed) return result;
        int index = buildings.FindIndex(x => x.Id == id);
        var b = buildings[index];
        var def = Definition(b.TypeId);
        var next = Inventory.TryBatch(SettlementProgression.NodeCost(b.PurchasedNodes + 1), [])!;
        if (def.WarehouseCategory is MaterialCategory category)
            next = next.AddWarehouseCapacity(category, 4);
        buildings[index] = b with { PurchasedNodes = b.PurchasedNodes + 1 };
        Inventory = next;
        return UpgradeResult.Allowed;
    }

    public UpgradeResult CheckPowerResearch(long id)
    {
        if(ManagementLocked)return UpgradeResult.ExpeditionInProgress;
        var b=buildings.FirstOrDefault(x=>x.Id==id);
        if(b==null)return UpgradeResult.UnknownBuilding;
        if(!IndustrialResearch.SupportsPower(b.TypeId))return UpgradeResult.RecipeUnavailable;
        var gate=SettlementProgression.CheckNode(b.PowerEfficiencyNodes,HeadquartersLevel);
        if(gate!=UpgradeResult.Allowed)return gate;
        var next=Inventory.TryBatch(IndustrialResearch.PowerNodeCost(b.PowerEfficiencyNodes+1),[]);
        if(next==null)return UpgradeResult.InsufficientMaterials;
        return PreservesStartingAccess(next,buildings.Select(x=>x.TypeId))
            ?UpgradeResult.Allowed:UpgradeResult.StartingAccess;
    }

    public UpgradeResult TryResearchPower(long id)
    {
        var gate=CheckPowerResearch(id);
        if(gate!=UpgradeResult.Allowed)return gate;
        int index=buildings.FindIndex(b=>b.Id==id);
        var b=buildings[index];
        var next=Inventory.TryBatch(IndustrialResearch.PowerNodeCost(b.PowerEfficiencyNodes+1),[])!;
        // Already earned work is preserved; only future power demand changes.
        buildings[index]=b with {PowerEfficiencyNodes=b.PowerEfficiencyNodes+1};
        Inventory=next;
        return UpgradeResult.Allowed;
    }

    public UpgradeResult CheckMaterialResearch(long id)
    {
        if(ManagementLocked)return UpgradeResult.ExpeditionInProgress;
        var b=buildings.FirstOrDefault(x=>x.Id==id);
        if(b==null)return UpgradeResult.UnknownBuilding;
        if(!Definition(b.TypeId).IsManufacturing)return UpgradeResult.RecipeUnavailable;
        var gate=SettlementProgression.CheckNode(b.MaterialEfficiencyNodes,HeadquartersLevel);
        if(gate!=UpgradeResult.Allowed)return gate;
        var next=Inventory.TryBatch(IndustrialResearch.MaterialNodeCost(b.MaterialEfficiencyNodes+1),[]);
        if(next==null)return UpgradeResult.InsufficientMaterials;
        return PreservesStartingAccess(next,buildings.Select(x=>x.TypeId))
            ?UpgradeResult.Allowed:UpgradeResult.StartingAccess;
    }

    public UpgradeResult TryResearchMaterial(long id)
    {
        var gate=CheckMaterialResearch(id);
        if(gate!=UpgradeResult.Allowed)return gate;
        int index=buildings.FindIndex(b=>b.Id==id);
        var b=buildings[index];
        var next=Inventory.TryBatch(IndustrialResearch.MaterialNodeCost(b.MaterialEfficiencyNodes+1),[])!;
        // A new rate starts a fresh prepaid epoch; never refund old rounding.
        // Keep existing work but discard stale material-allocation entitlement.
        buildings[index]=b with {MaterialEfficiencyNodes=b.MaterialEfficiencyNodes+1,MaterialEpochBatches=0};
        manufacturingCredits.Remove(id);
        Inventory=next;
        return UpgradeResult.Allowed;
    }

    public UpgradeResult CheckFuelResearch(long id)
    {
        if(ManagementLocked)return UpgradeResult.ExpeditionInProgress;
        var b=buildings.FirstOrDefault(x=>x.Id==id);
        if(b==null)return UpgradeResult.UnknownBuilding;
        if(GeneratorFuel(b.TypeId)==null)return UpgradeResult.RecipeUnavailable;
        var gate=SettlementProgression.CheckNode(b.FuelEfficiencyNodes,HeadquartersLevel);
        if(gate!=UpgradeResult.Allowed)return gate;
        var next=Inventory.TryBatch(IndustrialResearch.FuelNodeCost(b.FuelEfficiencyNodes+1),[]);
        if(next==null)return UpgradeResult.InsufficientMaterials;
        return PreservesStartingAccess(next,buildings.Select(x=>x.TypeId))
            ?UpgradeResult.Allowed:UpgradeResult.StartingAccess;
    }

    public UpgradeResult TryResearchFuel(long id)
    {
        var gate=CheckFuelResearch(id);
        if(gate!=UpgradeResult.Allowed)return gate;
        int index=buildings.FindIndex(b=>b.Id==id);
        var b=buildings[index];
        var updated=b with {FuelEfficiencyNodes=b.FuelEfficiencyNodes+1};
        var next=Inventory.TryBatch(IndustrialResearch.FuelNodeCost(updated.FuelEfficiencyNodes),[])!;
        // Previously paid fuel keeps only its absolute remaining usable
        // output. New yield applies to future fuel debits, not old credit.
        var checkpoint=powerCarry with {Fuel=powerCarry.Fuel.Select(c=>c.FacilityId==id?
            c with {OutputPerFuelUnit=GeneratorFuelYield(updated)}:c).ToArray()};
        buildings[index]=updated;
        powerCarry=checkpoint;
        Inventory=next;
        return UpgradeResult.Allowed;
    }

    public UpgradeResult CheckHeadquartersUpgrade()
    {
        if(ManagementLocked) return UpgradeResult.ExpeditionInProgress;
        var gate = SettlementProgression.CheckHeadquarters(HeadquartersLevel, PlayerLevel);
        if (gate != UpgradeResult.Allowed) return gate;
        var next = Inventory.TryBatch(SettlementProgression.HeadquartersCost(HeadquartersLevel), []);
        if (next is null) return UpgradeResult.InsufficientMaterials;
        return PreservesStartingAccess(next, buildings.Select(b => b.TypeId)) ? UpgradeResult.Allowed : UpgradeResult.StartingAccess;
    }

    public UpgradeResult TryUpgradeHeadquarters()
    {
        var result = CheckHeadquartersUpgrade();
        if (result != UpgradeResult.Allowed) return result;
        var next = Inventory.TryBatch(SettlementProgression.HeadquartersCost(HeadquartersLevel), [])!;
        HeadquartersLevel = checked(HeadquartersLevel + 1);
        Inventory = next;
        return UpgradeResult.Allowed;
    }

    public UpgradeResult CheckCombatUpgrade(HeadquartersAttribute attribute)
    {
        if(ManagementLocked) return UpgradeResult.ExpeditionInProgress;
        var gate=HeadquartersCombatProgression.CheckTier(CombatTiers,HeadquartersLevel,attribute);
        if(gate!=UpgradeResult.Allowed) return gate;
        var cost=HeadquartersCombatProgression.Cost(attribute,CombatTiers.At(attribute)+1)!;
        var next=Inventory.TryBatch(cost,[]);
        if(next==null) return UpgradeResult.InsufficientMaterials;
        return PreservesStartingAccess(next,buildings.Select(b=>b.TypeId))?UpgradeResult.Allowed:UpgradeResult.StartingAccess;
    }

    public UpgradeResult TryUpgradeCombat(HeadquartersAttribute attribute)
    {
        var result=CheckCombatUpgrade(attribute);
        if(result!=UpgradeResult.Allowed) return result;
        int nextTier=CombatTiers.At(attribute)+1;
        var next=Inventory.TryBatch(HeadquartersCombatProgression.Cost(attribute,nextTier)!,[])!;
        var tiers=CombatTiers.With(attribute,nextTier);
        // Validate derived stats before committing either stock or progression.
        _=HeadquartersCombatSnapshot.Capture(HeadquartersLevel,tiers);
        CombatTiers=tiers;
        Inventory=next;
        return UpgradeResult.Allowed;
    }

    public bool TryClear(SettlementTile tile) => !ManagementLocked && BuildingAt(tile) == null && !HasRegionalCenter(tile) && Region.TryClearVegetation(tile);
}
