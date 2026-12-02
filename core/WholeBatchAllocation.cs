namespace Tower.Core;

/// <summary>Equal whole-batch demands for one recipe: allocate a proportional share
/// with deterministic rotating remainder priority. No reservation/consumption here.
/// General multi-recipe, multi-input allocation is a separate later requirement.</summary>
public static class WholeBatchAllocation
{
    public static IReadOnlyList<long> Select(IEnumerable<long> eligibleIds, long availableBatches, long lastServed)
    {
        ArgumentNullException.ThrowIfNull(eligibleIds);
        if (availableBatches < 0 || lastServed < 0) throw new ArgumentOutOfRangeException();
        var ids = eligibleIds.OrderBy(id => id).ToArray();
        if (ids.Any(id => id <= 0) || ids.Distinct().Count() != ids.Length)
            throw new ArgumentException("Invalid or duplicate facility id.", nameof(eligibleIds));
        return ids.Where(id => id > lastServed).Concat(ids.Where(id => id <= lastServed))
            .Take((int)Math.Min(availableBatches, ids.Length)).ToArray();
    }
}
