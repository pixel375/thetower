using System;
using Godot;

namespace Tower.Game;

/// <summary>Shared meshes for ordinary vegetation and rock scenery.</summary>
internal static partial class SettlementScenery
{
    internal const int Variants=3;
    private static readonly ArrayMesh?[] trees=new ArrayMesh[Variants];
    private static readonly ArrayMesh?[] rocks=new ArrayMesh[Variants];
    private static readonly Lazy<ShaderMaterial> surface=new(()=>new ShaderMaterial
        {Shader=GD.Load<Shader>("res://art/settlement-scenery.gdshader")});
    private static readonly Lazy<ShaderMaterial> contact=new(()=>new ShaderMaterial
        {Shader=GD.Load<Shader>("res://art/settlement-ground-contact.gdshader")});
    private static readonly Lazy<PlaneMesh> contactMesh=new(()=>new PlaneMesh{Size=Vector2.One});

    internal static Material Surface=>surface.Value;
    internal static ArrayMesh LayeredTree(int form)=>trees[form]??=BuildTree(form);
    internal static ArrayMesh Outcrop(int form)=>rocks[form]??=BuildOutcrop(form);

    internal static MeshInstance3D Contact(float width,float depth)=>new()
    {
        Name="Scenery ground contact",
        Mesh=contactMesh.Value,
        MaterialOverride=contact.Value,
        Position=new Vector3(0,-.025f,0),
        Scale=new Vector3(width,1,depth),
        CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
    };

    private readonly record struct Point(Vector3 Position,Vector3 Normal,Color Color);

    private static ArrayMesh BuildTree(int form)
    {
        using var mesh=new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);

        float height=form switch {0=>1.00f,1=>.91f,_=>1.06f};
        float lean=form switch {0=>.016f,1=>-.075f,_=>.073f};
        Vector3 Form(Vector3 point)=>new(point.X+point.Y*lean,point.Y*height,point.Z);

        var fork=new Vector3(.012f,.54f,.006f);
        Bark(new(0,-.027f,0),fork,.104f,.060f);
        Bark(fork,new(.04f,.99f,-.025f),.060f,.033f);
        Bark(fork,new(-.206f,.89f,-.032f),.048f,.019f);
        Bark(new(.025f,.65f,0),new(.19f,.86f,.16f),.043f,.021f);
        Bark(new(.023f,.73f,-.027f),new(.086f,.98f,-.16f),.032f,.016f);
        Bark(new(-.015f,.108f,0),new(-.164f,-.026f,.092f),.052f,.017f);
        Bark(new(.025f,.09f,0),new(.15f,-.024f,.079f),.040f,.014f);
        Bark(new(0,.10f,-.03f),new(.018f,-.027f,-.151f),.044f,.013f);

        // One upper crown with overlapping, offset shoulder and branch masses.
        // The low lobes leave a readable fork and a gap above the trunk roots.
        Crown(new(.008f,1.061f,.005f),new(.242f,.267f,.229f),1);
        Crown(new(-.149f,.863f,-.036f),new(.217f,.179f,.191f),6);
        Crown(new(.071f,.962f,-.153f),new(.201f,.199f,.170f),11);
        Crown(new(.121f,.826f,.117f),new(.199f,.170f,.172f),3);
        Crown(new(form==1?-.091f:-.032f,form==2?1.235f:1.166f,-.045f),new(.172f,.186f,.156f),8);
        Crown(new(-.081f,.941f,.167f),new(.166f,.148f,.141f),13);
        mesh.Index();
        return mesh.Commit();

        void Bark(Vector3 origin,Vector3 tip,float baseRadius,float tipRadius)
        {
            const int sides=7;
            var a=Form(origin);var b=Form(tip);
            var axis=(b-a).Normalized();
            var right=axis.Cross(Vector3.Forward).Normalized();
            var back=axis.Cross(right);
            Point End(int k,Vector3 center,float radius,bool top)
            {
                float angle=k*Mathf.Tau/sides+.13f;
                Vector3 normal=right*Mathf.Cos(angle)+back*Mathf.Sin(angle);
                float strength=.5f+.5f*Mathf.Sin(k*2.91f);
                Color tone=new Color("#533b30").Lerp(new Color("#86644b"),strength*(top?.72f:.54f));
                return new(center+normal*radius,normal,tone);
            }
            for(int i=0;i<sides;i++)
            {
                var p=End(i,a,baseRadius,false);var q=End(i+1,b,tipRadius,true);
                Triangle(mesh,p,End(i+1,a,baseRadius,false),q,1);
                Triangle(mesh,p,q,End(i,b,tipRadius,true),1);
            }
        }

