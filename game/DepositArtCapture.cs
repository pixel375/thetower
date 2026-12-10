using Godot;
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Tower.Core;

namespace Tower.Game;

internal static class DepositArtCapture
{
    internal static async void Start(Node root)
    {
        var tree=root.GetTree();
        try
        {
            if(DisplayServer.GetName()=="headless")throw new InvalidOperationException("Real graphics required.");
            var output=OS.GetEnvironment("TOWER_ART_CAPTURE");
            if(!Path.IsPathFullyQualified(output))throw new InvalidOperationException("Capture destination missing.");
            Directory.CreateDirectory(output);
            bool bundled=OS.GetEnvironment("VARIANT")=="bundled";
            var session=new SettlementSession(stagedIndustrialUnlocks:true,expandedWorld:true,riverFrontier:true,riverBends:true);
            var before=session.Fingerprint();
            var world=new SettlementView{Session=session};
            root.AddChild(world); world.SetProcess(false);
            if(!world.IsReady || world.RenderedDeposits!=session.Region.PreviewDeposits.Count)
                throw new InvalidOperationException("Expected the real deposit scene.");
            var cache=(IDictionary)typeof(SettlementView).GetField("localDepositArt",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(world)!;
            foreach(var id in new[]{"iron","coal","oil","stone"})
            {
                if(!cache.Contains(id) || (cache[id]!=null)!=bundled)throw new InvalidOperationException("Expected art source disagreed for "+id);
                var d=session.Region.PreviewDeposits.Where(x=>x.ResourceId==id)
                    .OrderBy(x=>Math.Abs(x.Tile.X-8)+Math.Abs(x.Tile.Z-8)).First();
                world.PanCameraTo(new(d.Tile.X+.5f,0,d.Tile.Z+.5f));
                foreach(int zoom in new[]{8,14})
                {
                    world.SetCameraZoom(zoom);
                    await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    using var img=root.GetViewport().GetTexture().GetImage();
                    if(img.IsEmpty()||img.GetWidth()<960||img.SavePng(Path.Combine(output,$"{id}-{zoom}.png"))!=Error.Ok)
                        throw new InvalidOperationException("Deposit capture failed.");
                }
            }
            if(before!=session.Fingerprint())throw new InvalidOperationException("Rendered scene altered game state.");
            GD.Print($"TOWER_DEPOSITS_REAL_RENDER_OK bundled={bundled} deposits=4 zooms=2 unchanged=true");
            tree.Quit(0);
        }
        catch(Exception ex){GD.PushError(ex.ToString());tree.Quit(1);}
    }
}
