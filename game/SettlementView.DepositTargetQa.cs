using Godot;
using Tower.Core;

namespace Tower.Game;

public partial class SettlementView
{
    // Points on opaque triangles of the four bundled reliefs. At the fixed
    // camera angle, each projects beyond the tile on the ground plane.
    internal static readonly (string Resource,Vector3 Local)[] DepositTargetWitnesses=
    {
        ("iron",new(.034339f,.509609f,-.253960f)),
        ("coal",new(.122650f,.306311f,-.330177f)),
        ("oil",new(-.358584f,.243024f,.040404f)),
        ("stone",new(.084227f,.322548f,-.302199f))
    };

    internal bool HasVisibleRelief(SettlementTile tile)
        =>depositTargets.TryGetValue(tile,out var art) && art.Node.Visible;

    internal bool VerifyBundledDepositTarget(SettlementDeposit deposit,Vector3 offset)
    {
        var previousFocus=focus;
        var previousZoom=camera.Size;
        var previousSelection=SelectedTile;
        var before=Session.Fingerprint();
        var aim=new Vector3(deposit.Tile.X+.5f,0,deposit.Tile.Z+.5f)+offset;
        var back=camera.GlobalTransform.Basis.Z;
        var ground=aim-back*(aim.Y/back.Y);
        var underlying=new SettlementTile(Mathf.FloorToInt(ground.X),Mathf.FloorToInt(ground.Z));
        if(underlying==deposit.Tile)return false;
        try
        {
            foreach(float zoom in new[]{8f,14f})
            {
                PanCameraTo(new Vector3(aim.X,0,aim.Z));
                SetCameraZoom(zoom);
                using var press=new InputEventMouseButton
                    {ButtonIndex=MouseButton.Left,Pressed=true,Position=camera.UnprojectPosition(aim)};
                _UnhandledInput(press);
                if(SelectedDeposit!=deposit)
                {
                    GD.PushError($"Bundled {deposit.ResourceId} surface picked {SelectedTile}, expected {deposit.Tile}, zoom={zoom}.");
                    return false;
                }
                PanCameraTo(ground);
                HandleWorldGamepad(JoyButton.Y);
                bool accepted=HandleWorldGamepad(JoyButton.A);
                HandleWorldGamepad(JoyButton.B);
                if(!accepted||SelectedDeposit!=deposit||Session.Fingerprint()!=before)return false;
            }
            if(deposit.ResourceId=="iron" && Session.Region.OwnsTile(deposit.Tile))
            {
                SelectBuildType(RoadBuildType);
                using var buildClick=new InputEventMouseButton
                    {ButtonIndex=MouseButton.Left,Pressed=true,Position=camera.UnprojectPosition(aim)};
                _UnhandledInput(buildClick);
                if(SelectedTile!=underlying || Session.Fingerprint()!=before)return false;
            }
            return true;
        }
        finally
        {
            SelectBuildType(null);
            PanCameraTo(previousFocus);SetCameraZoom(previousZoom);
            if(previousSelection is SettlementTile tile)InspectTile(tile);else ClearInspection();
        }
    }
}
