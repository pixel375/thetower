using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Tower.Core;

namespace Tower.Game;

// Test branch only. Same native World, geometry, UVs and camera, but no
// user save loads, generic material fallback, or synthetic flat montage.
internal static class AuthoredTerrainCapture
{
    internal static async void Start(Node root)
    {
        var tree=root.GetTree();
        try
        {
            if(DisplayServer.GetName()=="headless")
                throw new InvalidOperationException("Visual checks need an actual rendering backend.");
            string output=OS.GetEnvironment("TOWER_ART_CAPTURE");
            if(string.IsNullOrWhiteSpace(output)||!Path.IsPathFullyQualified(output))
                throw new InvalidOperationException("Set a separate output directory.");
            Directory.CreateDirectory(output);
            var seed=new SettlementSession(expandedWorld:true,riverFrontier:true,riverBends:true);
            const BindingFlags access=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
            var type=typeof(SettlementSession);
            var data=(SettlementSaveState)(type.GetMethod("CaptureSaveState",access)?.Invoke(seed,null)
                ??throw new InvalidOperationException("Could not prepare the fixture."));
            data.Quantities["wood"]=24;
            data.Quantities["stone"]=24;
            var session=(SettlementSession)(type.GetMethod("RestoreSaveState",access)?.Invoke(null,new object[]{data})
                ??throw new InvalidOperationException("Could not open the fixture."));
            // Owned, dry cells: end, corner, 4-way crossing and several joins.
            foreach(var tile in new SettlementTile[]{new(8,10),new(8,11),new(8,12),new(7,12),new(9,12),new(10,12),
                new(8,13),new(8,14),new(9,14)})
                if(session.TryBuildRoad(tile)!=BuildResult.Allowed)
                    throw new InvalidOperationException($"Dirt mesh fixture was blocked at {tile}.");
            var world=new SettlementView{Session=session};
            root.AddChild(world);
            world.SetProcess(false);
            if(!world.IsReady || !world.HasAuthoredGrassland || !world.HasAuthoredDirtPath ||
                !world.HasAuthoredRiverCurrent || !world.HasAuthoredRiverbank || world.RenderedRoads!=9)
                throw new InvalidOperationException("An authored material was not imported and bound, or the dirt network failed.");
            var views=new List<(string Name,float X,float Z,float Zoom)>{
                ("01-grassland-grid",4,3,9),
                ("02-dirt-network",8.5f,12.4f,9),
                ("05-paved-network",8.5f,12.4f,9),
                ("03-river-current-a",8,-15.8f,14),
                ("04-river-current-b",8,-15.8f,14)
            };
            foreach(var (name,x,z,zoom) in views)
            {
                string unchanged=session.Fingerprint();
                if(!world.SetPavedRoadPreview(name=="05-paved-network") || session.Fingerprint()!=unchanged)
                    throw new InvalidOperationException("Paving did not bind or changed gameplay state.");
                world.PanCameraTo(new Vector3(x,0,z));
                world.SetCameraZoom(zoom);
                if(name=="04-river-current-b")await root.ToSignal(tree.CreateTimer(.6),SceneTreeTimer.SignalName.Timeout);
                await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var image=root.GetViewport().GetTexture().GetImage();
                if(image.IsEmpty()||image.GetWidth()<960||image.GetHeight()<600||
                   image.SavePng(Path.Combine(output,name+".png"))!=Error.Ok)
                    throw new InvalidOperationException("A terrain capture failed.");
                GD.Print($"TOWER_AUTHORED_CAPTURE {name} {image.GetWidth()}x{image.GetHeight()} xz={x},{z} ortho={zoom}");
            }
            GD.Print("TOWER_AUTHORED_TERRAIN_RENDER_OK grass=true dirt=true flowing_river=true bank=true paved_preview=true road_cells=9");
            tree.Quit(0);
        }
        catch(Exception ex){GD.PushError(ex.ToString());tree.Quit(1);}
    }
}
