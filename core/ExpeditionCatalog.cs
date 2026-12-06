namespace Tower.Core;

/// <summary>Stable level plus tier identity, separate from HQ level and
/// content version. Candidate catalog only until owned progression and
/// persistence are connected; never a source of reward entitlement.</summary>
public readonly record struct ExpeditionIdentity(int Level,int Tier);

public sealed record ExpeditionCatalogEntry(ExpeditionIdentity Identity,int RequiredHeadquartersLevel,
    string EnvironmentId,ExpeditionPlan? Plan)
{
    public int OrdinaryWaves=>10*Identity.Tier;
    public int MiniBossEncounters=>Identity.Tier-1;
    public int TotalEncounters=>11*Identity.Tier;
    public bool ContentReady=>Plan!=null;
}

public static class ExpeditionCatalog
{
    public const string Version="expedition-catalog-v1";
    public const int TiersPerLevel=5;
    public const string TierThreeVersion="l1t3-candidate-v1";
    public const string TierFourVersion="l1t4-candidate-v1";
    public const string TierFiveVersion="l1t5-candidate-v1";
    public const string LevelTwoVersion="l2t1-candidate-v1";
    public const string LevelTwoTierTwoVersion="l2t2-candidate-v1";
    public const string LevelTwoTierThreeVersion="l2t3-candidate-v1";
    public const string LevelTwoTierFourVersion="l2t4-candidate-v1";
    public const string LevelTwoTierFiveVersion="l2t5-candidate-v1";

    // Explicit authoring, not a random or auto-scaled live wave generator.
    // L1T3 extends the known starter battlefield with a third set.
    private static ExpeditionPlan TierThree()
    {
        var source=ExpeditionPlan.StarterTierTwo;
        var encounters=source.Encounters.Take(21).ToList();
        encounters.Add(source.Encounters[10]);
        for(int wave=21;wave<=30;wave++)
        {
            var spawns=new List<ScheduledEnemy>();
            for(int i=0;i<3+wave;i++)
                spawns.Add(new(i*10+(i/6)*15,i%11==0?"winged-scout":
                    i%11==1?"swift-flier":i%3==2?"guard":"scout"));
            encounters.Add(new(false,spawns,completionCoins:5));
        }
        encounters.Add(source.Encounters[^1]);
        return new(source.Route,source.Enemies.Values,encounters,source.Obstacles,TierThreeVersion);
    }

    // Preserve every prior ordinary encounter, and replace only the prior
    // terminal encounter with a supported mini-boss. Later groups introduce
    // denser ground/air mixes and overlapping arrival times, not new mechanics.
    private static ExpeditionPlan ExtendStarter(ExpeditionPlan previous,int tier)
    {
        if(tier is not (4 or 5) || previous.OrdinaryWaveCount!=10*(tier-1))
            throw new ArgumentException("Unexpected starter extension.");
        var encounters=previous.Encounters.Take(previous.Encounters.Count-1).ToList();
        encounters.Add(new(false,new ScheduledEnemy[]{
            new(0,"guard"),new(0,"winged-scout"),new(12,"guard"),
            new(22,"mini-guardian"),new(30,"swift-flier"),
            new(45,"guard"),new(60,"scout")},miniBoss:true,completionCoins:5));
        for(int wave=10*(tier-1)+1;wave<=10*tier;wave++)
        {
            var spawns=new List<ScheduledEnemy>();
            for(int i=0;i<3+wave;i++)
            {
                int tick=tier==4?(i/2)*14+(i/8)*18:(i/3)*18+(i/9)*20;
                string enemy=(i%12) switch
                {
                    0 or 6=>"winged-scout",
                    1 or 9=>"swift-flier",
                    2 or 4 or 7 or 10=>"guard",
                    _=>"scout"
                };
                spawns.Add(new(tick,enemy));
            }
            encounters.Add(new(false,spawns,completionCoins:5));
        }
        encounters.Add(new(true,new ScheduledEnemy[]{
            new(0,"guard"),new(0,"winged-scout"),new(12,"swift-flier"),
            new(25,"final-guardian"),new(40,"guard"),new(40,"winged-scout"),
            new(60,"guard"),new(75,"swift-flier"),new(90,"scout")}));
        return new(previous.Route,previous.Enemies.Values,encounters,previous.Obstacles,
            tier==4?TierFourVersion:TierFiveVersion);
    }

