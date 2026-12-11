using Godot;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Tower.Core;
namespace Tower.Game;
internal static class BentFlowCapture
{
    internal static async void Start(Node root)
    {
        var tree=root.GetTree();
        try
        {
            if(DisplayServer.GetName()=="headless")throw new InvalidOperationException("Real graphics required.");
            string output=OS.GetEnvironment("TOWER_ART_CAPTURE");
            if(!Path.IsPathFullyQualified(output))throw new InvalidOperationException("Capture folder missing.");
            Directory.CreateDirectory(output);
            foreach(var bent in new[]{true,false})
            {
                var session=new SettlementSession(expandedWorld:true,riverFrontier:true,riverBends:bent);
                string before=session.Fingerprint();
                var world=new SettlementView{Session=session};
                root.AddChild(world);world.SetProcess(false);
                var region=session.Region;
                int x=Enumerable.Range(-10,21).OrderBy(x=>Math.Abs(x)).First(x=>!bent||!region.IsStraightRiverStation(x));
                region.TryGetRiverCrossSection(x,out int north,out int south);
                var field=typeof(SettlementView).GetField("riverMaterial",BindingFlags.Instance|BindingFlags.NonPublic)!;
                var material=(ShaderMaterial)field.GetValue(world)!;
                if(material.Shader==null)throw new InvalidOperationException("Current shader missing.");
                world.PanCameraTo(new Vector3(x,0,(north+south)*.5f));
                foreach(float zoom in new[]{8f,14f})
                {
                    world.SetCameraZoom(zoom);
                    for(int frame=0;frame<2;frame++)
                    {
                        material.SetShaderParameter("qa_time",3.5f+frame*.75f);
                        await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                        await root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                        using var img=root.GetViewport().GetTexture().GetImage();
                        if(img.IsEmpty()||img.GetWidth()!=1280||img.GetHeight()!=800||
                            img.SavePng(Path.Combine(output,$"{(bent?"bend":"straight")}-{zoom:F0}-{frame}.png"))!=Error.Ok)
                            throw new InvalidOperationException("Expected actual 1280x800 native image.");
                    }
                }
                if(before!=session.Fingerprint())throw new InvalidOperationException("Capture modified fixture.");
                root.RemoveChild(world);world.QueueFree();
            }
            GD.Print("TOWER_BENT_FLOW_REAL_RENDER_OK layouts=2 zooms=2 phases=2");
            tree.Quit(0);
        }
        catch(Exception failure){GD.PushError(failure.ToString());tree.Quit(1);}
    }
}
