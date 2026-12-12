using Godot;
using System.Linq;
using System.Collections.Generic;
using Tower.Core;

namespace Tower.Game;

public partial class SettlementView
{
    private const int RockSides=8;
    private const float MaxKnollRadius=.455f;
    // Mesh fit checks keep rocks and hydro stations below this height.
    private const float RaisedPickHeight=.94f;
    private readonly Dictionary<int,ArrayMesh> rockKnollMeshes=new();
    private readonly Dictionary<Mesh,Vector3[]> rockKnollPickFaces=new();
    private readonly Dictionary<SettlementTile,(MeshInstance3D Node,int Shape)> rockKnollNodes=new();
    private (ArrayMesh Mesh,StandardMaterial3D Material,DepositHitMesh Pick)? hillArt;
    private bool hasRockOverlay;
    private bool HasInstalledHills=>hillArt.HasValue && rockKnollNodes.Values.Any(rock=>rock.Node.Mesh==hillArt.Value.Mesh);
    private readonly StandardMaterial3D rockKnollMaterial=new()
    {
        VertexColorUseAsAlbedo=true,Roughness=.96f
    };

    // Stable presentation independent of seed/RNG consumption and ownership.
    private static (int Shape,int Turn) KnollStyle(SettlementTile t)
    {
        unchecked
        {
            uint h=(uint)t.X*0x9e3779b9u ^ (uint)t.Z*0x85ebca6bu;
            h^=h>>16;h*=0x7feb352du;h^=h>>15;h*=0x846ca68bu;h^=h>>16;
            return ((int)(h%3),(int)((h>>8)&3));
        }
    }

    private void DrawRockKnoll(SettlementTile tile,Vector3 ground)
    {
        var (shape,turn)=KnollStyle(tile);
        var authored=shape==0?hillArt:null;
        // The small shoulder lies on the model's X/Z diagonal. Quarter
        // turns put both crowns on the same sight line from the settlement
        // camera. Half turns retain variation while exposing both slopes.
        if(authored.HasValue)turn&=2;
        var node=new MeshInstance3D
        {
            Name=authored.HasValue?"Grassy knoll":"Rocky knoll",
            Mesh=authored?.Item1??GetRockKnoll(shape),MaterialOverride=authored?.Item2??rockKnollMaterial,
            Position=ground,Rotation=new Vector3(0,turn*Mathf.Pi*.5f,0)
        };
        AddChild(node);
        rockKnollNodes.Add(tile,(node,shape));
    }

    // The camera is angled: a ray aimed at the top of a rock can hit the
    // ground a cell behind it. Only actual triangles override that ground
    // hit, so clicking exposed ground alongside a rock still uses the grid.
    private SettlementTile PickRaisedMeshOrGround(Vector3 origin,Vector3 direction,Vector3 ground,SettlementTile tile)
    {
        if(direction.Y>=0)return tile;
        bool inspecting=buildType==null && !IsMoving;
        float pickHeight=inspecting?VegetationPickHeight:RaisedPickHeight;
        float distanceToTop=Mathf.Max(0,(pickHeight-origin.Y)/direction.Y);
        var top=origin+distanceToTop*direction;
        int minX=Mathf.FloorToInt(Mathf.Min(top.X,ground.X)), maxX=Mathf.FloorToInt(Mathf.Max(top.X,ground.X));
        int minZ=Mathf.FloorToInt(Mathf.Min(top.Z,ground.Z)), maxZ=Mathf.FloorToInt(Mathf.Max(top.Z,ground.Z));
        float nearest=top.DistanceSquaredTo(ground);
        for(int z=minZ;z<=maxZ;z++)
        for(int x=minX;x<=maxX;x++)
        {
            var candidate=new SettlementTile(x,z);
            if(!rockKnollNodes.TryGetValue(candidate,out var rock))continue;
            var localTop=rock.Node.ToLocal(top);
            var localGround=rock.Node.ToLocal(ground);
            if(!rock.Node.Mesh.GetAabb().IntersectsSegment(localTop,localGround))continue;
            if(!rockKnollPickFaces.TryGetValue(rock.Node.Mesh,out var faces))
            {
                faces=rock.Node.Mesh.GetFaces();
                rockKnollPickFaces.Add(rock.Node.Mesh,faces);
            }
            for(int i=0;i<faces.Length;i+=3)
            {
                using var hit=Geometry3D.SegmentIntersectsTriangle(localTop,localGround,faces[i],faces[i+1],faces[i+2]);
                if(hit.VariantType==Variant.Type.Nil)continue;
                float distance=localTop.DistanceSquaredTo(hit.AsVector3());
                if(distance>=nearest)continue;
                nearest=distance;
                tile=candidate;
            }
        }
        if(inspecting)
        {
            tile=PickVegetation(top,ground,tile,ref nearest,minX,maxX,minZ,maxZ);
            tile=PickBundledDeposit(top,ground,tile,ref nearest,minX,maxX,minZ,maxZ);
            tile=PickInstalledHydro(top,ground,tile,nearest);
        }
        return tile;
    }

