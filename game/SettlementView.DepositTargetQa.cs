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

    internal bool VerifyBundledDepositTarget(SettlementDeposit deposit,Vector3 offset,bool allowReticleClamp=false)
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
                // The outer margin is mouse-accessible when the center
                // reticle has already reached its deliberate camera bound.
                if(allowReticleClamp && !focus.IsEqualApprox(ground))continue;
                HandleWorldGamepad(JoyButton.Y);
                bool accepted=HandleWorldGamepad(JoyButton.A);
                HandleWorldGamepad(JoyButton.B);
                if(!accepted||SelectedDeposit!=deposit||Session.Fingerprint()!=before)
                {
                    GD.PushError($"Deposit reticle picked {SelectedTile}, expected {deposit.Tile}, zoom={zoom}.");
                    return false;
                }
            }
            if(deposit.ResourceId=="iron" && Session.Region.OwnsTile(deposit.Tile))
            {
                SelectBuildType(RoadBuildType);
                using var buildClick=new InputEventMouseButton
                    {ButtonIndex=MouseButton.Left,Pressed=true,Position=camera.UnprojectPosition(aim)};
                _UnhandledInput(buildClick);
                if(SelectedTile!=underlying || Session.Fingerprint()!=before)return false;
            }
            return Session.Fingerprint()==before;
        }
        finally
        {
            SelectBuildType(null);
            PanCameraTo(previousFocus);SetCameraZoom(previousZoom);
            if(previousSelection is SettlementTile tile)InspectTile(tile);else ClearInspection();
        }
    }

    internal bool VerifyVolumeDepositTarget(SettlementDeposit deposit)
    {
        if(!depositTargets.TryGetValue(deposit.Tile,out var target) || target.Pick.Alpha!=null)
            return true;
        if(!target.Node.Visible)return false;
        var back=camera.GlobalTransform.Basis.Z;
        var faces=target.Node.Mesh.GetFaces();
        for(int i=0;i<faces.Length;i+=3)
        {
            var a=faces[i];var b=faces[i+1];var c=faces[i+2];
            if((c-a).Cross(b-a).Dot(back)<=0)continue;
            var point=(a+b+c)/3;
            var world=point+target.Node.Position;
            var ground=world-back*(world.Y/back.Y);
            var underlying=new SettlementTile(Mathf.FloorToInt(ground.X),Mathf.FloorToInt(ground.Z));
            if(underlying==deposit.Tile)continue;
            var origin=ground+back*(VegetationPickHeight/back.Y);
            // The bundled comparison can coexist with optional vegetation.
            // Pick a visible off-tile face through the normal occlusion path.
            if(PickRaisedMeshOrGround(origin,-back,ground,underlying)==deposit.Tile)
            {
                bool picked=VerifyBundledDepositTarget(deposit,point,allowReticleClamp:true);
                if(picked)GD.Print($"TOWER_VOLUME_DEPOSIT_PICK_OK {deposit.ResourceId} owned={region.OwnsTile(deposit.Tile)}");
                return picked;
            }
        }
        GD.PushError($"Missing off-cell surface witness for {deposit.ResourceId}.");
        return false;
    }
}
