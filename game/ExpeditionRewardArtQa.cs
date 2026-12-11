using Godot;
using System;
using System.Linq;
using Tower.Core;

namespace Tower.Game;

internal sealed class ExpeditionRewardArtQa
{
    private readonly TextureRect?[] icons;
    private readonly Label[] amounts;
    private readonly VBoxContainer totals;
    private readonly Label fallback;

    private ExpeditionRewardArtQa(TextureRect?[] icons,Label[] amounts,VBoxContainer totals,Label fallback)
    {this.icons=icons;this.amounts=amounts;this.totals=totals;this.fallback=fallback;}

    internal static ExpeditionRewardArtQa? Attach(VBoxContainer rows,Label total)
    {
        var root=LocalUiArtPack.Root("rewards","TOWER_REWARD_UI_QA_ROOT");
        var ids=new[]{"coin","xp","key","gem"};
        // Only the three released sprites are used; XP always reads as text.
        var textures=ids.Select((id,i)=>i==1?null:LocalUiArtPack.Load(root,"rewards",id)).ToArray();
        if(textures.All(icon=>icon==null))return null;
        var totals=new VBoxContainer{Name="NamedRewardTotals",Visible=false,MouseFilter=Control.MouseFilterEnum.Ignore};
        totals.AddThemeConstantOverride("separation",5);
        int index=total.GetIndex();rows.AddChild(totals);rows.MoveChild(totals,index);
        Label TextLine(int size,Color color)
        {
            var label=new Label{HorizontalAlignment=HorizontalAlignment.Center,MouseFilter=Control.MouseFilterEnum.Ignore};
            label.AddThemeFontSizeOverride("font_size",size);
            label.AddThemeColorOverride("font_color",color);
            return label;
        }
        var title=TextLine(17,new Color("#c7d7d8"));
        title.Text=total.Tr("expedition.result_total");
        totals.AddChild(title);
        var flow=new HFlowContainer{MouseFilter=Control.MouseFilterEnum.Ignore,Alignment=FlowContainer.AlignmentMode.Center};
        flow.AddThemeConstantOverride("h_separation",18);
        flow.AddThemeConstantOverride("v_separation",4);
        totals.AddChild(flow);
        var icons=new TextureRect?[ids.Length];
        var amounts=new Label[ids.Length];
        for(int i=0;i<ids.Length;i++)
        {
            var pair=new HBoxContainer{Name="RewardAmount_"+ids[i],MouseFilter=Control.MouseFilterEnum.Ignore};
            pair.AddThemeConstantOverride("separation",4);
            flow.AddChild(pair);
            if(i!=1)
            {
                var icon=new TextureRect{
                    Name=ids[i],
                    Visible=false,
                    Texture=textures[i],
                    CustomMinimumSize=new Vector2(24,24),
                    FocusMode=Control.FocusModeEnum.None,
                    MouseFilter=Control.MouseFilterEnum.Ignore,
                    ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,
                };
                pair.AddChild(icon);icons[i]=icon;
            }
            var amount=TextLine(20,new Color("#a7ddb0"));
            pair.AddChild(amount);amounts[i]=amount;
        }
        return new(icons,amounts,totals,total);
    }

    internal void Refresh(bool enabled,PreviewRewards credits)
    {
        fallback.Visible=false;
        totals.Visible=enabled;
        var values=new[]{credits.Resources,credits.Xp,credits.Keys,credits.Gems};
        var formats=new[]{totals.Tr("expedition.result_amount_gold"),totals.Tr("expedition.result_amount_xp"),
            credits.Keys==1?totals.Tr("expedition.result_amount_key"):totals.Tr("expedition.result_amount_keys"),
            credits.Gems==1?totals.Tr("expedition.result_amount_gem"):totals.Tr("expedition.result_amount_gems")};
        for(int i=0;i<formats.Length;i++)
        {
            amounts[i].Text=string.Format(formats[i],values[i]);
            if(icons[i] is TextureRect icon)icon.Visible=icon.Texture!=null && enabled && values[i]>0;
        }
    }

    internal bool Verify(string visibleIds)
    {
        var names=string.Join(",",icons.Where(i=>i is { Visible:true }).Select(i=>i!.Name.ToString()));
        return names==visibleIds && icons.All(i=>i==null || (i.FocusMode==Control.FocusModeEnum.None &&
            i.MouseFilter==Control.MouseFilterEnum.Ignore && i.CustomMinimumSize==new Vector2(24,24)));
    }
}
