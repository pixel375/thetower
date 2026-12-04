using Godot;

namespace Tower.Game;

/// <summary>Provisional daylight readability settings shared by the settlement
/// and expedition. Camera-local ambient environment avoids competing global
/// WorldEnvironment nodes during transitions. No renderer change.</summary>
internal static class WorldLighting
{
    private const float SunEnergy=.78f;
    private const float AmbientEnergy=.22f;
    private const float ShadowStrength=.80f;
    public static DirectionalLight3D CreateSun(float yaw)=>new()
    {
        RotationDegrees=new Vector3(-55,yaw,0),
        LightEnergy=SunEnergy,
        LightColor=new Color("#fffaf3"),
        ShadowEnabled=true,
        ShadowOpacity=ShadowStrength
    };
    public static Godot.Environment CreateEnvironment()=>new()
    {
        BackgroundMode=Godot.Environment.BGMode.ClearColor,
        AmbientLightSource=Godot.Environment.AmbientSource.Color,
        AmbientLightColor=new Color("#f2f5ff"),
        AmbientLightEnergy=AmbientEnergy,
        AmbientLightSkyContribution=0f
    };
    public static bool IsConfigured(Camera3D camera,DirectionalLight3D sun)
    {
        var environment=camera.Environment;
        return sun!=null && sun.IsInsideTree() && sun.ShadowEnabled &&
            Mathf.IsEqualApprox(sun.LightEnergy,SunEnergy) &&
            Mathf.IsEqualApprox(sun.ShadowOpacity,ShadowStrength) &&
            environment!=null && environment.AmbientLightSource==Godot.Environment.AmbientSource.Color &&
            Mathf.IsEqualApprox(environment.AmbientLightEnergy,AmbientEnergy) &&
            Mathf.IsZeroApprox(environment.AmbientLightSkyContribution);
    }
}
