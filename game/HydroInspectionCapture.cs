using Godot;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Tower.Core;

namespace Tower.Game;
internal static class HydroInspectionCapture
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
            raw.Quantities["wood"]=20; raw.Quantities["processed-stone"]=12; raw.Quantities["copper-wire"]=6;
            var owned=raw with{Experience=70,HeadquartersLevel=3,HighestStarterVictory=2,Territory=raw.Territory! with{OwnedPlots=new[]{
                new SettlementTile(0,0),new SettlementTile(0,-1),new SettlementTile(0,-2)}}};
            var session=(SettlementSession)type.GetMethod("RestoreSaveState",access)!.Invoke(null,new object[]{owned})!;
            var anchor=Enumerable.Range(3,9).SelectMany(x=>Enumerable.Range(-28,14).Select(z=>new SettlementTile(x,z)))
                .First(t=>session.CheckHydro(t)==BuildResult.Allowed && session.Region.OwnsTile(new(t.X+2,t.Z+1))
                    && session.Region.IsRiverTile(new(t.X+2,t.Z+1)));
            if(session.TryBuildHydro(anchor)!=BuildResult.Allowed)throw new InvalidOperationException("Paid placement failed.");
            var fingerprint=session.Fingerprint();
            var world=new SettlementView{Session=session};
            root.AddChild(world); world.SetProcess(false);
            if(world.RenderedHydroPlants!=1)throw new InvalidOperationException("Expected installed plant.");
            world.PanCameraTo(new(anchor.X+1,0,anchor.Z+1));
            var occupied=new SettlementTile(anchor.X+1,anchor.Z+1);
            var neighbor=new SettlementTile(anchor.X+2,anchor.Z+1);
            if(!session.Region.OwnsTile(neighbor)||!session.Region.IsRiverTile(neighbor)||session.HydroAt(neighbor)!=null)
                throw new InvalidOperationException("Adjacent wet tile unavailable.");
            foreach(float zoom in new[]{8f,14f})
            {
                world.SetCameraZoom(zoom);
                world.ClearInspection();
                await Capture($"unselected-{zoom:F0}");
                world.InspectTile(occupied);
                if(!world.IsHydroContext() || !world.SelectionOutlineVisible || session.HydroAt(occupied)!=anchor)
                    throw new InvalidOperationException("Installed footprint is not selected.");
                await Capture($"installed-{zoom:F0}");
                world.InspectTile(neighbor);
                if(!world.IsHydroContext() || !world.SelectionOutlineVisible || session.HydroAt(neighbor)!=null)
                    throw new InvalidOperationException("Neighbor must remain an empty water tile.");
                await Capture($"neighbor-{zoom:F0}");
            }
            if(session.Fingerprint()!=fingerprint)throw new InvalidOperationException("Inspection altered session.");
            GD.Print($"TOWER_HYDRO_SELECTION_REAL_RENDER_OK anchor={anchor.X},{anchor.Z} zooms=2 states=3");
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
