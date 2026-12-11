using Godot;
using System;
using System.IO;
using System.Linq;
using Tower.Core;

namespace Tower.Game;

internal static class TransportJoinCapture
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
            foreach(bool roadFirst in new[]{false,true})
            {
                var (session,anchor)=SettlementView.BridgeInspectionFixture(roadFirst);
                var landing=new SettlementTile(anchor.X,anchor.Z-1);
                var road=new[]{new SettlementTile(landing.X+1,landing.Z),new SettlementTile(landing.X-1,landing.Z)}
                    .First(t=>session.CheckRoad(t)==BuildResult.Allowed);
                var world=new SettlementView{Session=session};
                root.AddChild(world);world.SetProcess(false);
                if(roadFirst)
                {
                    world.SelectBuildType(SettlementView.RoadBuildType);world.InspectTile(road);
                    if(world.BuildSelected()!=BuildResult.Allowed)throw new InvalidOperationException("Could not pay for side road.");
                    world.SelectBuildType(null);world.InspectTile(anchor);
                    if(!world.RemoveSelectedRoad(anchor))throw new InvalidOperationException("Could not remove fixture span.");
                }
                string before=session.Fingerprint();
                world.SelectBuildType(roadFirst?SettlementView.BridgeBuildType:SettlementView.RoadBuildType);
                world.InspectTile(roadFirst?anchor:road);
                bool baseline=OS.GetEnvironment("TOWER_TRANSPORT_PREVIEW_BASELINE")=="1";
                bool showing=world.GetNodeOrNull<Node3D>("Transport join preview")?.Visible==true;
                if(showing==baseline || world.SelectedBuildResult!=BuildResult.Allowed)
                    throw new InvalidOperationException("Preview state incorrect.");
                world.PanCameraTo(new Vector3((landing.X+road.X+1)*.5f,0,landing.Z+.5f));
                foreach(float zoom in new[]{8f,14f})
                {
                    world.SetCameraZoom(zoom);
                    await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    using var img=root.GetViewport().GetTexture().GetImage();
                    if(img.IsEmpty() || img.GetWidth()!=1280 || img.GetHeight()!=800 ||
                        img.SavePng(Path.Combine(output,$"{roadFirst}-{zoom:F0}.png"))!=Error.Ok)
                        throw new InvalidOperationException("Expected actual native 1280x800 image.");
                }
                if(before!=session.Fingerprint())throw new InvalidOperationException("Capture changed settlement.");
                root.RemoveChild(world);world.QueueFree();
            }
            GD.Print("TOWER_TRANSPORT_JOIN_REAL_RENDER_OK orders=2 zooms=2");
            tree.Quit(0);
        }
        catch(Exception t){GD.PushError(t.ToString());tree.Quit(1);}
    }
}
