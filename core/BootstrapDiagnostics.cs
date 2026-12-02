using System.Text.Json;

namespace Tower.Core;

/// <summary>Allowlisted bootstrap diagnostics. No free-form logs, paths, identity or save data.
/// The caller must obtain explicit consent; this method never writes or uploads anything.</summary>
public static class BootstrapDiagnostics
{
    public static string Create(bool consent)
    {
        if (!consent) throw new InvalidOperationException("Explicit diagnostic consent required.");
        var catalog = PrototypeContent.LoadEmbedded();
        var rng = new DeterministicRandom(0);
        return JsonSerializer.Serialize(new
        {
            schemaVersion = 1,
            gameVersion = "0.1.0-dev",
            scenario = "bootstrap-v1",
            rulesVersion = catalog.RulesVersion,
            contentVersion = catalog.ContentVersion,
            contentSha256 = catalog.SourceSha256,
            resourceCount = catalog.Resources.Count,
            recipeCount = catalog.Recipes.Count,
            rngAlgorithm = DeterministicRandom.AlgorithmId,
            rngProbe = rng.NextUInt64().ToString("x16", System.Globalization.CultureInfo.InvariantCulture)
        }, new JsonSerializerOptions { WriteIndented = true });
    }
}
