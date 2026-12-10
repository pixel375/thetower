using Godot;
using Tower.Core;
using System.Collections.Generic;
using System.Linq;

namespace Tower.Game;

public partial class SettlementView
{
    public const string BridgeBuildType="bridge";
    private const float BridgeDeckY=.31f;
    private readonly Dictionary<SettlementTile,Node3D> bridgeArt=new();
    public bool SelectedBridge=>selected is SettlementTile tile && Session.HasBridge(tile);
    internal int RenderedBridges=>bridgeArt.Count;

    // Sample the actual road/ramp/deck profile rather than interpolating
    // cell-centre heights across a seam where the slope changes.
    private float TransportSurfaceY(Vector3 position,SettlementTile from,SettlementTile to,float progress)
    {
        // Keep the previous continuous interpolation for lateral bank
        // entries; the longitudinal profile applies only on the crossing axis.
        if(from.X!=to.X)
            return Mathf.Lerp(Session.BridgeAt(from) is SettlementTile fromAnchor?BridgeSurfaceY(fromAnchor,from.Z+.5f):RoadY,
                Session.BridgeAt(to) is SettlementTile toAnchor?BridgeSurfaceY(toAnchor,to.Z+.5f):RoadY,progress);
        var cell=new SettlementTile(Mathf.FloorToInt(position.X),Mathf.FloorToInt(position.Z));
        return Session.BridgeAt(cell) is SettlementTile anchor?BridgeSurfaceY(anchor,position.Z):RoadY;
    }

    private static float BridgeSurfaceY(SettlementTile anchor,float z)
    {
        float north=anchor.Z,south=north+SettlementSession.BridgeDeckWidth;
        float rise=Mathf.Clamp(Mathf.Min(z-north+1,south+1-z),0,1);
        return Mathf.Lerp(RoadY,BridgeDeckY,rise);
    }

    private void DrawBridge(SettlementTile anchor)
    {
        if(bridgeArt.ContainsKey(anchor))return;
        var node=new Node3D {Name="River bridge"};
        AddChild(node);bridgeArt.Add(anchor,node);
        float x=anchor.X+.5f;
        float north=anchor.Z,south=north+SettlementSession.BridgeDeckWidth;
        // Visual reconstruction from the verified owner Bridge.png: two
        // honey-timber rails, faceted posts and rivets, and a violet-grey
        // masonry arch below it. The road/cart surface itself stays flat.
        var wood=new Color("#ad784a");
        var rail=new Color("#aa693b");
        var bracket=new Color("#655467");
        var rivet=new Color("#988994");
        var stone=new[]{new Color("#746b73"),new Color("#807681"),new Color("#8c7d84")};
        var cap=new Color("#9e8e94");
        var boards=new[]{new Color("#be874e"),new Color("#ac713d"),new Color("#b88047"),new Color("#c48c52")};
        float span=south-north;
        // End masonry remains physically inside the established footprint.
        foreach(float z in new[]{north+.18f,south-.18f})
        {
            ReferenceChamfer(node,new(x,-.045f,z),new(.91f,.27f,.44f),.055f,stone[0]);
            ReferenceChamfer(node,new(x,.105f,z),new(.82f,.15f,.35f),.042f,stone[1]);
            foreach(float side in new[]{-.355f,.355f})
            {
                ReferenceChamfer(node,new(x+side,.277f,z),new(.23f,.19f,.26f),.047f,stone[1]);
                ReferenceChamfer(node,new(x+side,.409f,z),new(.247f,.095f,.277f),.029f,cap);
            }
        }
        foreach(float side in new[]{-.345f,.345f})
        {
            // Each tapered arch stone meets its neighbor without crossing into
            // a neighboring station or plugging the middle of the channel.
            for(int i=0;i<12;i++)
            {
                float frac=(i+.5f)/12f;
                float arc=Mathf.Sin(frac*Mathf.Pi);
                var block=ReferenceChamfer(node,new(x+side,.235f-.30f*(1-arc),north+span*frac),
                    new(.143f,.12f,span/12f-.007f),.020f,stone[i%3]);
                block.Rotation=new(Mathf.Cos(frac*Mathf.Pi)*.22f,0,0);
            }
            Box(new(x+side,.235f,(north+south)*.5f),new(.14f,.105f,span),rail,node);
            for(int i=0;i<3;i++)
            {
                float t0=.13f+i*(span-.26f)/3f,t1=.13f+(i+1)*(span-.26f)/3f;
                float Lift(float t)=>.052f*Mathf.Sin(t/span*Mathf.Pi);
                float angle=-Mathf.Atan2(Lift(t1)-Lift(t0),t1-t0);
                foreach(float lift in new[]{.443f,.588f})
                {
                    float y=lift+(Lift(t0)+Lift(t1))*.5f;
                    var beam=ReferenceChamfer(node,new(x+side,y,north+(t0+t1)*.5f),
                        new(.074f,.071f,t1-t0),.018f,rail);
                    beam.Rotation=new(angle,0,0);
                }
            }
            for(int i=0;i<4;i++)
            {
                float z=north+.13f+i*(span-.26f)/3f;
                float lift=.052f*Mathf.Sin((z-north)/span*Mathf.Pi);
                ReferenceChamfer(node,new(x+side,.522f+lift,z),new(.137f,.262f,.163f),.032f,wood);
                float sign=Mathf.Sign(side);
                ReferenceChamfer(node,new(x+side+sign*.074f,.475f+lift,z),new(.025f,.096f,.084f),.012f,bracket);
                ReferenceRivet(node,new(x+side+sign*.095f,.475f+lift,z),.029f,rivet);
            }
        }
        Box(new(x,BridgeDeckY-.0645f,(north+south)*.5f),new(RoadHalfWidth*2,.125f,span),wood,node);
        for(int i=0;i<16;i++)
            ReferenceChamfer(node,new(x,BridgeDeckY-.020f,north+(i+.5f)*.25f),
                new(.745f,.040f,.238f),.010f,boards[i%boards.Length]);
        Ramp(north-1,north,RoadY,BridgeDeckY);
        Ramp(south,south+1,BridgeDeckY,RoadY);
        foreach(var tile in SettlementSession.BridgeFootprint(anchor))RefreshRoadTileAndNeighbors(tile);

        void Ramp(float z0,float z1,float y0,float y1)
        {
            using var tool=new SurfaceTool();tool.Begin(Mesh.PrimitiveType.Triangles);
            void V(float dx,float y,float z,Color tint){tool.SetColor(tint);tool.AddVertex(new(x+dx,y,z));}
            // Use the identical four mouth vertices (including shoulder
            // breaks) emitted by an ordinary road; avoid a junction T-seam.
            var edge=new[]{-RoadHalfWidth,-RoadShoulderInner,RoadShoulderInner,RoadHalfWidth};
            for(int i=0;i<3;i++)
            {
                var tint=i==1?RoadDirtTint:RoadShoulderTint;
                V(edge[i],y0,z0,tint);V(edge[i+1],y0,z0,tint);V(edge[i+1],y1,z1,tint);
                V(edge[i],y0,z0,tint);V(edge[i+1],y1,z1,tint);V(edge[i],y1,z1,tint);
            }
            tool.GenerateNormals();
            node.AddChild(new MeshInstance3D{Name=z0<north?"Grid approach north":"Grid approach south",Mesh=tool.Commit(),MaterialOverride=roadMaterial});
        }
    }

