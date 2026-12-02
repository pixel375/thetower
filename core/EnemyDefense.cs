namespace Tower.Core;

public readonly record struct PhysicalHit(int HealthDamage, int ShieldDamage)
{
    public int TotalDamage => HealthDamage + ShieldDamage;
}

/// <summary>Initial physical-defense policy. Flat armor is applied before shield
/// absorption; minimum one mitigated damage for a positive hit. Shields never recharge.
/// Regeneration is periodic per enemy in active simulation ticks, not wall time.</summary>
public static class EnemyDefense
{
    public static PhysicalHit ResolvePhysical(int damage, int armor, int health, int shield)
    {
        if (damage <= 0 || armor < 0 || health <= 0 || shield < 0) throw new ArgumentOutOfRangeException();
        int remaining = Math.Max(1, damage - armor);
        int shieldDamage = Math.Min(shield, remaining);
        return new(Math.Min(health, remaining - shieldDamage), shieldDamage);
    }

    public static ExpeditionEnemy Regenerate(ExpeditionEnemy enemy, ExpeditionEnemyDefinition definition)
    {
        if (definition.RegenerationPerSecond == 0 || enemy.Health <= 0) return enemy;
        int tick = enemy.RegenerationTicks + 1;
        if (tick < ExpeditionRun.TicksPerSecond) return enemy with { RegenerationTicks = tick };
        return enemy with {
            Health = (int)Math.Min(definition.Health, (long)enemy.Health + definition.RegenerationPerSecond),
            RegenerationTicks = 0
        };
    }
}
