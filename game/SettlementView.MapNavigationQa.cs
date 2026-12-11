using Godot;
using Tower.Core;

namespace Tower.Game;
public partial class SettlementView
{
    internal static bool VerifyPointerMapNavigation(Node parent)
        => VerifyPointerMapNavigation(parent,false) && VerifyPointerMapNavigation(parent,true);

    private static bool VerifyPointerMapNavigation(Node parent,bool expanded)
    {
        var previousCamera=parent.GetViewport().GetCamera3D();
        var view=new SettlementView{Session=new SettlementSession(expandedWorld:expanded,riverFrontier:expanded,riverBends:expanded)};
        parent.AddChild(view);view.SetProcess(false);
        try
        {
            var before=view.Session.Fingerprint();
            view.PanCameraTo(new Vector3(16,0,-4));
            view.SetCameraZoom(24f);
            view.InspectTile(new(18,-5));
            var selected=view.SelectedTile;
            var pointer=view.GetViewport().GetVisibleRect().Size*new Vector2(.72f,.36f);
            Vector3 anchor=Ground(pointer);
            Wheel(MouseButton.WheelUp,pointer);
            float drift=anchor.DistanceTo(Ground(pointer));
            if(drift>.002f)
            {GD.PushError($"Off-center pointer slipped {drift:F3} tiles on zoom.");return false;}
            Wheel(MouseButton.WheelDown,pointer);
            if(anchor.DistanceTo(Ground(pointer))>.002f||!Mathf.IsEqualApprox(view.camera.Size,24f))return false;
            var next=pointer+new Vector2(-43,28);
            if(!SendMiddle(true))return false;
            try
            {
                using var drag=new InputEventMouseMotion{Position=next,Relative=next-pointer,ButtonMask=MouseButtonMask.Middle};
                view._UnhandledInput(drag);
                drift=anchor.DistanceTo(Ground(next));
                if(drift>.002f)
                {GD.PushError($"Middle drag let the terrain slip {drift:F3} tiles.");return false;}
            }
            finally{SendMiddle(false);}
            float half=StartingRegion.PlotSize*.5f;
            float low=view.region.MinimumTile+half,high=view.region.MaximumTileExclusive-half;
            view.PanCameraTo(new Vector3(high,0,high));
            view.SetCameraZoom(view.MaximumCameraZoom);
            for(int i=0;i<4;i++)Wheel(MouseButton.WheelDown,pointer);
            if(view.focus.X<low || view.focus.X>high || view.focus.Z<low || view.focus.Z>high ||
                view.camera.Size!=view.MaximumCameraZoom)return false;
            view.SetCameraZoom(8);
            var atLimit=view.focus;
            Wheel(MouseButton.WheelUp,pointer);
            if(view.focus!=atLimit||view.camera.Size!=8||view.SelectedTile!=selected||
                view.Session.Fingerprint()!=before)return false;
            GD.Print($"TOWER_POINTER_MAP_NAVIGATION_OK expanded={expanded} wheel=true drag=true bounds=true selection_preserved=true");
            return true;
        }
        finally
        {
            parent.RemoveChild(view);view.QueueFree();previousCamera?.MakeCurrent();
        }

        Vector3 Ground(Vector2 position)
        {
            var origin=view.camera.ProjectRayOrigin(position);
            var direction=view.camera.ProjectRayNormal(position);
            return origin-direction*(origin.Y/direction.Y);
        }
        void Wheel(MouseButton button,Vector2 position)
        {
            using var wheel=new InputEventMouseButton{ButtonIndex=button,Pressed=true,Position=position};
            view._UnhandledInput(wheel);
        }
        bool SendMiddle(bool pressed)
        {
            using var evt=new InputEventMouseButton{ButtonIndex=MouseButton.Middle,Pressed=pressed,
                ButtonMask=pressed?MouseButtonMask.Middle:0};
            Input.ParseInputEvent(evt);
            Input.FlushBufferedEvents();
            return Input.IsMouseButtonPressed(MouseButton.Middle)==pressed;
        }
    }
}
