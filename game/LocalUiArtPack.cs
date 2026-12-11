using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
namespace Tower.Game;

// Owner-local artwork is optional; never fetches art or modifies user data.
internal static class LocalUiArtPack
{
    private const string BundledPath="res://art/packs/ui-v1.towerpack";
    // Reuse the encoded payloads only. Callers still get their own Godot
    // textures, and local overrides or legacy ZIPs are never cached here.
    private static readonly Lazy<Dictionary<string,byte[]>> shippedIcons=new(ReadBundledSet);
    private static readonly (string Group,string[] Ids)[] bundledGroups=
    {
        ("resources",ResourceIconQa.Expected),("rewards",new[]{"coin","key","gem"})
    };
    internal static string Root(string group, string qaVariable)
    {
        var qa = OS.GetEnvironment(qaVariable);
        if (System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--smoke-test") >= 0 && Path.IsPathFullyQualified(qa))
            return qa;
        return ProjectSettings.GlobalizePath($"user://tower-art/ui-v1/{group}");
    }

    internal static Texture2D? Load(string root, string group, string id)
    {
        // Only a usable candidate takes precedence; a broken local override
        // must not hide the original shipped with the game.
        return TryTexture(() => ReadLocalIcon(root, id)) ??
            TryTexture(() => ReadBundledIcon(group, id)) ??
            TryTexture(() => ReadDownloadsIcon(group, id));
    }

    private static byte[]? ReadLocalIcon(string root, string id)
    {
        var file = new FileInfo(Path.Combine(root, id + ".png"));
        if (!file.Exists || file.Length is < 32 or > 131072 ||
            (file.Attributes & FileAttributes.ReparsePoint) != 0) return null;
        return File.ReadAllBytes(file.FullName);
    }

    private static Texture2D? TryTexture(Func<byte[]?> source)
    {
        try
        {
            byte[]? bytes = source();
            // Fixed-size PNG header checked before the decoder can allocate an image.
            if (bytes is null || bytes.Length is < 32 or > 131072 || bytes[0] != 137 ||
                bytes[1] != 80 || bytes[2] != 78 || bytes[3] != 71 ||
                System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(16,4)) != 96 ||
                System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(20,4)) != 96) return null;
            using var icon = new Image();
            if (icon.LoadPngFromBuffer(bytes) != Error.Ok || icon.GetWidth() != 96 || icon.GetHeight() != 96) return null;
            return ImageTexture.CreateFromImage(icon);
        }
        catch (InvalidDataException) { return null; }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    // Export QA checks every actual texture, never the owner's override or legacy ZIP.
    internal static int CheckExportedIcons(List<string> missing)
    {
        int loaded=0;
        foreach(var (group,ids) in bundledGroups)
        foreach(var id in ids)
        {
            using var texture=TryTexture(() => ReadBundledIcon(group,id));
            if(texture==null) missing.Add(group+"/"+id);
            else loaded++;
        }
        return loaded;
    }

