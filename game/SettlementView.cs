using Godot;
using Tower.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Tower.Game;

/// <summary>Original primitive-mesh terrain preview; not the final art or construction UI.</summary>
public partial class SettlementView : Node3D
{
    public SettlementSession Session { get; set; } = new();
    private StartingRegion region => Session.Region;
    public SettlementTile? SelectedTile => selected;
    public TerritoryPreview? SelectedTerritory=>selected is SettlementTile tile && region.ContainsTile(tile)
        ? Session.Territories.Plots.FirstOrDefault(p=>p.Plot==StartingRegion.PlotOf(tile)) : null;
    private readonly Dictionary<SettlementTile,MeshInstance3D> plotGround=new();
    private readonly Dictionary<SettlementTile,(MeshInstance3D Node,bool Owned)> biomeSurfaces=new();
    private readonly ShaderMaterial biomeSurfaceMaterial=CreateBiomeSurfaceMaterial();
    public int RenderedBiomeSurfaces=>biomeSurfaces.Count;
    public int RenderedGroundPlots=>plotGround.Count;
    internal bool SelectionOutlineVisible=>outline.Visible;
    internal Vector3 CameraFocus=>focus;
    internal float CameraZoom=>camera.Size;
    private float MaximumCameraZoom=>44f+(region.PlotRadius-1)*2*StartingRegion.PlotSize;
    public int BiomeSurfaceBuilds {get;private set;}
    private readonly Dictionary<SettlementTile,MeshInstance3D> ownedGridNodes=new();
    public int RenderedOwnedPlots=>ownedGridNodes.Count;

