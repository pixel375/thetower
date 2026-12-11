using Godot;
using System;
using System.IO;
using Tower.Core;
namespace Tower.Game;
public partial class SettlementView
{
    internal static async void CaptureVegetationPick(Node parent)
    {
        var tree=parent.GetTree();
        try
        {
            if(DisplayServer.GetName()=="headless")throw new InvalidOperationException("Real graphics required.");
            string output=OS.GetEnvironment("TOWER_ART_CAPTURE");
            if(!Path.IsPathFullyQualified(output))throw new InvalidOperationException("Capture folder missing.");
            Directory.CreateDirectory(output);
            bool after=OS.GetEnvironment("TOWER_PICK_VARIANT")=="after";
            var session=new SettlementSession();
            var before=session.Fingerprint();
            var view=new SettlementView{Session=session};
            parent.AddChild(view);view.SetProcess(false);
            foreach(float zoom in new[]{8f,14f})
            {
                var (target,_,ground)=view.CanopyFixture(zoom);
                view.PanCameraTo(ground);
                var center=view.GetViewport().GetVisibleRect().GetCenter();
                using var click=new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true,Position=center};
                view._UnhandledInput(click);
                var floor=new SettlementTile(Mathf.FloorToInt(ground.X),Mathf.FloorToInt(ground.Z));
                var expected=after?target:floor;
                if(view.SelectedTile!=expected||view.CanClearSelected!=after)throw new InvalidOperationException($"Expected {expected}, found {view.SelectedTile}.");
                await parent.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                await parent.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var img=parent.GetViewport().GetTexture().GetImage();
                if(img.IsEmpty()||img.GetWidth()!=1280||img.GetHeight()!=800||
                    img.SavePng(Path.Combine(output,$"pick-{zoom:F0}.png"))!=Error.Ok)
                    throw new InvalidOperationException("Expected native capture.");
            }
            if(before!=session.Fingerprint())throw new InvalidOperationException("Capture changed fixture.");
            GD.Print("TOWER_VEGETATION_PICK_REAL_RENDER_OK zooms=2 exact_cell=true");
            tree.Quit(0);
        }
        catch(Exception e){GD.PushError(e.ToString());tree.Quit(1);}
    }
}
