using Godot;
using System;
using System.IO;
using System.Linq;

namespace Tower.Game;

internal static class DepositMenuCapture
{
    internal static async void Start(Node root,SettlementView world,Button menu,CheckButton preview,Label status,Control expeditionCard)
    {
        var tree=root.GetTree();
        try
        {
            if(DisplayServer.GetName()=="headless")throw new InvalidOperationException("Real graphics required.");
            string output=OS.GetEnvironment("TOWER_ART_CAPTURE");
            if(!Path.IsPathFullyQualified(output))throw new InvalidOperationException("Capture folder missing.");
            Directory.CreateDirectory(output);
            await root.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
            world.SetProcess(false);
            string before=world.Session.Fingerprint();
            var d=world.Session.Region.PreviewDeposits.First(t=>t.ResourceId=="iron");
            world.PanCameraTo(new Vector3(d.Tile.X+.5f,0,d.Tile.Z+.5f));
            world.SetCameraZoom(8f);
            menu.EmitSignal(Button.SignalName.Pressed);
            await root.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
            // Baseline uses disposable fixture models, not owner source art.
            if(expeditionCard.Visible || !preview.IsVisibleInTree() || preview.ButtonPressed || !status.Text.Contains("0/4"))
                throw new InvalidOperationException("Missing default menu state.");
            var view=root.GetViewport();
            var size=DisplayServer.WindowGetSize();
            if(size.X!=1280 || (size.Y!=800 && size.Y!=720))throw new InvalidOperationException($"Unexpected window size: {size}.");
            Rect2 screen=view.GetVisibleRect(),button=preview.GetGlobalRect();
            if(!screen.Encloses(button)||!screen.Encloses(status.GetGlobalRect()))
                throw new InvalidOperationException($"Menu clipped: screen={screen}, toggle={button}, label={status.GetGlobalRect()}.");
            preview.GrabFocus();
            if(view.GuiGetFocusOwner()!=preview)throw new InvalidOperationException("Preview cannot receive focus.");
            preview.SetPressedNoSignal(true);
            preview.EmitSignal(BaseButton.SignalName.Toggled,true);
            if(!world.ComparingBundledDeposits || !status.Text.Contains("4/4"))
                throw new InvalidOperationException("Toggle did not reveal all four bundled kinds.");
            await Save(root,Path.Combine(output,"menu.png"));
            menu.EmitSignal(Button.SignalName.Pressed);
            if(!expeditionCard.Visible)throw new InvalidOperationException("Expedition card did not return.");
            foreach(float zoom in new[]{8f,14f})
            {
                world.SetCameraZoom(zoom);
                await Save(root,Path.Combine(output,$"iron-{zoom:F0}.png"));
            }
            preview.SetPressedNoSignal(false);
            preview.EmitSignal(BaseButton.SignalName.Toggled,false);
            if(world.ComparingBundledDeposits || !status.Text.Contains("0/4") || before!=world.Session.Fingerprint())
                throw new InvalidOperationException("Toggle release changed the settlement or failed to restore the view.");
            GD.Print($"TOWER_DEPOSIT_MENU_REAL_RENDER_OK window={size} view={screen.Size} focus=true zooms=2 unchanged=true");
            tree.Quit(0);
        }
        catch(Exception e){GD.PushError(e.ToString());tree.Quit(1);}
    }

    private static async System.Threading.Tasks.Task Save(Node root,string path)
    {
        await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        using var image=root.GetViewport().GetTexture().GetImage();
        if(image.IsEmpty() || image.SavePng(path)!=Error.Ok)
            throw new InvalidOperationException("Expected framebuffer capture.");
    }
}
