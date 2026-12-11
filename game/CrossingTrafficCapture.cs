using Godot;
using System;
using System.IO;

namespace Tower.Game;

internal static class CrossingTrafficCapture
{
    internal static async void Start(Node root)
    {
        var tree=root.GetTree();
        try
        {
            if(DisplayServer.GetName()=="headless")throw new InvalidOperationException("Real graphics required.");
            string output=OS.GetEnvironment("TOWER_ART_CAPTURE");
            if(!Path.IsPathFullyQualified(output))throw new InvalidOperationException("Capture folder missing.");
            Directory.CreateDirectory(output);
            foreach(var bend in new[]{false,true})
            {
                var (session,anchor,_)=SettlementView.CrossingTrafficFixture(bend);
                var before=session.Fingerprint();
                var world=new SettlementView{Session=session};
                root.AddChild(world);world.SetProcess(false);
                world.UpdateRoadVehicles(.9);
                await Capture("ramp",anchor.Z-.28f,8f);
                world.UpdateRoadVehicles(6.6);
                await Capture("deck",anchor.Z+2f,14f);
                if(before!=session.Fingerprint())throw new InvalidOperationException("Capture modified fixture.");
                root.RemoveChild(world);world.QueueFree();

                async System.Threading.Tasks.Task Capture(string stage,float z,float zoom)
                {
                    world.PanCameraTo(new Vector3(anchor.X+.50f,0,z));
                    world.SetCameraZoom(zoom);
                    await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    using var img=root.GetViewport().GetTexture().GetImage();
                    if(img.IsEmpty()||img.GetWidth()!=1280||img.GetHeight()!=800||
                        img.SavePng(Path.Combine(output,$"{(bend?"bent":"straight")}-{stage}.png"))!=Error.Ok)
                        throw new InvalidOperationException("Expected native capture.");
                }
            }
            GD.Print("TOWER_CROSSING_TRAFFIC_REAL_RENDER_OK layouts=2 zooms=2");
            tree.Quit(0);
        }
        catch(Exception e){GD.PushError(e.ToString());tree.Quit(1);}
    }
}