    // L2T1 is a shorter independent higher-level challenge. Stronger,
    // slower enemies and a distinct fixed route, not every stat scaled up.
    private static ExpeditionPlan LevelTwoTierOne()
    {
        var route=new BattlefieldRoute(new BattlefieldPoint[]{
            new(0,11000),new(6000,11000),new(6000,4000),new(16000,4000),
            new(16000,10000),new(24000,10000)});
        var enemies=new ExpeditionEnemyDefinition[]{
            new("scout",20,350,5),
            new("guard",40,210,10,KillCoins:5,Armor:2,Shield:8),
            new("final-guardian",260,150,65,true,0,Armor:3,Shield:30,RegenerationPerSecond:1)};
        var encounters=new List<ExpeditionEncounter>();
        for(int wave=1;wave<=10;wave++)
        {
            var spawns=new List<ScheduledEnemy>();
            for(int i=0;i<3+wave;i++)
                spawns.Add(new(i*14+(i/5)*20,i%3==2||wave>=8&&i%3==1?"guard":"scout"));
            encounters.Add(new(false,spawns,completionCoins:5));
        }
        encounters.Add(new(true,new ScheduledEnemy[]{
            new(0,"guard"),new(18,"scout"),new(35,"final-guardian"),
            new(60,"guard"),new(80,"scout")}));
        return new(route,enemies,encounters,contentVersion:LevelTwoVersion);
    }

    // Rocky uplands use their own fixed schedule and stronger ground
    // formations. Introduce aerial threats from T2 onward without altering
    // the already-versioned ground-only L2T1 plan or its enemy definitions.
    private static ExpeditionPlan ExtendLevelTwo(ExpeditionPlan previous,int tier)
    {
        if(tier is <2 or >5 || previous.OrdinaryWaveCount!=10*(tier-1))
            throw new ArgumentException("Unexpected uplands extension.");
        var enemies=tier==2?previous.Enemies.Values.Concat(new ExpeditionEnemyDefinition[]{
            new("mini-guardian",150,190,35,KillCoins:16,Armor:2,Shield:18,MiniBoss:true),
            new("winged-scout",18,350,3,KillCoins:4,Movement:EnemyMovement.Flying),
            new("swift-flier",15,380,4,KillCoins:5,Movement:EnemyMovement.AdvancedFlying)
        }):previous.Enemies.Values;
        var encounters=previous.Encounters.Take(previous.Encounters.Count-1).ToList();
        encounters.Add(new(false,new ScheduledEnemy[]{
            new(0,"guard"),new(15,"scout"),new(30,"mini-guardian"),
            new(45,"winged-scout"),new(60,"guard"),new(80,"swift-flier"),
            new(100,"guard")},miniBoss:true,completionCoins:5));
        for(int wave=10*(tier-1)+1;wave<=10*tier;wave++)
        {
            var spawns=new List<ScheduledEnemy>();
            int groupSize=tier<=3?2:3;
            for(int i=0;i<3+wave;i++)
            {
                int tick=(i/groupSize)*(tier<=3?22:19)+(i/(groupSize*4))*20;
                string enemy=(i%12) switch
                {
                    0=>"winged-scout",
                    1 when tier>=3=>"swift-flier",
                    6 when tier>=4=>"winged-scout",
                    9=>"swift-flier",
                    2 or 3 or 5 or 8 or 10=>"guard",
                    _=>"scout"
                };
                spawns.Add(new(tick,enemy));
            }
            encounters.Add(new(false,spawns,completionCoins:5));
        }
        encounters.Add(new(true,new ScheduledEnemy[]{
            new(0,"guard"),new(0,"winged-scout"),new(18,"guard"),
            new(35,"final-guardian"),new(50,"swift-flier"),new(65,"guard"),
            new(80,"winged-scout"),new(100,"scout"),new(115,"guard")}));
        string version=tier switch
        {
            2=>LevelTwoTierTwoVersion,
            3=>LevelTwoTierThreeVersion,
            4=>LevelTwoTierFourVersion,
            5=>LevelTwoTierFiveVersion,
            _=>throw new ArgumentOutOfRangeException(nameof(tier))
        };
        return new(previous.Route,enemies,encounters,previous.Obstacles,version);
    }

