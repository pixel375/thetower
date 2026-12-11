using Godot;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Tower.Core;

namespace Tower.Game;

internal static class GrassArtCapture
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
            int size=StartingRegion.PlotSize;
            var rocky=session.Territories.Plots.Where(p=>p.Biome==TerritoryBiome.RockyUplands)
                .OrderBy(p=>Math.Abs(p.Plot.X)+Math.Abs(p.Plot.Z)).First().Plot;
            if(!session.Region.TryGetRiverCrossSection(12,out _,out var south))throw new InvalidOperationException("River missing.");
            var world=new SettlementView{Session=session};
            root.AddChild(world);world.SetProcess(false);
            if(!world.IsReady||!world.VerifyBentRenderFit())throw new InvalidOperationException("Settlement grid changed.");
            var cases=new (string Name,Vector3 Center)[]{
                ("home-grass",new(6.5f,0,3.5f)),("ownership-edge",new(16,0,8)),
                ("rocky-uplands",new(rocky.X*size+8,0,rocky.Z*size+8)),("riverbank",new(12.5f,0,south+.5f))};
            string before=session.Fingerprint();
            foreach(var scene in cases)
            {
                world.PanCameraTo(scene.Center);
                if(!fixtureOnly)
                {
                    await Capture(scene.Name+"-play",14);
                    await Capture(scene.Name+"-close",8);
                }
            }
            if(session.Fingerprint()!=before)throw new InvalidOperationException("Render altered settlement state.");
            GD.Print($"TOWER_GRASS_FIXTURE_OK rocky={rocky} south={south} four_views=true");
            if(!fixtureOnly)GD.Print("TOWER_GRASS_REAL_RENDER_OK cases=4 zooms=2");
            tree.Quit(0);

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
