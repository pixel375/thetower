using System;
using System.IO;
using System.Threading.Tasks;
using Godot;
using Tower.Core;

namespace Tower.Game;

internal static class StraightRoadCapture
{
    internal static async void Run(Main main,SettlementView world,SettlementTile start,SettlementTile end,
        Control buildPanel,Button build,Button toggle,Label status,RichTextLabel cost)
    {
        var tree=main.GetTree();
        try
        {
            tree.Paused=true;
            var dir=OS.GetEnvironment("TOWER_ART_CAPTURE");
            Directory.CreateDirectory(dir);
            world.PanCameraTo(new Vector3(start.X+1.5f,0,start.Z+.5f));
            world.SetCameraZoom(19);
            var before=world.Session.Fingerprint();
            foreach(int width in new[]{1280,960})
            {
                main.GetWindow().Size=new Vector2I(width,width==1280?800:540);
                world.InspectTile(start);
                toggle.EmitSignal(Button.SignalName.Pressed);
                world.InspectTile(new(end.X,end.Z+1));
                await Settle();
                if(!build.Disabled || world.VisibleRoadRunPieces!=0 || !status.Text.Contains("same row or column"))
                    throw new InvalidOperationException("Diagonal run is not clearly blocked.");
                Snap("blocked",width);
                world.InspectTile(end);
                if(width==960)world.SetCameraZoom(15);
                await Settle();
                if(build.Disabled || world.VisibleRoadRunPieces!=3 || !status.Text.Contains("3 new road tiles") ||
                    !cost.GetParsedText().Contains("Wood") || before!=world.Session.Fingerprint())
                    throw new InvalidOperationException("Preview is not a readable read-only three-tile run.");
                Snap("preview",width);
                toggle.EmitSignal(Button.SignalName.Pressed);
            }
            world.InspectTile(start);
            toggle.EmitSignal(Button.SignalName.Pressed);
            world.InspectTile(end);
            build.EmitSignal(Button.SignalName.Pressed);
            await Settle();
            if(world.VisibleRoadRunPieces!=0 || !world.HasCurrentCamera ||
                !world.RoadMeshesMeet(start,new(start.X+1,start.Z)) || !world.RoadMeshesMeet(new(start.X+1,start.Z),end))
                throw new InvalidOperationException("Built roads should have continuous real mesh seams.");
            Snap("built",960);
            main.GetWindow().Size=new Vector2I(1280,800);
            await Settle();Snap("built",1280);
            GD.Print("TOWER_STRAIGHT_ROAD_CAPTURE_OK");
            tree.Quit(0);
            async Task Settle()
            {
                for(int i=0;i<5;i++)await main.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
                await main.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            }
            void Snap(string name,int width)
            {
                var view=main.GetViewport().GetVisibleRect();
                if(!buildPanel.Visible || !view.Encloses(build.GetGlobalRect()) || !view.Encloses(status.GetGlobalRect()))
                    throw new InvalidOperationException("Road-run controls do not fit the viewport.");
                using var image=main.GetViewport().GetTexture().GetImage();
                if(image.SavePng(Path.Combine(dir,name+"-"+width+".png"))!=Error.Ok)
                    throw new IOException("Failed to save native road run screen.");
            }
        }
        catch(Exception ex){GD.PushError(ex.ToString());tree.Quit(1);}
    }
}
