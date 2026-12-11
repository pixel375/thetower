using System;
using System.IO;
using Godot;
using Tower.Core;
namespace Tower.Game;

public static class BuildSiteCapture
{
    public static async void Run(Main main, SettlementView world, Button toggle,
        ScrollContainer scroll, Label status, Button clear)
    {
        var tree=main.GetTree();
        try
        {
            var dir=System.Environment.GetEnvironmentVariable("TOWER_ART_CAPTURE")!;
            Directory.CreateDirectory(dir);
            // Freeze idle production and autosave while frames and layouts settle.
            tree.Paused=true;
            await main.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
            toggle.EmitSignal(Button.SignalName.Pressed);
            world.SelectBuildType(SettlementView.RoadBuildType);
            world.SetCameraZoom(10);
            var before=world.Session.Fingerprint();
            foreach(var (name,tile) in new[]{
                ("tree",new SettlementTile(1,5)),("deposit",new SettlementTile(3,3)),
                ("rock",new SettlementTile(14,0)),("unowned",new SettlementTile(16,16))})
            {
                world.PanCameraTo(new Vector3(tile.X+.5f,0,tile.Z+.5f));
                world.InspectTile(tile);
                await main.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
                scroll.EnsureControlVisible(status);
                await main.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
                await main.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                var rect=status.GetGlobalRect();
                if(!scroll.IsVisibleInTree() || !status.IsVisibleInTree() || before!=world.Session.Fingerprint() ||
                    clear.IsVisibleInTree()!=(name=="tree"))
                    throw new InvalidOperationException($"Bad visible site {name}: scroll={scroll.IsVisibleInTree()} status={status.IsVisibleInTree()} clear={clear.IsVisibleInTree()} unchanged={before==world.Session.Fingerprint()} pose={status.Text}");
                if(main.GetViewport().GetTexture().GetImage().SavePng(Path.Combine(dir,name+".png"))!=Error.Ok)
                    throw new IOException($"Failed to save {name}");
                File.WriteAllText(Path.Combine(dir,name+".txt"),
                    $"{(int)rect.Position.Y}\n{status.Text}\n");
            }
            GD.Print("TOWER_NATIVE_BUILD_FEEDBACK_FRAMES_OK frames=4 save_unchanged=true");
            tree.Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());tree.Quit(1);}
    }
}
