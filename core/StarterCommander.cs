namespace Tower.Core;

public enum StarterCommanderRole { Available, Mining, Expedition }

/// <summary>One fixed entitlement per settlement, not an ordinary collectible.
/// No random generation, mod slots, transfer, fusion or disposal operations.
/// Provisional effects: mining extraction work +20%; free combat unit with
/// +2 base attack damage. Only the current assigned role can activate.</summary>
public static class StarterCommander
{
    public const string Id="starter-commander";
    public const int ModSlots=0;
    public const int MiningExtraWorkInterval=5;
    public const int CombatDamageBonus=2;
}
