namespace Tower.Core;

public enum ExpeditionPhase { Preparation, Active, Completed, Failed, Withdrawn }
public sealed record ExpeditionEnemy(long Id, string TypeId, int Health, int Distance, int Shield = 0, int RegenerationTicks = 0, EnemyEffects Effects = default);

/// <summary>Fixed-tick battlefield preview. No permanent reward issuance, XP,
/// player entitlement or persistence. ApplyDamage remains a test reducer seam,
/// never a player-facing action or source of attributed kill coins. Test damage
/// bypasses defenses; tower attacks exclusively use the physical defense reducer.</summary>
public sealed partial class ExpeditionRun
{
    public const int TicksPerSecond = 10;
    public ExpeditionPlan Plan { get; }
    public HeadquartersCombatSnapshot Headquarters { get; }
    public int MaximumHealth => Headquarters.MaximumHealth;
    public int DamageFreeTicks { get; private set; }
    private int regenerationTicks;
    public int Health { get; private set; }
    public int EncounterIndex { get; private set; }
    public int EncounterTick { get; private set; }
    public int Spawned { get; private set; }
    public int CompletedEncounters { get; private set; }
    public ExpeditionPhase Phase { get; private set; } = ExpeditionPhase.Preparation;
    public bool IsTerminal => Phase is ExpeditionPhase.Completed or ExpeditionPhase.Failed or ExpeditionPhase.Withdrawn;
    public bool RewardPreviewEnabled { get; }
    public bool HasStarterCommander { get; }
    public bool CanPlaceCommander => HasStarterCommander && Phase==ExpeditionPhase.Preparation && CompletedEncounters==0 && !towers.Any(t=>t.TypeId==StarterCommander.Id);
    public PreviewRewards BankedRewards { get; private set; }
    public PreviewRewards AtRiskRewards { get; private set; }
    public PreviewRewards CompletionRewards { get; private set; }
    private bool earnedFinalBoss;
    private readonly List<PreviewWaveReceipt> waveReceipts=new();
    public IReadOnlyList<PreviewWaveReceipt> WaveReceipts=>waveReceipts.AsReadOnly();
    public int WaveCoinsEarned { get; private set; }
    public PreviewRewards PendingVictoryRewards => RewardPreviewEnabled && earnedFinalBoss && !IsTerminal
        ? ExpeditionRewardPreview.Victory(Headquarters):default;
    private readonly List<DamageFeedback> damageFeedback=new();
    public IReadOnlyList<DamageFeedback> RecentDamage=>damageFeedback.AsReadOnly();
    public int Speed { get; private set; } = 1;
    public bool Auto { get; private set; }
    public int Coins { get; private set; } = BattleTowerCatalog.PreviewStartingCoins;
    private readonly List<BattleTower> towers = new();
    private long nextTowerId = 1;
    private readonly List<TowerShot> recentShots = new();
    public IReadOnlyList<TowerShot> RecentShots => recentShots.AsReadOnly();
    private readonly HashSet<string> loadout;
    private readonly Dictionary<string, TowerTiers> unlockedTiers = new(StringComparer.Ordinal);
    public IReadOnlyList<BattleTower> Towers => towers.AsReadOnly();
    private bool finalBossDefeated;
    private long nextEnemyId = 1;
    private SimulationTicks clock = new(TicksPerSecond);
    // Presentation only: exact accumulator remainder, not saved gameplay state.
    public double RenderTickFraction => clock.FractionalUnits/(double)TimeSpan.TicksPerSecond;
    private readonly List<ExpeditionEnemy> active = new();
    public IReadOnlyList<ExpeditionEnemy> ActiveEnemies => active.AsReadOnly();

