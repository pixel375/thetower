using Godot;
using Tower.Core;
using System;

namespace Tower.Game;

/// <summary>Presentation only: actual applied upgrade tier, not eligibility.</summary>
internal static class TierStars
{
    public static int TowerTier(TowerTiers tiers)=>Math.Max(tiers.At(0),Math.Max(tiers.At(1),tiers.At(2)));
    public static Label3D Create(Node3D parent,float height,int tier)
    {
        var label=new Label3D
        {
            Position=new Vector3(0,height,0),Billboard=BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize=32,OutlineSize=7,PixelSize=.0065f,
            Modulate=new Color("#ffda75"),OutlineModulate=new Color("#29241c")
        };
        parent.AddChild(label);Update(label,tier);return label;
    }
    public static void Update(Label3D label,int tier)
    {
        if(tier<0 || tier>5)throw new ArgumentOutOfRangeException(nameof(tier));
        label.Text=new string('★',tier);label.Visible=tier>0;
    }
}
