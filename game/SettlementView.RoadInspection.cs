using System.Collections.Generic;
using Godot;
using Tower.Core;

namespace Tower.Game;

public partial class SettlementView
{
    private readonly Dictionary<int,ArrayMesh> roadInspectionMeshes=new();
    private MeshInstance3D? roadInspection;

    private bool UpdateInstalledRoadInspection(SettlementTile tile)
    {
        if(buildType!=null || IsMoving || !Session.HasOrdinaryRoad(tile))
        {
            if(roadInspection!=null)roadInspection.Visible=false;
            return false;
        }
        if(roadInspection==null)
        {
            roadInspection=new MeshInstance3D
            {
                Name="InstalledRoadInspection",
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
                MaterialOverride=new StandardMaterial3D
                {
                    AlbedoColor=new Color("#84d9ed"),
                    ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded
                }
            };
            AddChild(roadInspection);
        }
        roadInspection.Mesh=RoadInspectionMesh(RoadMask(tile));
        roadInspection.Position=new Vector3(tile.X+.5f,.026f,tile.Z+.5f);
        roadInspection.Visible=true;
        return true;
    }

    // Decorate only the outline of the already installed tile. Shared triangle
    // edges cancel; the mouth at a neighbor remains marked so deletion scope
    // is visible without covering the road surface or its texture.
    private ArrayMesh RoadInspectionMesh(int mask)
    {
        if(roadInspectionMeshes.TryGetValue(mask,out var mesh))return mesh;
        var edges=new Dictionary<(Vector3 A,Vector3 B),int>();
        var faces=GetRoadMesh(mask).GetFaces();
        for(int i=0;i<faces.Length;i+=3)
        {
            Add(faces[i],faces[i+1]);
            Add(faces[i+1],faces[i+2]);
            Add(faces[i+2],faces[i]);
        }
        using var surface=new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        foreach(var ((a,b),count) in edges)
        {
            if(count!=1)continue;
            var d=(b-a).Normalized();
            var inset=new Vector3(-d.Z,0,d.X)*.046f;
            surface.AddVertex(a);surface.AddVertex(b);surface.AddVertex(b+inset);
            surface.AddVertex(a);surface.AddVertex(b+inset);surface.AddVertex(a+inset);
        }
        mesh=surface.Commit();
        roadInspectionMeshes.Add(mask,mesh);
        return mesh;

        void Add(Vector3 a,Vector3 b)
        {
            if(edges.TryGetValue((b,a),out var reverse))edges[(b,a)]=reverse+1;
            else edges[(a,b)]=edges.GetValueOrDefault((a,b))+1;
        }
    }

    internal bool VerifyInstalledRoadOutline(SettlementTile tile)
    {
        if(roadInspection is not {Visible:true} node ||
            node.Position!=new Vector3(tile.X+.5f,.026f,tile.Z+.5f) ||
            node.Mesh!=RoadInspectionMesh(RoadMask(tile)))return false;
        for(int mask=0;mask<16;mask++)
        {
            var actual=RoadInspectionMesh(mask).GetAabb();
            var road=GetRoadMesh(mask).GetAabb();
            if(actual!=road || actual.Size.X>1 || actual.Size.Z>1)return false;
        }
        return true;
    }
}
