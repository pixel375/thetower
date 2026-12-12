using Godot;
using System;
using Tower.Core;

namespace Tower.Game;

public partial class SettlementView
{
    private static readonly (string Id,Vector3 Center)[] landmarkSites=
    [
        ("hq",new(8,0,8)),
        ("tower-research",new(5,0,8)),
        ("commanders",new(11,0,8))
    ];

    internal bool VerifyLandmarkInput(Func<string,bool>? management=null)
    {
        var saved=Session.Fingerprint();
        var previous=SelectedTile;
        var previousFocus=focus;
        var previousZoom=camera.Size;
        try
        {
            foreach(var (id,center) in landmarkSites)
            {
                if(authoredLandmarks.TryGetValue(id,out var art))
                {
                    var lo=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);
                    var hi=new Vector3(float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity);
                    if(!P0Art.Bounds(art,art.Transform.AffineInverse(),ref lo,ref hi) || !lo.IsFinite() || !hi.IsFinite() ||
                        lo.X<-.991f || hi.X>.991f || lo.Z<-.991f || hi.Z>.991f ||
                        Mathf.Abs(lo.Y-SettlementModelArt.Ground)>.001f || hi.Y>SettlementModelArt.Height+.001f)
                        return false;
                }
                foreach(float zoom in new[]{8f,14f})
                {
                    SetCameraZoom(zoom);
                    // Use the existing front row of the building footprint.
                    // The visual model must not consume its adjacent grid cells.
                    var landing=center+new Vector3(0,0,.50f);
                    PanCameraTo(landing);
                    using var click=new InputEventMouseButton{Position=camera.UnprojectPosition(landing),
                        Pressed=true,ButtonIndex=MouseButton.Left};
                    _UnhandledInput(click);
                    if(SelectedManagement!=id || (management!=null && !management(id)))return false;
                    ClearInspection();
                    HandleWorldGamepad(JoyButton.Y);
                    bool accepted=HandleWorldGamepad(JoyButton.A);
                    HandleWorldGamepad(JoyButton.B);
                    if(!accepted || SelectedManagement!=id || (management!=null && !management(id)))return false;
                    var beside=new SettlementTile((int)center.X,(int)center.Z+1);
                    var ground=new Vector3(beside.X+.5f,0,beside.Z+.5f);
                    PanCameraTo(ground);
                    SelectBuildType(RoadBuildType);
                    using var adjacent=new InputEventMouseButton{Position=camera.UnprojectPosition(ground),
                        Pressed=true,ButtonIndex=MouseButton.Left};
                    _UnhandledInput(adjacent);
                    if(SelectedTile!=beside || SelectedManagement!=null || SelectedBuildResult!=Session.CheckRoad(beside))
                        return false;
                    SelectBuildType(null);
                }
            }
            GD.Print($"TOWER_LANDMARK_INPUT_OK layout={region.LayoutVersion} zooms=2 mouse=true reticle=true authored={AuthoredLandmarkCount}");
            return saved==Session.Fingerprint();
        }
        finally
        {
            SelectBuildType(null);
            PanCameraTo(previousFocus);
            SetCameraZoom(previousZoom);
            if(previous is SettlementTile tile)InspectTile(tile);else ClearInspection();
        }
    }

    internal bool VerifyLandmarkTierMapping()
    {
        var original=Session;
        var access=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance|
            System.Reflection.BindingFlags.Static;
        var sessionType=typeof(SettlementSession);
        var seed=new SettlementSession();
        if(sessionType.GetMethod("CaptureSaveState",access)?.Invoke(seed,null) is not SettlementSaveState empty)
            return false;
        var restore=sessionType.GetMethod("RestoreSaveState",access);
        string originalArt=LandmarkSource("hq");
        var baseline=original.Fingerprint();
        try
        {
            for(int tier=2;tier<=4;tier++)
            {
                int level=SettlementModelArt.HasHeadquartersStages?tier:(tier-1)*10+1;
                if(restore?.Invoke(null,new object[]{empty with {Experience=(level-1)*10,HeadquartersLevel=level}})
                    is not SettlementSession fixture)return false;
                Session=fixture;
                RefreshHeadquartersArt();
                string id=SettlementModelArt.HeadquartersId(tier);
                bool bundled=SettlementModelArt.Usable(id);
                string loaded=LandmarkSource("hq");
                if(HeadquartersArtTier!=tier)return false;
                if(bundled)
                {
                    if(loaded!="authored" || HeadquartersArtPack!=SettlementModelArt.PackName(id))return false;
                }
                else
                {
                    var model=ExpansionArt.Scene("settlement",$"hq-t{tier}");
                    if(HeadquartersArtPack!=null ||
                        (model!=null?loaded!=$"expansion-t{tier}":loaded is not ("prototype" or "fallback")))
                        return false;
                }
                GD.Print($"TOWER_HQ_TIER_QA tier={tier} source={loaded}");
            }
        }
        finally
        {
            Session=original;
            RefreshHeadquartersArt();
        }
        return LandmarkSource("hq")==originalArt && original.Fingerprint()==baseline;
    }
}
