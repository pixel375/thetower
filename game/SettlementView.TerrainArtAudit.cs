using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Godot;
using Tower.Core;

namespace Tower.Game;

public partial class SettlementView
{
    internal static string? GameRevision=>typeof(Main).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
        ?.InformationalVersion.Split('+',2).LastOrDefault();

    internal string TerrainArtStatus
    {
        get
        {
            var installed=new List<string>(2);
            if(RoadSurfaceStatus=="dirt")installed.Add(Tr("settlement.terrain_art_dirt"));
            if(HasInstalledHills)installed.Add(Tr("settlement.terrain_art_hills"));
            return string.Join(" · ",installed);
        }
    }

    private void ReportSceneryArt()
    {
        int layered=vegetation.Values.Count(tree=>tree.GetNodeOrNull<MeshInstance3D>("VegetationFallback")
            ?.MaterialOverride==SettlementScenery.Surface);
        var biomes=vegetation.GroupBy(pair=>Session.Territories.BiomeAtPlot(StartingRegion.PlotOf(pair.Key)))
            .ToDictionary(g=>g.Key.ToString(),g=>g.Count(pair=>pair.Value.GetNodeOrNull<MeshInstance3D>("VegetationFallback")
                ?.MaterialOverride==SettlementScenery.Surface));
        int outcrops=rockKnollNodes.Values.Count(rock=>rock.Node.MaterialOverride==SettlementScenery.Surface);
        GD.Print($"TOWER_SCENERY_ART {JsonSerializer.Serialize(new {
            tree_variants=SettlementScenery.Variants,rock_variants=SettlementScenery.Variants,
            layered_trees=layered,legacy_trees=vegetation.Count-layered,outcrops,
            hills=rockKnollNodes.Count-outcrops,biome_vegetation=biomes
        })}");
    }

    // This runs through the normal executable with the same loaders and
    // real world spawns, before the game can open ordinary save slots.
    internal static void AuditTerrainArt(Node parent)
    {
        if(DisplayServer.GetName()!="headless")
        {
            GD.PushError("Terrain art audit requires headless mode.");
            parent.GetTree().Quit(1);
            return;
        }
        var view=new SettlementView{Session=new SettlementSession(expandedWorld:true,riverFrontier:true,riverBends:true)};
        parent.AddChild(view);
        view.SetProcess(false);
        var missing=new List<string>();
        view.ReportSceneryArt();
        int icons=LocalUiArtPack.CheckExportedIcons(missing);
        string hills=view.HasInstalledHills?"bundled":"fallback";
        GD.Print($"TOWER_TERRAIN_AUDIT {JsonSerializer.Serialize(new {
            revision=GameRevision,
            icons,
            landmarks=view.AuthoredLandmarkCount,
            deposits=view.VisibleBundledDepositKindCount,
            road=view.RoadSurfaceStatus,
            hills,
            paving=pavedSurface!=null?"fixture-only":"absent"
        })}");
        foreach(var (id,stem,required) in bundledDepositKinds)
        {
            bool usable=HasDepositPack(stem) && ReadLocalDeposit(stem,bundledOnly:true)!=null;
            if(required && !usable)missing.Add($"deposits/{id}");
            string rendered=view.optionalDepositModels.Keys.Any(tile=>
                view.region.PreviewDeposits.Any(deposit=>deposit.ResourceId==id && deposit.Tile==tile))?"overlay":
                usable?"bundled":"fallback";
            Pack(stem,usable,rendered);
        }
        Pack("Hills",view.hillArt.HasValue,hills);
        Pack("RoadSurfaces",dirtSurface!=null && pavedSurface!=null,view.RoadSurfaceStatus);
        Pack("GroundSurfaces",grassSurface!=null,grassSurface!=null?"grass-detail":"procedural");
        Pack("ui-v1",icons==18,"inventory");
        foreach(string id in SettlementModelArt.LandmarkIds)
        {
            string file=SettlementModelArt.PackName(id);
            Pack(file[..^".towerpack".Length],SettlementModelArt.Usable(id),view.LandmarkSource(id));
        }
        foreach(string id in SettlementModelArt.LaterHeadquartersIds)
        {
            string file=SettlementModelArt.PackName(id);
            bool usable=SettlementModelArt.Usable(id);
            Pack(file[..^".towerpack".Length],usable,usable?"tier-ready":"fallback");
        }
        foreach(string id in SettlementModelArt.FacilityIds)
        {
            string file=SettlementModelArt.PackName(id);
            bool usable=SettlementModelArt.Usable(id);
            Pack(file[..^".towerpack".Length],usable,usable?"available":"fallback");
        }
        if(missing.Count>0)GD.PushError("Required art missing: "+string.Join(", ",missing));
        parent.GetTree().Quit(missing.Count==0?0:1);

        static void Pack(string stem,bool usable,string active)
        {
            string file=stem+".towerpack";
            string path="res://art/packs/"+file;
            string? hash=FileAccess.FileExists(path)?FileAccess.GetSha256(path):null;
            GD.Print($"TOWER_TERRAIN_PACK {JsonSerializer.Serialize(new {
                file,sha256=hash,state=usable?"verified":hash!=null?"rejected":"absent",active
            })}");
        }
    }
}
