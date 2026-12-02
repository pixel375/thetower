namespace Tower.Core;

public enum ExpeditionAccess { Allowed, Unknown, HeadquartersLevel, PreviousVictory, ContentPending, ActiveRun, CommanderAssigned }

/// <summary>Authored prototype entries. Access is HQ plus previous victory,
/// never an independent player-level gate. HQ threshold and encounters are
/// development data, not a finalized level/tier balance table.</summary>
public static class StarterExpeditions
{
    public const int RequiredHeadquartersLevel=1;
    public static ExpeditionAccess Check(int tier,int headquartersLevel,int highestVictory,bool active,bool commanderAssigned=false)
    {
        if(tier is <1 or >5) return ExpeditionAccess.Unknown;
        if(active) return ExpeditionAccess.ActiveRun;
        if(tier>2) return ExpeditionAccess.ContentPending;
        if(headquartersLevel<RequiredHeadquartersLevel) return ExpeditionAccess.HeadquartersLevel;
        if(tier>highestVictory+1) return ExpeditionAccess.PreviousVictory;
        return commanderAssigned?ExpeditionAccess.CommanderAssigned:ExpeditionAccess.Allowed;
    }

    public static ExpeditionPlan RestorePlan(int tier,string version)=> (tier,version) switch
    {
        (1,ExpeditionPlan.Version)=>ExpeditionPlan.Starter,
        (2,ExpeditionPlan.Version)=>ExpeditionPlan.LegacyStarterTierTwo,
        (2,ExpeditionPlan.AirVersion)=>ExpeditionPlan.StarterTierTwo,
        _=>throw new NotSupportedException("Unsupported saved expedition content.")
    };

    public static ExpeditionPlan Plan(int tier)=>tier switch
    {
        1=>ExpeditionPlan.Starter,
        2=>ExpeditionPlan.StarterTierTwo,
        _=>throw new ArgumentOutOfRangeException(nameof(tier))
    };
}
