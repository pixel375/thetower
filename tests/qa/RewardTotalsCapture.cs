using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using Tower.Core;

namespace Tower.Game;

internal static class RewardTotalsCapture
{
    internal static async void Run(Main root)
    {
        try
        {
            TranslationServer.SetLocale("en");
            var resultEnemies=new ExpeditionEnemyDefinition[]{
                new("scout",1,100,1),new("final-guardian",1,100,1,true,0)};
            var resultWaves=new List<ExpeditionEncounter>();
            for(int i=0;i<10;i++)resultWaves.Add(new(false,new ScheduledEnemy[]{new(0,"scout")},completionCoins:10));
            resultWaves.Add(new(true,new ScheduledEnemy[]{new(0,"scout"),new(10,"final-guardian")}));
            var plan=new ExpeditionPlan(BattlefieldRoute.Starter,resultEnemies,resultWaves);
            string output=OS.GetEnvironment("TOWER_ART_CAPTURE");
            bool old=OS.GetEnvironment("TOWER_REWARD_CAPTURE_OLD")=="1";
            Directory.CreateDirectory(output);
            foreach(bool won in new[]{true,false})
            {
                var run=new ExpeditionRun(plan,previewRewards:true);
                var view=new ExpeditionView();
                view.ConfigureOwnedRun(run);
                root.AddChild(view);
                if(view.PlaceTower(new BattlefieldPoint(2000,4500))!=TowerPlacementResult.Allowed)
                    throw new Exception("Could not place the tower in synthetic match.");
                for(int i=0;i<(won?11:1);i++)
                {
                    if(!view.StartWave())throw new Exception("Failed to start synthetic wave.");
                    view.AdvancePreview(TimeSpan.FromSeconds(30));
                }
                if(!won && !run.Withdraw())throw new Exception("Failed to withdraw after first banked wave.");
                // Re-open the checkpoint through the normal ready path; never
                // apply payouts a second time just because the UI is built.
                root.RemoveChild(view);view.QueueFree();
                view=new ExpeditionView();
                view.ConfigureOwnedRun(run);
                root.AddChild(view);
                if(!view.ResultsVisible || run.Phase!=(won?ExpeditionPhase.Completed:ExpeditionPhase.Withdrawn))
                    throw new Exception("Did not open the expected result overlay.");
                foreach(var shape in new[]{new Vector2I(1280,800),new Vector2I(960,540)})
                {
                    root.GetWindow().Size=shape;
                    for(int i=0;i<5;i++)await root.ToSignal(root.GetTree(),SceneTree.SignalName.ProcessFrame);
                    await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    if(!old)
                    {
                        var group=view.FindChild("NamedRewardTotals",true,false) as Control;
                        if(group==null || !group.IsVisibleInTree())
                            throw new Exception("No visible grouped totals.");
                        string[] labels=won?new[]{"240 gold","70 XP","1 key","3 gems"}:
                            new[]{"20 gold","5 XP","0 keys","0 gems"};
                        var verifier=typeof(ExpeditionView).GetMethod("VerifyNamedRewardTotals",
                            System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                        if(!Equals(verifier?.Invoke(view,new object[]{labels,won?"coin,key,gem":"coin"}),true))
                            throw new Exception("Real reward groups did not match checked run credits.");
                        var pairRects=group.GetChildren().OfType<HFlowContainer>().Single()
                            .GetChildren().OfType<HBoxContainer>().Select(c=>c.GetGlobalRect()).ToArray();
                        var groupRect=group.GetGlobalRect().Grow(1);
                        if(pairRects.Length!=4 || pairRects.Any(r=>r.Size.X<=0 || !groupRect.Encloses(r)) ||
                            pairRects.SelectMany((r,i)=>pairRects.Skip(i+1).Select(other=>other.Intersects(r))).Any(x=>x))
                            throw new Exception("Reward groups overlap or exceed their container.");
                    }
                    using var image=root.GetViewport().GetTexture().GetImage();
                    if(image.SavePng(Path.Combine(output,(old?"before":"after")+"-"+(won?"victory":"withdraw")+"-"+shape.X+".png"))!=Error.Ok)
                        throw new Exception("Could not save rendered screenshot.");
                }
                root.RemoveChild(view);view.QueueFree();
            }
            GD.Print("TOWER_REWARD_TOTALS_CAPTURE_OK old="+old);
            root.GetTree().Quit(0);
        }
        catch(Exception ex){GD.PushError(ex.ToString());root.GetTree().Quit(1);}
    }
}
