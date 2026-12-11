using Godot;
using System;
using System.IO;
using Tower.Core;

namespace Tower.Game;

internal static class OwnedGridCapture
{
    internal static async void Run(Main root)
    {
        try
        {
            string dir=OS.GetEnvironment("TOWER_ART_CAPTURE");
            Directory.CreateDirectory(dir);
            foreach(bool bends in new[]{false,true})
            {
                var (session,bridge)=SettlementView.BridgeInspectionFixture(bends);
                var view=new SettlementView{Session=session};
                root.AddChild(view);view.SetProcess(false);
                var northEast=new Vector3(16,0,2);
                var dryBank=new Vector3(bridge.X+.5f,0,bridge.Z+1);
                foreach(var (name,focus) in new[]{("plot",northEast),("river",dryBank)})
                {
                    view.PanCameraTo(focus);view.SetCameraZoom(8);
                    for(int i=0;i<5;i++)
                        await root.ToSignal(root.GetTree(),SceneTree.SignalName.ProcessFrame);
                    await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    using var image=root.GetViewport().GetTexture().GetImage();
                    if(image.SavePng(Path.Combine(dir,(bends?"bent":"straight")+"-"+name+".png"))!=Error.Ok)
                        throw new Exception("Could not write stock grid frame.");
                }
                root.RemoveChild(view);view.QueueFree();
            }
            GD.Print("TOWER_OWNED_GRID_REAL_RENDER_OK");
            root.GetTree().Quit(0);
        }
        catch(Exception ex){GD.PushError(ex.ToString());root.GetTree().Quit(1);}
    }
}
