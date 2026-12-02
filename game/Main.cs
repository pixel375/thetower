using Godot;

namespace Tower.Game;

/// <summary>First settlement terrain preview and local diagnostic controls.</summary>
public partial class Main : Control
{
    public override void _Ready()
    {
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
        world.TileSelected += (_, result) =>
        {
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
        exit.GrabFocus();

        // Test actual scene construction, translation import and referenced core assembly.
        // These are harmless development checks; never grant resources or alter save state.
        if (smoke)
        {
            var random = new Tower.Core.DeterministicRandom(0);
            if (title.Text != "THE TOWER" || exit.Text != "Exit" ||
                detail.Text != "Development build · Starting settlement" ||
                explanation.Text != "Terrain preview · Construction coming next." || !world.IsReady || world.RenderedDeposits != 4 ||
                instructions.Text != "WASD / arrows: pan · Wheel: zoom" ||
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
