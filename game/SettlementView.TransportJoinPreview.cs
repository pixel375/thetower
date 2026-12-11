using Godot;
using Tower.Core;
using System.Collections.Generic;

namespace Tower.Game;

public partial class SettlementView
{
    private readonly ArrayMesh?[] roadArmPreviews=new ArrayMesh?[4];
    private Node3D? transportJoinPreview;
    private readonly List<(MeshInstance3D Node,JoinPreviewKey Key)> transportJoinPieces=new();
    private readonly Dictionary<Color,StandardMaterial3D> bridgeJoinPreviewTints=new();
    private readonly record struct JoinPreviewKey(SettlementTile Tile,SettlementTile Anchor,int Side,
        SettlementTile? Other,int RoadEdge=-1);

    private ArrayMesh GetRoadArmPreview(int edge)
    {
        if(roadArmPreviews[edge] is ArrayMesh cached)return cached;
        var faces=GetRoadMesh(1<<edge).GetFaces();
        using var surface=new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        for(int i=0;i<faces.Length;i+=3)
        {
            var center=(faces[i]+faces[i+1]+faces[i+2])/3f;
            bool extension=edge switch
            {
                0=>center.Z < -RoadHalfWidth,1=>center.X > RoadHalfWidth,
                2=>center.Z > RoadHalfWidth,_=>center.X < -RoadHalfWidth
            };
            if(extension)for(int v=i;v<i+3;v++)surface.AddVertex(faces[v]);
        }
        return roadArmPreviews[edge]=surface.Commit();
    }

    private void HideTransportJoinPreview()
    {
        if(transportJoinPreview!=null)transportJoinPreview.Visible=false;
        foreach(var (node,_) in transportJoinPieces)node.Visible=false;
    }

    private void ShowRoadBridgeJoins(SettlementTile road,Material material)
    {
        int index=0;
        foreach(int side in new[]{-1,1})
        {
            var ramp=new SettlementTile(road.X-side,road.Z);
            if(Session.BridgeAt(ramp) is not SettlementTile bridge ||
                !OptionalTransport.CanTraverse(region,ramp,road))continue;
            ShowTransportJoinPiece(index++,new(ramp,bridge,side,null),material);
        }
    }

    private void ShowPlannedBridgeJoins(SettlementTile bridge,Color tint)
    {
        if(!bridgeJoinPreviewTints.TryGetValue(tint,out var material))
        {
            material=new StandardMaterial3D{AlbedoColor=new Color(tint,.68f),
                Transparency=BaseMaterial3D.TransparencyEnum.Alpha,
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded};
            bridgeJoinPreviewTints[tint]=material;
        }
        int index=0;
        foreach(int row in new[]{bridge.Z-1,bridge.Z+SettlementSession.BridgeDeckWidth})
        foreach(int side in new[]{-1,1})
        {
            var ramp=new SettlementTile(bridge.X,row);
            var neighbor=new SettlementTile(bridge.X+side,row);
            if(!Session.HasRoad(neighbor)||!OptionalTransport.CanTraverse(region,ramp,neighbor))continue;
            var other=Session.BridgeAt(neighbor);
            ShowTransportJoinPiece(index++,new(ramp,bridge,side,other),material);
            if(other is SettlementTile adjacent)
                ShowTransportJoinPiece(index++,new(neighbor,adjacent,-side,bridge),material);
            else
                ShowTransportJoinPiece(index++,new(neighbor,default,0,null,side>0?3:1),material);
        }
    }

    // Retain at most eight harmless translucent pieces across repeated
    // inspection. They never become part of the map, network or save.
    private void ShowTransportJoinPiece(int index,JoinPreviewKey key,Material material)
    {
        if(transportJoinPreview==null)
        {
            transportJoinPreview=new Node3D{Name="Transport join preview"};
            AddChild(transportJoinPreview);
        }
        if(index==transportJoinPieces.Count)
        {
            var child=new MeshInstance3D{CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            transportJoinPreview.AddChild(child);
            transportJoinPieces.Add((child,default));
        }
        var (node,previous)=transportJoinPieces[index];
        if(previous!=key || node.Mesh==null)
        {
            bool road=key.RoadEdge>=0;
            node.Mesh=road?GetRoadArmPreview(key.RoadEdge):MakeBridgeApron(key.Tile,key.Side,key.Anchor,key.Other);
            node.Position=road?new Vector3(key.Tile.X+.5f,.0275f,key.Tile.Z+.5f):new Vector3(0,.0275f,0);
            transportJoinPieces[index]=(node,key);
        }
        node.MaterialOverride=material;
        node.Visible=true;
        transportJoinPreview.Visible=true;
    }
}
