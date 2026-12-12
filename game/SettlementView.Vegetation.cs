using Godot;
using Tower.Core;
using System;
using System.Collections.Generic;

namespace Tower.Game;

public partial class SettlementView
{
    private readonly Dictionary<TerritoryBiome,ArrayMesh> vegetationMeshes=new();
    private StandardMaterial3D? vegetationMatte;
    private const float VegetationPickHeight=1.65f;
    private readonly Dictionary<ulong,Vector3[]> vegetationPickFaces=new();

    private SettlementTile PickVegetation(Vector3 top,Vector3 ground,SettlementTile selected,ref float nearest,
        int minX,int maxX,int minZ,int maxZ)
    {
        if(vegetation.Count==0)return selected;
        for(int z=minZ;z<=maxZ;z++)
        for(int x=minX;x<=maxX;x++)
        {
            var cell=new SettlementTile(x,z);
            // Only the game's opaque mesh participates; optional overlays
            // may have cutout leaves and different transparency rules.
            if(!vegetation.TryGetValue(cell,out var tree) ||
                tree.GetNodeOrNull<MeshInstance3D>("VegetationFallback") is not { } crown ||
                !crown.IsVisibleInTree())continue;
            var localTop=crown.ToLocal(top);
            var localGround=crown.ToLocal(ground);
            if(!crown.Mesh.GetAabb().IntersectsSegment(localTop,localGround))continue;
            ulong mesh=crown.Mesh.GetInstanceId();
            if(!vegetationPickFaces.TryGetValue(mesh,out var faces))
            {
                faces=crown.Mesh.GetFaces();
                vegetationPickFaces.Add(mesh,faces);
            }
            for(int i=0;i<faces.Length;i+=3)
            {
                using var hit=Geometry3D.SegmentIntersectsTriangle(localTop,localGround,faces[i],faces[i+1],faces[i+2]);
                if(hit.VariantType==Variant.Type.Nil)continue;
                float distance=top.DistanceSquaredTo(crown.ToGlobal(hit.AsVector3()));
                if(distance>=nearest)continue;
                nearest=distance;
                selected=cell;
            }
        }
        return selected;
    }


    private bool AddBiomeVegetation(Node3D tree,SettlementTile tile)
    {
        var profile=Session.Territories.BiomeAtPlot(StartingRegion.PlotOf(tile));
        if(BiomePlantAt(tile,profile) is not {} model)return false;
        tree.AddChild(new MeshInstance3D
        {
            Name="VegetationFallback",
            Mesh=model,
            MaterialOverride=SettlementScenery.Surface,
            Rotation=new Vector3(0,TreeFacing(tile),0),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        });
        var contact=SettlementScenery.VegetationContact(profile);
        tree.AddChild(SettlementScenery.Contact(contact.X,contact.Y));
        return true;
    }

    private static float TreeFacing(SettlementTile tile)
        => (unchecked((tile.X*73856093)^(tile.Z*19349663))&7)*Mathf.Tau/8f;

    private static ArrayMesh? BiomePlantAt(SettlementTile tile,TerritoryBiome biome)
    {
        uint hash=unchecked((uint)(tile.X*19349663+tile.Z*83492791));
        return SettlementScenery.Vegetation(biome,(int)((hash^(hash>>16))%SettlementScenery.Variants));
    }

