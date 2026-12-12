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
    private static readonly Dictionary<Texture2D,Texture2D> fixedBuildIcons=new();
    public static void SetFixedBuildIcon(Button button,Texture2D source)
    {
        if(!fixedBuildIcons.TryGetValue(source,out var icon))
        {
            using var image=source.GetImage();
            if(image==null || image.IsEmpty())return;
            if(image.IsCompressed() && image.Decompress()!=Error.Ok)return;
            image.Resize(24,24,Image.Interpolation.Lanczos);
            icon=ImageTexture.CreateFromImage(image);
            fixedBuildIcons[source]=icon;
        }
        button.Icon=icon;
        button.ExpandIcon=false;
        button.IconAlignment=HorizontalAlignment.Left;
    }
    public static void SetIcon(Button button,string group,string id)
    {
        if(Icon(group,id) is Texture2D icon)
        {
            button.Icon=icon;button.ExpandIcon=true;
            button.AddThemeConstantOverride("icon_max_width",32);
        }
    }
    private static readonly HashSet<string> environmentFitLogged=new(),settlementFitLogged=new(),foundationFitLogged=new();
    private static IEnumerable<Node> Walk(Node root)
    {
        yield return root;
        // Avoid temporary native-backed GetChildren arrays for every visited
        // model node. These traversals do not mutate the child list.
        for(int i=0,count=root.GetChildCount();i<count;i++)
            foreach(var item in Walk(root.GetChild(i)))yield return item;
    }
    // Node.Name returns a temporary native-backed StringName wrapper.
    // Release it synchronously after comparison, not on the GC finalizer.
    private static bool HasName(Node node,string expected)
    {
        using var name=node.Name;
        return name.ToString()==expected;
    }
    internal static bool Bounds(Node node,Transform3D parent,ref Vector3 lo,ref Vector3 hi)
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
        for(int i=0,count=node.GetChildCount();i<count;i++)
            found|=Bounds(node.GetChild(i),transform,ref lo,ref hi);
        return found;
    }
    // Rest-pose horizontal envelope: fixed mesh corners plus the full
    // yaw circle of the weapon attachment. Horizontal scale remains uniform.
    private static Transform3D ModelTransform(Node node,Node3D model)
    {
        var local=node is Node3D spatial?spatial.Transform:Transform3D.Identity;
        return node==model?local:ModelTransform(node.GetParent(),model)*local;
    }
    private static (Vector3 Scale,float Sweep) TowerFit(Node3D model,Vector3 lo,Vector3 hi,float width,float height)
    {
        var size=hi-lo;var center=(lo+hi)*.5f;
        var aim=Walk(model).OfType<Node3D>().FirstOrDefault(n=>n!=model && HasName(n,"aim_pivot"));
        float sweep=Math.Max(size.X,size.Z);
        if(aim!=null)
        {
            var origin=ModelTransform(aim,model).Origin;
            float radius=0;
            foreach(var mesh in Walk(model).OfType<MeshInstance3D>())
            {
                if(mesh.Mesh==null || !aim.IsAncestorOf(mesh))continue;
                var transform=ModelTransform(mesh,model);var box=mesh.GetAabb();
                for(int i=0;i<8;i++)
                {
                    var p=transform*(box.Position+new Vector3((i&1)!=0?box.Size.X:0,(i&2)!=0?box.Size.Y:0,(i&4)!=0?box.Size.Z:0));
                    radius=Math.Max(radius,new Vector2(p.X-origin.X,p.Z-origin.Z).Length());
                }
            }
            sweep=Math.Max(sweep,2*(radius+Math.Max(Math.Abs(origin.X-center.X),Math.Abs(origin.Z-center.Z))));
        }
        float f=Math.Min(width/sweep,height/size.Y);
        // Provisional height emphasis; yaw is unaffected by equal X/Z scale.
        float vertical=Math.Min(f*1.2f,height/size.Y);
        return (new Vector3(f,vertical,f),sweep*f);
    }
    // Presentation dimensions only; simulation geometry remains authoritative.
    internal static float EnemyVisualSize(string id,bool boss=false,bool mini=false)=>id switch
    {
        "scout"=>.72f,"guard"=>1.00f,"winged-scout"=>.74f,"swift-flier"=>.68f,
        "mini-guardian"=>1.28f,"final-guardian"=>1.55f,
        _=>mini?1.28f:boss?1.55f:.72f
    };
    private static Vector3 EnemyFitDimensions(Vector3 size,float nominal,bool flying)
    {
        float width=flying?nominal*2.4f:nominal;
        float f=Math.Min(width/Math.Max(size.X,size.Z),nominal/size.Y);
        return size*f;
    }
    // Presentation trial: keep horizontal fit; selectively emphasize
    // low building profiles. Do not alter gameplay or authored hierarchy.
    private static float SettlementHeight(string id,float fitted,float cap)
    {
        float target=id switch
        {
            "lumber" or "quarry" or "copper-mine" or "iron-mine" or "coal-mine"=>1.10f,
            "raw-warehouse" or "crafted-warehouse" or "workshop"=>1.15f,
            "stone-processing-plant" or "smelter" or "oil-refinery" or "manufacturing-plant"=>1.30f,
            "oil-pump"=>1.20f,"liquid-storage-tank"=>1.05f,
            "basic-generator" or "oil-power-plant"=>1.30f,"solar-panel-station"=>.80f,
            "tower-research" or "commanders"=>2.20f,
            _=>fitted
        };
        return Math.Min(cap,Math.Min(fitted*1.30f,Math.Max(fitted,target)));
    }
    // Conservative upper-structure proxy, not exact visible surface area:
    // ignore mesh AABBs wholly in the bottom 18% of the model.
    private static Vector2 UpperBodyExtent(Node3D model,Vector3 lo,Vector3 hi)
    {
        float cutoff=lo.Y+(hi.Y-lo.Y)*.18f;
        var low=new Vector2(float.PositiveInfinity,float.PositiveInfinity);
        var high=new Vector2(float.NegativeInfinity,float.NegativeInfinity);
        foreach(var mesh in Walk(model).OfType<MeshInstance3D>())
        {
            if(mesh.Mesh==null)continue;
            var t=ModelTransform(mesh,model);var a=mesh.GetAabb();
            var mlo=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);
            var mhi=new Vector3(float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity);
            for(int i=0;i<8;i++)
            {
                var p=t*(a.Position+new Vector3((i&1)!=0?a.Size.X:0,(i&2)!=0?a.Size.Y:0,(i&4)!=0?a.Size.Z:0));
                mlo=mlo.Min(p);mhi=mhi.Max(p);
            }
            if(mhi.Y<=cutoff)continue;
            low=low.Min(new Vector2(mlo.X,mlo.Z));
            high=high.Max(new Vector2(mhi.X,mhi.Z));
        }
        return low.IsFinite() && high.IsFinite()?high-low:Vector2.Zero;
    }
    // Visual-only foundation recess for the settlement. Only consider a
    // broad, shallow mesh touching the original lowest plane; never infer
    // a base from a narrow support or from the complete building bounds.
    private static float FoundationThickness(Node3D model,Vector3 lo,Vector3 hi)
    {
        var size=hi-lo;
        float thickness=0f;
        foreach(var mesh in Walk(model).OfType<MeshInstance3D>())
        {
            if(mesh.Mesh==null)continue;
            var transform=ModelTransform(mesh,model);
            var box=mesh.GetAabb();
            var low=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);
            var high=new Vector3(float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity);
            for(int i=0;i<8;i++)
            {
                var point=transform*(box.Position+new Vector3((i&1)!=0?box.Size.X:0,(i&2)!=0?box.Size.Y:0,(i&4)!=0?box.Size.Z:0));
                low=low.Min(point);high=high.Max(point);
            }
            var extent=high-low;
            if(low.Y<=lo.Y+size.Y*.02f && extent.Y>=size.Y*.04f && extent.Y<=size.Y*.30f &&
                extent.X>=size.X*.70f && extent.Z>=size.Z*.70f)
                thickness=Math.Max(thickness,extent.Y);
        }
        return thickness;
    }
    private static float FoundationRecess(float fittedThickness)
    {
        // Ground top is -.03 in the current settlement. At most .06 is
        // hidden below it, and at least 70% of a qualifying plinth remains.
        return fittedThickness>0?Math.Min(.09f,.03f+fittedThickness*.30f):0f;
    }
    private const string ScoutPreviewPath="res://p11_playtest/scout.glb";
    private static PackedScene? scoutPreviewScene;
    private static bool scoutPreviewChecked;
    private static bool scoutPreviewReported;
    public static bool ScoutPreviewAvailable=>LoadScoutPreview()!=null;
    public const float ScoutPreviewPace=.5f;
    public const float ScoutPreviewSize=1.25f;
    private static PackedScene? LoadScoutPreview()
    {
        if(!scoutPreviewChecked)
        {
            scoutPreviewChecked=true;
            if(ResourceLoader.Exists(ScoutPreviewPath)) scoutPreviewScene=GD.Load<PackedScene>(ScoutPreviewPath);
        }
        return scoutPreviewScene;
    }
    public static P0Visual? Attach(Node3D parent,string group,string id,Vector3 position,float width,float height,float depth=0,float yaw=0,bool expansion=false,bool emphasizeHeight=false,bool recessFoundation=false)
    {
        if(!expansion && group=="enemy" && id=="scout")
        {
            if(LoadScoutPreview() is PackedScene candidate)
            {
                var preview=AttachCore(parent,group,id,position,ScoutPreviewSize,ScoutPreviewSize,depth,yaw,expansion,emphasizeHeight,recessFoundation,candidate);
                if(preview!=null)
                {
                    if(!scoutPreviewReported){scoutPreviewReported=true;GD.Print("P11_SCOUT_PLAYTEST_ATTACHED candidate=visual-gait preview_only=true");}
                    return preview;
                }
                // Invalid overlay must not remove the normal enemy artwork.
                scoutPreviewScene=null;
            }
        }
        return AttachCore(parent,group,id,position,width,height,depth,yaw,expansion,emphasizeHeight,recessFoundation,null);
    }
    private static P0Visual? AttachCore(Node3D parent,string group,string id,Vector3 position,float width,float height,float depth,float yaw,bool expansion,bool emphasizeHeight,bool recessFoundation,PackedScene? scoutPreview)
    {
        string key=group+"/"+id;
        Node3D? model=null;Node3D? pivot=null;
        try
        {
            if((scoutPreview??(expansion?ExpansionArt.Scene(group,id):Scene(group,id))) is not PackedScene scene)
            {if(!expansion)Miss(key);return null;}
            model=scene.Instantiate<Node3D>();
            if(scoutPreview!=null)
            {
                var animated=Walk(model).OfType<AnimationPlayer>().ToArray();
                if(animated.Length!=1 || !animated[0].HasAnimation("Move") ||
                    Walk(model).OfType<Skeleton3D>().Count()!=1 || !Walk(model).OfType<MeshInstance3D>().Any(m=>m.Skin!=null))
                    throw new FormatException("Invalid Scout preview rig or clips");
                // Local candidate only. Ensure authored loops repeat in the real game.
                animated[0].GetAnimation("Move").LoopMode=Animation.LoopModeEnum.Linear;
            }
            var lo=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);
            var hi=new Vector3(float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity);
            if(!Bounds(model,Transform3D.Identity,ref lo,ref hi)) throw new FormatException("No mesh");
            var size=hi-lo;
            if(size.X<=.0001f || size.Y<=.0001f || size.Z<=.0001f) throw new FormatException("Empty bounds");
            Vector3 scale;
            if(depth>0) scale=new Vector3(width/size.X,height/size.Y,depth/size.Z);
            else if(group=="tower") scale=TowerFit(model,lo,hi,width,height).Scale;
            else {float f=Math.Min(width/Math.Max(size.X,size.Z),height/size.Y);scale=new Vector3(f,emphasizeHeight?Math.Min(f*1.15f,height/size.Y):f,f);}
            if(group=="settlement" && depth<=0)
            {
                float before=size.Y*scale.Y;
                float after=SettlementHeight(id,before,height);
                scale.Y=after/size.Y;
                if(settlementFitLogged.Add(id+":"+width))
                {
                    var body=UpperBodyExtent(model,lo,hi);
                    float bodyX=body.X/size.X,bodyZ=body.Y/size.Z;
                    bool review=Math.Min(bodyX,bodyZ)<.70f;
                    GD.Print($"STRUCTURE_FIT_OK {id} before={before:F3} after={after:F3} body_x={bodyX:F3} body_z={bodyZ:F3} source_review={review}");
                }
            }
            // Authored settlement façades point along Blender +Y, imported
            // as Godot -Z. The fixed settlement/expedition cameras see +Z.
            // Rotate only the fitted art pivot; grid roots remain unchanged.
            pivot=new Node3D {Position=position,Rotation=new Vector3(0,group=="settlement"?Mathf.Pi:yaw,0)};
            if(group=="settlement")
            {
                BuildingFacingChecks++;
                if((-pivot.Transform.Basis.Z).Dot(Vector3.Back)<.999f) BuildingFacingFailures++;
            }
            float recess=0f;
            if(group=="settlement" && recessFoundation)
            {
                float thickness=FoundationThickness(model,lo,hi)*scale.Y;
                recess=FoundationRecess(thickness);
                if(foundationFitLogged.Add(id))
                    GD.Print($"FOUNDATION_FIT {id} thickness={thickness:F3} recess={recess:F3}");
            }
            var fit=new Node3D {Scale=scale,Position=new Vector3(-(lo.X+hi.X)*.5f*scale.X,-lo.Y*scale.Y-recess,-(lo.Z+hi.Z)*.5f*scale.Z)};
            pivot.AddChild(fit);fit.AddChild(model);parent.AddChild(pivot);
            // Only the weapon attachment may turn. Never fall back to yawing
            // the imported tower root when an authored aim socket is missing.
            var aim=group=="tower"?Walk(model).OfType<Node3D>()
                .FirstOrDefault(n=>n!=model && HasName(n,"aim_pivot")):null;
            if(group=="tower" && aim==null) GD.PushWarning("P0_ART missing aim_pivot "+key+"; tower remains stationary");
            var muzzle=aim==null?null:Walk(aim).OfType<Node3D>().FirstOrDefault(n=>HasName(n,"muzzle_01"));
            var visual=new P0Visual(pivot,Walk(model).OfType<AnimationPlayer>().ToArray(),aim,group=="enemy",size.Y*scale.Y-recess,muzzle,scoutPreview!=null?3f:1f);
            if(group=="settlement")
            {
                var fitted=size*scale;
                if(!fitted.IsFinite() || fitted.X>width+.0001f || fitted.Z>width+.0001f || fitted.Y>height+.0001f)
                    throw new FormatException("Structure fit exceeds dimensions "+id);
                GD.Print($"SETTLEMENT_FIT {id} width={fitted.X:F3} depth={fitted.Z:F3} height={fitted.Y:F3}");
            }
            if(group=="tower") GD.Print($"TOWER_FIT {id} width={size.X*scale.X:F3} depth={size.Z*scale.Z:F3} height={size.Y*scale.Y:F3}");
            if(group=="enemy") GD.Print($"ENEMY_FIT {id} width={size.X*scale.X:F3} depth={size.Z*scale.Z:F3} height={size.Y*scale.Y:F3}");
            if(group=="environment")
            {
                var fitted=size*scale;
                if(!fitted.IsFinite() || fitted.X>width+.0001f || fitted.Y>height+.0001f || fitted.Z>(depth>0?depth:width)+.0001f)
                    throw new FormatException("Environment fit exceeds dimensions "+id);
                if(environmentFitLogged.Add(id))
                    GD.Print($"ENVIRONMENT_FIT_OK {id} width={fitted.X:F3} depth={fitted.Z:F3} height={fitted.Y:F3}");
            }
            visual.State(group=="enemy"?"Move":"Idle");
            if(!expansion){attached.Add(key);AttachedCount++;}
            return visual;
        }
        catch(Exception ex)
        {
            GD.PushWarning("P0_ART "+key+": "+ex.Message);
            if(pivot!=null) pivot.QueueFree();else if(model!=null) model.Free();
            if(!expansion && scoutPreview==null)Miss(key);return null;
        }
    }
    private static bool VerifyStructureFitRoster()
    {
        string[] p0={"hq","tower-research","commanders","lumber","quarry","copper-mine","iron-mine","raw-warehouse","crafted-warehouse","workshop"};
        string[] expansion={"coal-mine","oil-pump","liquid-storage-tank","stone-processing-plant","smelter","oil-refinery","manufacturing-plant","basic-generator","oil-power-plant","solar-panel-station","hq-t2","hq-t3","hq-t4"};
        int recessed=0;
        foreach(var id in p0.Concat(expansion))
        {
            bool proposed=expansion.Contains(id);
            var scene=proposed?ExpansionArt.Scene("settlement",id):Scene("settlement",id);
            if(scene==null)return false;
            var node=scene.Instantiate<Node3D>();
            try
            {
                var lo=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);
                var hi=new Vector3(float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity);
                if(!Bounds(node,Transform3D.Identity,ref lo,ref hi))return false;
                var size=hi-lo;
                if(!size.IsFinite() || Math.Min(size.X,Math.Min(size.Y,size.Z))<=.0001f)return false;
                bool landmark=id is "hq" or "tower-research" or "commanders" or "hq-t2" or "hq-t3" or "hq-t4";
                float width=landmark?1.98f:.98f,cap=landmark?2.8f:1.75f;
                float scale=Math.Min(width/Math.Max(size.X,size.Z),cap/size.Y);
                float before=size.Y*scale,after=SettlementHeight(id,before,cap);
                var body=UpperBodyExtent(node,lo,hi);
                float bodyX=body.X/size.X,bodyZ=body.Y/size.Z;
                bool review=Math.Min(bodyX,bodyZ)<.70f;
                bool ok=body.IsFinite() && bodyX>=0 && bodyZ>=0 && bodyX<=1.0001f && bodyZ<=1.0001f &&
                    after>=before-.0001f && after<=Math.Min(cap,before*1.30f)+.0001f &&
                    size.X*scale<=width+.0001f && size.Z*scale<=width+.0001f;
                float thickness=FoundationThickness(node,lo,hi)*after/size.Y;
                float recess=FoundationRecess(thickness);
                ok &= float.IsFinite(recess) && recess>=0 && recess<=.0901f &&
                    Math.Max(0,recess-.03f)<=thickness*.30f+.0001f &&
                    after-recess>0;
                if(recess>0)recessed++;
                GD.Print($"FOUNDATION_VERIFY {id} thickness={thickness:F3} recess={recess:F3} ok={ok}");
                GD.Print($"STRUCTURE_FIT_VERIFY {id} before={before:F3} after={after:F3} body_x={bodyX:F3} body_z={bodyZ:F3} source_review={review} ok={ok}");
                if(!ok)return false;
            }
            finally{node.Free();}
        }
        GD.Print($"FOUNDATION_AUDIT models=23 recessed={recessed}");
        return recessed>0;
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
            if(parts[0]=="tower")
            {
                var lo=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);
                var hi=new Vector3(float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity);
                if(!Bounds(node,Transform3D.Identity,ref lo,ref hi))ok=false;
                else
                {
                    var fit=TowerFit(node,lo,hi,1.1f,1.9f);
                    var size=hi-lo;
                    ok &= fit.Sweep<=1.1001f && size.Y*fit.Scale.Y<=1.9001f && fit.Scale.X>0 && fit.Scale.Y>0 && fit.Scale.X==fit.Scale.Z;
                    var socketAim=Walk(node).OfType<Node3D>().FirstOrDefault(n=>HasName(n,"aim_pivot"));
                    var socket=socketAim==null?null:Walk(socketAim).OfType<Node3D>().FirstOrDefault(n=>HasName(n,"muzzle_01"));
                    bool socketOk=socket!=null && socketAim!=null && socketAim.IsAncestorOf(socket) && ModelTransform(socket,node).Origin.IsFinite();
                    ok &= socketOk;
                    GD.Print($"MUZZLE_SOCKET_VERIFY {parts[1]} ok={socketOk}");
                    GD.Print($"TOWER_FIT_VERIFY {parts[1]} sweep={fit.Sweep:F3} height={size.Y*fit.Scale.Y:F3} ok={ok}");
                }
            }
            if(parts[0]=="enemy")
            {
                var lo=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);
                var hi=new Vector3(float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity);
                if(!Bounds(node,Transform3D.Identity,ref lo,ref hi))ok=false;
                else
                {
                    float nominal=EnemyVisualSize(parts[1]);
                    bool flying=parts[1] is "winged-scout" or "swift-flier";
                    var dimensions=EnemyFitDimensions(hi-lo,nominal,flying);
                    ok &= dimensions.IsFinite() && dimensions.X>0 && dimensions.Y>0 && dimensions.Z>0 &&
                        Math.Max(dimensions.X,dimensions.Z)<=nominal*(flying?2.4f:1f)+.0001f && dimensions.Y<=nominal+.0001f;
                    GD.Print($"ENEMY_FIT_VERIFY {parts[1]} width={dimensions.X:F3} depth={dimensions.Z:F3} height={dimensions.Y:F3} ok={ok}");
                }
            }
            node.Free();if(!ok){GD.PushError("P0_ART clip, mesh or fit invalid "+pair.Key);return false;}
        }
        if(!VerifyStructureFitRoster()) { GD.PushError("Structure fit roster invalid");return false; }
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
    public float FittedHeight {get;}
    internal bool AuthoredFacility {get;}
    private readonly AnimationPlayer[] players;
    private readonly Node3D? aim;
    private readonly Node3D? muzzle;
    public Vector3? MuzzleWorldPosition=>muzzle!=null && GodotObject.IsInstanceValid(muzzle) && muzzle.IsInsideTree() && muzzle.GlobalPosition.IsFinite()?muzzle.GlobalPosition:null;
    private readonly Vector3 restRotation;
    private string state="Idle";
    private readonly float cadence;
    public P0Visual(Node3D pivot,AnimationPlayer[] players,Node3D? aimNode=null,bool rotateWhole=false,float fittedHeight=0,Node3D? muzzleNode=null,float moveCadence=1f,bool authoredFacility=false)
    {
        AuthoredFacility=authoredFacility;
        Pivot=pivot;FittedHeight=fittedHeight;cadence=moveCadence;this.players=players;aim=rotateWhole?pivot:aimNode;muzzle=muzzleNode;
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
            for(int i=0,count=node.GetChildCount();i<count;i++)Collect(node.GetChild(i));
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
    {foreach(var player in players) player.SpeedScale=value*cadence;}
}
