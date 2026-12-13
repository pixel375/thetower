using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Tower.Core;

namespace Tower.Game;

public partial class Main
{
    private async void RunFirstSessionQa(string mode, SettlementSession session, SettlementView world,
        Action<string> buyExtractor, Action<HeadquartersAttribute> buyCombat, Action enter,
        Func<ExpeditionView?> owned, Action buyResearch, Action buyHeadquarters, Action<string,bool> verifySettlementPanel,
        Action safeExit)
    {
        try
        {
            world.SetProcess(false);
            string output = OS.GetEnvironment("TOWER_FIRST_SESSION_QA_DIR");
            bool graphical = DisplayServer.GetName() != "headless";
            if(graphical)
            {
                Require(Path.IsPathFullyQualified(output) && Directory.Exists(output),"capture folder");
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            }
            if(mode=="existing")
            {
                Require(session.HeadquartersLevel==4 && session.Buildings.Any(x=>x.TypeId=="oil-pump") &&
                    session.Roads.Count==13,"existing Pass 14 oil save");
                var pump=session.Buildings.First(x=>x.TypeId=="oil-pump");
                world.InspectTile(pump.Tile);
                Require(world.ActivityIndicator(pump.Id)!=null,"existing pump has its activity presentation");
                GD.Print("TOWER_FIRST_SESSION_EXISTING_OK");
                safeExit();
                return;
            }
            if(mode=="post")
            {
                Require(session.OwnedExpedition==null && session.HighestStarterVictory==1 && session.Keys==1 &&
                    session.Gems==3 && session.StarterUnlocks.A==1 && Stock("gold")==230 &&
                    session.HeadquartersLevel==2 && session.Buildings.Any(b=>b.TypeId=="copper-mine"),
                    "spent gold and victory ledger survive another reopen");
                GD.Print("TOWER_FIRST_SESSION_POST_OK gold=230 key=1 gems=3 research=1 hq=2 copper=true");
                safeExit();
                return;
            }
            if(mode=="resume")
            {
                var finished=owned();
                Require(finished?.Run.Phase==ExpeditionPhase.Completed && finished.ResultsVisible,
                    "terminal results survive close and reopen");
                Require(session.SyncExpeditionRewards()==false && Stock("gold")==240 && session.Keys==1 &&
                    session.Gems==3 && session.HighestStarterVictory==1 &&
                    finished!.ResultProgressionText.Contains(Tr("expedition.rewards_saved").ToString()),"reopened receipt not duplicated");
                await Capture("results-reopened");
                finished!.ActivateResearchControl();
                Require(session.OwnedExpedition==null && world.WorldInteractionEnabled &&
                    world.SelectedManagement=="tower-research" && Stock("gold")==240,"reward shortcut returns to Research");
                await Capture("return-research");
                buyResearch();
                Require(session.StarterUnlocks.A==1 && Stock("gold")==230,"existing starter upgrade spends exactly ten earned gold");
                await Capture("reward-spent");
                buyHeadquarters();
                Require(session.HeadquartersLevel==2 && Stock("gold")==230,"earned XP qualifies for paid HQ upgrade");
                buyExtractor("copper-mine");
                for(int i=0;i<6;i++)world.AdvanceIndustrialSecond();
                var copper=session.Buildings.Single(b=>b.TypeId=="copper-mine");
                Require(Stock("copper")>0 && world.AimAtProductionFacility(copper,false),"paid copper mine produces at HQ2");
                verifySettlementPanel(copper.TypeId,world.ActivityIndicator(copper.Id)?.State==FacilityActivityState.Working);
                await Capture("copper-working");
                GD.Print("TOWER_FIRST_SESSION_RESUME_OK credited_once=true gold_before=240 gold_after=230 hq=2 copper=true");
                safeExit();
                return;
            }

            bool loss=mode=="loss";
            Require(session.Buildings.Count==0 && session.OwnedExpedition==null &&
                session.HeadquartersLevel==1 && Stock("gold")==0 && session.Experience==0,"ordinary fresh save");
            if(!loss)
            {
                buyExtractor("lumber");
                for(int i=0;i<9;i++)world.AdvanceIndustrialSecond();
                buyExtractor("quarry");
                foreach(var id in new[]{"lumber","quarry"})
                {
                    var facility=session.Buildings.Single(x=>x.TypeId==id);
                    world.AdvanceIndustrialSecond();
                    Require(world.AimAtProductionFacility(facility,false),"mouse inspection "+id);
                    verifySettlementPanel(id,world.ActivityIndicator(facility.Id)?.State==FacilityActivityState.Working);
                    Require(world.AimAtProductionFacility(facility,true),"reticle inspection "+id);
                }
                await Capture("first-production");
                for(int i=0;i<36;i++)world.AdvanceIndustrialSecond();
                Require(session.Buildings.All(x=>x.LifetimeOutput>0) &&
                    Stock("wood")>0 && Stock("stone")>0,"real production funds preparation");
                Require(session.Buildings.All(x=>world.ActivityIndicator(x.Id)?.State==FacilityActivityState.StorageFull),
                    "both starter facilities show waiting at full capacity");
                buyCombat(HeadquartersAttribute.TowerDamage);
                buyCombat(HeadquartersAttribute.TowerAttackSpeed);
                Require(session.CombatTiers.TowerDamage==1 && session.CombatTiers.TowerAttackSpeed==1 &&
                    Stock("gold")==0 && session.HighestStarterVictory==0,"paid HQ prep without grants");
                await Capture("settlement-prep");
            }

            enter();
            var battle=owned()??throw new InvalidOperationException("Entry control did not start preparation.");
            var run=battle.Run;
            battle.SetProcess(false);
            Require(run.Phase==ExpeditionPhase.Preparation && battle.WaveActionHint.Contains("Commander"),
                "open pre-wave state");
            await Capture(loss?"auto-preparation":"expedition-preparation");
            if(loss)
            {
                battle.SetAutoControl(true);
                Require(run.Auto && run.Phase==ExpeditionPhase.Preparation,"Auto waits for the first manual start");
                battle.ActivateStartControl();
                Require(run.Phase==ExpeditionPhase.Active,"first wave starts through button");
                for(int i=0;i<570 && !run.IsTerminal;i++)battle.AdvancePreview(TimeSpan.FromSeconds(1));
                Require(run.Phase==ExpeditionPhase.Failed && run.CompletedEncounters>0 && battle.ResultsVisible &&
                    Stock("gold")==run.BankedRewards.Resources && session.SyncExpeditionRewards()==false,
                    "auto advances and losing preserves only banked rewards");
                await Capture("expedition-loss");
                long earned=Stock("gold");
                battle.ActivateRetryControl();
                Require(owned()?.Run is { Phase:ExpeditionPhase.Preparation, Auto:true } retry && retry!=run &&
                    Stock("gold")==earned && session.HighestStarterVictory==0,"retry uses the same tier with a fresh run");
                GD.Print($"TOWER_FIRST_SESSION_LOSS_OK automatic=true banked={earned} retry=true");
                safeExit();
                return;
            }

            var positions=new BattlefieldPoint[]{new(2000,4500),new(4000,1500),new(6000,4500),new(6500,8500),
                new(9500,8500),new(9500,10500),new(12000,10500),new(14500,13500),new(16500,10500),
                new(19500,9500),new(19500,5500),new(22000,5500),new(22000,8500),new(10000,13500),new(4500,1500)};
            battle.ActivateTowerControl(true);
            Require(battle.ClickBattlefieldForQa(positions[0]),"free commander placed through mouse handler");
            int site=1;
            while(!run.IsTerminal)
            {
                int encounter=run.EncounterIndex;
                battle.ActivateTowerControl(false);
                while(run.Coins>=BattleTowerCatalog.Starter.Cost && site<positions.Length)
                    Require(battle.ClickBattlefieldForQa(positions[site++]),"paid starter placed through mouse handler");
                if(encounter==0)
                {
                    using var space=new InputEventKey {PhysicalKeycode=Key.Space,Pressed=true};
                    battle._UnhandledInput(space);
                }
                else battle.ActivateStartControl();
                Require(run.Phase==ExpeditionPhase.Active,"manual wave control");
                if(encounter==0)
                {
                    battle.AdvancePreview(TimeSpan.FromSeconds(1));
                    Require(run.Spawned>0,"first enemies visible in active wave");
                    await Capture("expedition-wave");
                }
                if(run.Plan.Encounters[encounter].Final)
                {
                    battle.AdvancePreview(TimeSpan.FromSeconds(2));
                    await Capture("expedition-boss");
                }
                battle.AdvancePreview(TimeSpan.FromSeconds(100));
                Require(run.Phase!=ExpeditionPhase.Active,"manual encounter resolves");
            }
            var total=run.BankedRewards+run.CompletionRewards;
            Require(run.Phase==ExpeditionPhase.Completed && run.CompletedEncounters==11 &&
                total.Resources==240 && Stock("gold")==total.Resources && session.Keys==total.Keys &&
                session.Gems==total.Gems && session.HighestStarterVictory==1 && !session.SyncExpeditionRewards(),
                "fresh native victory and exactly-once receipts");
            Require(battle.ResultsVisible && battle.ResultProgressionText.Contains("L1T2"),"next tier visible on results");
            await Capture("expedition-victory");
            GD.Print($"TOWER_FIRST_SESSION_WIN_OK fresh=true manual=true waves={run.CompletedEncounters} gold={total.Resources} keys={total.Keys} gems={total.Gems}");
            battle.ActivateSaveExitControl();
        }
        catch(Exception ex)
        {
            GD.PushError(ex.ToString());
            GetTree().Quit(1);
        }

        long Stock(string id)=>session.Inventory.Get(id).Quantity;
        static void Require(bool value,string reason)
        {
            if(!value)throw new InvalidOperationException("First session QA: "+reason);
        }
        async Task Capture(string name)
        {
            if(DisplayServer.GetName()=="headless")return;
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var image=GetViewport().GetTexture().GetImage();
            Require(image.SavePng(Path.Combine(OS.GetEnvironment("TOWER_FIRST_SESSION_QA_DIR"),name+".png"))==Error.Ok,name);
        }
    }
}
