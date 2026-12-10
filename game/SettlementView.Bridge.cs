using Godot;
using Tower.Core;
using System.Collections.Generic;

namespace Tower.Game;

public partial class SettlementView
{
    public const string BridgeBuildType="bridge";
    private const float BridgeDeckY=.31f;
    private readonly Dictionary<SettlementTile,Node3D> bridgeArt=new();
    public bool SelectedBridge=>selected is SettlementTile tile && Session.HasBridge(tile);
    internal int RenderedBridges=>bridgeArt.Count;

    private float TransportVehicleY(SettlementTile tile)
    {
        if(!Session.HasBridge(tile))return .045f;
        return SettlementSession.BridgeDeckRow(tile.Z)?BridgeDeckY+.003f:(RoadY+BridgeDeckY)*.5f+.003f;
    }

    private void DrawBridge(SettlementTile anchor)
    {
        if(bridgeArt.ContainsKey(anchor))return;
        var node=new Node3D {Name="River bridge"};
        AddChild(node);bridgeArt.Add(anchor,node);
        float x=anchor.X+.5f;
        float north=StartingRegion.FrontierRiverStartZ,south=StartingRegion.FrontierRiverEndZ;
        var wood=new Color("#877055");
        var edge=new Color("#625143");
        var stone=new Color("#77756a");
        var boards=new[]{new Color("#a38b68"),new Color("#997c59"),new Color("#94785c")};
        // Blocky stone shoes meet the slopes without claiming additional cells.
        foreach(float z in new[]{north+.15f,south-.15f})
        {
            Box(new(x,.005f,z),new(.77f,.49f,.26f),stone,node);
            Box(new(x,.238f,z),new(.81f,.10f,.31f),new Color("#8e8876"),node);
        }
        foreach(float side in new[]{-.32f,.32f})
        {
            Box(new(x+side,.218f,(north+south)*.5f),new(.12f,.14f,south-north),edge,node);
            Box(new(x+side,.49f,(north+south)*.5f),new(.08f,.09f,south-north),wood,node);
            for(int i=0;i<=4;i++)
                Box(new(x+side,.424f,north+.12f+i*.94f),new(.095f,.27f,.105f),edge,node);
        }
        Box(new(x,BridgeDeckY-.073f,(north+south)*.5f),new(RoadHalfWidth*2,.125f,south-north),wood,node);
        for(int i=0;i<16;i++)
            Box(new(x+(i%2==0?.004f:-.004f),BridgeDeckY-.022f,north+(i+.5f)*.25f),
                new(.745f,.044f,.236f),boards[i%boards.Length],node);
        Ramp(north-1,north,RoadY,BridgeDeckY);
        Ramp(south,south+1,BridgeDeckY,RoadY);
        foreach(var tile in SettlementSession.BridgeFootprint(anchor))RefreshRoadTileAndNeighbors(tile);

        void Ramp(float z0,float z1,float y0,float y1)
        {
            using var tool=new SurfaceTool();tool.Begin(Mesh.PrimitiveType.Triangles);
            void V(float dx,float y,float z){tool.AddVertex(new(x+dx,y,z));}
            // Match the existing narrow road's edge connector exactly.
            V(-RoadHalfWidth,y0,z0);V(RoadHalfWidth,y0,z0);V(RoadHalfWidth,y1,z1);
            V(-RoadHalfWidth,y0,z0);V(RoadHalfWidth,y1,z1);V(-RoadHalfWidth,y1,z1);
            tool.GenerateNormals();
            node.AddChild(new MeshInstance3D{Mesh=tool.Commit(),MaterialOverride=Material(wood)});
        }
    }

    // Exercise the actual emitted geometry in headless smoke without
    // keeping a fake crossing in any settlement or save.
    internal bool VerifyBridgeArt()
    {
        var anchor=new SettlementTile(0,StartingRegion.FrontierRiverStartZ);
        DrawBridge(anchor);
        var parts=bridgeArt[anchor].GetChildren();
        int ramps=0,meshes=0;
        bool exact=true;
        foreach(var part in parts)
            if(part is MeshInstance3D visual)
            {
                meshes++;
                var bounds=visual.GetAabb();
                var min=bounds.Position+visual.Position;
                var max=bounds.End+visual.Position;
                exact &= min.X>=0 && max.X<=1 &&
                    min.Z>=StartingRegion.FrontierRiverStartZ-1 && max.Z<=StartingRegion.FrontierRiverEndZ+1;
                if(visual.Mesh is ArrayMesh)
                {
                    ramps++;
                    exact &= Mathf.IsEqualApprox(min.Y,RoadY) && Mathf.IsEqualApprox(max.Y,BridgeDeckY);
                }
            }
        RemoveBridgeArt(anchor);
        return exact && ramps==2 && meshes>=20 && bridgeArt.Count==0;
    }

    private void RemoveBridgeArt(SettlementTile anchor)
    {
        if(bridgeArt.Remove(anchor,out var node)){RemoveChild(node);node.QueueFree();}
        foreach(var tile in SettlementSession.BridgeFootprint(anchor))RefreshRoadTileAndNeighbors(tile);
    }
}
