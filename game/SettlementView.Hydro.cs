using Godot;
using Tower.Core;
using System.Collections.Generic;

namespace Tower.Game;

public partial class SettlementView
{
    private sealed record HydroVisual(Node3D Root, Node3D Rotor, MeshInstance3D Wake, Tween Spin);
    private readonly Dictionary<SettlementTile,HydroVisual> hydroArt=new();
    internal int RenderedHydroPlants=>hydroArt.Count;

    internal bool IsHydroContext()
        => !IsMoving && SelectedBuildType==null && !SelectedBridge && SelectedTile is SettlementTile tile &&
            Session.Region.OwnsTile(tile) && Session.Region.TerrainAt(tile)==SettlementTerrain.Water;

    private static readonly Color HydroBuildableColor=new("#82e5a0");
    private static readonly Color HydroBlockedColor=new("#ee8475");
    private static readonly Color HydroSelectedColor=new("#84d9ed");

    private bool TryHydroOutline(SettlementTile tile,out SettlementTile anchor,out Color color)
    {
        anchor=tile;color=HydroBlockedColor;
        if(SelectedTile!=tile || !IsHydroContext())return false;
        if(Session.HydroAt(tile) is SettlementTile installed)
        {
            anchor=installed;color=HydroSelectedColor;
        }
        else if(Session.CheckHydro(tile)==BuildResult.Allowed)color=HydroBuildableColor;
        return true;
    }

