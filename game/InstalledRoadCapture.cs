using Godot;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Tower.Core;

namespace Tower.Game;
internal static class InstalledRoadCapture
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
            raw.Quantities["wood"]=24; raw.Quantities["stone"]=24;
            var session=(SettlementSession)type.GetMethod("RestoreSaveState",access)!.Invoke(null,new object[]{raw})!;
            var tiles=new SettlementTile[]{new(8,10),new(8,11),new(8,12),new(7,12),new(9,12),new(10,12),
                new(8,13),new(8,14),new(9,14)};
            foreach(var tile in tiles)
                if(session.TryBuildRoad(tile)!=BuildResult.Allowed)throw new InvalidOperationException("Paid road placement failed.");
            var fingerprint=session.Fingerprint();
            var world=new SettlementView{Session=session};
            root.AddChild(world); world.SetProcess(false);
            if(world.RenderedRoads!=tiles.Length)throw new InvalidOperationException("Road count disagreed.");
            bool baseline=OS.GetEnvironment("TOWER_ROAD_BASELINE")=="1";
            world.SetFootprint(true);world.RotateFootprint();
            foreach(var (tile,name) in new[]{(new SettlementTile(8,12),"junction"),(new SettlementTile(8,14),"corner")})
            {
                world.InspectTile(tile);
                if(!world.SelectedRoad || world.SelectionOutlineVisible!=baseline)
                    throw new InvalidOperationException("Unexpected installed road selection.");
                world.PanCameraTo(new Vector3(tile.X+.5f,0,tile.Z+.5f));
                foreach(float zoom in new[]{8f,14f})
                {
                    world.SetCameraZoom(zoom);
                    await Capture($"{name}-{zoom:F0}");
                }
            }
            if(session.Fingerprint()!=fingerprint)throw new InvalidOperationException("Render altered session.");
            GD.Print("TOWER_ROAD_INSPECT_REAL_RENDER_OK paid_tiles=9 shapes=2 zooms=2");
            tree.Quit(0);
            async System.Threading.Tasks.Task Capture(string name)
            {
                await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var image=root.GetViewport().GetTexture().GetImage();
                if(image.IsEmpty()||image.GetWidth()!=1280||image.GetHeight()!=800||image.SavePng(Path.Combine(output,name+".png"))!=Error.Ok)
                    throw new InvalidOperationException("Capture failed.");
            }
        }
        catch(Exception ex){GD.PushError(ex.ToString());tree.Quit(1);}
    }
}
