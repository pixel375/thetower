using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using Tower.Core;

namespace Tower.Game;

/// <summary>Deterministic wet-cell mesh baker. Keeps the preview separate
/// from loaded settlements until the cap and material integration is ready.</summary>
internal static class SettlementRiverBendMesh
{
    private const int Sections=4;
    private const float WaterY=-.18f,GroundY=-.03f,BedY=-.42f,BankRadius=.56f,WaterlineDistance=.23657491f;
    private static readonly Color Lip=new("#8b805a"), Silt=new("#605642"), Bed=new("#524f40");

    private static int ClampedColumn(StartingRegion region,int x)=>
        Math.Clamp(x,region.MinimumTile,region.MaximumTileExclusive-1);

    private static float Distance(StartingRegion region,float x,float z)
    {
        float min=BankRadius*BankRadius;
        int fx=Mathf.FloorToInt(x),fz=Mathf.FloorToInt(z);
        for(int i=fx-1;i<=fx+1;i++)
        for(int j=fz-1;j<=fz+1;j++)
        {
            // Let the river continue beyond the two ends of the world;
            // ownership and emitted mesh remain inside the actual bounds.
            if(region.IsRiverTile(new(ClampedColumn(region,i),j)))continue;
            float dx=Mathf.Max(i-x,Mathf.Max(x-(i+1),0));
            float dz=Mathf.Max(j-z,Mathf.Max(z-(j+1),0));
            min=Mathf.Min(min,dx*dx+dz*dz);
        }
        return Mathf.Sqrt(min);
    }

    private static float Height(float distance)
    {
        float t=Mathf.Clamp(distance/BankRadius,0,1);
        return Mathf.Lerp(GroundY,BedY,t*t*(3-2*t));
    }

    private static Vector3 Normal(StartingRegion region,float x,float z)
    {
        const float delta=1f/64f;
        float dx=(Height(Distance(region,x+delta,z))-Height(Distance(region,x-delta,z)))/(2*delta);
        float dz=(Height(Distance(region,x,z+delta))-Height(Distance(region,x,z-delta)))/(2*delta);
        return new Vector3(-dx,1,-dz).Normalized();
    }

    private static float StreamCenter(StartingRegion region,int x)=>
        region.TryGetRiverCrossSection(ClampedColumn(region,x),out int north,out int south)?(north+south)*.5f:0;

    internal static (ArrayMesh Water,ArrayMesh Bank)? Bake(StartingRegion region,SettlementTile plot)
    {
        const int size=StartingRegion.PlotSize;
        if(plot.X < -region.PlotRadius || plot.X > region.PlotRadius ||
            plot.Z < -region.PlotRadius || plot.Z > region.PlotRadius)return null;
        int ox=plot.X*size,oz=plot.Z*size,offset=0;
        using var water=new SurfaceTool();
        using var bank=new SurfaceTool();
        water.Begin(Mesh.PrimitiveType.Triangles);
        bank.Begin(Mesh.PrimitiveType.Triangles);
        for(int x=ox;x<ox+size;x++)
        {
            if(!region.TryGetRiverCrossSection(x,out int north,out int south))continue;
            for(int z=Math.Max(north,oz);z<Math.Min(south,oz+size);z++)
            {
                for(int row=0;row<=Sections;row++)
                for(int column=0;column<=Sections;column++)
                {
                    float vx=x+column/(float)Sections,vz=z+row/(float)Sections;
                    float distance=Distance(region,vx,vz);
                    float station=vx-.5f;
                    int i=Mathf.FloorToInt(station);
                    float across=vz-Mathf.Lerp(StreamCenter(region,i),StreamCenter(region,i+1),station-i);
                    var worldUv=new Vector2(vx,vz);
                    water.SetUV(worldUv);
                    water.SetUV2(new(distance-WaterlineDistance,across));
                    water.SetNormal(Vector3.Up);
                    water.AddVertex(new(vx,WaterY,vz));
                    bank.SetUV(worldUv);
                    bank.SetNormal(Normal(region,vx,vz));
                    bank.SetColor(Lip.Lerp(Silt,Mathf.Clamp(distance/.30f,0,1)).Lerp(Bed,
                        Mathf.Clamp((distance-.24f)/.32f,0,1)));
                    bank.AddVertex(new(vx,Height(distance),vz));
                }
                for(int row=0;row<Sections;row++)
                for(int column=0;column<Sections;column++)
                {
                    int a=offset+row*(Sections+1)+column,b=a+1,d=a+Sections+1,c=d+1;
                    foreach(int vertex in new[]{a,b,c,a,c,d})
                    {water.AddIndex(vertex);bank.AddIndex(vertex);}
                }
                offset+=(Sections+1)*(Sections+1);
            }
        }
        if(offset==0)return null;
        return (water.Commit(),bank.Commit());
    }