    // Native smoke only: select/inspect through the real view with a borrowed
    // synthetic session, never opening or modifying the player's save.
    internal bool VerifyHydroSelectionOutline()
    {
        if(DisplayServer.GetName()!="headless"||!Session.Region.HasRiverFrontier)return false;
        var original=Session;
        var priorSelection=SelectedTile;
        bool bends=original.Region.LayoutVersion==StartingRegion.RiverBendLayoutVersion;
        var fixture=new SettlementSession(expandedWorld:true,worldSeed:1000,riverFrontier:true,riverBends:bends);
        var anchor=new SettlementTile(0,StartingRegion.FrontierRiverStartZ);
        int south=StartingRegion.FrontierRiverEndZ;
        if(bends)
        {
            bool found=false;
            for(int x=0;x<fixture.Region.MaximumTileExclusive-1;x++)
            {
                if(!fixture.Region.TryGetRiverCrossSection(x,out int north,out south)||
                    !fixture.Region.TryGetRiverCrossSection(x+1,out int nextNorth,out int nextSouth)||
                    north==StartingRegion.FrontierRiverStartZ||north!=nextNorth||south!=nextSouth)continue;
                anchor=new(x,north);found=true;break;
            }
            if(!found)return false;
        }
        var methods=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance|
            System.Reflection.BindingFlags.Static;
        bool createdSyntheticArt=false;
        var priorFocus=focus;
        float priorZoom=camera.Size;
        try
        {
            var sessionType=typeof(SettlementSession);
            if(sessionType.GetMethod("CaptureSaveState",methods)?.Invoke(fixture,null) is not SettlementSaveState raw ||
                raw.Territory is not { } territories)return false;
            raw.Quantities["wood"]=20;raw.Quantities["processed-stone"]=12;raw.Quantities["copper-wire"]=6;
            var ownedPlots=new HashSet<SettlementTile>{new(0,0)};
            for(int dx=0;dx<SettlementHydro.Width;dx++)
            {
                var plot=StartingRegion.PlotOf(new(anchor.X+dx,anchor.Z));
                for(int x=0;x<=plot.X;x++)ownedPlots.Add(new(x,0));
                for(int z=plot.Z;z<0;z++)ownedPlots.Add(new(plot.X,z));
            }
            var owned=raw with { Experience=70, HeadquartersLevel=3, HighestStarterVictory=2,
                Territory=territories with {OwnedPlots=System.Linq.Enumerable.ToArray(ownedPlots)}};
            if(sessionType.GetMethod("RestoreSaveState",methods)?.Invoke(null,new object[]{owned}) is not SettlementSession test)
                return false;
            Session=test;
            bool Drawn(SettlementTile at,Color color)
            {
                if(!outline.Visible || highlight.Visible || outline.Scale!=new Vector3(2,1,2) ||
                    outline.Position!=new Vector3(at.X+1,.12f,at.Z+1))return false;
                foreach(var edge in outlineEdges)
                    if(edge.MaterialOverride is not StandardMaterial3D mat || mat.AlbedoColor!=color)return false;
                return outlineEdges.Count==4;
            }
            string before=test.Fingerprint();
            InspectTile(anchor);
            if(test.CheckHydro(anchor)!=BuildResult.Allowed||!Drawn(anchor,HydroBuildableColor))return false;
            var dryEdge=new SettlementTile(anchor.X,south-1);
            InspectTile(dryEdge);
            if(test.CheckHydro(dryEdge)!=BuildResult.InvalidTerrain||!Drawn(dryEdge,HydroBlockedColor)||
                before!=test.Fingerprint())return false;
            if(bends)
            {
                InspectTile(anchor);
                if(hydroArt.ContainsKey(anchor))return false;
                var result=BuildSelectedHydro(anchor);
                createdSyntheticArt=hydroArt.ContainsKey(anchor);
                if(result!=BuildResult.Allowed||!createdSyntheticArt)return false;
                string built=test.Fingerprint();
                if(!VerifyHydroModelFootprint(actualStation:anchor)||built!=test.Fingerprint())return false;
            }
            else if(test.TryBuildHydro(anchor)!=BuildResult.Allowed)return false;
            string installed=test.Fingerprint();
            InspectTile(new SettlementTile(anchor.X+1,anchor.Z+1));
            if(!Drawn(anchor,HydroSelectedColor)||test.Fingerprint()!=installed)return false;
            if(bends)
            {
                // Center of the visible far cap: its ray reaches the ground
                // one tile beyond the model, on the northern bank.
                var cap=hydroArt[anchor].Root.ToGlobal(new Vector3(-.01f,.715f,-.644f));
                var cameraOffset=new Vector3(16,25,22);
                var bank=cap-cameraOffset*(cap.Y/cameraOffset.Y);
                if(test.HydroAt(new(Mathf.FloorToInt(bank.X),Mathf.FloorToInt(bank.Z)))!=null)return false;
                foreach(float zoom in new[]{8f,14f})
                {
                    SetCameraZoom(zoom);
                    PanCameraTo(new Vector3(anchor.X+1,0,anchor.Z+1));
                    using var click=new InputEventMouseButton
                        { ButtonIndex=MouseButton.Left, Pressed=true, Position=camera.UnprojectPosition(cap) };
                    _UnhandledInput(click);
                    if(SelectedTile is not SettlementTile mouseTile || test.HydroAt(mouseTile)!=anchor)
                    {
                        GD.PushError($"Visible hydro cap should select its plant, not {SelectedTile}, at zoom={zoom}.");
                        return false;
                    }
                    PanCameraTo(bank);
                    HandleWorldGamepad(JoyButton.Y);
                    bool inspected=HandleWorldGamepad(JoyButton.A);
                    HandleWorldGamepad(JoyButton.B);
                    if(!inspected || SelectedTile is not SettlementTile padTile || test.HydroAt(padTile)!=anchor)
                        return false;
                }
                var bankTile=new SettlementTile(Mathf.FloorToInt(bank.X),Mathf.FloorToInt(bank.Z));
                SelectBuildType(RoadBuildType);
                using var roadClick=new InputEventMouseButton
                    { ButtonIndex=MouseButton.Left, Pressed=true, Position=camera.UnprojectPosition(cap) };
                _UnhandledInput(roadClick);
                if(SelectedTile!=bankTile)return false;
                SelectBuildType(null);
                InspectTile(new SettlementTile(anchor.X+1,anchor.Z+1));
                if(!Drawn(anchor,HydroSelectedColor)||test.Fingerprint()!=installed)return false;
                GD.Print("TOWER_INSTALLED_HYDRO_TARGETING_OK mouse=true controller=true zooms=2 road_grid=true");
            }
            // Leave hydro context and return to the regular 1x1 view.
            InspectTile(new SettlementTile(6,6));
            return outline.Scale==Vector3.One&&test.Fingerprint()==installed;
        }
        finally
        {
            if(createdSyntheticArt)DestroyHydroArt(anchor);
            Session=original;
            SelectBuildType(null);
            PanCameraTo(priorFocus);SetCameraZoom(priorZoom);
            if(priorSelection is SettlementTile tile)InspectTile(tile);else ClearInspection();
        }
    }

