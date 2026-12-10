using Godot;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Tower.Core;

namespace Tower.Game;
internal static class ShoreArtCapture
{
    internal static async void Start(Node root)
    {
        var tree=root.GetTree();
        try
        {
            if(DisplayServer.GetName()=="headless")throw new InvalidOperationException("Real graphics required.");
            var output=OS.GetEnvironment("TOWER_ART_CAPTURE");
            if(!Path.IsPathFullyQualified(output))throw new InvalidOperationException("Capture destination not set.");
            Directory.CreateDirectory(output);
            const BindingFlags access=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
            var type=typeof(SettlementSession);
            var seed=new SettlementSession(expandedWorld:true,riverFrontier:true,riverBends:true);
            var raw=(SettlementSaveState)type.GetMethod("CaptureSaveState",access)!.Invoke(seed,null)!;
            raw.Quantities["wood"]=48; raw.Quantities["stone"]=48; raw.Quantities["processed-stone"]=12; raw.Quantities["copper-wire"]=6;
            var owned=raw with{Experience=70,HeadquartersLevel=3,HighestStarterVictory=2,Territory=raw.Territory! with{OwnedPlots=new[]{
                new SettlementTile(0,0),new SettlementTile(0,-1),new SettlementTile(0,-2)}}};
            var session=(SettlementSession)type.GetMethod("RestoreSaveState",access)!.Invoke(null,new object[]{owned})!;
            var anchor=Enumerable.Range(3,9).SelectMany(x=>Enumerable.Range(-28,14).Select(z=>new SettlementTile(x,z)))
                .First(t=>session.CheckHydro(t)==BuildResult.Allowed);
            if(session.TryBuildHydro(anchor)!=BuildResult.Allowed)throw new InvalidOperationException("Paid placement failed.");
            var bridge=Enumerable.Range(3,11).Reverse().SelectMany(x=>Enumerable.Range(-28,14).Select(z=>new SettlementTile(x,z)))
                .First(t=>Math.Abs(t.X-anchor.X)>3&&session.CheckBridge(t)==BuildResult.Allowed);
            if(session.TryBuildBridge(bridge)!=BuildResult.Allowed)throw new InvalidOperationException("Paid bridge placement failed.");
            var fingerprint=session.Fingerprint();
            var world=new SettlementView{Session=session};
            root.AddChild(world); world.SetProcess(false);
            if(world.RenderedHydroPlants!=1||world.RenderedBridges!=1)throw new InvalidOperationException("Expected both installed structures.");
            world.PanCameraTo(new(anchor.X+1,0,anchor.Z+1));
            world.SetCameraZoom(8);
            await Capture("01-shore");
            world.PanCameraTo(new(bridge.X+.5f,0,bridge.Z+2));
            world.SetCameraZoom(14);
            await Capture("02-shore");
            if(session.Fingerprint()!=fingerprint)throw new InvalidOperationException("Render altered session.");
            GD.Print("TOWER_SHORE_REAL_RENDER_OK paid_hydro=true paid_bridge=true gameplay_unchanged=true");
            tree.Quit(0);
            async System.Threading.Tasks.Task Capture(string name)
            {
                await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var image=root.GetViewport().GetTexture().GetImage();
                if(image.IsEmpty()||image.GetWidth()<960||image.SavePng(Path.Combine(output,name+".png"))!=Error.Ok)
                    throw new InvalidOperationException("Capture failed.");
            }
        }
        catch(Exception ex){GD.PushError(ex.ToString());tree.Quit(1);}
    }
}
