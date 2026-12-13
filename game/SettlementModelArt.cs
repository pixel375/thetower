using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using Godot;

namespace Tower.Game;

/// <summary>Optional authored settlement models with embedded geometry and textures.</summary>
internal static class SettlementModelArt
{
    internal const float Width=1.98f;
    internal const float Height=2.8f;
    internal const float Ground=-.029f;
    private const int MaxModelSize=40*1024*1024;

    internal const float FacilityWidth=.98f;
    internal const float FacilityHeight=1.75f;
    internal static readonly string[] LaterHeadquartersIds=["hq-t2","hq-t3","hq-t4"];
    private static readonly Lazy<bool> hasHeadquartersStages=new(()=>Array.Exists(LaterHeadquartersIds,HasPack));
    internal static bool HasHeadquartersStages=>hasHeadquartersStages.Value;
    internal static string HeadquartersId(int tier)=>tier==1?"hq":LaterHeadquartersIds[tier-2];

    internal static readonly string[] LandmarkIds=["hq","tower-research","commanders"];
    internal static readonly string[] FacilityIds=["lumber","quarry","copper-mine",Tower.Core.SettlementManufacturing.WorkshopId,
        "iron-mine",Tower.Core.SettlementManufacturing.SmelterId,Tower.Core.ExtractionDefinition.BasicGeneratorId,"raw-warehouse",
        "oil-pump",Tower.Core.SettlementManufacturing.RefineryId,"liquid-storage-tank",Tower.Core.ExtractionDefinition.OilGeneratorId];

    private sealed record Entry(string Stem,float Width,float Height);
    // Authored GLBs are Y-up with their principal view along +Z.
    private static readonly Dictionary<string,Entry> entries=new()
    {
        ["hq"]=new("LandmarkHQ1",Width,Height),
        ["hq-t2"]=new("LandmarkHQ2",Width,Height),
        ["hq-t3"]=new("LandmarkHQ3",Width,Height),
        ["hq-t4"]=new("LandmarkHQ4",Width,Height),
        ["tower-research"]=new("LandmarkResearch1",Width,Height),
        ["commanders"]=new("LandmarkCommand1",Width,Height),
        ["lumber"]=new("ProductionLumberHarvester",FacilityWidth,FacilityHeight),
        ["quarry"]=new("ProductionStoneMine",FacilityWidth,FacilityHeight),
        ["copper-mine"]=new("ProductionCopperMine",FacilityWidth,FacilityHeight),
        [Tower.Core.SettlementManufacturing.WorkshopId]=new("ProductionLumberMill",FacilityWidth,FacilityHeight),
        ["iron-mine"]=new("ProductionIronMine",FacilityWidth,FacilityHeight),
        [Tower.Core.SettlementManufacturing.SmelterId]=new("ProductionSmelter",FacilityWidth,FacilityHeight),
        [Tower.Core.ExtractionDefinition.BasicGeneratorId]=new("ProductionBasicGenerator",FacilityWidth,FacilityHeight),
        ["raw-warehouse"]=new("ProductionRawMaterialsWarehouse",FacilityWidth,FacilityHeight),
        ["oil-pump"]=new("ProductionOilPump",FacilityWidth,FacilityHeight),
        [Tower.Core.SettlementManufacturing.RefineryId]=new("ProductionOilRefinery",FacilityWidth,FacilityHeight),
        ["liquid-storage-tank"]=new("ProductionLiquidStorageTank",FacilityWidth,FacilityHeight),
        [Tower.Core.ExtractionDefinition.OilGeneratorId]=new("ProductionOilPowerPlant",FacilityWidth,FacilityHeight)
    };

    private sealed record Visual(PackedScene Scene,float Scale,Vector3 Offset,float FittedHeight,Vector2 ContactSize,bool IsOverride);
    private static readonly Dictionary<string,Visual?> cache=new();

