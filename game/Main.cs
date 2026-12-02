using Godot;

namespace Tower.Game;

/// <summary>First settlement terrain preview and local diagnostic controls.</summary>
public partial class Main : Control
{
    public override void _Ready()
    {
        // CSV import generates the translation before runtime; load here rather than
        // asking the engine to load a not-yet-imported resource on a clean editor boot.
        var english = GD.Load<Translation>("res://i18n/bootstrap.en.translation");
        if (english != null) TranslationServer.AddTranslation(english);
        bool smoke = System.Array.Exists(OS.GetCmdlineUserArgs(), arg => arg == "--smoke-test");
        if (smoke)
            TranslationServer.SetLocale("en");

        MouseFilter = MouseFilterEnum.Ignore;
        var world = new SettlementView();
        AddChild(world);
        var center = new PanelContainer { Position = new Vector2(16, 16) };
        AddChild(center);
        var column = new VBoxContainer();
        column.Alignment = BoxContainer.AlignmentMode.Center;
        column.AddThemeConstantOverride("separation", 12);
        center.AddChild(column);

        var title = new Label { Text = Tr("bootstrap.title"), HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 28);
        column.AddChild(title);
        var detail = new Label { Text = Tr("bootstrap.detail"), HorizontalAlignment = HorizontalAlignment.Center };
        detail.AddThemeFontSizeOverride("font_size", 18);
        column.AddChild(detail);
        var explanation = new Label { Text = Tr("bootstrap.not_playable"), HorizontalAlignment = HorizontalAlignment.Center };
        column.AddChild(explanation);
        var instructions = new Label { Text = Tr("settlement.controls") };
        column.AddChild(instructions);
        var selection = new Label { Text = Tr("settlement.select") };
        column.AddChild(selection);
        var footprint = new CheckButton { Text = Tr("settlement.large_footprint") };
        column.AddChild(footprint);
        footprint.Toggled += world.SetFootprint;
        var rotate = new Button { Text = Tr("settlement.rotate") };
        rotate.Pressed += world.RotateFootprint;
        column.AddChild(rotate);
        var clear = new Button { Text = Tr("settlement.clear_preview"), Disabled = true };
        clear.Pressed += () => world.ClearSelectedVegetation();
        column.AddChild(clear);
        var resource = new Label();
        column.AddChild(resource);
        world.TileSelected += (_, result) =>
        {
            clear.Disabled = !world.CanClearSelected;
            resource.Text = world.SelectedResource switch
            {
                "wood" => Tr("settlement.resource_wood"),
                "stone" => Tr("settlement.resource_stone"),
                "copper" => Tr("settlement.resource_copper"),
                "iron" => Tr("settlement.resource_iron"),
                _ => ""
            };
            selection.Text = result switch
            {
                Tower.Core.PlacementResult.Allowed => Tr("settlement.allowed"),
                Tower.Core.PlacementResult.Unowned => Tr("settlement.unowned"),
                Tower.Core.PlacementResult.Occupied => Tr("settlement.occupied"),
                Tower.Core.PlacementResult.ProtectedDeposit => Tr("settlement.deposit"),
                Tower.Core.PlacementResult.Unsuitable => Tr("settlement.rock"),
                Tower.Core.PlacementResult.NeedsClearing => Tr("settlement.vegetation"),
                _ => Tr("settlement.outside")
            };
        };
        var reset = new Button { Text = Tr("settlement.reset_camera") };
        reset.Pressed += world.ResetCamera;
        column.AddChild(reset);
        var privacy = new Label { Text = Tr("bootstrap.diagnostics_info"), HorizontalAlignment = HorizontalAlignment.Center };
        column.AddChild(privacy);
        var diagnostics = new Button { Text = Tr("bootstrap.diagnostics_export") };
        column.AddChild(diagnostics);
        var reportStatus = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        column.AddChild(reportStatus);
        diagnostics.Pressed += () =>
        {
            try
            {
                // Pressing this disclosed, local-only action is explicit consent.
                Tower.Core.DiagnosticReportWriter.Write(ProjectSettings.GlobalizePath("user://"), true);
                reportStatus.Text = Tr("bootstrap.diagnostics_saved");
            }
            catch (System.Exception)
            {
                reportStatus.Text = Tr("bootstrap.diagnostics_failed");
            }
        };
        var exit = new Button { Text = Tr("bootstrap.exit") };
        exit.Pressed += () => GetTree().Quit();
        column.AddChild(exit);
        // Keep arrow keys available for camera movement before a control is focused.

        // Smoke exercises a disposable in-memory preview; it never writes saves or grants resources.
        if (smoke)
        {
            var random = new Tower.Core.DeterministicRandom(0);
            bool inspection = world.InspectTile(new(1, 5)) == Tower.Core.PlacementResult.NeedsClearing &&
                !clear.Disabled && world.ClearSelectedVegetation() && clear.Disabled &&
                world.InspectTile(new(1, 5)) == Tower.Core.PlacementResult.Allowed;
            world.SetFootprint(true);
            bool rotation = world.InspectTile(new(6, 7)) == Tower.Core.PlacementResult.Occupied;
            world.RotateFootprint();
            rotation = rotation && world.InspectTile(new(6, 7)) == Tower.Core.PlacementResult.Allowed;
            world.SetFootprint(false);
            world.InspectTile(new(3, 3));
            if (title.Text != "THE TOWER" || exit.Text != "Exit" ||
                detail.Text != "Development build · Starting settlement" ||
                explanation.Text != "Terrain preview · Construction coming next." || !world.IsReady || world.RenderedDeposits != 12 || english == null || !inspection || !rotation ||
                resource.Text != "Wood deposit" || !clear.Disabled ||
                instructions.Text != "WASD / arrows / middle drag: pan · Wheel: zoom" ||
                reset.Text != "Reset camera" ||
                random.NextUInt64() != 0xE220A8397B1DCDAFUL ||
                Tower.Core.PrototypeContent.LoadEmbedded().ContentVersion != "bootstrap-v1" ||
                diagnostics.Text != "Export local diagnostic report" ||
                privacy.Text != "Includes version and test data only. Replaces the previous local report." ||
                Tr("bootstrap.diagnostics_saved").ToString() != "Saved to the game data folder: tower-diagnostics.json" ||
                Tr("bootstrap.diagnostics_failed").ToString() != "Diagnostic report could not be saved." ||
                Godot.FileAccess.FileExists("res://content/bootstrap.json") ||
                Godot.FileAccess.FileExists("res://tools/verification-spike/parity.php") ||
                Godot.FileAccess.FileExists("res://tests/Tower.Core.Checks/Program.cs"))
            {
                GD.PushError("Bootstrap localization or core assembly check failed.");
                GetTree().Quit(1);
                return;
            }
            GD.Print("TOWER_BOOTSTRAP_SMOKE_OK");
            GetTree().Quit(0);
        }
    }
}