    public ExpeditionRun(ExpeditionPlan plan, int maximumHealth = 100, IEnumerable<string>? selectedLoadout = null,
        IReadOnlyDictionary<string, TowerTiers>? permanentTierSnapshot = null,
        HeadquartersCombatSnapshot? headquarters = null, bool previewRewards = false, bool starterCommander = false)
    {
        Plan = plan ?? throw new ArgumentNullException(nameof(plan));
        if (maximumHealth <= 0 || (headquarters != null && maximumHealth != 100))
            throw new ArgumentOutOfRangeException(nameof(maximumHealth));
        Headquarters = headquarters ?? HeadquartersCombatSnapshot.Legacy(maximumHealth);
        Health = MaximumHealth;
        RewardPreviewEnabled=previewRewards;
        HasStarterCommander=starterCommander;
        // A captured coin modifier must not invalidate the authored run coin bound.
        long maximumCoins=BattleTowerCatalog.PreviewStartingCoins;
        for(int encounterIndex=0;encounterIndex<Plan.Encounters.Count;encounterIndex++)
        {
            var encounter=Plan.Encounters[encounterIndex];
            if(RewardPreviewEnabled) maximumCoins+=encounter.CompletionCoins;
            if(maximumCoins>int.MaxValue) throw new ArgumentException("Captured completion rewards exceed run coin capacity.",nameof(headquarters));
            foreach(var spawn in encounter.Spawns)
            {
                maximumCoins += Headquarters.KillCoins(Plan.BaseKillCoinsAt(encounterIndex,spawn.EnemyId));
                if(maximumCoins>int.MaxValue) throw new ArgumentException("Captured reward modifiers exceed run coin capacity.",nameof(headquarters));
            }
        }
        loadout = new HashSet<string>(selectedLoadout ?? new[] { BattleTowerCatalog.Starter.Id }, StringComparer.Ordinal);
        if(loadout.Contains(StarterCommander.Id)) throw new ArgumentException("Commander is separate from ordinary loadout.");
        if(starterCommander) loadout.Add(StarterCommander.Id);
        if (loadout.Any(id => BattleTowerCatalog.Find(id) == null)) throw new ArgumentException("Unknown tower in preview loadout.");
        if (permanentTierSnapshot != null)
            foreach (var pair in permanentTierSnapshot)
            {
                if (!loadout.Contains(pair.Key) || pair.Key==StarterCommander.Id || !pair.Value.IsValidUnlock)
                    throw new ArgumentException("Invalid captured tower tier eligibility.", nameof(permanentTierSnapshot));
                unlockedTiers.Add(pair.Key, pair.Value);
            }
    }

    public TowerPlacementResult CheckPlacement(string typeId, BattlefieldPoint point)
    {
        if (IsTerminal) return TowerPlacementResult.RunEnded;
        var def = BattleTowerCatalog.Find(typeId);
        if (def == null) return TowerPlacementResult.UnknownTower;
        if (!loadout.Contains(typeId)) return TowerPlacementResult.NotInLoadout;
        if(typeId==StarterCommander.Id)
        {
            if(towers.Any(t=>t.TypeId==typeId)) return TowerPlacementResult.CommanderAlreadyPlaced;
            if(!CanPlaceCommander) return TowerPlacementResult.CommanderPlacementClosed;
        }
        int half = def.HalfWidth;
        if (point.X < half || point.X > 24000 - half || point.Z < half || point.Z > 16000 - half)
            return TowerPlacementResult.OutsideMap;
        if (BattleTowerCatalog.OverlapsRoute(Plan.Route, point, half) ||
            Plan.Obstacles.Any(o=>BattleTowerCatalog.Overlaps(point,half,o.Center,o.HalfWidth)) ||
            BattleTowerCatalog.Overlaps(point, half, Plan.Route.Points[0], 800) ||
            BattleTowerCatalog.Overlaps(point, half, Plan.Route.Points[^1], 1150))
            return TowerPlacementResult.PathOrObstacle;
        if (towers.Any(t => BattleTowerCatalog.Overlaps(point, half, t.Position, BattleTowerCatalog.Find(t.TypeId)!.HalfWidth)))
            return TowerPlacementResult.Occupied;
        return Coins < def.Cost ? TowerPlacementResult.InsufficientCoins : TowerPlacementResult.Allowed;
    }

    public TowerPlacementResult TryPlaceTower(string typeId, BattlefieldPoint point)
    {
        var result = CheckPlacement(typeId, point);
        if (result != TowerPlacementResult.Allowed) return result;
        var def = BattleTowerCatalog.Find(typeId)!;
        long id = nextTowerId;
        long following = checked(id + 1);
        towers.Add(new(id, typeId, point, def.Cost));
        nextTowerId = following;
        Coins -= def.Cost;
        return TowerPlacementResult.Allowed;
    }

    public bool HasTowerInLoadout(string typeId)=>loadout.Contains(typeId);

    public TowerTiers UnlockedTiers(string typeId) => unlockedTiers.GetValueOrDefault(typeId);

    public TowerUpgradeResult CheckTowerUpgrade(long id, int branch)
    {
        if (IsTerminal) return TowerUpgradeResult.RunEnded;
        var tower = towers.FirstOrDefault(t => t.Id == id);
        if (tower == null) return TowerUpgradeResult.UnknownTower;
        var result = TowerSpecialization.Check(tower.Tiers, UnlockedTiers(tower.TypeId), branch);
        if (result != TowerUpgradeResult.Allowed) return result;
        return Coins >= TowerSpecialization.PreviewCost(tower.Tiers.At(branch) + 1)
            ? TowerUpgradeResult.Allowed : TowerUpgradeResult.InsufficientCoins;
    }

