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
    private const string AuthoredRiverPath="res://art/terrain_materials/RiverCurrentAlbedo.png";

    internal bool HasAuthoredRiverCurrent=>riverMaterial?.GetShaderParameter("has_authored_current").AsBool()==true &&
        riverMaterial.GetShaderParameter("authored_current").AsGodotObject() is Texture2D art &&
        art.ResourcePath==AuthoredRiverPath;

    private ShaderMaterial RiverMaterial()
    {
        if(riverMaterial!=null)return riverMaterial;
        var material=new ShaderMaterial{Shader=GD.Load<Shader>("res://art/settlement-current.gdshader")};
        material.SetShaderParameter("bent_layout",BentRiverLayout);
        material.SetShaderParameter("north_bank",(float)StartingRegion.FrontierRiverStartZ);
        material.SetShaderParameter("south_bank",(float)StartingRegion.FrontierRiverEndZ);
        if(ResourceLoader.Exists(AuthoredRiverPath))
        {
            var art=GD.Load<Texture2D>(AuthoredRiverPath);
            material.SetShaderParameter("authored_current",art);
            material.SetShaderParameter("has_authored_current",art!=null);
        }
        return riverMaterial=material;
    }
    private readonly Dictionary<SettlementTile,MeshInstance3D> bankChunks=new();
    private Material? riverBankMaterial;
    internal const string RiverbankAlbedoPath="res://art/terrain_materials/RiverbankAlbedo.png";
    internal bool HasAuthoredRiverbank=>riverBankMaterial is ShaderMaterial authored &&
        authored.GetShaderParameter("riverbank_albedo").AsGodotObject() is Texture2D;

    private static Material CreateRiverbankMaterial()
    {
        if(ResourceLoader.Exists(RiverbankAlbedoPath,"Texture2D") &&
            GD.Load<Texture2D>(RiverbankAlbedoPath) is { } albedo &&
            GD.Load<Shader>("res://art/settlement-riverbank.gdshader") is { } shader)
        {
            var material=new ShaderMaterial{Shader=shader};
            material.SetShaderParameter("riverbank_albedo",albedo);
            material.SetShaderParameter("water_level",RiverLevel);
            return material;
        }
        return new StandardMaterial3D{VertexColorUseAsAlbedo=true,Roughness=.93f};
    }
    private static readonly Color[] RiverBankTones={new("#817751"),new("#a48a60"),new("#937657"),new("#746d50"),new("#524f40")};

    private MeshInstance3D DrawPlotSlab(SettlementTile plot,int ox,int oz)
    {
        if(BentRiverLayout)return DrawBentPlot(plot,ox,oz);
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
        waterChunks.Add(plot,WaterSheet(ox,start,end,RiverMaterial()));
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
        Vector3 Profile(float worldX,int layer)
        {
            // World-anchored profile. Layer 3 is the exact waterline.
            float shore=.29f+.065f*Mathf.Sin(worldX*1.4f+phase)+.032f*Mathf.Sin(worldX*3.61f-phase);
            float distance=layer switch {0=>0f,1=>shore*.29f,2=>shore*.74f,3=>shore,_=>shore+.22f};
            float ridge=.018f*Mathf.Sin(worldX*2.7f+phase)+.012f*Mathf.Sin(worldX*6.1f);
            float y=layer switch {0=>GroundTop,1=>-.069f+ridge,2=>-.121f+ridge*.72f,3=>RiverLevel,_=>-.31f};
            return new(worldX,y,bankZ+riverward*distance);
        }
        // Both plots sample the same centered tangent, even at their end
        // vertices. Per-mesh triangle averaging otherwise makes lighting seams.
        void Add(float worldX,int layer)
        {
            var point=Profile(worldX,layer);
            const float sample=.125f; // Half a cross-section step.
            var along=Profile(worldX+sample,layer)-Profile(worldX-sample,layer);
            var across=Profile(worldX,System.Math.Min(4,layer+1))-Profile(worldX,System.Math.Max(0,layer-1));
            var outward=(riverward==1?across.Cross(along):along.Cross(across)).Normalized();
            var baseColor=RiverBankTones[layer];
            float shade=.5f+.5f*Mathf.Sin(worldX*4.1f+phase+layer*.52f);
            mesh.SetColor(baseColor.Lerp(new Color("#504d3e"),shade*.19f));
            mesh.SetUV(new Vector2(point.X,point.Z));
            mesh.SetNormal(outward);
            mesh.AddVertex(point);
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
        riverBankMaterial??=CreateRiverbankMaterial();
        var bank=new MeshInstance3D {Mesh=mesh.Commit(),MaterialOverride=riverBankMaterial};
        AddChild(bank);
        return bank;
    }

    internal int RenderedRiverChunks=>waterChunks.Count;

    internal bool VerifyRiverMaterialFit()
    {
        if(ResourceLoader.Exists(RiverbankAlbedoPath,"Texture2D") && !HasAuthoredRiverbank)return false;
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
        HashSet<(Vector3 Point,Vector2 Uv,Vector3 Normal,Color Tint)> BankEdge(Mesh mesh)
        {
            var arrays=mesh.SurfaceGetArrays(0);
            var points=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var uvs=arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var normals=arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
            var colors=arrays[(int)Mesh.ArrayType.Color].AsColorArray();
            return points.Select((point,i)=>(point,uvs[i],normals[i],colors[i]))
                .Where(v=>v.point.X==border).ToHashSet();
        }
        var bankEdge=BankEdge(bankMeshA);
        return bankEdge.Count==5 && bankEdge.SetEquals(BankEdge(bankMeshB)) &&
            bankEdge.All(v=>v.Normal.Y>0 && Mathf.IsEqualApprox(v.Normal.LengthSquared(),1));
    }
}
