using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Tower.Game;

// Imported templates are cached; simulation nodes own transforms, never animation.
internal static class P0Art
{
    private const string Folder="res://p0_assets/";
    private static readonly Dictionary<string,JsonElement> rows=new();
    private static readonly Dictionary<string,PackedScene?> scenes=new();
    private static readonly Dictionary<string,Texture2D?> textures=new();
    private static readonly HashSet<string> missing=new();
    private static readonly HashSet<string> attached=new();
    private static JsonElement manifest;
    private static bool initialized;
    public static bool Available {get;private set;}
    public static int FallbackCount {get;private set;}
    public static int AttachedCount {get;private set;}
    public static int BuildingFacingChecks {get;private set;}
    public static int BuildingFacingFailures {get;private set;}
    public static string Generation {get;private set;}="none";
    private static void Init()
    {
        if(initialized) return;
        initialized=true;
        try
        {
            if(!Godot.FileAccess.FileExists(Folder+"manifest.json")) { GD.Print("P0_ART absent; primitive fallbacks active");return; }
            using var doc=JsonDocument.Parse(Godot.FileAccess.GetFileAsString(Folder+"manifest.json"));
            manifest=doc.RootElement.Clone();
            if(manifest.GetProperty("schema").GetInt32()!=1 || !manifest.GetProperty("prototype_only").GetBoolean() ||
                manifest.GetProperty("release_art_approval").GetBoolean()) throw new FormatException("Invalid prototype manifest");
            Generation=manifest.GetProperty("generation").GetString()!;
            foreach(var row in manifest.GetProperty("models").EnumerateArray())
            {
                string group=row.GetProperty("group").GetString()!,id=row.GetProperty("id").GetString()!;
                if(row.GetProperty("model").GetString()!=$"models/{group}/{id}.glb" ||
                    row.GetProperty("icon").GetString()!=$"icons/{group}/{id}.png") throw new FormatException("Unexpected asset path");
                rows.Add(group+"/"+id,row.Clone());
            }
            if(rows.Count!=33 || manifest.GetProperty("effects").GetArrayLength()!=8) throw new FormatException("Incomplete prototype roster");
            Available=true;GD.Print($"P0_ART generation={Generation} models={rows.Count}");
        }
        catch(Exception ex){rows.Clear();GD.PushWarning("P0_ART invalid manifest: "+ex.Message);}
    }
    private static void Miss(string key)
    {
        FallbackCount++;
        if(missing.Add(key)) GD.Print("P0_ART fallback "+key);
    }
    private static PackedScene? Scene(string group,string id)
    {
        Init();
        string key=group+"/"+id;
        if(!Available || !rows.ContainsKey(key)) return null;
        if(!scenes.TryGetValue(key,out var scene))
        {
            string path=Folder+"models/"+key+".glb";
            scene=ResourceLoader.Exists(path)?GD.Load<PackedScene>(path):null;
            scenes[key]=scene;
        }
        return scene;
    }
    private static Texture2D? Texture(string rel)
    {
        Init();
        if(!Available) return null;
        if(!textures.TryGetValue(rel,out var texture))
        {
            string path=Folder+rel;
            texture=ResourceLoader.Exists(path)?GD.Load<Texture2D>(path):null;
            textures[rel]=texture;
        }
        return texture;
    }
    public static Texture2D? Icon(string group,string id)=>Texture($"icons/{group}/{id}.png");
    public static Texture2D? Effect(string id)=>Texture($"effects/{id}.svg");
    public static void SetIcon(Button button,string group,string id)
    {
        if(Icon(group,id) is Texture2D icon)
        {
            button.Icon=icon;button.ExpandIcon=true;
            button.AddThemeConstantOverride("icon_max_width",32);
        }
    }
    private static IEnumerable<Node> Walk(Node root)
    {
        yield return root;
        foreach(Node child in root.GetChildren()) foreach(var item in Walk(child)) yield return item;
    }
    private static bool Bounds(Node node,Transform3D parent,ref Vector3 lo,ref Vector3 hi)
    {
        Transform3D transform=node is Node3D spatial?parent*spatial.Transform:parent;
        bool found=false;
        if(node is MeshInstance3D mesh && mesh.Mesh!=null)
        {
            var a=mesh.GetAabb();
            for(int i=0;i<8;i++)
            {
                var p=transform*(a.Position+new Vector3((i&1)!=0?a.Size.X:0,(i&2)!=0?a.Size.Y:0,(i&4)!=0?a.Size.Z:0));
                lo=new Vector3(Math.Min(lo.X,p.X),Math.Min(lo.Y,p.Y),Math.Min(lo.Z,p.Z));
                hi=new Vector3(Math.Max(hi.X,p.X),Math.Max(hi.Y,p.Y),Math.Max(hi.Z,p.Z));found=true;
            }
        }
        foreach(Node child in node.GetChildren()) found|=Bounds(child,transform,ref lo,ref hi);
        return found;
    }
    public static P0Visual? Attach(Node3D parent,string group,string id,Vector3 position,float width,float height,float depth=0,float yaw=0,bool expansion=false)
    {
        string key=group+"/"+id;
        Node3D? model=null;Node3D? pivot=null;
        try
        {
            if((expansion?ExpansionArt.Scene(group,id):Scene(group,id)) is not PackedScene scene)
            {if(!expansion)Miss(key);return null;}
            model=scene.Instantiate<Node3D>();
            var lo=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);
            var hi=new Vector3(float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity);
            if(!Bounds(model,Transform3D.Identity,ref lo,ref hi)) throw new FormatException("No mesh");
            var size=hi-lo;
            if(size.X<=.0001f || size.Y<=.0001f || size.Z<=.0001f) throw new FormatException("Empty bounds");
            Vector3 scale;
            if(depth>0) scale=new Vector3(width/size.X,height/size.Y,depth/size.Z);
            else {float f=Math.Min(width/Math.Max(size.X,size.Z),height/size.Y);scale=new Vector3(f,f,f);}
            // Authored settlement façades point along Blender +Y, imported
            // as Godot -Z. The fixed settlement/expedition cameras see +Z.
            // Rotate only the fitted art pivot; grid roots remain unchanged.
            pivot=new Node3D {Position=position,Rotation=new Vector3(0,group=="settlement"?Mathf.Pi:yaw,0)};
            if(group=="settlement")
            {
                BuildingFacingChecks++;
                if((-pivot.Transform.Basis.Z).Dot(Vector3.Back)<.999f) BuildingFacingFailures++;
            }
            var fit=new Node3D {Scale=scale,Position=new Vector3(-(lo.X+hi.X)*.5f*scale.X,-lo.Y*scale.Y,-(lo.Z+hi.Z)*.5f*scale.Z)};
            pivot.AddChild(fit);fit.AddChild(model);parent.AddChild(pivot);
            // Only the weapon attachment may turn. Never fall back to yawing
            // the imported tower root when an authored aim socket is missing.
            var aim=group=="tower"?Walk(model).OfType<Node3D>()
                .FirstOrDefault(n=>n!=model && n.Name.ToString()=="aim_pivot"):null;
            if(group=="tower" && aim==null) GD.PushWarning("P0_ART missing aim_pivot "+key+"; tower remains stationary");
            var visual=new P0Visual(pivot,Walk(model).OfType<AnimationPlayer>().ToArray(),aim,group=="enemy");
            visual.State("Idle");
            if(!expansion){attached.Add(key);AttachedCount++;}
            return visual;
        }
        catch(Exception ex)
        {
            GD.PushWarning("P0_ART "+key+": "+ex.Message);
            if(pivot!=null) pivot.QueueFree();else if(model!=null) model.Free();
            if(!expansion)Miss(key);return null;
        }
    }
    public static bool VerifyPackage()
    {
        Init();if(!Available) return false;
        int clips=0;
        foreach(var pair in rows)
        {
            var parts=pair.Key.Split('/');
            var scene=Scene(parts[0],parts[1]);var icon=Icon(parts[0],parts[1]);
            if(scene==null || icon==null || icon.GetWidth()!=64 || icon.GetHeight()!=64) return false;
            var node=scene.Instantiate<Node3D>();
            var players=Walk(node).OfType<AnimationPlayer>().ToArray();
            bool ok=Walk(node).OfType<MeshInstance3D>().Any();
            foreach(var clip in pair.Value.GetProperty("clips").EnumerateArray())
            {clips++;ok &= players.Any(p=>p.HasAnimation(clip.GetString()!));}
            node.Free();if(!ok){GD.PushError("P0_ART clip or mesh missing "+pair.Key);return false;}
        }
        foreach(var effect in manifest.GetProperty("effects").EnumerateArray())
            if(Effect(effect.GetProperty("id").GetString()!) is not Texture2D tex || tex.GetWidth()!=64 || tex.GetHeight()!=64) return false;
        GD.Print($"P0_GAME_PACKAGE_OK generation={Generation} models=33 icons=33 effects=8 clips={clips}");
        return true;
    }
    public static void Report()=>GD.Print($"P0_GAME_VISUALS generation={Generation} attached={AttachedCount} unique={attached.Count} fallback={FallbackCount} missing={string.Join(",",missing.OrderBy(x=>x))}");
    public static (Color Color,float Width,float Duration) Shot(string id)
    {
        Init();
        if(Available && manifest.GetProperty("shot_styles").TryGetProperty(id,out var style))
            return (new Color(style.GetProperty("color").GetString()!),style.GetProperty("width").GetSingle(),style.GetProperty("duration").GetSingle());
        return (new Color("#ffdb75"),.06f,.12f);
    }
}

