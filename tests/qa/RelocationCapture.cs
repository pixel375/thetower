using System;
using System.IO;
using System.Threading.Tasks;
using Godot;
using Tower.Core;

namespace Tower.Game;

internal static class RelocationCapture
{
    internal static async void Run(Main main,SettlementView world,Control inspector,Label title,Label detail,
        Button move,Button cancel)
    {
        var tree=main.GetTree();
        try
        {
            tree.Paused=true;
            var dir=OS.GetEnvironment("TOWER_ART_CAPTURE");
            Directory.CreateDirectory(dir);
            var origin=new SettlementTile(4,3);
            var good=new SettlementTile(3,4);
            var invalid=new SettlementTile(8,6);
            world.SetCameraZoom(14);
            var before=world.Session.Fingerprint();
            foreach(int width in new[]{1280,960})
            {
                main.GetWindow().Size=new Vector2I(width,width==1280?800:540);
                world.InspectTile(origin);
                move.EmitSignal(Button.SignalName.Pressed);
                world.InspectTile(invalid);
                world.PanCameraTo(new Vector3(invalid.X+.5f,0,invalid.Z+.5f));
                await Settle();
                CheckFit();
                if(!move.Disabled || !title.Text.Contains("Moving: Lumber") ||
                    !detail.Text.Contains("matching deposit"))
                    throw new InvalidOperationException("The rejected destination lost its source or reason.");
                Save("blocked",width);
                world.InspectTile(good);
                world.PanCameraTo(new Vector3(good.X+.5f,0,good.Z+.5f));
                await Settle();
                CheckFit();
                if(move.Disabled || !detail.Text.Contains("Valid destination"))
                    throw new InvalidOperationException("Valid destination is unavailable.");
                Save("valid",width);
                cancel.EmitSignal(Button.SignalName.Pressed);
                await Settle();
                if(world.IsMoving || world.SelectedTile!=origin || cancel.Visible || before!=world.Session.Fingerprint())
                    throw new InvalidOperationException("Cancel did not restore the original selection read-only.");
                Save("cancelled",width);
            }
            GD.Print("TOWER_RELOCATION_CAPTURE_OK");
            tree.Quit(0);
            async Task Settle()
            {
                for(int i=0;i<5;i++)await main.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
                await main.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            }
            void CheckFit()
            {
                var viewport=main.GetViewport().GetVisibleRect();
                if(!inspector.Visible || !title.IsVisibleInTree() || !detail.IsVisibleInTree() ||
                    !move.IsVisibleInTree() || !cancel.IsVisibleInTree() ||
                    !viewport.Encloses(title.GetGlobalRect()) || !viewport.Encloses(detail.GetGlobalRect()) ||
                    !viewport.Encloses(move.GetGlobalRect()) || !viewport.Encloses(cancel.GetGlobalRect()))
                    throw new InvalidOperationException($"Relocation labels or buttons exceed visible viewport {viewport}.");
            }
            void Save(string name,int width)
            {
                using var image=main.GetViewport().GetTexture().GetImage();
                if(image.SavePng(Path.Combine(dir,name+"-"+width+".png"))!=Error.Ok)
                    throw new IOException("Failed to save native relocation screen.");
            }
        }
        catch(Exception ex){GD.PushError(ex.ToString());tree.Quit(1);}
    }
}
