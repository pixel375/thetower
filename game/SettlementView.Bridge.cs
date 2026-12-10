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
        var wood=new Color("#877055");
        var edge=new Color("#625143");
        var stone=new Color("#77756a");
        var boards=new[]{new Color("#a38b68"),new Color("#997c59"),new Color("#94785c")};
        // Blocky stone shoes meet the slopes without claiming additional cells.
        foreach(float z in new[]{north+.15f,south-.15f})
        {
            Box(new(x,.005f,z),new(.77f,.49f,.26f),stone,node);
            Box(new(x,.238f,z),new(.81f,.10f,.31f),new Color("#8e8876"),node);
        }
        foreach(float side in new[]{-.32f,.32f})
        {
            Box(new(x+side,.218f,(north+south)*.5f),new(.12f,.14f,south-north),edge,node);
            Box(new(x+side,.49f,(north+south)*.5f),new(.08f,.09f,south-north),wood,node);
            for(int i=0;i<=4;i++)
                Box(new(x+side,.424f,north+.12f+i*.94f),new(.095f,.27f,.105f),edge,node);
        }
        Box(new(x,BridgeDeckY-.0645f,(north+south)*.5f),new(RoadHalfWidth*2,.125f,south-north),wood,node);
        for(int i=0;i<16;i++)
            Box(new(x+(i%2==0?.004f:-.004f),BridgeDeckY-.020f,north+(i+.5f)*.25f),
                new(.745f,.040f,.236f),boards[i%boards.Length],node);
        Ramp(north-1,north,RoadY,BridgeDeckY);
        Ramp(south,south+1,BridgeDeckY,RoadY);
        foreach(var tile in SettlementSession.BridgeFootprint(anchor))RefreshRoadTileAndNeighbors(tile);

        void Ramp(float z0,float z1,float y0,float y1)
        {
            using var tool=new SurfaceTool();tool.Begin(Mesh.PrimitiveType.Triangles);
            void V(float dx,float y,float z){tool.AddVertex(new(x+dx,y,z));}
            // Use the identical four mouth vertices (including shoulder
            // breaks) emitted by an ordinary road; avoid a junction T-seam.
            var edge=new[]{-RoadHalfWidth,-RoadShoulderInner,RoadShoulderInner,RoadHalfWidth};
            for(int i=0;i<3;i++)
            {
                V(edge[i],y0,z0);V(edge[i+1],y0,z0);V(edge[i+1],y1,z1);
                V(edge[i],y0,z0);V(edge[i+1],y1,z1);V(edge[i],y1,z1);
            }
            tool.GenerateNormals();
            node.AddChild(new MeshInstance3D{Mesh=tool.Commit(),MaterialOverride=Material(wood)});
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
                var bounds=visual.GetAabb();
                var min=bounds.Position+visual.Position;
                var max=bounds.End+visual.Position;
                exact &= min.X>=stationX && max.X<=stationX+1 &&
                    min.Z>=start-1 && max.Z<=end+1;
                if(visual.Mesh is ArrayMesh)
                {
                    ramps++;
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
