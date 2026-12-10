using Godot;
using Tower.Core;
using System.Collections.Generic;
using System.Linq;

namespace Tower.Game;

public partial class SettlementView
{
    private const float RiverLevel=-.18f;
    private const int BankSections=64;
    private const float GroundTop=-.03f;
    private readonly Dictionary<SettlementTile,MeshInstance3D> waterChunks=new();
    private ShaderMaterial? riverMaterial;
    private readonly Dictionary<SettlementTile,MeshInstance3D> bankChunks=new();
    private StandardMaterial3D? riverBankMaterial;
    private static readonly Color[] RiverBankTones={new("#817751"),new("#a48a60"),new("#937657"),new("#746d50"),new("#524f40")};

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
        riverMaterial.SetShaderParameter("north_bank",(float)StartingRegion.FrontierRiverStartZ);
        riverMaterial.SetShaderParameter("south_bank",(float)StartingRegion.FrontierRiverEndZ);
        waterChunks.Add(plot,WaterSheet(ox,start,end,riverMaterial));
        if(start==StartingRegion.FrontierRiverStartZ)
            bankChunks.Add(plot,Bank(ox,start,1));
        if(end==StartingRegion.FrontierRiverEndZ)
            bankChunks.Add(plot,Bank(ox,end,-1));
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

    private MeshInstance3D Bank(int x,int bankZ,int riverward)
    {
        using var mesh=new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        float phase=riverward==1?.54f:2.13f;
        void Add(float worldX,int layer)
        {
            // Water contour and vertex color are functions of world X, not the plot.
            // Layer 3 sits at the exact waterline; all geometry lies in the wet band.
            float shore=.29f+.065f*Mathf.Sin(worldX*1.4f+phase)+.032f*Mathf.Sin(worldX*3.61f-phase);
            float distance=layer switch {0=>0f,1=>shore*.29f,2=>shore*.74f,3=>shore,_=>shore+.22f};
            float ridge=.018f*Mathf.Sin(worldX*2.7f+phase)+.012f*Mathf.Sin(worldX*6.1f);
            float y=layer switch {0=>GroundTop,1=>-.069f+ridge,2=>-.121f+ridge*.72f,3=>RiverLevel,_=>-.31f};
            float z=bankZ+riverward*distance;
            var baseColor=RiverBankTones[layer];
            float shade=.5f+.5f*Mathf.Sin(worldX*4.1f+phase+layer*.52f);
            mesh.SetColor(baseColor.Lerp(new Color("#504d3e"),shade*.19f));
            mesh.SetUV(new Vector2(worldX,z));
            mesh.AddVertex(new(worldX,y,z));
        }
        for(int segment=0;segment<BankSections;segment++)
        {
            float a=x+16f*segment/BankSections,b=x+16f*(segment+1)/BankSections;
            for(int layer=0;layer<4;layer++)
            {
                if(riverward==1)
                {
                    Add(a,layer);Add(b,layer);Add(b,layer+1);
                    Add(a,layer);Add(b,layer+1);Add(a,layer+1);
                }
                else
                {
                    Add(a,layer);Add(b,layer+1);Add(b,layer);
                    Add(a,layer);Add(a,layer+1);Add(b,layer+1);
                }
            }
        }
        mesh.GenerateNormals();
        riverBankMaterial??=new StandardMaterial3D {VertexColorUseAsAlbedo=true,Roughness=.93f};
        var bank=new MeshInstance3D {Mesh=mesh.Commit(),MaterialOverride=riverBankMaterial};
        AddChild(bank);
        return bank;
    }

    internal int RenderedRiverChunks=>waterChunks.Count;

    internal bool VerifyRiverMaterialFit()
    {
        if(riverMaterial?.Shader?.ResourcePath!="res://art/settlement-current.gdshader" ||
            !Mathf.IsEqualApprox(riverMaterial.GetShaderParameter("north_bank").AsSingle(),StartingRegion.FrontierRiverStartZ) ||
            !Mathf.IsEqualApprox(riverMaterial.GetShaderParameter("south_bank").AsSingle(),StartingRegion.FrontierRiverEndZ))return false;
        int pairsAcrossFlow=0,pairsAlongFlow=0;
        foreach(var pair in waterChunks)
        {
            if(pair.Value.MaterialOverride?.GetInstanceId()!=riverMaterial.GetInstanceId())return false;
            var east=new SettlementTile(pair.Key.X+1,pair.Key.Z);
            var south=new SettlementTile(pair.Key.X,pair.Key.Z+1);
            if(waterChunks.ContainsKey(east))
            {
                if(!VerifyRiverSeam(pair.Key,east))return false;
                pairsAlongFlow++;
            }
            if(waterChunks.ContainsKey(south))
            {
                if(!VerifyRiverSeam(pair.Key,south))return false;
                pairsAcrossFlow++;
            }
        }
        return pairsAcrossFlow>0&&pairsAlongFlow>0;
    }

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
        if(edge.Count!=2 || !edge.SetEquals(Sample(m2)) ||
            !edge.All(e=>Mathf.IsEqualApprox(e.Item1.Y,RiverLevel)&&e.Item2==new Vector2(e.Item1.X,e.Item1.Z)))return false;
        if(dx==0)return true;
        if(!bankChunks.TryGetValue(a,out var bankA)||!bankChunks.TryGetValue(b,out var bankB)||
            bankA.Mesh is not Mesh bankMeshA||bankB.Mesh is not Mesh bankMeshB)return false;
        var bankEdge=Sample(bankMeshA);
        return bankEdge.Count==5&&bankEdge.SetEquals(Sample(bankMeshB));
    }
}
