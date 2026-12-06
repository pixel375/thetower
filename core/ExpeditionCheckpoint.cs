namespace Tower.Core;

public sealed record OwnedExpeditionCheckpoint(int Tier,int SettledWaveCount,bool SettledVictory,ExpeditionCheckpoint Run)
{
    public int Level {get;init;}=1;
}
public sealed record ExpeditionCheckpoint(string ContentVersion,ExpeditionPhase Phase,int Health,int EncounterIndex,
    int EncounterTick,int Spawned,int CompletedEncounters,int DamageFreeTicks,int RegenerationTicks,
    int Speed,bool Auto,int Coins,long NextTowerId,long NextEnemyId,long FractionalUnits,
    bool FinalBossDefeated,bool EarnedFinalBoss,PreviewRewards BankedRewards,PreviewRewards AtRiskRewards,
    PreviewRewards CompletionRewards,int WaveCoinsEarned,PreviewWaveReceipt[] Receipts,
    BattleTower[] Towers,ExpeditionEnemy[] Enemies);

public sealed partial class ExpeditionRun
{
    internal ExpeditionCheckpoint CaptureCheckpoint()=>new(Plan.ContentVersion,Phase,Health,EncounterIndex,
        EncounterTick,Spawned,CompletedEncounters,DamageFreeTicks,regenerationTicks,Speed,Auto,Coins,
        nextTowerId,nextEnemyId,clock.FractionalUnits,finalBossDefeated,earnedFinalBoss,BankedRewards,
        AtRiskRewards,CompletionRewards,WaveCoinsEarned,waveReceipts.ToArray(),towers.ToArray(),active.ToArray());

    // Restore only the authored owned starter loadout. Do not accept arbitrary
    // plans, HQ values, grant data or preview-only towers from disk.
    // Only the authored slowing tower is presently entitled to create effects.
    // An effect may retain attribution to a sold tower; IDs are never reused.
    private static bool ValidSavedEffects(EnemyEffects effects,ExpeditionRun run,long nextId)
    {
        if(effects.Burn!=default || effects.Poison!=default) return false;
        var slow=effects.Slow;
        if(slow==default) return true;
        if(!run.HasTowerInLoadout(BattleTowerCatalog.Slowing.Id) || slow.SourceId<1 || slow.SourceId>=nextId ||
            slow.Magnitude!=30 || slow.RemainingTicks is <1 or >30 || slow.PulseTicks is <1 or >TicksPerSecond) return false;
        var source=run.towers.FirstOrDefault(t=>t.Id==slow.SourceId);
        return source==null || source.TypeId==BattleTowerCatalog.Slowing.Id;
    }

