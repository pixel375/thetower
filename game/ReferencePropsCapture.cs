using Godot;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Tower.Core;

namespace Tower.Game;

internal static class ReferencePropsCapture
{
    internal static async void Start(Node root)
    {
        var tree=root.GetTree();
        try
        {
            if(DisplayServer.GetName()=="headless")throw new InvalidOperationException("A renderer is required.");
            string output=OS.GetEnvironment("TOWER_ART_CAPTURE")??"";
            if(!Path.IsPathFullyQualified(output))throw new InvalidOperationException("An isolated capture folder is required.");
            Directory.CreateDirectory(output);
            if(OS.GetEnvironment("TOWER_REFERENCE_LAND")=="1")
            {
                await CaptureLand();
                tree.Quit(0);
                return;
            }
            const BindingFlags access=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
            var type=typeof(SettlementSession);
            var seed=new SettlementSession(expandedWorld:true,riverFrontier:true,riverBends:true);
            var raw=(SettlementSaveState)type.GetMethod("CaptureSaveState",access)!.Invoke(seed,null)!;
            raw.Quantities["wood"]=24;raw.Quantities["stone"]=24;
            var owned=raw with{Experience=70,HeadquartersLevel=3,HighestStarterVictory=2,Territory=raw.Territory! with{OwnedPlots=new[]{
                new SettlementTile(0,0),new SettlementTile(0,-1),new SettlementTile(0,-2)}}};
            var session=(SettlementSession)type.GetMethod("RestoreSaveState",access)!.Invoke(null,new object[]{owned})!;
            var anchor=Enumerable.Range(3,9).SelectMany(x=>Enumerable.Range(-23,11)
                .Select(z=>new SettlementTile(x,z))).First(t=>session.CheckBridge(t)==BuildResult.Allowed);
            if(!session.TryGetBridgeCandidate(anchor,out var actual)||session.TryBuildBridge(anchor)!=BuildResult.Allowed)
                throw new InvalidOperationException("Expected a paid crossing on the actual river.");
            var fingerprint=session.Fingerprint();
            var world=new SettlementView{Session=session};
            root.AddChild(world);
            world.SetProcess(false);
            if(world.RenderedBridges!=1||world.Session.Bridges.Single()!=actual)
                throw new InvalidOperationException("Expected the actual placed bridge visual.");
            world.PanCameraTo(new(actual.X+.5f,0,actual.Z+2));
            world.SetCameraZoom(8);
            await Capture("01-bridge-on-river");
            var fixture=world.BuildReferenceConveyorQa(new(8.5f,.03f,11),4);
            world.PanCameraTo(new(8.5f,0,13));
            fixture(0);
            await Capture("02-conveyor-a");
            fixture(.18f);
            await Capture("03-conveyor-b");
            if(session.Fingerprint()!=fingerprint||session.Bridges.Count!=1)
                throw new InvalidOperationException("An art-only fixture affected gameplay state.");
            GD.Print("TOWER_REFERENCE_PROPS_RENDER_OK placed_bridge=true tread_animation=true gameplay_unchanged=true");
            tree.Quit(0);

            async System.Threading.Tasks.Task CaptureLand()
            {
                var land=new SettlementSession(expandedWorld:true,riverFrontier:true,riverBends:true);
                var terrain=land.Region;
                var home=Enumerable.Range(0,StartingRegion.PlotSize)
                    .SelectMany(x=>Enumerable.Range(0,StartingRegion.PlotSize).Select(z=>new SettlementTile(x,z)));
                var hill=home.First(t=>terrain.TerrainAt(t)==SettlementTerrain.Rock &&
                    terrain.CheckPlacement(t,1,1)==PlacementResult.Unsuitable);
                var stone=terrain.Deposits.First(d=>d.ResourceId=="stone").Tile;
                var before=land.Fingerprint();
                var view=new SettlementView{Session=land};
                root.AddChild(view);
                view.SetProcess(false);
                if(terrain.TerrainAt(stone)!=SettlementTerrain.Deposit || !view.IsReady ||
                    !view.VerifyRockKnolls() || !view.VerifyDepositFallbackFit())
                    throw new InvalidOperationException("Native hill or deposit mesh did not pass bounds verification.");
                view.PanCameraTo(new(hill.X+.5f,0,hill.Z+.5f));
                view.SetCameraZoom(8);
                await Capture("01-hill-grid");
                root.GetViewport().GetCamera3D().Size=2.7f;
                await Capture("02-hill-material");
                view.PanCameraTo(new(stone.X+.5f,0,stone.Z+.5f));
                root.GetViewport().GetCamera3D().Size=2.7f;
                await Capture("03-stone-material");
                if(land.Fingerprint()!=before)
                    throw new InvalidOperationException("An art-only render changed gameplay.");
                GD.Print("TOWER_REFERENCE_LAND_RENDER_OK hill_rock_tile=true stone_deposit=true exact_one_cell=true");
            }

            async System.Threading.Tasks.Task Capture(string name)
            {
                await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var image=root.GetViewport().GetTexture().GetImage();
                if(image.IsEmpty()||image.GetWidth()<960||image.SavePng(Path.Combine(output,name+".png"))!=Error.Ok)
                    throw new InvalidOperationException("Native game capture failed.");
            }
        }
        catch(Exception ex){GD.PushError(ex.ToString());tree.Quit(1);}
    }
}
