using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Tower.Core;

namespace Tower.Game;

internal static class IndustryMapCapture
{
    internal static async void Run(Main main, SettlementView world, AcceptDialog stats, TabContainer tabs,
        CheckButton filter, ScrollContainer scroll, Func<bool> open)
    {
        var tree=main.GetTree();
        try
        {
            tree.Paused=true;
            var dir=OS.GetEnvironment("TOWER_ART_CAPTURE");
            Directory.CreateDirectory(dir);
            var original=world.Session.Fingerprint();
            foreach(var width in new[]{1280,960})
            {
                int height=width==1280?800:540;
                main.GetWindow().Size=new Vector2I(width,height);
                world.PanCameraTo(new Vector3(8,0,8));
                world.SetCameraZoom(16);
                await Settle();
                if(!open())throw new InvalidOperationException("Statistics did not open.");
                tabs.CurrentTab=2;
                filter.ButtonPressed=false;
                await Settle();
                var all=GetMapButtons();
                if(all.Length<2 || stats.Size.X>main.GetViewport().GetVisibleRect().Size.X ||
                    stats.Size.Y>main.GetViewport().GetVisibleRect().Size.Y)
                    throw new InvalidOperationException($"Full facilities tab cannot fit: dialog {stats.Size}.");
                var first=all[0];
                var firstRect=first.GetGlobalRect();
                if(!first.IsVisibleInTree() || !scroll.GetGlobalRect().Encloses(firstRect))
                    throw new InvalidOperationException($"The first location control is clipped: {firstRect}.");
                Save("facilities",width);
                filter.ButtonPressed=true;
                await Settle();
                var constrained=GetMapButtons();
                if(constrained.Length<1 || constrained.Length>=all.Length)
                    throw new InvalidOperationException($"Fixture must mix constrained and unconstrained facilities: {constrained.Length}/{all.Length}.");
                var target=constrained[0];
                if(!scroll.GetGlobalRect().Encloses(target.GetGlobalRect()))
                    throw new InvalidOperationException("First constrained facility action is clipped.");
                Save("constrained",width);
                long id=long.Parse(target.Name.ToString()["LocateFacility".Length..]);
                target.EmitSignal(Button.SignalName.Pressed);
                await Settle();
                if(stats.Visible || world.SelectedBuilding?.Id!=id || original!=world.Session.Fingerprint())
                    throw new InvalidOperationException("Map action did not locate the expected facility read-only.");
                Save("located",width);
            }
            GD.Print("TOWER_INDUSTRY_MAP_NATIVE_CAPTURE_OK");
            tree.Quit(0);
            Button[] GetMapButtons()=>scroll.FindChildren("LocateFacility*","Button",true,false).OfType<Button>().ToArray();
            async Task Settle()
            {
                for(int i=0;i<5;i++)await main.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
                await main.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            }
            void Save(string name,int width)
            {
                using var image=main.GetViewport().GetTexture().GetImage();
                if(image.SavePng(Path.Combine(dir,name+"-"+width+".png"))!=Error.Ok)
                    throw new IOException("Failed to save native statistics proof.");
            }
        }
        catch(Exception ex){GD.PushError(ex.ToString());tree.Quit(1);}
    }
}