    internal static ExpeditionRun RestoreCheckpoint(ExpeditionPlan plan,HeadquartersCombatSnapshot hq,
        TowerTiers research,ExpeditionCheckpoint c,IEnumerable<string> selectedLoadout)
    {
        ArgumentNullException.ThrowIfNull(c);
        if(c.ContentVersion!=plan.ContentVersion) throw new NotSupportedException("Unsupported expedition content.");
        var r=new ExpeditionRun(plan,selectedLoadout:selectedLoadout,permanentTierSnapshot:new Dictionary<string,TowerTiers>{{BattleTowerCatalog.Starter.Id,research}},
            headquarters:hq,previewRewards:true,starterCommander:true);
        if(!Enum.IsDefined(c.Phase) || c.Health<0 || c.Health>r.MaximumHealth ||
            (c.Health==0 && c.Phase!=ExpeditionPhase.Failed) ||
            c.EncounterIndex<0 || c.EncounterIndex>=plan.Encounters.Count || c.EncounterTick<0 ||
            c.CompletedEncounters!=(c.Phase==ExpeditionPhase.Completed?plan.Encounters.Count:c.EncounterIndex) ||
            c.DamageFreeTicks<0 || c.DamageFreeTicks>hq.RegenerationDelayTicks ||
            c.RegenerationTicks is <0 or >=TicksPerSecond || c.Speed is not (0 or 1 or 2 or 4) ||
            c.Coins<0 || c.NextTowerId<1 || c.NextEnemyId<1 ||
            c.Receipts==null || c.Towers==null || c.Enemies==null || c.Towers.Length>384 ||
            c.FinalBossDefeated!=c.EarnedFinalBoss)
            throw new FormatException("Invalid expedition checkpoint.");
        var encounter=plan.Encounters[c.EncounterIndex];
        if(c.Spawned<0 || c.Spawned>encounter.Spawns.Count ||
            (c.Phase==ExpeditionPhase.Preparation && (c.Spawned!=0 || c.EncounterTick!=0 || c.Enemies.Length!=0)) ||
            (c.Phase==ExpeditionPhase.Completed && (!encounter.Final || !c.EarnedFinalBoss || c.Enemies.Length!=0 || c.Spawned!=encounter.Spawns.Count)) ||
            (c.EarnedFinalBoss && !encounter.Final))
            throw new FormatException("Invalid encounter checkpoint.");
        long priorSpawns=plan.Encounters.Take(c.EncounterIndex).Sum(e=>(long)e.Spawns.Count);
        if(c.NextEnemyId!=priorSpawns+c.Spawned+1 || c.Enemies.Length>c.Spawned ||
            c.Receipts.Length!=c.EncounterIndex) throw new FormatException("Invalid encounter cursor.");
        var bank=default(PreviewRewards);
        int waveCoins=0;
        for(int i=0;i<c.Receipts.Length;i++)
        {
            var receipt=c.Receipts[i];var wave=plan.Encounters[i];
            var normal=ExpeditionRewardPreview.Wave(hq);
            if(receipt.EncounterIndex!=i || wave.Final || receipt.CompletionCoins!=wave.CompletionCoins ||
                (receipt.Rewards!=normal && (!wave.MiniBoss || receipt.Rewards!=normal+ExpeditionRewardPreview.MiniBoss(hq))))
                throw new FormatException("Invalid banked wave receipt.");
            bank+=receipt.Rewards;waveCoins=checked(waveCoins+receipt.CompletionCoins);
        }
        var victory=c.Phase==ExpeditionPhase.Completed?ExpeditionRewardPreview.Victory(hq):default;
        var risk=c.Phase==ExpeditionPhase.Active && !encounter.Final?ExpeditionRewardPreview.Wave(hq):default;
        if(c.BankedRewards!=bank || c.WaveCoinsEarned!=waveCoins || c.CompletionRewards!=victory ||
            (c.AtRiskRewards!=risk && (c.Phase!=ExpeditionPhase.Active || !encounter.MiniBoss ||
                c.AtRiskRewards!=risk+ExpeditionRewardPreview.MiniBoss(hq))))
            throw new FormatException("Invalid reward checkpoint.");
        long coinBound=BattleTowerCatalog.PreviewStartingCoins+waveCoins;
        for(int i=0;i<c.EncounterIndex;i++)
            foreach(var spawn in plan.Encounters[i].Spawns) coinBound+=hq.KillCoins(plan.BaseKillCoinsAt(i,spawn.EnemyId));
        foreach(var spawn in encounter.Spawns.Take(c.Spawned)) coinBound+=hq.KillCoins(plan.BaseKillCoinsAt(c.EncounterIndex,spawn.EnemyId));
        if(c.Coins>coinBound) throw new FormatException("Invalid coin balance.");
        r.Coins=int.MaxValue; // Geometry validation does not consume saved coins.
        long lastTower=0;
        foreach(var t in c.Towers)
        {
            if(t==null || t.Id<=lastTower || t.Id>=c.NextTowerId ||
                !r.HasTowerInLoadout(t.TypeId) ||
                !t.Tiers.IsValidDeployment || t.Tiers.A>r.UnlockedTiers(t.TypeId).A ||
                t.Tiers.B>r.UnlockedTiers(t.TypeId).B || t.Tiers.C>r.UnlockedTiers(t.TypeId).C ||
                !Enum.IsDefined(t.Priority) || t.CooldownTicks is <0 or >8 ||
                t.Kills<0 || t.DamageDealt<0 || t.CoinsEarned<0 ||
                r.CheckPlacement(t.TypeId,t.Position)!=TowerPlacementResult.Allowed)
                throw new FormatException("Invalid saved tower.");
            int invested=BattleTowerCatalog.Find(t.TypeId)!.Cost;
            for(int branch=0;branch<3;branch++)
                for(int tier=1;tier<=t.Tiers.At(branch);tier++) invested=checked(invested+TowerSpecialization.PreviewCost(tier));
            if(t.InvestedCoins!=invested) throw new FormatException("Invalid saved tower investment.");
            r.towers.Add(t);lastTower=t.Id;
        }
        long lastEnemy=priorSpawns;
        foreach(var e in c.Enemies)
        {
            if(e==null || e.Id<=lastEnemy || e.Id>=c.NextEnemyId ||
                !plan.Enemies.TryGetValue(e.TypeId,out var def) ||
                encounter.Spawns[(int)(e.Id-priorSpawns-1)].EnemyId!=e.TypeId ||
                e.Health<1 || e.Health>def.Health || e.Shield<0 || e.Shield>def.Shield ||
                e.Distance<0 || e.Distance>=BattlefieldGeometry.TravelLength(plan.Route,def.Movement) ||
                e.RegenerationTicks is <0 or >=TicksPerSecond || !ValidSavedEffects(e.Effects,r,c.NextTowerId))
                throw new FormatException("Invalid saved enemy.");
            r.active.Add(e);lastEnemy=e.Id;
        }
        r.Phase=c.Phase;r.Health=c.Health;r.EncounterIndex=c.EncounterIndex;
        r.EncounterTick=c.EncounterTick;r.Spawned=c.Spawned;r.CompletedEncounters=c.CompletedEncounters;
        r.DamageFreeTicks=c.DamageFreeTicks;r.regenerationTicks=c.RegenerationTicks;
        r.Speed=c.Speed;r.Auto=c.Auto;r.Coins=c.Coins;r.nextTowerId=c.NextTowerId;r.nextEnemyId=c.NextEnemyId;
        r.clock=new SimulationTicks(TicksPerSecond,c.FractionalUnits);
        r.finalBossDefeated=c.FinalBossDefeated;r.earnedFinalBoss=c.EarnedFinalBoss;
        r.BankedRewards=c.BankedRewards;r.AtRiskRewards=c.AtRiskRewards;r.CompletionRewards=c.CompletionRewards;
        r.WaveCoinsEarned=c.WaveCoinsEarned;r.waveReceipts.AddRange(c.Receipts);
        return r;
    }
}
