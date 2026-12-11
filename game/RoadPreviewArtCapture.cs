using Godot;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Tower.Core;

namespace Tower.Game;

internal static class RoadPreviewArtCapture
{
    internal static async void Start(Node root)
    {
        var tree=root.GetTree();
        try
        {
            var output=OS.GetEnvironment("TOWER_ART_CAPTURE");
            if(!Path.IsPathFullyQualified(output))throw new InvalidOperationException("Capture destination not set.");
            bool fixtureOnly=OS.GetEnvironment("TOWER_CAPTURE_FIXTURE_ONLY")=="1";
            if(DisplayServer.GetName()=="headless"&&!fixtureOnly)throw new InvalidOperationException("Real graphics required.");
            Directory.CreateDirectory(output);
            const BindingFlags access=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
            var type=typeof(SettlementSession);
            var seed=new SettlementSession(expandedWorld:true,riverFrontier:true,riverBends:true);
            var raw=(SettlementSaveState)type.GetMethod("CaptureSaveState",access)!.Invoke(seed,null)!;
            raw.Quantities["wood"]=48;raw.Quantities["stone"]=48;raw.Quantities["processed-stone"]=12;raw.Quantities["copper-wire"]=6;
            var owned=raw with{Experience=70,HeadquartersLevel=3,HighestStarterVictory=2,Territory=raw.Territory! with
                {OwnedPlots=new[]{new SettlementTile(0,0),new SettlementTile(0,-1),new SettlementTile(0,-2)}}};
            var session=(SettlementSession)type.GetMethod("RestoreSaveState",access)!.Invoke(null,new object[]{owned})!;
            var click=Enumerable.Range(3,11).Reverse().SelectMany(x=>Enumerable.Range(-28,14).Select(z=>new SettlementTile(x,z)))
                .First(t=>session.CheckBridge(t)==BuildResult.Allowed);
            if(!session.TryGetBridgeCandidate(click,out var bridge)||session.TryBuildBridge(click)!=BuildResult.Allowed)
                throw new InvalidOperationException("Paid bridge placement failed.");
            var landing=new SettlementTile(bridge.X,bridge.Z-2);
            var dirs=new[]{new SettlementTile(0,-1),new SettlementTile(1,0),new SettlementTile(0,1),new SettlementTile(-1,0)};
            var center=Enumerable.Range(6,7).SelectMany(x=>Enumerable.Range(3,9).Select(z=>new SettlementTile(x,z)))
                .First(t=>session.CheckRoad(t)==BuildResult.Allowed && dirs.All(d=>session.CheckRoad(Add(t,d))==BuildResult.Allowed));
            var world=new SettlementView{Session=session};
            root.AddChild(world);
            world.SetProcess(false);
            if(world.RenderedBridges!=1)throw new InvalidOperationException("Bridge not drawn.");
            await ShowPair("isolated",center,0);
            Place(Add(center,dirs[0]));
            Place(Add(center,dirs[1]));
            await ShowPair("corner",center,2);
            Place(Add(center,dirs[2]));
            await ShowPair("junction",center,3);
            await ShowPair("landing",landing,1);
            GD.Print($"TOWER_ROAD_PREVIEW_FIXTURE_OK isolated=0 corner=2 junction=3 landing=1 center={center} landing_tile={landing}");
            if(!fixtureOnly)GD.Print("TOWER_ROAD_PREVIEW_REAL_RENDER_OK cases=4 zooms=2 paid_bridge=true");
            tree.Quit(0);

            static SettlementTile Add(SettlementTile a,SettlementTile b)=>new(a.X+b.X,a.Z+b.Z);
            void Place(SettlementTile cell)
            {
                world.SelectBuildType(SettlementView.RoadBuildType);
                world.InspectTile(cell);
                if(world.BuildSelected()!=BuildResult.Allowed)throw new InvalidOperationException("Paid road placement failed: "+cell);
            }
            async System.Threading.Tasks.Task ShowPair(string name,SettlementTile cell,int neighborCount)
            {
                var before=session.Fingerprint();
                if(dirs.Count(d=>session.HasRoad(Add(cell,d)))!=neighborCount)
                    throw new InvalidOperationException("Fixture join count disagreed: "+name);
                world.SelectBuildType(SettlementView.RoadBuildType);
                world.InspectTile(cell);
                if(world.SelectedBuildResult!=BuildResult.Allowed)throw new InvalidOperationException("Preview blocked: "+name);
                world.PanCameraTo(new(cell.X+.5f,0,cell.Z+.5f));
                if(!fixtureOnly)
                {
                    await Capture(name+"-play",14);
                    await Capture(name+"-close",8);
                }
                if(session.Fingerprint()!=before)throw new InvalidOperationException("Preview changed the game: "+name);
            }
            async System.Threading.Tasks.Task Capture(string name,float zoom)
            {
                world.SetCameraZoom(zoom);
                await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var image=root.GetViewport().GetTexture().GetImage();
                if(image.IsEmpty()||image.GetWidth()!=1280||image.GetHeight()!=800||
                    image.SavePng(Path.Combine(output,name+".png"))!=Error.Ok)
                    throw new InvalidOperationException("Expected a 1280x800 native capture: "+name);
            }
        }
        catch(Exception ex){GD.PushError(ex.ToString());tree.Quit(1);}
    }
}
