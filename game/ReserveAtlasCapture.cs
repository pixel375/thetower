using Godot;
using System;
using System.IO;
using System.Linq;
using Tower.Core;

namespace Tower.Game;
public partial class SettlementView
{
    internal static async void CaptureStockTerrainAtlas(Node root)
    {
        var tree=root.GetTree();
        try
        {
            if(DisplayServer.GetName()=="headless")throw new InvalidOperationException("Real graphics required.");
            if(OS.GetEnvironment("TOWER_P0_MODE")!="off")throw new InvalidOperationException("Only stock assets allowed.");
            string output=OS.GetEnvironment("TOWER_ART_CAPTURE");
            if(!Path.IsPathFullyQualified(output))throw new InvalidOperationException("Capture folder missing.");
            Directory.CreateDirectory(output);
            var session=new SettlementSession(expandedWorld:true,riverFrontier:true,riverBends:true);
            string saved=session.Fingerprint();
            var view=new SettlementView{Session=session};
            root.AddChild(view);view.SetProcess(false);
            var expected=new[]{"stone","iron","coal","oil"};
            if(view.VisibleBundledDepositKindCount!=4||PackagedDepositKindCount!=4||view.CanCompareBundledDeposits||
                view.optionalDepositModels.Count!=0)throw new InvalidOperationException("Unexpected stock pack state.");
            var lines=new System.Collections.Generic.List<string>();
            foreach(var d in session.Region.Deposits)
            {
                string source="Built-in fallback";
                if(view.depositTargets.TryGetValue(d.Tile,out var target) && target.Node.Visible &&
                    DepositStem(d.ResourceId) is string stem && shippedDepositArt.TryGetValue(stem,out var art) &&
                    ReferenceEquals(art.Mesh,target.Node.Mesh))
                    source="Packaged art";
                if((source=="Packaged art")!=expected.Contains(d.ResourceId))
                    throw new InvalidOperationException($"Unexpected source for {d.ResourceId}: {source}.");
                lines.Add($"{d.ResourceId}\t{source}");
                view.PanCameraTo(new Vector3(d.Tile.X+.5f,0,d.Tile.Z+.5f));
                foreach(float zoom in new[]{8,14})
                {
                    view.SetCameraZoom(zoom);
                    await Capture($"deposit-{d.ResourceId}-{zoom:F0}");
                }
            }
            foreach(TerritoryBiome b in Enum.GetValues<TerritoryBiome>())
            {
                var chosen=session.Territories.Plots.Where(p=>p.Biome==b)
                    .Select(p=>(Plot:p.Plot,Weight:WeightAt(p.Plot,b)))
                    .OrderByDescending(x=>x.Weight).ThenBy(x=>Math.Abs(x.Plot.X)+Math.Abs(x.Plot.Z)).First();
                if(chosen.Weight<7300)throw new InvalidOperationException($"Missing terrain sample {b}.");
                int x=chosen.Plot.X*StartingRegion.PlotSize+8,z=chosen.Plot.Z*StartingRegion.PlotSize+8;
                view.PanCameraTo(new Vector3(x,0,z));
                view.SetCameraZoom(12);
                await Capture($"terrain-{b}");
            }
            var (river,bridge,_)=CrossingTrafficFixture(true);
            root.RemoveChild(view);view.QueueFree();
            var crossingView=new SettlementView{Session=river};
            root.AddChild(crossingView);crossingView.SetProcess(false);
            crossingView.PanCameraTo(new Vector3(bridge.X+.5f,0,bridge.Z+2f));
            crossingView.SetCameraZoom(21);
            await Capture("terrain-River");
            if(saved!=session.Fingerprint())throw new InvalidOperationException("Capture modified fixture.");
            File.WriteAllLines(Path.Combine(output,"provenance.tsv"),lines);
            GD.Print("TOWER_STOCK_TERRAIN_ATLAS_OK deposits=6 packaged=4 fallback=2 biome_surfaces=5 river=true no_overrides=true");
            tree.Quit(0);

            int WeightAt(SettlementTile plot,TerritoryBiome biome)
            {
                int x=plot.X*StartingRegion.PlotSize+8,z=plot.Z*StartingRegion.PlotSize+8;
                if(session.Region.IsRiverTile(new(x,z)))return 0;
                var w=session.Territories.BiomeAtVertex(x,z);
                return biome switch
                {
                    TerritoryBiome.Woodland=>w.Woodland,
                    TerritoryBiome.RockyUplands=>w.RockyUplands,
                    TerritoryBiome.Frozen=>w.Frozen,
                    TerritoryBiome.Arid=>w.Arid,
                    _=>10000-w.Woodland-w.RockyUplands-w.Frozen-w.Arid
                };
            }
            async System.Threading.Tasks.Task Capture(string name)
            {
                await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var img=root.GetViewport().GetTexture().GetImage();
                if(img.IsEmpty()||img.GetWidth()!=1280||img.GetHeight()!=800||
                    img.SavePng(Path.Combine(output,name+".png"))!=Error.Ok)
                    throw new InvalidOperationException($"Expected actual native atlas frame {name}.");
            }
        }
        catch(Exception e){GD.PushError(e.ToString());tree.Quit(1);}
    }
}
