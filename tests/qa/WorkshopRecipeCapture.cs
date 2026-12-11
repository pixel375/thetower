using System;
using System.IO;
using System.Reflection;
using Godot;
using Tower.Core;

namespace Tower.Game;

internal static class WorkshopRecipeCapture
{
    internal static SettlementSession Fixture(SettlementSession seed)
    {
        var t=typeof(SettlementSession);
        const BindingFlags flags=BindingFlags.Static|BindingFlags.Instance|BindingFlags.NonPublic;
        var raw=(SettlementSaveState)t.GetMethod("CaptureSaveState",flags)!.Invoke(seed,null)!;
        foreach(var (id,n) in new[]{("wood",22),("stone",22),("processed-stone",20),("coal",12),("iron",12),("copper",12)})
            raw.Quantities[id]=n;
        var built=raw with {HeadquartersLevel=3,HighestStarterVictory=2,Experience=70};
        return (SettlementSession)t.GetMethod("RestoreSaveState",flags)!.Invoke(null,new object[]{built})!;
    }
    internal static async void Run(Main main,SettlementView world,OptionButton recipes,Control sidebar)
    {
        try
        {
            var tree=main.GetTree();
            tree.Paused=true;
            world.SelectBuildType(SettlementManufacturing.SmelterId);
            world.InspectTile(new(6,4));
            if(world.BuildSelected()!=BuildResult.Allowed)
                throw new InvalidOperationException("Could not construct real Smelter in synthetic fixture.");
            world.SelectBuildType(null);
            world.InspectTile(new(6,4));
            world.PanCameraTo(new Vector3(6.5f,0,4.5f));
            world.SetCameraZoom(12);
            if(!recipes.Visible || recipes.ItemCount!=2)
                throw new InvalidOperationException("The Smelter did not expose both recipes.");
            var before=world.Session.Fingerprint();
            recipes.Select(1);
            recipes.EmitSignal(OptionButton.SignalName.ItemSelected,1L);
            var dir=OS.GetEnvironment("TOWER_ART_CAPTURE");
            bool baseline=OS.GetEnvironment("TOWER_RECIPE_CAPTURE_OLD")=="1";
            Directory.CreateDirectory(dir);
            foreach(var shape in new[]{new Vector2I(1280,800),new Vector2I(960,540)})
            {
                main.GetWindow().Size=shape;
                for(int i=0;i<5;i++)await main.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
                await main.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                if(!sidebar.Visible || before!=world.Session.Fingerprint())
                    throw new InvalidOperationException("Preview did not preserve the current recipe and save.");
                if(!baseline)
                {
                    var current=sidebar.FindChild("ActiveRecipeReadout",true,false) as RichTextLabel;
                    var draft=sidebar.FindChild("DraftRecipeReadout",true,false) as RichTextLabel;
                    if(current==null || draft==null || !current.IsVisibleInTree() || !draft.IsVisibleInTree() ||
                        !current.AccessibilityName.Contains("Copper ingot 1") ||
                        !draft.AccessibilityName.Contains("Iron ingot 1") || current.Size.Y<current.GetContentHeight() ||
                        draft.Size.Y<draft.GetContentHeight() || current.GetGlobalRect().Intersects(draft.GetGlobalRect()))
                        throw new InvalidOperationException($"Current and draft recipes do not fit: {current?.Size} {draft?.Size}.");
                }
                using var image=main.GetViewport().GetTexture().GetImage();
                if(image.SavePng(Path.Combine(dir,(baseline?"before":"after")+"-"+shape.X+".png"))!=Error.Ok)
                    throw new IOException("Could not save native recipe screen.");
            }
            GD.Print("TOWER_WORKSHOP_RECIPE_CAPTURE_OK");
            tree.Quit(0);
        }
        catch(Exception ex){GD.PushError(ex.ToString());main.GetTree().Quit(1);}
    }
}
