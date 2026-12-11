using System;
using System.IO;
using Godot;
using Tower.Core;

namespace Tower.Game;

internal static class ResearchCapture
{
    internal static async void Run(Main main,SettlementView world,Control panel,OptionButton choices,Button buy)
    {
        try
        {
            var tree=main.GetTree();
            tree.Paused=true;
            var dir=OS.GetEnvironment("TOWER_ART_CAPTURE");
            Directory.CreateDirectory(dir);
            var session=world.Session;
            world.InspectTile(StartingRegion.TowerResearchOrigin);
            world.PanCameraTo(new Vector3(StartingRegion.TowerResearchOrigin.X+.5f,0,StartingRegion.TowerResearchOrigin.Z+.5f));
            world.SetCameraZoom(12);
            var cost=(RichTextLabel)panel.FindChild("ResearchCost",true,false);
            var details=(Label)panel.FindChild("ResearchDetails",true,false);
            var summary=(Label)panel.FindChild("ResearchSummary",true,false);
            async System.Threading.Tasks.Task Capture(string state)
            {
                var before=session.Fingerprint();
                foreach(var shape in new[]{new Vector2I(1280,800),new Vector2I(960,540)})
                {
                    main.GetWindow().Size=shape;
                    for(int i=0;i<6;i++)await main.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
                    await main.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    var bounds=main.GetViewport().GetVisibleRect();
                    if(!panel.Visible || !bounds.Encloses(choices.GetGlobalRect()) ||
                        !bounds.Encloses(buy.GetGlobalRect()) || !bounds.Encloses(summary.GetGlobalRect()) ||
                        cost.Visible && (cost.Size.Y<cost.GetContentHeight() || !bounds.Encloses(cost.GetGlobalRect())) ||
                        details.GetGlobalRect().Intersects(buy.GetGlobalRect()) || before!=session.Fingerprint())
                        throw new InvalidOperationException($"Research controls do not fit or changed the save: {state}, {shape}.");
                    using var image=main.GetViewport().GetTexture().GetImage();
                    if(image.SavePng(Path.Combine(dir,state+"-"+shape.X+".png"))!=Error.Ok)
                        throw new IOException("Native research capture failed.");
                }
            }
            if(!buy.Disabled || !cost.AccessibilityName.Contains("Gold 0/10") ||
                !choices.GetItemText(0).Contains("Needs materials") || summary.Text!="0/6 researched · 0 ready")
                throw new InvalidOperationException("Fresh survey is not truthful.");
            await Capture("short");
            world.SelectBuildType("lumber");world.InspectTile(new(4,3));
            if(world.BuildSelected()!=BuildResult.Allowed)throw new InvalidOperationException("Fixture lumber failed.");
            world.SelectBuildType("quarry");world.InspectTile(new(13,3));
            if(world.BuildSelected()!=BuildResult.Allowed)throw new InvalidOperationException("Fixture quarry failed.");
            for(int i=0;i<55;i++)world.AdvanceIndustrialSecond();
            world.SelectBuildType(null);
            var run=session.BeginStarterExpedition()??throw new InvalidOperationException("Fixture expedition refused.");
            if(!run.StartWave())throw new InvalidOperationException("Fixture wave refused.");
            run.AdvanceHost(TimeSpan.FromSeconds(30));
            if(!session.SyncExpeditionRewards() || !run.Withdraw() || !session.FinishExpedition())
                throw new InvalidOperationException("Fixture earned wave was not banked.");
            world.InspectTile(StartingRegion.TowerResearchOrigin);
            if(buy.Disabled || !choices.GetItemText(0).EndsWith(" · Ready") || cost.AccessibilityName.Contains("Gold 0/10"))
                throw new InvalidOperationException("Earned gold is not reflected in research readiness.");
            await Capture("ready");
            long gold=session.Inventory.Get("gold").Quantity;
            buy.EmitSignal(Button.SignalName.Pressed);
            if(session.StarterUnlocks.A!=1 || session.Inventory.Get("gold").Quantity!=gold-10 ||
                !buy.Disabled || cost.Visible || !details.Text.Contains("battle coins") ||
                !choices.GetItemText(0).EndsWith(" · Researched") || !summary.Text.StartsWith("1/6 researched"))
                throw new InvalidOperationException("Purchase and completion do not agree.");
            await Capture("done");
            GD.Print("TOWER_RESEARCH_PLANNING_CAPTURE_OK");
            tree.Quit(0);
        }
        catch(Exception ex){GD.PushError(ex.ToString());main.GetTree().Quit(1);}
    }
}
