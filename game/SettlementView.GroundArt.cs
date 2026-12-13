using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using Godot;

namespace Tower.Game;

public partial class SettlementView
{
    private const string GroundSurfacePack="res://art/packs/GroundSurfaces.towerpack";
    private static bool readGrassSurface;
    private static Texture2D? grassSurface;

    internal static Texture2D? GrassDetail()
    {
        if(!readGrassSurface)
        {
            readGrassSurface=true;
            using var pack=Godot.FileAccess.Open(GroundSurfacePack,Godot.FileAccess.ModeFlags.Read);
            if(pack!=null && pack.GetLength() is >=64 and <=1400000)
            {
                try
                {
                    using var data=new MemoryStream(pack.GetBuffer((long)pack.GetLength()),false);
                    using var zip=new ZipArchive(data,ZipArchiveMode.Read);
                    grassSurface=ReadSurfaceTile(zip,"Grassland.png");
                }
                catch(InvalidDataException){}
                catch(IOException){}
            }
        }
        return grassSurface;
    }

    private static ShaderMaterial CreateBiomeSurfaceMaterial()
    {
        var detail=GrassDetail();
        var material=new ShaderMaterial{Shader=GD.Load<Shader>("res://art/settlement-biomes.gdshader")};
        if(detail!=null)
        {
            material.SetShaderParameter("grass_detail",detail);
            material.SetShaderParameter("use_grass_detail",true);
        }
        return material;
    }

    private static Texture2D? ReadSurfaceTile(ZipArchive zip,string name)
    {
        var bytes=ReadEntry(zip,name,1400000);
        if(bytes==null || bytes.Length<32)return null;
        var width=BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(16,4));
        var height=BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(20,4));
        if(width!=height || width is not (256 or 512 or 1024))return null;
        using var image=new Image();
        if(image.LoadPngFromBuffer(bytes)!=Error.Ok || image.GetWidth()!=width || image.GetHeight()!=height)return null;
        image.Convert(Image.Format.Rgb8);
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }
}
