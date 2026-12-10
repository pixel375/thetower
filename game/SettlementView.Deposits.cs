using Godot;
using System.Collections.Generic;

namespace Tower.Game;

public partial class SettlementView
{
    private static readonly string[] DepositFallbackIds={"wood","stone","copper","iron","coal","oil"};
    private readonly Dictionary<string,ArrayMesh> depositFallbackMeshes=new();
    private StandardMaterial3D? depositMatte,depositGloss;
    private ShaderMaterial? oreStrataMatte;

    private MeshInstance3D DrawDepositFallback(string resource,Vector3 tileCenter)
    {
        depositMatte??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,Roughness=.91f};
        depositGloss??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,Roughness=.32f};
        if(resource is "iron" or "coal")
            oreStrataMatte??=new ShaderMaterial{Shader=GD.Load<Shader>("res://art/settlement-ore-strata.gdshader")};
        var node=new MeshInstance3D{
            Mesh=GetDepositFallbackMesh(resource),
            MaterialOverride=resource is "iron" or "coal"?oreStrataMatte:resource=="oil"?depositGloss:depositMatte,
            Position=tileCenter
        };
        AddChild(node);
        return node;
    }

    private ArrayMesh GetDepositFallbackMesh(string id)
    {
        if(depositFallbackMeshes.TryGetValue(id,out var existing))return existing;
        using var tool=new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        void Triangle(Vector3 a,Vector3 b,Vector3 c,Color color)
        {
            // SurfaceTool winds clockwise; duplicate face vertices for crisp facets.
            var normal=(c-a).Cross(b-a).Normalized();
            if(normal.LengthSquared()<.5f)return;
            foreach(var v in new[]{a,b,c})
            {tool.SetNormal(normal);tool.SetColor(color);tool.AddVertex(v);}
        }
        void Ring(float x,float z,float width,float depth,float yaw,int seed,int count,
            (float Y,float Radius,string Tone)[] levels)
        {
            Vector3 V(int side,(float Y,float Radius,string Tone) level)
            {
                float angle=Mathf.Tau*side/count;
                float squash=1f+.058f*Mathf.Sin(angle*3f+seed)+.028f*Mathf.Cos(angle*2f-seed);
                float u=Mathf.Cos(angle)*width*level.Radius*squash;
                float v=Mathf.Sin(angle)*depth*level.Radius*squash;
                return new Vector3(x+u*Mathf.Cos(yaw)-v*Mathf.Sin(yaw),level.Y,z+u*Mathf.Sin(yaw)+v*Mathf.Cos(yaw));
            }
            for(int ring=0;ring<levels.Length-1;ring++)
                for(int side=0;side<count;side++)
                {
                    int next=(side+1)%count;
                    var lower=levels[ring];var upper=levels[ring+1];
                    var tone=new Color(lower.Tone).Lerp(new Color("#383b35"),.17f*(.5f+.5f*Mathf.Sin(side*2.31f+seed)));
                    Triangle(V(side,lower),V(next,lower),V(next,upper),tone);
                    Triangle(V(side,lower),V(next,upper),V(side,upper),tone);
                }
            var top=levels[^1];
            for(int side=0;side<count;side++)
                Triangle(new Vector3(x,top.Y,z),V(side,top),V((side+1)%count,top),new Color(top.Tone));
        }
        void Boulder(float x,float z,float w,float d,float h,float yaw,int seed,string flank,string face,string cap)
            =>Ring(x,z,w,d,yaw,seed,7,new[]{(.003f,.62f,flank),(.16f*h,1f,flank),(.69f*h,.86f,face),(h,.41f,cap)});
        void Strata(float x,float z,float w,float d,float h,float yaw,int seed,string flank,string seam,string cap)
            =>Ring(x,z,w,d,yaw,seed,7,new[]{(.003f,.69f,flank),(.19f*h,1f,flank),(.46f*h,.93f,seam),
                (.66f*h,.86f,flank),(.84f*h,.66f,cap),(h,.37f,cap)});
        void Cedar(float x,float z,float w,float h,int seed)
        {
            Ring(x,z,.036f,.036f,.2f,seed,6,new[]{(.006f,1f,"#695440"),(.58f*h,.69f,"#80684e")});
            Ring(x,z,w,w,.16f*seed,seed,7,new[]{(.22f*h,.62f,"#293e37"),(.30f*h,1f,"#3d5647"),
                (.66f*h,.17f,"#5d7354")});
            Ring(x,z,w*.81f,w*.81f,.16f*seed+.19f,seed+3,7,new[]{(.43f*h,.54f,"#354c41"),
                (.50f*h,1f,"#49634e"),(.80f*h,.30f,"#617652"),(h,.065f,"#758460")});
        }
        // Reference-led large masses: iron has tall shale fins with a muted
        // red band; coal reads as one long black bed under a low overhang.
        // Fine paint is object-space and independent of the tessellation.
        void OreLedge(float u0,float v0,float width,float depth,float height,float tilt,
                      int seed,bool coal,bool debris=false)
        {
            const int count=14;
            float[] y={.003f,.07f,.24f,.30f,.57f,.64f,.80f,.94f,1f};
            float[] scale=coal?new[]{.78f,.88f,.92f,.89f,.895f,1f,1f,.94f,.73f}
                :new[]{.90f,1f,.99f,.965f,.88f,.86f,.82f,.79f,.67f};
            float angle=-.735f;
            var co=Mathf.Cos(angle); var si=Mathf.Sin(angle);
            Vector3 V(float u,float z,float level)=>new(u*co-z*si,level,u*si+z*co);
            var rings=new Vector3[y.Length,count];
            for(int j=0;j<y.Length;j++)
            for(int k=0;k<count;k++)
            {
                float a=k*Mathf.Tau/count+.12f;
                float wobble=1f+.062f*Mathf.Sin(a*3f+seed)+.043f*Mathf.Cos(a*5f-j*.62f+seed);
                float ahead=coal?.019f:.100f;
                float Axis(float a)=>Mathf.Sign(a)*Mathf.Pow(Mathf.Abs(a),coal?.83f:.78f);
                float u=u0+Axis(Mathf.Cos(a))*width*scale[j]*wobble+y[j]*ahead;
                float v=v0+Axis(Mathf.Sin(a))*depth*scale[j]*wobble-y[j]*(coal?.021f:.043f);
                float extra=j==0?0:(Mathf.Sin(k*2.71f+seed)*.011f+Mathf.Cos(k*1.48f+j*.61f)*.007f)
                    *Mathf.Min(1f,height/.22f);
                float h=Mathf.Max(.003f,y[j]*height+y[j]*tilt*Mathf.Cos(a)+extra);
                rings[j,k]=V(u,v,h);
            }
            var slate=new Color(coal?"#83736d":"#625c69");
            var cap=new Color(coal?"#aea098":"#9c96a3");
            var deep=new Color(coal?"#25232a":"#745055");
            var weathered=new Color(coal?"#49454f":"#885e60");
            var darkCrease=new Color(coal?"#332f36":"#484347");
            for(int j=0;j<y.Length-1;j++)
            for(int k=0;k<count;k++)
            {
                int l=(k+1)%count;
                float v=.5f+.5f*Mathf.Sin(k*2.69f+seed);
                bool seam=!debris && j is 3 or 4;
                var c=seam?deep.Lerp(weathered,v*.46f):slate.Lerp(cap,j>=6?.52f:.13f);
                if(j==5 && !debris)c=c.Lerp(darkCrease,.24f);
                // Insert a chipped midpoint rather than stretching one flat
                // quadrilateral across a whole tall side.
                var a=rings[j,k];var b=rings[j,l];var d=rings[j+1,k];var e=rings[j+1,l];
                var h=(a+b+d+e)*.25f;
                var radial=V(h.X*co+h.Z*si-u0,-h.X*si+h.Z*co-v0,0).Normalized();
                h+=radial*(v-.40f)*.014f;
                Triangle(a,b,h,c.Darkened(v*.066f));Triangle(b,e,h,c.Lightened(v*.054f));
                Triangle(e,d,h,c.Lightened(v*.032f));Triangle(d,a,h,c);
            }
            var center=V(u0+(coal?.019f:.100f),v0-(coal?.021f:.043f),height*.994f);
            for(int k=0;k<count;k++)
            {
                var a=rings[y.Length-1,k];var b=rings[y.Length-1,(k+1)%count];
                var middle=(center+a+b)/3f+Vector3.Up*(.005f*Mathf.Sin(k*4.13f+seed));
                var tone=cap.Lerp(slate,.05f+.14f*(.5f+.5f*Mathf.Sin(k*1.66f+seed)));
                Triangle(center,a,middle,tone);Triangle(a,b,middle,tone.Lightened(.045f));
                Triangle(b,center,middle,tone.Darkened(.035f));
            }
        }
        void OreDebris(bool coal)
        {
            Ring(0,0,.413f,.330f,-.66f,17,17,new[]{(.002f,.94f,"#524537"),
                (.018f,1f,"#66503d"),(.026f,.92f,"#765941")});
            OreLedge(-.257f,.101f,.100f,.074f,.091f,.018f,3,coal,true);
            OreLedge(.169f,.220f,.093f,.066f,.084f,.020f,8,coal,true);
            OreLedge(-.160f,-.235f,.068f,.068f,.103f,.024f,7,coal,true);
            foreach(var at in new[]{new Vector3(-.263f,.019f,.173f),new Vector3(.268f,.018f,.191f)})
                for(int k=0;k<6;k++)
                {
                    float a=k*Mathf.Tau/6f;
                    Vector3 dir=new(Mathf.Cos(a),0,Mathf.Sin(a));
                    Vector3 side=new(-dir.Z,0,dir.X);
                    var crease=at+dir*.023f+Vector3.Up*.041f;
                    var tip=at+dir*(.044f+k*.003f)+Vector3.Up*(.050f+.019f*(k%3));
                    Triangle(at+side*.014f,crease,tip,new("#746d3e"));
                    Triangle(at-side*.014f,tip,crease,new("#89804a"));
                }
        }
        switch(id)
        {
            case "wood":
                Ring(0,0,.39f,.35f,.1f,17,9,new[]{(.002f,.94f,"#585344"),(.02f,1f,"#6b674e"),(.038f,.80f,"#756c50")});
                Cedar(-.20f,.12f,.174f,.69f,3);Cedar(.149f,.025f,.187f,.94f,7);Cedar(-.047f,-.189f,.155f,.78f,5);
                break;
            case "stone":
                Boulder(-.10f,-.06f,.256f,.213f,.45f,-.33f,5,"#636962","#828984","#a1a89a");
                Boulder(.198f,.063f,.151f,.159f,.27f,.19f,11,"#6e7369","#8d9188","#a6ab9d");
                Boulder(-.043f,.238f,.154f,.126f,.18f,.42f,7,"#626760","#818980","#9aa093");
                break;
            case "copper":
                Strata(-.087f,.071f,.27f,.147f,.32f,-.53f,9,"#665747","#ad6f4d","#8e7b66");
                Strata(.165f,-.119f,.178f,.135f,.22f,-.52f,3,"#73604e","#b47a53","#a08a6b");
                Boulder(-.06f,.278f,.09f,.074f,.104f,.3f,5,"#725a49","#a06144","#b57e54");
                break;
            case "iron":
                OreDebris(false);
                OreLedge(-.168f,-.057f,.147f,.131f,.56f,.094f,11,false);
                OreLedge(-.004f,-.008f,.199f,.161f,.76f,.111f,3,false);
                OreLedge(.182f,.051f,.126f,.123f,.465f,.088f,6,false);
                OreLedge(.032f,.183f,.121f,.125f,.28f,.044f,9,false,true);
                break;
            case "coal":
                OreDebris(true);
                OreLedge(-.029f,-.080f,.349f,.190f,.378f,.092f,3,true);
                OreLedge(.125f,-.106f,.199f,.123f,.395f,.061f,6,true,true);
                OreLedge(-.015f,.149f,.284f,.121f,.187f,.034f,9,true,true);
                break;
            case "oil":
                Ring(0,0,.40f,.316f,.26f,22,12,new[]{(.004f,.84f,"#5e5848"),(.022f,1f,"#746953"),
                    (.053f,.94f,"#4c443c"),(.057f,.82f,"#302b29")});
                Ring(0,0,.333f,.258f,.26f,22,12,new[]{(.058f,.98f,"#262629"),(.062f,1f,"#1e2022")});
                Ring(-.067f,-.047f,.148f,.021f,.29f,9,9,new[]{(.063f,.91f,"#303133"),(.064f,1f,"#464844")});
                Ring(.10f,.044f,.11f,.012f,.26f,7,7,new[]{(.063f,.91f,"#323434"),(.064f,1f,"#414444")});
                break;
            default:
                Boulder(0,0,.19f,.17f,.22f,.18f,7,"#696b61","#85877b","#a0a392");
                break;
        }
        var mesh=tool.Commit();
        depositFallbackMeshes.Add(id,mesh);
        return mesh;
    }

    internal bool VerifyDepositFallbackFit()
    {
        foreach(string id in DepositFallbackIds)
        {
            var model=GetDepositFallbackMesh(id);
            var extent=model.GetAabb();
            if(!extent.Position.IsFinite() || !extent.Size.IsFinite() || extent.Position.Y<0 || extent.End.Y>1.45f ||
                extent.Size.X<.47f || extent.Size.Z<.37f || extent.Size.Y<.02f)return false;
            var pts=model.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            if(pts.Length<18)return false;
            foreach(var pt in pts)
                if(!pt.IsFinite() || pt.X*pt.X+pt.Z*pt.Z>.48f*.48f)return false;
        }
        return true;
    }
}