    public void RefreshTerritoryArt()
    {
        foreach(var pair in plotGround)
        {
            bool owned=Session.Territories.Owns(pair.Key);
            pair.Value.MaterialOverride=Material(owned?new Color("#6e9758"):new Color("#465b48"));
            if(!biomeSurfaces.TryGetValue(pair.Key,out var surface))
            {
                var meshNode=new MeshInstance3D {Mesh=CreateBiomeSurface(pair.Key,owned),
                    MaterialOverride=biomeSurfaceMaterial,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
                AddChild(meshNode);
                biomeSurfaces.Add(pair.Key,(meshNode,owned));
            }
            else if(surface.Owned!=owned)
            {
                surface.Node.Mesh=CreateBiomeSurface(pair.Key,owned);
                biomeSurfaces[pair.Key]=(surface.Node,owned);
            }
            if(owned && !ownedGridNodes.ContainsKey(pair.Key))DrawOwnedGrid(pair.Key);
        }
    }

    private ArrayMesh CreateBiomeSurface(SettlementTile plot,bool owned)
    {
        // One small surface per plot, no per-tile scene nodes or runtime
        // terrain regeneration. World-space samples match along shared borders.
        // The committed mesh is independently owned; the temporary builder
        // must not wait for a background finalizer to release its native data.
        using var tool=new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        tool.SetCustomFormat(0,SurfaceTool.CustomFormat.RgFloat);
        int size=StartingRegion.PlotSize,ox=plot.X*size,oz=plot.Z*size;
        int step=BentRiverLayout?1:2;
        var grass=new Color("#647d54");
        var woodland=new Color("#587b4e");
        var rocky=new Color("#8d9278");
        var frozen=new Color("#a7b2b8");
        var arid=new Color("#ad9878");
        var lockTint=new Color("#263b30");
        void Vertex(int x,int z)
        {
            var w=Session.Territories.BiomeAtVertex(x,z);
            var color=new Color((grass.R*w.Grassland+woodland.R*w.Woodland+rocky.R*w.RockyUplands+frozen.R*w.Frozen+arid.R*w.Arid)/10000f,
                (grass.G*w.Grassland+woodland.G*w.Woodland+rocky.G*w.RockyUplands+frozen.G*w.Frozen+arid.G*w.Arid)/10000f,
                (grass.B*w.Grassland+woodland.B*w.Woodland+rocky.B*w.RockyUplands+frozen.B*w.Frozen+arid.B*w.Arid)/10000f);
            if(!owned)color=color.Lerp(lockTint,.46f);
            // Use the same actual grid coordinates on both plots. The cover sits
            // 0.001 above the slab and meets the bank without an inset strip.
            tool.SetUV(new Vector2(x,z));
            tool.SetUV2(new Vector2(w.Woodland,w.RockyUplands)/10000f);
            tool.SetCustom(0,new Color(w.Frozen/10000f,w.Arid/10000f,0,0));
            tool.SetColor(color);tool.SetNormal(Vector3.Up);tool.AddVertex(new(x,-.029f,z));
        }
        int riverStart=0,riverEnd=0;
        bool wet=!BentRiverLayout && region.TryGetRiverSpan(plot,out riverStart,out riverEnd);
        for(int z=oz;z<oz+size;z+=step)
            for(int x=ox;x<ox+size;x+=step)
            {
                if(BentRiverLayout?region.IsRiverTile(new(x,z)):wet && z>=riverStart && z<riverEnd)continue;
                Vertex(x,z);Vertex(x+step,z);Vertex(x+step,z+step);
                Vertex(x,z);Vertex(x+step,z+step);Vertex(x,z+step);
            }
        BiomeSurfaceBuilds++;
        return tool.Commit();
    }

    public TerritoryPurchaseStatus PurchaseSelectedTerritory(SettlementTile expectedPlot,bool warningAcknowledged)
    {
        if(!WorldInteractionEnabled || Session.ManagementLocked || IsMoving)
            return TerritoryPurchaseStatus.ManagementLocked;
        if(SelectedTerritory?.Plot!=expectedPlot)return TerritoryPurchaseStatus.UnknownPlot;
        var result=Session.TryPurchaseTerritory(expectedPlot,warningAcknowledged);
        if(result==TerritoryPurchaseStatus.Allowed)
        {
            RefreshTerritoryArt();
            InventoryChanged?.Invoke();
            if(selected is SettlementTile tile)InspectTile(tile);
        }
        return result;
    }
    public ExtractionBuilding? SelectedBuilding => selected is SettlementTile tile ? Session.BuildingAt(tile) : null;
    public int RenderedExtractionBuildings => buildingNodes.Count;
    private readonly Dictionary<long, Node3D> buildingNodes = new();
    private readonly Dictionary<long,P0Visual> buildingArt=new();
    private readonly Dictionary<long,FacilityActivityIndicator> facilityIndicators=new();
    private Node3D? headquartersArtRoot;
    private int headquartersArtTier;
    public int HeadquartersArtTier=>headquartersArtTier;
    private readonly Dictionary<long,Label3D> buildingStars=new();
    public bool HasBuildingModel(long id)=>buildingArt.ContainsKey(id);
    public int BuildingStarCount(long id)=>buildingStars.TryGetValue(id,out var label)&&label.Visible?label.Text.Length:0;
    // Immutable per-world resources; all visual instances retain their own
    // transforms, selection and lifetime. Never mutate a cached mesh/material.
    private readonly Dictionary<Vector3,BoxMesh> boxMeshes=new();
    private readonly Dictionary<Color,StandardMaterial3D> palette=new();
    public (int Meshes,int Materials) SharedVisualResourceCounts=>(boxMeshes.Count+2,palette.Count);
    public int RenderedVegetation=>vegetation.Count;
    public long? MovingBuildingId { get; private set; }
    public SettlementTile? MovingRegionalOrigin {get;private set;}
    public bool IsMoving=>MovingBuildingId.HasValue || MovingRegionalOrigin.HasValue;
    internal ExtractionBuilding? MovingFacility=>MovingBuildingId is long id
        ? Session.Buildings.FirstOrDefault(b=>b.Id==id) : null;
    public bool CanConfirmMove => selected is SettlementTile tile &&
        (MovingRegionalOrigin is SettlementTile origin?Session.CanRelocateRegionalCenter(origin,tile):
        MovingBuildingId is long id && Session.CanRelocate(new Dictionary<long, SettlementTile> { [id] = tile }));
    public event Action? InventoryChanged;
    public event Action? IndustrialSecondAdvanced;
    private double industrialSeconds;
    public double PendingIndustrialSeconds=>industrialSeconds;
    public void RestoreIndustrialFraction(double seconds)
    {
        if(seconds<0 || seconds>=1) throw new ArgumentOutOfRangeException(nameof(seconds));
        industrialSeconds=seconds;
    }
    public bool WorldInteractionEnabled { get; private set; } = true;
    public bool HasCurrentCamera => camera.Current;
    private Label worldReticle=null!;
    public Control? GamepadMenuFocus {get;set;}
    public bool WorldCursorActive=>worldReticle!=null && worldReticle.Visible;
    private void EndWorldCursor(bool focusMenu)
    {
        if(worldReticle!=null) worldReticle.Visible=false;
        if(focusMenu && GamepadMenuFocus?.IsVisibleInTree()==true) GamepadMenuFocus.GrabFocus();
    }
    public bool HandleWorldGamepad(JoyButton button)
    {
        if(!WorldInteractionEnabled || camera==null) return false;
        if(button==JoyButton.Y)
        {
            if(WorldCursorActive) EndWorldCursor(true);
            else {GetViewport().GuiReleaseFocus();worldReticle.Visible=true;}
            return true;
        }
        if(!WorldCursorActive) return false;
        if(button==JoyButton.B){EndWorldCursor(true);return true;}
        if(button!=JoyButton.A) return false;
        // The center reticle and mouse see the same raised faces. Keep the exact
        // camera focus as the no-hit grid anchor to avoid round-off at seams.
        var center=GetViewport().GetVisibleRect().GetCenter();
        var groundTile=new SettlementTile(Mathf.FloorToInt(focus.X),Mathf.FloorToInt(focus.Z));
        InspectTile(PickRaisedMeshOrGround(camera.ProjectRayOrigin(center),camera.ProjectRayNormal(center),focus,groundTile));
        return true;
    }
    public void SetWorldInteraction(bool enabled)
    {
        WorldInteractionEnabled = enabled;
        if(!enabled) EndWorldCursor(false);
        Visible = enabled;
        if (enabled)
        {
            camera.MakeCurrent();
            // Restored topology can be refreshed while the world is hidden.
            // Position the existing cosmetic vehicles immediately on return.
            UpdateRoadVehicles(0);
        }
    }
    public const string RoadBuildType="road";
    public const string RegionalExtractionType="regional-extraction",RegionalManufacturingType="regional-manufacturing";
    public static RegionalSpecialization? RegionalType(string type)=>type switch
    {
        RegionalExtractionType=>RegionalSpecialization.Extraction,
        RegionalManufacturingType=>RegionalSpecialization.Manufacturing,
        _=>null
    };
    private readonly Dictionary<SettlementTile,Node3D> regionalArt=new();
    public int RenderedRegionalCenters=>regionalArt.Count;
    public RegionalCenterProposal? SelectedRegionalCenter=>selected is SettlementTile tile?Session.RegionalCenterAt(tile):null;

    // Lazy, bounded overlay: one shared mesh/material per marker appearance,
    // no per-frame geometry creation and no authoritative simulation state.
    private Node3D? regionalCoverage;
    private readonly List<(SettlementTile Offset,MeshInstance3D Marker)> regionalMarkers=new();
    public int VisibleRegionalCoverageTiles=>regionalCoverage?.IsVisibleInTree()==true?
        regionalMarkers.Count(x=>x.Marker.Visible):0;
    private void RefreshRegionalCoverage()
    {
        RegionalCenterProposal? proposal=null;
        if(buildType==null && selected is SettlementTile tile)
        {
            if(MovingRegionalOrigin is SettlementTile origin)
            {
                if(CanConfirmMove && Session.RegionalCenterAt(origin) is RegionalCenterProposal source)
                    proposal=source with {Tile=tile};
            }
            else if(!IsMoving)proposal=SelectedRegionalCenter;
        }
        if(proposal==null)
        {
            if(regionalCoverage!=null)regionalCoverage.Visible=false;
            return;
        }
        if(regionalCoverage==null)
        {
            regionalCoverage=new Node3D();
            AddChild(regionalCoverage);
            int radius=RegionalCommandPreview.Radius;
            for(int z=-radius;z<=radius;z++)
                for(int x=-radius;x<=radius;x++)
                {
                    if(Math.Abs(x)+Math.Abs(z)>radius)continue;
                    var marker=Box(new Vector3(x,.065f,z),new Vector3(.20f,.016f,.20f),new Color("#73b898"),regionalCoverage);
                    marker.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
                    regionalMarkers.Add((new(x,z),marker));
                }
        }
        regionalCoverage.Position=new Vector3(proposal.Tile.X+.5f,0,proposal.Tile.Z+.5f);
        var color=proposal.Specialization==RegionalSpecialization.Extraction?new Color("#73b898"):new Color("#e5ad66");
        var material=Material(color);
        foreach(var (offset,marker) in regionalMarkers)
        {
            marker.Visible=region.OwnsTile(new(proposal.Tile.X+offset.X,proposal.Tile.Z+offset.Z));
            if(marker.MaterialOverride!=material)marker.MaterialOverride=material;
        }
        regionalCoverage.Visible=true;
    }
    private void DrawRegionalCenter(RegionalCenterProposal center)
    {
        if(regionalArt.ContainsKey(center.Tile))return;
        var root=new Node3D {Position=new Vector3(center.Tile.X+.5f,0,center.Tile.Z+.5f)};
        AddChild(root);
        regionalArt.Add(center.Tile,root);
        var accent=center.Specialization==RegionalSpecialization.Extraction?new Color("#73b898"):new Color("#e5ad66");
        Box(new(0,.10f,0),new(.94f,.20f,.94f),new Color("#384955"),root);
        Box(new(0,.52f,0),new(.76f,.64f,.76f),new Color("#c3b49a"),root);
        Box(new(0,.88f,0),new(.85f,.15f,.85f),accent,root);
        Box(new(0,1.13f,0),new(.12f,.45f,.12f),accent,root);
    }
    public bool RemoveSelectedRegionalCenter(RegionalCenterProposal expected)
    {
        if(IsMoving || buildType!=null || SelectedRegionalCenter!=expected ||
            !Session.TryRemoveRegionalCenter(expected.Tile))return false;
        if(regionalArt.Remove(expected.Tile,out var node)){RemoveChild(node);node.QueueFree();}
        InventoryChanged?.Invoke();InspectTile(expected.Tile);
        return true;
    }
    private readonly Dictionary<SettlementTile,MeshInstance3D> roadArt=new();
    public int RenderedRoads=>roadArt.Count;
    // Cosmetic only. Bound the scene cost independently of road count.
    private const int MaxRoadVehicles=3;
    private readonly List<(Node3D Node,SettlementTile[] Route,double PhaseOffset)> roadVehicles=new();
    private double roadAnimationTime;
    private TransportVehicleStyle roadVehicleStyle;
    public TransportVehicleStyle? RenderedRoadVehicleStyle=>roadVehicles.Count==0?null:roadVehicleStyle;
    public int RenderedRoadVehicles=>roadVehicles.Count;
    public Vector3? FirstRoadVehiclePosition=>roadVehicles.Count==0?null:roadVehicles[0].Node.Position;

    private void RefreshRoadVehicles()
    {
        // Rebuild only on topology/installed industry changes or restoration.
        // Reserve one complete connected crossing, then fill the bounded
        // fleet with disjoint ordinary edges. This remains cosmetic.
        var connected=Session.InspectTransport().HeadquartersConnectedRoads;
        var available=connected.ToHashSet();
        var used=new HashSet<SettlementTile>();
        var routes=new List<SettlementTile[]>(MaxRoadVehicles);
        foreach(var bridge in Session.Bridges)
        {
            var crossing=SettlementSession.BridgeFootprint(bridge).ToArray();
            if(!crossing.All(available.Contains))continue;
            routes.Add(crossing);
            used.UnionWith(crossing);
            break;
        }
        foreach(var tile in connected)
        {
            if(used.Contains(tile) || region.IsRiverTile(tile))continue;
            foreach(var neighbor in new[]{new SettlementTile(tile.X+1,tile.Z),new SettlementTile(tile.X,tile.Z+1)})
            {
                if(!available.Contains(neighbor) || used.Contains(neighbor) || region.IsRiverTile(neighbor) ||
                    !OptionalTransport.CanTraverse(region,tile,neighbor))continue;
                routes.Add([tile,neighbor]);used.Add(tile);used.Add(neighbor);
                break;
            }
            if(routes.Count==MaxRoadVehicles)break;
        }
        var nextStyle=Session.InspectTransportVehicleStyle();
        bool keepModels=nextStyle==roadVehicleStyle;
        var previous=roadVehicles.ToArray();
        roadVehicles.Clear();
        roadVehicleStyle=nextStyle;
        // Continuity belongs to the physical lane, not its index in the
        // fleet. Installing or removing the reserved span can reorder it.
        for(int i=0;i<routes.Count;i++)
        {
            var route=routes[i];
            int match=Array.FindIndex(previous,car=>car.Route.SequenceEqual(route));
            double phaseOffset=match>=0?previous[match].PhaseOffset:i*.8;
            if(keepModels && match>=0)
            {
                roadVehicles.Add(previous[match]);
                continue;
            }
            var cart=new Node3D();
            AddChild(cart);
            void Part(Vector3 pos,Vector3 size,Color color)
            {
                Box(pos,size,color,cart).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            }
            switch(roadVehicleStyle)
            {
                case TransportVehicleStyle.IndustrialHauler:
                    Part(new(0,.15f,0),new(.34f,.16f,.53f),new Color("#45505a"));
                    Part(new(0,.29f,-.13f),new(.30f,.20f,.23f),new Color("#c28b49"));
                    Part(new(0,.30f,.15f),new(.30f,.23f,.23f),new Color("#9bafb4"));
                    Part(new(0,.39f,.27f),new(.25f,.07f,.025f),new Color("#33505a"));
                    break;
                case TransportVehicleStyle.ElectricCarrier:
                    Part(new(0,.13f,0),new(.34f,.13f,.49f),new Color("#344653"));
                    Part(new(0,.24f,0),new(.30f,.16f,.36f),new Color("#d2e2e3"));
                    Part(new(0,.34f,0),new(.24f,.05f,.22f),new Color("#64d4bc"));
                    Part(new(0,.19f,.25f),new(.24f,.05f,.025f),new Color("#64d4bc"));
                    break;
                default:
                    Part(new(0,.15f,0),new(.32f,.15f,.46f),new Color("#795a3d"));
                    Part(new(0,.27f,.04f),new(.28f,.15f,.28f),new Color("#d0a66a"));
                    break;
            }
            Part(new(-.17f,.10f,-.13f),new(.075f,.14f,.14f),new Color("#38403d"));
            Part(new(.17f,.10f,-.13f),new(.075f,.14f,.14f),new Color("#38403d"));
            Part(new(-.17f,.10f,.13f),new(.075f,.14f,.14f),new Color("#38403d"));
            Part(new(.17f,.10f,.13f),new(.075f,.14f,.14f),new Color("#38403d"));
            roadVehicles.Add((cart,route,phaseOffset));
        }
        foreach(var car in previous)
            if(!roadVehicles.Any(current=>ReferenceEquals(current.Node,car.Node)))
            {RemoveChild(car.Node);car.Node.QueueFree();}
        UpdateRoadVehicles(0);
    }

    public void UpdateRoadVehicles(double delta)
    {
        if(!WorldInteractionEnabled || !Visible || Session.ManagementLocked || roadVehicles.Count==0)return;
        // Every lane uses the same travel rate, including longer crossings.
        const double secondsPerCell=3.0;
        double crossingCycle=2*secondsPerCell*(SettlementSession.BridgeDeckWidth+1);
        roadAnimationTime=(roadAnimationTime+Math.Max(0,delta))%crossingCycle;
        foreach(var (node,route,phaseOffset) in roadVehicles)
        {
            int length=route.Length-1;
            double phase=((roadAnimationTime+phaseOffset)/secondsPerCell)%(2*length);
            bool forward=phase<length;
            float travel=(float)(forward?phase:2*length-phase);
            int segment=Math.Min(length-1,(int)travel);
            float t=travel-segment;
            var a=route[segment];
            var b=route[segment+1];
            Vector3 start=new(a.X+.5f,0,a.Z+.5f);
            Vector3 end=new(b.X+.5f,0,b.Z+.5f);
            var position=start.Lerp(end,t);
            position.Y=TransportSurfaceY(position,a,b)+.003f;
            node.Position=position;

            // Sample the same deck/ramp/side-approach geometry the tires run
            // on. A short wheelbase blends the transition onto the deck.
            float tail=Mathf.Max(0,t-.13f), nose=Mathf.Min(1,t+.13f);
            float rise=TransportSurfaceY(start.Lerp(end,nose),a,b)-
                TransportSurfaceY(start.Lerp(end,tail),a,b);
            Vector3 d=forward?end-start:start-end;
            float pitch=-Mathf.Atan2(forward?rise:-rise,nose-tail);
            node.Rotation=new Vector3(pitch,Mathf.Atan2(d.X,d.Z),0);
        }
    }
    public bool SelectedRoad=>selected is SettlementTile tile && Session.HasRoad(tile);
    // The simulation still owns 1×1 roads. Each rendered arm only reaches an edge
    // shared with another paid road; hinge/surface details stay inside its cell.
    private static readonly SettlementTile[] RoadDirections={new(0,-1),new(1,0),new(0,1),new(-1,0)};
    private const float RoadHalfWidth=.375f;
    private const float RoadShoulderInner=.28125f;
    private const float RoadY=.0425f;
    private static readonly Color RoadDirtTint=new("#a18560");
    private static readonly Color RoadShoulderTint=new("#897556");
    private readonly Dictionary<int,ArrayMesh> roadMeshes=new();
    private readonly ShaderMaterial roadMaterial=CreateRoadMaterial(paved:false);

    private static SettlementTile RoadNeighbor(SettlementTile cell,int edge)
        => new(cell.X+RoadDirections[edge].X,cell.Z+RoadDirections[edge].Z);

    private ArrayMesh GetRoadMesh(int mask)
    {
        if(roadMeshes.TryGetValue(mask,out var cached))return cached;
        using var builder=new SurfaceTool();
        builder.Begin(Mesh.PrimitiveType.Triangles);
        var dirt=RoadDirtTint;
        var shoulder=RoadShoulderTint;
        void Patch(float x0,float z0,float x1,float z1,Color color)
        {
            void Vertex(float x,float z)
            {
                builder.SetColor(color);builder.SetNormal(Vector3.Up);
                builder.SetUV(new Vector2(RoadVerge(x,z,mask),0));
                builder.AddVertex(new(x,RoadY,z));
            }
            Vertex(x0,z0);Vertex(x1,z0);Vertex(x1,z1);
            Vertex(x0,z0);Vertex(x1,z1);Vertex(x0,z1);
        }
        var edge=new[]{-RoadHalfWidth,-RoadShoulderInner,RoadShoulderInner,RoadHalfWidth};
        for(int x=0;x<3;x++)
        for(int z=0;z<3;z++)
        {
            // Fade the closed ends into the terrain; keep road surface continuous
            // through an open mouth across all four orientations.
            bool border=(z==0 && (mask&1)==0)||(x==2 && (mask&2)==0)||
                (z==2 && (mask&4)==0)||(x==0 && (mask&8)==0);
            Patch(edge[x],edge[z],edge[x+1],edge[z+1],border?shoulder:dirt);
        }
        for(int i=0;i<3;i++)
        {
            var color=i==1?dirt:shoulder;
            if((mask&1)!=0)Patch(edge[i],-.5f,edge[i+1],-RoadHalfWidth,color);
            if((mask&2)!=0)Patch(RoadHalfWidth,edge[i],.5f,edge[i+1],color);
            if((mask&4)!=0)Patch(edge[i],RoadHalfWidth,edge[i+1],.5f,color);
            if((mask&8)!=0)Patch(-.5f,edge[i],-RoadHalfWidth,edge[i+1],color);
        }
        var mesh=builder.Commit();
        roadMeshes.Add(mask,mesh);
        return mesh;
    }

    private int RoadMask(SettlementTile tile)
    {
        int mask=0;
        for(int edge=0;edge<4;edge++)
        {
            var neighbor=RoadNeighbor(tile,edge);
            if(Session.HasRoad(neighbor) && OptionalTransport.CanTraverse(region,tile,neighbor))mask|=1<<edge;
        }
        return mask;
    }

    private Node3D? roadPlacementPreview;
    private MeshInstance3D? roadCandidate;
    private readonly MeshInstance3D[] roadPreviewLinks=new MeshInstance3D[4];
    private readonly Dictionary<BuildResult,StandardMaterial3D> roadPreviewMaterials=new();

    private Color UpdateRoadPlacementPreview(SettlementTile tile)
    {
        var status=Session.CheckRoad(tile);
        var tint=BridgePreviewTint(status);
        if(status is not (BuildResult.Allowed or BuildResult.InsufficientMaterials or BuildResult.StartingAccess))
        {
            if(roadPlacementPreview!=null)roadPlacementPreview.Visible=false;
            return tint;
        }
        if(roadPlacementPreview==null)
        {
            roadPlacementPreview=new Node3D{Name="RoadPlacementPreview",Visible=false};
            AddChild(roadPlacementPreview);
            roadCandidate=PreviewPart();
            for(int edge=0;edge<4;edge++)
            {
                int towardCandidate=(edge+2)%4;
                var link=PreviewPart();
                link.Mesh=GetRoadArmPreview(towardCandidate);
                roadPreviewLinks[edge]=link;
            }
        }
        if(!roadPreviewMaterials.TryGetValue(status,out var material))
        {
            material=new StandardMaterial3D
            {
                // A darker fill reads against bright grass at normal zoom.
                // Occupied/invalid tiles retain the existing red grid outline.
                AlbedoColor=status==BuildResult.Allowed?new Color("#196d71de"):new Color("#d18b2deb"),
                Transparency=BaseMaterial3D.TransparencyEnum.Alpha,
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded
            };
            roadPreviewMaterials.Add(status,material);
        }
        roadPlacementPreview.Position=new Vector3(tile.X+.5f,.0275f,tile.Z+.5f);
        roadCandidate!.Mesh=GetRoadMesh(RoadMask(tile));
        roadCandidate.MaterialOverride=material;
        for(int edge=0;edge<4;edge++)
        {
            var direction=RoadDirections[edge];
            var link=roadPreviewLinks[edge];
            // Bridges already reach their edge. Only ordinary roads need the
            // missing arm shown, and their installed meshes are not touched.
            link.Visible=Session.HasOrdinaryRoad(RoadNeighbor(tile,edge));
            link.Position=new Vector3(direction.X,0,direction.Z);
            link.MaterialOverride=material;
        }
        roadPlacementPreview.Visible=true;
        ShowRoadBridgeJoins(tile,material);
        return tint;

        MeshInstance3D PreviewPart()
        {
            var node=new MeshInstance3D{CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            roadPlacementPreview.AddChild(node);
            return node;
        }
    }

    private void DrawRoad(SettlementTile tile)
    {
        if(!Session.HasOrdinaryRoad(tile))return;
        int mask=RoadMask(tile);
        if(!roadArt.TryGetValue(tile,out var node))
        {
            node=new MeshInstance3D{
                Position=new(tile.X+.5f,0,tile.Z+.5f),MaterialOverride=roadMaterial,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            AddChild(node);
            roadArt.Add(tile,node);
        }
        var mesh=GetRoadMesh(mask);
        if(node.Mesh!=mesh)node.Mesh=mesh;
    }

    private void RefreshRoadTileAndNeighbors(SettlementTile tile)
    {
        RefreshTransportTile(tile);
        for(int i=0;i<4;i++)
        {
            RefreshTransportTile(RoadNeighbor(tile,i));
        }
    }

    private void RefreshTransportTile(SettlementTile tile)
    {
        DrawRoad(tile);
        RefreshBridgeAprons(tile);
    }

    private void RefreshBridgeFootprintAndNeighbors(SettlementTile anchor)
    {
        var touched=new HashSet<SettlementTile>();
        foreach(var tile in SettlementSession.BridgeFootprint(anchor))
        {
            touched.Add(tile);
            for(int i=0;i<4;i++)touched.Add(RoadNeighbor(tile,i));
        }
        foreach(var tile in touched)RefreshTransportTile(tile);
    }

    private static Vector3[] RoadEdgeVertices(Mesh mesh,int edge)
        =>mesh.GetFaces().Where(p=>edge switch{
            0=>p.Z==-.5f,1=>p.X==.5f,2=>p.Z==.5f,_=>p.X==-.5f}).Distinct().ToArray();

    // These native smoke witnesses inspect generated vertices, not the logical mask.
    internal bool VerifyRoadMeshVariants()
    {
        for(int mask=0;mask<16;mask++)
        {
            var mesh=GetRoadMesh(mask);
            if(mesh.GetFaces().Any(p=>Mathf.Abs(p.X)>.5f||Mathf.Abs(p.Z)>.5f||!Mathf.IsEqualApprox(p.Y,RoadY)))return false;
            var arrays=mesh.SurfaceGetArrays(0);
            var vertices=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var verge=arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            if(verge.Length!=vertices.Length)return false;
            for(int i=0;i<4;i++)
            {
                var direction=RoadDirections[i];
                for(int j=0;j<vertices.Length;j++)
                {
                    var point=vertices[j];
                    if(point.X*direction.X+point.Z*direction.Z!=.5f)continue;
                    float cross=i%2==0?point.X:point.Z;
                    if(!Mathf.IsEqualApprox(verge[j].X,RoadCrossSectionVerge(cross)))
                        return false;
                }
                var actual=RoadEdgeVertices(mesh,i)
                    .Select(p=>i%2==0?p.X:p.Z).OrderBy(v=>v).ToArray();
                var expected=(mask&(1<<i))==0?Array.Empty<float>():
                    new[]{-RoadHalfWidth,-RoadShoulderInner,RoadShoulderInner,RoadHalfWidth};
                // Godot GetFaces() snaps interior vertices to 0.0001 units.
                // Compare the designed width with that precision; adjoining
                // world-space profiles below must still be exactly equal.
                if(actual.Length!=expected.Length||actual.Where((v,j)=>Mathf.Abs(v-expected[j])>.0001f).Any())
                {GD.PushError($"Road mask {mask} edge {i} has an unexpected rendered profile.");return false;}
            }
        }
        return true;
    }

    internal bool RoadMeshesMeet(SettlementTile a,SettlementTile b)
    {
        if(!roadArt.TryGetValue(a,out var one) || !roadArt.TryGetValue(b,out var two) ||
            one.Mesh is not Mesh ma || two.Mesh is not Mesh mb)return false;
        int edge=Array.FindIndex(RoadDirections,d=>a.X+d.X==b.X && a.Z+d.Z==b.Z);
        if(edge<0)return false;
        var first=RoadEdgeVertices(ma,edge).Select(p=>one.Position+p).ToHashSet();
        var second=RoadEdgeVertices(mb,(edge+2)%4).Select(p=>two.Position+p);
        return first.Count==4 && first.SetEquals(second);
    }
    internal bool RoadMeshHasClosedEdge(SettlementTile a,int edge)
        => roadArt.TryGetValue(a,out var node)&&node.Mesh is Mesh mesh&&RoadEdgeVertices(mesh,edge).Length==0;

    public bool RemoveSelectedRoad(SettlementTile expected)
    {
        if(IsMoving || buildType!=null || selected!=expected)return false;
        var anchor=Session.BridgeAt(expected);
        if(!Session.TryRemoveRoad(expected))return false;
        if(anchor is SettlementTile bridge)RemoveBridgeArt(bridge);
        else
        {
            if(roadArt.Remove(expected,out var node)){RemoveChild(node);node.QueueFree();}
            RefreshRoadTileAndNeighbors(expected);
        }
        RefreshRoadVehicles();
        InventoryChanged?.Invoke();
        InspectTile(expected);
        return true;
    }
    public SettlementTile? RoadRunStart {get;private set;}
    public SettlementSession.RoadRunTurn RoadRunCorner {get;private set;}
    public bool CanTurnRoadRun=>!Session.ManagementLocked && RoadRunStart is SettlementTile start &&
        selected is SettlementTile end && start.X!=end.X && start.Z!=end.Z &&
        Math.Abs((long)start.X-end.X)+Math.Abs((long)start.Z-end.Z)+1<=SettlementSession.MaxRoadRunLength;
    private readonly List<MeshInstance3D> roadRunPieces=new();
    private readonly Dictionary<BuildResult,StandardMaterial3D> roadRunMaterials=new();
    internal int VisibleRoadRunPieces=>roadRunPieces.Count(n=>n.Visible);
    public SettlementSession.RoadRunPreview? SelectedRoadRun=>buildType==RoadBuildType &&
        RoadRunStart is SettlementTile start && selected is SettlementTile end ?
        Session.PreviewRoadRun(start,end,RoadRunCorner):null;
    public bool CanStartRoadRun=>buildType==RoadBuildType && !Session.ManagementLocked &&
        selected is SettlementTile anchor && !Session.HasBridge(anchor) &&
        Session.PreviewRoadRun(anchor,anchor).Result is BuildResult.Allowed or
            BuildResult.NoSelection or BuildResult.InsufficientMaterials or BuildResult.StartingAccess;
    public void ToggleRoadRun()
    {
        if(RoadRunStart!=null)ResetRoadRun();
        else if(CanStartRoadRun)RoadRunStart=selected;
        if(selected is SettlementTile tile)InspectTile(tile);
    }
    public void TurnRoadRun()
    {
        if(!CanTurnRoadRun || selected is not SettlementTile end)return;
        RoadRunCorner=RoadRunCorner==SettlementSession.RoadRunTurn.RowFirst?
            SettlementSession.RoadRunTurn.ColumnFirst:SettlementSession.RoadRunTurn.RowFirst;
        InspectTile(end);
    }
    private void ResetRoadRun()
    {
        RoadRunStart=null;
        RoadRunCorner=SettlementSession.RoadRunTurn.None;
        HideRoadRunPreview();
    }
    private void HideRoadRunPreview()
    {
        foreach(var node in roadRunPieces)node.Visible=false;
    }
    private bool UpdateRoadRunPreview(SettlementSession.RoadRunPreview run)
    {
        HideRoadRunPreview();
        if(run.Cells.Count==0)return false;
        if(!roadRunMaterials.TryGetValue(run.Result,out var material))
        {
            material=new StandardMaterial3D
            {
                AlbedoColor=run.Result switch {
                    BuildResult.Allowed=>new Color("#196d71de"),
                    BuildResult.StartingAccess or BuildResult.InsufficientMaterials=>new Color("#d18b2deb"),
                    BuildResult.NoSelection=>new Color("#597788b8"),
                    _=>new Color("#a94444db")},
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency=BaseMaterial3D.TransparencyEnum.Alpha
            };
            roadRunMaterials.Add(run.Result,material);
        }
        var planned=run.Cells.Where(t=>Session.Region.CheckPlacement(t,1,1)==PlacementResult.Allowed &&
            !Session.HasBridge(t) && Session.BuildingAt(t)==null && !Session.HasRegionalCenter(t)).ToHashSet();
        int index=0;
        foreach(var cell in run.Cells)
        {
            if(!planned.Contains(cell))continue;
            if(index==roadRunPieces.Count)
            {
                var part=new MeshInstance3D{CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
                roadRunPieces.Add(part);AddChild(part);
            }
            var node=roadRunPieces[index++];
            int mask=RoadMask(cell);
            for(int edge=0;edge<4;edge++)
                if(planned.Contains(RoadNeighbor(cell,edge)))mask|=1<<edge;
            node.Mesh=GetRoadMesh(mask);node.MaterialOverride=material;
            node.Position=new Vector3(cell.X+.5f,.03f,cell.Z+.5f);node.Visible=true;
        }
        return selected is SettlementTile selectedCell && planned.Contains(selectedCell);
    }
    private BuildResult BuildRoadRun(SettlementTile start,SettlementTile end)
    {
        var run=Session.PreviewRoadRun(start,end,RoadRunCorner);
        if(run.Result!=BuildResult.Allowed)return run.Result;
        var result=Session.TryBuildRoadRun(start,end,RoadRunCorner);
        if(result!=BuildResult.Allowed)return result;
        ResetRoadRun();
        var touched=new HashSet<SettlementTile>();
        foreach(var cell in run.NewTiles)
        {
            touched.Add(cell);
            for(int edge=0;edge<4;edge++)touched.Add(RoadNeighbor(cell,edge));
        }
        foreach(var tile in touched)RefreshTransportTile(tile);
        RefreshRoadVehicles();
        InventoryChanged?.Invoke();InspectTile(end);
        return result;
    }
    private string? buildType;
    public string? SelectedBuildType => buildType;
    public void ClearInspection()
    {
        selected = null;
        ResetRoadRun();
        MovingBuildingId = null;
        MovingRegionalOrigin=null;
        RefreshRegionalCoverage();
        if (highlight != null) highlight.Visible = false;
        if (outline != null) outline.Visible = false;
        HideBridgePlacementPreview();
        HideTransportJoinPreview();
        if(roadPlacementPreview!=null)roadPlacementPreview.Visible=false;
        if(roadInspection!=null)roadInspection.Visible=false;
    }
    public BuildResult SelectedBuildResult => selected is SettlementTile tile && buildType != null
        ? (buildType==RoadBuildType?(SelectedRoadRun?.Result??Session.CheckRoad(tile)):buildType==BridgeBuildType?Session.CheckBridge(tile):
            RegionalType(buildType) is RegionalSpecialization specialization?Session.CheckRegionalCenter(tile,specialization):
            Session.CheckBuild(buildType, tile)) : BuildResult.NoSelection;
    public void SelectBuildType(string? type)
    {
        buildType = type;
        if(type!=RoadBuildType)ResetRoadRun();
        if (type != null){MovingBuildingId=null;MovingRegionalOrigin=null;}
        if (selected is SettlementTile tile) InspectTile(tile);
    }
    public BuildResult BuildSelected()
    {
        if (selected is not SettlementTile tile || buildType == null) return BuildResult.NoSelection;
        if(buildType==RoadBuildType && RoadRunStart is SettlementTile start)return BuildRoadRun(start,tile);
        var specialization=RegionalType(buildType);
        var result = buildType==RoadBuildType?Session.TryBuildRoad(tile):buildType==BridgeBuildType?Session.TryBuildBridge(tile):
            specialization is RegionalSpecialization kind?Session.TryBuildRegionalCenter(tile,kind):Session.TryBuild(buildType,tile);
        if (result != BuildResult.Allowed) return result;
        if(buildType==RoadBuildType){RefreshRoadTileAndNeighbors(tile);RefreshRoadVehicles();}
        else if(buildType==BridgeBuildType)
        {
            DrawBridge(Session.BridgeAt(tile)!.Value);RefreshRoadVehicles();
        }
        else if(specialization is RegionalSpecialization regional)DrawRegionalCenter(new(tile,regional));
        else
        {
            DrawExtraction(Session.BuildingAt(tile)!);
            if(roadArt.Count>0 && Session.InspectTransportVehicleStyle()!=roadVehicleStyle)RefreshRoadVehicles();
        }
        InventoryChanged?.Invoke();
        InspectTile(tile);
        return result;
    }
    public long AdvanceIndustrialSecond()
    {
        var prior=new Dictionary<long,int>();
        foreach(var b in Session.Buildings) prior[b.Id]=b.ElapsedSeconds;
        long credited = Session.AdvanceOneSecond();
        foreach(var b in Session.Buildings)
            if(!facilityIndicators.ContainsKey(b.Id) && buildingArt.TryGetValue(b.Id,out var visual))
            {
                var def=SettlementSession.Definition(b.TypeId);
                var stock=def.IsExtraction?Session.Inventory.Get(def.ResourceId):null;
                visual.State(def.IsManufacturing
                    ?Session.CheckManufacturing(b.Id)==ManufacturingStatus.Ready?"Work":"Blocked"
                    :stock!=null && stock.Quantity>=stock.Capacity!.Value?"Blocked"
                    :prior.TryGetValue(b.Id,out int elapsed) && elapsed!=b.ElapsedSeconds?"Work":"Idle");
            }
        RefreshFacilityActivity();
        IndustrialSecondAdvanced?.Invoke();
        if (credited != 0 || Session.InstalledPowerCapacity>0 ||
            Session.LastPowerTick?.Delivery.Demand>0 || (SelectedBuilding is ExtractionBuilding selectedFacility &&
            (SettlementSession.Definition(selectedFacility.TypeId).IsManufacturing || FacilityActivity.Applies(selectedFacility.TypeId))))
            InventoryChanged?.Invoke();
        if ((credited != 0 || IsHydroContext()) && selected is SettlementTile tile) UpdateHighlight(tile);
        return credited;
    }
    internal FacilityActivityIndicator? ActivityIndicator(long id)=>facilityIndicators.GetValueOrDefault(id);

    internal void RefreshFacilityActivity()
    {
        if(facilityIndicators.Count==0)return;
        foreach(var facility in Session.Buildings)
            if(facilityIndicators.TryGetValue(facility.Id,out var indicator))
                indicator.Set(FacilityActivity.Read(Session,facility));
    }

    private void DrawExtraction(ExtractionBuilding building)
    {
        var root = new Node3D { Position = new Vector3(building.Tile.X + .5f, 0, building.Tile.Z + .5f) };
        AddChild(root);
        buildingNodes.Add(building.Id, root);
        var p = Vector3.Zero;
        var color = building.TypeId switch
        {
            "lumber" => new Color("#926b43"), "quarry" => new Color("#a5a69c"),
            "copper-mine" => new Color("#c27b43"), "raw-warehouse" => new Color("#8b7558"),
            "crafted-warehouse" => new Color("#587d88"), "workshop" => new Color("#b68a55"), _ => new Color("#858fa0")
        };
        var art=SettlementModelArt.AttachFacility(root,building.TypeId) ??
            P0Art.Attach(root,"settlement",building.TypeId,Vector3.Zero,.98f,1.75f,
                expansion:SettlementSession.Definition(building.TypeId).IsGenerator || building.TypeId is "coal-mine" or "stone-processing-plant" or "oil-pump" or "liquid-storage-tank" or "smelter" or "oil-refinery" or "manufacturing-plant",
                recessFoundation:true);
        if(art!=null)
            buildingArt[building.Id]=art;
        else
        {
        Box(p + new Vector3(0, .08f, 0), new Vector3(.94f, .16f, .94f), new Color("#384955"), root);
        Box(p + new Vector3(0, .48f, 0), new Vector3(.8f, .65f, .72f), color, root);
        Box(p + new Vector3(0, .91f, 0), new Vector3(.9f, .17f, .82f), new Color("#4b5660"), root);
        }
        if(FacilityActivity.Applies(building.TypeId))
        {
            var beam=building.TypeId==FacilityActivity.Pump && art!=null && SettlementModelArt.HasMovingPump
                ?FacilityActivity.FindBeam(art.Pivot):null;
            var indicator=new FacilityActivityIndicator(root,beam);
            facilityIndicators.Add(building.Id,indicator);
            indicator.Set(FacilityActivity.Read(Session,building));
        }
        float starHeight=buildingArt.TryGetValue(building.Id,out var fitted)?fitted.FittedHeight+.25f:1.65f;
        buildingStars.Add(building.Id,TierStars.Create(root,starHeight,System.Math.Max(building.FuelEfficiencyNodes,System.Math.Max(building.MaterialEfficiencyNodes,System.Math.Max(building.PurchasedNodes,building.PowerEfficiencyNodes)))));
    }
    public UpgradeResult UpgradeSelected()
    {
        if (IsMoving || SelectedBuilding is not ExtractionBuilding b) return UpgradeResult.UnknownBuilding;
        var result = Session.TryUpgrade(b.Id);
        if (result == UpgradeResult.Allowed)
        {
            var updated=Session.BuildingAt(b.Tile)!;
            TierStars.Update(buildingStars[b.Id],System.Math.Max(updated.FuelEfficiencyNodes,System.Math.Max(updated.MaterialEfficiencyNodes,System.Math.Max(updated.PurchasedNodes,updated.PowerEfficiencyNodes))));
            InventoryChanged?.Invoke();
            InspectTile(b.Tile);
        }
        return result;
    }

    public UpgradeResult ResearchPowerSelected()
    {
        if(IsMoving || SelectedBuilding is not ExtractionBuilding b)return UpgradeResult.UnknownBuilding;
        var result=Session.TryResearchPower(b.Id);
        if(result==UpgradeResult.Allowed)
        {
            var updated=Session.BuildingAt(b.Tile)!;
            TierStars.Update(buildingStars[b.Id],System.Math.Max(updated.FuelEfficiencyNodes,System.Math.Max(updated.MaterialEfficiencyNodes,System.Math.Max(updated.PurchasedNodes,updated.PowerEfficiencyNodes))));
            InventoryChanged?.Invoke();InspectTile(b.Tile);
        }
        return result;
    }

    public UpgradeResult ResearchMaterialSelected()
    {
        if(IsMoving || SelectedBuilding is not ExtractionBuilding b)return UpgradeResult.UnknownBuilding;
        var result=Session.TryResearchMaterial(b.Id);
        if(result==UpgradeResult.Allowed)
        {
            var updated=Session.BuildingAt(b.Tile)!;
            TierStars.Update(buildingStars[b.Id],System.Math.Max(updated.FuelEfficiencyNodes,System.Math.Max(updated.MaterialEfficiencyNodes,System.Math.Max(updated.PurchasedNodes,updated.PowerEfficiencyNodes))));
            InventoryChanged?.Invoke();InspectTile(b.Tile);
        }
        return result;
    }

    public UpgradeResult ResearchFuelSelected()
    {
        if(IsMoving || SelectedBuilding is not ExtractionBuilding b)return UpgradeResult.UnknownBuilding;
        var result=Session.TryResearchFuel(b.Id);
        if(result==UpgradeResult.Allowed)
        {
            var updated=Session.BuildingAt(b.Tile)!;
            TierStars.Update(buildingStars[b.Id],System.Math.Max(updated.FuelEfficiencyNodes,System.Math.Max(updated.MaterialEfficiencyNodes,System.Math.Max(updated.PurchasedNodes,updated.PowerEfficiencyNodes))));
            InventoryChanged?.Invoke();InspectTile(b.Tile);
        }
        return result;
    }

    public bool BeginMove()
    {
        if(Session.ManagementLocked || IsMoving)return false;
        if(SelectedRegionalCenter is RegionalCenterProposal regional)
            MovingRegionalOrigin=regional.Tile;
        else if(SelectedBuilding is ExtractionBuilding building)
            MovingBuildingId=building.Id;
        else return false;
        SelectBuildType(null);
        return true;
    }
    public bool ConfirmMove()
    {
        if(selected is not SettlementTile target)return false;
        if(MovingRegionalOrigin is SettlementTile origin)
        {
            if(!regionalArt.TryGetValue(origin,out var root) || !Session.TryRelocateRegionalCenter(origin,target))return false;
            regionalArt.Remove(origin);regionalArt.Add(target,root);
            root.Position=new Vector3(target.X+.5f,0,target.Z+.5f);
            MovingRegionalOrigin=null;
            InspectTile(target);InventoryChanged?.Invoke();
            return true;
        }
        if (MovingBuildingId is not long id ||
            !Session.TryRelocate(new Dictionary<long, SettlementTile> { [id] = target })) return false;
        buildingNodes[id].Position = new Vector3(target.X + .5f, 0, target.Z + .5f);
        MovingBuildingId = null;
        InspectTile(target);
        return true;
    }
    public void CancelMove()
    {
        var origin=MovingRegionalOrigin??MovingFacility?.Tile;
        MovingBuildingId = null;
        MovingRegionalOrigin=null;
        if(origin is SettlementTile source)
        {
            if(selected!=source)PanCameraTo(new Vector3(source.X+.5f,0,source.Z+.5f));
            InspectTile(source);
        }
        else if (selected is SettlementTile tile) InspectTile(tile);
        else RefreshRegionalCoverage();
    }
    public bool DemolishSelected(long expectedId)
    {
        if (SelectedBuilding?.Id != expectedId || !Session.TryDemolish(expectedId)) return false;
        buildingArt.Remove(expectedId);
        facilityIndicators.Remove(expectedId);
        buildingStars.Remove(expectedId);
        if(roadArt.Count>0 && Session.InspectTransportVehicleStyle()!=roadVehicleStyle)RefreshRoadVehicles();
        if (buildingNodes.Remove(expectedId, out var node))
        {
            node.Visible = false;
            node.QueueFree();
        }
        InventoryChanged?.Invoke();
        if (selected is SettlementTile tile) InspectTile(tile);
        return true;
    }
    private Camera3D camera = null!;
    private DirectionalLight3D daylight = null!;
    private MeshInstance3D highlight = null!;
    private Node3D outline = null!;
    private readonly List<MeshInstance3D> outlineEdges = new();
    private readonly Dictionary<SettlementTile, Node3D> vegetation = new();
    private SettlementTile? selected;
    private int previewWidth = 1;
    private bool rotated;
    public bool CanClearSelected => selected is SettlementTile tile && (previewWidth == 1 || buildType != null) &&
        region.OwnsTile(tile) && region.TerrainAt(tile) == SettlementTerrain.Vegetation;
    public string? SelectedManagement => selected is SettlementTile tile ? region.ManagementBuildingAt(tile) : null;
    public int RenderedManagementBuildings { get; private set; }
    public string? SelectedResource => SelectedDeposit?.ResourceId;
    internal SettlementDeposit? SelectedDeposit
    {
        get
        {
            if(selected is not SettlementTile tile)return null;
            foreach(var deposit in region.PreviewDeposits)if(deposit.Tile==tile)return deposit;
            return null;
        }
    }
    private Vector3 focus = new(8, 0, 8);
    public event Action<SettlementTile, PlacementResult>? TileSelected;
    public int RenderedDeposits { get; private set; }
    public bool IsReady => camera != null && WorldLighting.IsConfigured(camera,daylight) && highlight != null && RenderedDeposits == region.PreviewDeposits.Count && RenderedManagementBuildings == 3;

    public override void _Ready()
    {
        daylight=WorldLighting.CreateSun(-35f);
        AddChild(daylight);
        SetRiverMargin();
        for(int z=-region.PlotRadius;z<=region.PlotRadius;z++)
            for(int x=-region.PlotRadius;x<=region.PlotRadius;x++)
            {
                int ox=x*StartingRegion.PlotSize,oz=z*StartingRegion.PlotSize;
                plotGround.Add(new(x,z),DrawPlotSlab(new(x,z),ox,oz));
            }
        RefreshTerritoryArt();
        hillArt=HasDepositPack("Hills")?ReadLocalDeposit("Hills",bundledOnly:true):null;
        for (int z = region.MinimumTile; z < region.MaximumTileExclusive; z++)
            for (int x = region.MinimumTile; x < region.MaximumTileExclusive; x++)
            {
                var pos = new Vector3(x + .5f, 0, z + .5f);
                switch (region.TerrainAt(new(x, z)))
                {
                    case SettlementTerrain.Vegetation: vegetation.Add(new(x, z), Tree(pos)); break;
                    case SettlementTerrain.Rock:
                        DrawRockKnoll(new(x,z),pos);
                        break;
                }
            }
        // Reviewed deposits and hills are also the first choice in the icon build,
        // which stages the older environment overlays alongside these packs.
        bool reviewedTerrain=HasDepositPack("Wood") || HasDepositPack("Copper");
        foreach (var deposit in region.PreviewDeposits)
        {
            var p = new Vector3(deposit.Tile.X + .5f, 0, deposit.Tile.Z + .5f);
            if(reviewedTerrain && TryLocalDepositArt(deposit.ResourceId,p,bundledOnly:true)!=null)
            {
                RenderedDeposits++;
                continue;
            }
            var model=P0Art.Attach(this,"environment",deposit.ResourceId,p,.96f,1.45f,
                expansion:deposit.ResourceId is "coal" or "oil",emphasizeHeight:true);
            if(model==null)DrawDepositFallback(deposit.ResourceId,p);
            else if(DepositStem(deposit.ResourceId)!=null)optionalDepositModels[deposit.Tile]=model.Pivot;
            RenderedDeposits++;
        }
        RefreshHeadquartersArt();
        RenderedManagementBuildings = 1;
        DrawCenter(StartingRegion.TowerResearchOrigin, new Color("#527d9b"), true);
        DrawCenter(StartingRegion.CommandersOrigin, new Color("#99734d"), false);
        highlight = Box(new Vector3(0, .08f, 0), new Vector3(.9f, .07f, .9f), new Color("#82e5a0"));
        highlight.Visible = false;
        outline = new Node3D { Visible = false };
        AddChild(outline);
        foreach (var edge in new[] { new Vector3(0,0,-.47f), new Vector3(0,0,.47f), new Vector3(-.47f,0,0), new Vector3(.47f,0,0) })
        {
            var size = edge.X == 0 ? new Vector3(.96f,.035f,.035f) : new Vector3(.035f,.035f,.96f);
            outlineEdges.Add(Box(edge, size, new Color("#82e5a0"), outline));
        }
        camera = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = 24f,
            Environment=WorldLighting.CreateEnvironment() };
        AddChild(camera);
        ResetCamera();
        camera.Current = true;
        foreach(var building in Session.Buildings) DrawExtraction(building);
        RestoreHydroArt();
        foreach(var tile in Session.Roads)DrawRoad(tile);
        foreach(var bridge in Session.Bridges)DrawBridge(bridge);
        foreach(var center in Session.RegionalCenters)DrawRegionalCenter(center);
        RefreshRoadVehicles();
        worldReticle=WorldReticle.Create(this);
        P0Art.Report();
    }

    public void RefreshHeadquartersArt()
    {
        // The private visual set follows the early HQ levels. Older overlays
        // still use their historical upgrade bands when the set is absent.
        int tier=SettlementModelArt.HasHeadquartersStages
            ?Math.Clamp(Session.HeadquartersLevel,1,4):Math.Clamp(Session.MaximumUpgradeTier,1,4);
        if(headquartersArtRoot!=null && headquartersArtTier==tier)return;
        if(headquartersArtRoot!=null)
        {
            RemoveChild(headquartersArtRoot);
            headquartersArtRoot.QueueFree();
        }
        var root=new Node3D {Position=new Vector3(8,0,8)};
        AddChild(root);
        headquartersArtRoot=root;headquartersArtTier=tier;
        authoredLandmarks.Remove("hq");
        if(SettlementModelArt.Attach(root,SettlementModelArt.HeadquartersId(tier),Vector3.Zero) is {} authoredHq)
        {
            authoredLandmarks["hq"]=authoredHq;
            landmarkSources["hq"]="authored";
            return;
        }
        P0Visual? art=tier==1?null:P0Art.Attach(root,"settlement",$"hq-t{tier}",Vector3.Zero,1.98f,2.8f,expansion:true,recessFoundation:true);
        string source=art!=null?$"expansion-t{tier}":"prototype";
        art??=P0Art.Attach(root,"settlement","hq",Vector3.Zero,1.98f,2.8f,recessFoundation:true);
        landmarkSources["hq"]=art==null?"fallback":source;
        if(art==null)
        {
            Box(new Vector3(0,.18f,0),new Vector3(1.96f,.36f,1.96f),new Color("#37495c"),root);
            Box(new Vector3(0,.95f,0),new Vector3(1.5f,1.2f,1.5f),new Color("#c3b49a"),root);
            Box(new Vector3(0,1.64f,0),new Vector3(1.7f,.2f,1.75f),new Color("#435b75"),root);
            Box(new Vector3(0,1.95f,0),new Vector3(.7f,.45f,.7f),new Color("#7198b5"),root);
        }
    }
    private void DrawCenter(SettlementTile origin, Color color, bool research)
    {
        var p = new Vector3(origin.X + 1, 0, origin.Z + 1);
        string id=research?"tower-research":"commanders";
        if(SettlementModelArt.Attach(this,id,p) is {} authored)
        {
            authoredLandmarks[id]=authored;
            landmarkSources[id]="authored";
        }
        else if(P0Art.Attach(this,"settlement",id,p,1.98f,2.8f,recessFoundation:true)!=null)
            landmarkSources[id]="prototype";
        else
        {
        landmarkSources[id]="fallback";
        Box(p + new Vector3(0, .15f, 0), new Vector3(1.96f, .3f, 1.96f), new Color("#384955"));
        Box(p + new Vector3(0, .7f, 0), new Vector3(1.65f, .9f, 1.55f), new Color("#b3b9ae"));
        Box(p + new Vector3(0, 1.2f, 0), new Vector3(1.8f, .18f, 1.75f), color);
        if (research)
        {
            Box(p + new Vector3(0, 1.6f, 0), new Vector3(.18f, .65f, .18f), color);
            Box(p + new Vector3(0, 1.95f, 0), new Vector3(.7f, .14f, .7f), color);
        }
        else
        {
            Box(p + new Vector3(-.46f, 1.5f, 0), new Vector3(.36f, .55f, .36f), color);
            Box(p + new Vector3(.46f, 1.5f, 0), new Vector3(.36f, .55f, .36f), color);
        }
        }
        RenderedManagementBuildings++;
    }

    public void ResetCamera()
    {
        focus = new Vector3(8, 0, 8);
        camera.Size = 24f;
        PositionCamera();
    }

    // Same bounded camera path for keyboard, controller and mouse drag.
    // Keep the historical center margins and zoom exactly for nine-plot saves.
    internal void PanCameraTo(Vector3 target)
    {
        float margin=StartingRegion.PlotSize/2f;
        focus=new Vector3(Math.Clamp(target.X,region.MinimumTile+margin,region.MaximumTileExclusive-margin),0,
            Math.Clamp(target.Z,region.MinimumTile+margin,region.MaximumTileExclusive-margin));
        PositionCamera();
    }
    internal void SetCameraZoom(float requested)=>camera.Size=Math.Clamp(requested,8f,MaximumCameraZoom);

    private bool GroundUnderPointer(Vector2 point,out Vector3 ground)
    {
        var origin=camera.ProjectRayOrigin(point);
        var direction=camera.ProjectRayNormal(point);
        ground=default;
        if(Mathf.Abs(direction.Y)<.0001f)return false;
        float distance=-origin.Y/direction.Y;
        if(distance<0)return false;
        ground=origin+direction*distance;
        return true;
    }

    private void ZoomTowardPointer(Vector2 point,bool inward)
    {
        bool anchored=GroundUnderPointer(point,out var start);
        float previous=camera.Size;
        const float step=.88f;
        SetCameraZoom(inward?previous*step:previous/step);
        if(camera.Size!=previous && anchored && GroundUnderPointer(point,out var end))
            PanCameraTo(focus+(start-end));
    }

    private void PositionCamera()
    {
        camera.Position = focus + new Vector3(16, 25, 22);
        camera.LookAt(focus, Vector3.Up);
    }

    public override void _Process(double delta)
    {
        if (camera == null) return;
        RefreshHeadquartersArt();
        industrialSeconds += delta;
        // Retain elapsed backlog, but bound work per rendered frame.
        for (int i = 0; i < 8 && industrialSeconds >= 1; i++)
        {
            industrialSeconds -= 1;
            AdvanceIndustrialSecond();
        }
        foreach(var indicator in facilityIndicators.Values)indicator.Animate(delta);
        if (!WorldInteractionEnabled) return;
        UpdateRoadVehicles(delta);
        var focused = GetViewport().GuiGetFocusOwner();
        if(WorldCursorActive && focused!=null) EndWorldCursor(false);
        if (focused is LineEdit || focused is TextEdit) return;
        bool arrows = focused == null;
        float x = 0, z = 0;
        if (Input.IsPhysicalKeyPressed(Key.A) || (arrows && Input.IsPhysicalKeyPressed(Key.Left))) x--;
        if (Input.IsPhysicalKeyPressed(Key.D) || (arrows && Input.IsPhysicalKeyPressed(Key.Right))) x++;
        if (Input.IsPhysicalKeyPressed(Key.W) || (arrows && Input.IsPhysicalKeyPressed(Key.Up))) z--;
        if (Input.IsPhysicalKeyPressed(Key.S) || (arrows && Input.IsPhysicalKeyPressed(Key.Down))) z++;
        var keyboard=new Vector2(x,z);
        if(keyboard.LengthSquared()>1) keyboard=keyboard.Normalized();
        var axis=keyboard+CameraGamepad.Pan();
        if(axis.LengthSquared()>1) axis=axis.Normalized();
        SetCameraZoom(camera.Size*CameraGamepad.ZoomFactor(delta));
        if(axis==Vector2.Zero) return;
        var right = camera.GlobalTransform.Basis.X; right.Y = 0;
        var back = camera.GlobalTransform.Basis.Z; back.Y = 0;
        var move = right.Normalized() * axis.X + back.Normalized() * axis.Y;
        PanCameraTo(focus + move * (float)delta * camera.Size * .65f);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (camera == null || !WorldInteractionEnabled) return;
        if(@event is InputEventJoypadButton joy && joy.Pressed && HandleWorldGamepad(joy.ButtonIndex))
        {GetViewport().SetInputAsHandled();return;}
        if(@event is InputEventMouseButton mousePress && mousePress.Pressed) EndWorldCursor(false);
        if (@event is InputEventMouseMotion motion && Input.IsMouseButtonPressed(MouseButton.Middle))
        {
            // Work in projected ground coordinates: flattening the
            // isometric camera axes makes vertical drags slip on the grid.
            if(GroundUnderPointer(motion.Position-motion.Relative,out var start) &&
                GroundUnderPointer(motion.Position,out var end))
                PanCameraTo(focus+(start-end));
            GetViewport().SetInputAsHandled();
            return;
        }
        if (@event is not InputEventMouseButton mouse || !mouse.Pressed) return;
        if (mouse.ButtonIndex == MouseButton.WheelUp || mouse.ButtonIndex == MouseButton.WheelDown)
        {
            ZoomTowardPointer(mouse.Position,mouse.ButtonIndex==MouseButton.WheelUp);
            GetViewport().SetInputAsHandled();
            return;
        }
        if (mouse.ButtonIndex != MouseButton.Left) return;
        GetViewport().GuiReleaseFocus();
        var origin = camera.ProjectRayOrigin(mouse.Position);
        var direction = camera.ProjectRayNormal(mouse.Position);
        if (Math.Abs(direction.Y) < .0001f) return;
        float distance = -origin.Y / direction.Y;
        if (distance < 0) return;
        var point = origin + direction * distance;
        var tile = new SettlementTile(Mathf.FloorToInt(point.X), Mathf.FloorToInt(point.Z));
        InspectTile(PickRaisedMeshOrGround(origin,direction,point,tile));
        GetViewport().SetInputAsHandled();
    }

    public void SetFootprint(bool large)
    {
        previewWidth = large ? 2 : 1;
        if (selected is SettlementTile tile) InspectTile(tile);
    }

    public void RotateFootprint()
    {
        rotated = !rotated;
        if (selected is SettlementTile tile) InspectTile(tile);
    }

    public PlacementResult InspectTile(SettlementTile tile)
    {
        selected = tile;
        var result = Session.CheckPlacement(tile, buildType == null && !IsMoving ? previewWidth : 1, 1, buildType == null && !IsMoving && rotated);
        UpdateHighlight(tile);
        RefreshRegionalCoverage();
        TileSelected?.Invoke(tile, result);
        return result;
    }

    private void UpdateHighlight(SettlementTile tile)
    {
        var result = Session.CheckPlacement(tile, buildType == null && !IsMoving ? previewWidth : 1, 1, buildType == null && !IsMoving && rotated);
        bool fixedFootprint = buildType != null || IsMoving;
        int width = fixedFootprint || rotated ? 1 : previewWidth;
        int depth = fixedFootprint ? 1 : rotated ? previewWidth : 1;
        highlight.Visible = region.ContainsTile(tile);
        highlight.Position = new Vector3(tile.X + width * .5f, .08f, tile.Z + depth * .5f);
        highlight.Scale = new Vector3(width, 1, depth);
        var color = IsMoving
            ? (CanConfirmMove ? new Color("#82e5a0") : new Color("#ee8475"))
            : result switch
            {
                PlacementResult.Allowed => buildType == null || SelectedBuildResult == BuildResult.Allowed ? new Color("#82e5a0") : new Color("#ee8475"),
                PlacementResult.NeedsClearing => new Color("#efc45b"),
                _ => new Color("#ee8475")
            };
        highlight.Visible = region.ContainsTile(tile) && result == PlacementResult.Allowed;
        var material=Material(color);
        if(highlight.MaterialOverride!=material) highlight.MaterialOverride=material;
        bool bridgeHighlight=UpdateBridgeHighlight(tile);
        bool runShapeVisible=false;
        if(SelectedRoadRun is SettlementSession.RoadRunPreview run)
        {
            if(roadPlacementPreview!=null)roadPlacementPreview.Visible=false;
            runShapeVisible=UpdateRoadRunPreview(run);
            material=Material(BridgePreviewTint(run.Result));
            highlight.Visible=false;
        }
        else if(buildType==RoadBuildType)
        {
            HideRoadRunPreview();
            var roadTint=UpdateRoadPlacementPreview(tile);
            // A removable tree is a temporary blocker, not a rejected site.
            material=Material(result==PlacementResult.NeedsClearing && CanClearSelected &&
                !Session.ManagementLocked ? color : roadTint);
            highlight.Visible=false;
        }
        else if(roadPlacementPreview!=null)roadPlacementPreview.Visible=false;
        bool installedRoad=UpdateInstalledRoadInspection(tile);
        if(bridgeHighlight || installedRoad)highlight.Visible=false;
        bool roadShapeVisible=runShapeVisible || (buildType==RoadBuildType && roadPlacementPreview?.Visible==true);
        outline.Visible = region.ContainsTile(tile) && !bridgeHighlight && !roadShapeVisible && !installedRoad;
        outline.Position = new Vector3(tile.X + width * .5f, .12f, tile.Z + depth * .5f);
        if(TryHydroOutline(tile,out var hydroAnchor,out var hydroColor))
        {
            width=SettlementHydro.Width;depth=SettlementHydro.Depth;
            outline.Position=new Vector3(hydroAnchor.X+width*.5f,.12f,hydroAnchor.Z+depth*.5f);
            material=Material(hydroColor);
            highlight.Visible=false;
        }
        outline.Scale = new Vector3(width, 1, depth);
        foreach(var edge in outlineEdges)
            if(edge.MaterialOverride!=material) edge.MaterialOverride=material;
    }

    internal bool IsClearingHintAmber()
        =>outline.Visible && outlineEdges.All(edge=>edge.MaterialOverride is StandardMaterial3D material &&
            material.AlbedoColor==new Color("#efc45b"));

    public bool ClearSelectedVegetation()
    {
        if (!CanClearSelected || selected is not SettlementTile tile || !Session.TryClear(tile)) return false;
        if (vegetation.Remove(tile, out var tree))
        {
            tree.Visible = false;
            tree.QueueFree();
        }
        InspectTile(tile);
        return true;
    }

    private StandardMaterial3D Material(Color color)
    {
        if(!palette.TryGetValue(color,out var material))
        {
            material=new StandardMaterial3D {AlbedoColor=color,Roughness=.9f};
            palette.Add(color,material);
        }
        return material;
    }
    private MeshInstance3D Box(Vector3 position, Vector3 size, Color color, Node3D? parent = null)
    {
        if(!boxMeshes.TryGetValue(size,out var mesh))
        {
            mesh=new BoxMesh {Size=size};
            boxMeshes.Add(size,mesh);
        }
        var node = new MeshInstance3D { Mesh = mesh, Position = position, MaterialOverride = Material(color) };
        (parent ?? this).AddChild(node);
        return node;
    }
    private Node3D Tree(Vector3 position)
    {
        var tree = new Node3D { Position = position };
        AddChild(tree);
        var tile=new SettlementTile(Mathf.FloorToInt(position.X),Mathf.FloorToInt(position.Z));
        if(AddBiomeVegetation(tree,tile))return tree;
        if(P0Art.Attach(tree,"environment","vegetation",Vector3.Zero,.94f,1.65f,emphasizeHeight:true)!=null) return tree;
        AddVegetationFallback(tree,tile);
        return tree;
    }
}
