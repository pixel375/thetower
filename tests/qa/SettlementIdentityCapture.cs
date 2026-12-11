using System;
using System.IO;
using Godot;
namespace Tower.Game;

public static class SettlementIdentityCapture
{
    public static async void Run(Main main,Button menu,Button change,Label active,ConfirmationDialog dialog)
    {
        var tree=main.GetTree();
        try
        {
            var outDir=System.Environment.GetEnvironmentVariable("TOWER_ART_CAPTURE")!;
            Directory.CreateDirectory(outDir);
            tree.Paused=true;
            await main.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
            menu.EmitSignal(Button.SignalName.Pressed);
            await main.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
            if(!active.IsVisibleInTree() || !active.Text.Contains("River bends") || change.Disabled)
                throw new InvalidOperationException("No active playable river test settlement in menu.");
            await Snap("current");
            change.EmitSignal(Button.SignalName.Pressed);
            await main.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
            await main.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            await main.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
            var context=dialog.FindChild("CurrentSettlement",recursive:true,owned:false) as Label;
            if(!dialog.Visible || context?.Text!=active.Text || dialog.Size.X>690 || dialog.Size.Y>300 ||
                !new Rect2(Vector2.Zero,dialog.Size).HasPoint(context.Position))
                throw new InvalidOperationException($"Switch dialog invalid: {dialog.Size} {context?.Position}.");
            await Snap("switch");
            GD.Print("TOWER_SETTLEMENT_IDENTITY_NATIVE_FIT_OK");
            tree.Quit();
            async System.Threading.Tasks.Task Snap(string name)
            {
                await main.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                if(main.GetViewport().GetTexture().GetImage().SavePng(Path.Combine(outDir,name+".png"))!=Error.Ok)
                    throw new IOException($"Failed to save {name}");
            }
        }
        catch(Exception ex){GD.PushError(ex.ToString());tree.Quit(1);}
    }
}
