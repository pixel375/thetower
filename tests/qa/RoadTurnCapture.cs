using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Tower.Core;

namespace Tower.Game;

internal static class RoadTurnCapture
{
    internal static async void Run(Main main,SettlementView world,SettlementTile start,SettlementTile end,
        Control panel,Button build,Button startControl,Button turn,Label status)
    {
        var tree=main.GetTree();
        try
        {
            tree.Paused=true;
            var dir=OS.GetEnvironment("TOWER_ART_CAPTURE");
            Directory.CreateDirectory(dir);
            world.PanCameraTo(new Vector3(start.X+1,0,start.Z+1));
            var row=new SettlementTile(end.X,start.Z);
            var col=new SettlementTile(start.X,end.Z);
            var before=world.Session.Fingerprint();
            foreach(int width in new[]{1280,960})
            {
                main.GetWindow().Size=new Vector2I(width,width==1280?800:540);
                world.SetCameraZoom(width==1280?19:15);
                world.InspectTile(start);
                startControl.EmitSignal(Button.SignalName.Pressed);
                world.InspectTile(end);
                if(!build.Disabled || !turn.Visible)throw new InvalidOperationException("Turn must be optional.");
                turn.EmitSignal(Button.SignalName.Pressed);
                await Settle();
                if(build.Disabled||world.VisibleRoadRunPieces!=3||
                    !world.SelectedRoadRun!.Cells.SequenceEqual(new[]{start,row,end}))
                    throw new InvalidOperationException("No row-first corner preview.");
                Snap("row",width);
                turn.EmitSignal(Button.SignalName.Pressed);
                await Settle();
                if(build.Disabled||world.VisibleRoadRunPieces!=3||before!=world.Session.Fingerprint()||
                    !world.SelectedRoadRun!.Cells.SequenceEqual(new[]{start,col,end}))
                    throw new InvalidOperationException("No read-only alternate corner preview.");
                Snap("column",width);
                startControl.EmitSignal(Button.SignalName.Pressed);
            }
            world.InspectTile(start);
            startControl.EmitSignal(Button.SignalName.Pressed);
            world.InspectTile(end);
            turn.EmitSignal(Button.SignalName.Pressed);
            turn.EmitSignal(Button.SignalName.Pressed);
            build.EmitSignal(Button.SignalName.Pressed);
            if(world.Session.HasRoad(row) || !world.RoadMeshesMeet(start,col) || !world.RoadMeshesMeet(col,end))
                throw new InvalidOperationException("Chosen elbow did not become actual joined roads.");
            await Settle();Snap("built",960);
            main.GetWindow().Size=new Vector2I(1280,800);
            await Settle();Snap("built",1280);
            GD.Print("TOWER_ROAD_TURN_CAPTURE_OK");
            tree.Quit(0);
            async Task Settle()
            {
                for(int i=0;i<5;i++)await main.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
                await main.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            }
            void Snap(string name,int width)
            {
                var view=main.GetViewport().GetVisibleRect();
                if(!panel.Visible || !view.Encloses(build.GetGlobalRect()) || !view.Encloses(status.GetGlobalRect()) ||
                    (name!="built" && (!turn.IsVisibleInTree() || !view.Encloses(turn.GetGlobalRect()))))
                    throw new InvalidOperationException("Road turn controls do not fit the viewport.");
                using var image=main.GetViewport().GetTexture().GetImage();
                if(image.SavePng(Path.Combine(dir,name+"-"+width+".png"))!=Error.Ok)
                    throw new IOException("Failed to save native road turn screen.");
            }
        }
        catch(Exception ex){GD.PushError(ex.ToString());tree.Quit(1);}
    }
}
