using Godot;
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace Tower.Game;

public partial class SettlementView
{
    // Only read-only exported resources have process lifetime. User-supplied
    // legacy ZIPs retain the per-view lifetime and can be replaced between maps.
    private static readonly Dictionary<string,(ArrayMesh Mesh,StandardMaterial3D Material,DepositHitMesh Pick)> shippedDepositArt=new();
    private readonly Dictionary<string,(ArrayMesh Mesh,StandardMaterial3D Material,DepositHitMesh Pick)?> localDepositArt=new();

    internal int LoadedDepositArtKindCount
    {
        get
        {
            int count=0;
            foreach(var entry in localDepositArt.Values)if(entry.HasValue)count++;
            return count;
        }
    }

    // Four stock packs must always ship. Forest and copper fall back to
    // their existing native meshes unless an approved build bundles a pack.
    private static readonly (string Id,string Stem,bool Required)[] bundledDepositKinds=
        {("iron","Iron",true),("coal","Coal",true),("oil","Oil",true),("stone","Stone",true),
            ("wood","Wood",false),("copper","Copper",false)};

    private static string? DepositStem(string id)
    {
        foreach(var kind in bundledDepositKinds)
            if(kind.Id==id)return kind.Stem;
        return null;
    }

    private MeshInstance3D? TryLocalDepositArt(string id, Vector3 center, bool bundledOnly=false)
    {
        var stem=DepositStem(id);
        if(stem==null)return null;
        (ArrayMesh Mesh,StandardMaterial3D Material,DepositHitMesh Pick)? asset;
        if(bundledOnly)asset=ReadLocalDeposit(stem,bundledOnly:true);
        else if(!localDepositArt.TryGetValue(id,out asset))
            localDepositArt[id]=asset=ReadLocalDeposit(stem);
        if(asset is not {} model)return null;
        var node=new MeshInstance3D{Mesh=model.Mesh,MaterialOverride=model.Material,Position=center};
        AddChild(node);
        var tile=new Tower.Core.SettlementTile(Mathf.FloorToInt(center.X),Mathf.FloorToInt(center.Z));
        depositTargets[tile]=(node,model.Pick);
        return node;
    }

