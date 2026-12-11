using Godot;
using System.Collections.Generic;
using System.Linq;

namespace Tower.Game;

/// <summary>Opt-in private inventory test. No release files or player state.</summary>
internal sealed class ResourceIconQa
{
    internal static readonly string[] Expected={"copper","iron","coal","oil","copper-ingot","iron-ingot","copper-wire","iron-plate","wood","stone","plank","gears","refined-fuel","gold","processed-stone"};
    private readonly Dictionary<string,Texture2D> art=new();
    internal bool Enabled => art.Count != 0;
    internal int LoadedCount => art.Count;
    internal Texture2D? Find(string id) => art.TryGetValue(id,out var texture)?texture:null;
    internal ResourceIconQa()
    {
        var root=LocalUiArtPack.Root("resources","TOWER_RESOURCE_UI_QA_ROOT");
        foreach(var id in Expected)
        {
            var icon=LocalUiArtPack.Load(root,"resources",id);
            if(icon!=null)art[id]=icon;
        }
    }

    internal TextureRect AddSlot(HBoxContainer row,string id,int size=24)
    {
        art.TryGetValue(id,out var image);
        var slot=new TextureRect{
            Name="MaterialArt",
            Texture=image,
            CustomMinimumSize=new Vector2(size,size),
            FocusMode=Control.FocusModeEnum.None,
            MouseFilter=Control.MouseFilterEnum.Ignore,
            ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered
        };
        row.AddChild(slot);
        return slot;
    }
}
