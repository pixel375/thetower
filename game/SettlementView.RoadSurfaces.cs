using Godot;
using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;

namespace Tower.Game;

public partial class SettlementView
{
    private const string RoadSurfacePack="res://art/packs/RoadSurfaces.towerpack";
    private static bool readRoadSurfaces;
    private static Texture2D? dirtSurface,pavedSurface;

    internal string RoadSurfaceStatus=>!(bool)roadMaterial.GetShaderParameter("use_road_surface")?"fallback":
        (bool)roadMaterial.GetShaderParameter("paved")?"paved":"dirt";


    private static float RoadCrossSectionVerge(float across)
        => Mathf.Clamp((Mathf.Abs(across)-RoadShoulderInner)/(RoadHalfWidth-RoadShoulderInner),0,1);

    private static float RoadVerge(float x,float z,int mask)
    {
        var point=new Vector2(x,z);
        float distance=RoadHalfWidth;
        // Work in four local orientations. A closed side has one boundary;
        // an open side has two perpendicular boundaries and an open mouth.
        for(int edge=0;edge<4;edge++)
        {
            if((mask&(1<<edge))==0)
                Measure(-RoadHalfWidth,-RoadHalfWidth,RoadHalfWidth,-RoadHalfWidth);
            else
            {
                Measure(-RoadHalfWidth,-.5f,-RoadHalfWidth,-RoadHalfWidth);
                Measure(RoadHalfWidth,-.5f,RoadHalfWidth,-RoadHalfWidth);
            }
            point=new Vector2(point.Y,-point.X);
        }
        return RoadCrossSectionVerge(RoadHalfWidth-distance);

        void Measure(float x0,float z0,float x1,float z1)
        {
            var nearest=new Vector2(Mathf.Clamp(point.X,x0,x1),Mathf.Clamp(point.Y,z0,z1));
            distance=Mathf.Min(distance,point.DistanceTo(nearest));
        }
    }

    private static ShaderMaterial CreateRoadMaterial(bool paved)
    {
        LoadRoadSurfaces();
        var material=new ShaderMaterial{Shader=GD.Load<Shader>("res://art/settlement-road.gdshader")};
        ApplyRoadSurface(material,paved);
        return material;
    }

    private static void ApplyRoadSurface(ShaderMaterial material,bool paved)
    {
        var surface=paved?pavedSurface:dirtSurface;
        material.SetShaderParameter("road_surface",surface!=null?Variant.From(surface):default);
        material.SetShaderParameter("use_road_surface",surface!=null);
        material.SetShaderParameter("paved",paved && surface!=null);
    }

    private static void LoadRoadSurfaces()
    {
        if(readRoadSurfaces)return;
        readRoadSurfaces=true;
        if(!Godot.FileAccess.FileExists(RoadSurfacePack))return;
        using var pack=Godot.FileAccess.Open(RoadSurfacePack,Godot.FileAccess.ModeFlags.Read);
        if(pack==null || pack.GetLength() is <64 or >3000000)return;
        try
        {
            using var data=new MemoryStream(pack.GetBuffer((long)pack.GetLength()),false);
            using var zip=new ZipArchive(data,ZipArchiveMode.Read);
            dirtSurface=Tile("DirtPath.png");
            pavedSurface=Tile("PavedRoad.png");

            Texture2D? Tile(string name)
            {
                var bytes=ReadEntry(zip,name,1400000);
                if(bytes==null || bytes.Length<32)return null;
                var width=BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(16,4));
                var height=BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(20,4));
                if(width!=height || width is not (256 or 512 or 1024))return null;
                using var image=new Image();
                if(image.LoadPngFromBuffer(bytes)!=Error.Ok || image.GetWidth()!=width || image.GetHeight()!=height)
                    return null;
                image.Convert(Image.Format.Rgb8);
                image.GenerateMipmaps();
                return ImageTexture.CreateFromImage(image);
            }
        }
        catch(InvalidDataException){}
        catch(IOException){}
    }

    internal bool VerifyRoadSurfaceMaterials()
    {
        if(!Godot.FileAccess.FileExists(RoadSurfacePack))return true;
        using var paved=CreateRoadMaterial(paved:true);
        bool valid=dirtSurface!=null && pavedSurface!=null &&
            (bool)roadMaterial.GetShaderParameter("use_road_surface") &&
            !(bool)roadMaterial.GetShaderParameter("paved") &&
            (bool)paved.GetShaderParameter("use_road_surface") &&
            (bool)paved.GetShaderParameter("paved");
        if(valid)GD.Print("TOWER_ROAD_SURFACE_PACK_OK dirt=installed paved=fixture_only");
        return valid;
    }
}
