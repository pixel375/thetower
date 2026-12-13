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
    // Disposable preview eligibility only; no actual civilization unlock.
    public ExpeditionRun Run { get; private set; } = new(ExpeditionPlan.Starter,
        permanentTierSnapshot: new Dictionary<string,TowerTiers> { [BattleTowerCatalog.Starter.Id] = new(5,5,5) });
    public void ConfigureHeadquarters(HeadquartersCombatSnapshot headquarters)
    {
        if(IsInsideTree()) throw new InvalidOperationException("Configure before entering scene tree.");
        Run=new ExpeditionRun(ExpeditionPlan.Starter,
            permanentTierSnapshot:new Dictionary<string,TowerTiers>{[BattleTowerCatalog.Starter.Id]=new(5,5,5)},
            headquarters:headquarters,previewRewards:true);
    }
    public void ConfigureDefenseSmoke(ExpeditionPlan plan, string? towerId = null)
    {
        if(IsInsideTree()) throw new InvalidOperationException("Configure before entering scene tree.");
        Run=new ExpeditionRun(plan, selectedLoadout: towerId==null?null:new[]{towerId});
    }
    public void ConfigureOwnedRun(ExpeditionRun run,int tier=1,int level=1)
    {
        if(IsInsideTree() || !run.RewardPreviewEnabled) throw new InvalidOperationException("Invalid owned expedition.");
        Run=run;
        connected=true;
        connectedTier=tier;
        connectedLevel=level;
    }
    private bool connected;
    private int connectedTier=1;
    private int connectedLevel=1;
    public string ExpeditionIdentityText=>string.Format(Tr("expedition.connected_tier"),connectedLevel,connectedTier);
    public event Action? ProgressChanged;
    public Func<bool>? CheckpointBoundary { get; set; }
    public event Action? ReturnRequested;
    public event Action? RetryRequested;
    public event Action? ResearchRequested;
    internal Func<string>? ResultProgression { get; set; }
    public event Action? SaveExitRequested;
    public event Action? DiagnosticExportRequested;
    private AcceptDialog? diagnosticDialog;
    public void ShowDiagnosticResult(bool saved)
    {
        if(diagnosticDialog==null) return;
        diagnosticDialog.DialogText=saved?Tr("bootstrap.diagnostics_saved"):Tr("bootstrap.diagnostics_failed");
        diagnosticDialog.PopupCentered();
    }
    public event Action<bool>? AutoPreferenceChanged;
    public void SetAutoControl(bool enabled)=>auto.ButtonPressed=enabled;
    private Button? saveExitControl;
    public void ActivateSaveExitControl()=>saveExitControl?.EmitSignal(Button.SignalName.Pressed);
    private Node3D terrain = null!;
    private Camera3D camera = null!;
    private DirectionalLight3D daylight = null!;
    private Label health = null!, wave = null!, composition = null!, status = null!, coins = null!, placementStatus = null!;
    private Label rewardSummary=null!, generalNotice=null!, waveActionHint=null!;
    private ExpeditionLiveRewards? liveRewardArt;
    public bool GeneralWaveInfoVisible=>composition.Visible;
    public bool GeneralRewardsVisible=>rewardSummary.Visible || liveRewardArt?.Display.Visible==true;
    public bool TowerDetailsVisible=>selectedDetails.Visible;
    public bool PersistentCombatControlsVisible=>health.IsVisibleInTree() && wave.IsVisibleInTree() &&
        coins.IsVisibleInTree() && pause.IsVisibleInTree() && back.IsVisibleInTree() &&
        speedButtons.Values.All(b=>b.IsVisibleInTree());
    private ProgressBar bossHealth=null!, headquartersHealth=null!;
    public double HeadquartersHealthValue=>headquartersHealth.Value;
    private Label bossTitle=null!;
    private Button back=null!;
    private Button towerChoice = null!, sellTower = null!, commanderChoice=null!, ballistaChoice=null!, slowingChoice=null!, antiAirChoice=null!;
    private string placementType=BattleTowerCatalog.Starter.Id;
    private CheckButton snap = null!;
    private VBoxContainer constructionButtons = null!;
    private HBoxContainer upgradeButtons = null!;
    private Label selectedDetails = null!;
    private OptionButton targeting = null!;
    private MeshInstance3D rangeRing = null!;
    private readonly List<(BattlefieldPoint Point,MeshInstance3D Node,EnemyMovement Movement)> coverageMarkers=new();
    private StandardMaterial3D clearCoverage=null!, blockedCoverage=null!;
    private (BattlefieldPoint Point,int Range,string TypeId)? coverageKey;
    public int RenderedObstacles { get; private set; }
    public int VisibleCoverageMarkers => coverageMarkers.Count(m=>m.Node.Visible);
    private readonly List<MeshInstance3D> shotTracers = new();
    private double shotVisibleSeconds;
    public int VisibleShots => shotTracers.Count(n=>n.Visible);
    private readonly List<Label3D> damageLabels=new();
    private readonly double[] damageLife=new double[32];
    private int nextDamageLabel;
    public int VisibleDamageNumbers=>damageLabels.Count(n=>n.Visible);
    public bool BossBarVisible=>bossHealth.Visible;
    internal string LiveRewardIconSequence=>liveRewardArt?.IconSequence??"";
    public string RewardSummaryText=>rewardSummary.Text;
    private Control resultOverlay=null!;
    private Label resultTitle=null!,resultSubtitle=null!,resultStats=null!,resultBank=null!,resultBonus=null!,resultTotal=null!;
    private Button resultReturn=null!, resultRetry=null!, resultResearch=null!;
    private Label? resultProgression;
    internal void ActivateStartControl()=>start.EmitSignal(Button.SignalName.Pressed);
    internal void ActivateRetryControl()=>resultRetry.EmitSignal(Button.SignalName.Pressed);
    internal void ActivateResearchControl()=>resultResearch.EmitSignal(Button.SignalName.Pressed);
    internal string WaveActionHint=>waveActionHint.Text;
    internal string ResultProgressionText=>resultProgression?.Text??"";
    internal void ActivateTowerControl(bool commander)
    {
        string type=commander?StarterCommander.Id:BattleTowerCatalog.Starter.Id;
        if(!placing || placementType!=type)(commander?commanderChoice:towerChoice).EmitSignal(Button.SignalName.Pressed);
    }
    internal bool ClickBattlefieldForQa(BattlefieldPoint point)
    {
        int before=Run.Towers.Count;
        using var click=new InputEventMouseButton { ButtonIndex=MouseButton.Left,Pressed=true,
            Position=camera.UnprojectPosition(ToWorld(point)) };
        _UnhandledInput(click);
        return Run.Towers.Count==before+1;
    }
    private ExpeditionRewardArtQa? resultArt;
    internal bool ResultArtEnabled=>resultArt!=null;
    internal bool VerifyResultArt(string visibleIds)=>resultArt?.Verify(visibleIds) ?? true;
    internal bool VerifyNamedRewardTotals(string[] expected,string expectedIcons)
    {
        var totals=FindChild("NamedRewardTotals",true,false) as Control;
        if(totals==null || !totals.IsVisibleInTree() || resultTotal.IsVisibleInTree())return false;
        var ids=new[]{"coin","xp","key","gem"};
        if(expected.Length!=ids.Length)return false;
        for(int i=0;i<ids.Length;i++)
        {
            var pair=totals.FindChild("RewardAmount_"+ids[i],true,false) as HBoxContainer;
            var amount=pair?.GetChildOrNull<Label>(pair.GetChildCount()-1);
            if(amount==null || !amount.IsVisibleInTree() || amount.Text!=expected[i])return false;
            if((pair!.GetChildOrNull<TextureRect>(0)?.IsVisibleInTree()??false)!=expectedIcons.Split(',').Contains(ids[i]))return false;
        }
        return true;
    }

    public bool ResultsVisible=>resultOverlay!=null && resultOverlay.Visible;
    public string ResultsTitle=>resultTitle.Text;
    public string ResultsSubtitle=>resultSubtitle.Text;
    internal bool VerifyNamedRewardsWithMissingArt(string[] expected)
    {
        var icon=FindChild("RewardAmount_key",true,false)?.GetChildOrNull<TextureRect>(0);
        if(icon?.Texture is not Texture2D texture || resultArt==null)return false;
        var credits=Run.BankedRewards+Run.CompletionRewards;
        try
        {
            icon.Texture=null;
            resultArt.Refresh(true,credits);
            return VerifyNamedRewardTotals(expected,"coin,gem");
        }
        finally {icon.Texture=texture;resultArt.Refresh(true,credits);}
    }

    public string ResultsTotal=>resultTotal.Text;
    public string ResultsBonus=>resultBonus.Text;
    public void ActivateReturnControl()
    {
        if(ResultsVisible) resultReturn.EmitSignal(Button.SignalName.Pressed);
        else back.EmitSignal(Button.SignalName.Pressed);
    }
    private ConfirmationDialog withdrawalDialog=null!;
    private bool withdrawalPending;
    private int speedBeforeWithdrawal;
    public bool WithdrawalPending=>withdrawalPending;
    // Native smoke/persistence QA exercise the same confirmation signals.
    public void ConfirmWithdrawalControl()
    {
        if(!withdrawalPending) return;
        withdrawalDialog.Hide();
        withdrawalDialog.EmitSignal(AcceptDialog.SignalName.Confirmed);
    }
    public void CancelWithdrawalControl()
    {
        if(!withdrawalPending) return;
        withdrawalDialog.Hide();
        withdrawalDialog.EmitSignal(AcceptDialog.SignalName.Canceled);
    }
    private readonly Dictionary<int, Button> branchButtons = new();
    public bool UpgradeControlsVisible => upgradeButtons.Visible;
    public int VisibleBranchControls=>branchButtons.Values.Count(b=>b.Visible);
    // Per-battlefield immutable geometry and palette. Nodes own transforms,
    // visibility and override selection; cached resources are never mutated.
    private readonly Dictionary<Vector3,BoxMesh> boxMeshes=new();
    private readonly Dictionary<(Color Color,bool Unshaded),StandardMaterial3D> palette=new();
    public (int Meshes,int Materials) SharedVisualResourceCounts=>(boxMeshes.Count,palette.Count);
    private MeshInstance3D placementGhost = null!;
    private bool placing;
    private long? selectedTower;
    private BattlefieldPoint? cursorPoint;
    private readonly Dictionary<long, Node3D> towerNodes = new();
    private readonly Dictionary<long,P0Visual> towerArt=new(),enemyArt=new();
    private readonly Dictionary<long,int> previousEnemyDistances=new();
    private readonly Dictionary<long,Label3D> towerStars=new();
    public int TowerStarCount(long id)=>towerStars.TryGetValue(id,out var label)&&label.Visible?label.Text.Length:0;
    public bool VerifyTowerAim(long id)=>towerArt.TryGetValue(id,out var art)&&art.VerifyStationaryAim();
    private readonly List<Sprite3D> muzzleSprites=new(),impactSprites=new();
    public int RenderedTowers => towerNodes.Count;
    public string CoinText => coins.Text;
    private Button start = null!, pause = null!;
    private CheckButton auto = null!;
    private readonly Dictionary<long, (Node3D Root, MeshInstance3D HealthBar, MeshInstance3D? ShieldBar)> enemies = new();
    private readonly Dictionary<(long Id,StatusKind Kind),Node3D> effectMarkers = new();
    private readonly Dictionary<int, Button> speedButtons = new();
    private int resumeSpeed = 1;
    private Vector3 focus = new(12, 0, 8);
    public int RenderedEnemies => enemies.Count;
    public int RenderedSegments { get; private set; }
    public bool IsReady => camera != null && WorldLighting.IsConfigured(camera,daylight) && RenderedSegments == Run.Plan.Route.Points.Count - 1;
    public string HealthText => health.Text;
    public string WaveText => wave.Text;
    public string CompositionText => composition.Text;
    public bool CanStart => !start.Disabled;
    public bool HasCurrentCamera => camera.Current;
    private Label worldReticle=null!;
    public bool WorldCursorActive=>worldReticle!=null && worldReticle.Visible;
    private void EndWorldCursor(bool focusMenu)
    {
        if(worldReticle!=null) worldReticle.Visible=false;
        if(focusMenu)
        {
            Control target=Run.IsTerminal?back:selectedTower!=null?targeting:towerChoice;
            if(target is BaseButton button && button.Disabled) target=back;
            if(target.IsVisibleInTree()) target.GrabFocus();
        }
    }
    private void UpdateWorldCursorPoint()
    {
        cursorPoint=new BattlefieldPoint(Mathf.RoundToInt(focus.X*1000),Mathf.RoundToInt(focus.Z*1000));
        RefreshPlacement();
    }
    public bool HandleWorldGamepad(JoyButton button)
    {
        if(withdrawalPending || Run.IsTerminal || camera==null) return false;
        if(button==JoyButton.Y)
        {
            if(WorldCursorActive) EndWorldCursor(true);
            else {GetViewport().GuiReleaseFocus();worldReticle.Visible=true;UpdateWorldCursorPoint();}
            return true;
        }
        if(!WorldCursorActive) return false;
        if(button==JoyButton.B)
        {
            if(placing) SetPlacementMode(false);
            EndWorldCursor(true);return true;
        }
        if(button!=JoyButton.A) return false;
        UpdateWorldCursorPoint();
        if(cursorPoint is BattlefieldPoint point)
        {
            if(placing) PlaceTower(snap.ButtonPressed?BattleTowerCatalog.Snap(point):point,placementType);
            else InspectTower(point);
        }
        return true;
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        terrain = new Node3D();
        AddChild(terrain);
        daylight=WorldLighting.CreateSun(-25f);
        terrain.AddChild(daylight);
        var field=Box(terrain,new(12,-.18f,8),new(27,.3f,19),new Color("#74885a"));
        field.MaterialOverride=BattleSurface(new Color("#74885a"),SettlementView.GrassDetail(),.23f);
        var points = Run.Plan.Route.Points;
        DrawContinuousRoute();
        var portalOrigin=ToWorld(points[0]);
        var gate=new Node3D {Position=portalOrigin};
        terrain.AddChild(gate);
        var forward=ToWorld(points[1])-portalOrigin;
        gate.Rotation=new Vector3(0,Mathf.Atan2(forward.X,forward.Z),0);
        for(int postSide=-1;postSide<=1;postSide+=2)
        {
            Box(gate,new Vector3(postSide*.76f,.78f,0),new Vector3(.24f,1.56f,.30f),new Color("#80664b"));
            Box(gate,new Vector3(postSide*.76f,.14f,0),new Vector3(.38f,.28f,.44f),new Color("#68706a"));
        }
        Box(gate,new Vector3(0,1.62f,0),new Vector3(1.84f,.24f,.38f),new Color("#a68156"));
        var end = ToWorld(points[^1]);
        RouteSign(portalOrigin+new Vector3(2.15f,.86f,-2.14f),Tr("expedition.entry_marker"),new Color("#f2c773"));
        RouteSign(end+new Vector3(-2.28f,.9f,-2.72f),Tr("expedition.hq_marker"),new Color("#b8e0df"));
        if(P0Art.Attach(terrain,"settlement","hq",end,2.3f,2.8f)==null)
        {
        Box(terrain,end+new Vector3(0,.25f,0),new(2.3f,.5f,2.3f),new Color("#344a59"));
        Box(terrain,end+new Vector3(0,1,0),new(1.8f,1.5f,1.8f),new Color("#aab6b7"));
        Box(terrain,end+new Vector3(0,1.85f,0),new(2,.2f,2),new Color("#49677c"));
        }
        foreach(var obstacle in Run.Plan.Obstacles)
        {
            float height=obstacle.Height/1000f, width=obstacle.HalfWidth*2/1000f;
            if(P0Art.Attach(terrain,"environment","rock",ToWorld(obstacle.Center),width,height,width)==null)
                Box(terrain,ToWorld(obstacle.Center)+new Vector3(0,height*.5f,0),new(width,height,width),new Color("#778078"));
            RenderedObstacles++;
        }
        camera = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal,
            Environment=WorldLighting.CreateEnvironment() };
        terrain.AddChild(camera);
        FitMap();
        camera.MakeCurrent();

        var header = Panel(LayoutPreset.CenterTop,-290,16,290,16);
        var headerRows=new VBoxContainer();
        header.AddChild(headerRows);
        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation",24);
        headerRows.AddChild(top);
        health = new Label();
        wave = new Label();
        top.AddChild(health);
        top.AddChild(wave);
        coins = new Label();
        top.AddChild(coins);
        headquartersHealth=new ProgressBar { ShowPercentage=false,CustomMinimumSize=new Vector2(0,8) };
        headerRows.AddChild(headquartersHealth);
        bossTitle=new Label { Visible=false, HorizontalAlignment=HorizontalAlignment.Center };
        headerRows.AddChild(bossTitle);
        bossHealth=new ProgressBar { Visible=false, ShowPercentage=false, CustomMinimumSize=new Vector2(0,12) };
        headerRows.AddChild(bossHealth);

        // Keep the sidebar within the viewport even when wave or tower details grow.
        // Navigation stays outside the scrollable content so an owned run can always be saved.
        var side = Panel(LayoutPreset.RightWide,-310,110,-16,-16);
        var sideLayout = new VBoxContainer();
        side.AddChild(sideLayout);
        var battleControls=new VBoxContainer();
        sideLayout.AddChild(battleControls);
        waveActionHint=new Label { Name="WaveActionHint",AutowrapMode=TextServer.AutowrapMode.WordSmart };
        battleControls.AddChild(waveActionHint);
        var sideScroll = new ScrollContainer { HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode=ScrollContainer.ScrollMode.Auto, FollowFocus=true,
            SizeFlagsVertical=SizeFlags.ExpandFill };
        sideLayout.AddChild(sideScroll);
        var rows = new VBoxContainer { SizeFlagsHorizontal=SizeFlags.ExpandFill };
        sideScroll.AddChild(rows);
        var navigation = new VBoxContainer();
        sideLayout.AddChild(navigation);
        rows.AddChild(new Label { Text = connected?ExpeditionIdentityText:Tr("expedition.preview_title") });
        generalNotice = new Label { Text = connected?Tr("expedition.connected_notice"):Tr("expedition.preview_notice"), AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(250,0) };
        rows.AddChild(generalNotice);
        status = new Label { AutowrapMode=TextServer.AutowrapMode.WordSmart };
        rows.AddChild(status);
        composition = new Label { AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new Vector2(250,0) };
        rows.AddChild(composition);
        rewardSummary=new Label { AutowrapMode=TextServer.AutowrapMode.WordSmart, CustomMinimumSize=new Vector2(250,0) };
        rows.AddChild(rewardSummary);
        if(connected)liveRewardArt=ExpeditionLiveRewards.Attach(rows);
        start = new Button { Text = Tr("expedition.start_wave") };
        start.Pressed += () => StartWave();
        battleControls.AddChild(start);
        auto = new CheckButton { Text = Tr("expedition.auto"), TooltipText=Tr("expedition.auto_hint") };
        auto.Toggled += enabled =>
        {
            if(Run.IsTerminal) return;
            Run.SetAuto(enabled);
            AutoPreferenceChanged?.Invoke(enabled);
            RefreshHud();
        };
        battleControls.AddChild(auto);
        var speeds = new HBoxContainer();
        battleControls.AddChild(speeds);
        if(ScoutVisualTest) rows.AddChild(new Label { Text="Scout visual test: half pace" });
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
        var battleHelp=new Button {Text=Tr("settlement.help")};
        rows.AddChild(battleHelp);
        if(connected)
        {
            var reportButton=new Button {Text=Tr("bootstrap.diagnostics_export"),TooltipText=Tr("bootstrap.diagnostics_info")};
            rows.AddChild(reportButton);
            diagnosticDialog=new AcceptDialog {Title=Tr("bootstrap.diagnostics_export")};
            AddChild(diagnosticDialog);
            reportButton.Pressed+=()=>
            {
                EndWorldCursor(false);
                if(Run.Phase==ExpeditionPhase.Active) SetSpeed(0);
                DiagnosticExportRequested?.Invoke();
            };
        }
        var helpDialog=new AcceptDialog {Title=Tr("settlement.help")};
        AddChild(helpDialog);
        battleHelp.Pressed+=()=>
        {
            EndWorldCursor(false);
            if(Run.Phase==ExpeditionPhase.Active) SetSpeed(0);
            helpDialog.DialogText=Tr("expedition.help_controls")+"\n\n"+
                Tr("settlement.help_gamepad")+"\n\n"+Tr("expedition.help_combat")+"\n\n"+Tr("expedition.help_rewards");
            helpDialog.PopupCentered(new Vector2I(640,360));
        };
        withdrawalDialog=new ConfirmationDialog {
            Title=Tr("expedition.withdraw"),
            OkButtonText=Tr("expedition.withdraw"),
            CancelButtonText=Tr("expedition.keep_fighting"),
            DialogText=Tr("expedition.withdraw_confirm")
        };
        AddChild(withdrawalDialog);
        withdrawalDialog.Canceled+=()=>
        {
            if(!withdrawalPending) return;
            withdrawalPending=false;
            SetSpeed(speedBeforeWithdrawal);
        };
        withdrawalDialog.Confirmed+=()=>
        {
            if(!withdrawalPending) return;
            withdrawalPending=false;
            if(!Run.Withdraw()) return;
            ProgressChanged?.Invoke();
            foreach(var label in damageLabels) label.Visible=false;
            System.Array.Clear(damageLife);
            HideShotFeedback();
            RefreshPlacement();
            RefreshHud();
        };
        back = new Button { Text = Tr("expedition.return") };
        back.Pressed += () =>
        {
            if(withdrawalPending) return;
            if(Run.IsTerminal){ReturnRequested?.Invoke();return;}
            EndWorldCursor(false);
            speedBeforeWithdrawal=Run.Speed;
            withdrawalPending=true;
            SetSpeed(0);
            withdrawalDialog.PopupCentered(new Vector2I(440,180));
        };
        navigation.AddChild(back);
        if(connected)
        {
            var saveExit=new Button { Text=Tr("expedition.save_exit") };
            saveExitControl=saveExit;
            saveExit.Pressed+=()=>SaveExitRequested?.Invoke();
            navigation.AddChild(saveExit);
        }
        var buildPanel = Panel(LayoutPreset.CenterBottom,-260,-112,260,-16);
        var buildRows = new VBoxContainer();
        buildPanel.AddChild(buildRows);
        constructionButtons=new VBoxContainer();
        buildRows.AddChild(constructionButtons);
        var buildButtons=new HBoxContainer();
        constructionButtons.AddChild(buildButtons);
        towerChoice = new Button { Text = string.Format(Tr("expedition.tower_starter"), BattleTowerCatalog.Starter.Cost), ToggleMode = true };
        towerChoice.TooltipText=Tr("expedition.starter_role");
        towerChoice.Pressed += () => SetPlacementMode(!placing || placementType!=BattleTowerCatalog.Starter.Id);
        P0Art.SetIcon(towerChoice,"tower",BattleTowerCatalog.Starter.Id);
        buildButtons.AddChild(towerChoice);
        ballistaChoice=new Button {Text=string.Format(Tr("expedition.tower_ballista"),BattleTowerCatalog.Ballista.Cost),ToggleMode=true,Visible=Run.HasTowerInLoadout(BattleTowerCatalog.Ballista.Id)};
        ballistaChoice.TooltipText=Tr("expedition.ballista_info");
        ballistaChoice.Pressed+=()=>SetPlacementMode(!placing || placementType!=BattleTowerCatalog.Ballista.Id,BattleTowerCatalog.Ballista.Id);
        P0Art.SetIcon(ballistaChoice,"tower",BattleTowerCatalog.Ballista.Id);
        buildButtons.AddChild(ballistaChoice);
        slowingChoice=new Button {Text=string.Format(Tr("expedition.tower_slowing"),BattleTowerCatalog.Slowing.Cost),ToggleMode=true,Visible=Run.HasTowerInLoadout(BattleTowerCatalog.Slowing.Id)};
        slowingChoice.TooltipText=Tr("expedition.slowing_info");
        slowingChoice.Pressed+=()=>SetPlacementMode(!placing || placementType!=BattleTowerCatalog.Slowing.Id,BattleTowerCatalog.Slowing.Id);
        P0Art.SetIcon(slowingChoice,"tower",BattleTowerCatalog.Slowing.Id);
        buildButtons.AddChild(slowingChoice);
        antiAirChoice=new Button {Text=string.Format(Tr("expedition.tower_anti_air"),BattleTowerCatalog.AntiAir.Cost),ToggleMode=true,Visible=Run.HasTowerInLoadout(BattleTowerCatalog.AntiAir.Id)};
        antiAirChoice.TooltipText=Tr("expedition.anti_air_info");
        antiAirChoice.Pressed+=()=>SetPlacementMode(!placing || placementType!=BattleTowerCatalog.AntiAir.Id,BattleTowerCatalog.AntiAir.Id);
        P0Art.SetIcon(antiAirChoice,"tower",BattleTowerCatalog.AntiAir.Id);
        buildButtons.AddChild(antiAirChoice);
        commanderChoice=new Button { Text=Tr("expedition.commander_free"),ToggleMode=true,Visible=Run.HasStarterCommander };
        commanderChoice.Pressed+=()=>SetPlacementMode(!placing || placementType!=StarterCommander.Id,StarterCommander.Id);
        var placementControls=new HBoxContainer();
        constructionButtons.AddChild(placementControls);
        P0Art.SetIcon(commanderChoice,"tower",StarterCommander.Id);
        placementControls.AddChild(commanderChoice);
        snap = new CheckButton { Text = Tr("expedition.snap") };
        snap.Toggled += _ => RefreshPlacement();
        placementControls.AddChild(snap);
        var cancel = new Button { Text = Tr("expedition.cancel_placement") };
        cancel.Pressed += () => SetPlacementMode(false);
        placementControls.AddChild(cancel);
        upgradeButtons = new HBoxContainer { Visible = false };
        buildRows.AddChild(upgradeButtons);
        for (int i = 0; i < 3; i++)
        {
            int branch = i;
            var button = new Button();
            button.Pressed += () => { if (selectedTower is long id) UpgradeTower(id, branch); };
            branchButtons.Add(branch, button);
            upgradeButtons.AddChild(button);
        }
        var deselect = new Button { Text = Tr("expedition.back_build") };
        deselect.Pressed += () => SetPlacementMode(false);
        upgradeButtons.AddChild(deselect);
        selectedDetails = new Label { Visible = false, AutowrapMode=TextServer.AutowrapMode.WordSmart };
        rows.AddChild(selectedDetails);
        targeting = new OptionButton { Visible = false };
        targeting.AddItem(Tr("expedition.target_first"));
        targeting.AddItem(Tr("expedition.target_last"));
        targeting.AddItem(Tr("expedition.target_strongest"));
        targeting.AddItem(Tr("expedition.target_weakest"));
        targeting.AddItem(Tr("expedition.target_closest"));
        targeting.ItemSelected += index => { if (selectedTower is long id) Run.TrySetTargetPriority(id,(TargetPriority)index); };
        rows.AddChild(targeting);
        sellTower = new Button { Text = Tr("expedition.sell_tower"), Visible = false };
        sellTower.Pressed += () => { if (selectedTower is long id) SellTower(id); };
        rows.AddChild(sellTower);
        placementStatus = new Label { Text = Tr("expedition.select_tower") };
        buildRows.AddChild(placementStatus);
        placementGhost = Box(terrain, Vector3.Zero, new Vector3(1.1f,.09f,1.1f), new Color("#82e5a0"));
        placementGhost.Visible = false;
        rangeRing = new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius=.98f, OuterRadius=1.02f },
            MaterialOverride = new StandardMaterial3D { AlbedoColor=new Color("#b9dc91"), ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded },
            Visible=false
        };
        terrain.AddChild(rangeRing);
        clearCoverage=VisualMaterial(new Color("#95d181"),true);
        blockedCoverage=VisualMaterial(new Color("#dd8269"),true);
        foreach(var movement in Enum.GetValues<EnemyMovement>())
        {
            if(movement!=EnemyMovement.Ground && !Run.Plan.Enemies.Values.Any(e=>e.Movement==movement)) continue;
            int length=BattlefieldGeometry.TravelLength(Run.Plan.Route,movement);
            for(int distance=0;distance<=length;distance+=500)
            {
                var point=BattlefieldGeometry.PositionAt(Run.Plan.Route,movement,distance);
                float y=movement==EnemyMovement.Ground?.14f:movement==EnemyMovement.Flying?2.7f:3.05f;
                var marker=Box(terrain,ToWorld(point)+new Vector3(0,y,0),new(.23f,.035f,.23f),new Color("#95d181"));
                marker.Visible=false;
                coverageMarkers.Add((point,marker,movement));
            }
        }
        // Reuse a bounded visual pool; simulation never waits for VFX.
        for(int i=0;i<damageLife.Length;i++)
        {
            var number=new Label3D { Visible=false, Billboard=BaseMaterial3D.BillboardModeEnum.Enabled,
                FontSize=36, OutlineSize=8, PixelSize=.009f };
            terrain.AddChild(number);
            damageLabels.Add(number);
        }
        for(int i=0;i<24;i++)
        {
            var tracer=Box(terrain,Vector3.Zero,new(.06f,.06f,1),new Color("#ffdb75"));
            tracer.Visible=false;
            shotTracers.Add(tracer);
            if(P0Art.Effect("muzzle") is Texture2D muzzle && P0Art.Effect("impact") is Texture2D impact)
            {
                muzzleSprites.Add(FeedbackSprite(terrain,muzzle,Vector3.Zero,.006f,false));
                impactSprites.Add(FeedbackSprite(terrain,impact,Vector3.Zero,.006f,false));
            }
        }
        foreach(var tower in Run.Towers) DrawTower(tower);
        worldReticle=WorldReticle.Create(this);
        UpdateCameraFraming();
        BuildResultsOverlay();
        SyncEnemies();
        RenderEnemyPositions();
        auto.SetPressedNoSignal(Run.Auto);
        if(Run.Speed!=0) resumeSpeed=Run.Speed;
        RefreshHud();
        P0Art.Report();
    }

    public void SetPlacementMode(bool enabled,string? typeId=null)
    {
        placing = enabled;
        placementType=typeId??BattleTowerCatalog.Starter.Id;
        selectedTower = null;
        towerChoice.SetPressedNoSignal(enabled && placementType==BattleTowerCatalog.Starter.Id);
        commanderChoice.SetPressedNoSignal(enabled && placementType==StarterCommander.Id);
        ballistaChoice.SetPressedNoSignal(enabled && placementType==BattleTowerCatalog.Ballista.Id);
        slowingChoice.SetPressedNoSignal(enabled && placementType==BattleTowerCatalog.Slowing.Id);
        antiAirChoice.SetPressedNoSignal(enabled && placementType==BattleTowerCatalog.AntiAir.Id);
        RefreshPlacement();
        RefreshHud();
    }

    public TowerPlacementResult PlaceTower(BattlefieldPoint point, string? previewTypeId = null)
    {
        var result = Run.TryPlaceTower(previewTypeId ?? BattleTowerCatalog.Starter.Id, point);
        if (result == TowerPlacementResult.Allowed)
        {
            var tower = Run.Towers[^1];
            DrawTower(tower);
            if(tower.TypeId==StarterCommander.Id && placing) SetPlacementMode(false);
        }
        RefreshPlacement();
        RefreshHud();
        return result;
    }

    private void DrawTower(BattleTower tower)
    {
            var root = new Node3D { Position = ToWorld(tower.Position) };
            terrain.AddChild(root);
            towerNodes.Add(tower.Id, root);
            if(P0Art.Attach(root,"tower",tower.TypeId,Vector3.Zero,1.1f,1.9f) is P0Visual art)
            {
                towerArt[tower.Id]=art;art.Speed(Run.Speed*VisualPace);
            }
            else
            {
            Box(root,new(0,.15f,0),new(1.1f,.3f,1.1f),new Color("#455960"));
            var aim=new Node3D {Position=new Vector3(0,.7f,0)};
            root.AddChild(aim);
            MeshInstance3D Attachment(Vector3 pos,Vector3 size,Color color)=>
                Box(aim,pos-new Vector3(0,.7f,0),size,color);
            if(tower.TypeId==BattleTowerCatalog.Ballista.Id)
            {
                Box(root,new(0,.45f,0),new(.82f,.48f,.82f),new Color("#946f49"));
                Attachment(new(0,.93f,0),new(.32f,.5f,1.04f),new Color("#8e9d9c"));
                Attachment(new(0,1.1f,-.3f),new(1.3f,.16f,.24f),new Color("#795633"));
            }
            else if(tower.TypeId==BattleTowerCatalog.AntiAir.Id)
            {
                Box(root,new(0,.45f,0),new(.8f,.5f,.8f),new Color("#696e55"));
                Attachment(new(0,.93f,0),new(.6f,.4f,.6f),new Color("#a6ae77"));
                for(int i=-1;i<=1;i+=2)
                    Attachment(new(i*.25f,1.25f,-.13f),new(.18f,.6f,.22f),new Color("#48595b")).RotationDegrees=new Vector3(-30,0,0);
            }
            else if(tower.TypeId==BattleTowerCatalog.Slowing.Id)
            {
                Box(root,new(0,.45f,0),new(.8f,.5f,.8f),new Color("#537180"));
                Attachment(new(0,.91f,0),new(.55f,.45f,.55f),new Color("#70b5d3"));
                Attachment(new(0,1.23f,0),new(.18f,.22f,.18f),new Color("#c3e8ee"));
            }
            else
            {
                Box(root,new(0,.65f,0),new(.72f,.75f,.72f),new Color(tower.TypeId==StarterCommander.Id?"#c6a862":"#b4b7a8"));
                Attachment(new(0,1.1f,-.12f),new(.24f,.24f,.8f),new Color("#465c69"));
            }
            towerArt[tower.Id]=new P0Visual(root,Array.Empty<AnimationPlayer>(),aim);
            }
        float starHeight=towerArt[tower.Id].FittedHeight>0?towerArt[tower.Id].FittedHeight+.30f:1.8f;
        towerStars.Add(tower.Id,TierStars.Create(root,starHeight,TierStars.TowerTier(tower.Tiers)));
    }

    public void InspectTower(BattlefieldPoint point)
    {
        placing = false;
        towerChoice.SetPressedNoSignal(false);
        commanderChoice.SetPressedNoSignal(false);
        ballistaChoice.SetPressedNoSignal(false);
        slowingChoice.SetPressedNoSignal(false);
        antiAirChoice.SetPressedNoSignal(false);
        selectedTower = Run.TowerAt(point)?.Id;
        RefreshPlacement();
        RefreshHud();
    }

    public TowerUpgradeResult UpgradeTower(long id, int branch)
    {
        var result = Run.TryUpgradeTower(id, branch);
        if (result == TowerUpgradeResult.Allowed && towerStars.TryGetValue(id, out var stars))
            TierStars.Update(stars,TierStars.TowerTier(Run.Towers.First(t=>t.Id==id).Tiers));
        RefreshHud();
        return result;
    }

    public bool SellTower(long id)
    {
        if (!Run.TrySellTower(id)) return false;
        towerArt.Remove(id);
        towerStars.Remove(id);
        if (towerNodes.Remove(id, out var root))
        {
            root.Visible = false;
            root.QueueFree();
        }
        selectedTower = null;
        RefreshPlacement();
        RefreshHud();
        return true;
    }

    private BattlefieldPoint? PointAt(Vector2 screen)
    {
        var origin = camera.ProjectRayOrigin(screen);
        var direction = camera.ProjectRayNormal(screen);
        if (Math.Abs(direction.Y) < .0001f) return null;
        float distance = -origin.Y / direction.Y;
        if (distance < 0) return null;
        var p = origin + direction * distance;
        return new BattlefieldPoint(Mathf.RoundToInt(p.X*1000),Mathf.RoundToInt(p.Z*1000));
    }

    private void RefreshPlacement()
    {
        if (placementGhost == null) return;
        placementGhost.Visible = placing && cursorPoint != null && !Run.IsTerminal;
        if (!placementGhost.Visible)
        {
            if(selectedTower==null) HideCoverage();
            placementStatus.Text = placing ? Tr("expedition.place_hint") : Tr("expedition.select_tower");
            return;
        }
        var p = snap.ButtonPressed ? BattleTowerCatalog.Snap(cursorPoint!.Value) : cursorPoint!.Value;
        var result = Run.CheckPlacement(placementType,p);
        placementGhost.Position = ToWorld(p) + new Vector3(0,.12f,0);
        if(result==TowerPlacementResult.Allowed || result==TowerPlacementResult.InsufficientCoins)
            ShowCoverage(p,TowerCombat.Stats(default,Run.Headquarters,placementType).Range,placementType);
        else HideCoverage();
        var ghostMaterial=VisualMaterial(result==TowerPlacementResult.Allowed?new Color("#82e5a0"):new Color("#ee8475"));
        if(placementGhost.MaterialOverride!=ghostMaterial) placementGhost.MaterialOverride=ghostMaterial;
        placementStatus.Text = result switch
        {
            TowerPlacementResult.Allowed => Tr("expedition.place_valid"),
            TowerPlacementResult.InsufficientCoins => Tr("expedition.no_coins"),
            TowerPlacementResult.Occupied => Tr("expedition.place_occupied"),
            TowerPlacementResult.PathOrObstacle => Tr("expedition.place_path"),
            TowerPlacementResult.OutsideMap => Tr("expedition.place_outside"),
            _ => Tr("expedition.place_unavailable")
        };
    }

    private void HideCoverage()
    {
        if(coverageKey==null) return;
        foreach(var marker in coverageMarkers) marker.Node.Visible=false;
        coverageKey=null;
    }

    private void ShowCoverage(BattlefieldPoint point,int range,string typeId)
    {
        if(coverageKey==(point,range,typeId)) return;
        coverageKey=(point,range,typeId);
        var definition=BattleTowerCatalog.Find(typeId)!;
        foreach(var marker in coverageMarkers)
        {
            marker.Node.Visible=(marker.Movement==EnemyMovement.Ground?definition.TargetsGround:definition.TargetsAir) && TowerCombat.SquaredDistance(point,marker.Point)<=(long)range*range;
            if(marker.Node.Visible)
                marker.Node.MaterialOverride=BattlefieldGeometry.HasLineOfSight(point,BattlefieldGeometry.TowerAttackHeight,
                    marker.Point,BattlefieldGeometry.EnemyHeight(marker.Movement),Run.Plan.Obstacles)?clearCoverage:blockedCoverage;
        }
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

    private void BuildResultsOverlay()
    {
        // Full-viewport input shield; results are derived from the terminal run,
        // not from a second payout or any transient final-boss animation.
        var shade=new ColorRect {Color=new Color("#10191dd9"),Visible=false,MouseFilter=MouseFilterEnum.Stop};
        AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        resultOverlay=shade;
        var center=new CenterContainer {MouseFilter=MouseFilterEnum.Ignore};
        shade.AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var panel=new PanelContainer {CustomMinimumSize=new Vector2(560,0)};
        var style=new StyleBoxFlat {BgColor=new Color("#1d292e"),BorderColor=new Color("#6a8588"),
            ContentMarginLeft=32,ContentMarginRight=32,ContentMarginTop=26,ContentMarginBottom=26};
        style.SetBorderWidthAll(2);
        style.SetCornerRadiusAll(12);
        panel.AddThemeStyleboxOverride("panel",style);
        center.AddChild(panel);
        var rows=new VBoxContainer();
        rows.AddThemeConstantOverride("separation",12);
        panel.AddChild(rows);
        Label TextLine(int size,Color color)
        {
            var label=new Label {HorizontalAlignment=HorizontalAlignment.Center,
                AutowrapMode=TextServer.AutowrapMode.WordSmart};
            label.AddThemeFontSizeOverride("font_size",size);
            label.AddThemeColorOverride("font_color",color);
            rows.AddChild(label);
            return label;
        }
        resultTitle=TextLine(40,new Color("#dfc479"));
        resultSubtitle=TextLine(18,new Color("#c7d7d8"));
        resultStats=TextLine(17,new Color("#c7d7d8"));
        rows.AddChild(new HSeparator());
        resultBank=TextLine(17,new Color("#c7d7d8"));
        resultBonus=TextLine(17,new Color("#c7d7d8"));
        resultTotal=TextLine(20,new Color("#a7ddb0"));
        resultArt=connected?ExpeditionRewardArtQa.Attach(rows,resultTotal):null;
        if(connected)resultProgression=TextLine(17,new Color("#c3dfcf"));
        rows.AddChild(new HSeparator());
        resultReturn=new Button {Text=Tr("expedition.return"),CustomMinimumSize=new Vector2(0,48)};
        resultReturn.Pressed+=()=>ReturnRequested?.Invoke();
        var resultActions=new HBoxContainer();
        resultActions.AddThemeConstantOverride("separation",12);
        rows.AddChild(resultActions);
        resultReturn.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        resultActions.AddChild(resultReturn);
        if(connected)
        {
            resultRetry=new Button {Text=Tr("expedition.retry"),Visible=false,CustomMinimumSize=new Vector2(0,42)};
            resultResearch=new Button {Text=Tr("expedition.return_research"),Visible=false,CustomMinimumSize=new Vector2(0,42)};
            resultRetry.Pressed+=()=>RetryRequested?.Invoke();
            resultResearch.Pressed+=()=>ResearchRequested?.Invoke();
            resultRetry.SizeFlagsHorizontal=resultResearch.SizeFlagsHorizontal=SizeFlags.ExpandFill;
            resultActions.AddChild(resultRetry);
            resultActions.AddChild(resultResearch);
        }
        if(connected)
        {
            var details=new Button {Text=Tr("bootstrap.diagnostics_export"),TooltipText=Tr("bootstrap.diagnostics_info")};
            details.Pressed+=()=>DiagnosticExportRequested?.Invoke();
            rows.AddChild(details);
            var exit=new Button {Text=Tr("expedition.save_exit")};
            exit.Pressed+=()=>SaveExitRequested?.Invoke();
            rows.AddChild(exit);
        }
    }

    private void RefreshResults()
    {
        if(!Run.IsTerminal) return;
        if(resultProgression!=null)
        {
            resultProgression.Text=ResultProgression?.Invoke()??"";
            resultProgression.Visible=resultProgression.Text.Length!=0;
        }
        if(ResultsVisible)return;
        bool won=Run.Phase==ExpeditionPhase.Completed;
        resultTitle.Text=won?Tr("expedition.victory_title"):
            Run.Phase==ExpeditionPhase.Failed?Tr("expedition.defeat_title"):Tr("expedition.withdrawn");
        resultTitle.AddThemeColorOverride("font_color",new Color(won?"#dfc479":Run.Phase==ExpeditionPhase.Failed?"#e6a398":"#c7d7d8"));
        resultSubtitle.Text=(connected?ExpeditionIdentityText+"\n":"")+(won?Tr("expedition.victory_detail"):
            Run.Phase==ExpeditionPhase.Failed && Run.Plan.Encounters[Run.EncounterIndex].Final && Run.Health>0
                ?Tr("expedition.boss_breach")
                :Run.Phase==ExpeditionPhase.Failed?Tr("expedition.defeat_recovery"):Tr("expedition.ended_detail"));
        if(connected)
        {
            resultRetry.Visible=Run.Phase==ExpeditionPhase.Failed && RetryRequested!=null;
            resultResearch.Visible=ResearchRequested!=null && (Run.BankedRewards+Run.CompletionRewards).Resources>0;
        }
        resultStats.Text=string.Format(Tr("expedition.result_stats"),Run.CompletedEncounters,Run.Plan.Encounters.Count,Run.Health,Run.MaximumHealth);
        string Line(string name,PreviewRewards reward)=>string.Format(
            connected?Tr("expedition.gold_reward_line"):Tr("expedition.reward_line"),name,reward.Resources,reward.Xp,reward.Keys,reward.Gems);
        resultBank.Text=Line(connected?Tr("expedition.banked_connected"):Tr("expedition.banked"),Run.BankedRewards);
        resultBonus.Text=Line(Tr("expedition.completion"),Run.CompletionRewards);
        resultBonus.Visible=won;
        resultTotal.Text=Line(Tr("expedition.result_total"),Run.BankedRewards+Run.CompletionRewards);
        resultBank.Visible=resultTotal.Visible=Run.RewardPreviewEnabled;
        resultBonus.Visible=won && Run.RewardPreviewEnabled;
        resultArt?.Refresh(Run.RewardPreviewEnabled,Run.BankedRewards+Run.CompletionRewards);
        // Preview fixtures without reward accounting must not imply payout.
        resultOverlay.Visible=true;
        resultReturn.GrabFocus();
    }

    public bool StartWave()
    {
        bool started = Run.StartWave();
        RefreshHud();
        return started;
    }

    // Local visual preview only; direct deterministic QA advance is unchanged.
    private bool ScoutVisualTest=>P0Art.ScoutPreviewAvailable && !OS.GetCmdlineUserArgs().Contains("--smoke-test") && !OS.GetCmdlineUserArgs().Any(a=>a.StartsWith("--persistence-qa="));
    private float VisualPace=>ScoutVisualTest?P0Art.ScoutPreviewPace:1f;
    public void SetSpeed(int speed)
    {
        Run.SetSpeed(speed);
        if (speed != 0) resumeSpeed=speed;
        foreach(var art in towerArt.Values) art.Speed(speed*VisualPace);
        foreach(var art in enemyArt.Values) art.Speed(speed*VisualPace);
        RefreshHud();
    }

    private void TogglePause() => SetSpeed(Run.Speed == 0 ? resumeSpeed : 0);

    public long AdvancePreview(TimeSpan elapsed)
    {
        long ticks = Run.AdvanceHost(elapsed,CheckpointBoundary,CaptureEnemyPositions);
        if (ticks != 0) SyncEnemies();
        // Recompute even on frames without a simulation tick. The last two
        // actual distances are interpolated; never extrapolate future combat.
        RenderEnemyPositions();
        if (ticks != 0)
        {
            ShowShots();
            ShowDamageNumbers();
            ProgressChanged?.Invoke();
            RefreshPlacement();
            RefreshHud();
        }
        return ticks;
    }

    public override void _Process(double delta)
    {
        if(shotVisibleSeconds>0)
        {
            shotVisibleSeconds-=delta;
            if(shotVisibleSeconds<=0) HideShotFeedback();
        }
        for(int i=0;i<damageLabels.Count;i++)
        {
            if(damageLife[i]<=0) continue;
            damageLife[i]=Math.Max(0,damageLife[i]-delta);
            var label=damageLabels[i];
            label.Position+=Vector3.Up*(float)delta*.75f;
            label.Visible=damageLife[i]>0;
        }
        AdvancePreview(TimeSpan.FromSeconds(delta*VisualPace));
        if(withdrawalPending || ResultsVisible) return;
        var focused = GetViewport().GuiGetFocusOwner();
        if(WorldCursorActive && focused!=null) EndWorldCursor(false);
        if (focused is LineEdit || focused is TextEdit) return;
        bool arrows=focused==null;
        float x=0,z=0;
        if(Input.IsPhysicalKeyPressed(Key.A)||(arrows&&Input.IsPhysicalKeyPressed(Key.Left))) x--;
        if(Input.IsPhysicalKeyPressed(Key.D)||(arrows&&Input.IsPhysicalKeyPressed(Key.Right))) x++;
        if(Input.IsPhysicalKeyPressed(Key.W)||(arrows&&Input.IsPhysicalKeyPressed(Key.Up))) z--;
        if(Input.IsPhysicalKeyPressed(Key.S)||(arrows&&Input.IsPhysicalKeyPressed(Key.Down))) z++;
        var keyboard=new Vector2(x,z);
        if(keyboard.LengthSquared()>1) keyboard=keyboard.Normalized();
        var axis=keyboard+CameraGamepad.Pan();
        if(axis.LengthSquared()>1) axis=axis.Normalized();
        camera.Size=Math.Clamp(camera.Size*CameraGamepad.ZoomFactor(delta),9f,42f);
        UpdateCameraFraming();
        if(axis!=Vector2.Zero)
        {
            Pan(axis*camera.Size*(float)delta*.65f);
            if(WorldCursorActive) UpdateWorldCursorPoint();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if(withdrawalPending || ResultsVisible) return;
        if(@event is InputEventKey {Pressed:true,Echo:false,PhysicalKeycode:Key.Space})
        {
            if(Run.Phase==ExpeditionPhase.Preparation)StartWave();
            else if(Run.Phase==ExpeditionPhase.Active)TogglePause();
            GetViewport().SetInputAsHandled();
            return;
        }
        if(@event is InputEventJoypadButton joy && joy.Pressed && HandleWorldGamepad(joy.ButtonIndex))
        {GetViewport().SetInputAsHandled();return;}
        if(@event is InputEventMouseButton mousePress && mousePress.Pressed) EndWorldCursor(false);
        if (@event is InputEventMouseMotion motion && Input.IsMouseButtonPressed(MouseButton.Middle))
        {
            Pan(-motion.Relative*camera.Size/Math.Max(1f,GetViewportRect().Size.Y));
            GetViewport().SetInputAsHandled();
        }
        else if (@event is InputEventMouseMotion hover)
        {
            if(!WorldCursorActive)
            {
                cursorPoint = PointAt(hover.Position);
                RefreshPlacement();
            }
        }
        else if (@event is InputEventMouseButton click && click.Pressed && click.ButtonIndex == MouseButton.Right)
        {
            SetPlacementMode(false);
            GetViewport().SetInputAsHandled();
        }
        else if (@event is InputEventMouseButton left && left.Pressed && left.ButtonIndex == MouseButton.Left)
        {
            GetViewport().GuiReleaseFocus();
            cursorPoint = PointAt(left.Position);
            if (cursorPoint is BattlefieldPoint point)
            {
                if (placing) PlaceTower(snap.ButtonPressed ? BattleTowerCatalog.Snap(point) : point,placementType);
                else
                {
                    InspectTower(point);
                }
            }
            GetViewport().SetInputAsHandled();
        }
        else if (@event is InputEventMouseButton mouse && mouse.Pressed &&
            mouse.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            camera.Size=Math.Clamp(camera.Size*(mouse.ButtonIndex==MouseButton.WheelUp?.88f:1.14f),9f,42f);
            UpdateCameraFraming();
            GetViewport().SetInputAsHandled();
        }
    }

    private void DrawContinuousRoute()
    {
        var points=Run.Plan.Route.Points;
        var rectangles=new List<Rect2>();
        var surface=BattleSurface(new Color("#ba9872"),SettlementView.DirtDetail(),.31f);
        const float half=.675f;
        for(int i=1;i<points.Count;i++)
        {
            var a=ToWorld(points[i-1]);var b=ToWorld(points[i]);
            rectangles.Add(new Rect2(new Vector2(Math.Min(a.X,b.X)-half,Math.Min(a.Z,b.Z)-half),
                new Vector2(Math.Abs(a.X-b.X)+2*half,Math.Abs(a.Z-b.Z)+2*half)));
            RenderedSegments++;
        }
        // Disjoint cells covering the original route rectangles, with no
        // overlapping coplanar tops at bends.
        var xs=rectangles.SelectMany(r=>new[]{r.Position.X,r.End.X}).Distinct().OrderBy(x=>x).ToArray();
        var zs=rectangles.SelectMany(r=>new[]{r.Position.Y,r.End.Y}).Distinct().OrderBy(z=>z).ToArray();
        for(int x=1;x<xs.Length;x++)for(int z=1;z<zs.Length;z++)
        {
            float w=xs[x]-xs[x-1],d=zs[z]-zs[z-1];
            if(w<=.0001f || d<=.0001f)continue;
            var center=new Vector2((xs[x]+xs[x-1])*.5f,(zs[z]+zs[z-1])*.5f);
            if(rectangles.Any(r=>r.HasPoint(center)))
                Box(terrain,new Vector3(center.X,.01f,center.Y),new Vector3(w,.1f,d),new Color("#baa47e")).MaterialOverride=surface;
        }
    }
    private static ShaderMaterial BattleSurface(Color tint,Texture2D? detail,float scale)
    {
        var material=new ShaderMaterial{Shader=GD.Load<Shader>("res://art/expedition-surface.gdshader")};
        material.SetShaderParameter("tint",tint);
        material.SetShaderParameter("sampling_scale",scale);
        if(detail!=null)
        {
            material.SetShaderParameter("surface_detail",detail);
            material.SetShaderParameter("has_surface_detail",true);
        }
        return material;
    }

    private void RouteSign(Vector3 position,string text,Color color)
    {
        terrain.AddChild(new Label3D {Position=position,Text=text,Modulate=color,
            OutlineModulate=new Color("#263128"),OutlineSize=7,PixelSize=.015f,FontSize=36,
            Billboard=BaseMaterial3D.BillboardModeEnum.Enabled});
    }

    public void FitMap()
    {
        focus=new Vector3(12,0,8);
        var viewport=GetViewportRect().Size;
        float h=Math.Max(1f,viewport.Y),w=Math.Max(1f,viewport.X);
        float reserved=Math.Min(320f,w*.30f);
        camera.Size=Math.Clamp(Math.Max(28f*h/Math.Max(1f,w-reserved),18f),9f,42f);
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
        camera.Position=focus+new Vector3(0,23,28);
        camera.LookAt(focus,Vector3.Up);
        UpdateCameraFraming();
    }
    private void UpdateCameraFraming()
    {
        var viewport=GetViewportRect().Size;
        float reserved=Math.Min(320f,Math.Max(1f,viewport.X)*.30f);
        camera.HOffset=camera.Size*reserved/(2*Math.Max(1f,viewport.Y));
        if(worldReticle!=null)
            worldReticle.Position=camera.UnprojectPosition(focus)-worldReticle.Size*.5f;
    }

    private static Sprite3D FeedbackSprite(Node3D parent,Texture2D texture,Vector3 position,float pixelSize,bool visible=true)
    {
        var sprite=new Sprite3D {Texture=texture,Position=position,PixelSize=pixelSize,
            Billboard=BaseMaterial3D.BillboardModeEnum.Enabled,Visible=visible};
        parent.AddChild(sprite);return sprite;
    }
    private void HideShotFeedback()
    {
        foreach(var tracer in shotTracers) tracer.Visible=false;
        foreach(var sprite in muzzleSprites) sprite.Visible=false;
        foreach(var sprite in impactSprites) sprite.Visible=false;
    }
    private void ShowShots()
    {
        if(Run.RecentShots.Count==0) return;
        HideShotFeedback();
        int index=0;
        float duration=.12f;
        foreach(var shot in Run.RecentShots.TakeLast(shotTracers.Count))
        {
            var a=ToWorld(shot.Origin)+new Vector3(0,1.1f,0);
            var b=ToWorld(shot.Target)+new Vector3(0,shot.TargetHeight/1000f,0);
            var delta=b-a;
            if(delta.LengthSquared()<.0001f) continue;
            var tower=Run.Towers.FirstOrDefault(t=>t.Position==shot.Origin);
            var style=P0Art.Shot(tower?.TypeId??"starter-projectile");
            if(tower!=null && towerArt.TryGetValue(tower.Id,out var art))
            {
                // Simulation shot coordinates remain untouched. Aim from the
                // original gameplay origin, then use the authored visual socket.
                art.Attack(delta);
                if(art.MuzzleWorldPosition is Vector3 muzzle)
                {
                    // Tracers are children of terrain, so use its local space.
                    var origin=terrain.ToLocal(muzzle);
                    if((b-origin).LengthSquared()>=.0001f){a=origin;delta=b-a;}
                }
            }
            var tracer=shotTracers[index];
            tracer.MaterialOverride=VisualMaterial(style.Color,true);
            tracer.Position=(a+b)*.5f;
            tracer.Scale=new Vector3(style.Width/.06f,style.Width/.06f,delta.Length());
            if(index<muzzleSprites.Count)
            {
                muzzleSprites[index].Position=a;muzzleSprites[index].Visible=true;
                impactSprites[index].Position=b;impactSprites[index].Visible=true;
            }
            index++;duration=Math.Max(duration,style.Duration);
            tracer.LookAt(b,Vector3.Up);
            tracer.Visible=true;
        }
        shotVisibleSeconds=duration;
    }

    private void ShowDamageNumbers()
    {
        foreach(var hit in Run.RecentDamage.TakeLast(damageLabels.Count))
        {
            int index=nextDamageLabel;
            nextDamageLabel=(nextDamageLabel+1)%damageLabels.Count;
            var number=damageLabels[index];
            number.Text=hit.Damage.ToString(System.Globalization.CultureInfo.InvariantCulture);
            number.Modulate=hit.StatusPulse?new Color("#ffbc82"):new Color("#fff4cf");
            number.Position=ToWorld(hit.Position)+new Vector3(0,hit.Height/1000f+1.2f,0);
            number.Visible=true;
            damageLife[index]=.55;
        }
    }

    private void RefreshHud()
    {
        health.Text=string.Format(Tr("expedition.health"),Run.Health,Run.MaximumHealth);
        headquartersHealth.MaxValue=Run.MaximumHealth;
        headquartersHealth.Value=Run.Health;
        coins.Text=string.Format(Tr("expedition.coins"),Run.Coins);
        var encounter=Run.Plan.Encounters[Run.EncounterIndex];
        int ordinaryNumber=Run.Plan.Encounters.Take(Run.EncounterIndex+1).Count(e=>!e.Final && !e.MiniBoss);
        wave.Text=encounter.Final?Tr("expedition.final"):encounter.MiniBoss?Tr("expedition.mini_boss"):
            string.Format(Tr("expedition.wave"),ordinaryNumber,Run.Plan.OrdinaryWaveCount);
        var boss=Run.ActiveEnemies.FirstOrDefault(e=>Run.Plan.Enemies[e.TypeId].IsBoss);
        bossHealth.Visible=bossTitle.Visible=boss!=null && !Run.IsTerminal;
        if(boss!=null)
        {
            var definition=Run.Plan.Enemies[boss.TypeId];
            bossTitle.Text=definition.FinalBoss?Tr("expedition.final"):Tr("expedition.mini_boss");
            bossHealth.MaxValue=definition.Health;
            bossHealth.Value=boss.Health;
        }
        back.Text=Run.IsTerminal?Tr("expedition.return"):Tr("expedition.withdraw");
        string RewardLine(string name,PreviewRewards reward)=>string.Format(connected?Tr("expedition.gold_reward_line"):Tr("expedition.reward_line"),
            name,reward.Resources,reward.Xp,reward.Keys,reward.Gems);
        var atRisk=Run.AtRiskRewards+Run.PendingVictoryRewards;
        string bankedTitle=connected?Tr("expedition.banked_connected"):Tr("expedition.banked");
        string riskTitle=Tr("expedition.at_risk");
        string bonusTitle=Tr("expedition.completion");
        string waveCoins=string.Format(Tr("expedition.wave_coins"),Run.WaveCoinsEarned);
        rewardSummary.Text=RewardLine(bankedTitle,Run.BankedRewards)+"\n"+
            RewardLine(riskTitle,atRisk)+"\n"+RewardLine(bonusTitle,Run.CompletionRewards)+"\n"+waveCoins;
        liveRewardArt?.Refresh(Tr("expedition.gold_reward_line"),bankedTitle,riskTitle,bonusTitle,
            Run.BankedRewards,atRisk,Run.CompletionRewards,waveCoins);
        status.Text=Run.Phase switch
        {
            ExpeditionPhase.Completed=>Tr("expedition.completed"),
            ExpeditionPhase.Failed=>Tr("expedition.failed"),
            ExpeditionPhase.Withdrawn=>Tr("expedition.withdrawn"),
            ExpeditionPhase.Preparation=>Tr("expedition.preparation"),
            _=>Run.Speed==0?Tr("expedition.paused"):Tr("expedition.active")
        };
        composition.Text="";
        if(!Run.IsTerminal)
        {
            string[] remaining=encounter.Spawns.Skip(Run.Spawned).Select(s=>s.EnemyId)
                .Concat(Run.ActiveEnemies.Select(e=>e.TypeId)).ToArray();
            string Describe(IEnumerable<string> ids)
            {
                var groups=ids.GroupBy(id=>id,StringComparer.Ordinal).OrderBy(g=>g.Key,StringComparer.Ordinal)
                    .Select(g=>EnemyName(g.Key)+" × "+g.Count()).ToArray();
                return groups.Length==0?Tr("expedition.no_remaining"):string.Join(" · ",groups);
            }
            bool activeWave=Run.Phase==ExpeditionPhase.Active;
            composition.Text=(activeWave?Tr("expedition.remaining"):Tr("expedition.upcoming"))+"\n"+Describe(remaining);
            var next=activeWave && Run.EncounterIndex+1<Run.Plan.Encounters.Count
                ?Run.Plan.Encounters[Run.EncounterIndex+1].Spawns.Select(s=>s.EnemyId).ToArray():Array.Empty<string>();
            if(next.Length>0) composition.Text+="\n"+Tr("expedition.next_wave")+"\n"+Describe(next);
            bool flight=remaining.Concat(next).Any(id=>Run.Plan.Enemies[id].Movement!=EnemyMovement.Ground);
            bool deployedAir=Run.Towers.Any(t=>BattleTowerCatalog.Find(t.TypeId)?.TargetsAir==true);
            if(flight && !deployedAir)
                composition.Text+="\n"+(Run.HasTowerInLoadout(BattleTowerCatalog.AntiAir.Id)
                    || Run.HasTowerInLoadout(BattleTowerCatalog.DualPurpose.Id)
                    ?Tr("expedition.air_deploy_advice"):Tr("expedition.air_research_advice"));
        }
        waveActionHint.Visible=!Run.IsTerminal;
        waveActionHint.Text=Run.Phase==ExpeditionPhase.Preparation
            ?encounter.Final?Tr("expedition.final_defense")
                :Run.Towers.Count==0 && Run.CanPlaceCommander?Tr("expedition.prep_commander")
                :Run.Auto?Tr("expedition.auto_hint"):Tr("expedition.manual_hint")
            :Run.Speed==0?Tr("expedition.paused_action")
                :string.Format(Tr("expedition.enemies_left"),encounter.Spawns.Count-Run.Spawned+Run.ActiveEnemies.Count);
        start.Disabled=Run.Phase!=ExpeditionPhase.Preparation;
        bool terminal=Run.IsTerminal;
        if(terminal) EndWorldCursor(false);
        pause.Disabled=terminal;
        auto.Disabled=terminal;
        towerChoice.Disabled=terminal;
        ballistaChoice.Disabled=terminal || !Run.HasTowerInLoadout(BattleTowerCatalog.Ballista.Id);
        slowingChoice.Disabled=terminal || !Run.HasTowerInLoadout(BattleTowerCatalog.Slowing.Id);
        antiAirChoice.Disabled=terminal || !Run.HasTowerInLoadout(BattleTowerCatalog.AntiAir.Id);
        commanderChoice.Disabled=!Run.CanPlaceCommander;
        var selected = selectedTower is long id ? Run.Towers.FirstOrDefault(t=>t.Id==id) : null;
        bool showTower = selected != null && !terminal;
        // O-09: contextual details replace general wave/reward information.
        // Keep the top HUD and common battle controls available in either mode.
        generalNotice.Visible=!showTower;
        composition.Visible=!showTower && !terminal;
        bool showRewards=!showTower && Run.RewardPreviewEnabled;
        rewardSummary.Visible=showRewards && liveRewardArt==null;
        if(liveRewardArt!=null)liveRewardArt.Display.Visible=showRewards;
        sellTower.Visible = showTower && selected?.TypeId!=StarterCommander.Id;
        selectedDetails.Visible = showTower;
        targeting.Visible = showTower;
        rangeRing.Visible = showTower;
        upgradeButtons.Visible = showTower;
        constructionButtons.Visible = !showTower;
        placementStatus.Visible = !showTower;
        if (showTower && selected != null)
        {
            sellTower.Text=string.Format(Tr("expedition.sell_refund"),Run.Headquarters.Refund(selected.InvestedCoins));
            var stats=TowerCombat.Stats(selected.Tiers,Run.Headquarters,selected.TypeId);
            bool fixedCommander=selected.TypeId==StarterCommander.Id;
            bool baseBallista=selected.TypeId==BattleTowerCatalog.Ballista.Id;
            bool baseSlow=selected.TypeId==BattleTowerCatalog.Slowing.Id;
            bool baseAir=selected.TypeId==BattleTowerCatalog.AntiAir.Id;
            selectedDetails.Text=(fixedCommander?Tr("settlement.starter_commander"):baseAir?Tr("settlement.research_anti_air"):baseSlow?Tr("settlement.research_slowing"):baseBallista?Tr("settlement.research_ballista"):string.Format(Tr("expedition.tower_progress"),selected.Tiers.A,selected.Tiers.B,selected.Tiers.C))
                +"\n"+string.Format(Tr("expedition.combat_stats"),stats.Damage,stats.IntervalTicks/10.0,stats.Range/1000.0)
                +"\n"+string.Format(Tr("expedition.kill_stats"),selected.Kills,selected.DamageDealt,selected.CoinsEarned);
            targeting.Select((int)selected.Priority);
            rangeRing.Position=ToWorld(selected.Position)+new Vector3(0,.14f,0);
            rangeRing.Scale=new Vector3(stats.Range/1000f,.6f,stats.Range/1000f);
            ShowCoverage(selected.Position,stats.Range,selected.TypeId);
            selectedDetails.Text+="\n"+(baseAir?Tr("expedition.air_coverage"):Tr("expedition.ground_coverage"));
            if(fixedCommander) selectedDetails.Text+="\n"+Tr("expedition.commander_fixed_combat");
            if(baseBallista) selectedDetails.Text+="\n"+Tr("expedition.ballista_info");
            if(baseSlow) selectedDetails.Text+="\n"+Tr("expedition.slowing_info");
            if(baseAir) selectedDetails.Text+="\n"+Tr("expedition.anti_air_info");
            foreach (var pair in branchButtons)
            {
                pair.Value.Visible=!fixedCommander && !baseBallista && !baseSlow && !baseAir;
                int branch=pair.Key;
                int tier=selected.Tiers.At(branch);
                var result=Run.CheckTowerUpgrade(selected.Id,branch);
                string name=branch switch { 0=>Tr("expedition.branch_a"),1=>Tr("expedition.branch_b"),_=>Tr("expedition.branch_c") };
                pair.Value.Text=tier==5?name+" · 5/5":name+" · "+string.Format(Tr("expedition.next_tier"),tier+1,TowerSpecialization.PreviewCost(tier+1));
                pair.Value.Disabled=result!=TowerUpgradeResult.Allowed;
                pair.Value.TooltipText=result switch
                {
                    TowerUpgradeResult.CrossPathLimit=>Tr("expedition.crosspath_limit"),
                    TowerUpgradeResult.NotUnlocked=>Tr("expedition.tier_not_unlocked"),
                    TowerUpgradeResult.MaximumTier=>Tr("expedition.tier_max"),
                    TowerUpgradeResult.InsufficientCoins=>Tr("expedition.no_coins"),
                    _=>connected?Tr("expedition.researched_upgrade"):Tr("expedition.preview_upgrade")
                };
            }
        }
        if(!showTower && (!placing || terminal)) HideCoverage();
        pause.Text=Run.Speed==0?Tr("expedition.resume"):Tr("expedition.pause");
        foreach(var pair in speedButtons)
        {
            pair.Value.Disabled=terminal;
            pair.Value.SetPressedNoSignal(Run.Speed==pair.Key);
        }
        RefreshResults();
    }

    private string EnemyName(string id)=>id switch
    {
        "scout"=>Tr("expedition.enemy_scout"),
        "guard"=>Tr("expedition.enemy_guard"),
        "winged-scout"=>Tr("expedition.enemy_winged"),
        "swift-flier"=>Tr("expedition.enemy_swift"),
        _=>Run.Plan.Enemies.TryGetValue(id,out var definition) && definition.MiniBoss?Tr("expedition.mini_boss"):Tr("expedition.enemy_final")
    };
    private static Vector3 ToWorld(BattlefieldPoint point)=>new(point.X/1000f,0,point.Z/1000f);

    private void CaptureEnemyPositions()
    {
        // Called before EACH executed tick, so even a multi-tick frame retains
        // the exact preceding state, including slows and newly spawned enemies.
        capturedEnemyTick=true;
        previousEnemyDistances.Clear();
        foreach(var enemy in Run.ActiveEnemies)
            previousEnemyDistances[enemy.Id]=enemy.Distance;
    }

    internal static (Vector3 Position,Vector3 Heading) RenderRoutePose(BattlefieldRoute route,EnemyMovement movement,double distance)
    {
        int length=BattlefieldGeometry.TravelLength(route,movement);
        distance=Math.Clamp(distance,0,length);
        if(movement==EnemyMovement.AdvancedFlying)
        {
            Vector3 start=ToWorld(route.Points[0]),end=ToWorld(route.Points[^1]);
            return (start.Lerp(end,length>0?(float)(distance/length):1f)+Vector3.Up*2.5f,end-start);
        }
        // Interpolate path DISTANCE, not endpoints of a tick that can straddle
        // a 90-degree turn. A one-mm interval never cuts an orthogonal corner.
        int floor=(int)Math.Floor(distance),ceil=Math.Min(length,floor+1);
        Vector3 a=ToWorld(route.PositionAt(floor)),b=ToWorld(route.PositionAt(ceil));
        Vector3 heading=ceil>floor?b-a:a-ToWorld(route.PositionAt(Math.Max(0,floor-1)));
        // Aim expects a meaningful vector, not a potentially rounded 1mm delta.
        return (a.Lerp(b,(float)(distance-floor))+(movement==EnemyMovement.Ground?Vector3.Zero:Vector3.Up*2.5f),heading.Normalized());
    }

    private bool capturedEnemyTick;
    private void RenderEnemyPositions()
    {
        double fraction=Math.Clamp(Run.RenderTickFraction,0,1);
        foreach(var enemy in Run.ActiveEnemies)
        {
            if(!enemies.TryGetValue(enemy.Id,out var visual))continue;
            // Restored enemies are initially placed exactly at their saved
            // distance. Spawned enemies begin at zero on the preceding tick.
            int prior=previousEnemyDistances.TryGetValue(enemy.Id,out int previous)?previous:capturedEnemyTick?0:enemy.Distance;
            double distance=prior+(enemy.Distance-prior)*fraction;
            var pose=RenderRoutePose(Run.Plan.Route,Run.Plan.Enemies[enemy.TypeId].Movement,distance);
            visual.Root.Position=pose.Position;
            if(enemyArt.TryGetValue(enemy.Id,out var model))model.Aim(pose.Heading);
        }
    }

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
            enemyArt.Remove(id);
            foreach(var key in effectMarkers.Keys.Where(k=>k.Id==id).ToArray()) effectMarkers.Remove(key);
        }
        foreach(var enemy in Run.ActiveEnemies)
        {
            var def=Run.Plan.Enemies[enemy.TypeId];
            if(!enemies.TryGetValue(enemy.Id,out var visual))
            {
                var root=new Node3D();
                terrain.AddChild(root);
                float size=P0Art.EnemyVisualSize(enemy.TypeId,def.IsBoss,def.MiniBoss);
                var color=def.IsBoss?new Color("#9d5161"):enemy.TypeId=="guard"?new Color("#b67b48"):new Color("#c76350");
                var model=P0Art.Attach(root,"enemy",enemy.TypeId,new Vector3(0,.06f,0),def.Movement==EnemyMovement.Ground?size:size*2.4f,size);
                if(model!=null)
                {
                    enemyArt[enemy.Id]=model;model.State("Move");model.Speed(Run.Speed*VisualPace);
                }
                else
                {
                Box(root,new(0,size*.5f+.06f,0),new(size,size,size),color);
                if(def.Movement!=EnemyMovement.Ground)
                    Box(root,new(0,size*.5f,0),new(size*2.7f,.12f,size*.7f),def.Movement==EnemyMovement.Flying?new Color("#6f9fa8"):new Color("#b28ad0"));
                }
                float artTop=model!=null?model.FittedHeight+.06f:size+.06f;
                Box(root,new(0,artTop+.14f,0),new(1.15f,.07f,.18f),new Color("#30382f"));
                var bar=Box(root,new(0,artTop+.19f,0),new(1.1f,.05f,.14f),new Color("#94d080"));
                MeshInstance3D? shieldBar = null;
                if(def.Shield>0)
                {
                    Box(root,new(0,artTop+.29f,0),new(1.15f,.07f,.18f),new Color("#30382f"));
                    shieldBar=Box(root,new(0,artTop+.34f,0),new(1.1f,.05f,.14f),new Color("#79b9df"));
                }
                if(def.Armor>0 && model==null)
                    Box(root,new(0,size*.5f+.06f,0),new(size+.12f,.2f,size+.12f),new Color("#7b858b"));
                visual=(root,bar,shieldBar);
                enemies.Add(enemy.Id,visual);
            }
            visual.HealthBar.Scale=new Vector3((float)enemy.Health/def.Health,1,1);
            UpdateEffectMarker(enemy.Id,visual.Root,StatusKind.Burn,enemy.Effects.Burn.Active,-.30f,new Color("#f29843"));
            UpdateEffectMarker(enemy.Id,visual.Root,StatusKind.Poison,enemy.Effects.Poison.Active,0,new Color("#8cca65"));
            UpdateEffectMarker(enemy.Id,visual.Root,StatusKind.Slow,enemy.Effects.Slow.Active,.30f,new Color("#79c9ef"));
            if(visual.ShieldBar!=null)
            {
                visual.ShieldBar.Visible=enemy.Shield>0;
                visual.ShieldBar.Scale=new Vector3((float)enemy.Shield/def.Shield,1,1);
            }
        }
    }
    private void UpdateEffectMarker(long id,Node3D root,StatusKind kind,bool active,float offset,Color color)
    {
        var key=(id,kind);
        if(!effectMarkers.TryGetValue(key,out var marker))
        {
            if(!active) return;
            string symbol=kind==StatusKind.Burn?"burn":kind==StatusKind.Poison?"poison":"slow";
            float top=enemies[id].HealthBar.Position.Y+.40f;
            marker=P0Art.Effect(symbol) is Texture2D texture
                ?FeedbackSprite(root,texture,new Vector3(offset,top,0),.0045f)
                :Box(root,new(offset,top,0),new(.18f,.18f,.18f),color,true);
            effectMarkers.Add(key,marker);
        }
        marker.Visible=active;
    }
    public bool EffectVisible(long id,StatusKind kind)=>effectMarkers.TryGetValue((id,kind),out var marker)&&marker.Visible;
    public Vector3 EnemyPosition(long id)=>enemies[id].Root.Position;
    public bool ShieldVisible(long id)=>enemies[id].ShieldBar?.Visible==true;

    private StandardMaterial3D VisualMaterial(Color color,bool unshaded=false)
    {
        var key=(color,unshaded);
        if(!palette.TryGetValue(key,out var material))
        {
            material=new StandardMaterial3D {AlbedoColor=color,Roughness=unshaded?1f:.9f};
            if(unshaded) material.ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded;
            palette.Add(key,material);
        }
        return material;
    }

    private MeshInstance3D Box(Node3D parent,Vector3 position,Vector3 size,Color color,bool unshaded=false)
    {
        if(!boxMeshes.TryGetValue(size,out var mesh))
        {
            mesh=new BoxMesh {Size=size};
            boxMeshes.Add(size,mesh);
        }
        var node=new MeshInstance3D
        {
            Position=position,Mesh=mesh,MaterialOverride=VisualMaterial(color,unshaded)
        };
        parent.AddChild(node);
        return node;
    }
}
