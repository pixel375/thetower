using Godot;
using Tower.Core;
using System;
using System.Linq;

namespace Tower.Game;

public partial class SettlementView
{
    private (SettlementTile Tile,Vector3 Cap,Vector3 Ground) CanopyFixture(float zoom,TerritoryBiome? only=null)
    {
        SetCameraZoom(zoom);
        foreach(var (tile,tree) in vegetation)
        {
            if(!region.OwnsTile(tile) || (only.HasValue && Session.Territories.BiomeAtPlot(StartingRegion.PlotOf(tile))!=only) ||
                tree.GetNodeOrNull<MeshInstance3D>("VegetationFallback") is not { } mesh)continue;
            PanCameraTo(tree.Position);
            var direction=camera.ProjectRayNormal(GetViewport().GetVisibleRect().GetCenter());
            var faces=mesh.Mesh.GetFaces();
            foreach(var i in Enumerable.Range(0,faces.Length/3).Select(i=>i*3).Reverse())
            {
                var cap=mesh.ToGlobal((faces[i]+faces[i+1]+faces[i+2])/3f);
                if(cap.Y<(only.HasValue?.19f:.85f))continue;
                var ground=cap-direction*(cap.Y/direction.Y);
                var under=new SettlementTile(Mathf.FloorToInt(ground.X),Mathf.FloorToInt(ground.Z));
                if(tile!=under && region.OwnsTile(under) && region.TerrainAt(under)==SettlementTerrain.Grass &&
                    Session.BuildingAt(under)==null && !Session.HasRoad(under))
                {
                    var origin=camera.ProjectRayOrigin(camera.UnprojectPosition(cap));
                    if(PickRaisedMeshOrGround(origin,direction,ground,under)==tile)
                        return (tile,cap,ground);
                }
            }
        }
        throw new InvalidOperationException("No owned canopy is projected over distinct clear ground.");
    }

    internal static bool VerifyVegetationTargeting(Node parent)
    {
        var existing=parent.GetViewport().GetCamera3D();
        var view=new SettlementView{Session=new SettlementSession()};
        parent.AddChild(view);view.SetProcess(false);
        try
        {
            var before=view.Session.Fingerprint();
            foreach(float zoom in new[]{8f,14f})
            {
                var (tree,cap,ground)=view.CanopyFixture(zoom);
                var behind=new SettlementTile(Mathf.FloorToInt(ground.X),Mathf.FloorToInt(ground.Z));
                view.PanCameraTo(ground);
                var center=view.GetViewport().GetVisibleRect().GetCenter();
                var samePixel=view.camera.UnprojectPosition(cap).DistanceTo(center)<.02f;
                if(!samePixel)return false;
                Click(center);
                if(view.SelectedTile!=tree || !view.CanClearSelected)
                {
                    GD.PushError($"Canopy mouse hit missed at zoom {zoom}: tree={tree} ground={behind} picked={view.SelectedTile}.");
                    return false;
                }
                if(!view.HandleWorldGamepad(JoyButton.Y)||!view.HandleWorldGamepad(JoyButton.A)||view.SelectedTile!=tree||!view.CanClearSelected)return false;
                view.HandleWorldGamepad(JoyButton.B);
                view.SelectBuildType(RoadBuildType);
                Click(center);
                if(view.SelectedTile!=behind||view.Session.Fingerprint()!=before)return false;
                view.SelectBuildType(null);
                Click(center);
                if(view.SelectedTile!=tree)return false;
            }
            var (_,_,lastGround)=view.CanopyFixture(14f);
            view.PanCameraTo(lastGround);
            var clickAt=view.GetViewport().GetVisibleRect().GetCenter();
            Click(clickAt);
            if(!view.ClearSelectedVegetation())return false;
            Click(clickAt);
            var floor=new SettlementTile(Mathf.FloorToInt(lastGround.X),Mathf.FloorToInt(lastGround.Z));
            if(view.SelectedTile!=floor||view.CanClearSelected)return false;
            GD.Print("TOWER_VEGETATION_TARGETING_OK mouse=true reticle=true zooms=2 build_grid=true clear_no_phantom=true");
            return true;
        }
        finally
        {
            parent.RemoveChild(view);view.QueueFree();existing?.MakeCurrent();
        }

        void Click(Vector2 pixel)
        {
            using var click=new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true,Position=pixel};
            view._UnhandledInput(click);
        }
    }
}
