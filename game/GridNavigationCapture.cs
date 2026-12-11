using Godot;
using System;
using System.IO;
using Tower.Core;
namespace Tower.Game;
public partial class SettlementView
{
    internal static async void CaptureGridNavigation(Node parent)
    {
        var tree=parent.GetTree();
        try
        {
            if(DisplayServer.GetName()=="headless")throw new InvalidOperationException("Real graphics required.");
            string output=OS.GetEnvironment("TOWER_ART_CAPTURE");
            if(!Path.IsPathFullyQualified(output))throw new InvalidOperationException("Capture folder missing.");
            Directory.CreateDirectory(output);
            bool after=OS.GetEnvironment("TOWER_NAV_VARIANT")=="after";
            var (session,bridge,_)=CrossingTrafficFixture(true);
            var before=session.Fingerprint();
            var view=new SettlementView{Session=session};
            parent.AddChild(view);view.SetProcess(false);
            view.SetCameraZoom(24);
            Vector2 pointer=new(832,346);
            var onDeck=new Vector3(bridge.X+.5f,0,bridge.Z+2f);
            view.PanCameraTo(onDeck);
            view.PanCameraTo(onDeck+(onDeck-Ground()));
            var anchor=Ground();
            if(onDeck.DistanceTo(anchor)>.002f)throw new InvalidOperationException("Unexpected anchor.");
            await Capture("start");
            for(int i=0;i<4;i++)
            {
                using var wheel=new InputEventMouseButton{ButtonIndex=MouseButton.WheelUp,Pressed=true,Position=pointer};
                view._UnhandledInput(wheel);
            }
            float slip=anchor.DistanceTo(Ground());
            if(after?slip>.002f:slip<1f)throw new InvalidOperationException($"Unexpected pointer slip {slip}.");
            await Capture("scrolled");
            if(before!=session.Fingerprint())throw new InvalidOperationException("Capture changed fixture.");
            GD.Print($"TOWER_GRID_NAVIGATION_REAL_RENDER_OK slip={slip:F4}");
            tree.Quit(0);

            Vector3 Ground()
            {
                var a=view.camera.ProjectRayOrigin(pointer);
                var b=view.camera.ProjectRayNormal(pointer);
                return a-b*(a.Y/b.Y);
            }
            async System.Threading.Tasks.Task Capture(string name)
            {
                await parent.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                await parent.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var img=parent.GetViewport().GetTexture().GetImage();
                if(img.IsEmpty()||img.GetWidth()!=1280||img.GetHeight()!=800||
                    img.SavePng(Path.Combine(output,name+".png"))!=Error.Ok)
                    throw new InvalidOperationException("Expected native capture.");
            }
        }
        catch(Exception e){GD.PushError(e.ToString());tree.Quit(1);}
    }
}
