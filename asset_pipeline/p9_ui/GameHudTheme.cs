using Godot;

namespace Tower.Game;

// P9.01 provisional art direction: world-first, dark timber/metal UI,
// warm brass highlights and restrained semantic colors. No world lighting changes.
internal static class GameHudTheme
{
    internal static StyleBoxFlat Surface(bool prominent=false)
    {
        var style=new StyleBoxFlat
        {
            BgColor=new Color(prominent?"#26352f":"#202c29ed"),
            BorderColor=new Color(prominent?"#b69b62":"#687568"),
            ContentMarginLeft=12,ContentMarginRight=12,
            ContentMarginTop=10,ContentMarginBottom=10
        };
        style.SetBorderWidthAll(prominent?2:1);
        style.SetCornerRadiusAll(8);
        return style;
    }

    private static StyleBoxFlat ButtonSurface(string bg,string border,bool focus=false)
    {
        var style=new StyleBoxFlat
        {
            BgColor=new Color(bg),BorderColor=new Color(border),
            ContentMarginLeft=8,ContentMarginRight=8,
            ContentMarginTop=5,ContentMarginBottom=5,
            DrawCenter=!focus
        };
        style.SetBorderWidthAll(focus?2:1);
        style.SetCornerRadiusAll(5);
        return style;
    }

    internal static Theme Create()
    {
        var t=new Theme();
        foreach(string type in new[]{"Button","OptionButton","CheckButton","CheckBox"})
        {
            t.SetStylebox("normal",type,ButtonSurface("#34463b","#6e806a"));
            t.SetStylebox("hover",type,ButtonSurface("#425a48","#c2ab74"));
            t.SetStylebox("pressed",type,ButtonSurface("#564b32","#d4b87b"));
            t.SetStylebox("disabled",type,ButtonSurface("#303835","#47534d"));
            t.SetStylebox("focus",type,ButtonSurface("#00000000","#f6ce80",true));
            t.SetColor("font_color",type,new Color("#f2ead6"));
            t.SetColor("font_hover_color",type,new Color("#fff4d3"));
            t.SetColor("font_pressed_color",type,new Color("#fff4d3"));
            t.SetColor("font_focus_color",type,new Color("#fff4d3"));
            t.SetColor("font_disabled_color",type,new Color("#9da8a1"));
        }
        t.SetColor("font_color","Label",new Color("#efe8d5"));
        t.SetStylebox("panel","PanelContainer",Surface());
        t.SetStylebox("background","ProgressBar",ButtonSurface("#18221f","#536458"));
        t.SetStylebox("fill","ProgressBar",ButtonSurface("#7ca66e","#a8c58f"));
        return t;
    }

    internal static bool Verify(Theme t)
    {
        var focus=t.GetStylebox("focus","Button") as StyleBoxFlat;
        var normal=t.GetStylebox("normal","Button") as StyleBoxFlat;
        var disabled=t.GetStylebox("disabled","Button") as StyleBoxFlat;
        return focus!=null && !focus.DrawCenter && focus.BorderWidthTop==2 &&
            normal!=null && disabled!=null && normal.BgColor!=disabled.BgColor &&
            t.GetColor("font_color","Label").A==1f &&
            t.GetStylebox("panel","PanelContainer") is StyleBoxFlat &&
            t.GetStylebox("fill","ProgressBar") is StyleBoxFlat;
    }
}
