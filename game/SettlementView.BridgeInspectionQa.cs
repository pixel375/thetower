using Godot;
using Tower.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Tower.Game;

public partial class SettlementView
{
    // Builds a paid bridge using disposable state, on a shifted station when
    // checking the bent river. No player save is opened.
    internal static (SettlementSession Session,SettlementTile Anchor) BridgeInspectionFixture(bool bends)
    {
        var seed=new SettlementSession(expandedWorld:true,riverFrontier:true,riverBends:bends);
        const BindingFlags access=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
        var type=typeof(SettlementSession);
        var raw=(SettlementSaveState)type.GetMethod("CaptureSaveState",access)!.Invoke(seed,null)!;
        raw.Quantities["wood"]=48;raw.Quantities["stone"]=48;
        for(int x=2;x<seed.Region.MaximumTileExclusive-2;x++)
        {
            if(!seed.Region.TryGetRiverCrossSection(x,out int z,out _) ||
               !seed.Region.IsStraightRiverStation(x) ||
               (bends && z==StartingRegion.FrontierRiverStartZ))continue;
            var anchor=new SettlementTile(x,z);
            int plotX=StartingRegion.PlotOf(anchor).X;
            int plotNorth=StartingRegion.PlotOf(new(x,z-1)).Z;
            int plotSouth=StartingRegion.PlotOf(new(x,z+SettlementSession.BridgeDeckWidth)).Z;
            var plots=new HashSet<SettlementTile>();
            for(int px=0;px<=plotX;px++)
                plots.Add(new(px,0));
            for(int pz=System.Math.Min(plotNorth,0);pz<=System.Math.Max(plotSouth,0);pz++)
                plots.Add(new(plotX,pz));
            // Room to inspect an adjacent, empty channel cell.
            if(StartingRegion.PlotOf(new SettlementTile(x+1,z)).X!=plotX)continue;
            var owned=raw with {Experience=70,HeadquartersLevel=3,HighestStarterVictory=2,
                Territory=raw.Territory! with {OwnedPlots=plots.ToArray()}};
            var fixture=(SettlementSession)type.GetMethod("RestoreSaveState",access)!.Invoke(null,new object[]{owned})!;
            if(fixture.TryBuildBridge(anchor)==BuildResult.Allowed)return (fixture,anchor);
        }
        throw new InvalidOperationException("No legal bridge station in the inspection fixture.");
    }

    internal bool VerifyInstalledBridgeInspection()
    {
        if(DisplayServer.GetName()!="headless" || selected!=null || buildType!=null)return false;
        var original=Session;
        var (fixture,anchor)=BridgeInspectionFixture(BentRiverLayout);
        try
        {
            Session=fixture;
            DrawBridge(anchor);
            var before=fixture.Fingerprint();
            var footprint=SettlementSession.BridgeFootprint(anchor).ToArray();
            foreach(var tile in footprint)
            {
                InspectTile(tile);
                if(!SelectedBridge || IsHydroContext() || outline.Visible || highlight.Visible ||
                    bridgePlacementGhost?.Visible!=true ||
                    bridgePlacementGhost.Position!=new Vector3(anchor.X+.5f,0,anchor.Z))
                {
                    GD.PushError($"Installed bridge inspection misses span or shows hydro at {tile}: hydro={IsHydroContext()}.");
                    return false;
                }
                var visible=bridgeGhostPieces.Where(p=>p.Node.Visible).ToArray();
                if(visible.Any(p=>!p.Accent) || visible.Select(p=>Mathf.FloorToInt(p.Node.Position.Z+anchor.Z)).Distinct().Count()!=footprint.Length)
                    return false;
            }
            if(fixture.Fingerprint()!=before)return false;
            SelectBuildType(RoadBuildType);
            if(bridgePlacementGhost?.Visible==true || !outline.Visible)return false;
            SelectBuildType(BridgeBuildType);
            InspectTile(anchor);
            if(bridgePlacementGhost?.Visible!=true || bridgeGhostPieces.Any(p=>!p.Node.Visible))return false;
            SelectBuildType(null);
            if(bridgePlacementGhost?.Visible!=true || bridgeGhostPieces.Any(p=>!p.Accent&&p.Node.Visible))return false;

            var neighbor=new SettlementTile(anchor.X+1,anchor.Z+1);
            InspectTile(neighbor);
            if(SelectedBridge || !IsHydroContext() || bridgePlacementGhost?.Visible==true ||
               fixture.Fingerprint()!=before)return false;
            InspectTile(footprint[^1]);
            if(!RemoveSelectedRoad(footprint[^1]) || SelectedBridge || bridgePlacementGhost?.Visible==true ||
               footprint.Any(fixture.HasBridge))return false;
            GD.Print($"TOWER_INSTALLED_BRIDGE_INSPECTION_OK bend={BentRiverLayout} footprint={footprint.Length}");
            return true;
        }
        finally
        {
            RemoveBridgeArt(anchor);
            Session=original;SelectBuildType(null);ClearInspection();
        }
    }
}
