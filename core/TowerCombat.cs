namespace Tower.Core;

public enum TargetPriority { First, Last, Strongest, Weakest, Closest }

public readonly record struct TowerCombatStats(int Damage, int IntervalTicks, int Range);
public readonly record struct TowerShot(long TowerId, long EnemyId, BattlefieldPoint Origin, BattlefieldPoint Target, int Damage, bool Killed);

/// <summary>Provisional physical combat for the isolated starter preview.
/// Distances are integer millimetres; priorities resolve ties by stable enemy id.
/// No randomized attacks, obstacle LOS, armor, status or aerial mechanics yet.</summary>
public static class TowerCombat
{
    public static TowerCombatStats Stats(TowerTiers tiers)
    {
        if (!tiers.IsValidDeployment) throw new ArgumentException("Invalid deployment.");
        return new(4 + 2 * tiers.A, 8 - tiers.B, 3600 + 400 * tiers.C);
    }

    public static long SquaredDistance(BattlefieldPoint a, BattlefieldPoint b)
    {
        long dx = (long)a.X - b.X, dz = (long)a.Z - b.Z;
        return checked(dx * dx + dz * dz);
    }

    public static ExpeditionEnemy? SelectTarget(BattlefieldRoute route, BattlefieldPoint origin, int range,
        TargetPriority priority, IEnumerable<ExpeditionEnemy> enemies)
    {
        if (range <= 0 || !Enum.IsDefined(priority)) throw new ArgumentOutOfRangeException();
        long radiusSquared = (long)range * range;
        ExpeditionEnemy? best = null;
        long bestScore = long.MaxValue;
        foreach (var enemy in enemies)
        {
            if (enemy.Health <= 0) continue;
            long distance = SquaredDistance(origin, route.PositionAt(enemy.Distance));
            if (distance > radiusSquared) continue;
            long score = priority switch
            {
                TargetPriority.First => -enemy.Distance,
                TargetPriority.Last => enemy.Distance,
                TargetPriority.Strongest => -enemy.Health,
                TargetPriority.Weakest => enemy.Health,
                _ => distance
            };
            if (best == null || score < bestScore || (score == bestScore && enemy.Id < best.Id))
            {
                best = enemy;
                bestScore = score;
            }
        }
        return best;
    }
}
