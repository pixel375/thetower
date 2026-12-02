using Godot;
using Tower.Core;
using System;

namespace Tower.Game;

/// <summary>Original primitive-mesh terrain preview; not the final art or construction UI.</summary>
public partial class SettlementView : Node3D
{
    private readonly StartingRegion region = new();
    private Camera3D camera = null!;
    private MeshInstance3D highlight = null!;
    private Vector3 focus = new(8, 0, 8);
    public event Action<SettlementTile, PlacementResult>? TileSelected;
    public int RenderedDeposits { get; private set; }
    public bool IsReady => camera != null && highlight != null && RenderedDeposits == region.Deposits.Count;

    public override void _Ready()
    {
        var light = new DirectionalLight3D { RotationDegrees = new Vector3(-55, -35, 0), LightEnergy = 1.2f, ShadowEnabled = true };
        AddChild(light);
        for (int z = -1; z <= 1; z++)
            for (int x = -1; x <= 1; x++)
                Box(new Vector3(x * 16 + 8, -.18f, z * 16 + 8), new Vector3(15.94f, .3f, 15.94f),
                    x == 0 && z == 0 ? new Color("#6e9758") : new Color("#465b48"));
        var line = new Color("#506f44");
        for (int i = 0; i <= StartingRegion.PlotSize; i++)
        {
            Box(new Vector3(i, .005f, 8), new Vector3(.025f, .025f, 16), line);
            Box(new Vector3(8, .005f, i), new Vector3(16, .025f, .025f), line);
        }
        for (int z = 0; z < StartingRegion.PlotSize; z++)
            for (int x = 0; x < StartingRegion.PlotSize; x++)
            {
                var pos = new Vector3(x + .5f, 0, z + .5f);
                switch (region.TerrainAt(new(x, z)))
                {
                    case SettlementTerrain.Vegetation: Tree(pos); break;
                    case SettlementTerrain.Rock:
                        Box(pos + new Vector3(0, .32f, 0), new Vector3(.84f, .65f, .84f), new Color("#66716e")); break;
                }
            }
        foreach (var deposit in region.Deposits)
        {
            var p = new Vector3(deposit.Tile.X + .5f, 0, deposit.Tile.Z + .5f);
            Box(p + new Vector3(0, .045f, 0), new Vector3(.94f, .08f, .94f), new Color("#304f3d"));
            if (deposit.ResourceId == "wood") Tree(p);
            else
            {
                var color = deposit.ResourceId switch { "copper" => new Color("#c27b43"), "iron" => new Color("#858fa0"), _ => new Color("#a5a69c") };
                Box(p + new Vector3(-.12f, .26f, 0), new Vector3(.55f, .48f, .65f), color);
                Box(p + new Vector3(.23f, .15f, .2f), new Vector3(.32f, .27f, .35f), color);
            }
            RenderedDeposits++;
        }
        // HQ covers the same 2x2 cells reserved in the pure world model.
        Box(new Vector3(8, .18f, 8), new Vector3(1.96f, .36f, 1.96f), new Color("#37495c"));
        Box(new Vector3(8, .95f, 8), new Vector3(1.5f, 1.2f, 1.5f), new Color("#c3b49a"));
        Box(new Vector3(8, 1.64f, 8), new Vector3(1.7f, .2f, 1.7f), new Color("#435b75"));
        Box(new Vector3(8, 1.95f, 8), new Vector3(.7f, .45f, .7f), new Color("#7198b5"));
        highlight = Box(new Vector3(0, .08f, 0), new Vector3(.9f, .07f, .9f), new Color("#82e5a0"));
        highlight.Visible = false;
        camera = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = 24f };
        AddChild(camera);
        ResetCamera();
        camera.Current = true;
    }

    public void ResetCamera()
    {
        focus = new Vector3(8, 0, 8);
        camera.Size = 24f;
        PositionCamera();
    }

    private void PositionCamera()
    {
        camera.Position = focus + new Vector3(16, 25, 22);
        camera.LookAt(focus, Vector3.Up);
    }

    public override void _Process(double delta)
    {
        if (camera == null) return;
        float x = 0, z = 0;
        if (Input.IsPhysicalKeyPressed(Key.A) || Input.IsPhysicalKeyPressed(Key.Left)) x--;
        if (Input.IsPhysicalKeyPressed(Key.D) || Input.IsPhysicalKeyPressed(Key.Right)) x++;
        if (Input.IsPhysicalKeyPressed(Key.W) || Input.IsPhysicalKeyPressed(Key.Up)) z--;
        if (Input.IsPhysicalKeyPressed(Key.S) || Input.IsPhysicalKeyPressed(Key.Down)) z++;
        if (x == 0 && z == 0) return;
        var right = camera.GlobalTransform.Basis.X; right.Y = 0;
        var back = camera.GlobalTransform.Basis.Z; back.Y = 0;
        var move = (right.Normalized() * x + back.Normalized() * z).Normalized();
        focus += move * (float)delta * camera.Size * .65f;
        focus.X = Math.Clamp(focus.X, -8f, 24f); focus.Z = Math.Clamp(focus.Z, -8f, 24f);
        PositionCamera();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (camera == null || @event is not InputEventMouseButton mouse || !mouse.Pressed) return;
        if (mouse.ButtonIndex == MouseButton.WheelUp || mouse.ButtonIndex == MouseButton.WheelDown)
        {
            camera.Size = Math.Clamp(camera.Size * (mouse.ButtonIndex == MouseButton.WheelUp ? .88f : 1.14f), 8f, 44f);
            GetViewport().SetInputAsHandled();
            return;
        }
        if (mouse.ButtonIndex != MouseButton.Left) return;
        var origin = camera.ProjectRayOrigin(mouse.Position);
        var direction = camera.ProjectRayNormal(mouse.Position);
        if (Math.Abs(direction.Y) < .0001f) return;
        float distance = -origin.Y / direction.Y;
        if (distance < 0) return;
        var point = origin + direction * distance;
        var tile = new SettlementTile(Mathf.FloorToInt(point.X), Mathf.FloorToInt(point.Z));
        var result = region.CheckPlacement(tile, 1, 1);
        highlight.Visible = StartingRegion.InPreview(tile);
        highlight.Position = new Vector3(tile.X + .5f, .08f, tile.Z + .5f);
        highlight.MaterialOverride = Material(result == PlacementResult.Allowed ? new Color("#82e5a0") : new Color("#ee8475"));
        TileSelected?.Invoke(tile, result);
        GetViewport().SetInputAsHandled();
    }

    private static StandardMaterial3D Material(Color color) => new() { AlbedoColor = color, Roughness = .9f };
    private MeshInstance3D Box(Vector3 position, Vector3 size, Color color)
    {
        var node = new MeshInstance3D { Mesh = new BoxMesh { Size = size }, Position = position, MaterialOverride = Material(color) };
        AddChild(node);
        return node;
    }
    private void Tree(Vector3 position)
    {
        Box(position + new Vector3(0, .3f, 0), new Vector3(.18f, .6f, .18f), new Color("#78543a"));
        Box(position + new Vector3(0, .8f, 0), new Vector3(.72f, .8f, .72f), new Color("#285b39"));
    }
}
