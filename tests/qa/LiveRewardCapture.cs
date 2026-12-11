using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using Tower.Core;

namespace Tower.Game;

internal static class LiveRewardCapture
{
    internal static async void Run(Main root)
    {
        try
        {
            TranslationServer.SetLocale("en");
            var enemies=new ExpeditionEnemyDefinition[]{new("scout",1,100,1),new("final-guardian",1,100,1,true,0)};
            var waves=new List<ExpeditionEncounter>();
            for(int i=0;i<10;i++)waves.Add(new(false,new ScheduledEnemy[]{new(0,"scout")},completionCoins:10));
            waves.Add(new(true,new ScheduledEnemy[]{new(0,"scout"),new(10,"final-guardian")}));
            var run=new ExpeditionRun(new ExpeditionPlan(BattlefieldRoute.Starter,enemies,waves),previewRewards:true);
            var view=new ExpeditionView();
            view.ConfigureOwnedRun(run);root.AddChild(view);
            if(view.PlaceTower(new BattlefieldPoint(2000,4500))!=TowerPlacementResult.Allowed || !view.StartWave())
                throw new Exception("Unable to start synthetic expedition.");
            view.AdvancePreview(TimeSpan.FromSeconds(30));
            if(!view.StartWave())throw new Exception("Unable to start second wave.");
            view.SetSpeed(0);
            if(run.BankedRewards!=new PreviewRewards(20,5,0,0) ||
                run.AtRiskRewards!=new PreviewRewards(20,5,0,0) ||
                !view.RewardSummaryText.Contains("Completed-wave coins: 10"))
                throw new Exception("The live wave did not populate both types of rewards.");
            var output=OS.GetEnvironment("TOWER_ART_CAPTURE");
            bool old=OS.GetEnvironment("TOWER_REWARD_CAPTURE_OLD")=="1";
            Directory.CreateDirectory(output);
            foreach(var shape in new[]{new Vector2I(1280,800),new Vector2I(960,540)})
            {
                root.GetWindow().Size=shape;
                for(int i=0;i<5;i++)await root.ToSignal(root.GetTree(),SceneTree.SignalName.ProcessFrame);
                await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                if(!old)
                {
                    var group=view.FindChild("ConnectedRewardBreakdown",true,false) as RichTextLabel;
                    if(group==null || !group.IsVisibleInTree() || group.GetParsedText().Replace("\uFFFC","").Replace("  "," ")!=view.RewardSummaryText ||
                        group.Size.Y<group.GetContentHeight() || group.GetGlobalRect().End.X>root.GetViewport().GetVisibleRect().End.X ||
                        !view.PersistentCombatControlsVisible)
                        throw new Exception($"Live ledger clipped or did not preserve reward values; layout {group?.Size} / {group?.GetContentHeight()}.");
                }
                using var image=root.GetViewport().GetTexture().GetImage();
                if(image.SavePng(Path.Combine(output,(old?"before":"after")+"-"+shape.X+".png"))!=Error.Ok)
                    throw new Exception("Could not save rendered screenshot.");
            }
            GD.Print("TOWER_LIVE_REWARD_CAPTURE_OK");
            root.GetTree().Quit(0);
        }
        catch(Exception ex){GD.PushError(ex.ToString());root.GetTree().Quit(1);}
    }
}
