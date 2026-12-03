using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Tower.Game;

// Explicit proposal-only registry. No alias to P0, no live unlock or economy use.
internal static class ExpansionArt
{
    private const string Folder="res://expansion_assets/";
    private static readonly Dictionary<string,JsonElement> rows=new();
    private static readonly Dictionary<string,PackedScene> models=new();
    private static readonly Dictionary<string,Texture2D> icons=new();
    private static bool initialized,available;
    private static void Init()
    {
        if(initialized)return;
        initialized=true;
        try
        {
            if(!Godot.FileAccess.FileExists(Folder+"manifest.json"))return;
            using var doc=JsonDocument.Parse(Godot.FileAccess.GetFileAsString(Folder+"manifest.json"));
            var root=doc.RootElement;
            if(root.GetProperty("schema").GetInt32()!=1 || !root.GetProperty("proposal_only").GetBoolean())
                throw new FormatException("Invalid proposal manifest");
            foreach(var row in root.GetProperty("models").EnumerateArray())
            {
                string key=row.GetProperty("group").GetString()+"/"+row.GetProperty("id").GetString();
                if(!row.GetProperty("proposal_only").GetBoolean() || row.GetProperty("model").GetString()!="models/"+key+".glb" ||
                    row.GetProperty("icon").GetString()!="icons/"+key+".png")
                    throw new FormatException("Invalid proposal identity");
                rows.Add(key,row.Clone());
            }
            if(rows.Count!=27)throw new FormatException("Incomplete proposal roster");
            available=true;
        }
        catch(Exception ex){rows.Clear();GD.PushWarning("EXPANSION_ART "+ex.Message);}
    }
    public static PackedScene? Scene(string group,string id)
    {
        Init();string key=group+"/"+id;
        if(!available || !rows.ContainsKey(key))return null;
        if(models.TryGetValue(key,out var cached))return cached;
        string path=Folder+"models/"+key+".glb";
        if(!ResourceLoader.Exists(path) || GD.Load<PackedScene>(path) is not PackedScene scene)return null;
        models.Add(key,scene);return scene;
    }
    public static Texture2D? Icon(string group,string id)
    {
        Init();string key=group+"/"+id;
        if(!available || !rows.ContainsKey(key))return null;
        if(icons.TryGetValue(key,out var cached))return cached;
        string path=Folder+"icons/"+key+".png";
        if(!ResourceLoader.Exists(path) || GD.Load<Texture2D>(path) is not Texture2D icon)return null;
        icons.Add(key,icon);return icon;
    }
    private static IEnumerable<Node> Walk(Node root)
    {
        yield return root;
        foreach(Node child in root.GetChildren())foreach(var item in Walk(child))yield return item;
    }
    public static bool Verify()
    {
        Init();if(!available)return false;
        int clips=0;
        foreach(var pair in rows)
        {
            var id=pair.Key.Split('/');
            var scene=Scene(id[0],id[1]);var icon=Icon(id[0],id[1]);
            if(scene==null || icon==null || icon.GetWidth()!=64 || icon.GetHeight()!=64)
            {GD.PushError("EXPANSION_ART resource missing "+pair.Key);return false;}
            var node=scene.Instantiate<Node3D>();
            var players=Walk(node).OfType<AnimationPlayer>().ToArray();
            bool ok=Walk(node).OfType<MeshInstance3D>().Any();
            foreach(var clip in pair.Value.GetProperty("clips").EnumerateArray())
            {clips++;ok &= players.Any(p=>p.HasAnimation(clip.GetString()!));}
            node.Free();
            if(!ok){GD.PushError("EXPANSION_ART invalid model "+pair.Key);return false;}
        }
        GD.Print($"EXPANSION_GAME_PACKAGE_OK models=27 icons=27 clips={clips} proposal_only=true");
        return true;
    }
}