        void Crown(Vector3 center,Vector3 radii,int seed)
        {
            const int sides=12;
            float[] levels=[-1.08f,-.53f,.07f,.64f,1.13f];
            float phase=(seed+form*.74f)*.47f;
            Color shade=new Color(form==1?"#3e5236":"#36573e");
            Color sun=new Color(form==2?"#96a764":"#92a460");
            Point Ring(int i,int band)
            {
                float a=(i%sides)*Mathf.Tau/sides+phase;
                float y=Mathf.Sin(levels[band]);
                float w=Mathf.Cos(levels[band])*(1f+.106f*Mathf.Sin(a*3+seed)+.054f*Mathf.Cos(a*5+band*.33f));
                var unit=new Vector3(Mathf.Cos(a)*w,y,Mathf.Sin(a)*w);
                var normal=(unit/radii).Normalized();
                float light=Mathf.Clamp(.47f+y*.33f+.09f*Mathf.Cos(a*2+seed)+.065f*Mathf.Sin(seed),0,1);
                return new(Form(center+unit*radii),normal,shade.Lerp(sun,light));
            }
            var floor=new Point(Form(center-new Vector3(0,radii.Y,0)),Vector3.Down,shade);
            var top=new Point(Form(center+new Vector3(0,radii.Y,0)),Vector3.Up,shade.Lerp(sun,.92f));
            for(int i=0;i<sides;i++)
            {
                Triangle(mesh,floor,Ring(i,0),Ring(i+1,0),0);
                for(int band=0;band<levels.Length-1;band++)
                {
                    Triangle(mesh,Ring(i,band),Ring(i+1,band),Ring(i+1,band+1),0);
                    Triangle(mesh,Ring(i,band),Ring(i+1,band+1),Ring(i,band+1),0);
                }
                Triangle(mesh,top,Ring(i,levels.Length-1),Ring(i+1,levels.Length-1),0);
            }
        }
    }

    private static ArrayMesh BuildOutcrop(int form)
    {
        using var mesh=new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        const int sides=9;
        float[] perimeter=[.91f,1f,.81f,.96f,.85f,1f,.90f,.81f,.94f];
        float[] radius=[.84f,1f,.91f,.76f];
        float height=form switch {0=>.59f,1=>.49f,_=>.68f};
        float[] levels=[-.040f,.075f,height*.63f,height];
        Color baseTone=new(form==1?"#897f70":"#777d7d");
        var ring=new Vector3[levels.Length,sides];
        for(int level=0;level<levels.Length;level++)
        for(int i=0;i<sides;i++)
        {
            float a=i*Mathf.Tau/sides+.115f*form;
            float r=.435f*perimeter[(i+form*3)%sides]*radius[level];
            float slope=level<=1?0:(-.096f*Mathf.Cos(a+.7f)+.048f*Mathf.Sin(a*2+form));
            float skew=level<=1?0:level*(form==2?.012f:-.010f);
            ring[level,i]=new(r*Mathf.Cos(a)+skew,levels[level]+slope,r*Mathf.Sin(a)*(form==1?.90f:.97f));
        }
        var cap=new Vector3(form==2?.042f:-.045f,height+.032f,.032f);

        Point SurfacePoint(int level,int side,Vector3 normal,Color tone)
        {
            var p=ring[level,side];
            var radial=new Vector3(p.X,.12f+.18f*level,p.Z).Normalized();
            var shade=level switch {0=>new Color("#575e4e"),1=>tone.Darkened(.21f),
                2=>tone,_=>tone.Lightened(.19f)};
            // Keep the broad cliff planes readable, rounding their seams
            // with a small share of the local radial normal.
            return new(p,normal.Lerp(radial,.26f).Normalized(),shade);
        }
        for(int i=0;i<sides;i++)
        {
            int n=(i+1)%sides;
            float value=.5f+.5f*Mathf.Sin(i*2.07f+form);
            Color tone=baseTone.Lerp(new Color("#9c9887"),.23f*value).Darkened(.14f*(1-value));
            for(int level=0;level<levels.Length-1;level++)
            {
                Vector3 a=ring[level,i],b=ring[level,n],c=ring[level+1,i],d=ring[level+1,n];
                var normal=(b-a).Cross(c-a).Normalized();
                if(normal.Dot(new Vector3(a.X,0,a.Z))<0)normal=-normal;
                Triangle(mesh,SurfacePoint(level,i,normal,tone),SurfacePoint(level,n,normal,tone),SurfacePoint(level+1,n,normal,tone),2);
                Triangle(mesh,SurfacePoint(level,i,normal,tone),SurfacePoint(level+1,n,normal,tone),SurfacePoint(level+1,i,normal,tone),2);
            }
            const int lip=3;
            var capNormal=(ring[lip,i]-cap).Cross(ring[lip,n]-cap).Normalized();
            if(capNormal.Y<0)capNormal=-capNormal;
            Triangle(mesh,new Point(cap,Vector3.Up,baseTone.Lightened(.18f)),
                SurfacePoint(lip,i,capNormal,tone),SurfacePoint(lip,n,capNormal,tone),2);
        }
        mesh.Index();
        return mesh.Commit();
    }

    private static void Triangle(SurfaceTool mesh,Point a,Point b,Point c,float kind)
    {
        if((b.Position-a.Position).Cross(c.Position-a.Position).Dot(a.Normal+b.Normal+c.Normal)>0)
            (b,c)=(c,b);
        Vertex(a);Vertex(b);Vertex(c);
        void Vertex(Point point)
        {
            mesh.SetNormal(point.Normal);
            mesh.SetColor(point.Color);
            mesh.SetUV(new Vector2(kind,0));
            mesh.AddVertex(point.Position);
        }
    }
}
