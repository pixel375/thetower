namespace Tower.Core;

public sealed record ExtractionDefinition(string Id, string ResourceId, int IntervalSeconds, IReadOnlyList<MaterialAmount> Costs, MaterialCategory? WarehouseCategory = null, long CapacityBonus = 0)
{
    public bool IsManufacturing => Id == SettlementManufacturing.WorkshopId;
    public bool IsExtraction => WarehouseCategory is null && !IsManufacturing;
}
public sealed record ExtractionBuilding(long Id, string TypeId, SettlementTile Tile, string DepositId, int ElapsedSeconds, long LifetimeOutput = 0, int PurchasedNodes = 0, ProductionMode Mode = ProductionMode.Continuous, long OrderUnits = 0);
public enum BuildResult { Allowed, NoSelection, InvalidTerrain, Occupied, NoEligibleDeposit, DepositLimit, PlayerLimit, InsufficientMaterials, HeadquartersLimit, StartingAccess }

/// <summary>Single-threaded, in-memory settlement prototype. Values are provisional, not durable save schema.
/// All ordinary construction and extraction mutate the same inventory and occupancy state.</summary>
public sealed class SettlementSession
{
    public const string RulesVersion = "settlement-industry-v5";
    public const int StartingExtractionLimit = 4;
    public const int StartingDepositLimit = 1;
    public StartingRegion Region { get; } = new();
    public SettlementInventory Inventory { get; private set; } = SettlementInventory.CreateNew();
    private readonly List<ExtractionBuilding> buildings = new();
    private long nextId = 1;
    public const int StartingWarehouseLimit = 1;
    public const int StartingWorkshopLimit = 1;
    public IReadOnlyList<ExtractionBuilding> Buildings => buildings.AsReadOnly();
    public int PlayerLevel => 1;
    public int HeadquartersLevel { get; private set; } = 1;
    public int MaximumUpgradeTier => SettlementProgression.MaximumTier(HeadquartersLevel);

    public static IReadOnlyList<ExtractionDefinition> Definitions { get; } = Array.AsReadOnly(new[]
    {
        new ExtractionDefinition("lumber", "wood", 2, Array.AsReadOnly(new MaterialAmount[] { new("wood", 2), new("stone", 1) })),
        new ExtractionDefinition("quarry", "stone", 2, Array.AsReadOnly(new MaterialAmount[] { new("wood", 2), new("stone", 1) })),
        new ExtractionDefinition("copper-mine", "copper", 4, Array.AsReadOnly(new MaterialAmount[] { new("wood", 2), new("stone", 2) })),
        new ExtractionDefinition("iron-mine", "iron", 4, Array.AsReadOnly(new MaterialAmount[] { new("wood", 2), new("stone", 2) })),
        new ExtractionDefinition("raw-warehouse", "", 0, Array.AsReadOnly(new MaterialAmount[] { new("wood", 4), new("stone", 2) }), MaterialCategory.Raw, 12),
        new ExtractionDefinition("crafted-warehouse", "", 0, Array.AsReadOnly(new MaterialAmount[] { new("wood", 4), new("stone", 2) }), MaterialCategory.Crafted, 8),
        new ExtractionDefinition(SettlementManufacturing.WorkshopId, "plank", SettlementManufacturing.RequiredWork, Array.AsReadOnly(new MaterialAmount[] { new("wood", 2), new("stone", 2) }))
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
            b.Tile.Z >= tile.Z && b.Tile.Z < tile.Z + depth) ? PlacementResult.Occupied : result;
    }

    private SettlementDeposit? EligibleDeposit(ExtractionDefinition def, SettlementTile tile)
    {
        foreach (var deposit in Region.Deposits)
            if (deposit.ResourceId == def.ResourceId &&
                Math.Abs((long)deposit.Tile.X - tile.X) + Math.Abs((long)deposit.Tile.Z - tile.Z) == 1)
                return deposit;
        return null;
    }

