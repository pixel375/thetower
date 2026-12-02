using Godot;
using Tower.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Tower.Game;

/// <summary>Isolated development battlefield preview; not an eligible expedition.
/// No settlement stock, rewards, XP or persistent progression are connected.</summary>
public partial class ExpeditionView : Control
{
    public ExpeditionRun Run { get; } = new(ExpeditionPlan.Starter);
    public event Action? ReturnRequested;
    private Node3D terrain = null!;
    private Camera3D camera = null!;
    private Label health = null!, wave = null!, composition = null!, status = null!;
    private Button start = null!, pause = null!;
    private readonly Dictionary<long, (Node3D Root, MeshInstance3D HealthBar)> enemies = new();
    private readonly Dictionary<int, Button> speedButtons = new();
    private int resumeSpeed = 1;
    private Vector3 focus = new(12, 0, 8);
    public int RenderedEnemies => enemies.Count;
    public int RenderedSegments { get; private set; }
    public bool IsReady => camera != null && RenderedSegments == Run.Plan.Route.Points.Count - 1;
    public string HealthText => health.Text;
    public string WaveText => wave.Text;
    public bool CanStart => !start.Disabled;
    public bool HasCurrentCamera => camera.Current;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        terrain = new Node3D();
        AddChild(terrain);
        terrain.AddChild(new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-55, -25, 0), LightEnergy = 1.25f, ShadowEnabled = true
        });
        Box(terrain, new(12,-.18f,8), new(27,.3f,19), new Color("#688950"));
        var points = Run.Plan.Route.Points;
        for (int i = 1; i < points.Count; i++)
        {
            Vector3 a = ToWorld(points[i-1]), b = ToWorld(points[i]);
            var size = new Vector3(Math.Abs(b.X-a.X)+1.35f,.1f,Math.Abs(b.Z-a.Z)+1.35f);
            Box(terrain,(a+b)*.5f+new Vector3(0,.01f,0),size,new Color("#baa47e"));
            RenderedSegments++;
        }
        Box(terrain, ToWorld(points[0])+new Vector3(0,.4f,0),new(1.3f,.8f,1.6f),new Color("#795b48"));
        var end = ToWorld(points[^1]);
        Box(terrain,end+new Vector3(0,.25f,0),new(2.3f,.5f,2.3f),new Color("#344a59"));
        Box(terrain,end+new Vector3(0,1,0),new(1.8f,1.5f,1.8f),new Color("#aab6b7"));
        Box(terrain,end+new Vector3(0,1.85f,0),new(2,.2f,2),new Color("#49677c"));
        camera = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal };
        terrain.AddChild(camera);
        FitMap();
        camera.MakeCurrent();

        var header = Panel(LayoutPreset.CenterTop,-290,16,290,16);
        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation",24);
        header.AddChild(top);
        health = new Label();
        wave = new Label();
        top.AddChild(health);
        top.AddChild(wave);
        top.AddChild(new Label { Text = Tr("expedition.coins_unavailable") });

        var side = Panel(LayoutPreset.TopRight,-310,76,-16,76);
        var rows = new VBoxContainer();
        side.AddChild(rows);
        rows.AddChild(new Label { Text = Tr("expedition.preview_title") });
        var notice = new Label { Text = Tr("expedition.preview_notice"), AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(250,0) };
        rows.AddChild(notice);
        status = new Label();
        rows.AddChild(status);
        composition = new Label();
        rows.AddChild(composition);
        start = new Button { Text = Tr("expedition.start_wave") };
        start.Pressed += () => StartWave();
        rows.AddChild(start);
        var auto = new CheckButton { Text = Tr("expedition.auto") };
        auto.Toggled += enabled => { Run.SetAuto(enabled); RefreshHud(); };
        rows.AddChild(auto);
        var speeds = new HBoxContainer();
        rows.AddChild(speeds);
        pause = new Button { Text = Tr("expedition.pause") };
        pause.Pressed += TogglePause;
        speeds.AddChild(pause);
        foreach (int value in new[] { 1,2,4 })
        {
            int speed = value;
            var button = new Button { Text = speed + "×", ToggleMode = true };
            button.Pressed += () => SetSpeed(speed);
            speedButtons.Add(speed,button);
            speeds.AddChild(button);
        }
        var fit = new Button { Text = Tr("expedition.fit_map") };
        fit.Pressed += FitMap;
        rows.AddChild(fit);
        var back = new Button { Text = Tr("expedition.return") };
        back.Pressed += () => ReturnRequested?.Invoke();
        rows.AddChild(back);
        RefreshHud();
    }

    private PanelContainer Panel(LayoutPreset anchor,float left,float top,float right,float bottom)
    {
        var panel = new PanelContainer();
        AddChild(panel);
        panel.SetAnchorsAndOffsetsPreset(anchor);
        panel.OffsetLeft=left; panel.OffsetTop=top; panel.OffsetRight=right; panel.OffsetBottom=bottom;
        var style = new StyleBoxFlat
        {
            BgColor = new Color("#223035ee"), BorderColor = new Color("#49616b"),
            ContentMarginLeft=12, ContentMarginRight=12, ContentMarginTop=10, ContentMarginBottom=10
        };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(8);
        panel.AddThemeStyleboxOverride("panel",style);
        return panel;
    }

    public bool StartWave()
    {
        bool started = Run.StartWave();
        RefreshHud();
        return started;
    }

    public void SetSpeed(int speed)
    {
        Run.SetSpeed(speed);
        if (speed != 0) resumeSpeed=speed;
        RefreshHud();
    }

    private void TogglePause() => SetSpeed(Run.Speed == 0 ? resumeSpeed : 0);

    public long AdvancePreview(TimeSpan elapsed)
    {
        long ticks = Run.AdvanceHost(elapsed);
        if (ticks != 0)
        {
            SyncEnemies();
            RefreshHud();
        }
        return ticks;
    }

    public override void _Process(double delta)
    {
        AdvancePreview(TimeSpan.FromSeconds(delta));
        var focused = GetViewport().GuiGetFocusOwner();
        if (focused is LineEdit || focused is TextEdit) return;
        bool arrows=focused==null;
        float x=0,z=0;
        if(Input.IsPhysicalKeyPressed(Key.A)||(arrows&&Input.IsPhysicalKeyPressed(Key.Left))) x--;
        if(Input.IsPhysicalKeyPressed(Key.D)||(arrows&&Input.IsPhysicalKeyPressed(Key.Right))) x++;
        if(Input.IsPhysicalKeyPressed(Key.W)||(arrows&&Input.IsPhysicalKeyPressed(Key.Up))) z--;
        if(Input.IsPhysicalKeyPressed(Key.S)||(arrows&&Input.IsPhysicalKeyPressed(Key.Down))) z++;
        if(x!=0||z!=0) Pan(new Vector2(x,z).Normalized()*camera.Size*(float)delta*.65f);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion motion && Input.IsMouseButtonPressed(MouseButton.Middle))
        {
            Pan(-motion.Relative*camera.Size/Math.Max(1f,GetViewportRect().Size.Y));
            GetViewport().SetInputAsHandled();
        }
        else if (@event is InputEventMouseButton mouse && mouse.Pressed &&
            mouse.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            camera.Size=Math.Clamp(camera.Size*(mouse.ButtonIndex==MouseButton.WheelUp?.88f:1.14f),9f,42f);
            GetViewport().SetInputAsHandled();
        }
    }

    public void FitMap()
    {
        focus=new Vector3(12,0,8);
        camera.Size=25f;
        PositionCamera();
    }
    private void Pan(Vector2 delta)
    {
        focus.X=Math.Clamp(focus.X+delta.X,-2f,26f);
        focus.Z=Math.Clamp(focus.Z+delta.Y,-2f,18f);
        PositionCamera();
    }
    private void PositionCamera()
    {
        camera.Position=focus+new Vector3(0,24,18);
        camera.LookAt(focus,Vector3.Up);
    }

    private void RefreshHud()
    {
        health.Text=string.Format(Tr("expedition.health"),Run.Health,Run.MaximumHealth);
        wave.Text=Run.EncounterIndex==10 ? Tr("expedition.final") : string.Format(Tr("expedition.wave"),Run.EncounterIndex+1);
        status.Text=Run.Phase switch
        {
            ExpeditionPhase.Completed=>Tr("expedition.completed"),
            ExpeditionPhase.Failed=>Tr("expedition.failed"),
            ExpeditionPhase.Preparation=>Tr("expedition.preparation"),
            _=>Run.Speed==0?Tr("expedition.paused"):Tr("expedition.active")
        };
        int upcoming=Run.EncounterIndex+(Run.Phase==ExpeditionPhase.Active?1:0);
        composition.Text="";
        if((Run.Phase is ExpeditionPhase.Preparation or ExpeditionPhase.Active) && upcoming<Run.Plan.Encounters.Count)
        {
            composition.Text=Tr("expedition.upcoming")+"\n"+string.Join("\n",
                Run.Plan.Encounters[upcoming].Spawns.GroupBy(s=>s.EnemyId,StringComparer.Ordinal)
                    .OrderBy(g=>g.Key,StringComparer.Ordinal).Select(g=>EnemyName(g.Key)+" × "+g.Count()));
        }
        start.Disabled=Run.Phase!=ExpeditionPhase.Preparation;
        bool terminal=Run.Phase is ExpeditionPhase.Completed or ExpeditionPhase.Failed;
        pause.Disabled=terminal;
        pause.Text=Run.Speed==0?Tr("expedition.resume"):Tr("expedition.pause");
        foreach(var pair in speedButtons)
        {
            pair.Value.Disabled=terminal;
            pair.Value.SetPressedNoSignal(Run.Speed==pair.Key);
        }
    }

    private string EnemyName(string id)=>id switch
    {
        "scout"=>Tr("expedition.enemy_scout"),
        "guard"=>Tr("expedition.enemy_guard"),
        _=>Tr("expedition.enemy_final")
    };
    private static Vector3 ToWorld(BattlefieldPoint point)=>new(point.X/1000f,0,point.Z/1000f);

    private void SyncEnemies()
    {
        var live = new HashSet<long>(Run.ActiveEnemies.Select(e=>e.Id));
        foreach(long id in enemies.Keys.ToArray())
        {
            if(live.Contains(id)) continue;
            var root=enemies[id].Root;
            root.Visible=false;
            root.QueueFree();
            enemies.Remove(id);
        }
        foreach(var enemy in Run.ActiveEnemies)
        {
            var def=Run.Plan.Enemies[enemy.TypeId];
            if(!enemies.TryGetValue(enemy.Id,out var visual))
            {
                var root=new Node3D();
                terrain.AddChild(root);
                float size=def.FinalBoss?1.15f:enemy.TypeId=="guard"?.82f:.55f;
                var color=def.FinalBoss?new Color("#9d5161"):enemy.TypeId=="guard"?new Color("#b67b48"):new Color("#c76350");
                Box(root,new(0,size*.5f+.06f,0),new(size,size,size),color);
                Box(root,new(0,size+.2f,0),new(1.15f,.07f,.18f),new Color("#30382f"));
                var bar=Box(root,new(0,size+.25f,0),new(1.1f,.05f,.14f),new Color("#94d080"));
                visual=(root,bar);
                enemies.Add(enemy.Id,visual);
            }
            visual.Root.Position=ToWorld(Run.Plan.Route.PositionAt(enemy.Distance));
            visual.HealthBar.Scale=new Vector3((float)enemy.Health/def.Health,1,1);
        }
    }
    public Vector3 EnemyPosition(long id)=>enemies[id].Root.Position;

    private static MeshInstance3D Box(Node3D parent,Vector3 position,Vector3 size,Color color)
    {
        var node=new MeshInstance3D
        {
            Position=position, Mesh=new BoxMesh { Size=size },
            MaterialOverride=new StandardMaterial3D { AlbedoColor=color,Roughness=.9f }
        };
        parent.AddChild(node);
        return node;
    }
}
