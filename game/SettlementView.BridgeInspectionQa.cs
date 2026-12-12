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
    internal static (SettlementSession Session,SettlementTile Anchor) BridgeInspectionFixture(bool bends,bool includeHydroMaterials=false)
    {
        var seed=new SettlementSession(expandedWorld:true,riverFrontier:true,riverBends:bends);
        const BindingFlags access=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
        var type=typeof(SettlementSession);
        var raw=(SettlementSaveState)type.GetMethod("CaptureSaveState",access)!.Invoke(seed,null)!;
        raw.Quantities["wood"]=48;raw.Quantities["stone"]=48;
        if(includeHydroMaterials)
        {
            // The capture fixture also buys, removes and rejoins roads in both
            // materials, and places the two extractors beside their deposits.
            raw.Quantities["wood"]=96;raw.Quantities["stone"]=96;
            foreach(var cost in SettlementHydro.Cost)
                raw.Quantities[cost.ResourceId]=Math.Max(raw.Quantities.GetValueOrDefault(cost.ResourceId),cost.Quantity);
        }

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

    private bool VerifyBridgeSideRoadJoin(SettlementTile anchor)
    {
        var pair=(from landing in new[]{new SettlementTile(anchor.X,anchor.Z-1),
                                        new SettlementTile(anchor.X,anchor.Z+SettlementSession.BridgeDeckWidth)}
                  from side in new[]{-1,1}
                  let candidate=new SettlementTile(landing.X+side,landing.Z)
                  where Session.CheckRoad(candidate)==BuildResult.Allowed
                  select (landing,candidate,side)).FirstOrDefault();
        if(pair.side==0)return false;
        var (ramp,roadTile,direction)=pair;
        SelectBuildType(RoadBuildType);
        InspectTile(roadTile);
        if(GetNodeOrNull<Node3D>("Transport join preview") is not {Visible:true})
        { GD.PushError("Planned side road does not show the bridge connection.");return false; }
        var beforePreview=Session.Fingerprint();
        var ghost=transportJoinPieces.Single(p=>p.Node.Visible && p.Key.Tile==ramp).Node;
        var previewMesh=ghost.Mesh;
        InspectTile(roadTile);
        if(!ReferenceEquals(previewMesh,ghost.Mesh) || Session.Fingerprint()!=beforePreview)return false;
        var plannedRoadApron=previewMesh.GetFaces();
        if(BuildSelected()!=BuildResult.Allowed || !roadArt.TryGetValue(roadTile,out var road) ||
            transportJoinPreview?.Visible==true)return false;
        int edge=direction>0?3:1;
        var mouth=RoadEdgeVertices(road.Mesh,edge).Select(p=>road.Position+p).ToHashSet();
        var bridgeMouth=bridgeArt[anchor].GetChildren().OfType<MeshInstance3D>()
            .SelectMany(part=>part.Mesh.GetFaces().Select(p=>part.Transform*p))
            .Where(p=>mouth.Any(target=>target.DistanceTo(p)<.0002f)).Distinct().ToArray();
        if(mouth.Count!=4 || bridgeMouth.Length!=4)
        {
            GD.PushError($"Bridge side-road seam is open: ramp={ramp} connected mouth={mouth.Count} ramp-side vertices={bridgeMouth.Length}.");
            return false;
        }
        if(!bridgeAprons.TryGetValue((ramp,direction),out var apron) ||
            apron.Node.MaterialOverride!=roadMaterial || apron.Node.Mesh.GetFaces().Length!=18)return false;
        var triangles=apron.Node.Mesh.GetFaces();
        if(!plannedRoadApron.SequenceEqual(triangles))return false;
        const float epsilon=.00022f;
        foreach(float offset in new[]{.39f,.4375f,.47f,.499f})
        {
            var point=new Vector3(ramp.X+.5f+direction*offset,0,ramp.Z+.5f);
            float? expected=null;
            for(int i=0;i<triangles.Length;i+=3)
            {
                var a=triangles[i];var b=triangles[i+1];var c=triangles[i+2];
                if(point.X<Mathf.Min(a.X,Mathf.Min(b.X,c.X))-.0001f ||
                    point.X>Mathf.Max(a.X,Mathf.Max(b.X,c.X))+.0001f ||
                    point.Z<Mathf.Min(a.Z,Mathf.Min(b.Z,c.Z))-.0001f ||
                    point.Z>Mathf.Max(a.Z,Mathf.Max(b.Z,c.Z))+.0001f)continue;
                float cross=(b.X-a.X)*(c.Z-a.Z)-(c.X-a.X)*(b.Z-a.Z);
                float u=((point.X-a.X)*(c.Z-a.Z)-(c.X-a.X)*(point.Z-a.Z))/cross;
                float v=((b.X-a.X)*(point.Z-a.Z)-(point.X-a.X)*(b.Z-a.Z))/cross;
                if(u<-.001f || v<-.001f || u+v>1.001f)continue;
                expected=a.Y+u*(b.Y-a.Y)+v*(c.Y-a.Y);
                break;
            }
            if(expected==null || Mathf.Abs(TransportSurfaceY(point,ramp,roadTile)-expected.Value)>epsilon ||
                Mathf.Abs(TransportSurfaceY(point,roadTile,ramp)-expected.Value)>epsilon)return false;
        }
        // At the road mouth even the cart's worst-case float sampling is
        // constrained to identical surface height from both directions.
        var seam=new Vector3(ramp.X+.5f+direction*.5f,0,ramp.Z+.5f);
        if(Mathf.Abs(TransportSurfaceY(seam,ramp,roadTile)-RoadY)>epsilon)return false;
        // Building and removing a road one tile farther out changes the
        // junction mask but shouldn't rebuild the unchanged bridge-side apron.
        var extension=Enumerable.Range(0,4).Select(i=>RoadNeighbor(roadTile,i))
            .Where(t=>Session.CheckRoad(t)==BuildResult.Allowed)
            .Select(t=>(SettlementTile?)t).FirstOrDefault();
        if(extension is not SettlementTile end)return false;
        var originalRoadMesh=road.Mesh;
        var originalApronMesh=apron.Node.Mesh;
        // The bridge footprint refresh can visit the same ramp more than
        // once while reconnecting roads. A second visit with identical
        // neighbors must not dispose live geometry.
        RefreshRoadTileAndNeighbors(roadTile);
        if(!bridgeAprons.TryGetValue((ramp,direction),out var refreshed) ||
            !ReferenceEquals(apron.Node,refreshed.Node) || !ReferenceEquals(originalApronMesh,refreshed.Node.Mesh))
        { GD.PushError($"Refreshing an unchanged road replaced the bridge apron: {ramp}.");return false; }

        SelectBuildType(RoadBuildType);InspectTile(end);
        if(BuildSelected()!=BuildResult.Allowed || !RoadMeshesMeet(roadTile,end) ||
            !ReferenceEquals(road,roadArt[roadTile]) || ReferenceEquals(originalRoadMesh,road.Mesh))return false;
        if(!bridgeAprons.TryGetValue((ramp,direction),out var standing) ||
            !ReferenceEquals(apron.Node,standing.Node) || !ReferenceEquals(originalApronMesh,standing.Node.Mesh))
        { GD.PushError($"Building a nearby road replaced an unchanged bridge apron: {ramp}.");return false; }
        SelectBuildType(null);InspectTile(end);
        if(!RemoveSelectedRoad(end) || !ReferenceEquals(originalRoadMesh,road.Mesh) ||
            !bridgeAprons.TryGetValue((ramp,direction),out standing) ||
            !ReferenceEquals(apron.Node,standing.Node) || !ReferenceEquals(originalApronMesh,standing.Node.Mesh))return false;
        GD.Print($"TOWER_TRANSPORT_DIRTY_REFRESH_OK bend={BentRiverLayout} apron_reused=true junction_rejoined=true");
        // Reverse construction order: a planned bridge beside a paid road
        // must show both halves of the exact future seam before spending.
        SelectBuildType(null);InspectTile(anchor);
        if(!RemoveSelectedRoad(anchor) || bridgeAprons.ContainsKey((ramp,direction)))return false;
        var beforeBridge=Session.Fingerprint();
        SelectBuildType(BridgeBuildType);InspectTile(anchor);
        var bits=transportJoinPieces.Where(p=>p.Node.Visible).ToArray();
        if(transportJoinPreview?.Visible!=true || bits.Length!=2 ||
            !bits.Any(p=>p.Key.Tile==ramp && p.Node.Mesh.GetFaces().SequenceEqual(triangles)))return false;
        var arm=bits.Single(p=>p.Key.RoadEdge==edge).Node;
        var plannedMouth=RoadEdgeVertices(arm.Mesh,edge)
            .Select(p=>p+arm.Position-new Vector3(0,.0275f,0)).ToArray();
        if(plannedMouth.Length!=4 || !plannedMouth.All(p=>mouth.Any(x=>x.DistanceTo(p)<epsilon)) ||
            Session.Fingerprint()!=beforeBridge)return false;
        ClearInspection();
        if(transportJoinPreview?.Visible==true)return false;
        InspectTile(anchor);
        if(BuildSelected()!=BuildResult.Allowed || transportJoinPreview?.Visible==true ||
            !bridgeAprons.TryGetValue((ramp,direction),out var installedAgain) ||
            !installedAgain.Node.Mesh.GetFaces().SequenceEqual(triangles))return false;
        SelectBuildType(null);InspectTile(roadTile);
        if(!RemoveSelectedRoad(roadTile) || bridgeAprons.ContainsKey((ramp,direction)))return false;
        GD.Print($"TOWER_TRANSPORT_JOIN_PREVIEW_OK bend={BentRiverLayout} orders=2 same_mesh=true save_unchanged=true");
        GD.Print($"TOWER_BRIDGE_SIDE_JOIN_OK bend={BentRiverLayout} mouth=4 cart_points=5 clear=true");
        ClearInspection();
        return true;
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
            if(!VerifyBridgeSideRoadJoin(anchor))return false;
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
