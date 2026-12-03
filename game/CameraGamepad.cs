using Godot;
using System;

namespace Tower.Game;

/// <summary>Camera input and explicit world reticle. No trigger remapping
/// or synthetic mouse events; ordinary GUI navigation remains separate.</summary>
internal static class CameraGamepad
{
    public static Vector2 Pan()
    {
        var devices=Input.GetConnectedJoypads();
        if(devices.Count==0) return Vector2.Zero;
        int device=devices[0];
        var raw=new Vector2(Input.GetJoyAxis(device,JoyAxis.RightX),Input.GetJoyAxis(device,JoyAxis.RightY));
        float length=raw.Length();
        const float deadzone=.22f;
        if(length<=deadzone) return Vector2.Zero;
        return raw.Normalized()*Math.Clamp((length-deadzone)/(1-deadzone),0f,1f);
    }

    public static float ZoomFactor(double delta)
    {
        var devices=Input.GetConnectedJoypads();
        if(devices.Count==0) return 1f;
        int device=devices[0];
        int direction=(Input.IsJoyButtonPressed(device,JoyButton.LeftShoulder)?1:0)-
            (Input.IsJoyButtonPressed(device,JoyButton.RightShoulder)?1:0);
        return MathF.Exp(direction*1.35f*(float)delta);
    }
}

internal static class WorldReticle
{
    public static Label Create(Node owner)
    {
        var layer=new CanvasLayer {Layer=3};
        owner.AddChild(layer);
        var label=new Label {
            Text="+",HorizontalAlignment=HorizontalAlignment.Center,
            VerticalAlignment=VerticalAlignment.Center,
            MouseFilter=Control.MouseFilterEnum.Ignore,Visible=false
        };
        label.AddThemeFontSizeOverride("font_size",32);
        label.AddThemeColorOverride("font_outline_color",new Color("#243038"));
        label.AddThemeConstantOverride("outline_size",5);
        layer.AddChild(label);
        label.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        label.OffsetLeft=-20;label.OffsetRight=20;
        label.OffsetTop=-24;label.OffsetBottom=24;
        return label;
    }
}
