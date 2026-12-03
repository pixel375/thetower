using System.Collections.ObjectModel;
using System.Text.Json;

namespace Tower.Core;

public enum MaterialCategory { Raw, Crafted, Expedition, Liquid }
public sealed record MaterialStock(string Id, MaterialCategory Category, long Quantity, long? Capacity);

/// <summary>Immutable ordinary settlement inventory. No currencies, collectible grants,
/// expedition receipts or persistence. Provisional starting values are embedded, not loose overrides.</summary>
public sealed class SettlementInventory
{
    private readonly SortedDictionary<string, MaterialStock> entries;
    public IReadOnlyDictionary<string, MaterialStock> Materials { get; }
    public string Version { get; }
    private SettlementInventory(string version, IEnumerable<MaterialStock> stocks)
    {
        Version = StableId.Require(version, nameof(version));
        entries = new(StringComparer.Ordinal);
        foreach (var stock in stocks)
        {
            if (!StableId.IsValid(stock.Id) || !Enum.IsDefined(stock.Category) || stock.Quantity < 0 ||
                stock.Capacity < 0 || (stock.Category == MaterialCategory.Expedition) != (stock.Capacity is null) ||
                !entries.TryAdd(stock.Id, stock))
                throw new ArgumentException("Invalid material stock.", nameof(stocks));
        }
        Materials = new ReadOnlyDictionary<string, MaterialStock>(entries);
    }

    public static SettlementInventory CreateNew()
    {
        using var stream = typeof(SettlementInventory).Assembly.GetManifestResourceStream("Tower.Core.Content.settlement-start.json")
            ?? throw new InvalidOperationException("Missing starting material manifest.");
        using var reader = new StreamReader(stream);
        return ParseStarting(reader.ReadToEnd());
    }