    public BuildResult CheckBuild(string typeId, SettlementTile tile)
    {
        var def = Definition(typeId);
        if (BuildingAt(tile) != null) return BuildResult.Occupied;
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
            if (buildings.Count(b => Definition(b.TypeId).IsExtraction) >= StartingExtractionLimit)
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
        long credited = 0;
        for (int i = 0; i < buildings.Count; i++)
        {
            var building = buildings[i];
            var def = Definition(building.TypeId);
            if (def.IsManufacturing)
            {
                // Only complete eligible whole batches; neither unavailable input nor
                // full output storage advances work or consumes materials.
                if (CheckManufacturing(building.Id) != ManufacturingStatus.Ready) continue;
                int work = building.ElapsedSeconds + SettlementManufacturing.WorkPerSecond(building.PurchasedNodes);
                if (work >= SettlementManufacturing.RequiredWork)
                {
                    var next = Inventory.TryBatch(SettlementManufacturing.Inputs, SettlementManufacturing.Outputs)!;
                    building = building with
                    {
                        LifetimeOutput = checked(building.LifetimeOutput + 1),
                        OrderUnits = building.Mode == ProductionMode.Quantity ? building.OrderUnits - 1 : building.OrderUnits
                    };
                    Inventory = next;
                    credited++;
                    work -= SettlementManufacturing.RequiredWork;
                    // Completed orders cannot bank spare work into a replacement order.
                    if (building.Mode == ProductionMode.Quantity && building.OrderUnits == 0) work = 0;
                }
                buildings[i] = building with { ElapsedSeconds = work };
                continue;
            }
            if (!def.IsExtraction) continue;
            int elapsed = building.ElapsedSeconds + 1;
            if (elapsed >= def.IntervalSeconds)
            {
                var stock = Inventory.Get(def.ResourceId);
                long remaining = Math.Max(0, stock.Capacity!.Value - stock.Quantity);
                long units = Math.Min(remaining, SettlementProgression.ExtractionOutput(building.PurchasedNodes));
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
        if (destinations.Count == 0 || destinations.Keys.Any(id => !buildings.Any(b => b.Id == id))) return null;
        var final = new List<ExtractionBuilding>(buildings.Count);
        var occupied = new HashSet<SettlementTile>();
        var deposits = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var b in buildings)
        {
            var tile = destinations.TryGetValue(b.Id, out var target) ? target : b.Tile;
            if (Region.CheckPlacement(tile, 1, 1) != PlacementResult.Allowed || !occupied.Add(tile)) return null;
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
            final.Add(b with { Tile = tile, DepositId = depositId });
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
        return invested.GroupBy(c => c.ResourceId, StringComparer.Ordinal)
            .Select(group => new MaterialAmount(group.Key, group.Sum(c => c.Quantity) / 2))
            .Where(c => c.Quantity > 0).OrderBy(c => c.ResourceId, StringComparer.Ordinal).ToArray();
    }

    public bool TryDemolish(long id)
    {
        int index = buildings.FindIndex(b => b.Id == id);
        if (index < 0) return false;
        var def = Definition(buildings[index].TypeId);
        var next = Inventory.RefundInvestedMaterials(DemolitionRefund(id));
        if (def.WarehouseCategory is MaterialCategory category)
            foreach (var stock in next.Materials.Values.Where(s => s.Category == category).ToArray())
                next = next.WithCapacity(stock.Id, checked(stock.Capacity!.Value - SettlementProgression.WarehouseBonus(def, buildings[index].PurchasedNodes)));
        if (!PreservesStartingAccess(next, buildings.Where(b => b.Id != id).Select(b => b.TypeId))) return false;
        buildings.RemoveAt(index);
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
        int index = buildings.FindIndex(b => b.Id == id);
        if (index < 0 || !Definition(buildings[index].TypeId).IsManufacturing ||
            !SettlementManufacturing.ValidOrder(mode, units)) return false;
        var b = buildings[index];
        if (b.Mode == mode && b.OrderUnits == units) return true;
        buildings[index] = b with { Mode = mode, OrderUnits = units, ElapsedSeconds = 0 };
        return true;
    }

    public ManufacturingStatus CheckManufacturing(long id)
    {
        var building = buildings.FirstOrDefault(b => b.Id == id);
        if (building is null || !Definition(building.TypeId).IsManufacturing)
            throw new ArgumentException("Unknown manufacturing instance.", nameof(id));
        var goal = SettlementManufacturing.CheckGoal(building.Mode, building.OrderUnits, Inventory.Get("plank").Quantity);
        if (goal != ManufacturingStatus.Ready) return goal;
        var status = SettlementManufacturing.CheckMaterials(Inventory);
        if (status != ManufacturingStatus.Ready) return status;
        var next = Inventory.TryBatch(SettlementManufacturing.Inputs, SettlementManufacturing.Outputs)!;
        return PreservesStartingAccess(next, buildings.Select(b => b.TypeId))
            ? ManufacturingStatus.Ready : ManufacturingStatus.StartingAccess;
    }

    public UpgradeResult CheckUpgrade(long id)
    {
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

    public UpgradeResult CheckHeadquartersUpgrade()
    {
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

    public bool TryClear(SettlementTile tile) => BuildingAt(tile) == null && Region.TryClearVegetation(tile);
}
