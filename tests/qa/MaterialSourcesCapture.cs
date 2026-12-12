using System;
using System.IO;
using System.Linq;
using Godot;
using Tower.Core;

namespace Tower.Game;

internal static class MaterialSourcesCapture
{
    internal static async void Run(Main main,SettlementView world,Button inventory,Button entry,
        AcceptDialog dialog,OptionButton material,Label details,Button locate)
    {
        try
        {
            var tree=main.GetTree();
            var session=world.Session;
            tree.Paused=true;
            var dir=OS.GetEnvironment("TOWER_ART_CAPTURE");
            Directory.CreateDirectory(dir);
            world.SetCameraZoom(12);
            inventory.EmitSignal(Button.SignalName.Pressed);
            entry.EmitSignal(Button.SignalName.Pressed);
            void Select(string id)
            {
                material.Select(Enumerable.Range(0,material.ItemCount)
                    .Single(i=>material.GetItemMetadata(i).AsString()==id));
                material.EmitSignal(OptionButton.SignalName.ItemSelected,(long)material.Selected);
            }
            async System.Threading.Tasks.Task Capture(string state)
            {
                var before=session.Fingerprint();
                foreach(var shape in new[]{new Vector2I(1280,800),new Vector2I(960,540)})
                {
                    main.GetWindow().Size=shape;
                    for(int i=0;i<8;i++)await main.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
                    await main.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    if(dialog.Visible)
                    {
                        var bounds=dialog.GetVisibleRect();
                        if(dialog.Size.Y>335 || !bounds.Encloses(dialog.GetOkButton().GetGlobalRect()) ||
                            !bounds.Encloses(material.GetGlobalRect()) || !bounds.Encloses(details.GetGlobalRect()) ||
                            (locate.Visible && !bounds.Encloses(locate.GetGlobalRect())) || details.GetVisibleLineCount()<2)
                            throw new InvalidOperationException($"Material source dialog clips {state}/{shape}.");
                    }
                    if(before!=session.Fingerprint())throw new InvalidOperationException($"Read-only guide changed {state}.");
                    using var image=main.GetViewport().GetTexture().GetImage();
                    if(image.SavePng(Path.Combine(dir,state+"-"+shape.X+".png"))!=Error.Ok)
                        throw new IOException("Native material source capture failed.");
                }
            }
            Select("gears");
            if(!dialog.Visible || !locate.Disabled || !details.Text.Contains("Iron plate 1 → Gears 1") ||
                !details.Text.Contains("40 power"))throw new InvalidOperationException("Powered sources wrong.");
            await Capture("gears");
            Select("gold");
            if(locate.Visible || !details.Text.Contains("expedition waves"))throw new InvalidOperationException("Gold source wrong.");
            await Capture("gold");
            dialog.Hide();
            inventory.EmitSignal(Button.SignalName.Pressed);
            world.SelectBuildType("lumber");world.InspectTile(new(4,3));
            if(world.BuildSelected()!=BuildResult.Allowed)throw new InvalidOperationException("Fixture lumber failed.");
            world.SelectBuildType("quarry");world.InspectTile(new(13,3));
            if(world.BuildSelected()!=BuildResult.Allowed)throw new InvalidOperationException("Fixture quarry failed.");
            for(int i=0;i<55;i++)world.AdvanceIndustrialSecond();
            world.SelectBuildType("workshop");world.InspectTile(new(6,5));
            if(world.BuildSelected()!=BuildResult.Allowed)throw new InvalidOperationException("Fixture workshop failed.");
            world.SelectBuildType(null);
            inventory.EmitSignal(Button.SignalName.Pressed);
            entry.EmitSignal(Button.SignalName.Pressed);
            Select("plank");
            if(!dialog.Visible || locate.Disabled || !details.Text.Contains("1 configured"))
                throw new InvalidOperationException("Fixture Workshop is not available.");
            await Capture("workshop");
            var before=session.Fingerprint();
            locate.EmitSignal(Button.SignalName.Pressed);
            if(dialog.Visible || world.SelectedBuilding?.TypeId!=SettlementManufacturing.WorkshopId ||
                world.CameraZoom!=12 || session.Fingerprint()!=before)
                throw new InvalidOperationException("Map jump changed state or failed to select Workshop.");
            await Capture("located");
            GD.Print("TOWER_MATERIAL_SOURCES_CAPTURE_OK");
            tree.Quit(0);
        }
        catch(Exception ex){GD.PushError(ex.ToString());main.GetTree().Quit(1);}
    }
}