    public static SettlementInventory ParseStarting(string json)
    {
        using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 8 });
        var root = Fields(doc.RootElement, "version", "materials");
        var stocks = new List<MaterialStock>();
        foreach (var row in root["materials"].EnumerateArray())
        {
            var f = Fields(row, "id", "category", "stock", "capacity");
            var category = f["category"].GetString() switch
            {
                "raw" => MaterialCategory.Raw, "crafted" => MaterialCategory.Crafted,
                "expedition" => MaterialCategory.Expedition, "liquid" => MaterialCategory.Liquid, _ => throw new FormatException("Unknown category.")
            };
            long? capacity = f["capacity"].ValueKind == JsonValueKind.Null ? null : f["capacity"].GetInt64();
            long quantity = f["stock"].GetInt64();
            if (capacity is long limit && quantity > limit) throw new FormatException("Starting stock exceeds capacity.");
            if (category == MaterialCategory.Expedition && quantity != 0) throw new FormatException("No starting expedition material grant.");
            stocks.Add(new MaterialStock(f["id"].GetString() ?? "", category, quantity, capacity));
        }
        if (stocks.Count == 0) throw new FormatException("Empty starting inventory.");
        return new SettlementInventory(root["version"].GetString() ?? "", stocks);
    }

    private static Dictionary<string, JsonElement> Fields(JsonElement element, params string[] names)
    {
        if (element.ValueKind != JsonValueKind.Object) throw new FormatException("Expected object.");
        var fields = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var field in element.EnumerateObject())
            if (!names.Contains(field.Name, StringComparer.Ordinal) || !fields.TryAdd(field.Name, field.Value))
                throw new FormatException("Unknown or duplicate field.");
        if (fields.Count != names.Length) throw new FormatException("Missing field.");
        return fields;
    }

    public MaterialStock Get(string id) => entries.TryGetValue(id, out var stock)
        ? stock : throw new ArgumentException("Unknown material.", nameof(id));

    // Capacity is supplied by future building/upgrade logic. Reducing it never discards holdings.
    public SettlementInventory WithCapacity(string id, long capacity)
    {
        var stock = Get(id);
        if (capacity < 0 || stock.Category == MaterialCategory.Expedition)
            throw new ArgumentException("Invalid industrial capacity.");
        return new SettlementInventory(Version, entries.Values.Select(s => s.Id == id ? s with { Capacity = capacity } : s));
    }

    // Raw, crafted and liquid storage contributions are independent and per material.
    public SettlementInventory AddWarehouseCapacity(MaterialCategory category, long increment)
    {
        if (category is not (MaterialCategory.Raw or MaterialCategory.Crafted or MaterialCategory.Liquid) || increment <= 0)
            throw new ArgumentException("Invalid warehouse contribution.");
        return new SettlementInventory(Version, entries.Values.Select(s => s.Category == category
            ? s with { Capacity = checked(s.Capacity!.Value + increment) } : s));
    }

    // One atomic ordinary production/construction batch. No source of trusted rewards.
    // Return null for insufficient stock or blocked output; input state is unchanged.
    public SettlementInventory? TryBatch(IEnumerable<MaterialAmount> costs, IEnumerable<MaterialAmount> outputs)
    {
        var debit = ValidateAmounts(costs);
        var credit = ValidateAmounts(outputs);
        if (credit.Keys.Any(id => Get(id).Category == MaterialCategory.Expedition))
            throw new InvalidOperationException("Ordinary production cannot issue expedition materials.");
        var updated = new SortedDictionary<string, MaterialStock>(entries, StringComparer.Ordinal);
        foreach (var (id, amount) in debit)
        {
            var stock = updated[id];
            if (stock.Quantity < amount) return null;
            updated[id] = stock with { Quantity = stock.Quantity - amount };
        }
        foreach (var (id, amount) in credit)
        {
            var stock = updated[id];
            if (stock.Capacity is long capacity && (stock.Quantity > capacity || amount > capacity - stock.Quantity))
                return null;
            updated[id] = stock with { Quantity = checked(stock.Quantity + amount) };
        }
        return new SettlementInventory(Version, updated.Values);
    }

    // Only settlement demolition invokes this for a refund derived from a paid instance.
    // Preserve legitimate refunded material even if warehouse removal leaves stock over capacity.
    internal SettlementInventory RefundInvestedMaterials(IEnumerable<MaterialAmount> refunds)
    {
        var credit = ValidateAmounts(refunds);
        if (credit.Keys.Any(id => Get(id).Category == MaterialCategory.Expedition))
            throw new InvalidOperationException("Industrial refund cannot issue expedition materials.");
        return new SettlementInventory(Version, entries.Values.Select(s => credit.TryGetValue(s.Id, out long amount)
            ? s with { Quantity = checked(s.Quantity + amount) } : s));
    }

    // Internal, owned-session settlement only. Normal production cannot mint gold.
    internal SettlementInventory CreditExpeditionGold(long quantity)
    {
        if(quantity<0 || Get("gold").Category!=MaterialCategory.Expedition) throw new ArgumentException("Invalid expedition credit.");
        if(quantity==0) return this;
        return new SettlementInventory(Version,entries.Values.Select(s=>s.Id=="gold"
            ? s with {Quantity=checked(s.Quantity+quantity)}:s));
    }

    // Local save restoration only. Schema/category/capacity come from the
    // authored inventory and restored warehouses, never arbitrary save grants.
    internal SettlementInventory RestoreQuantities(IReadOnlyDictionary<string,long> quantities)
    {
        if(quantities.Count!=entries.Count || entries.Keys.Any(id=>!quantities.TryGetValue(id,out long value)||value<0))
            throw new FormatException("Invalid saved inventory quantities.");
        // Legitimate demolition can leave ordinary stock above capacity.
        return new SettlementInventory(Version,entries.Values.Select(s=>s with {Quantity=quantities[s.Id]}));
    }

    private SortedDictionary<string, long> ValidateAmounts(IEnumerable<MaterialAmount> amounts)
    {
        ArgumentNullException.ThrowIfNull(amounts);
        var result = new SortedDictionary<string, long>(StringComparer.Ordinal);
        foreach (var amount in amounts)
        {
            _ = Get(amount.ResourceId);
            if (amount.Quantity <= 0 || !result.TryAdd(amount.ResourceId, amount.Quantity))
                throw new ArgumentException("Invalid or duplicate material amount.");
        }
        return result;
    }
}
