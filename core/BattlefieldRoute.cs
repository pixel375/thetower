namespace Tower.Core;

public readonly record struct BattlefieldPoint(int X, int Z);

/// <summary>Integer millimetre path; rendering is separate from simulation.</summary>
public sealed class BattlefieldRoute
{
    private readonly BattlefieldPoint[] points;
    public IReadOnlyList<BattlefieldPoint> Points { get; }
    public int Length { get; }

    public BattlefieldRoute(IEnumerable<BattlefieldPoint> waypoints)
    {
        ArgumentNullException.ThrowIfNull(waypoints);
        points = waypoints.ToArray();
        if (points.Length < 2 || points.Length > 128 ||
            points.Any(p => p.X is < 0 or > 24000 || p.Z is < 0 or > 16000))
            throw new ArgumentException("Invalid battlefield waypoints.", nameof(waypoints));
        int length = 0;
        for (int i = 1; i < points.Length; i++)
        {
            int dx = points[i].X - points[i-1].X, dz = points[i].Z - points[i-1].Z;
            if ((dx == 0) == (dz == 0))
                throw new ArgumentException("Expected nonempty orthogonal segment.", nameof(waypoints));
            length = checked(length + Math.Abs(dx) + Math.Abs(dz));
        }
        Length = length;
        Points = Array.AsReadOnly(points);
    }

    public BattlefieldPoint PositionAt(int distance)
    {
        if (distance < 0 || distance > Length) throw new ArgumentOutOfRangeException(nameof(distance));
        for (int i = 1; i < points.Length; i++)
        {
            var a = points[i-1]; var b = points[i];
            int dx = b.X - a.X, dz = b.Z - a.Z;
            int length = Math.Abs(dx) + Math.Abs(dz);
            if (distance <= length)
                return new(a.X + Math.Sign(dx) * distance, a.Z + Math.Sign(dz) * distance);
            distance -= length;
        }
        return points[^1];
    }

    public static BattlefieldRoute Starter { get; } = new(new BattlefieldPoint[]
    {
        new(0,3000), new(8000,3000), new(8000,12000),
        new(18000,12000), new(18000,7000), new(24000,7000)
    });
}

public sealed record ExpeditionEnemyDefinition(string Id, int Health, int MovementPerTick, int MaximumBreachDamage, bool FinalBoss = false, int KillCoins = 2,
    int Armor = 0, int Shield = 0, int RegenerationPerSecond = 0, EnemyMovement Movement = EnemyMovement.Ground, bool MiniBoss = false)
{
    public bool IsBoss => FinalBoss || MiniBoss;
}
public readonly record struct ScheduledEnemy(int Tick, string EnemyId);
public sealed class ExpeditionEncounter
{
    public bool Final { get; }
    public bool MiniBoss { get; }
    public int CompletionCoins { get; }
    public IReadOnlyList<ScheduledEnemy> Spawns { get; }

    public ExpeditionEncounter(bool final, IEnumerable<ScheduledEnemy> spawns, bool miniBoss = false, int completionCoins = 0)
    {
        ArgumentNullException.ThrowIfNull(spawns);
        var copy = spawns.ToArray();
        if (copy.Length == 0 || copy.Length > 1000) throw new ArgumentException("Invalid spawn count.");
        int previous = -1;
        foreach (var spawn in copy)
        {
            StableId.Require(spawn.EnemyId, nameof(spawns));
            if (spawn.Tick < previous || spawn.Tick < 0 || spawn.Tick > 100000)
                throw new ArgumentException("Invalid spawn schedule.", nameof(spawns));
            previous = spawn.Tick;
        }
        if(final && miniBoss) throw new ArgumentException("A boss encounter cannot be both intermediate and final.");
        if(completionCoins<0 || (final && completionCoins!=0)) throw new ArgumentOutOfRangeException(nameof(completionCoins));
        Final = final;
        MiniBoss = miniBoss;
        CompletionCoins=completionCoins;
        Spawns = Array.AsReadOnly(copy);
    }
}