    private static IReadOnlyList<ExpeditionCatalogEntry> Build()
    {
        var entries=new List<ExpeditionCatalogEntry>();
        var tierThree=TierThree();
        var tierFour=ExtendStarter(tierThree,4);
        var tierFive=ExtendStarter(tierFour,5);
        var uplandsOne=LevelTwoTierOne();
        var uplandsTwo=ExtendLevelTwo(uplandsOne,2);
        var uplandsThree=ExtendLevelTwo(uplandsTwo,3);
        var uplandsFour=ExtendLevelTwo(uplandsThree,4);
        var uplandsFive=ExtendLevelTwo(uplandsFour,5);
        for(int level=1;level<=2;level++)
            for(int tier=1;tier<=TiersPerLevel;tier++)
            {
                ExpeditionPlan? plan=(level,tier) switch
                {
                    (1,1)=>ExpeditionPlan.Starter,
                    (1,2)=>ExpeditionPlan.StarterTierTwo,
                    (1,3)=>tierThree,
                    (1,4)=>tierFour,
                    (1,5)=>tierFive,
                    (2,1)=>uplandsOne,
                    (2,2)=>uplandsTwo,
                    (2,3)=>uplandsThree,
                    (2,4)=>uplandsFour,
                    (2,5)=>uplandsFive,
                    _=>null
                };
                // Candidate HQ threshold, not finalized pacing.
                var entry=new ExpeditionCatalogEntry(new(level,tier),level==1?1:2,
                    level==1?"temperate-frontier":"rocky-uplands",plan);
                if(plan!=null && (plan.OrdinaryWaveCount!=entry.OrdinaryWaves ||
                    plan.Encounters.Count!=entry.TotalEncounters))
                    throw new InvalidOperationException("Catalog tier encounter mismatch.");
                entries.Add(entry);
            }
        return entries.AsReadOnly();
    }
    // Preserve original authored versions for active saves. Only new entry
    // selects the provisional economy revision; no change to reward receipts.
    private static readonly IReadOnlyList<ExpeditionCatalogEntry> LegacyEntries=Build();
    public const string EconomyRevisionSuffix="-economy-v2";
    public static IReadOnlyList<ExpeditionCatalogEntry> Entries {get;}=Array.AsReadOnly(LegacyEntries.Select(entry=>
    {
        if(entry.Plan is not { } plan || (entry.Identity.Level==1?entry.Identity.Tier<3:entry.Identity.Tier<2))return entry;
        return entry with {Plan=new ExpeditionPlan(plan.Route,plan.Enemies.Values,plan.Encounters,plan.Obstacles,
            plan.ContentVersion+EconomyRevisionSuffix,laterSetKillCoinPercent:60)};
    }).ToArray());
    public static ExpeditionCatalogEntry? Find(ExpeditionIdentity id)=>Entries.FirstOrDefault(e=>e.Identity==id);

    public static ExpeditionPlan RestorePlan(ExpeditionIdentity id,string version)
    {
        if(id.Level==1 && id.Tier is 1 or 2)return StarterExpeditions.RestorePlan(id.Tier,version);
        var plan=Find(id)?.Plan;
        if(plan!=null && plan.ContentVersion==version)return plan;
        var legacy=LegacyEntries.FirstOrDefault(e=>e.Identity==id)?.Plan;
        if(legacy!=null && legacy.ContentVersion==version)return legacy;
        throw new FormatException("Invalid expedition identity or content version.");
    }

    /// <summary>Pure candidate eligibility. Highest completed normal tier
    /// is per expedition level. No player level argument or preceding-level
    /// victory prerequisite. Never mutates progress or opens a live run.</summary>
    public static ExpeditionAccess Check(ExpeditionIdentity id,int headquartersLevel,
        IReadOnlyDictionary<int,int> highestVictories,bool active=false,bool commanderAssigned=false)
    {
        ArgumentNullException.ThrowIfNull(highestVictories);
        if(highestVictories.Any(p=>p.Value<0 || p.Value>TiersPerLevel ||
            Find(new(p.Key,1))==null))
            throw new ArgumentException("Invalid expedition progression.",nameof(highestVictories));
        var entry=Find(id);
        if(entry==null)return ExpeditionAccess.Unknown;
        if(active)return ExpeditionAccess.ActiveRun;
        if(!entry.ContentReady)return ExpeditionAccess.ContentPending;
        if(headquartersLevel<entry.RequiredHeadquartersLevel)return ExpeditionAccess.HeadquartersLevel;
        if(id.Tier>highestVictories.GetValueOrDefault(id.Level)+1)return ExpeditionAccess.PreviousVictory;
        return commanderAssigned?ExpeditionAccess.CommanderAssigned:ExpeditionAccess.Allowed;
    }
}