    private void AddVegetationFallback(Node3D tree,SettlementTile tile)
    {
        var profile=Session.Territories.BiomeAtPlot(StartingRegion.PlotOf(tile));
        vegetationMatte??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,Roughness=.97f};
        tree.AddChild(new MeshInstance3D {Name="VegetationFallback",Mesh=VegetationMesh(profile),
            MaterialOverride=vegetationMatte,Rotation=new Vector3(0,TreeFacing(tile),0)});
    }

    private ArrayMesh VegetationMesh(TerritoryBiome biome)
    {
        if(vegetationMeshes.TryGetValue(biome,out var cached))return cached;
        using var mesh=new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        void Face(Vector3 a,Vector3 b,Vector3 c,Color shade)
        {
            var normal=(c-a).Cross(b-a).Normalized();
            if(normal.LengthSquared()<.5f)return;
            foreach(var p in new[]{a,b,c})
            {mesh.SetNormal(normal);mesh.SetColor(shade);mesh.AddVertex(p);}
        }
        void Cluster(float x,float z,float radiusX,float radiusZ,int seed,int sides,
            (float Y,float Radius,string Color)[] levels)
        {
            Vector3 V(int side,int level)
            {
                float phase=Mathf.Tau*side/sides+seed*.415f;
                var l=levels[level];
                float irregular=1f+.08f*Mathf.Sin(phase*3f+seed);
                return new Vector3(x+Mathf.Cos(phase)*radiusX*l.Radius*irregular,l.Y,
                    z+Mathf.Sin(phase)*radiusZ*l.Radius*irregular);
            }
            for(int i=0;i<levels.Length-1;i++)
                for(int s=0;s<sides;s++)
                {
                    float shade=.17f*(.5f+.5f*Mathf.Sin(s*2.41f+i*.29f+seed));
                    Color tint=new Color(levels[i].Color).Lerp(new Color("#303b35"),shade);
                    int next=(s+1)%sides;
                    Face(V(s,i),V(next,i),V(next,i+1),tint);
                    Face(V(s,i),V(next,i+1),V(s,i+1),tint);
                }
            int top=levels.Length-1;
            for(int s=0;s<sides;s++)
                Face(new Vector3(x,levels[top].Y,z),V(s,top),V((s+1)%sides,top),new Color(levels[top].Color));
        }
        void Trunk(float x,float z,float h,int seed)=>Cluster(x,z,.079f,.072f,seed,6,
            new[]{(0f,1f,"#69513e"),(.21f*h,.69f,"#785e46"),(h,.48f,"#826750")});
        void Pine(float h,float w,int seed,bool frost)
        {
            Trunk(0,0,.66f*h,seed);
            Cluster(0,0,w,w*.91f,seed,7,new[]{(.24f*h,.65f,"#33493d"),(.34f*h,1f,"#435e4b"),
                (.56f*h,.50f,frost?"#85958a":"#5b6c53"),(.70f*h,.13f,frost?"#a5b2a5":"#617456")});
            Cluster(-.02f,.022f,w*.80f,w*.78f,seed+3,7,new[]{(.49f*h,.67f,"#394f40"),
                (.55f*h,1f,"#4b6450"),(.77f*h,.51f,frost?"#9aa99c":"#63795a"),(h,.08f,frost?"#c4c9bd":"#789066")});
        }
        void Shrub(float x,float z,float radius,float h,int seed,bool dry)
            =>Cluster(x,z,radius,radius*.83f,seed,7,new[]{(.012f,.48f,dry?"#6b6851":"#414e3d"),
                (.28f*h,1f,dry?"#797854":"#52684b"),(.77f*h,.88f,dry?"#9b9060":"#667b55"),
                (h,.43f,dry?"#afa473":"#86946a")});
        switch(biome)
        {
            case TerritoryBiome.Woodland:
                Pine(1.42f,.314f,3,false);Shrub(-.235f,.165f,.14f,.22f,6,false);break;
            case TerritoryBiome.Frozen:
                Pine(1.20f,.308f,8,true);Shrub(.242f,-.13f,.122f,.19f,4,false);break;
            case TerritoryBiome.RockyUplands:
                Pine(1.02f,.26f,5,false);Shrub(-.236f,.084f,.157f,.33f,10,false);break;
            case TerritoryBiome.Arid:
                Shrub(-.147f,.043f,.222f,.42f,5,true);Shrub(.183f,.082f,.176f,.30f,9,true);
                Shrub(.049f,-.207f,.166f,.26f,6,true);break;
            default:
                Trunk(.005f,-.02f,.90f,7);
                Cluster(-.107f,.044f,.243f,.225f,6,8,new[]{(.59f,.64f,"#44604b"),(.75f,1f,"#566e4f"),
                    (1.00f,.82f,"#74875d"),(1.12f,.43f,"#879466")});
                Cluster(.123f,-.024f,.238f,.205f,9,8,new[]{(.67f,.61f,"#48634d"),(.83f,1f,"#607651"),
                    (1.10f,.81f,"#7b8b63"),(1.22f,.37f,"#93a37a")});
                Shrub(.10f,.233f,.128f,.19f,4,false);break;
        }
        var committed=mesh.Commit();vegetationMeshes.Add(biome,committed);return committed;
    }

    internal bool VerifyVegetationArtFit()
    {
        foreach(var profile in Enum.GetValues<TerritoryBiome>())
        {
            var model=VegetationMesh(profile);
            var box=model.GetAabb();
            if(!box.Position.IsFinite() || !box.Size.IsFinite() || box.Position.Y<0 || box.End.Y>VegetationPickHeight ||
                box.Size.X<.39f || box.Size.Z<.37f || (profile==TerritoryBiome.Arid?box.End.Y<.25f:box.End.Y<.85f))return false;
            var vertices=model.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            if(vertices.Length<36)return false;
            foreach(var p in vertices)
                if(!p.IsFinite() || p.X*p.X+p.Z*p.Z>.48f*.48f)return false;
        }
        foreach(var profile in Enum.GetValues<TerritoryBiome>())
            for(int form=0;form<SettlementScenery.Variants;form++)
            {
                if(SettlementScenery.Vegetation(profile,form) is not {} model)continue;
                if(!WithinSceneryCell(model,.465f,VegetationPickHeight) || model.GetAabb().End.Y<.40f)
                {
                    GD.PushError($"The {profile} vegetation form {form} exceeds its cell or has invalid height.");
                    return false;
                }
            }
        foreach(var pair in vegetation)
        {
            if(region.TerrainAt(pair.Key)!=SettlementTerrain.Vegetation || !pair.Value.Visible ||
                pair.Value.Position!=new Vector3(pair.Key.X+.5f,0,pair.Key.Z+.5f))return false;
            var node=pair.Value.GetNodeOrNull<MeshInstance3D>("VegetationFallback");
            var profile=Session.Territories.BiomeAtPlot(StartingRegion.PlotOf(pair.Key));
            if(BiomePlantAt(pair.Key,profile) is {} fitted)
            {
                if(node?.Mesh!=fitted || node.MaterialOverride!=SettlementScenery.Surface)return false;
            }
            else if(node!=null && node.Mesh!=VegetationMesh(profile))return false;
        }
        return vegetation.Count>0;
    }
}
