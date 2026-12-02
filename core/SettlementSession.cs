namespace Tower.Core;

public sealed record ExtractionDefinition(string Id, string ResourceId, int IntervalSeconds, IReadOnlyList<MaterialAmount> Costs);
public sealed record ExtractionBuilding(long Id, string TypeId, SettlementTile Tile, string DepositId, int ElapsedSeconds);
public enum BuildResult { Allowed, NoSelection, InvalidTerrain, Occupied, NoEligibleDeposit, DepositLimit, PlayerLimit, InsufficientMaterials }

/// <summary>Single-threaded, in-memory settlement prototype. Values are provisional, not durable save schema.
/// All ordinary construction and extraction mutate the same inventory and occupancy state.</summary>
public sealed class SettlementSession
{
    public const string RulesVersion = "settlement-extraction-v1";
    public const int StartingExtractionLimit = 4;
    public const int StartingDepositLimit = 1;
    public StartingRegion Region { get; } = new();
    public SettlementInventory Inventory { get; private set; } = SettlementInventory.CreateNew();
    private readonly List<ExtractionBuilding> buildings = new();
    public IReadOnlyList<ExtractionBuilding> Buildings => buildings.AsReadOnly();
    public int PlayerLevel => 1;
    public int HeadquartersLevel => 1;

    public static IReadOnlyList<ExtractionDefinition> Definitions { get; } = Array.AsReadOnly(new[]
    {
        new ExtractionDefinition("lumber", "wood", 2, Array.AsReadOnly(new MaterialAmount[] { new("wood", 2), new("stone", 1) })),
        new ExtractionDefinition("quarry", "stone", 2, Array.AsReadOnly(new MaterialAmount[] { new("wood", 2), new("stone", 1) })),
        new ExtractionDefinition("copper-mine", "copper", 4, Array.AsReadOnly(new MaterialAmount[] { new("wood", 2), new("stone", 2) })),
        new ExtractionDefinition("iron-mine", "iron", 4, Array.AsReadOnly(new MaterialAmount[] { new("wood", 2), new("stone", 2) }))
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
        var deposit = EligibleDeposit(def, tile);
        if (deposit is null) return BuildResult.NoEligibleDeposit;
        if (buildings.Count(b => b.DepositId == deposit.Value.Id) >= StartingDepositLimit) return BuildResult.DepositLimit;
        if (buildings.Count >= StartingExtractionLimit) return BuildResult.PlayerLimit;
        return Inventory.TryBatch(def.Costs, []) is null ? BuildResult.InsufficientMaterials : BuildResult.Allowed;
    }

    public BuildResult TryBuild(string typeId, SettlementTile tile)
    {
        var result = CheckBuild(typeId, tile);
        if (result != BuildResult.Allowed) return result;
        var definition = Definition(typeId);
        var deposit = EligibleDeposit(definition, tile)!.Value;
        var next = Inventory.TryBatch(definition.Costs, [])!;
        // There is no external effect or second thread between validation and commit.
        buildings.Add(new ExtractionBuilding(buildings.Count + 1L, typeId, tile, deposit.Id, 0));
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
            int elapsed = building.ElapsedSeconds + 1;
            if (elapsed >= def.IntervalSeconds)
            {
                var next = Inventory.TryBatch([], [new MaterialAmount(def.ResourceId, 1)]);
                if (next != null) { Inventory = next; credited++; }
                elapsed = 0;
            }
            buildings[i] = building with { ElapsedSeconds = elapsed };
        }
        return credited;
    }

    public bool TryClear(SettlementTile tile) => BuildingAt(tile) == null && Region.TryClearVegetation(tile);
}