    internal static bool VerifyBundledFallback()
    {
        if (!Godot.FileAccess.FileExists(BundledPath)) return true;
        int images=0;
        foreach(var (group,ids) in bundledGroups)
        foreach(var id in ids)
        {
            var original=ReadBundledIcon(group,id);
            var again=ReadBundledIcon(group,id);
            if(original==null || !ReferenceEquals(original,again))
            {
                GD.PushError($"Bundled icon archive rebuilt payload {group}/{id}.");
                return false;
            }
            images++;
        }
        GD.Print($"TOWER_UI_ARCHIVE_REUSE_OK images={images}");
        var temp = Directory.CreateTempSubdirectory("tower-icon-fallback-");
        try
        {
            using var overrideImage = Image.CreateEmpty(96, 96, false, Image.Format.Rgba8);
            overrideImage.Fill(new Color(0.87f, 0.11f, 0.39f));
            byte[] validOverride = overrideImage.SavePngToBuffer();
            using var wrongSize = Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
            foreach (var (group, id) in new[] { ("resources", "wood"), ("rewards", "gem") })
            {
                var path = Path.Combine(temp.FullName, id + ".png");
                using var bundled = Load(temp.FullName, group, id);
                if (bundled == null) return false;
                using var original = bundled.GetImage();
                var pixels = original.GetData();
                foreach (byte[] invalid in new[] { new byte[] { 1, 2, 3 }, wrongSize.SavePngToBuffer() })
                {
                    File.WriteAllBytes(path, invalid);
                    using var recovered = Load(temp.FullName, group, id);
                    if (recovered == null) return false;
                    using var actual = recovered.GetImage();
                    if (!actual.GetData().AsSpan().SequenceEqual(pixels)) return false;
                    if (!File.ReadAllBytes(path).AsSpan().SequenceEqual(invalid)) return false;
                }
                File.WriteAllBytes(path, validOverride);
                using var custom = Load(temp.FullName, group, id);
                if (custom == null) return false;
                using var customPixels = custom.GetImage();
                if (!customPixels.GetData().AsSpan().SequenceEqual(overrideImage.GetData())) return false;
            }
            GD.Print("TOWER_BUNDLED_ICON_FALLBACK_OK resources=true rewards=true valid_overrides_preserved=true");
            return true;
        }
        finally
        {
            temp.Delete(recursive: true);
        }
    }

    private static byte[]? ReadBundledIcon(string group,string id) =>
        shippedIcons.Value.GetValueOrDefault(group+"/"+id);

    private static Dictionary<string,byte[]> ReadBundledSet()
    {
        var icons=new Dictionary<string,byte[]>(StringComparer.Ordinal);
        if(!Godot.FileAccess.FileExists(BundledPath))return icons;
        var pack=Godot.FileAccess.GetFileAsBytes(BundledPath);
        if(pack.Length is <32 or >524288)return icons;
        try
        {
            using var input=new MemoryStream(pack,false);
            using var zip=new ZipArchive(input,ZipArchiveMode.Read);
            int total=0;
            foreach(var (group,ids) in bundledGroups)
            foreach(var id in ids)
            {
                try
                {
                    var entry=zip.GetEntry(group+"/"+id+".png");
                    if(entry==null || entry.Length>524288-total)continue;
                    if(ReadIcon(entry) is not { } png)continue;
                    icons[group+"/"+id]=png;
                    total+=png.Length;
                }
                catch(InvalidDataException) { }
                catch(IOException) { }
            }
        }
        catch(InvalidDataException) { }
        catch(IOException) { }
        return icons;
    }

    private static byte[]? ReadDownloadsIcon(string group, string id)
    {
        const string name = "The Tower UI Art Pack.zip";
        var folder = OS.GetSystemDir(OS.SystemDir.Downloads);
        var home = OS.GetEnvironment("HOME");
        var path = Path.IsPathFullyQualified(folder) ? Path.Combine(folder, name) : "";
        if (!File.Exists(path) && Path.IsPathFullyQualified(home))
            path = Path.Combine(home, "Downloads", name);
        if (!Path.IsPathFullyQualified(path)) return null;
        var file = new FileInfo(path);
        if (!file.Exists || file.Length is < 32 or > 524288 ||
            (file.Attributes & FileAttributes.ReparsePoint) != 0) return null;
        using var input = new FileStream(file.FullName, FileMode.Open, System.IO.FileAccess.Read, FileShare.Read);
        return ReadIcon(input, group, id);
    }

    private static byte[]? ReadIcon(Stream input, string group, string id)
    {
        using var zip = new ZipArchive(input, ZipArchiveMode.Read);
        return ReadIcon(zip.GetEntry(group + "/" + id + ".png"));
    }

    private static byte[]? ReadIcon(ZipArchiveEntry? entry)
    {
        if (entry == null || entry.Length is < 32 or > 131072) return null;
        using var data = entry.Open();
        var bytes = new byte[(int)entry.Length];
        data.ReadExactly(bytes);
        return data.ReadByte() == -1 ? bytes : null;
    }
}