    internal static string PackName(string id)=>entries[id].Stem+".towerpack";
    internal static string PackPath(string id)=>"res://art/packs/"+PackName(id);
    internal static bool HasPack(string id)=>Godot.FileAccess.FileExists(PackPath(id));
    internal static bool HasMovingPump=>GetVisual(OilProductionStatus.Pump)?.IsOverride==true;
    internal static bool Usable(string id)=>entries.ContainsKey(id) && GetVisual(id)!=null;

    internal static Node3D? Attach(Node3D parent,string id,Vector3 position)
        => GetVisual(id) is {} visual?Attach(parent,position,visual):null;

    internal static P0Visual? AttachFacility(Node3D parent,string id)
        => Array.IndexOf(FacilityIds,id)>=0 && GetVisual(id) is {} visual
            ?new P0Visual(Attach(parent,Vector3.Zero,visual),[],fittedHeight:visual.FittedHeight,authoredFacility:true):null;

    private static Node3D Attach(Node3D parent,Vector3 position,Visual visual)
    {
        var pivot=new Node3D{Name="Authored building",Position=position};
        var fit=new Node3D{Position=visual.Offset,Scale=Vector3.One*visual.Scale};
        pivot.AddChild(fit);
        fit.AddChild(visual.Scene.Instantiate<Node3D>());
        parent.AddChild(pivot);

        // Keep this visual treatment separate from the fitted model bounds.
        var footing=SettlementScenery.Contact(visual.ContactSize.X,visual.ContactSize.Y);
        footing.Name="Footing ground contact";
        footing.Position+=position;
        parent.AddChild(footing);
        return pivot;
    }

    private static Visual? GetVisual(string id)
    {
        if(!cache.TryGetValue(id,out var visual))
            cache[id]=visual=ReadVisual(id);
        return visual;
    }

    private static Visual? ReadVisual(string id)
    {
        if(id==OilProductionStatus.Pump && ReadPumpOverride() is {} replacement)return replacement;
        if(!HasPack(id))return null;
        try
        {
            using var file=Godot.FileAccess.Open(PackPath(id),Godot.FileAccess.ModeFlags.Read);
            if(file==null || file.GetLength() is <64 or >MaxModelSize)
                return Reject("invalid archive size");
            using var buffer=new MemoryStream(file.GetBuffer((long)file.GetLength()),writable:false);
            using var zip=new ZipArchive(buffer,ZipArchiveMode.Read);
            if(zip.Entries.Count!=1 || zip.GetEntry("model.glb") is not {} entry ||
                entry.Length is <32 or >MaxModelSize)
                return Reject("invalid model entry");

            var glb=new byte[(int)entry.Length];
            using(var stream=entry.Open())stream.ReadExactly(glb);
            return ImportVisual(id,glb,isOverride:false)??Reject("invalid embedded model");
        }
        catch(InvalidDataException) { return Reject("malformed archive"); }
        catch(IOException) { return Reject("unreadable archive"); }
        catch(JsonException) { return Reject("malformed glTF descriptor"); }

        Visual? Reject(string reason)
        {
            GD.PushWarning($"Settlement model {id} fell back: {reason}.");
            return null;
        }
    }

    private static Visual? ReadPumpOverride()
    {
        string directory=OS.GetEnvironment("TOWER_SETTLEMENT_GLB_DIR");
        if(!Path.IsPathFullyQualified(directory))return null;
        string path=Path.Combine(directory,"ProductionOilPump.glb");
        if(!File.Exists(path))return null;
        try
        {
            using var file=File.OpenRead(path);
            if(file.Length is >=32 and <=MaxModelSize)
            {
                var glb=new byte[(int)file.Length];
                file.ReadExactly(glb);
                if(ImportVisual(OilProductionStatus.Pump,glb,isOverride:true) is {} visual)return visual;
            }
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException)
        {
            GD.PushWarning("Could not read the local Oil Pump GLB. Using the reviewed pump.");
            return null;
        }
        GD.PushWarning("Local Oil Pump GLB needs embedded geometry and one usable OilPumpBeamPivot. Using the reviewed pump.");
        return null;
    }

