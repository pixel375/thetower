using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Tower.Core;

namespace Tower.Game;

// Isolated review branch only. It runs the real settlement map and camera,
// not the player's save, concept PNGs, or a substitute renderer.
internal static class TerrainArtCapture
{
    internal static async void Start(Node root)
    {
        var tree=root.GetTree();
        try
        {
            if(DisplayServer.GetName()=="headless")
                throw new InvalidOperationException("This visual check requires a graphics display.");
            string output=OS.GetEnvironment("TOWER_ART_CAPTURE");
            if(string.IsNullOrWhiteSpace(output)||!Path.IsPathFullyQualified(output))
                throw new InvalidOperationException("Set a separate output directory.");
            Directory.CreateDirectory(output);
            var session=new SettlementSession(expandedWorld:true,riverFrontier:true,riverBends:true);
            var world=new SettlementView{Session=session};
            root.AddChild(world);
            if(!world.IsReady)throw new InvalidOperationException("Native settlement did not initialize.");
            world.SetProcess(false);
            var views=new List<(string Name,float X,float Z,float Zoom)>{
                ("01-grassland-play",8,8,24),
                ("02-grassland-close",8,7,10),
                ("03-river-boundary",8,-14,24)
            };
            foreach(var biome in new[]{TerritoryBiome.Woodland,TerritoryBiome.RockyUplands,TerritoryBiome.Frozen,TerritoryBiome.Arid})
            {
                var options=session.Territories.Plots.Where(plot=>plot.Biome==biome).Select(plot=>plot.Plot)
                    .Select(plot=>(X:8+16*plot.X,Z:8+16*plot.Z)).ToArray();
                if(options.Length==0)continue;
                int Score((int X,int Z) p)
                {
                    var sample=session.Territories.BiomeAtVertex(p.X,p.Z);
                    return biome switch { TerritoryBiome.Woodland=>sample.Woodland,
                        TerritoryBiome.RockyUplands=>sample.RockyUplands,
                        TerritoryBiome.Frozen=>sample.Frozen,_=>sample.Arid };
                }
                var chosen=options.OrderByDescending(Score).First();
                views.Add(($"terrain-{biome.ToString().ToLowerInvariant()}",chosen.X,chosen.Z,18));
            }
            foreach(var (name,x,z,zoom) in views)
            {
                world.PanCameraTo(new Vector3(x,0,z));
                world.SetCameraZoom(zoom);
                await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var image=root.GetViewport().GetTexture().GetImage();
                if(image.IsEmpty()||image.GetWidth()<960||image.GetHeight()<600||
                   image.SavePng(Path.Combine(output,name+".png"))!=Error.Ok)
                    throw new InvalidOperationException("A terrain capture failed.");
                GD.Print($"TOWER_TERRAIN_CAPTURE {name} {image.GetWidth()}x{image.GetHeight()} xz={x},{z} ortho={zoom}");
            }
            GD.Print($"TOWER_TERRAIN_RENDER_OK snapshots={views.Count}");
            tree.Quit(0);
        }
        catch(Exception ex){GD.PushError(ex.ToString());tree.Quit(1);}
    }
}