    public TowerUpgradeResult TryUpgradeTower(long id, int branch)
    {
        var result = CheckTowerUpgrade(id, branch);
        if (result != TowerUpgradeResult.Allowed) return result;
        int index = towers.FindIndex(t => t.Id == id);
        var tower = towers[index];
        int next = tower.Tiers.At(branch) + 1;
        int cost = TowerSpecialization.PreviewCost(next);
        towers[index] = tower with { Tiers = tower.Tiers.With(branch, next),
            InvestedCoins = checked(tower.InvestedCoins + cost) };
        Coins -= cost;
        return TowerUpgradeResult.Allowed;
    }

    public bool TrySetTargetPriority(long id, TargetPriority priority)
    {
        if (IsTerminal || !Enum.IsDefined(priority)) return false;
        int index = towers.FindIndex(t => t.Id == id);
        if (index < 0) return false;
        towers[index] = towers[index] with { Priority = priority };
        return true;
    }

    public bool TrySellTower(long id)
    {
        if (IsTerminal) return false;
        int index = towers.FindIndex(t => t.Id == id);
        if (index < 0) return false;
        if(towers[index].TypeId==StarterCommander.Id) return false;
        // Refund uses the captured permanent HQ modifier, floor and no relocation.
        int next = checked(Coins + Headquarters.Refund(towers[index].InvestedCoins));
        towers.RemoveAt(index);
        Coins = next;
        return true;
    }

    public BattleTower? TowerAt(BattlefieldPoint point) => towers.FirstOrDefault(t =>
        BattleTowerCatalog.Overlaps(point, 0, t.Position, BattleTowerCatalog.Find(t.TypeId)!.HalfWidth));

    public IReadOnlyDictionary<string,int> WavePreview() =>
        new System.Collections.ObjectModel.ReadOnlyDictionary<string,int>(
            IsTerminal
                ? new Dictionary<string,int>(StringComparer.Ordinal)
                : Plan.Encounters[EncounterIndex].Spawns.GroupBy(s => s.EnemyId, StringComparer.Ordinal)
                    .OrderBy(g => g.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal));

    public bool StartWave()
    {
        if (Phase != ExpeditionPhase.Preparation) return false;
        Phase = ExpeditionPhase.Active;
        BeginRewardPreview();
        EncounterTick = Spawned = 0;
        clock = new(TicksPerSecond);
        return true;
    }

    private void BeginRewardPreview()
    {
        AtRiskRewards=RewardPreviewEnabled && !Plan.Encounters[EncounterIndex].Final
            ? ExpeditionRewardPreview.Wave(Headquarters):default;
    }

    private void RecordAttributedBossKill(ExpeditionEnemyDefinition definition)
    {
        if(definition.FinalBoss)
        {
            finalBossDefeated=true;
            earnedFinalBoss=true;
        }
        if(RewardPreviewEnabled && definition.MiniBoss)
            AtRiskRewards+=ExpeditionRewardPreview.MiniBoss(Headquarters);
    }

    private void Fail()
    {
        AtRiskRewards=default;
        Phase=ExpeditionPhase.Failed;
    }

    public bool Withdraw()
    {
        if(IsTerminal) return false;
        AtRiskRewards=default;
        Phase=ExpeditionPhase.Withdrawn;
        recentShots.Clear();
        damageFeedback.Clear();
        return true;
    }

    public void SetAuto(bool enabled) { if(!IsTerminal) Auto=enabled; }
    public void SetSpeed(int speed)
    {
        if (speed is not (0 or 1 or 2 or 4)) throw new ArgumentOutOfRangeException(nameof(speed));
        if(!IsTerminal) Speed = speed;
    }

    public long AdvanceHost(TimeSpan elapsed,Func<bool>? checkpointBoundary=null,Action? beforeTick=null)
    {
        if (elapsed < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(elapsed));
        if (Phase != ExpeditionPhase.Active || Speed == 0) return 0;
        recentShots.Clear();
        damageFeedback.Clear();
        long budget = clock.Accumulate(elapsed, Speed);
        long executed = 0;
        while (executed < budget && Phase == ExpeditionPhase.Active)
        {
            int before=CompletedEncounters;
            // Optional read-only presentation observer, before each actual tick.
            beforeTick?.Invoke();
            AdvanceTick();
            executed++;
            // The host can durably commit the exact transition before another
            // auto-wave tick. A failed write pauses rather than risking progress.
            if((CompletedEncounters!=before || IsTerminal) && checkpointBoundary!=null && !checkpointBoundary())
            {
                if(!IsTerminal) SetSpeed(0);
                break;
            }
        }
        return executed;
    }