/// <summary>Starter level-one tier-one fixed content. Values are illustrative, not final balance.</summary>
public sealed class ExpeditionPlan
{
    public const string Version = "starter-expedition-v5";
    public const string AirVersion = "starter-expedition-v6-air";
    public string ContentVersion { get; }
    public BattlefieldRoute Route { get; }
    public IReadOnlyDictionary<string, ExpeditionEnemyDefinition> Enemies { get; }
    public IReadOnlyList<ExpeditionEncounter> Encounters { get; }
    public IReadOnlyList<BattlefieldObstacle> Obstacles { get; }
    public int OrdinaryWaveCount => Encounters.Count(e=>!e.Final && !e.MiniBoss);
    public int LaterSetKillCoinPercent { get; }

    // Keep enemy identity, visuals and statistics independent of encounter
    // income. The first ten waves and first boss retain original income.
    private static int ScaleKillCoins(int value,int encounterIndex,int percent)=>
        value==0 || encounterIndex<11?value:Math.Max(1,(int)((long)value*percent/100));
    public int BaseKillCoinsAt(int encounterIndex,string enemyId)
    {
        if(encounterIndex<0 || encounterIndex>=Encounters.Count)throw new ArgumentOutOfRangeException(nameof(encounterIndex));
        return ScaleKillCoins(Enemies[enemyId].KillCoins,encounterIndex,LaterSetKillCoinPercent);
    }

    public ExpeditionPlan(BattlefieldRoute route, IEnumerable<ExpeditionEnemyDefinition> enemies,
        IEnumerable<ExpeditionEncounter> encounters, IEnumerable<BattlefieldObstacle>? obstacles = null,string contentVersion=Version,
        int laterSetKillCoinPercent=100)
    {
        Route = route ?? throw new ArgumentNullException(nameof(route));
        ContentVersion=contentVersion;
        if(laterSetKillCoinPercent is <1 or >100)throw new ArgumentOutOfRangeException(nameof(laterSetKillCoinPercent));
        LaterSetKillCoinPercent=laterSetKillCoinPercent;
        var solids = (obstacles ?? Array.Empty<BattlefieldObstacle>()).ToArray();
        foreach(var o in solids)
            if(o.HalfWidth is <=0 or >4000 || o.Height is <=0 or >10000 ||
                o.Center.X < o.HalfWidth || o.Center.X > 24000-o.HalfWidth ||
                o.Center.Z < o.HalfWidth || o.Center.Z > 16000-o.HalfWidth ||
                BattleTowerCatalog.OverlapsRoute(route,o.Center,o.HalfWidth))
                throw new ArgumentException("Invalid obstacle footprint.",nameof(obstacles));
        Obstacles=Array.AsReadOnly(solids);
        var map = new Dictionary<string, ExpeditionEnemyDefinition>(StringComparer.Ordinal);
        foreach (var enemy in enemies)
        {
            StableId.Require(enemy.Id, nameof(enemies));
            if (enemy.Health <= 0 || enemy.MovementPerTick <= 0 || enemy.MaximumBreachDamage <= 0 || enemy.KillCoins < 0 || enemy.Armor < 0 || enemy.Shield < 0 || enemy.RegenerationPerSecond < 0 || !Enum.IsDefined(enemy.Movement) || (enemy.Movement==EnemyMovement.AdvancedFlying && route.Points[0]==route.Points[^1]) || (enemy.FinalBoss && (enemy.KillCoins != 0 || enemy.MiniBoss)) ||
                !map.TryAdd(enemy.Id, enemy)) throw new ArgumentException("Invalid enemy definition.");
        }
        var waves = encounters.ToArray();
        if (waves.Length < 11 || waves.Length > 55 || waves.Length % 11 != 0)
            throw new ArgumentException("Standard expeditions require sets of ten ordinary waves followed by a boss encounter.");
        // Even if every scheduled enemy is killed, run-local coins must fit in
        // their integer representation. Purchases and half-price refunds cannot
        // increase this upper bound. Reject invalid authored content before play.
        long maximumRunCoins = BattleTowerCatalog.PreviewStartingCoins;
        for (int i = 0; i < waves.Length; i++)
        {
            var wave = waves[i];
            bool boundary=i%11==10, final=i==waves.Length-1;
            if (wave.Final != final || wave.MiniBoss != (boundary && !final))
                throw new ArgumentException("Invalid standard boss encounter position.");
            maximumRunCoins += wave.CompletionCoins;
            if(maximumRunCoins>int.MaxValue) throw new ArgumentException("Encounter completion coins exceed run coin capacity.",nameof(encounters));
            int bosses = 0, miniBosses=0, ordinary = 0;
            foreach (var spawn in wave.Spawns)
            {
                if (!map.TryGetValue(spawn.EnemyId, out var definition)) throw new ArgumentException("Unknown enemy.");
                maximumRunCoins += ScaleKillCoins(definition.KillCoins,i,LaterSetKillCoinPercent);
                if (maximumRunCoins > int.MaxValue)
                    throw new ArgumentException("Encounter kill rewards exceed run coin capacity.", nameof(encounters));
                if (definition.FinalBoss) bosses++; else if(definition.MiniBoss) miniBosses++; else ordinary++;
            }
            if (ordinary == 0 || bosses != (wave.Final ? 1 : 0) || miniBosses != (wave.MiniBoss ? 1 : 0)) throw new ArgumentException("Invalid encounter composition.");
        }
        Enemies = new System.Collections.ObjectModel.ReadOnlyDictionary<string, ExpeditionEnemyDefinition>(map);
        Encounters = Array.AsReadOnly(waves);
    }

