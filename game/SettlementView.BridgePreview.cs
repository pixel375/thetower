using Godot;
using System.Collections.Generic;
using System.Linq;
using Tower.Core;

namespace Tower.Game;

public partial class SettlementView
{
    private Node3D? bridgePlacementGhost;
    private readonly List<(MeshInstance3D Node,bool Accent)> bridgeGhostPieces=new();
    private readonly Dictionary<(Color Tint,bool Accent),StandardMaterial3D> bridgeGhostTints=new();

    private static Color BridgePreviewTint(BuildResult status)=>status switch
    {
        BuildResult.Allowed=>new Color("#89e3a4"),
        BuildResult.InsufficientMaterials or BuildResult.StartingAccess=>new Color("#edc173"),
        _=>new Color("#ec8375")
    };

    private void HideBridgePlacementPreview()
    {
        if(bridgePlacementGhost!=null)bridgePlacementGhost.Visible=false;
    }

    // Installed bridge inspection and prospective placement share the exact
    // footprint. The installed view uses only the accents, leaving the deck
    // material visible and avoiding the appearance of a second bridge.
    private bool UpdateBridgeHighlight(SettlementTile tile)
    {
        HideTransportJoinPreview();
        if(buildType==null && !IsMoving && Session.BridgeAt(tile) is SettlementTile installed)
        {
            ShowBridgeHighlight(installed,HydroSelectedColor,inspection:true);
            return true;
        }
        if(buildType!=BridgeBuildType || !region.ContainsTile(tile) ||
            !Session.TryGetBridgeCandidate(tile,out var anchor))
        {
            HideBridgePlacementPreview();
            return false;
        }
        var status=Session.CheckBridge(tile);
        var tint=BridgePreviewTint(status);
        ShowBridgeHighlight(anchor,tint,inspection:false);
        if(status is BuildResult.Allowed or BuildResult.InsufficientMaterials or BuildResult.StartingAccess)
            ShowPlannedBridgeJoins(anchor,tint);
        return true;
    }

    private void ShowBridgeHighlight(SettlementTile anchor,Color tint,bool inspection)
    {
        if(bridgePlacementGhost==null)CreateBridgePlacementPreview();
        var ghost=bridgePlacementGhost!;
        ghost.Position=new Vector3(anchor.X+.5f,0,anchor.Z);
        foreach(var (part,accent) in bridgeGhostPieces)
        {
            part.Visible=!inspection || accent;
            if(!part.Visible)continue;
            if(!bridgeGhostTints.TryGetValue((tint,accent),out var material))
            {
                material=new StandardMaterial3D
                {
                    AlbedoColor=new Color(tint,accent?.88f:.31f),
                    Transparency=BaseMaterial3D.TransparencyEnum.Alpha,
                    ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded
                };
                bridgeGhostTints.Add((tint,accent),material);
            }
            if(part.MaterialOverride!=material)part.MaterialOverride=material;
        }
        ghost.Visible=true;
    }

    private void CreateBridgePlacementPreview()
    {
        var ghost=new Node3D{Name="Bridge placement preview",Visible=false};
        bridgePlacementGhost=ghost;
        AddChild(ghost);
        const int north=0;
        foreach(var cell in SettlementSession.BridgeFootprint(new(0,north)))
        {
            bool deck=SettlementSession.IsBridgeDeckRow(new(0,north),cell.Z);
            float y=deck?BridgeDeckY+.031f:(RoadY+BridgeDeckY)*.5f+.031f;
            float z=cell.Z+.5f;
            // Narrow plank cells read as one traversable deck when viewed
            // at play zoom. Broader T-shaped shore bars read as landings.
            if(deck)
            {
                Piece(new(0,y,z),new(.69f,.016f,.91f),false);
                foreach(float x in new[]{-.349f,.349f})
                    Piece(new(x,y+.013f,z),new(.056f,.016f,.91f),true);
            }
            else
            {
                Piece(new(0,y,z),new(.84f,.016f,.91f),false);
                Piece(new(0,y+.013f,z),new(.18f,.018f,.78f),true);
                float signedOffset=cell.Z<north?-.30f:.30f;
                Piece(new(0,y+.013f,z+signedOffset),new(.83f,.018f,.1f),true);
            }
        }

        void Piece(Vector3 position,Vector3 size,bool accent)
        {
            var part=new MeshInstance3D
            {
                Position=position,Mesh=new BoxMesh{Size=size},
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
            };
            ghost.AddChild(part);
            bridgeGhostPieces.Add((part,accent));
        }
    }

    // Call on the disposable native river view. This exercises the same
    // click/cursor selection and placement gate as the normal Build UI.
    internal bool VerifyBridgePlacementPreview()
    {
        if(selected!=null || buildType!=null || !region.HasRiverFrontier)return false;
        if(!region.TryGetRiverCrossSection(0,out int north,out _))return false;
        var anchor=new SettlementTile(0,north);
        var tap=new SettlementTile(0,north+1);
        var before=Session.Fingerprint();
        SelectBuildType(BridgeBuildType);
        InspectTile(tap);
        var ghost=bridgePlacementGhost;
        var status=Session.CheckBridge(tap);
        bool ok=ghost!=null && ghost.Visible && !outline.Visible && !highlight.Visible &&
            SelectedBuildResult==status && status!=BuildResult.Allowed && bridgeGhostPieces.Count==18 &&
            BuildSelected()==status && Session.Fingerprint()==before;
        if(ghost!=null)
        {
            var cells=bridgeGhostPieces.Where(p=>!p.Accent).Select(p=>p.Node).ToArray();
            var footprint=SettlementSession.BridgeFootprint(anchor).ToArray();
            var tint=BridgePreviewTint(status);
            ok &= cells.Length==footprint.Length &&
                BridgePreviewTint(BuildResult.Allowed)!=tint &&
                BridgePreviewTint(BuildResult.InsufficientMaterials)!=BridgePreviewTint(BuildResult.Allowed);
            for(int i=0;i<cells.Length && i<footprint.Length;i++)
            {
                var node=cells[i];var cell=footprint[i];
                var bounds=node.GetAabb();
                var pos=node.Position+ghost.Position;
                var color=(node.MaterialOverride as StandardMaterial3D)?.AlbedoColor;
                ok &= Mathf.FloorToInt(pos.X)==cell.X && Mathf.FloorToInt(pos.Z)==cell.Z &&
                    bounds.Size.X<1 && bounds.Size.Z<1 && color==new Color(tint,.31f) &&
                    (SettlementSession.IsBridgeDeckRow(anchor,cell.Z)?bounds.Size.X<.75f:bounds.Size.X>.8f);
            }
            if(!region.TryGetRiverCrossSection(1,out int neighborNorth,out _))ok=false;
            else
            {
                InspectTile(new SettlementTile(1,neighborNorth+1));
                ok &= Mathf.IsEqualApprox(ghost.Position.X,1.5f) &&
                    Mathf.IsEqualApprox(ghost.Position.Z,neighborNorth) && bridgeGhostPieces.Count==18;
            }
            InspectTile(new SettlementTile(1,0));
            ok &= !ghost.Visible && outline.Visible;
            InspectTile(tap);
            ok &= ghost.Visible;
            SelectBuildType(null);
            ok &= !ghost.Visible;
            SelectBuildType(BridgeBuildType);
            ClearInspection();
            ok &= !ghost.Visible;
        }
        ClearInspection();
        SelectBuildType(null);
        return ok && Session.Fingerprint()==before;
    }
}