internal sealed class P0Visual
{
    public Node3D Pivot {get;}
    private readonly AnimationPlayer[] players;
    private readonly Node3D? aim;
    private readonly Vector3 restRotation;
    private string state="Idle";
    public P0Visual(Node3D pivot,AnimationPlayer[] players,Node3D? aimNode=null,bool rotateWhole=false)
    {
        Pivot=pivot;this.players=players;aim=rotateWhole?pivot:aimNode;
        restRotation=aim?.Rotation??Vector3.Zero;
        foreach(var player in players) player.AnimationFinished+=_=>Play(player,state);
    }
    private static void Play(AnimationPlayer player,string clip)
    {
        if(!player.HasAnimation(clip)) clip="Idle";
        if(player.HasAnimation(clip)) player.Play(clip);
    }
    public void State(string clip)
    {
        state=clip;
        foreach(var player in players)
        {
            string chosen=player.HasAnimation(clip)?clip:"Idle";
            if(player.HasAnimation(chosen) && (player.CurrentAnimation.ToString()!=chosen || !player.IsPlaying())) player.Play(chosen);
        }
    }
    public void Attack(Vector3 direction)
    {
        Aim(direction);
        foreach(var player in players) if(player.HasAnimation("Attack")) {player.Stop();player.Play("Attack");}
    }
    public void Aim(Vector3 direction)
    {
        if(aim==null || direction.X*direction.X+direction.Z*direction.Z<=.000001f)return;
        // Convert world heading to the aim node parent's local space.
        var horizontal=new Vector3(direction.X,0,direction.Z);
        var local=aim.GetParent() is Node3D parent?parent.GlobalTransform.Basis.Inverse()*horizontal:horizontal;
        if(local.X*local.X+local.Z*local.Z>.000001f)
            aim.Rotation=new Vector3(restRotation.X,Mathf.Atan2(-local.X,-local.Z),restRotation.Z);
    }
    // Native smoke verifies actual stationary mesh transforms, not only root.
    public bool VerifyStationaryAim()
    {
        if(aim==null || aim==Pivot || !Pivot.IsAncestorOf(aim))return false;
        var fixedMeshes=new List<MeshInstance3D>();var movingMeshes=new List<MeshInstance3D>();
        void Collect(Node node)
        {
            if(node is MeshInstance3D mesh)
            {
                if(aim.IsAncestorOf(mesh))movingMeshes.Add(mesh);
                else fixedMeshes.Add(mesh);
            }
            foreach(Node child in node.GetChildren())Collect(child);
        }
        Collect(Pivot);
        if(fixedMeshes.Count==0 || movingMeshes.Count==0)return false;
        var fixedBefore=fixedMeshes.Select(x=>x.GlobalTransform).ToArray();
        var rootBefore=Pivot.GlobalTransform;
        var saved=aim.Rotation;
        try
        {
            Aim(Vector3.Forward);
            var first=movingMeshes.Select(x=>x.GlobalTransform).ToArray();
            Aim(Vector3.Right);
            var second=movingMeshes.Select(x=>x.GlobalTransform).ToArray();
            return Pivot.GlobalTransform==rootBefore &&
                fixedMeshes.Select(x=>x.GlobalTransform).SequenceEqual(fixedBefore) &&
                !first.SequenceEqual(second);
        }
        finally{aim.Rotation=saved;}
    }
    public void Speed(float value)
    {foreach(var player in players) player.SpeedScale=value;}
}
