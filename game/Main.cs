using Godot;

namespace Tower.Game;

/// <summary>Development bootstrap. No gameplay state or reward logic.</summary>
public partial class Main : Control
{
    public override void _Ready()
    {
        // Deliberately opt-in: the normal game never exits because it is headless.
        if (System.Array.Exists(OS.GetCmdlineUserArgs(), arg => arg == "--smoke-test"))
        {
            GD.Print("TOWER_BOOTSTRAP_SMOKE_OK");
            GetTree().Quit(0);
            return;
        }

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(center);
        var column = new VBoxContainer();
        column.Alignment = BoxContainer.AlignmentMode.Center;
        column.AddThemeConstantOverride("separation", 12);
        center.AddChild(column);

        var title = new Label { Text = "THE TOWER", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 44);
        column.AddChild(title);
        var detail = new Label
        {
            Text = "Development build · Technical foundation\nGameplay is not implemented yet.",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        detail.AddThemeFontSizeOverride("font_size", 18);
        column.AddChild(detail);
        var exit = new Button { Text = "Exit" };
        exit.Pressed += () => GetTree().Quit();
        column.AddChild(exit);
        exit.GrabFocus();
    }
}
