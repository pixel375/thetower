using Godot;
using System;
using System.IO;
using System.IO.Compression;
namespace Tower.Game;

// Owner-local artwork is optional; never fetches art or modifies user data.
internal static class LocalUiArtPack
{
    internal static string Root(string group, string qaVariable)
    {
        var qa = OS.GetEnvironment(qaVariable);
        if (System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--smoke-test") >= 0 && Path.IsPathFullyQualified(qa))
            return qa;
        return ProjectSettings.GlobalizePath($"user://tower-art/ui-v1/{group}");
    }

    internal static Texture2D? Load(string root, string group, string id)
    {
        var path = Path.Combine(root, id + ".png");
        try
        {
            byte[]? bytes;
            var file = new FileInfo(path);
            if (file.Exists)
            {
                if (file.Length is < 32 or > 131072 ||
                    (file.Attributes & FileAttributes.ReparsePoint) != 0) return null;
                bytes = File.ReadAllBytes(path);
            }
            else
                bytes = ReadBundledIcon(group, id) ?? ReadDownloadsIcon(group, id);
            if (bytes == null) return null;
            // Fixed-size PNG header checked before the decoder can allocate an image.
            if (bytes.Length is < 32 or > 131072 || bytes[0] != 137 || bytes[1] != 80 ||
                bytes[2] != 78 || bytes[3] != 71 ||
                System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(16,4)) != 96 ||
                System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(20,4)) != 96) return null;
            using var icon = new Image();
            if (icon.LoadPngFromBuffer(bytes) != Error.Ok || icon.GetWidth() != 96 || icon.GetHeight() != 96) return null;
            return ImageTexture.CreateFromImage(icon);
        }
        catch (InvalidDataException) { return null; }
        catch (IOException) { return null; }
        catch (System.UnauthorizedAccessException) { return null; }
    }

    private static byte[]? ReadBundledIcon(string group, string id)
    {
        const string path = "res://art/packs/ui-v1.towerpack";
        if (!Godot.FileAccess.FileExists(path)) return null;
        var pack = Godot.FileAccess.GetFileAsBytes(path);
        if (pack.Length is < 32 or > 524288) return null;
        using var input = new MemoryStream(pack, false);
        return ReadIcon(input, group, id);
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
        var entry = zip.GetEntry(group + "/" + id + ".png");
        if (entry == null || entry.Length is < 32 or > 131072) return null;
        using var data = entry.Open();
        var bytes = new byte[(int)entry.Length];
        data.ReadExactly(bytes);
        return data.ReadByte() == -1 ? bytes : null;
    }
}