    internal BuildResult BuildSelectedHydro(SettlementTile expected)
    {
        if(!IsHydroContext() || SelectedTile!=expected)return BuildResult.NoSelection;
        var result=Session.TryBuildHydro(expected);
        if(result!=BuildResult.Allowed)return result;
        DrawHydroPlant(expected);
        InventoryChanged?.Invoke();
        InspectTile(expected);
        return result;
    }

    internal bool RemoveSelectedHydro(SettlementTile expectedAnchor)
    {
        if(!IsHydroContext() || SelectedTile is not SettlementTile selectedTile ||
            Session.HydroAt(selectedTile)!=expectedAnchor || !Session.TryRemoveHydro(selectedTile))return false;
        DestroyHydroArt(expectedAnchor);
        InventoryChanged?.Invoke();
        InspectTile(selectedTile);
        return true;
    }

    private void RestoreHydroArt()
    {
        foreach(var anchor in Session.HydroPlants)DrawHydroPlant(anchor);
    }

    private void DestroyHydroArt(SettlementTile anchor)
    {
        if(!hydroArt.Remove(anchor,out var visual))return;
        visual.Spin.Kill();
        RemoveChild(visual.Root);
        visual.Root.QueueFree();
    }

    // Development-only native witness. Check actual mesh vertices through each
    // node’s transform and the wheel's complete rotational envelope, not just
    // four sample frames. No gameplay or saved-state mutation.
    internal bool VerifyHydroModelFootprint(SettlementTile? actualStation=null)
    {
        if(DisplayServer.GetName()!="headless")return false;
        var anchor=actualStation??new SettlementTile(0,StartingRegion.FrontierRiverStartZ);
        if(actualStation.HasValue)
        {
            if(!hydroArt.ContainsKey(anchor)||
                !Session.Region.TryGetRiverCrossSection(anchor.X,out int north,out _)||
                (Session.Region.LayoutVersion==StartingRegion.RiverBendLayoutVersion&&
                    north==StartingRegion.FrontierRiverStartZ))return false;
            for(int dx=0;dx<SettlementHydro.Width;dx++)
            for(int dz=0;dz<SettlementHydro.Depth;dz++)
            {
                var tile=new SettlementTile(anchor.X+dx,anchor.Z+dz);
                if(!Session.Region.OwnsTile(tile)||!Session.Region.IsRiverTile(tile)||
                    Session.HydroAt(tile)!=anchor)return false;
            }
        }
        else
        {
            if(hydroArt.ContainsKey(anchor))return false;
            DrawHydroPlant(anchor);
        }
        var visual=hydroArt[anchor];
        try
        {
            if(visual.Root.Position!=new Vector3(anchor.X+SettlementHydro.Width*.5f,0,anchor.Z+SettlementHydro.Depth*.5f))return false;
            bool sawFixed=false,sawMoving=false;
            bool Check(Node3D node,Transform3D parent,bool rotating)
            {
                bool pivot=node==visual.Rotor;
                rotating|=pivot;
                var transform=pivot?Transform3D.Identity:parent*node.Transform;
                if(node is MeshInstance3D drawn && drawn.Mesh is { } mesh)
                {
                    sawMoving|=rotating;sawFixed|=!rotating;
                    var bounds=mesh.GetAabb();
                    for(int i=0;i<8;i++)
                    {
                        Vector3 vertex=transform*bounds.GetEndpoint(i);
                        float x=rotating?Mathf.Abs(visual.Rotor.Position.X)+
                            Mathf.Sqrt(vertex.X*vertex.X+vertex.Y*vertex.Y):Mathf.Abs(vertex.X);
                        float z=rotating?Mathf.Abs(visual.Rotor.Position.Z+vertex.Z):Mathf.Abs(vertex.Z);
                        if(x>SettlementHydro.Width*.5f+.0001f||z>SettlementHydro.Depth*.5f+.0001f)return false;
                    }
                }
                foreach(Node child in node.GetChildren())
                    if(child is Node3D spatial && !Check(spatial,transform,rotating))return false;
                return true;
            }
            foreach(Node child in visual.Root.GetChildren())
                if(child is Node3D spatial && !Check(spatial,Transform3D.Identity,false))return false;
            // Inspect the actual wake geometry and animation resource, not a
            // formula prediction: the overlay must stay within the reserved cells.
            var wake=visual.Wake;
            if(wake.GetParent()!=visual.Root||wake.Mesh is not PlaneMesh plane||
                wake.Position!=new Vector3(0,HydroWakeSurfaceY,0)||wake.Rotation!=Vector3.Zero||
                plane.Size.X>=SettlementHydro.Width||plane.Size.Y>=SettlementHydro.Depth||
                plane.Size.X<1.5f||plane.Size.Y<.8f||
                wake.MaterialOverride is not ShaderMaterial wakeMaterial||
                wakeMaterial.Shader?.ResourcePath!="res://art/settlement-hydro-wake.gdshader")return false;
            float wakeBefore=wakeMaterial.GetShaderParameter("wheel_phase").AsSingle();
            var before=visual.Rotor.Rotation.Z;
            visual.Spin.CustomStep(.3);
            float wakeAfter=wakeMaterial.GetShaderParameter("wheel_phase").AsSingle();
            bool animated=sawFixed && sawMoving && !Mathf.IsEqualApprox(before,visual.Rotor.Rotation.Z) &&
                !Mathf.IsEqualApprox(wakeBefore,wakeAfter) && Mathf.IsEqualApprox(wakeAfter,visual.Rotor.Rotation.Z);
            if(animated)GD.Print(actualStation.HasValue?"TOWER_HYDRO_INSTALLED_WAKE_NATIVE_OK":"TOWER_HYDRO_WAKE_NATIVE_OK");
            return animated;
        }
        finally { if(!actualStation.HasValue)DestroyHydroArt(anchor); }
    }