    internal static bool Verify()
    {
        var region=new StartingRegion(expandedWorld:true,riverFrontier:true,riverBends:true);
        var baked=new Dictionary<SettlementTile,(ArrayMesh Water,ArrayMesh Bank)>();
        int wetCells=0,insideTurns=0,acrossX=0,acrossZ=0;
        try
        {
            for(int z=-region.PlotRadius;z<=region.PlotRadius;z++)
            for(int x=-region.PlotRadius;x<=region.PlotRadius;x++)
            {
                SettlementTile plot=new(x,z);
                if(Bake(region,plot) is not { } mesh)continue;
                baked.Add(plot,mesh);
                if(!Fit(mesh.Water,true)||!Fit(mesh.Bank,false))return false;
                wetCells+=mesh.Water.SurfaceGetArrayIndexLen(0)/(6*Sections*Sections);
            }
            foreach(var entry in baked)
            foreach(var next in new SettlementTile[]{new(entry.Key.X+1,entry.Key.Z),new(entry.Key.X,entry.Key.Z+1)})
            {
                if(!baked.TryGetValue(next,out var adjacent))continue;
                bool xAxis=next.X!=entry.Key.X;
                int border=StartingRegion.PlotSize*(xAxis?next.X:next.Z);
                bool Shared(Vector3 p)
                {
                    if((xAxis?p.X:p.Z)!=border)return false;
                    // At an integer corner either of the adjacent cell edges may
                    // contribute this shared point. Otherwise check the same cell.
                    float along=xAxis?p.Z:p.X;
                    int span=Mathf.FloorToInt(along);
                    bool Both(int q)=>xAxis
                        ?region.IsRiverTile(new(border-1,q))&&region.IsRiverTile(new(border,q))
                        :region.IsRiverTile(new(q,border-1))&&region.IsRiverTile(new(q,border));
                    return Both(span)||(along==span && Both(span-1));
                }
                var first=Edge(entry.Value.Water,Shared,true);
                if(first.Count==0 || !first.SetEquals(Edge(adjacent.Water,Shared,true)) ||
                    !Edge(entry.Value.Bank,Shared,false).SetEquals(Edge(adjacent.Bank,Shared,false)))return false;
                if(xAxis)acrossX+=first.Count;else acrossZ+=first.Count;
            }
            return wetCells==(region.MaximumTileExclusive-region.MinimumTile)*4 &&
                insideTurns>0 && acrossX>0 && acrossZ>0;
        }
        finally
        {
            foreach(var mesh in baked.Values){mesh.Water.Dispose();mesh.Bank.Dispose();}
        }

        bool Fit(ArrayMesh mesh,bool water)
        {
            var arrays=mesh.SurfaceGetArrays(0);
            var vertices=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var uvs=arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var indices=arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
            if(indices.Length==0||indices.Length%(6*Sections*Sections)!=0)return false;
            for(int j=0;j<indices.Length;j+=3)
            {
                var center=(vertices[indices[j]]+vertices[indices[j+1]]+vertices[indices[j+2]])/3;
                int x=Mathf.FloorToInt(center.X),z=Mathf.FloorToInt(center.Z);
                if(!region.IsRiverTile(new(x,z)))return false;
                for(int i=j;i<j+3;i++)
                {
                    int index=indices[i];
                    var v=vertices[index];
                    if(v.X<x || v.X>x+1 || v.Z<z || v.Z>z+1 ||
                        uvs[index]!=new Vector2(v.X,v.Z) || (water && v.Y!=WaterY))return false;
                    if(water || v.X!=x || v.Z<=z || v.Z>=z+1 || !region.ContainsTile(new(x-1,z)) ||
                        region.IsRiverTile(new(x-1,z)))continue;
                    if(!Mathf.IsEqualApprox(v.Y,GroundY))return false;
                    insideTurns++;
                }
            }
            return true;
        }
    }

    private static HashSet<(Vector3 Point,Vector3 Normal,Vector2 Phase,Color Tint)> Edge(
        Mesh mesh,Func<Vector3,bool> include,bool water)
    {
        var arrays=mesh.SurfaceGetArrays(0);
        var vertices=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var normals=arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var phase=water?arrays[(int)Mesh.ArrayType.TexUV2].AsVector2Array():null;
        var colors=water?null:arrays[(int)Mesh.ArrayType.Color].AsColorArray();
        return vertices.Select((v,i)=>(v,normals[i],phase?[i]??default,colors?[i]??default))
            .Where(sample=>include(sample.v)).ToHashSet();
    }
}