    private static (ArrayMesh,StandardMaterial3D,DepositHitMesh)? ReadLocalDeposit(string stem,bool bundledOnly=false)
    {
        if(shippedDepositArt.TryGetValue(stem,out var shared))return shared;
        try
        {
            using var stream=OpenDepositPack(stem,out bool shipped,bundledOnly);
            if(stream==null)return null;
            using var zip=new ZipArchive(stream,ZipArchiveMode.Read);
            // Volumes share the shape/atlas contract, with explicit
            // surface normals and opaque, lit materials. Existing reliefs
            // keep their original two-sided, alpha-tested appearance.
            bool volume=zip.GetEntry(stem+".tower-normals")!=null;
            if(stem=="Hills" && !volume)return null;
            var shape=ReadEntry(zip,stem+".tower-relief",500000);
            var png=ReadEntry(zip,stem+"-source-cutout.png",2500000);
            if(shape==null || shape.Length<8 || png==null || png.Length<32 ||
                png[0]!=137 || png[1]!=80 || png[2]!=78 || png[3]!=71)return null;
            var width=BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(16,4));
            var height=BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(20,4));
            // Forest's authored cutout is 1002 px wide; the legacy
            // builds' bounds remain unchanged for all other IDs.
            uint minWidth=stem=="Wood"?960u:1024u;
            if(width<minWidth || width>2048 || height is <512 or >2048)return null;
            using var reader=new BinaryReader(new MemoryStream(shape,false));
            int n=reader.ReadInt32(),m=reader.ReadInt32();
            if(n is <1000 or >11000 || m<(volume?1000:3000) || m>52000 || m%3!=0 ||
                shape.Length!=8L+20L*n+4L*m)return null;
            var positions=new Vector3[n];var uvs=new Vector2[n];var triangles=new int[m];
            var normals=volume?ReadVolumeNormals(zip,stem,n):null;
            if(volume && normals==null)return null;
            for(int i=0;i<n;i++)
            {
                var p=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                var uv=new Vector2(reader.ReadSingle(),reader.ReadSingle());
                if(!p.IsFinite() || p.X*p.X+p.Z*p.Z>.48f*.48f || p.Y<.001f || p.Y>.78f ||
                    !uv.IsFinite() || uv.X<0 || uv.X>1 || uv.Y<0 || uv.Y>1)return null;
                positions[i]=p;uvs[i]=uv;
            }
            for(int i=0;i<m;i++)
            {
                int index=reader.ReadInt32();
                if(index<0 || index>=n)return null;
                triangles[i]=index;
            }
            using var image=new Image();
            if(image.LoadPngFromBuffer(png)!=Error.Ok || image.GetWidth()!=width || image.GetHeight()!=height)return null;
            byte[]? alpha=null;
            if(!volume)
            {
                image.Convert(Image.Format.Rgba8);
                var rgba=image.GetData();
                alpha=new byte[(int)(width*height)];
                for(int i=0;i<alpha.Length;i++)alpha[i]=rgba[i*4+3];
            }
            image.GenerateMipmaps();
            var arrays=new Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex]=positions;
            arrays[(int)Mesh.ArrayType.TexUV]=uvs;
            arrays[(int)Mesh.ArrayType.Index]=triangles;
            if(normals!=null)arrays[(int)Mesh.ArrayType.Normal]=normals;
            var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
            var material=new StandardMaterial3D{
                TextureFilter=BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
                AlbedoTexture=ImageTexture.CreateFromImage(image),
                Roughness=.92f,
                ShadingMode=volume?BaseMaterial3D.ShadingModeEnum.PerPixel:BaseMaterial3D.ShadingModeEnum.Unshaded,
                CullMode=volume?BaseMaterial3D.CullModeEnum.Back:BaseMaterial3D.CullModeEnum.Disabled,
                Transparency=volume?BaseMaterial3D.TransparencyEnum.Disabled:BaseMaterial3D.TransparencyEnum.AlphaScissor,
                AlphaScissorThreshold=DepositAlphaThreshold
            };
            if(Array.IndexOf(OS.GetCmdlineUserArgs(),"--smoke-test")>=0)
                GD.Print($"TOWER_LOCAL_DEPOSIT_ART_OK {stem} vertices={n} triangles={m/3} volume={volume}");
            var model=(mesh,material,new DepositHitMesh(positions,uvs,triangles,alpha,(int)width,(int)height));
            if(shipped)shippedDepositArt[stem]=model;
            return model;
        }
        catch(InvalidDataException){return null;}
        catch(IOException){return null;}
        catch(UnauthorizedAccessException){return null;}
    }

    private static Vector3[]? ReadVolumeNormals(ZipArchive zip,string stem,int count)
    {
        var bytes=ReadEntry(zip,stem+".tower-normals",12*count);
        if(bytes==null || bytes.Length!=12*count)return null;
        using var reader=new BinaryReader(new MemoryStream(bytes,false));
        var normals=new Vector3[count];
        for(int i=0;i<count;i++)
        {
            var normal=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
            if(!normal.IsFinite() || Mathf.Abs(normal.LengthSquared()-1f)>.01f)return null;
            normals[i]=normal;
        }
        return normals;
    }

    private static Stream? OpenDepositPack(string stem,out bool shipped,bool bundledOnly)
    {
        shipped=false;
        var bundled=$"res://art/packs/{stem}.towerpack";
        if(Godot.FileAccess.FileExists(bundled))
        {
            var bytes=Godot.FileAccess.GetFileAsBytes(bundled);
            if(bytes.Length is >=64 and <=3500000)
            {
                shipped=true;
                return new MemoryStream(bytes,false);
            }
        }
        if(bundledOnly || stem is "Wood" or "Copper")return null;
        const string name="The Tower Terrain Art Pack.zip";
        var folder=OS.GetSystemDir(OS.SystemDir.Downloads);
        var home=OS.GetEnvironment("HOME");
        var path=Path.IsPathFullyQualified(folder)?Path.Combine(folder,name):"";
        if(!File.Exists(path) && Path.IsPathFullyQualified(home))
            path=Path.Combine(home,"Downloads",name);
        if(!Path.IsPathFullyQualified(path))return null;
        var input=new FileInfo(path);
        if(!input.Exists || input.Length is <64 or >8388608 ||
            (input.Attributes & FileAttributes.ReparsePoint)!=0)return null;
        return new FileStream(path,FileMode.Open,System.IO.FileAccess.Read,FileShare.Read);
    }

    private static byte[]? ReadEntry(ZipArchive zip,string name,int maxLength)
    {
        var entry=zip.GetEntry(name);
        if(entry==null || entry.Length<8 || entry.Length>maxLength)return null;
        using var data=entry.Open();
        var bytes=new byte[(int)entry.Length];data.ReadExactly(bytes);
        return data.ReadByte()==-1?bytes:null;
    }
}
