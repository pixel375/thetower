namespace Tower.Core;

/// <summary>Local activity-policy preparation, not a save schema, checkpoint or reward service.
/// The caller must coordinate actual durable state and verify online ownership separately.</summary>
public enum ExpeditionActivity { None, Running, Suspended }

public sealed class CivilizationActivityPolicy
{
    private readonly Dictionary<Guid, ExpeditionActivity> activities;

    public CivilizationActivityPolicy(IEnumerable<KeyValuePair<Guid, ExpeditionActivity>> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        activities = new();
        foreach (var entry in entries)
        {
            if (entry.Key == Guid.Empty || !Enum.IsDefined(entry.Value) ||
                !activities.TryAdd(entry.Key, entry.Value))
                throw new ArgumentException("Invalid civilization activity entry.", nameof(entries));
        }
        if (activities.Values.Count(v => v == ExpeditionActivity.Running) > 1)
            throw new ArgumentException("Multiple running expeditions.", nameof(entries));
    }

    public ExpeditionActivity Get(Guid civilization)
        => activities.TryGetValue(civilization, out var activity)
            ? activity : throw new ArgumentException("Unknown civilization.", nameof(civilization));

    public bool HasRunning => activities.Values.Contains(ExpeditionActivity.Running);
    public bool CanSwitch => !HasRunning;

    public bool CanManage(Guid civilization)
    {
        var activity = Get(civilization);
        return !HasRunning && activity == ExpeditionActivity.None;
    }

    // Applies only to a participating loadout; other authoritative restrictions are external.
    public bool IsParticipatingLoadoutLocked(Guid civilization) => Get(civilization) != ExpeditionActivity.None;

    public CivilizationActivityPolicy Start(Guid civilization)
        => Change(civilization, ExpeditionActivity.None, ExpeditionActivity.Running, requireIdle: true);

    public CivilizationActivityPolicy Resume(Guid civilization)
        => Change(civilization, ExpeditionActivity.Suspended, ExpeditionActivity.Running, requireIdle: true);

    public CivilizationActivityPolicy Suspend(Guid civilization)
        => Change(civilization, ExpeditionActivity.Running, ExpeditionActivity.Suspended);

    public CivilizationActivityPolicy Complete(Guid civilization)
        => Change(civilization, ExpeditionActivity.Running, ExpeditionActivity.None);

    public CivilizationActivityPolicy Withdraw(Guid civilization)
    {
        var activity = Get(civilization);
        if (activity == ExpeditionActivity.None || (HasRunning && activity != ExpeditionActivity.Running))
            throw new InvalidOperationException("Cannot withdraw this expedition.");
        return Change(civilization, activity, ExpeditionActivity.None);
    }

    private CivilizationActivityPolicy Change(Guid civilization, ExpeditionActivity expected,
        ExpeditionActivity next, bool requireIdle = false)
    {
        if (Get(civilization) != expected || (requireIdle && HasRunning))
            throw new InvalidOperationException("Illegal activity transition.");
        var updated = new Dictionary<Guid, ExpeditionActivity>(activities) { [civilization] = next };
        return new CivilizationActivityPolicy(updated);
    }
}
