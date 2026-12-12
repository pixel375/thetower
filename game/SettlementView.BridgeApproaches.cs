using Godot;
using Tower.Core;
using System.Collections.Generic;

namespace Tower.Game;

public partial class SettlementView
{
    private readonly Dictionary<(SettlementTile Tile,int Side),
        (MeshInstance3D Node,SettlementTile? Other)> bridgeAprons=new();

    private static float ApproachMouthY(SettlementTile? other,SettlementTile anchor,float z)
        =>other is SettlementTile neighbor
            ?(BridgeSurfaceY(anchor,z)+BridgeSurfaceY(neighbor,z))*.5f:RoadY;

    private void RefreshBridgeAprons(SettlementTile tile)
    {
        var anchor=Session.BridgeAt(tile);
        var root=anchor is SettlementTile bridge ? bridgeArt.GetValueOrDefault(bridge) : null;
        for(int side=-1;side<=1;side+=2)
        {
            var key=(tile,side);
            var neighbor=new SettlementTile(tile.X+side,tile.Z);
            if(root!=null && anchor is SettlementTile current &&
                Session.HasRoad(neighbor) && OptionalTransport.CanTraverse(region,tile,neighbor))
            {
                var other=Session.BridgeAt(neighbor);
                if(bridgeAprons.TryGetValue(key,out var existing) && existing.Node.GetParent()==root)
                {
                    // Same local ramp and opposite mouth means exactly the
                    // same geometry; don't disturb the mounted surface.
                    if(existing.Other!=other)
                    {
                        existing.Node.Mesh=MakeBridgeApron(tile,side,current,other);
                        bridgeAprons[key]=(existing.Node,other);
                    }
                    continue;
                }
                RemoveApron(key);
                var apron=new MeshInstance3D{Name="Grid approach side",
                    Mesh=MakeBridgeApron(tile,side,current,other),MaterialOverride=roadMaterial,
                    CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
                root.AddChild(apron);
                bridgeAprons.Add(key,(apron,other));
            }
            else RemoveApron(key);
        }

        void RemoveApron((SettlementTile Tile,int Side) key)
        {
            if(!bridgeAprons.Remove(key,out var stale))return;
            stale.Node.GetParent()?.RemoveChild(stale.Node);
            stale.Node.QueueFree();
        }
    }

    private static ArrayMesh MakeBridgeApron(SettlementTile tile,int side,SettlementTile anchor,SettlementTile? other)
    {
        using var surface=new SurfaceTool();surface.Begin(Mesh.PrimitiveType.Triangles);
        var limits=new[]{-RoadHalfWidth,-RoadShoulderInner,RoadShoulderInner,RoadHalfWidth};
        float centerX=tile.X+.5f,centerZ=tile.Z+.5f;
        for(int i=0;i<3;i++)
        {
            var color=i==1?RoadDirtTint:RoadShoulderTint;
            float z0=centerZ+limits[i],z1=centerZ+limits[i+1];
            var i0=new Vector3(centerX+side*RoadHalfWidth,BridgeSurfaceY(anchor,z0),z0);
            var i1=new Vector3(centerX+side*RoadHalfWidth,BridgeSurfaceY(anchor,z1),z1);
            var o0=new Vector3(centerX+side*.5f,ApproachMouthY(other,anchor,z0),z0);
            var o1=new Vector3(centerX+side*.5f,ApproachMouthY(other,anchor,z1),z1);
            Triangle(i0,o0,o1,color);Triangle(i0,o1,i1,color);
        }
        surface.GenerateNormals();
        return surface.Commit();

        void Triangle(Vector3 a,Vector3 b,Vector3 c,Color color)
        {
            if(side<0)(b,c)=(c,b);
            foreach(var point in new[]{a,b,c})
            {
                surface.SetColor(color);
                surface.SetUV(new Vector2(RoadCrossSectionVerge(point.Z-centerZ),0));
                surface.AddVertex(point);
            }
        }
    }

    private float LateralTransportSurfaceY(Vector3 position,SettlementTile from,SettlementTile to)
    {
        var cell=new SettlementTile(Mathf.FloorToInt(position.X),from.Z);
        if(Session.BridgeAt(cell) is not SettlementTile anchor)return RoadY;
        float cross=Mathf.Abs(position.X-(cell.X+.5f));
        if(cross<=RoadHalfWidth)return BridgeSurfaceY(anchor,position.Z);
        var neighbor=cell==from?to:from;
        // Carts use the center of the lane. Sample the two actual triangles
        // of that central strip rather than taking a shortcut through the air.
        float z0=cell.Z+.5f-RoadShoulderInner,z1=cell.Z+.5f+RoadShoulderInner;
        float u=Mathf.Clamp((cross-RoadHalfWidth)/(.5f-RoadHalfWidth),0,1);
        float v=Mathf.Clamp((position.Z-z0)/(z1-z0),0,1);
        float i0=BridgeSurfaceY(anchor,z0),i1=BridgeSurfaceY(anchor,z1);
        var other=Session.BridgeAt(neighbor);
        float o0=ApproachMouthY(other,anchor,z0),o1=ApproachMouthY(other,anchor,z1);
        return v<=u?i0*(1-u)+o0*(u-v)+o1*v:i0*(1-v)+o1*u+i1*(v-u);
    }
}
