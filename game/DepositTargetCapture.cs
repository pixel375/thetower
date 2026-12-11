using Godot;
using System;
using System.IO;
using System.Linq;
using Tower.Core;

namespace Tower.Game;

internal static class DepositTargetCapture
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
            bool baseline=OS.GetEnvironment("TOWER_DEPOSIT_BASELINE")=="1";
            var session=new SettlementSession(expandedWorld:true,riverFrontier:true,riverBends:true);
            var fingerprint=session.Fingerprint();
            var world=new SettlementView{Session=session};
            root.AddChild(world);
            world.SetProcess(false);
            if(world.LoadedDepositArtKindCount!=4)throw new InvalidOperationException("Expected all original bundled reliefs.");
            var camera=root.GetViewport().GetCamera3D();
            foreach(var (id,local) in new[]{("iron",new Vector3(.034339f,.509609f,-.253960f)),
                                          ("oil",new Vector3(-.358584f,.243024f,.040404f))})
            {
                var d=session.Region.PreviewDeposits.First(t=>t.ResourceId==id);
                var center=new Vector3(d.Tile.X+.5f,0,d.Tile.Z+.5f);
                world.PanCameraTo(center);
                foreach(float zoom in new[]{8f,14f})
                {
                    world.SetCameraZoom(zoom);
                    var pixel=camera.UnprojectPosition(center+local);
                    using var press=new InputEventMouseButton {ButtonIndex=MouseButton.Left,Pressed=true,Position=pixel};
                    world._UnhandledInput(press);
                    if((world.SelectedDeposit==d)==baseline)
                        throw new InvalidOperationException($"Targeting selection disagreed: {id} zoom={zoom} got {world.SelectedTile}.");
                    await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    using var img=root.GetViewport().GetTexture().GetImage();
                    if(img.IsEmpty() || img.GetWidth()!=1280 || img.GetHeight()!=800 ||
                        img.SavePng(Path.Combine(output,$"{id}-{zoom:F0}.png"))!=Error.Ok)
                        throw new InvalidOperationException("Expected actual native 1280x800 image.");
                    GD.Print($"TOWER_DEPOSIT_SHOT id={id} zoom={zoom:F0} x={pixel.X:F2} y={pixel.Y:F2}");
                }
            }
            if(session.Fingerprint()!=fingerprint)throw new InvalidOperationException("Inspection changed save state.");
            GD.Print("TOWER_DEPOSIT_TARGET_REAL_RENDER_OK assets=2 zooms=2 unchanged=true");
            tree.Quit(0);
        }
        catch(Exception t){GD.PushError(t.ToString());tree.Quit(1);}
    }
}
