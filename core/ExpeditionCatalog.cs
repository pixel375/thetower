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
    public const string LevelTwoVersion="l2t1-candidate-v1";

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

    private static IReadOnlyList<ExpeditionCatalogEntry> Build()
    {
        var entries=new List<ExpeditionCatalogEntry>();
        for(int level=1;level<=2;level++)
            for(int tier=1;tier<=TiersPerLevel;tier++)
            {
                ExpeditionPlan? plan=(level,tier) switch
                {
                    (1,1)=>ExpeditionPlan.Starter,
                    (1,2)=>ExpeditionPlan.StarterTierTwo,
                    (1,3)=>TierThree(),
                    (2,1)=>LevelTwoTierOne(),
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
    public static IReadOnlyList<ExpeditionCatalogEntry> Entries {get;}=Build();
    public static ExpeditionCatalogEntry? Find(ExpeditionIdentity id)=>Entries.FirstOrDefault(e=>e.Identity==id);

    public static ExpeditionPlan RestorePlan(ExpeditionIdentity id,string version)
    {
        if(id.Level==1 && id.Tier is 1 or 2)return StarterExpeditions.RestorePlan(id.Tier,version);
        var plan=Find(id)?.Plan;
        if(plan==null || plan.ContentVersion!=version)throw new FormatException("Invalid expedition identity or content version.");
        return plan;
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
