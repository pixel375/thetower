using Godot;
using Tower.Core;

namespace Tower.Game;

public partial class SettlementView
{
    internal bool OilFacilityFits(ExtractionBuilding facility)
    {
        if(!buildingArt.TryGetValue(facility.Id,out var art) || !art.AuthoredFacility)
            return !SettlementModelArt.Usable(facility.TypeId);
        var lo=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);
        var hi=new Vector3(float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity);
        const float edge=SettlementModelArt.FacilityWidth*.5f+.0005f;
        return P0Art.Bounds(art.Pivot,art.Pivot.Transform.AffineInverse(),ref lo,ref hi) &&
            lo.IsFinite() && hi.IsFinite() && lo.X>=-edge && lo.Z>=-edge && hi.X<=edge && hi.Z<=edge &&
            Mathf.Abs(lo.Y-SettlementModelArt.Ground)<=.001f && hi.Y<=SettlementModelArt.FacilityHeight+.001f;
    }

    internal bool AimAtProductionFacility(ExtractionBuilding facility,bool reticle)
    {
        // Aim just inside the approach-side corner of the paid tile.
        var point=new Vector3(facility.Tile.X+.71f,0,facility.Tile.Z+.71f);
        PanCameraTo(point);
        ClearInspection();
        if(reticle)
        {
            HandleWorldGamepad(JoyButton.Y);
            bool accepted=HandleWorldGamepad(JoyButton.A);
            HandleWorldGamepad(JoyButton.B);
            return accepted && SelectedBuilding?.Id==facility.Id;
        }
        using var click=new InputEventMouseButton{Position=camera.UnprojectPosition(point),
            Pressed=true,ButtonIndex=MouseButton.Left};
        _UnhandledInput(click);
        return SelectedBuilding?.Id==facility.Id;
    }
}