    private ArrayMesh GetRockKnoll(int shape)
    {
        if(rockKnollMeshes.TryGetValue(shape,out var cached))return cached;
        using var mesh=new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);

        // Rounded octagonal toe, split shoulder, steep exposed rock face,
        // and a small beveled cap; all silhouettes stay inside the blocked cell.
        float[] widths={.415f,.445f,.345f,.246f,.126f};
        float[] levels={-.038f,.083f,.309f,.489f,.593f};
        var levelsScale=shape switch {0=>1.19f,1=>.98f,_=>1.36f};
        Color shale=new(shape switch {0=>"#777c77",1=>"#8b8171",_=>"#747e83"});
        Color darker=new(shape==1?"#5d594f":"#535d5d");
        Color band=new(shape==1?"#a8987f":"#93938b");
        Color lichen=new("#899272");
        var rows=new Vector3[widths.Length,RockSides];
        for(int r=0;r<widths.Length;r++)
        for(int k=0;k<RockSides;k++)
        {
            float a=k*Mathf.Tau/RockSides + (r>1?.11f*(r-1):0);
            float angle=k*Mathf.Tau/RockSides;
            float width=widths[r]*(.94f+.055f*Mathf.Cos(angle*(shape+2)+shape));
            float taper=r<2?1f:shape switch {0=>.84f,1=>1f,_=>.70f};
            float skew=r<2?0:(r-1)*.016f*(shape==1?-1:1);
            float step=r<2?0:(.021f+.008f*r)*Mathf.Sin(angle*(shape==1?2:1)+shape);
            float stratum=r==2?.028f*Mathf.Cos(angle+.8f):0;
            rows[r,k]=new(width*Mathf.Cos(a)+skew,levels[r]*levelsScale+step+stratum,width*Mathf.Sin(a)*taper);
        }

