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
        int fx=Mathf.FloorToInt(x);
        for(int i=fx-1;i<=fx+1;i++)
        {
            // A column has one continuous wet interval. The nearest dry
            // point is either on a bank or already at z outside that
            // interval; it needn't be recomputed for each neighboring row.
            // Extend the edge column visually past the map just as before.
            float dz=region.TryGetRiverCrossSection(ClampedColumn(region,i),out int north,out int south)
                ?Mathf.Max(0,Mathf.Min(z-north,south-z)):0;
            float dx=Mathf.Max(i-x,Mathf.Max(x-(i+1),0));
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

    // Sample the continuous center at the same quarter-cell positions as
    // the mesh. Measure travel distance through turns rather than making
    // the shader move the same number of X tiles in a straight or a bend.
    private static Vector2[] ComputeFlow(StartingRegion region)
    {
        var samples=new Vector2[(region.MaximumTileExclusive-region.MinimumTile)*Sections+1];
        for(int index=0;index<samples.Length;index++)
        {
            float station=region.MinimumTile+index/(float)Sections-.5f;
            int column=Mathf.FloorToInt(station);
            float t=station-column;
            float center=Mathf.Lerp(StreamCenter(region,column),StreamCenter(region,column+1),t*t*(3-2*t));
            float along=region.MinimumTile;
            if(index>0)
            {
                var previous=samples[index-1];
                float offset=center-previous.Y;
                along=previous.X+Mathf.Sqrt(1f/(Sections*Sections)+offset*offset);
            }
            samples[index]=new(along,center);
        }
        return samples;
    }

    internal static (ArrayMesh Water,ArrayMesh Bank)? Bake(StartingRegion region,SettlementTile plot)
    {
        const int size=StartingRegion.PlotSize;
        if(plot.X < -region.PlotRadius || plot.X > region.PlotRadius ||
            plot.Z < -region.PlotRadius || plot.Z > region.PlotRadius)return null;
        int ox=plot.X*size,oz=plot.Z*size,offset=0;
        using var water=new SurfaceTool();
        using var bank=new SurfaceTool();
        water.Begin(Mesh.PrimitiveType.Triangles);
        water.SetCustomFormat(0,SurfaceTool.CustomFormat.RFloat);
        Vector2[]? flow=null;
        bank.Begin(Mesh.PrimitiveType.Triangles);
        for(int x=ox;x<ox+size;x++)
        {
            if(!region.TryGetRiverCrossSection(x,out int north,out int south))continue;
            for(int z=Math.Max(north,oz);z<Math.Min(south,oz+size);z++)
            {
                flow??=ComputeFlow(region);
                for(int row=0;row<=Sections;row++)
                for(int column=0;column<=Sections;column++)
                {
                    float vx=x+column/(float)Sections,vz=z+row/(float)Sections;
                    float distance=Distance(region,vx,vz);
                    var sample=flow[(x-region.MinimumTile)*Sections+column];
                    float across=vz-sample.Y;
                    var worldUv=new Vector2(vx,vz);
                    water.SetUV(worldUv);
                    water.SetUV2(new(distance-WaterlineDistance,across));
                    water.SetCustom(0,new Color(sample.X,0,0,0));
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
                    AddQuad(water,a,b,c,d);
                    AddQuad(bank,a,b,c,d);
                }
                offset+=(Sections+1)*(Sections+1);
            }
        }
        if(offset==0)return null;
        return (water.Commit(),bank.Commit());
    }

    private static void AddQuad(SurfaceTool mesh,int a,int b,int c,int d)
    {
        mesh.AddIndex(a);mesh.AddIndex(b);mesh.AddIndex(c);
        mesh.AddIndex(a);mesh.AddIndex(c);mesh.AddIndex(d);
    }

    internal static bool Verify()
    {
        var region=new StartingRegion(expandedWorld:true,riverFrontier:true,riverBends:true);
        var baked=new Dictionary<SettlementTile,(ArrayMesh Water,ArrayMesh Bank)>();
        int wetCells=0,insideTurns=0,acrossX=0,acrossZ=0;
        var flowSamples=new Dictionary<float,(float Along,float Center)>();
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
            if(!VerifyFlow())return false;
            return wetCells==(region.MaximumTileExclusive-region.MinimumTile)*4 &&
                insideTurns>0 && acrossX>0 && acrossZ>0;
        }
        finally
        {
            foreach(var mesh in baked.Values){mesh.Water.Dispose();mesh.Bank.Dispose();}
        }

        bool VerifyFlow()
        {
            bool straight=false,bend=false, eased=false;
            for(int station=region.MinimumTile*Sections;station<region.MaximumTileExclusive*Sections;station++)
            {
                var a=flowSamples[station/(float)Sections];
                var b=flowSamples[(station+1)/(float)Sections];
                float offset=Mathf.Abs(b.Center-a.Center), delta=b.Along-a.Along;
                if(!Mathf.IsEqualApprox(delta,Mathf.Sqrt(1f/(Sections*Sections)+offset*offset)))return false;
                straight|=offset==0 && Mathf.IsEqualApprox(delta,1f/Sections);
                bend|=offset>.25f && delta>.35f;
                eased|=offset is >0 and <.2f;
            }
            if(!straight||!bend||!eased)return false;
            GD.Print("TOWER_RIVER_FLOW_GRID_OK continuous=true eased_turns=true fast_core_slow_shore=true");
            return true;
        }

        bool Fit(ArrayMesh mesh,bool water)
        {
            var arrays=mesh.SurfaceGetArrays(0);
            var vertices=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var uvs=arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var indices=arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
            if(water)
            {
                var flow=arrays[(int)Mesh.ArrayType.Custom0].AsFloat32Array();
                var uv2=arrays[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
                if(flow.Length!=vertices.Length)
                { GD.PushError("Bent water is missing the downstream travel coordinate.");return false; }
                for(int i=0;i<vertices.Length;i++)
                {
                    var v=vertices[i];
                    var sample=(flow[i],v.Z-uv2[i].Y);
                    if(!float.IsFinite(sample.Item1)||!float.IsFinite(sample.Item2))return false;
                    if(flowSamples.TryGetValue(v.X,out var prior) && prior!=sample)return false;
                    flowSamples[v.X]=sample;
                }
            }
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
