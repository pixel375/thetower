namespace Tower.Core;

public enum TargetPriority { First, Last, Strongest, Weakest, Closest }

public readonly record struct TowerCombatStats(int Damage, int IntervalTicks, int Range);
public readonly record struct TowerShot(long TowerId, long EnemyId, BattlefieldPoint Origin, BattlefieldPoint Target, int Damage, bool Killed, int TargetHeight = 550);

/// <summary>Provisional physical combat for the isolated starter preview.
/// Distances are integer millimetres; priorities resolve ties by stable enemy id.
/// No randomized attacks; optional plan supplies physical eligibility.</summary>
public static class TowerCombat
{
    public static TowerCombatStats Stats(TowerTiers tiers, HeadquartersCombatSnapshot? headquarters = null,string? towerTypeId=null)
    {
        if (!tiers.IsValidDeployment) throw new ArgumentException("Invalid deployment.");
        bool mortar=towerTypeId==BattleTowerCatalog.MortarPreview.Id;
        int baseDamage=(mortar?10:towerTypeId==BattleTowerCatalog.Ballista.Id?8:towerTypeId==BattleTowerCatalog.Slowing.Id?2:towerTypeId==BattleTowerCatalog.AntiAir.Id?6:4)+2*tiers.A+(towerTypeId==StarterCommander.Id?StarterCommander.CombatDamageBonus:0), baseInterval=(mortar?12:8)-tiers.B;
        return new(headquarters==null?baseDamage:HeadquartersCombatSnapshot.ApplyAdditivePercent(baseDamage,headquarters.DamageBonusPercent),
            headquarters==null?baseInterval:headquarters.AttackInterval(baseInterval),(mortar||towerTypeId==BattleTowerCatalog.Ballista.Id||towerTypeId==BattleTowerCatalog.AntiAir.Id?4800:3600)+400*tiers.C);
    }

    public static long SquaredDistance(BattlefieldPoint a, BattlefieldPoint b)
    {
        long dx = (long)a.X - b.X, dz = (long)a.Z - b.Z;
        return checked(dx * dx + dz * dz);
    }

    public static ExpeditionEnemy? SelectTarget(BattlefieldRoute route, BattlefieldPoint origin, int range,
        TargetPriority priority, IEnumerable<ExpeditionEnemy> enemies, ExpeditionPlan? plan = null, BattleTowerDefinition? tower = null)
    {
        if (range <= 0 || !Enum.IsDefined(priority)) throw new ArgumentOutOfRangeException();
        long radiusSquared = (long)range * range;
        ExpeditionEnemy? best = null;
        long bestScore = long.MaxValue;
        foreach (var enemy in enemies)
        {
            if (enemy.Health <= 0) continue;
            var movement = plan == null ? EnemyMovement.Ground : plan.Enemies[enemy.TypeId].Movement;
            var target = BattlefieldGeometry.PositionAt(route,movement,enemy.Distance);
            if(tower != null && (movement == EnemyMovement.Ground ? !tower.TargetsGround : !tower.TargetsAir)) continue;
            long distance = SquaredDistance(origin, target);
            if (distance > radiusSquared) continue;
            if(plan != null && tower != null && !tower.Indirect && !BattlefieldGeometry.HasLineOfSight(origin,BattlefieldGeometry.TowerAttackHeight,target,BattlefieldGeometry.EnemyHeight(movement),plan.Obstacles)) continue;
            int remaining = BattlefieldGeometry.TravelLength(route,movement)-enemy.Distance;
            long score = priority switch
            {
                TargetPriority.First => remaining,
                TargetPriority.Last => -remaining,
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
