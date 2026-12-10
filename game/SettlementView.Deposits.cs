using Godot;
using System.Collections.Generic;

namespace Tower.Game;

public partial class SettlementView
{
    private static readonly string[] DepositFallbackIds={"wood","stone","copper","iron","coal","oil"};
    private readonly Dictionary<string,ArrayMesh> depositFallbackMeshes=new();
    private StandardMaterial3D? depositMatte,depositGloss;

    private MeshInstance3D DrawDepositFallback(string resource,Vector3 tileCenter)
    {
        depositMatte??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,Roughness=.91f};
        depositGloss??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,Roughness=.32f};
        var node=new MeshInstance3D{
            Mesh=GetDepositFallbackMesh(resource),
            MaterialOverride=resource=="oil"?depositGloss:depositMatte,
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
        // The approved forest has exactly three firs of staggered height,
        // not repeated stacked cones. Boughs flare into blunt, upturned
        // scallops and roots visibly spring out of the trunks.
        void ReferenceFir(float x,float z,float spread,float height,int seed)
        {
            var bark=new Color("#6f4b36");
            Ring(x,z,.045f,.043f,seed*.15f,seed,9,new[]{(.003f,1.28f,"#5b402e"),
                (.125f*height,1.0f,"#6f4934"),(.53f*height,.62f,"#694533"),(.83f*height,.42f,"#654631")});
            for(int i=0;i<5;i++)
            {
                float a=i*Mathf.Tau/5f+seed*.24f;
                Vector3 dir=new(Mathf.Cos(a),0,Mathf.Sin(a)),perp=new(-dir.Z,0,dir.X);
                var c=new Vector3(x,.002f,z);var toe=c+dir*.091f;
                var crown=c+dir*.026f+Vector3.Up*.084f;
                Triangle(toe,c+perp*.021f,crown,bark);
                Triangle(toe,crown,c-perp*.021f,bark.Darkened(.15f));
            }
            for(int layer=0;layer<6;layer++)
            {
                float f=layer/5f;
                float y=height*(.34f+.548f*f);
                float radius=spread*(1f-.81f*f);
                int lobes=layer<3?8:7;
                // Dense internal foliage fills the gaps between the
                // modeled branch fans without flattening their outer edges.
                Ring(x,z,radius*.72f,radius*.72f,seed*.37f+layer*.39f,seed+layer,11,
                    new[]{(y-height*.026f,.91f,"#343d29"),(y+height*.019f,1f,"#405030"),
                      (y+height*.093f,.80f,"#4d5c36"),(y+height*.175f,.13f,"#58653a")});
                for(int l=0;l<lobes;l++)
                {
                    float a=(l+layer*.43f)*Mathf.Tau/lobes+seed*.53f;
                    float mottling=.5f+.5f*Mathf.Sin(l*1.7f+layer*1.8f+seed);
                    float r=radius*(.90f+.13f*mottling);
                    Vector3 dir=new(Mathf.Cos(a),0,Mathf.Sin(a)),perp=new(-dir.Z,0,dir.X);
                    var c=new Vector3(x,y,z);
                    var apex=c+Vector3.Up*height*(layer==5?.114f:.221f);
                    var nearL=c+dir*(r*.54f)+perp*(r*.39f)+Vector3.Up*(height*.059f);
                    var nearR=c+dir*(r*.54f)-perp*(r*.39f)+Vector3.Up*(height*.059f);
                    var endL=c+dir*(r*.90f)+perp*(r*.213f)-Vector3.Up*(height*.017f);
                    var endR=c+dir*(r*.90f)-perp*(r*.213f)-Vector3.Up*(height*.020f);
                    var keel=c+dir*(r*.63f)+Vector3.Up*(height*.080f);
                    var tip=c+dir*(r*1.065f);
                    var medium=new Color("#4a592e").Lerp(new Color("#5d6b34"),mottling*.48f);
                    var tipTone=medium.Lerp(new Color("#798747"),.54f+.27f*f);
                    var bottom=new Color("#2b3926").Lerp(medium,.27f);
                    Triangle(apex,nearR,keel,medium);Triangle(apex,keel,nearL,medium.Darkened(.06f));
                    Triangle(nearR,endR,keel,medium);Triangle(endR,tip,keel,tipTone);
                    Triangle(tip,endL,keel,tipTone.Darkened(.075f));Triangle(endL,nearL,keel,medium);
                    Triangle(nearR,apex,c,bottom);Triangle(nearL,c,apex,bottom);
                    Triangle(tip,endR,c,bottom);Triangle(endL,tip,c,bottom);
                    Triangle(endR,nearR,c,bottom);Triangle(nearL,endL,c,bottom);
                }
            }
        }
        // A thick native slab profile, skewed with the strata rise. The two
        // slate banks flank one coherent copper seam with a small patina rim.
        void CopperLayer(float widthCenter,float length,float width,float baseY,float thickness,int bank)
        {
            var corners=new Vector2[]{new(-.92f,-.72f),new(-.47f,-1f),new(.48f,-.91f),
                new(.95f,-.55f),new(1f,.36f),new(.56f,.99f),new(-.43f,.91f),new(-1f,.43f)};
            var rings=new Vector3[4,corners.Length];
            for(int k=0;k<4;k++)for(int i=0;i<corners.Length;i++)
            {
                var p=corners[i];
                float mul=k is 0 or 3?.86f:1f;
                float u=p.X*length*mul, v=widthCenter+p.Y*width*mul;
                float x=u*.58f+v*.81f,z=-u*.81f+v*.58f;
                float lift=Mathf.Max(.004f,baseY+(u+length)*.14f);
                float rough=(Mathf.Sin(i*2.49f+bank)*.024f+Mathf.Cos(i*1.3f)*.009f);
                float mass=thickness*Mathf.Lerp(.30f,1.15f,Mathf.Clamp((u+length)/(length*2f),0,1));
                float y=k switch{0=>lift,1=>lift+mass*.23f,2=>lift+mass*.83f,_=>lift+mass};
                rings[k,i]=new(x,Mathf.Max(.003f,y+(k==0?0:rough)),z);
            }
            var shale=new Color("#655e66");
            var bright=new Color("#918690");
            var bronze=new Color("#a95e3b");
            var copperTop=new Color("#bc7953");
            var oxidation=new Color("#607a71");
            bool seam=bank==0;
            for(int j=0;j<3;j++)for(int i=0;i<corners.Length;i++)
            {
                var range=(i+1)%corners.Length;
                var c=seam?bronze:shale;
                c=c.Lerp(seam?copperTop:bright,j==2?.52f:.16f);
                if(seam && j==2 && i is 1 or 3 or 6)c=c.Lerp(oxidation,.60f);
                c=c.Darkened(.10f*(.5f+.5f*Mathf.Sin(i*1.33f+bank)));
                Triangle(rings[j,i],rings[j,range],rings[j+1,range],c);
                Triangle(rings[j,i],rings[j+1,range],rings[j+1,i],c.Lightened(.055f));
            }
            Vector3 middle=new(widthCenter*.81f,Mathf.Max(.004f,baseY+length*.14f)+thickness*.71f,widthCenter*.58f);
            for(int i=0;i<corners.Length;i++)
            {
                var c=seam?copperTop:bright;
                c=c.Lerp(seam?bronze:shale,.14f+.16f*Mathf.Sin(i*1.7f+bank));
                if(seam && i is 3 or 7)c=c.Lerp(oxidation,.34f);
                Triangle(middle,rings[3,i],rings[3,(i+1)%corners.Length],c);
            }
        }
        switch(id)
        {
            case "wood":
                Ring(0,0,.354f,.310f,.11f,17,15,new[]{(.002f,.94f,"#5c5d39"),(.016f,1f,"#705a40"),(.027f,.88f,"#7c593e")});
                ReferenceFir(-.153f,.010f,.206f,.80f,3);
                ReferenceFir(.113f,-.095f,.235f,1.105f,7);
                ReferenceFir(.055f,.162f,.170f,.59f,5);
                Boulder(-.252f,.225f,.044f,.035f,.031f,.26f,5,"#846755","#9a7e67","#a68b76");
                Boulder(.273f,.111f,.038f,.024f,.028f,-.36f,7,"#826450","#96735c","#ae9274");
                break;
            case "stone":
                Boulder(-.10f,-.06f,.256f,.213f,.45f,-.33f,5,"#636962","#828984","#a1a89a");
                Boulder(.198f,.063f,.151f,.159f,.27f,.19f,11,"#6e7369","#8d9188","#a6ab9d");
                Boulder(-.043f,.238f,.154f,.126f,.18f,.42f,7,"#626760","#818980","#9aa093");
                break;
            case "copper":
                Ring(0,0,.406f,.317f,.30f,18,12,new[]{(.002f,.91f,"#5d5741"),(.018f,1f,"#68513e"),(.027f,.95f,"#775b45")});
                CopperLayer(-.139f,.337f,.151f,.023f,.329f,-1);
                CopperLayer(.006f,.352f,.083f,.012f,.260f,0);
                CopperLayer(.142f,.320f,.119f,.003f,.189f,1);
                Boulder(-.212f,.220f,.065f,.051f,.055f,.54f,1,"#635761","#7d7379","#948981");
                Boulder(.253f,-.184f,.073f,.049f,.062f,.1f,9,"#5e555c","#756a75","#8d8287");
                break;
            case "iron":
                Strata(-.143f,-.025f,.185f,.17f,.47f,-.03f,7,"#555950","#8c5849","#747970");
                Strata(.110f,-.089f,.164f,.181f,.56f,.19f,13,"#565c56","#9a6651","#868983");
                Strata(.069f,.19f,.165f,.143f,.34f,.27f,4,"#565b52","#805044","#757b70");
                break;
            case "coal":
                Strata(-.062f,-.023f,.313f,.172f,.27f,.32f,13,"#555b56","#292e30","#828680");
                Strata(.112f,.14f,.24f,.137f,.18f,.28f,9,"#505451","#262c30","#727770");
                Boulder(-.255f,.158f,.104f,.088f,.113f,-.12f,3,"#333a3b","#44494a","#59605c");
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
