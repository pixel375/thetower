using Godot;
using System.Linq;
using Tower.Core;

namespace Tower.Game;

internal sealed class ExpeditionRewardArtQa
{
    private readonly TextureRect[] icons;
    private readonly HBoxContainer strip;
    private ExpeditionRewardArtQa(TextureRect[] icons,HBoxContainer strip)
    {this.icons=icons;this.strip=strip;}

    internal static ExpeditionRewardArtQa? Attach(VBoxContainer rows,Label total)
    {
        var root=LocalUiArtPack.Root("rewards","TOWER_REWARD_UI_QA_ROOT");
        var ids=new[]{"coin","key","gem"};
        var textures=ids.Select(id=>LocalUiArtPack.Load(root,"rewards",id)).ToArray();
        if(textures.All(icon=>icon==null))return null;
        var strip=new HBoxContainer{MouseFilter=Control.MouseFilterEnum.Ignore};
        strip.AddThemeConstantOverride("separation",4);
        var line=new HBoxContainer{MouseFilter=Control.MouseFilterEnum.Ignore,Alignment=BoxContainer.AlignmentMode.Center};
        line.AddThemeConstantOverride("separation",10);
        int index=total.GetIndex();rows.AddChild(line);rows.MoveChild(line,index);
        // Keep the actual localized Label and its pre-existing text and wrap behavior.
        line.AddChild(strip);
        total.Reparent(line,false);
        total.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        var icons=ids.Select((id,slotIndex)=>{
            var icon=new TextureRect{
                Name=id,
                Visible=false,
                Texture=textures[slotIndex],
                CustomMinimumSize=new Vector2(24,24),
                FocusMode=Control.FocusModeEnum.None,
                MouseFilter=Control.MouseFilterEnum.Ignore,
                ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,
            };
            strip.AddChild(icon);return icon;
        }).ToArray();
        return new(icons,strip);
    }

    internal void Refresh(bool enabled,bool connected,PreviewRewards credits)
    {
        icons[0].Visible=icons[0].Texture!=null && enabled && connected && credits.Resources>0;
        icons[1].Visible=icons[1].Texture!=null && enabled && credits.Keys>0;
        icons[2].Visible=icons[2].Texture!=null && enabled && credits.Gems>0;
        strip.Visible=icons.Any(i=>i.Visible);
        ((Control)strip.GetParent()).Visible=enabled;
    }

    internal bool Verify(string visibleIds)
    {
        var names=string.Join(",",icons.Where(i=>i.Visible).Select(i=>i.Name.ToString()));
        return names==visibleIds && strip.Visible==(visibleIds.Length>0)
            && icons.All(i=>i.Texture!=null && i.FocusMode==Control.FocusModeEnum.None
                && i.MouseFilter==Control.MouseFilterEnum.Ignore && i.CustomMinimumSize==new Vector2(24,24))
            && strip.GetCombinedMinimumSize().X<=80;
    }
}
