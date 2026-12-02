using System.Collections.ObjectModel;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Tower.Core;

public sealed record ResourceDefinition(string Id, string NameKey);
public sealed record MaterialAmount(string ResourceId, long Quantity);
public sealed record RecipeDefinition(string Id, string NameKey,
    IReadOnlyList<MaterialAmount> Inputs, IReadOnlyList<MaterialAmount> Outputs);

/// <summary>
/// A reversible v1 development schema, not the final gameplay catalog.
/// Validates explicit JSON, not an arbitrary file path. Runtime code uses the
/// embedded catalog; this parser is also reusable for internal validation.
/// Fingerprints are compatibility diagnostics, never proof of trusted play.
/// </summary>
public sealed class PrototypeContent
{
    public const int SchemaVersion = 1;
    public string RulesVersion { get; }
    public string ContentVersion { get; }
    public IReadOnlyDictionary<string, ResourceDefinition> Resources { get; }
    public IReadOnlyDictionary<string, RecipeDefinition> Recipes { get; }
    public string SourceSha256 { get; }

    private PrototypeContent(string rules, string version,
        SortedDictionary<string, ResourceDefinition> resources,
        SortedDictionary<string, RecipeDefinition> recipes, string digest)
    {
        RulesVersion = rules;
        ContentVersion = version;
        Resources = new ReadOnlyDictionary<string, ResourceDefinition>(resources);
        Recipes = new ReadOnlyDictionary<string, RecipeDefinition>(recipes);
        SourceSha256 = digest;
    }

    public static PrototypeContent LoadEmbedded()
    {
        using Stream stream = typeof(PrototypeContent).Assembly.GetManifestResourceStream(
            "Tower.Core.Content.bootstrap.json")
            ?? throw new InvalidOperationException("Embedded bootstrap catalog is missing.");
        using var reader = new StreamReader(stream, new UTF8Encoding(false, true));
        return Parse(reader.ReadToEnd());
    }

    public static PrototypeContent Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        // Technical input limit for this prototype validator, not a gameplay limit.
        if (json.Length > 1_000_000) throw new FormatException("Content document too large.");
        using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 16 });
        var root = Fields(doc.RootElement, "schemaVersion", "rulesVersion", "contentVersion", "resources", "recipes");
        if (root["schemaVersion"].ValueKind != JsonValueKind.Number ||
            !root["schemaVersion"].TryGetInt32(out int schema) || schema != SchemaVersion)
            throw new FormatException("Unsupported content schema.");
        string rules = Id(root["rulesVersion"]);
        string version = Id(root["contentVersion"]);
        var resources = new SortedDictionary<string, ResourceDefinition>(StringComparer.Ordinal);
        foreach (var item in Array(root["resources"]))
        {
            var f = Fields(item, "id", "nameKey");
            var definition = new ResourceDefinition(Id(f["id"]), Id(f["nameKey"]));
            if (!resources.TryAdd(definition.Id, definition))
                throw new FormatException("Duplicate resource ID: " + definition.Id);
        }
        var recipes = new SortedDictionary<string, RecipeDefinition>(StringComparer.Ordinal);
        foreach (var item in Array(root["recipes"]))
        {
            var f = Fields(item, "id", "nameKey", "inputs", "outputs");
            var definition = new RecipeDefinition(Id(f["id"]), Id(f["nameKey"]),
                Amounts(f["inputs"], resources), Amounts(f["outputs"], resources));
            if (!recipes.TryAdd(definition.Id, definition))
                throw new FormatException("Duplicate recipe ID: " + definition.Id);
        }

        // Normalize source line endings for cross-platform checkout compatibility.
        // This is a source fingerprint, not a canonical state hash or attestation.
        string normalized = json.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        string digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized))).ToLowerInvariant();
        return new PrototypeContent(rules, version, resources, recipes, digest);
    }

    private static IReadOnlyList<MaterialAmount> Amounts(JsonElement element,
        IReadOnlyDictionary<string, ResourceDefinition> resources)
    {
        var amounts = new SortedDictionary<string, MaterialAmount>(StringComparer.Ordinal);
        foreach (var item in Array(element))
        {
            var f = Fields(item, "resourceId", "quantity");
            string id = Id(f["resourceId"]);
            if (!resources.ContainsKey(id)) throw new FormatException("Unknown resource: " + id);
            if (f["quantity"].ValueKind != JsonValueKind.Number ||
                !f["quantity"].TryGetInt64(out long quantity) || quantity <= 0)
                throw new FormatException("Quantities must be positive integers.");
            if (!amounts.TryAdd(id, new MaterialAmount(id, quantity)))
                throw new FormatException("Duplicate material in recipe side: " + id);
        }
        if (amounts.Count == 0) throw new FormatException("Recipe inputs and outputs must be nonempty.");
        return System.Array.AsReadOnly(amounts.Values.ToArray());
    }

    private static string Id(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.String || !StableId.IsValid(element.GetString()))
            throw new FormatException("Invalid stable ID.");
        return element.GetString()!;
    }

    private static JsonElement.ArrayEnumerator Array(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Array) throw new FormatException("Expected array.");
        return element.EnumerateArray();
    }

    private static Dictionary<string, JsonElement> Fields(JsonElement element, params string[] names)
    {
        if (element.ValueKind != JsonValueKind.Object) throw new FormatException("Expected object.");
        var allowed = new HashSet<string>(names, StringComparer.Ordinal);
        var fields = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
        {
            if (!allowed.Contains(property.Name) || !fields.TryAdd(property.Name, property.Value))
                throw new FormatException("Unknown or duplicate field: " + property.Name);
        }
        if (fields.Count != allowed.Count) throw new FormatException("Missing required field.");
        return fields;
    }
}