        void Tri(Vector3 a,Vector3 b,Vector3 c,Color color)
        {
            // Godot's clockwise face convention is the reverse of the raw cross product.
            var normal=(c-a).Cross(b-a).Normalized();
            mesh.SetColor(color);mesh.SetNormal(normal);mesh.AddVertex(a);
            mesh.SetColor(color);mesh.SetNormal(normal);mesh.AddVertex(b);
            mesh.SetColor(color);mesh.SetNormal(normal);mesh.AddVertex(c);
        }
        for(int r=0;r<widths.Length-1;r++)
        for(int k=0;k<RockSides;k++)
        {
            int n=(k+1)%RockSides;
            float value=(k%3-1)*.045f;
            var face=r switch
            {
                0=>darker.Lerp(lichen,(k+shape)%3==0?.30f:.08f),
                1=>shale.Lerp(darker,.23f),
                2=>shale.Lerp(band,(k+shape)%4==1?.67f:.18f),
                _=>shale.Lerp(band,.32f)
            };
            face=value<0?face.Darkened(-value):face.Lightened(value);
            Tri(rows[r,k],rows[r+1,n],rows[r+1,k],face);
            Tri(rows[r,k],rows[r,n],rows[r+1,n],face.Darkened(.025f));
        }
        var summit=new Vector3(shape==1?-.059f:.066f,levels[^1]*levelsScale+.042f,-.02f);
        for(int k=0;k<RockSides;k++)
        {
            var cap=shale.Lerp((k+shape)%5==0?lichen:band,.38f);
            Tri(rows[widths.Length-1,k],rows[widths.Length-1,(k+1)%RockSides],summit,cap);
        }
        var result=mesh.Commit();
        rockKnollMeshes.Add(shape,result);
        return result;
    }

    // Inspect emitted vertices, not the footprint constant alone. The radius
    // bound also protects half-cell edges at arbitrary presentation rotations.
    internal bool VerifyRockKnolls()
    {
        var seen=new HashSet<(int Shape,int Turn)>();
        for(int x=-4;x<=4;x++)
        for(int z=-4;z<=4;z++)
        {
            var t=new SettlementTile(x,z);
            var look=KnollStyle(t);
            if(look!=KnollStyle(t))return false;
            seen.Add(look);
        }
        if(seen.Count!=12)return false;
        var heights=new HashSet<int>();
        for(int shape=0;shape<3;shape++)
        {
            var mesh=GetRockKnoll(shape);
            var box=mesh.GetAabb();
            if(box.Size.X<.66f || box.Size.Z<.66f || box.Size.Y<.58f || box.End.Y>RaisedPickHeight ||
                box.Position.Y>-.02f || box.Position.Y<-.06f)return false;
            heights.Add(Mathf.RoundToInt(box.Size.Y*100f));
            var vertices=mesh.GetFaces();
            if(vertices.Length!=216)return false;
            foreach(var v in vertices)
            {
                if(new Vector2(v.X,v.Z).Length()>MaxKnollRadius)return false;
                for(int i=0;i<4;i++)
                {
                    var transformed=v.Rotated(Vector3.Up, i*Mathf.Pi*.5f);
                    if(Mathf.Abs(transformed.X)>=.5f || Mathf.Abs(transformed.Z)>=.5f)return false;
                }
            }
            var arrays=mesh.SurfaceGetArrays(0);
            var colors=arrays[(int)Mesh.ArrayType.Color].AsColorArray();
            if(new HashSet<Color>(colors).Count<8)return false;
            var normals=arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
            if(normals.Length!=vertices.Length ||
                normals[^1].Y<.35f)return false;
        }
        if(HasDepositPack("Hills"))
        {
            var authored=ReadLocalDeposit("Hills",bundledOnly:true);
            if(authored is not {} hills || rockKnollNodes.Values.Any(rock=>rock.Shape==0 &&
                (rock.Node.Mesh!=hills.Item1 || rock.Node.MaterialOverride!=hills.Item2)))
                return false;
            var hillBox=hills.Item1.GetAabb();
            if(hillBox.Size.X<.76f || hillBox.Size.Z<.76f || hillBox.Size.Y<.27f ||
                hillBox.End.Y>=RaisedPickHeight || hillBox.Position.Y>.01f)return false;
            if(rockKnollNodes.Values.Where(rock=>rock.Node.Mesh==hills.Item1)
                .Any(rock=>Mathf.Abs(Mathf.Sin(rock.Node.Rotation.Y))>.001f))
                return false;
            GD.Print("TOWER_HILLS_PACK_OK footprint=one_cell facing=two_profiles");
        }
        return heights.Count==3 && VerifyRockKnollPicking() && VerifyRockKnollReticle();
    }
    // Exercise the actual mouse input path using the rendered cap triangles.
    // Headless CI uses the same projection and mesh, without touching any saves.
    private bool VerifyRockKnollPicking()
    {
        if(System.Environment.GetEnvironmentVariable("TOWER_P0_MODE")!="off")return true;
        var previousFocus=focus;
        float previousZoom=camera.Size;
        var before=Session.Fingerprint();
        try
        {
            foreach(float zoom in new[]{8f,14f})
            {
                SetCameraZoom(zoom);
                int signedCases=0;
                foreach(var (tile,(rock,_)) in rockKnollNodes)
                {
                    int sign=tile.X<0 || tile.Z<0 ? 1 : 2;
                    if((signedCases&sign)!=0)continue;
                    PanCameraTo(rock.Position);
                    var faces=rock.Mesh.GetFaces();
                    var cap=rock.ToGlobal((faces[^3]+faces[^2]+faces[^1])/3f);
                    var pixel=camera.UnprojectPosition(cap);
                    var origin=camera.ProjectRayOrigin(pixel); var dir=camera.ProjectRayNormal(pixel);
                    var ground=origin-dir*(origin.Y/dir.Y);
                    var under=new SettlementTile(Mathf.FloorToInt(ground.X),Mathf.FloorToInt(ground.Z));
                    if(under==tile)continue;
                    Click(pixel);
                    if(SelectedTile!=tile || !SelectionOutlineVisible)
                    {
                        GD.PushError($"Knoll pointer at zoom {zoom}: expected {tile}, selected {SelectedTile}, ground={under}.");
                        return false;
                    }
                    SelectBuildType(RoadBuildType);
                    Click(pixel);
                    if(SelectedTile!=tile || SelectedBuildResult==BuildResult.Allowed ||
                        roadPlacementPreview?.Visible==true || !SelectionOutlineVisible)
                    {
                        GD.PushError($"Knoll pointer showed an incorrect road preview at zoom {zoom}: {SelectedTile}.");
                        return false;
                    }
                    SelectBuildType(null);
                    signedCases|=sign;
                    if(signedCases==3)break;
                }
                if(signedCases!=3){GD.PushError($"Knoll pointer fixture missing signed cases at zoom {zoom}: {signedCases}.");return false;}
                PanCameraTo(new Vector3(8,0,8));
                var floor=new SettlementTile(10,10);
                Click(camera.UnprojectPosition(new Vector3(floor.X+.5f,0,floor.Z+.5f)));
                if(SelectedTile!=floor){GD.PushError($"Plain ground pointer changed at zoom {zoom}: {SelectedTile}.");return false;}
            }
            return before==Session.Fingerprint();
        }
        finally
        {
            SelectBuildType(null);
            ClearInspection();
            PanCameraTo(previousFocus);SetCameraZoom(previousZoom);
        }

        void Click(Vector2 point)
        {
            using var click=new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true,Position=point};
            _UnhandledInput(click);
        }
    }

    private bool VerifyRockKnollReticle()
    {
        if(System.Environment.GetEnvironmentVariable("TOWER_P0_MODE")!="off")return true;
        var previousFocus=focus;
        float previousZoom=camera.Size;
        var before=Session.Fingerprint();
        try
        {
            foreach(float zoom in new[]{8f,14f})
            {
                SetCameraZoom(zoom);
                SettlementTile? rockTile=null;
                foreach(var (tile,(rock,_)) in rockKnollNodes)
                {
                    if(!region.OwnsTile(tile))continue;
                    var faces=rock.Mesh.GetFaces();
                    var cap=rock.ToGlobal((faces[^3]+faces[^2]+faces[^1])/3f);
                    var dir=camera.ProjectRayNormal(camera.GetViewport().GetVisibleRect().GetCenter());
                    var projected=cap-dir*(cap.Y/dir.Y);
                    var under=new SettlementTile(Mathf.FloorToInt(projected.X),Mathf.FloorToInt(projected.Z));
                    if(under==tile || !region.OwnsTile(under) || region.TerrainAt(under)!=SettlementTerrain.Grass)continue;
                    PanCameraTo(projected);
                    if(!focus.IsEqualApprox(projected))continue;
                    rockTile=tile;
                    break;
                }
                if(rockTile is not SettlementTile target)
                {GD.PushError("Reticle fixture has no owned knoll projected over clear owned ground.");return false;}
                Press(JoyButton.Y);
                SelectBuildType(RoadBuildType);
                Press(JoyButton.A);
                if(!WorldCursorActive || SelectedTile!=target || SelectedBuildResult==BuildResult.Allowed ||
                    roadPlacementPreview?.Visible==true || !SelectionOutlineVisible)
                {
                    GD.PushError($"Knoll reticle at zoom {zoom}: expected blocked {target}, selected {SelectedTile}.");
                    return false;
                }
                SelectBuildType(null);
                Press(JoyButton.B);
                if(WorldCursorActive)return false;
                Press(JoyButton.A);
                if(SelectedTile!=target)return false;
                foreach(float x in new[]{-.03f,0f,.03f})
                {
                    // An open strip straddles the west edge of the home plot.
                    var ground=new Vector3(x,0,10.5f);
                    var tile=new SettlementTile(Mathf.FloorToInt(x),10);
                    PanCameraTo(ground);
                    Press(JoyButton.Y);
                    Press(JoyButton.A);
                    if(SelectedTile!=tile)
                    {GD.PushError($"Reticle changed plot at zoom {zoom}: x={x}, expected {tile}, selected {SelectedTile}.");return false;}
                    Press(JoyButton.B);
                    if(x==0f)continue; // Exact boundary is tested against the authoritative controller focus.
                    using var click=new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true,Position=camera.UnprojectPosition(ground)};
                    _UnhandledInput(click);
                    if(SelectedTile!=tile)
                    {GD.PushError($"Pointer and reticle disagree near a plot boundary at zoom {zoom}: x={x}.");return false;}
                }
            }
            GD.Print("TOWER_SETTLEMENT_KNOLL_RETICLE_OK zooms=2 owned=true seam=true");
            return before==Session.Fingerprint();
        }
        finally
        {
            EndWorldCursor(false);SelectBuildType(null);ClearInspection();
            PanCameraTo(previousFocus);SetCameraZoom(previousZoom);
        }

        void Press(JoyButton button)
        {
            using var press=new InputEventJoypadButton{ButtonIndex=button,Pressed=true};
            _UnhandledInput(press);
        }
    }

}