    public bool ApplyDamage(long id, int damage)
    {
        if (damage <= 0) throw new ArgumentOutOfRangeException(nameof(damage));
        // The direct-damage reducer is a test seam only; it must not be usable
        // in reward-enabled simulations, even for ordinary kills.
        if (RewardPreviewEnabled || Phase != ExpeditionPhase.Active || Speed == 0) return false;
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

    // Status pulses are resolved before movement, after the scheduled regeneration tick.
    // Existing effects survive a sale; earned coins remain run-local, but a sold tower
    // no longer has a displayed instance to receive attribution.
    private void RecordDamage(ExpeditionEnemy enemy, ExpeditionEnemyDefinition def, int damage, bool pulse)
    {
        if(damage<=0) return;
        if(damageFeedback.Count==256) damageFeedback.RemoveAt(0);
        damageFeedback.Add(new(enemy.Id,BattlefieldGeometry.PositionAt(Plan.Route,def.Movement,enemy.Distance),damage,
            BattlefieldGeometry.EnemyHeight(def.Movement),pulse));
    }

    private bool ResolveStatusPulse(long enemyId, StatusEffect effect)
    {
        if (!effect.Active || effect.PulseTicks != 1) return false;
        int index=active.FindIndex(e=>e.Id==enemyId);
        if(index<0) return true;
        var enemy=active[index];
        var def=Plan.Enemies[enemy.TypeId];
        var hit=EnemyDefense.ResolvePhysical(effect.Magnitude,0,enemy.Health,enemy.Shield);
        RecordDamage(enemy,def,hit.TotalDamage,true);
        bool killed=hit.HealthDamage==enemy.Health;
        int earned=killed?Headquarters.KillCoins(Plan.BaseKillCoinsAt(EncounterIndex,def.Id)):0;
        int nextCoins=checked(Coins+earned);
        int source=towers.FindIndex(t=>t.Id==effect.SourceId);
        if(source>=0)
        {
            var tower=towers[source];
            towers[source]=tower with { DamageDealt=checked(tower.DamageDealt+hit.TotalDamage),
                Kills=checked(tower.Kills+(killed?1:0)), CoinsEarned=checked(tower.CoinsEarned+earned) };
        }
        if(killed)
        {
            RecordAttributedBossKill(def);
            active.RemoveAt(index);
        }
        else active[index]=enemy with {Health=enemy.Health-hit.HealthDamage,Shield=enemy.Shield-hit.ShieldDamage};
        Coins=nextCoins;
        return killed;
    }

    private void ResolveTowerAttacks()
    {
        for (int i = 0; i < towers.Count; i++)
        {
            var tower = towers[i];
            if (tower.CooldownTicks > 0)
            {
                tower = tower with { CooldownTicks = tower.CooldownTicks - 1 };
                towers[i] = tower;
                if (tower.CooldownTicks > 0) continue;
            }
            var stats = TowerCombat.Stats(tower.Tiers, Headquarters,tower.TypeId);
            var enemy = TowerCombat.SelectTarget(Plan.Route, tower.Position, stats.Range, tower.Priority, active, Plan, BattleTowerCatalog.Find(tower.TypeId)!);
            if (enemy == null) continue;
            var definition = Plan.Enemies[enemy.TypeId];
            var hit = EnemyDefense.ResolvePhysical(stats.Damage, definition.Armor, enemy.Health, enemy.Shield);
            int damage = hit.TotalDamage;
            RecordDamage(enemy,definition,damage,false);
            bool killed = hit.HealthDamage == enemy.Health;
            int earned = killed ? Headquarters.KillCoins(Plan.BaseKillCoinsAt(EncounterIndex,definition.Id)) : 0;
            int nextCoins = checked(Coins + earned);
            var nextTower = tower with {
                CooldownTicks = stats.IntervalTicks,
                DamageDealt = checked(tower.DamageDealt + damage),
                Kills = checked(tower.Kills + (killed ? 1 : 0)),
                CoinsEarned = checked(tower.CoinsEarned + earned)
            };
            int index = active.FindIndex(e => e.Id == enemy.Id);
            if (index < 0) throw new InvalidOperationException("Invalid ordered attack.");
            if (killed)
            {
                RecordAttributedBossKill(definition);
                active.RemoveAt(index);
            }
            else
            {
                var kind=BattleTowerCatalog.Find(tower.TypeId)!.Effect;
                var effects=enemy.Effects.Apply(kind,tower.Id,kind==StatusKind.Slow?30:2,30);
                active[index] = enemy with { Health = enemy.Health - hit.HealthDamage, Shield = enemy.Shield - hit.ShieldDamage, Effects=effects };
            }
            Coins = nextCoins;
            towers[i] = nextTower;
            // Bounded visual-only tail; discarding VFX never discards simulation work.
            if (recentShots.Count == 256) recentShots.RemoveAt(0);
            recentShots.Add(new(tower.Id, enemy.Id, tower.Position, BattlefieldGeometry.PositionAt(Plan.Route,definition.Movement,enemy.Distance), damage, killed, BattlefieldGeometry.EnemyHeight(definition.Movement)));
        }
    }

    private void AdvanceTick()
    {
        var wave = Plan.Encounters[EncounterIndex];
        while (Spawned < wave.Spawns.Count && wave.Spawns[Spawned].Tick == EncounterTick)
        {
            var spawn = wave.Spawns[Spawned++];
            var def = Plan.Enemies[spawn.EnemyId];
            active.Add(new(nextEnemyId++, def.Id, def.Health, 0, def.Shield));
        }

        bool damaged=false;
        // Stable instance order. Movement/breach first, then regeneration and attacks by tower id.
        for (int i = 0; i < active.Count;)
        {
            var enemy = active[i];
            var def = Plan.Enemies[enemy.TypeId];
            enemy = EnemyDefense.Regenerate(enemy, def);
            active[i]=enemy;
            if(ResolveStatusPulse(enemy.Id,enemy.Effects.Burn) || ResolveStatusPulse(enemy.Id,enemy.Effects.Poison)) continue;
            enemy=active[i];
            int movement=enemy.Effects.Movement(def.MovementPerTick);
            enemy=enemy with {Effects=enemy.Effects.Tick()};
            int routeLength=BattlefieldGeometry.TravelLength(Plan.Route,def.Movement);
            int distance = (int)Math.Min((long)routeLength, (long)enemy.Distance + movement);
            if (distance < routeLength)
            {
                active[i++] = enemy with { Distance = distance };
                continue;
            }
            Health = Math.Max(0, Health - BreachDamage(enemy.Health, def.Health, def.MaximumBreachDamage));
            damaged=true;
            DamageFreeTicks=regenerationTicks=0;
            active.RemoveAt(i);
            if (Health == 0 || def.FinalBoss)
            {
                Fail();
                return;
            }
        }

        // A damaging tick never heals. Complete the damage-free delay, then
        // credit full one-second active-tick pulses. Preparation/pause never
        // reach this function; fractional healing progress survives wave gaps.
        if(!damaged && Health<MaximumHealth && Headquarters.RegenerationPerSecond>0)
        {
            if(DamageFreeTicks<Headquarters.RegenerationDelayTicks) DamageFreeTicks++;
            else if(++regenerationTicks==TicksPerSecond)
            {
                Health=(int)Math.Min(MaximumHealth,(long)Health+Headquarters.RegenerationPerSecond);
                regenerationTicks=0;
            }
        }
        ResolveTowerAttacks();
        EncounterTick++;
        if (Spawned != wave.Spawns.Count || active.Count != 0) return;
        if (wave.Final && !finalBossDefeated)
        {
            Fail();
            return;
        }
        CompletedEncounters++;
        if (wave.Final)
        {
            // Final boss permanent loot is folded into the one completion
            // preview. Test-only ApplyDamage never earns the final payout.
            if(RewardPreviewEnabled && earnedFinalBoss)
                CompletionRewards=ExpeditionRewardPreview.Victory(Headquarters);
            AtRiskRewards=default;
            Phase = ExpeditionPhase.Completed;
            return;
        }
        if(RewardPreviewEnabled)
        {
            int nextCoins=checked(Coins+wave.CompletionCoins);
            int nextWaveCoins=checked(WaveCoinsEarned+wave.CompletionCoins);
            var nextBank=BankedRewards+AtRiskRewards;
            // A receipt is an in-memory diagnostic witness, not an issuance API.
            waveReceipts.Add(new(EncounterIndex,AtRiskRewards,wave.CompletionCoins));
            Coins=nextCoins;
            WaveCoinsEarned=nextWaveCoins;
            BankedRewards=nextBank;
        }
        AtRiskRewards=default;
        EncounterIndex++;
        Phase = ExpeditionPhase.Preparation;
        EncounterTick = Spawned = 0;
        // Automatic transitions preserve the current host-tick budget and fraction.
        if (Auto) { Phase = ExpeditionPhase.Active; BeginRewardPreview(); }
        else clock = new(TicksPerSecond);
    }
}