    // Resolve only solid visible station geometry. The wake and open channel
    // are not hit targets. Construction mode keeps the original grid pick.
    private SettlementTile PickInstalledHydro(Vector3 top,Vector3 ground,SettlementTile tile,float nearest)
    {
        foreach(var (anchor,visual) in hydroArt)
        {
            if(Session.HydroAt(anchor)!=anchor)continue;
            var bounds=new Aabb(new Vector3(anchor.X,0,anchor.Z),
                new Vector3(SettlementHydro.Width,RaisedPickHeight,SettlementHydro.Depth));
            if(!bounds.IntersectsSegment(top,ground))continue;
            Scan(visual.Root,visual.Wake,anchor);
        }
        return tile;

        void Scan(Node3D node,MeshInstance3D wake,SettlementTile anchor)
        {
            if(!node.Visible || node==wake)return;
            if(node is MeshInstance3D instance && instance.Mesh is { } mesh)
            {
                var from=instance.ToLocal(top);
                var to=instance.ToLocal(ground);
                if(mesh.GetAabb().IntersectsSegment(from,to))
                {
                    var faces=mesh.GetFaces();
                    for(int i=0;i<faces.Length;i+=3)
                    {
                        using var hit=Geometry3D.SegmentIntersectsTriangle(from,to,faces[i],faces[i+1],faces[i+2]);
                        if(hit.VariantType==Variant.Type.Nil)continue;
                        float distance=top.DistanceSquaredTo(instance.ToGlobal(hit.AsVector3()));
                        if(distance>=nearest)continue;
                        nearest=distance;
                        tile=anchor;
                    }
                }
            }
            foreach(Node child in node.GetChildren())
                if(child is Node3D spatial)Scan(spatial,wake,anchor);
        }
    }

    private const float HydroWakeSurfaceY=RiverLevel+.008f;

    private static MeshInstance3D DrawHydroWake(Node3D parent, out ShaderMaterial material)
    {
        material=new ShaderMaterial {Shader=GD.Load<Shader>("res://art/settlement-hydro-wake.gdshader")};
        material.SetShaderParameter("wheel_phase",0f);
        var wake=new MeshInstance3D
        {
            Name="HydroWake",
            Mesh=new PlaneMesh {Size=new Vector2(1.88f,1.08f)},
            Position=new Vector3(0,HydroWakeSurfaceY,0),
            MaterialOverride=material,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        };
        parent.AddChild(wake);
        return wake;
    }

