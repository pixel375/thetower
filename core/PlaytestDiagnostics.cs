using System.Text.Json;

namespace Tower.Core;

/// <summary>Opt-in, allowlisted gameplay observations, never a save or reward
/// receipt. No filesystem paths, account/device identifiers or arbitrary logs.</summary>
public static class PlaytestDiagnostics
{
    public static string Create(bool consent, SettlementSession session, ExpeditionRun? lastRun=null,
        int lastTier=0, double framesPerSecond=0,int lastLevel=1)
    {
        if(!consent) throw new InvalidOperationException("Explicit diagnostic consent required.");
        ArgumentNullException.ThrowIfNull(session);
        var run=session.OwnedExpedition??lastRun;
        int tier=session.OwnedExpedition!=null?session.OwnedExpeditionTier:lastTier;
        int level=session.OwnedExpedition!=null?session.OwnedExpeditionLevel:lastLevel;
        return JsonSerializer.Serialize(new
        {
            schemaVersion=2,
            gameVersion="0.1.0-dev",
            rulesVersion=SettlementSession.RulesVersion,
            scenario="m04-playtest",
            settlement=new
            {
                playerLevel=session.PlayerLevel,
                headquartersLevel=session.HeadquartersLevel,
                experience=session.Experience, keys=session.Keys, gems=session.Gems,
                highestVictory=session.HighestStarterVictory,
                commanderRole=session.CommanderRole.ToString(),
                managementLocked=session.ManagementLocked,
                research=new {starter=session.StarterUnlocks,ballista=session.BallistaUnlocked,
                    slowing=session.SlowingUnlocked,antiAir=session.AntiAirUnlocked},
                materials=session.Inventory.Materials.Values.Select(x=>new {
                    id=x.Id,category=x.Category.ToString(),quantity=x.Quantity,capacity=x.Capacity}).ToArray(),
                buildings=session.Buildings.Select(x=>new {
                    type=x.TypeId,tileX=x.Tile.X,tileZ=x.Tile.Z,purchasedNodes=x.PurchasedNodes,
                    elapsedSeconds=x.ElapsedSeconds,lifetimeOutput=x.LifetimeOutput,mode=x.Mode.ToString(),orderUnits=x.OrderUnits}).ToArray()
            },
            expedition=run==null?null:new
            {
                scope=session.OwnedExpedition!=null?"current":"last-this-session",
                level,tier,contentVersion=run.Plan.ContentVersion,phase=run.Phase.ToString(),
                encounterIndex=run.EncounterIndex,encounterTick=run.EncounterTick,
                completedEncounters=run.CompletedEncounters,health=run.Health,maxHealth=run.MaximumHealth,
                coins=run.Coins,speed=run.Speed,auto=run.Auto,activeEnemies=run.ActiveEnemies.Count,
                banked=run.BankedRewards,atRisk=run.AtRiskRewards,completion=run.CompletionRewards,
                towers=run.Towers.Select(x=>new {
                    type=x.TypeId,x=x.Position.X,z=x.Position.Z,tiers=x.Tiers,
                    priority=x.Priority.ToString(),investedCoins=x.InvestedCoins,kills=x.Kills,
                    damageDealt=x.DamageDealt,coinsEarned=x.CoinsEarned}).ToArray()
            },
            performance=new { instantaneousFps=double.IsFinite(framesPerSecond)&&framesPerSecond>=0?framesPerSecond:0 }
        },new JsonSerializerOptions {WriteIndented=true,PropertyNamingPolicy=JsonNamingPolicy.CamelCase});
    }
}
