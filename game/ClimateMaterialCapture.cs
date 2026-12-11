using Godot;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Tower.Core;

namespace Tower.Game;

internal static class ClimateMaterialCapture
{
    internal static async void Start(Node root)
    {
        var tree=root.GetTree();
        try
        {
            if(DisplayServer.GetName()=="headless")throw new InvalidOperationException("Real graphics required.");
            string output=OS.GetEnvironment("TOWER_ART_CAPTURE");
            if(!Path.IsPathFullyQualified(output))throw new InvalidOperationException("Capture folder missing.");
            Directory.CreateDirectory(output);
            var seed=new SettlementSession(expandedWorld:true,riverFrontier:true,riverBends:true);
            const BindingFlags access=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
            var type=typeof(SettlementSession);
            var raw=(SettlementSaveState)type.GetMethod("CaptureSaveState",access)!.Invoke(seed,null)!;
            var owned=seed.Territories.Plots.Where(p=>Math.Abs(p.Plot.X)<=1&&Math.Abs(p.Plot.Z)<=1)
                .Select(p=>p.Plot).Append(new SettlementTile(0,0)).ToArray();
            var fixture=raw with {Experience=220,HeadquartersLevel=3,HighestStarterVictory=2,
                Territory=raw.Territory! with {OwnedPlots=owned}};
            var session=(SettlementSession)type.GetMethod("RestoreSaveState",access)!.Invoke(null,new object[]{fixture})!;
            var world=new SettlementView{Session=session};
            root.AddChild(world);world.SetProcess(false);
            string before=session.Fingerprint();
            foreach(var biome in new[]{TerritoryBiome.Frozen,TerritoryBiome.Arid,TerritoryBiome.Grassland,TerritoryBiome.Woodland,TerritoryBiome.RockyUplands})
            {
                var plot=biome==TerritoryBiome.Grassland?new SettlementTile(0,0):
                    session.Territories.Plots.Where(p=>p.Biome==biome)
                      .OrderByDescending(p=>session.Territories.Owns(p.Plot))
                      .ThenBy(p=>Math.Abs(p.Plot.X)+Math.Abs(p.Plot.Z))
                      .First().Plot;
                int x=plot.X*StartingRegion.PlotSize+8,z=plot.Z*StartingRegion.PlotSize+8;
                if(session.Region.IsRiverTile(new(x,z)))z+=4;
                var blend=session.Territories.BiomeAtVertex(x,z);
                if(biome==TerritoryBiome.Frozen && blend.Frozen<7000 ||
                   biome==TerritoryBiome.Arid && blend.Arid<7000 ||
                   biome==TerritoryBiome.Woodland && blend.Woodland<7000 ||
                   biome==TerritoryBiome.RockyUplands && blend.RockyUplands<7000 ||
                   biome==TerritoryBiome.Grassland && blend.Woodland+blend.RockyUplands!=0)
                    throw new InvalidOperationException($"Invalid center sample: {biome}, {plot}, {blend}.");
                world.PanCameraTo(new Vector3(x,0,z));
                foreach(float zoom in new[]{8f,14f})
                {
                    world.SetCameraZoom(zoom);
                    await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    using var img=root.GetViewport().GetTexture().GetImage();
                    if(img.IsEmpty() || img.GetWidth()!=1280 || img.GetHeight()!=800 ||
                        img.SavePng(Path.Combine(output,$"{biome}-{zoom:F0}.png"))!=Error.Ok)
                        throw new InvalidOperationException("Expected actual native 1280x800 image.");
                }
            }
            if(before!=session.Fingerprint())throw new InvalidOperationException("Capture changed settlement.");
            GD.Print("TOWER_CLIMATE_MATERIAL_REAL_RENDER_OK materials=2 control_zones=3 zooms=2");
            tree.Quit(0);
        }
        catch(Exception t){GD.PushError(t.ToString());tree.Quit(1);}
    }
}
