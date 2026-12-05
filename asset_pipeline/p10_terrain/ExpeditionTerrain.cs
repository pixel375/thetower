using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Tower.Game;

/// <summary>Isolated P10 visual-only ground/route. No physics nodes,
/// collision changes, shaders, renderer settings or lighting changes.</summary>
internal static class ExpeditionTerrain
{
    internal readonly record struct RouteAudit(float Area,int TopTriangles,int SideTriangles,bool Valid);
    private readonly record struct Edge(Vector2 A,Vector2 B,Vector3 Normal);
    // Gameplay waypoints are integer millimetres. Canonicalize both ends
    // independently: Rect2.End may differ from an adjacent start by a few
    // float ULPs, creating sliver cells or coincident boundary vertices.
    private readonly record struct BoundsMm(int X0,int X1,int Z0,int Z1);
    private static int Mm(float v)
    {
        int n=Mathf.RoundToInt(v*1000f);
        if(Math.Abs(v-n/1000.0)>.00002)throw new ArgumentException("Non-mm route boundary");
        return n;
    }
    private static BoundsMm Canonical(Rect2 r)
    {
        var b=new BoundsMm(Mm(r.Position.X),Mm(r.End.X),Mm(r.Position.Y),Mm(r.End.Y));
        if(b.X0>=b.X1||b.Z0>=b.Z1)throw new ArgumentException("Empty route rectangle");
        return b;
    }
    private const float GroundY=-.03f, RouteY=.06f;
    private static readonly Color Grass=new("#78965a"), Moss=new("#69844f"), Dry=new("#899d62");
    private static readonly Color PathCenter=new("#baa47e"), PathEdge=new("#a18d68"), PathSide=new("#8c7959");
    private static float Variation(float x,float z)
        => .52f*Mathf.Sin(x*.63f+z*.29f)+.30f*Mathf.Sin(z*.91f-x*.34f)+.18f*Mathf.Cos(x*1.77f+z*1.29f);
    private static Color GrassColor(float x,float z)
    {
        float v=Variation(x,z);
        return Grass.Lerp(v<0?Moss:Dry,Mathf.Abs(v)*.65f);
    }
    internal static Color SettlementTint(Color original,float x,float z)
    {
        float v=Variation(x,z)*.045f;
        return new Color(Math.Clamp(original.R+v,0,1),Math.Clamp(original.G+v,0,1),Math.Clamp(original.B+v*.65f,0,1),original.A);
    }
    private static float[] Axis(float[] breaks,float step)
    {
        var result=new List<float>();
        for(int i=1;i<breaks.Length;i++)
        {
            float a=breaks[i-1],b=breaks[i];
            int n=Math.Max(1,(int)Math.Ceiling((b-a)/step));
            for(int k=0;k<n;k++)result.Add(a+(b-a)*k/n);
        }
        result.Add(breaks[^1]);
        return result.ToArray();
    }
    private static void V(SurfaceTool t,Vector3 p,Vector3 n,Color c)
    {t.SetNormal(n);t.SetColor(c);t.AddVertex(p);}
    private static void Top(SurfaceTool t,float x0,float x1,float z0,float z1,float y,Func<float,float,Color> color)
    {
        void Add(float x,float z)=>V(t,new(x,y,z),Vector3.Up,color(x,z));
        Add(x0,z0);Add(x1,z0);Add(x1,z1);Add(x0,z0);Add(x1,z1);Add(x0,z1);
    }
    private static void Side(SurfaceTool t,Edge edge,float top,float bottom,Color color)
    {
        var a=new Vector3(edge.A.X,top,edge.A.Y);
        var b=new Vector3(edge.B.X,top,edge.B.Y);
        var c=new Vector3(edge.B.X,bottom,edge.B.Y);
        var d=new Vector3(edge.A.X,bottom,edge.A.Y);
        // Godot front faces use clockwise winding.
        if((b-a).Cross(c-a).Dot(edge.Normal)>0){(a,b)=(b,a);(c,d)=(d,c);}
        V(t,a,edge.Normal,color);V(t,b,edge.Normal,color);V(t,c,edge.Normal,color);
        V(t,a,edge.Normal,color);V(t,c,edge.Normal,color);V(t,d,edge.Normal,color);
    }
    private static MeshInstance3D Finish(SurfaceTool tool,string name)
    {
        tool.Index();
        return new MeshInstance3D {Name=name,Mesh=tool.Commit(),
            MaterialOverride=new StandardMaterial3D{VertexColorUseAsAlbedo=true,Roughness=.96f},
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
    }
    internal static MeshInstance3D Ground()
    {
        // Same 27x19 surface at y=-.03 as the previous box, not an overlay.
        const float x0=-1.5f,x1=25.5f,z0=-1.5f,z1=17.5f;
        var xs=Axis(new[]{x0,x1},.75f);var zs=Axis(new[]{z0,z1},.75f);
        using var tool=new SurfaceTool();tool.Begin(Mesh.PrimitiveType.Triangles);
        for(int i=1;i<xs.Length;i++)for(int j=1;j<zs.Length;j++)
            Top(tool,xs[i-1],xs[i],zs[j-1],zs[j],GroundY,GrassColor);
        var sides=new[]{
            new Edge(new(x0,z0),new(x1,z0),Vector3.Forward),
            new Edge(new(x1,z0),new(x1,z1),Vector3.Right),
            new Edge(new(x1,z1),new(x0,z1),Vector3.Back),
            new Edge(new(x0,z1),new(x0,z0),Vector3.Left)};
        foreach(var e in sides)Side(tool,e,GroundY,-.33f,new Color("#596b43"));
        return Finish(tool,"P10Ground");
    }
    private static bool Inside(BoundsMm[] rects,double x,double z)
        =>rects.Any(r=>x>=r.X0/1000.0&&x<r.X1/1000.0&&z>=r.Z0/1000.0&&z<r.Z1/1000.0);
    private static bool InsideCoarse(BoundsMm[] rects,int x0,int x1,int z0,int z1)
        =>rects.Any(r=>x0>=r.X0&&x1<=r.X1&&z0>=r.Z0&&z1<=r.Z1);
    private static float Distance(Vector2 p,Edge edge)
    {
        var d=edge.B-edge.A;
        float t=Math.Clamp((p-edge.A).Dot(d)/d.LengthSquared(),0,1);
        return p.DistanceTo(edge.A+d*t);
    }
    internal static MeshInstance3D Route(IEnumerable<Rect2> source,out RouteAudit audit)
    {
        var rects=source.Select(Canonical).ToArray();
        if(rects.Length==0)throw new ArgumentException("Empty route");
        // Preserve the exact rectangle union, independently compute its area
        // and exposed edges on a coarse arrangement before tessellating.
        var ix=rects.SelectMany(r=>new[]{r.X0,r.X1}).Distinct().OrderBy(x=>x).ToArray();
        var iz=rects.SelectMany(r=>new[]{r.Z0,r.Z1}).Distinct().OrderBy(z=>z).ToArray();
        var bx=ix.Select(x=>x/1000f).ToArray();
        var bz=iz.Select(z=>z/1000f).ToArray();
        int nx=bx.Length-1,nz=bz.Length-1;
        var filled=new bool[nx,nz];
        var edges=new List<Edge>();
        long expectedMm2=0;
        for(int i=0;i<nx;i++)for(int j=0;j<nz;j++)
        {
            filled[i,j]=InsideCoarse(rects,ix[i],ix[i+1],iz[j],iz[j+1]);
            if(filled[i,j])expectedMm2+=(long)(ix[i+1]-ix[i])*(iz[j+1]-iz[j]);
        }
        double expected=expectedMm2/1000000.0;
        for(int i=0;i<nx;i++)for(int j=0;j<nz;j++)if(filled[i,j])
        {
            float x=bx[i],X=bx[i+1],z=bz[j],Z=bz[j+1];
            if(i==0||!filled[i-1,j])edges.Add(new(new(x,z),new(x,Z),Vector3.Left));
            if(i==nx-1||!filled[i+1,j])edges.Add(new(new(X,z),new(X,Z),Vector3.Right));
            if(j==0||!filled[i,j-1])edges.Add(new(new(x,z),new(X,z),Vector3.Forward));
            if(j==nz-1||!filled[i,j+1])edges.Add(new(new(x,Z),new(X,Z),Vector3.Back));
        }
        Color Paint(float x,float z)
        {
            var p=new Vector2(x,z);
            float d=float.PositiveInfinity;
            foreach(var e in edges)d=Math.Min(d,Distance(p,e));
            float blend=Math.Clamp(d/.29f,0,1);
            blend=blend*blend*(3-2*blend);
            var c=PathEdge.Lerp(PathCenter,blend);
            float v=Variation(x,z)*.025f;
            return new Color(Math.Clamp(c.R+v,0,1),Math.Clamp(c.G+v,0,1),Math.Clamp(c.B+v*.7f,0,1));
        }
        var xs=Axis(bx,.30f);var zs=Axis(bz,.30f);
        using var tool=new SurfaceTool();tool.Begin(Mesh.PrimitiveType.Triangles);
        int top=0,side=0;double area=0;
        for(int i=1;i<xs.Length;i++)for(int j=1;j<zs.Length;j++)
        {
            float x=xs[i-1],X=xs[i],z=zs[j-1],Z=zs[j];
            if(!Inside(rects,((double)x+X)*.5,((double)z+Z)*.5))continue;
            Top(tool,x,X,z,Z,RouteY,Paint);
            top+=2;area+=((double)X-x)*((double)Z-z);
        }
        foreach(var edge in edges){Side(tool,edge,RouteY,GroundY,PathSide);side+=2;}
        var model=Finish(tool,"P10ContinuousRoute");
        // Check the actual committed index count, not only emitted counters.
        var arrays=model.Mesh.SurfaceGetArrays(0);
        var indices=arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
        var vertices=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var colors=arrays[(int)Mesh.ArrayType.Color].AsColorArray();
        bool valid=expected>0 && Math.Abs(area-expected)<.01f && top>0 && side>0 &&
            top+side<=16000 && indices.Length==(top+side)*3 && colors.Length==vertices.Length &&
            vertices.All(v=>v.IsFinite()&&v.Y>=GroundY-.0001f&&v.Y<=RouteY+.0001f);
        // Independently integrate top triangles from committed mesh, verify
        // no off-route centroid, and verify original top elevation.
        double importedArea=0;int importedTop=0,offRoute=0,degenerate=0;
        for(int i=0;i<indices.Length;i+=3)
        {
            var a=vertices[indices[i]];var b=vertices[indices[i+1]];var c=vertices[indices[i+2]];
            if(Math.Abs(a.Y-RouteY)>.0001f||Math.Abs(b.Y-RouteY)>.0001f||Math.Abs(c.Y-RouteY)>.0001f)continue;
            double cx=((double)a.X+b.X+c.X)/3,cz=((double)a.Z+b.Z+c.Z)/3;
            if(!Inside(rects,cx,cz))offRoute++;
            double triangleArea=Math.Abs(((double)b.X-a.X)*((double)c.Z-a.Z)-((double)b.Z-a.Z)*((double)c.X-a.X))*.5;
            if(triangleArea<=0)degenerate++;
            importedArea+=triangleArea;importedTop++;
        }
        valid &= importedTop==top && Math.Abs(importedArea-expected)<.01 && offRoute==0 && degenerate==0;
        if(!valid)GD.PushError($"P10_TERRAIN_AUDIT_DETAIL expected={expected:F8} emitted={area:F8} imported={importedArea:F8} top={top}/{importedTop} side={side} indices={indices.Length} vertices={vertices.Length} colors={colors.Length} off_route={offRoute} degenerate={degenerate} axes={bx.Length}x{bz.Length}");
        audit=new RouteAudit((float)area,top,side,valid);
        return model;
    }
    internal static bool VerifySynthetic()
    {
        // Straight, L bend, and repeated overlap; areas calculated separately.
        var cases=new[]{
            (new[]{new Rect2(0,0,4,1)},4f),
            (new[]{new Rect2(0,0,4,1),new Rect2(3,0,1,4)},7f),
            (new[]{new Rect2(0,0,4,1),new Rect2(0,0,4,1),new Rect2(2,0,4,1)},6f),
            // Actual starter route dimensions; shared edges are derived
            // from independently rounded float rectangle ends.
            (new[]{new Rect2(-.675f,2.325f,9.35f,1.35f),new Rect2(7.325f,2.325f,1.35f,10.35f),
                   new Rect2(7.325f,11.325f,11.35f,1.35f),new Rect2(17.325f,6.325f,1.35f,6.35f),
                   new Rect2(17.325f,6.325f,7.35f,1.35f)},53.1225f)};
        foreach(var (rects,expected) in cases)
        {
            var node=Route(rects,out var audit);
            node.Free();
            if(!audit.Valid||Math.Abs(audit.Area-expected)>.01f)return false;
        }
        var ground=Ground();
        var bounds=ground.Mesh.GetAabb();
        bool ok=bounds.Position.IsEqualApprox(new Vector3(-1.5f,-.33f,-1.5f)) &&
            bounds.End.IsEqualApprox(new Vector3(25.5f,GroundY,17.5f));
        ground.Free();
        return ok;
    }
}
