using Godot;
using Tower.Core;
using System.Collections.Generic;
using System.Linq;

namespace Tower.Game;

public partial class SettlementView
{
    private const float RiverLevel=-.18f;
    private const float BankToe=-.22f;
    private const float GroundTop=-.03f;
    private readonly Dictionary<SettlementTile,MeshInstance3D> waterChunks=new();
    private ShaderMaterial? riverMaterial;

    private MeshInstance3D DrawPlotSlab(SettlementTile plot,int ox,int oz)
    {
        Color soil=new("#465b48");
        if(!region.TryGetRiverSpan(plot,out int start,out int end))
            return Box(new(ox+8,-.18f,oz+8),new(15.94f,.3f,15.94f),soil);

        // Each river-bearing plot touches the channel along one of its
        // boundaries. Its dry cap ends at the bank, with a recessed bed below.
        bool wetAtNorth=start==oz;
        int dryStart=wetAtNorth?end:oz;
        int dryEnd=wetAtNorth?oz+StartingRegion.PlotSize:start;
        var cap=Box(new(ox+8,-.18f,(dryStart+dryEnd)*.5f),new(16,.3f,dryEnd-dryStart),soil);
        Box(new(ox+8,-.59f,(start+end)*.5f),new(16,.36f,end-start),new Color("#665c4d"));
        riverMaterial??=new ShaderMaterial {Shader=GD.Load<Shader>("res://art/settlement-current.gdshader")};
        waterChunks.Add(plot,WaterSheet(ox,start,end,riverMaterial));
        if(start==StartingRegion.FrontierRiverStartZ)
            Bank(ox,start,start+.42f);
        if(end==StartingRegion.FrontierRiverEndZ)
            Bank(ox,end,end-.42f);
        return cap;
    }

    private MeshInstance3D WaterSheet(int x,int start,int end,Material material)
    {
        using var mesh=new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        void Add(float vx,float vz)
        {
            mesh.SetUV(new Vector2(vx,vz));mesh.SetNormal(Vector3.Up);
            mesh.AddVertex(new(vx,RiverLevel,vz));
        }
        Add(x,start);Add(x+16,start);Add(x+16,end);
        Add(x,start);Add(x+16,end);Add(x,end);
        var node=new MeshInstance3D{Mesh=mesh.Commit(),MaterialOverride=material,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        AddChild(node);
        return node;
    }

    private void Bank(int x,float bankZ,float toeZ)
    {
        using var mesh=new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        var a=new Vector3(x,GroundTop,bankZ);
        var b=new Vector3(x+16,GroundTop,bankZ);
        var c=new Vector3(x+16,BankToe,toeZ);
        var d=new Vector3(x,BankToe,toeZ);
        if(bankZ<toeZ)
        {mesh.AddVertex(a);mesh.AddVertex(b);mesh.AddVertex(c);mesh.AddVertex(a);mesh.AddVertex(c);mesh.AddVertex(d);}
        else
        {mesh.AddVertex(a);mesh.AddVertex(c);mesh.AddVertex(b);mesh.AddVertex(a);mesh.AddVertex(d);mesh.AddVertex(c);}
        mesh.GenerateNormals();
        AddChild(new MeshInstance3D {Mesh=mesh.Commit(),MaterialOverride=Material(new Color("#7e6e54"))});
    }

    internal int RenderedRiverChunks=>waterChunks.Count;

    internal bool VerifyRiverSeam(SettlementTile a,SettlementTile b)
    {
        if(!waterChunks.TryGetValue(a,out var first)||!waterChunks.TryGetValue(b,out var second)||
            first.Mesh is not Mesh m1||second.Mesh is not Mesh m2)return false;
        int dx=b.X-a.X,dz=b.Z-a.Z;
        if(System.Math.Abs(dx)+System.Math.Abs(dz)!=1)return false;
        float border=16*(dx==0?System.Math.Max(a.Z,b.Z):System.Math.Max(a.X,b.X));
        HashSet<(Vector3,Vector2)> Sample(Mesh mesh)
        {
            var arrays=mesh.SurfaceGetArrays(0);
            var points=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var uvs=arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            return points.Select((p,i)=>(p,uvs[i])).Where(v=>(dx==0?v.p.Z:v.p.X)==border).ToHashSet();
        }
        var edge=Sample(m1);
        return edge.Count==2 && edge.SetEquals(Sample(m2)) &&
            edge.All(e=>Mathf.IsEqualApprox(e.Item1.Y,RiverLevel)&&e.Item2==new Vector2(e.Item1.X,e.Item1.Z));
    }
}
