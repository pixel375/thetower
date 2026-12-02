namespace Tower.Core;

public enum ExpeditionPhase { Preparation, Active, Completed, Failed }
public sealed record ExpeditionEnemy(long Id, string TypeId, int Health, int Distance);

/// <summary>Fixed-tick battlefield simulation foundation. No tower targeting, XP,
/// reward issuance, player entitlement or persistence. ApplyDamage is a combat-reducer
/// seam for future tower attacks, not a player command or authority boundary.</summary>
public sealed class ExpeditionRun
{
    public const int TicksPerSecond = 10;
    public ExpeditionPlan Plan { get; }
    public int MaximumHealth { get; }
    public int Health { get; private set; }
    public int EncounterIndex { get; private set; }
    public int EncounterTick { get; private set; }
    public int Spawned { get; private set; }
    public int CompletedEncounters { get; private set; }
    public ExpeditionPhase Phase { get; private set; } = ExpeditionPhase.Preparation;
    public int Speed { get; private set; } = 1;
    public bool Auto { get; private set; }
    private bool finalBossDefeated;
    private long nextEnemyId = 1;
    private SimulationTicks clock = new(TicksPerSecond);
    private readonly List<ExpeditionEnemy> active = new();
    public IReadOnlyList<ExpeditionEnemy> ActiveEnemies => active.AsReadOnly();

    public ExpeditionRun(ExpeditionPlan plan, int maximumHealth = 100)
    {
        Plan = plan ?? throw new ArgumentNullException(nameof(plan));
        if (maximumHealth <= 0) throw new ArgumentOutOfRangeException(nameof(maximumHealth));
        Health = MaximumHealth = maximumHealth;
    }

    public IReadOnlyDictionary<string,int> WavePreview() =>
        new System.Collections.ObjectModel.ReadOnlyDictionary<string,int>(
            Phase is ExpeditionPhase.Completed or ExpeditionPhase.Failed
                ? new Dictionary<string,int>(StringComparer.Ordinal)
                : Plan.Encounters[EncounterIndex].Spawns.GroupBy(s => s.EnemyId, StringComparer.Ordinal)
                    .OrderBy(g => g.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal));

    public bool StartWave()
    {
        if (Phase != ExpeditionPhase.Preparation) return false;
        Phase = ExpeditionPhase.Active;
        EncounterTick = Spawned = 0;
        clock = new(TicksPerSecond);
        return true;
    }

    public void SetAuto(bool enabled) => Auto = enabled;
    public void SetSpeed(int speed)
    {
        if (speed is not (0 or 1 or 2 or 4)) throw new ArgumentOutOfRangeException(nameof(speed));
        Speed = speed;
    }

    public long AdvanceHost(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(elapsed));
        if (Phase != ExpeditionPhase.Active || Speed == 0) return 0;
        long budget = clock.Accumulate(elapsed, Speed);
        long executed = 0;
        while (executed < budget && Phase == ExpeditionPhase.Active)
        {
            AdvanceTick();
            executed++;
        }
        return executed;
    }

    public bool ApplyDamage(long id, int damage)
    {
        if (damage <= 0) throw new ArgumentOutOfRangeException(nameof(damage));
        if (Phase != ExpeditionPhase.Active || Speed == 0) return false;
        int index = active.FindIndex(e => e.Id == id);
        if (index < 0) return false;
        var enemy = active[index];
        if (damage >= enemy.Health)
        {
            if (Plan.Enemies[enemy.TypeId].FinalBoss) finalBossDefeated = true;
            active.RemoveAt(index);
        }
        else active[index] = enemy with { Health = enemy.Health - damage };
        // Completion is evaluated by the ordered tick, not an external damage callback.
        return true;
    }

    public static int BreachDamage(int health, int maximumHealth, int maximumDamage)
    {
        if (health <= 0 || maximumHealth < health || maximumDamage <= 0)
            throw new ArgumentOutOfRangeException(nameof(health));
        // Provisional rounding: ceil proportional damage, minimum one for living enemies.
        return (int)(((long)health * maximumDamage + maximumHealth - 1) / maximumHealth);
    }

    private void AdvanceTick()
    {
        var wave = Plan.Encounters[EncounterIndex];
        while (Spawned < wave.Spawns.Count && wave.Spawns[Spawned].Tick == EncounterTick)
        {
            var spawn = wave.Spawns[Spawned++];
            var def = Plan.Enemies[spawn.EnemyId];
            active.Add(new(nextEnemyId++, def.Id, def.Health, 0));
        }

        // Stable instance order. Movement and breach occur before future attack phase.
        for (int i = 0; i < active.Count;)
        {
            var enemy = active[i];
            var def = Plan.Enemies[enemy.TypeId];
            int distance = (int)Math.Min((long)Plan.Route.Length, (long)enemy.Distance + def.MovementPerTick);
            if (distance < Plan.Route.Length)
            {
                active[i++] = enemy with { Distance = distance };
                continue;
            }
            Health = Math.Max(0, Health - BreachDamage(enemy.Health, def.Health, def.MaximumBreachDamage));
            active.RemoveAt(i);
            if (Health == 0 || def.FinalBoss)
            {
                Phase = ExpeditionPhase.Failed;
                return;
            }
        }

        EncounterTick++;
        if (Spawned != wave.Spawns.Count || active.Count != 0) return;
        if (wave.Final && !finalBossDefeated)
        {
            Phase = ExpeditionPhase.Failed;
            return;
        }
        CompletedEncounters++;
        if (wave.Final)
        {
            Phase = ExpeditionPhase.Completed;
            return;
        }
        EncounterIndex++;
        Phase = ExpeditionPhase.Preparation;
        EncounterTick = Spawned = 0;
        // Automatic transitions preserve the current host-tick budget and fraction.
        if (Auto) Phase = ExpeditionPhase.Active;
        else clock = new(TicksPerSecond);
    }
}
