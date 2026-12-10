using Godot;
using System.Collections.Generic;
using Tower.Core;

namespace Tower.Game;

public partial class SettlementView
{
    private const int RockSides=26;
    private const int RockRings=9;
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

        // Hills.png: a connected olive ridge, a tall rounded crown and
        // lower offset shoulder. Localized soil windows never form a track.
        var rows=new Vector3[RockRings,RockSides];
        float peak=shape switch {0=>.58f,1=>.54f,_=>.63f};
        float mirror=shape==1?-1f:1f;
        float Elevation(float x,float z,float radius)
        {
            float u=x*mirror, v=z;
            float Crown(float cx,float cz,float wx,float wz)=>Mathf.Exp(-Mathf.Pow(
                Mathf.Pow((u-cx)/wx,2)+Mathf.Pow((v-cz)/wz,2),1.28f));
            float shelf=Crown(-.185f,.117f,.141f,.188f)*.57f;
            float crest=Crown(.108f,-.088f,.221f,.251f);
            float body=Crown(.002f,.03f,.279f,.308f)*.20f;
            float collar=1f-Mathf.SmoothStep(.32f,.446f,radius);
            return (Mathf.Max(shelf,crest)*.88f+body)*collar*peak-.038f;
        }
        for(int r=0;r<RockRings;r++)
        for(int k=0;k<RockSides;k++)
        {
            float a=k*Mathf.Tau/RockSides;
            float radius=(r+1)*.445f/RockRings;
            float n=1f+.015f*Mathf.Sin(3*a+shape)+.006f*Mathf.Sin(7*a+shape*.8f);
            float x=Mathf.Cos(a)*radius*n,z=Mathf.Sin(a)*radius*n*.96f;
            rows[r,k]=new(x,Elevation(x,z,radius),z);
        }
        float Oval(Vector3 p,float x,float z,float rx,float rz)
            => Mathf.Pow((p.X*mirror-x)/rx,2)+Mathf.Pow((p.Z-z)/rz,2);
        var meadow=new Color("#566137");
        var litGrass=new Color("#848646");
        var exposed=new Color("#795137");
        var earth=new Color("#645943");
        void Tri(Vector3 a,Vector3 b,Vector3 c)
        {
            var normal=(c-a).Cross(b-a).Normalized();
            var p=(a+b+c)/3f;
            float grain=.5f+.5f*Mathf.Sin(p.X*131f+p.Z*107f+p.Y*37f);
            float stripe=.5f+.5f*Mathf.Sin(p.X*23f-p.Z*18f);
            float o1=Oval(p,.255f,.057f,.072f,.108f);
            float o2=Oval(p,-.178f,.242f,.063f,.069f);
            float o3=Oval(p,-.051f,-.229f,.075f,.063f);
            float soil=1f-Mathf.SmoothStep(.50f,1.18f,Mathf.Min(o1,Mathf.Min(o2,o3))+grain*.41f);
            var face=meadow.Lerp(litGrass,Mathf.Clamp(.12f+normal.Y*.33f+stripe*.19f+grain*.13f,0,1));
            face=face.Lerp(exposed.Lightened(grain*.12f),soil*.89f);
            float radial=new Vector2(p.X,p.Z/.96f).Length();
            // Break up the perimeter so the hill reads as land, not a raised coin.
            face=face.Lerp(earth,Mathf.SmoothStep(.381f,.454f,radial)*(.76f+.12f*grain));
            // Grade the facets to a broad rounded crest while retaining
            // crisp facets where small erosion windows interrupt the cover.
            float H(float x,float z)=>Elevation(x,z,new Vector2(x,z/.96f).Length());
            foreach(var v in new[]{a,b,c})
            {
                const float d=.008f;
                var smooth=new Vector3(H(v.X-d,v.Z)-H(v.X+d,v.Z),d*2f,
                    H(v.X,v.Z-d)-H(v.X,v.Z+d)).Normalized();
                mesh.SetColor(face);mesh.SetNormal(normal.Lerp(smooth,.76f).Normalized());mesh.AddVertex(v);
            }
        }
        var middle=new Vector3(0,Elevation(0,0,0),0);
        for(int k=0;k<RockSides;k++)
            Tri(middle,rows[0,k],rows[0,(k+1)%RockSides]);
        for(int r=0;r<RockRings-1;r++)
        for(int k=0;k<RockSides;k++)
        {
            int n=(k+1)%RockSides;
            Tri(rows[r,k],rows[r+1,k],rows[r+1,n]);
            Tri(rows[r,k],rows[r+1,n],rows[r,n]);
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
            if(box.Size.X<.66f || box.Size.Z<.66f || box.Size.Y<.48f || box.Size.Y>.73f ||
                box.Position.Y>-.02f || box.Position.Y<-.06f)return false;
            heights.Add(Mathf.RoundToInt(box.Size.Y*100f));
            var vertices=mesh.GetFaces();
            if(vertices.Length!=(2*RockRings-1)*RockSides*3)return false;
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
            if(normals.Length!=vertices.Length)return false;
            bool hasLitCrest=false;
            for(int i=0;i<normals.Length;i++)
            {
                if(normals[i].Y<=0 || !normals[i].IsFinite())return false;
                if(vertices[i].Y>=box.End.Y-.043f && normals[i].Y>.52f)hasLitCrest=true;
            }
            if(!hasLitCrest)return false;
        }
        return heights.Count==3;
    }
}