    public static ExpeditionPlan Starter { get; } = new(BattlefieldRoute.Starter, new ExpeditionEnemyDefinition[]
    {
        new("scout", 12, 450, 4), new("guard", 24, 250, 8, false, 4, Armor: 1, Shield: 6), new("final-guardian", 180, 180, 60, true, 0, Armor: 2, Shield: 20, RegenerationPerSecond: 1)
    }, StarterEncounters(), new BattlefieldObstacle[] { new(new(12000,6000),900,2200) });

    public static ExpeditionPlan LegacyStarterTierTwo { get; } = new(BattlefieldRoute.Starter,
        Starter.Enemies.Values.Append(new ExpeditionEnemyDefinition("mini-guardian",90,220,25,KillCoins:12,Armor:1,Shield:10,MiniBoss:true)),
        TierTwoEncounters(false),Starter.Obstacles);

    public static ExpeditionPlan StarterTierTwo { get; } = new(BattlefieldRoute.Starter,
        LegacyStarterTierTwo.Enemies.Values.Concat(new ExpeditionEnemyDefinition[]{
            new("winged-scout",12,400,2,KillCoins:3,Movement:EnemyMovement.Flying),
            new("swift-flier",10,420,3,KillCoins:4,Movement:EnemyMovement.AdvancedFlying)}),
        TierTwoEncounters(true),Starter.Obstacles,AirVersion);

    private static IEnumerable<ExpeditionEncounter> TierTwoEncounters(bool air)
    {
        foreach(var encounter in Starter.Encounters.Take(10)) yield return encounter;
        yield return new(false,new ScheduledEnemy[]{new(0,"guard"),new(20,"mini-guardian"),new(40,"scout"),new(60,"guard")},
            miniBoss:true,completionCoins:5);
        for(int wave=11;wave<=20;wave++)
        {
            var spawns=new List<ScheduledEnemy>();
            for(int i=0;i<3+wave;i++)
                spawns.Add(new(i*12,air && i==0?"winged-scout":air && i==1 && wave>=16 && wave%2==0?"swift-flier":i%3==2?"guard":"scout"));
            yield return new(false,spawns,completionCoins:5);
        }
        yield return Starter.Encounters[^1];
    }

    private static IEnumerable<ExpeditionEncounter> StarterEncounters()
    {
        for (int wave = 1; wave <= 10; wave++)
        {
            var spawns = new List<ScheduledEnemy>();
            for (int i = 0; i < 3 + wave; i++)
                spawns.Add(new(i * 12, wave >= 4 && i % 3 == 2 ? "guard" : "scout"));
            yield return new(false, spawns, completionCoins:5);
        }
        yield return new(true, new ScheduledEnemy[]
        {
            new(0,"guard"), new(10,"scout"), new(25,"final-guardian"), new(40,"guard"), new(60,"scout")
        });
    }
}
