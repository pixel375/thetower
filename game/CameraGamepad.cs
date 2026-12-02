using Godot;
using System;

namespace Tower.Game;

/// <summary>Camera-only gamepad input. Never consumes triggers, face buttons,
/// D-pad menu actions or the Steam Input pointer. No synthetic mouse clicks.</summary>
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
