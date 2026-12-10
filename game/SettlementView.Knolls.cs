using Godot;
using System.Collections.Generic;
using Tower.Core;

namespace Tower.Game;

public partial class SettlementView
{
    private const int RockSides=8;
    private const float MaxKnollRadius=.455f;
    private readonly Dictionary<int,ArrayMesh> rockKnollMeshes=new();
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
        AddChild(new MeshInstance3D
        {
            Name="Rocky knoll",Mesh=GetRockKnoll(shape),MaterialOverride=rockKnollMaterial,
            Position=ground,Rotation=new Vector3(0,turn*Mathf.Pi*.5f,0)
        });
    }

    private ArrayMesh GetRockKnoll(int shape)
    {
        if(rockKnollMeshes.TryGetValue(shape,out var cached))return cached;
        using var mesh=new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);

        // Rounded octagonal toe, split shoulder, steep exposed rock face,
        // and a small beveled cap; all silhouettes stay inside the blocked cell.
        float[] widths=shape switch
        {
            0 => [.411f,.443f,.384f,.261f,.117f],
            1 => [.420f,.441f,.393f,.325f,.158f],
            _ => [.415f,.442f,.319f,.217f,.104f]
        };
        // Broad broken shale shelf, low sedimentary steps, and a narrow
        // exposed spine. Keep ledges irregular rather than stacking rings.
        float[] levels=shape switch
        {
            0 => [-.038f,.095f,.212f,.445f,.588f],
            1 => [-.038f,.080f,.175f,.330f,.548f],
            _ => [-.038f,.112f,.278f,.476f,.607f]
        };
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
                0=>darker.Lerp(lichen,(k+shape)%3==0?.36f:.10f),
                1=>shale.Lerp(darker,shape==1?.42f:.27f),
                2=>shale.Lerp(band,(k+shape)%4==1?.70f:shape==1?.47f:.19f),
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
            if(box.Size.X<.66f || box.Size.Z<.66f || box.Size.Y<.58f || box.Size.Y>.94f ||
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
        return heights.Count==3;
    }
}
