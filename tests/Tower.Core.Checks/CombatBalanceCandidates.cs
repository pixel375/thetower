using Tower.Core;

// Test-only candidate authoring. Do not register these plans in the live
// catalog or use their versions for a real save. The opening set, schedules,
// movement, geometry, wave income and permanent reward formulas are unchanged.
internal static class CombatBalanceCandidates
{
    public static ExpeditionPlan Build(ExpeditionPlan source,string profile)
    {
        if(profile=="baseline")return source;
        if(profile is not ("lower-coins" or "stronger-bosses" or "combined"))
            throw new ArgumentOutOfRangeException(nameof(profile));
        bool cut=profile is "lower-coins" or "combined";
        bool stronger=profile is "stronger-bosses" or "combined";
        var definitions=source.Enemies.Values.ToDictionary(e=>e.Id,StringComparer.Ordinal);
        var encounters=new List<ExpeditionEncounter>();
        for(int index=0;index<source.Encounters.Count;index++)
        {
            var wave=source.Encounters[index];
            if(index<11){encounters.Add(wave);continue;}
            var spawns=new List<ScheduledEnemy>();
            foreach(var spawn in wave.Spawns)
            {
                var enemy=source.Enemies[spawn.EnemyId];
                var adjusted=enemy with
                {
                    KillCoins=cut && enemy.KillCoins>0?Math.Max(1,checked(enemy.KillCoins*60)/100):enemy.KillCoins,
                    Health=stronger && enemy.IsBoss?checked((enemy.Health*150+99)/100):enemy.Health,
                    Shield=stronger && enemy.IsBoss?checked((enemy.Shield*125+99)/100):enemy.Shield
                };
                if(adjusted!=enemy)
                {
                    adjusted=adjusted with {Id="balance-later-"+enemy.Id};
                    definitions[adjusted.Id]=adjusted;
                }
                spawns.Add(spawn with {EnemyId=adjusted.Id});
            }
            encounters.Add(new(wave.Final,spawns,wave.MiniBoss,wave.CompletionCoins));
        }
        return new(source.Route,definitions.Values,encounters,source.Obstacles,
            source.ContentVersion+"-test-"+profile);
    }
}
