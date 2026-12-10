using Godot;
using System.Collections.Generic;
using System.Linq;
using Tower.Core;

namespace Tower.Game;

public partial class SettlementView
{
    private static (Vector3 Point,Vector2 Phase,Color Tint,Vector2 MaterialWeights)[] BiomeSamples(Mesh mesh)
    {
        var arrays=mesh.SurfaceGetArrays(0);
        var vertices=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var uv=arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        var colors=arrays[(int)Mesh.ArrayType.Color].AsColorArray();
        var weights=arrays[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        if(vertices.Length!=uv.Length || vertices.Length!=colors.Length || vertices.Length!=weights.Length)return [];
        return vertices.Select((point,i)=>(point,uv[i],colors[i],weights[i])).ToArray();
    }

    internal bool VerifyBiomeFit()
    {
        static HashSet<(Vector3,Vector2,Color,Vector2)> Edge(Mesh mesh,int boundary,bool xAxis)
            =>BiomeSamples(mesh).Where(s=>(xAxis?s.Point.X:s.Point.Z)==boundary)
                .Select(s=>(s.Point,s.Phase,s.Tint,s.MaterialWeights)).ToHashSet();
        bool ShadedEdgeMatches(SettlementTile first,SettlementTile second)
        {
            var a=biomeSurfaces[first];
            var b=biomeSurfaces[second];
            if(a.Owned!=b.Owned || a.Node.Mesh is not Mesh m1 || b.Node.Mesh is not Mesh m2)return false;
            bool xAxis=first.X!=second.X;
            int edge=(xAxis?System.Math.Max(first.X,second.X):System.Math.Max(first.Z,second.Z))*StartingRegion.PlotSize;
            var e1=Edge(m1,edge,xAxis);
            var e2=Edge(m2,edge,xAxis);
            return e1.Count>2 && e1.SetEquals(e2) && e1.All(s=>s.Item2==new Vector2(s.Item1.X,s.Item1.Z));
        }
        if(ResourceLoader.Exists(GrasslandAlbedoPath,"Texture2D") && !HasAuthoredGrassland)return false;
        // Unowned neighbors of differing biome types must still meet with equal
        // vertex color; colors across an ownership boundary intentionally differ.
        if(!ShadedEdgeMatches(new(-1,1),new(0,1))||!ShadedEdgeMatches(new(0,1),new(0,2)))return false;
        if(biomeSurfaces[new(0,-1)].Node.Mesh is not Mesh wetSouth ||
            biomeSurfaces[new(0,-2)].Node.Mesh is not Mesh wetNorth)return false;
        var south=BiomeSamples(wetSouth);
        var north=BiomeSamples(wetNorth);
        return south.Length>0 && north.Length>0 &&
            south.All(p=>p.Point.Z>=StartingRegion.FrontierRiverEndZ) &&
            north.All(p=>p.Point.Z<=StartingRegion.FrontierRiverStartZ) &&
            Edge(wetSouth,StartingRegion.FrontierRiverEndZ,false).Count==9 &&
            Edge(wetNorth,StartingRegion.FrontierRiverStartZ,false).Count==9;
    }
}