    private void DrawHydroPlant(SettlementTile anchor)
    {
        if(hydroArt.ContainsKey(anchor))return;
        var root=new Node3D
        {
            Position=new Vector3(anchor.X+SettlementHydro.Width*.5f,0,anchor.Z+SettlementHydro.Depth*.5f)
        };
        AddChild(root);

        var stone=new Color("#8f817e");
        var cap=new Color("#aaa09b");
        var steel=new Color("#424f65");
        var paddle=new Color("#608987");
        var brass=new Color("#af793a");
        // Dress only the existing two-pier, open-channel station. The wheel,
        // river lane, wake plane, and reserved gameplay footprint do not move.
        foreach(float z in new[]{-.70f,.70f})
        {
            ReferenceChamfer(root,new(.02f,-.22f,z),new(1.48f,.64f,.28f),.040f,stone);
            ReferenceChamfer(root,new(.02f,.20f,z),new(1.62f,.20f,.34f),.043f,cap);
            ReferenceChamfer(root,new(-.01f,.45f,z*.92f),new(.29f,.40f,.26f),.031f,steel);
            ReferenceChamfer(root,new(-.01f,.65f,z*.92f),new(.36f,.13f,.30f),.028f,brass);
        }
        // Three armored caps suggest the original gate assembly without
        // filling the water gap or encroaching on the spinning paddles.
        ReferenceChamfer(root,new(.71f,.50f,0),new(.32f,.15f,1.66f),.037f,steel);
        foreach(float z in new[]{-.54f,0f,.54f})
        {
            ReferenceChamfer(root,new(.71f,.61f,z),new(.26f,.09f,.31f),.022f,steel);
            ReferenceChamfer(root,new(.51f,.49f,z),new(.08f,.13f,.13f),.013f,brass);
        }
        // The side-mounted drive cabinet leaves the center channel open.
        ReferenceChamfer(root,new(.68f,.24f,-.65f),new(.44f,.22f,.42f),.028f,steel);
        ReferenceChamfer(root,new(.69f,.39f,-.66f),new(.39f,.10f,.36f),.023f,paddle);
        ReferenceChamfer(root,new(.49f,.27f,-.66f),new(.08f,.14f,.13f),.014f,brass);

        var rotor=new Node3D{Position=new Vector3(-.12f,.26f,0)};
        root.AddChild(rotor);
        var shaft=new MeshInstance3D
        {
            Mesh=new CylinderMesh {TopRadius=.105f,BottomRadius=.105f,Height=1.39f,RadialSegments=12},
            Rotation=new Vector3(Mathf.Pi*.5f,0,0),
            MaterialOverride=Material(steel)
        };
        rotor.AddChild(shaft);
        const int radii=8;
        for(int i=0;i<radii;i++)
        {
            var blade=new Node3D{Rotation=new Vector3(0,0,Mathf.Tau*i/radii)};
            rotor.AddChild(blade);
            Box(new(0,.22f,0),new(.060f,.36f,.91f),steel,blade);
            Box(new(0,.42f,0),new(.16f,.11f,.99f),paddle,blade);
            Box(new(0,.46f,.46f),new(.12f,.045f,.055f),brass,blade);
            Box(new(0,.46f,-.46f),new(.12f,.045f,.055f),brass,blade);
        }
        // Only art is animated. Electrical production remains the deterministic
        // settlement tick and does not depend on frame time or viewport state.
        var wake=DrawHydroWake(root,out var wakeMaterial);
        var spin=rotor.CreateTween().SetLoops().SetParallel();
        spin.TweenProperty(rotor,"rotation:z",Mathf.Tau,3.4).From(0f);
        spin.TweenMethod(Callable.From<float>(phase=>wakeMaterial.SetShaderParameter("wheel_phase",phase)),
            0f,Mathf.Tau,3.4);
        hydroArt.Add(anchor,new HydroVisual(root,rotor,wake,spin));
    }
}
