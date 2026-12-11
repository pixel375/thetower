using Godot;
using System.Collections.Generic;
using System.Linq;
using Tower.Core;

namespace Tower.Game;

public partial class SettlementView
{
    private static (Vector3 Point,Vector2 Phase,Color Tint,Vector2 Cover,Vector2 Climate)[] BiomeSamples(Mesh mesh)
    {
        var arrays=mesh.SurfaceGetArrays(0);
        var vertices=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var uv=arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        var colors=arrays[(int)Mesh.ArrayType.Color].AsColorArray();
        var weights=arrays[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        var climate=arrays[(int)Mesh.ArrayType.Custom0].AsFloat32Array();
        if(climate.Length!=2*vertices.Length)
        { GD.PushError("Terrain mesh is missing separate frost and arid surface weights.");return []; }
        if(vertices.Length!=weights.Length)
        { GD.PushError("Terrain mesh is missing separate woodland and rock surface weights.");return []; }
        if(vertices.Length!=uv.Length || vertices.Length!=colors.Length)return [];
        return vertices.Select((point,i)=>(point,uv[i],colors[i],weights[i],new Vector2(climate[2*i],climate[2*i+1]))).ToArray();
    }

    internal bool VerifyBiomeFit()
    {
        static HashSet<(Vector3,Vector2,Color,Vector2,Vector2)> Edge(Mesh mesh,int boundary,bool xAxis)
            =>BiomeSamples(mesh).Where(s=>(xAxis?s.Point.X:s.Point.Z)==boundary)
                .Select(s=>(s.Point,s.Phase,s.Tint,s.Cover,s.Climate)).ToHashSet();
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
        // Unowned neighbors of differing biome types must still meet with equal
        // vertex color; colors across an ownership boundary intentionally differ.
        if(!ShadedEdgeMatches(new(-1,1),new(0,1))||!ShadedEdgeMatches(new(0,1),new(0,2)))return false;
        bool wood=false,rock=false,blend=false,frost=false,arid=false,climateBlend=false;
        foreach(var (plot,(node,_)) in biomeSurfaces)
        {
            var samples=BiomeSamples(node.Mesh);
            if(samples.Length==0)return false;
            foreach(var sample in samples)
            {
                var expected=Session.Territories.BiomeAtVertex((int)sample.Point.X,(int)sample.Point.Z);
                if(sample.Cover.DistanceTo(new Vector2(expected.Woodland,expected.RockyUplands)/10000f)>.00001f ||
                    sample.Climate.DistanceTo(new Vector2(expected.Frozen,expected.Arid)/10000f)>.00001f ||
                    sample.Cover.X<0 || sample.Cover.Y<0 || sample.Climate.X<0 || sample.Climate.Y<0 ||
                    sample.Cover.X+sample.Cover.Y+sample.Climate.X+sample.Climate.Y>1.00001f)return false;
                wood|=sample.Cover.X>.99f;
                rock|=sample.Cover.Y>.99f;
                frost|=sample.Climate.X>.99f;
                arid|=sample.Climate.Y>.99f;
                climateBlend|=sample.Climate.X is >.01f and <.99f || sample.Climate.Y is >.01f and <.99f;
                blend|=sample.Cover.X is >.01f and <.99f || sample.Cover.Y is >.01f and <.99f;
            }
        }
        if(!wood || !rock || !blend || !frost || !arid || !climateBlend)return false;
        GD.Print("TOWER_BIOME_CLIMATE_GRID_OK frost=true arid=true shared_weights=true");
        GD.Print("TOWER_BIOME_COVER_GRID_OK woodland=true stone=true shared_weights=true");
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