    private static Visual? ImportVisual(string id,byte[] glb,bool isOverride)
    {
        if(!HasEmbeddedGeometry(glb))return null;
        var timer=System.Diagnostics.Stopwatch.StartNew();
        var envelope=entries[id];
        using var document=new GltfDocument();
        using var state=new GltfState{HandleBinaryImageMode=GltfState.HandleBinaryImageModeEnum.EmbedAsUncompressed};
        if(document.AppendFromBuffer(glb,"",state)!=Error.Ok || document.GenerateScene(state) is not Node3D model)
            return null;
        var root=new Node3D{Name="Settlement model"};
        try
        {
            root.AddChild(model);
            if(isOverride)
            {
                KeepVisualNodes(root);
                if(OilProductionStatus.FindBeam(root)==null)return null;
            }
            OwnDescendants(model,root);
            var lo=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);
            var hi=new Vector3(float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity);
            if(!P0Art.Bounds(root,Transform3D.Identity,ref lo,ref hi))return null;
            var size=hi-lo;
            if(!size.IsFinite() || Mathf.Min(size.X,Mathf.Min(size.Y,size.Z))<=.0001f)return null;
            float scale=Mathf.Min(envelope.Width/Mathf.Max(size.X,size.Z),envelope.Height/size.Y);
            var offset=new Vector3(-(lo.X+hi.X)*.5f*scale,Ground-lo.Y*scale,-(lo.Z+hi.Z)*.5f*scale);
            var packed=new PackedScene();
            if(packed.Pack(root)!=Error.Ok)return null;
            var fitted=size*scale;
            string source=isOverride?"override":"reviewed";
            GD.Print($"TOWER_SETTLEMENT_MODEL_LOADED {id} packed={PackName(id)} width={fitted.X:F3} depth={fitted.Z:F3} height={fitted.Y:F3} ms={timer.Elapsed.TotalMilliseconds:F1} source={source}");
            float limit=envelope.Width+.008f;
            var contactSize=new Vector2(Mathf.Min(limit,fitted.X*.92f+.11f),Mathf.Min(limit,fitted.Z*.92f+.11f));
            return new Visual(packed,scale,offset,fitted.Y+Ground,contactSize,isOverride);
        }
        finally { root.Free(); }
    }

    private static void KeepVisualNodes(Node parent)
    {
        for(int i=parent.GetChildCount()-1;i>=0;i--)
        {
            var child=parent.GetChild(i);
            if(child.GetType()==typeof(Node3D) || child is MeshInstance3D)
                KeepVisualNodes(child);
            else
                child.Free();
        }
    }

    private static void OwnDescendants(Node node,Node root)
    {
        node.Owner=root;
        for(int i=0;i<node.GetChildCount();i++)
            OwnDescendants(node.GetChild(i),root);
    }

    private static bool HasEmbeddedGeometry(byte[] bytes)
    {
        if(!bytes.AsSpan(0,4).SequenceEqual("glTF"u8) ||
            BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(4,4))!=2 ||
            BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(8,4))!=bytes.Length)
            return false;
        uint length=BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(12,4));
        if(length==0 || length>1024*1024 || length>bytes.Length-20 ||
            !bytes.AsSpan(16,4).SequenceEqual("JSON"u8))
            return false;
        using var json=JsonDocument.Parse(bytes.AsMemory(20,(int)length));
        var root=json.RootElement;
        if(root.ValueKind!=JsonValueKind.Object || !root.TryGetProperty("meshes",out var meshes) ||
            meshes.ValueKind!=JsonValueKind.Array || meshes.GetArrayLength()==0)
            return false;
        return Embedded("buffers") && Embedded("images");

        bool Embedded(string key)
        {
            if(!root.TryGetProperty(key,out var rows))return true;
            if(rows.ValueKind!=JsonValueKind.Array)return false;
            foreach(var row in rows.EnumerateArray())
                if(row.ValueKind!=JsonValueKind.Object || row.TryGetProperty("uri",out _))return false;
            return true;
        }
    }
}
