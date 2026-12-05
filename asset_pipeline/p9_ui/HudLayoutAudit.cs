using Godot;
using System;

namespace Tower.Game;

internal static class HudLayoutAudit
{
    internal static void Check(string name,Control control,Vector2 viewport)
    {
        var r=control.GetGlobalRect();
        GD.Print($"P9_RECT {name} x={r.Position.X:F1} y={r.Position.Y:F1} w={r.Size.X:F1} h={r.Size.Y:F1}");
        if(!control.IsVisibleInTree() || !r.Position.IsFinite() || !r.Size.IsFinite() ||
            r.Size.X<=0 || r.Size.Y<=0 || r.Position.X<-.5f || r.Position.Y<-.5f ||
            r.End.X>viewport.X+.5f || r.End.Y>viewport.Y+.5f)
            throw new InvalidOperationException("Control outside viewport: "+name+" "+r+" in "+viewport);
    }
    internal static void Contained(string name,Control inner,Control outer,float tolerance=.5f)
    {
        var a=inner.GetGlobalRect();var b=outer.GetGlobalRect().Grow(tolerance);
        if(!b.Encloses(a))
            throw new InvalidOperationException("Control clipped: "+name+" "+a+" in "+b);
    }
    internal static void RemoveFocus(Node root)
    {
        if(root is Control c)c.FocusMode=Control.FocusModeEnum.None;
        foreach(Node child in root.GetChildren())RemoveFocus(child);
    }
    internal static int FocusableCount(Node root)
    {
        int count=root is Control c && c.FocusMode!=Control.FocusModeEnum.None?1:0;
        foreach(Node child in root.GetChildren())count+=FocusableCount(child);
        return count;
    }
    internal static void Disjoint(string name,Control a,Control b)
    {
        var ra=a.GetGlobalRect();var rb=b.GetGlobalRect();
        var overlap=ra.Intersection(rb);
        if(overlap.Size.X>1 && overlap.Size.Y>1)
            throw new InvalidOperationException("HUD overlap "+name+" "+ra+" / "+rb);
    }
}
