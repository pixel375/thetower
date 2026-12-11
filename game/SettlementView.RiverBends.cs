using Godot;
using Tower.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Tower.Game;

public partial class SettlementView
{
    private bool BentRiverLayout=>region.LayoutVersion==StartingRegion.RiverBendLayoutVersion;
    private const float BentSubgradeTop=-.43f;
    private const float GridHalfWidth=.011f;

    private MeshInstance3D DrawBentPlot(SettlementTile plot,int ox,int oz)
    {
        const int size=StartingRegion.PlotSize;
        var soil=new Color("#465b48");
        // Lower than the carved bed everywhere; the shared ground elevation
        // is emitted only for actual dry cells, never over a turn in the water.
        Box(new(ox+size*.5f,BentSubgradeTop-.18f,oz+size*.5f),new(size,.36f,size),soil);
        using var capTool=new SurfaceTool();
        capTool.Begin(Mesh.PrimitiveType.Triangles);
        foreach(var tile in DryPlotTiles(plot))
            AddGroundQuad(capTool,tile.X,tile.Z,tile.X+1,tile.Z+1,GroundTop);
        var cap=new MeshInstance3D{Mesh=capTool.Commit(),MaterialOverride=Material(soil)};
        AddChild(cap);

        if(SettlementRiverBendMesh.Bake(region,plot) is not { } channel)return cap;
        if(riverMaterial==null)
        {
            riverMaterial=new ShaderMaterial{Shader=GD.Load<Shader>("res://art/settlement-current.gdshader")};
            riverMaterial.SetShaderParameter("bent_layout",true);
            riverMaterial.SetShaderParameter("north_bank",(float)StartingRegion.FrontierRiverStartZ);
            riverMaterial.SetShaderParameter("south_bank",(float)StartingRegion.FrontierRiverEndZ);
        }
        riverBankMaterial??=new ShaderMaterial{Shader=GD.Load<Shader>("res://art/settlement-bank.gdshader")};
        var water=new MeshInstance3D{Mesh=channel.Water,MaterialOverride=riverMaterial,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        var bank=new MeshInstance3D{Mesh=channel.Bank,MaterialOverride=riverBankMaterial};
        waterChunks.Add(plot,water);bankChunks.Add(plot,bank);
        AddChild(bank);AddChild(water);
        return cap;
    }

    private IEnumerable<SettlementTile> DryPlotTiles(SettlementTile plot)
    {
        const int size=StartingRegion.PlotSize;
        for(int z=plot.Z*size;z<(plot.Z+1)*size;z++)
        for(int x=plot.X*size;x<(plot.X+1)*size;x++)
            if(!region.IsRiverTile(new(x,z)))yield return new(x,z);
    }

    private static void AddGroundQuad(SurfaceTool tool,float x,float z,float east,float south,float y)
    {
        void Add(float vx,float vz)
        {
            tool.SetNormal(Vector3.Up);
            tool.AddVertex(new(vx,y,vz));
        }
        Add(x,z);Add(east,z);Add(east,south);
        Add(x,z);Add(east,south);Add(x,south);
    }

    private ArrayMesh OwnedGridMesh(SettlementTile plot)
    {
        const int size=StartingRegion.PlotSize;
        int west=plot.X*size,north=plot.Z*size,east=west+size,south=north+size;
        using var tool=new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        foreach(var tile in DryPlotTiles(plot))
        {
            int x=tile.X,z=tile.Z;
            // Internal lines have one owner. At a plot boundary each dry
            // neighbor owns only its half, so buying either side closes that
            // edge without overlapping meshes or rebuilding the first plot.
            if(!region.IsRiverTile(new(x-1,z)))
                AddGroundQuad(tool,x==west?x:x-GridHalfWidth,z,x+GridHalfWidth,z+1,.002f);
            if(!region.IsRiverTile(new(x,z-1)))
                AddGroundQuad(tool,x,z==north?z:z-GridHalfWidth,x+1,z+GridHalfWidth,.003f);
            if(x+1==east && !region.IsRiverTile(new(x+1,z)))
                AddGroundQuad(tool,east-GridHalfWidth,z,east,z+1,.002f);
            if(z+1==south && !region.IsRiverTile(new(x,z+1)))
                AddGroundQuad(tool,x,south-GridHalfWidth,x+1,south,.003f);
        }
        return tool.Commit();
    }

    private void DrawOwnedGrid(SettlementTile plot)
    {
        var grid=new MeshInstance3D{Mesh=OwnedGridMesh(plot),MaterialOverride=Material(new Color("#4e6548")),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        ownedGridNodes.Add(plot,grid);
        AddChild(grid);
    }

    internal bool VerifyOwnedGridSeams()
    {
        const int size=StartingRegion.PlotSize;
        const float tolerance=.00011f;
        int lines=0;
        foreach(var plot in plotGround.Keys)
        {
            int ox=plot.X*size,oz=plot.Z*size;
            bool installed=ownedGridNodes.TryGetValue(plot,out var actual);
            if(installed!=Session.Territories.Owns(plot) ||
                (installed && actual!.CastShadow!=GeometryInstance3D.ShadowCastingSetting.Off))return false;
            using var generated=installed?null:OwnedGridMesh(plot);
            var points=(generated??actual!.Mesh).GetFaces();
            if(points.Length%6!=0 || points.Length==0)return false;
            if(points.Any(v=>v.X<ox-tolerance || v.X>ox+size+tolerance ||
                v.Z<oz-tolerance || v.Z>oz+size+tolerance))
            { GD.PushError($"Grid crosses out of plot {plot}.");return false; }
            // All 1:1 dry boundaries must include their inward half-strip,
            // independent of which side was purchased first.
            var strips=new HashSet<(bool Vertical,int Fixed,int Span)>();
            for(int i=0;i<points.Length;i+=6)
            {
                float minX=points[i].X,maxX=minX,minZ=points[i].Z,maxZ=minZ;
                for(int j=1;j<6;j++)
                {
                    var p=points[i+j];
                    minX=Mathf.Min(minX,p.X);maxX=Mathf.Max(maxX,p.X);
                    minZ=Mathf.Min(minZ,p.Z);maxZ=Mathf.Max(maxZ,p.Z);
                }
                bool vertical=maxZ-minZ>.9f;
                if(vertical?(maxX-minX>.023f || maxX-minX<.01f):(maxZ-minZ>.023f || maxZ-minZ<.01f))return false;
                int coord=Mathf.RoundToInt(vertical?(minX+maxX)*.5f:(minZ+maxZ)*.5f);
                int span=Mathf.RoundToInt(vertical?minZ:minX);
                bool border=vertical?(coord==ox || coord==ox+size):(coord==oz || coord==oz+size);
                float width=vertical?maxX-minX:maxZ-minZ;
                if(Mathf.Abs(width-(border?GridHalfWidth:GridHalfWidth*2))>tolerance)return false;
                if(!strips.Add((vertical,coord,span)))return false;
                // Check open interiors of both sides; touching an edge is not a crossing.
                for(int z=Mathf.FloorToInt(minZ+tolerance);z<Mathf.CeilToInt(maxZ-tolerance);z++)
                for(int x=Mathf.FloorToInt(minX+tolerance);x<Mathf.CeilToInt(maxX-tolerance);x++)
                    if(region.IsRiverTile(new(x,z)))return false;
            }
            for(int i=0;i<size;i++)
            {
                var n=new SettlementTile(ox+i,oz);var s=new SettlementTile(ox+i,oz+size-1);
                var w=new SettlementTile(ox,oz+i);var e=new SettlementTile(ox+size-1,oz+i);
                bool At(SettlementTile a,SettlementTile b,bool v,int edge,int span)
                    =>strips.Contains((v,edge,span))==(!region.IsRiverTile(a)&&!region.IsRiverTile(b));
                if(!At(n,new(n.X,n.Z-1),false,oz,n.X) || !At(s,new(s.X,s.Z+1),false,oz+size,s.X) ||
                    !At(w,new(w.X-1,w.Z),true,ox,w.Z) || !At(e,new(e.X+1,e.Z),true,ox+size,e.Z))
                {GD.PushError($"Grid missing or extends dry plot edge at {plot}, offset {i}.");return false;}
            }
            lines+=strips.Count;
        }
        GD.Print($"TOWER_OWNED_GRID_SEAMS_OK bends={BentRiverLayout} strips={lines}");
        return true;
    }

    internal bool VerifyBentRenderFit()
    {
        if(!IsReady || !BentRiverLayout || riverMaterial?.Shader?.ResourcePath!="res://art/settlement-current.gdshader" ||
            !riverMaterial.GetShaderParameter("bent_layout").AsBool() || waterChunks.Count==0 ||
            waterChunks.Count!=bankChunks.Count || plotGround.Count!=region.MaximumPlotCount)return false;
        int shiftX=0,turnX=0,wetPlots=0;
        bool shifted=false,hasTurn=false;
        foreach(var (plot,ground) in plotGround)
        {
            var dry=DryPlotTiles(plot).ToHashSet();
            if(!biomeSurfaces.TryGetValue(plot,out var cover) ||
                !LayerFits(ground.Mesh,dry,GroundTop) || !LayerFits(cover.Node.Mesh,dry,-.029f))return false;
            bool wet=dry.Count<StartingRegion.PlotSize*StartingRegion.PlotSize;
            if(wet!=waterChunks.ContainsKey(plot) || wet!=bankChunks.ContainsKey(plot))return false;
            if(!wet)continue;
            using var grid=OwnedGridMesh(plot);
            var strips=grid.GetFaces();
            if(strips.Length==0)return false;
            for(int i=0;i<strips.Length;i+=3)
            {
                var a=strips[i];var b=strips[i+1];var c=strips[i+2];
                int east=Mathf.CeilToInt(Mathf.Max(a.X,Mathf.Max(b.X,c.X)));
                int south=Mathf.CeilToInt(Mathf.Max(a.Z,Mathf.Max(b.Z,c.Z)));
                for(int z=Mathf.FloorToInt(Mathf.Min(a.Z,Mathf.Min(b.Z,c.Z)));z<south;z++)
                for(int x=Mathf.FloorToInt(Mathf.Min(a.X,Mathf.Min(b.X,c.X)));x<east;x++)
                    if(region.IsRiverTile(new(x,z)))return false;
            }
            var water=waterChunks[plot];
            if(water.MaterialOverride!=riverMaterial || water.Mesh is not Mesh mesh ||
                mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.TexUV2].AsVector2Array().Length==0)return false;
            wetPlots++;
        }
        for(int x=region.MinimumTile+1;x<region.MaximumTileExclusive;x++)
        {
            region.TryGetRiverCrossSection(x,out int start,out _);
            if(start==StartingRegion.FrontierRiverStartZ)continue;
            if(!shifted && region.IsStraightRiverStation(x)){shiftX=x;shifted=true;}
            if(!hasTurn && !region.IsStraightRiverStation(x)){turnX=x;hasTurn=true;}
        }
        if(!shifted || !hasTurn || wetPlots!=waterChunks.Count)return false;
        region.TryGetRiverCrossSection(turnX,out int north,out _);
        var click=new SettlementTile(turnX,north);
        return Session.TryGetBridgeCandidate(click,out var anchor) && anchor==click &&
            Session.CheckBridge(click)==BuildResult.InvalidTerrain && VerifyBridgeArt(shiftX);
    }

    private static bool LayerFits(Mesh? mesh,HashSet<SettlementTile> dry,float y)
    {
        if(mesh==null)return false;
        var faces=mesh.GetFaces();
        if(faces.Length!=dry.Count*6)return false;
        var pieces=new Dictionary<SettlementTile,int>();
        for(int i=0;i<faces.Length;i+=3)
        {
            var a=faces[i];var b=faces[i+1];var c=faces[i+2];
            if(a.Y!=y || b.Y!=y || c.Y!=y || !Mathf.IsEqualApprox((b-a).Cross(c-a).LengthSquared(),1))return false;
            var center=(a+b+c)/3;
            SettlementTile tile=new(Mathf.FloorToInt(center.X),Mathf.FloorToInt(center.Z));
            if(!dry.Contains(tile))return false;
            pieces.TryGetValue(tile,out int count);
            pieces[tile]=count+1;
        }
        return pieces.Count==dry.Count && pieces.Values.All(n=>n==2);
    }
}
