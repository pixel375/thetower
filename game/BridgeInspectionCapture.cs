using Godot;
using System;
using System.IO;
using Tower.Core;

namespace Tower.Game;

internal static class BridgeInspectionCapture
{
    internal static async void Start(Node root)
    {
        var tree=root.GetTree();
        try
        {
            if(DisplayServer.GetName()=="headless")throw new InvalidOperationException("Real graphics required.");
            var output=OS.GetEnvironment("TOWER_ART_CAPTURE");
            bool baseline=OS.GetEnvironment("TOWER_BRIDGE_BASELINE")=="1";
            if(!Path.IsPathFullyQualified(output))throw new InvalidOperationException("Capture directory missing.");
            Directory.CreateDirectory(output);
            var (session,anchor)=SettlementView.BridgeInspectionFixture(true);
            var world=new SettlementView{Session=session};
            root.AddChild(world);world.SetProcess(false);
            var hash=session.Fingerprint();
            world.PanCameraTo(new Vector3(anchor.X+.5f,0,anchor.Z+2f));
            world.InspectTile(new SettlementTile(anchor.X,anchor.Z+1));
            if(!world.SelectedBridge || world.IsHydroContext()!=baseline ||
               world.SelectionOutlineVisible!=baseline)
                throw new InvalidOperationException("Wrong installed bridge inspection state.");
            foreach(float zoom in new[]{8f,14f})
            {
                world.SetCameraZoom(zoom);
                await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var image=root.GetViewport().GetTexture().GetImage();
                if(image.IsEmpty() || image.GetWidth()!=1280 || image.GetHeight()!=800 ||
                    image.SavePng(Path.Combine(output,$"bridge-{zoom:F0}.png"))!=Error.Ok)
                    throw new InvalidOperationException("Expected a native 1280x800 render.");
                GD.Print($"TOWER_BRIDGE_INSPECT_RENDER_SHOT zoom={zoom:F0} anchor={anchor.X},{anchor.Z}");
            }
            if(session.Fingerprint()!=hash)throw new InvalidOperationException("Inspection altered settlement state.");
            GD.Print("TOWER_BRIDGE_INSPECT_REAL_RENDER_OK zooms=2 synthetic=true");
            tree.Quit(0);
        }
        catch(Exception ex){GD.PushError(ex.ToString());tree.Quit(1);}
    }
}
