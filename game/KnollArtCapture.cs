using Godot;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Tower.Core;

namespace Tower.Game;

internal static class KnollArtCapture
{
    internal static async void Start(Node root)
    {
        var tree=root.GetTree();
        try
        {
            if(DisplayServer.GetName()=="headless")throw new InvalidOperationException("Real graphics required.");
            string output=OS.GetEnvironment("TOWER_ART_CAPTURE");
            bool baseline=OS.GetEnvironment("TOWER_KNOLL_BASELINE")=="1";
            if(!Path.IsPathFullyQualified(output))throw new InvalidOperationException("Capture destination missing.");
            Directory.CreateDirectory(output);
            var session=new SettlementSession(expandedWorld:true,riverFrontier:true);
            var world=new SettlementView{Session=session};
            root.AddChild(world); world.SetProcess(false);
            var camera=world.GetChildren().OfType<Camera3D>().Single();
            var material=typeof(SettlementView).GetField("rockKnollMaterial",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(world) as Material;
            var before=session.Fingerprint();
            Vector2? target=null;
            SettlementTile rockTile=default, groundTile=default;
            foreach(var rock in world.GetChildren().OfType<MeshInstance3D>().Where(n=>n.MaterialOverride==material)
                .OrderByDescending(n=>session.Region.OwnsTile(new(Mathf.FloorToInt(n.Position.X),Mathf.FloorToInt(n.Position.Z)))))
            {
                var faces=rock.Mesh.GetFaces();
                var cap=rock.ToGlobal((faces[^3]+faces[^2]+faces[^1])/3f);
                world.PanCameraTo(rock.Position);
                var pixel=camera.UnprojectPosition(cap);
                var origin=camera.ProjectRayOrigin(pixel); var dir=camera.ProjectRayNormal(pixel);
                var ground=origin-dir*(origin.Y/dir.Y);
                rockTile=new(Mathf.FloorToInt(rock.Position.X),Mathf.FloorToInt(rock.Position.Z));
                groundTile=new(Mathf.FloorToInt(ground.X),Mathf.FloorToInt(ground.Z));
                if(groundTile!=rockTile && session.Region.ContainsTile(groundTile)){target=pixel;break;}
            }
            if(target==null)throw new InvalidOperationException("No cap projects into an adjacent cell.");
            var originPx=camera.ProjectRayOrigin(target.Value);
            var axis=camera.ProjectRayNormal(target.Value);
            var anchor=originPx-axis*(originPx.Y/axis.Y);
            foreach(float zoom in new[]{8f,14f})
            {
                world.SetCameraZoom(zoom);
                using var mouse=new InputEventMouseButton
                    {ButtonIndex=MouseButton.Left,Pressed=true,Position=camera.UnprojectPosition(anchor)};
                world._UnhandledInput(mouse);
                var expect=baseline?groundTile:rockTile;
                if(world.SelectedTile!=expect || !world.SelectionOutlineVisible)
                    throw new InvalidOperationException($"Zoom {zoom}: clicked {world.SelectedTile}, expected {expect}; outline={world.SelectionOutlineVisible}.");
                await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var image=root.GetViewport().GetTexture().GetImage();
                if(image.IsEmpty()||image.GetWidth()!=1280||image.GetHeight()!=800||
                   image.SavePng(Path.Combine(output,$"knoll-{zoom:F0}.png"))!=Error.Ok)
                    throw new InvalidOperationException("Expected a native 1280x800 capture.");
                GD.Print($"TOWER_KNOLL_RENDER_SHOT zoom={zoom:F0} pixel={mouse.Position.X:F0},{mouse.Position.Y:F0}");
            }
            if(before!=session.Fingerprint())throw new InvalidOperationException("Capture altered settlement state.");
            GD.Print("TOWER_KNOLL_REAL_RENDER_OK two-zooms");
            tree.Quit(0);
        }
        catch(Exception ex){GD.PushError(ex.ToString());tree.Quit(1);}
    }
}