    // Exercise the actual emitted geometry in headless smoke without
    // keeping a fake crossing in any settlement or save.
    internal bool VerifyBridgeArt(int stationX=0)
    {
        if(!region.TryGetRiverCrossSection(stationX,out int start,out int end))return false;
        var anchor=new SettlementTile(stationX,start);
        DrawBridge(anchor);
        var parts=bridgeArt[anchor].GetChildren();
        int ramps=0,meshes=0;
        bool exact=true;
        foreach(var part in parts)
            if(part is MeshInstance3D visual)
            {
                meshes++;
                // Include each part's own rotation, so decorative arch
                // blocks and rail bevels cannot silently cross grid edges.
                var bounds=visual.GetAabb();
                var min=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);
                var max=-min;
                for(int corner=0;corner<8;corner++)
                {
                    var world=visual.Transform*bounds.GetEndpoint(corner);
                    min=min.Min(world);max=max.Max(world);
                }
                exact &= min.X>=stationX-.0001f && max.X<=stationX+1.0001f &&
                    min.Z>=start-1.0001f && max.Z<=end+1.0001f;
                if(visual.Name.ToString().StartsWith("Grid approach",System.StringComparison.Ordinal))
                {
                    ramps++;
                    exact &= visual.MaterialOverride==roadMaterial;
                    exact &= Mathf.IsEqualApprox(min.Y,RoadY) && Mathf.IsEqualApprox(max.Y,BridgeDeckY);
                    bool north=Mathf.IsEqualApprox(min.Z,start-1);
                    float join=north?min.Z:max.Z;
                    var road=RoadEdgeVertices(GetRoadMesh(north?4:1),north?2:0);
                    var ramp=visual.Mesh.GetFaces().Where(p=>Mathf.IsEqualApprox(p.Z,join))
                        .Select(p=>new Vector2(p.X-stationX-.5f,p.Y)).Distinct().OrderBy(p=>p.X).ToArray();
                    var mouth=road.Select(p=>new Vector2(p.X,p.Y)).OrderBy(p=>p.X).ToArray();
                    exact &= ramp.Length==4 && mouth.Length==4 &&
                        ramp.Zip(mouth).All(pair=>pair.First.DistanceTo(pair.Second)<.0002f);
                    exact &= visual.Mesh.GetFaces().All(p=>Mathf.Abs(p.Y-BridgeSurfaceY(anchor,p.Z))<.0002f);
                }
            }
        foreach(var (z,y) in new[]{(start-1.1f,RoadY),(start-1,RoadY),
            (start-.25f,Mathf.Lerp(RoadY,BridgeDeckY,.75f)),(start,BridgeDeckY),
            (end,BridgeDeckY),(end+.25f,Mathf.Lerp(RoadY,BridgeDeckY,.75f)),
            (end+1,RoadY),(end+1.1f,RoadY)})
            exact &= Mathf.IsEqualApprox(BridgeSurfaceY(anchor,z),y);
        RemoveBridgeArt(anchor);
        return exact && ramps==2 && meshes>=20 && bridgeArt.Count==0;
    }

    private void RemoveBridgeArt(SettlementTile anchor)
    {
        if(bridgeArt.Remove(anchor,out var node)){RemoveChild(node);node.QueueFree();}
        foreach(var tile in SettlementSession.BridgeFootprint(anchor))RefreshRoadTileAndNeighbors(tile);
    }
}
