Warning: truncated output (original token count: 66126)
Total output lines: 3887

using Godot;
using Tower.Core;
using System.Linq;

namespace Tower.Game;

/// <summary>World-first settlement HUD and contextual management.</summary>
public partial class Main : Control
{
    private System.Action? safeExit;
    private static readonly string SettlementMenuQaRoot=System.IO.Path.Combine(
        System.IO.Path.GetTempPath(),"tower-menu-"+System.Guid.NewGuid().ToString("N"));
    private static int settlementMenuQaStep;

    // Successful smoke tests construct and detach many disposable scene
    // trees synchronously in _Ready. Do not start C# language shutdown in
    // that same frame while queued deletions and managed resource wrappers
    // may still be awaiting release. Keep this experiment smoke-only.
    private static async void FinishSmoke(SceneTree tree,Main? root)
    {
        try
        {
            tree.Paused=true;
            await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
            await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
            GD.Print("TOWER_SMOKE_SHUTDOWN detached-queue-drained");
            root!.safeExit=null;
            root.QueueFree();
            root=null;
            await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
            await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
            GD.Print("TOWER_SMOKE_SHUTDOWN scene-released");
            // Give unreachable wrappers a chance to release native refs
            // while Godot's C# language and object bindings are still live.
            System.GC.Collect();
            System.GC.WaitForPendingFinalizers();
            await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
            System.GC.Collect();
            System.GC.WaitForPendingFinalizers();
            await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
            GD.Print("TOWER_SMOKE_SHUTDOWN managed-finalizers-drained");
            tree.Quit(0);
        }
        catch(System.Exception ex)
        {
            GD.PushError("Smoke shutdown failed: "+ex);
            tree.Quit(1);
        }
    }
    public override void _Notification(int what)
    {
        if(what==NotificationWMCloseRequest) safeExit?.Invoke();
    }
    public override void _Ready()
    {
        // CSV import generates the translation before runtime; load here rather than
        // asking the engine to load a not-yet-imported resource on a clean editor boot.
        var english = GD.Load<Translation>("res://i18n/bootstrap.en.translation");
        if (english != null) TranslationServer.AddTranslation(english);
        var userArgs=OS.GetCmdlineUserArgs();
        if(userArgs.Contains("--reference-props-qa")){ReferencePropsCapture.Start(this);return;}
        bool smoke = System.Array.Exists(userArgs, arg => arg == "--smoke-test");
        string? qaMode=userArgs.FirstOrDefault(a=>a.StartsWith("--persistence-qa=",System.StringComparison.Ordinal))?.Substring("--persistence-qa=".Length);
        string? qaId=userArgs.FirstOrDefault(a=>a.StartsWith("--persistence-id=",System.StringComparison.Ordinal))?.Substring("--persistence-id=".Length);
        if(qaMode!=null && (smoke || DisplayServer.GetName()!="headless" || qaMode is not ("seed" or "resume" or "recover" or "crash-seed" or "crash-resume" or "uplands-seed" or "uplands-resume" or "uplands-recover") ||
            string.IsNullOrEmpty(qaId) || qaId.Length>64 || !qaId.All(c=>char.IsAsciiLetterOrDigit(c)||c=='-')))
        {
            GD.PushError("Invalid persistence QA arguments.");GetTree().Quit(1);return;
        }
        bool settlementMenuQa=userArgs.Contains("--settlement-menu-smoke");
        if(settlementMenuQa && (smoke || qaMode!=null || DisplayServer.GetName()!="headless"))
        {GD.PushError("Invalid settlement menu smoke arguments.");GetTree().Quit(1);return;}
        SettlementSession FreshSettlement()=>new(stagedIndustrialUnlocks:true,expandedWorld:true,
            riverFrontier:true,riverBends:true);

        void QaTrace(string stage)
        {
            if(qaMode==null)return;
            System.Console.Error.WriteLine($"TOWER_PERSISTENCE_TRACE mode={qaMode} stage={stage}");
            System.Console.Error.Flush();
        }
        QaTrace("ready-enter");
        if (smoke)
            TranslationServer.SetLocale("en");

        MouseFilter = MouseFilterEnum.Ignore;
        // Ordinary new saves (including disposable persistence QA) use
        // staged progression and the expanded v4 world. Keep the established
        // default seed for this rollout. The historical smoke fixture remains
        // unchanged; an existing save replaces this candidate before rendering.
        // Only new ordinary worlds start with bends. Seed the menu QA's
        // original slot with v1 so switching back proves it stays untouched.
        var session = settlementMenuQa && settlementMenuQaStep==0
            ?new SettlementSession(stagedIndustrialUnlocks:true,expandedWorld:true,riverFrontier:true)
            :!smoke && qaMode==null?FreshSettlement():
                new SettlementSession(stagedIndustrialUnlocks:!smoke,expandedWorld:!smoke);
        SettlementSlots? slots=!smoke && qaMode==null?new(settlementMenuQa?
            SettlementMenuQaRoot:ProjectSettings.GlobalizePath("user://")):null;
        int activeSlot=0;
        SettlementSaveStore? saveStore=null;
        long saveRevision=0;
        var qaEpoch=new System.DateTimeOffset(2026,1,1,0,0,0,System.TimeSpan.Zero);
        var startupObserved=qaMode switch {"seed" or "crash-seed"=>qaEpoch,"resume" or "crash-resume"=>qaEpoch.AddHours(8),"recover" or "uplands-seed"=>qaEpoch.AddHours(9),"uplands-resume"=>qaEpoch.AddHours(10),"uplands-recover"=>qaEpoch.AddHours(11),_=>System.DateTimeOffset.UtcNow};
        var saveAnchor=startupObserved;
        OfflineProductionReport? offlineReport=null;
        bool recovered=false;
        if(!smoke)
        {
            try
            {
                activeSlot=slots?.Active()??0;
                string savePath=slots?.SavePath(activeSlot)??
                    ProjectSettings.GlobalizePath($"user://qa-persistence-{qaId}.json");
                if(qaMode is ("seed" or "crash-seed") && (System.IO.File.Exists(savePath)||System.IO.File.Exists(savePath+".bak")))
                    throw new System.InvalidOperationException("QA seed requires a fresh file.");
                if(qaMode is "recover" or "uplands-recover")
                {
                    if(!System.IO.File.Exists(savePath+".bak")) throw new System.InvalidOperationException("QA backup missing.");
                    System.IO.File.WriteAllText(savePath,"corrupt QA primary");
                }
                QaTrace("load-start");
                saveStore=new SettlementSaveStore(savePath);
                var loaded=saveStore.Load();
                QaTrace("load-complete");
                if(qaMode is ("resume" or "recover" or "crash-resume" or "uplands-seed" or "uplands-resume" or "uplands-recover") && loaded==null) throw new System.InvalidOperationException("QA save missing.");
                if(loaded!=null)
                {
                    session=loaded.Session;saveRevision=loaded.Revision;recovered=loaded.RecoveredFromBackup;
                    var clock=new OfflineProductionClock(loaded.AnchorUtc);
                    QaTrace("offline-start");
                    offlineReport=clock.CatchUp(session,saveAnchor);
                    QaTrace("offline-complete");
                    saveAnchor=clock.AnchorUtc;
                }
                // Commit offline credit and anchor before allowing player actions.
                QaTrace("initial-save-start");
                saveRevision=saveStore.Save(session,saveAnchor,saveRevision);
                QaTrace("initial-save-complete");
            }
            catch(System.Exception ex)
            {
                GD.PushError("Civilization load/save refused: "+ex.Message);
                if(qaMode!=null || settlementMenuQa){GetTree().Quit(1);return;}
                var error=new AcceptDialog {Title=Tr("settlement.save_error"),DialogText=Tr("settlement.load_failed")};
                AddChild(error);
                error.Confirmed+=()=>GetTree().Quit(1);
                error.Canceled+=()=>GetTree().Quit(1);
                error.PopupCentered();
                return;
            }
        }
        string? preferencePath=smoke?null:ProjectSettings.GlobalizePath(qaMode==null
            ?"user://wave-preference-v1.txt":$"user://qa-wave-preference-{qaId}.txt");
        bool autoPreference=session.OwnedExpedition?.Auto??false;
        if(preferencePath!=null)
        {
            try
            {
                if(System.IO.File.Exists(preferencePath))
                {
                    string stored=System.IO.File.ReadAllText(preferencePath);
                    if(stored=="auto") autoPreference=true;
                    else if(stored=="manual") autoPreference=false;
                    else GD.PushWarning("Invalid local wave preference; using safe default or restored run.");
                }
            }
            catch(System.Exception ex) when(ex is System.IO.IOException or System.UnauthorizedAccessException)
            { GD.PushWarning("Local wave preference could not be read."); }
        }
        void SetAutoPreference(bool enabled)
        {
            autoPreference=enabled;
            if(preferencePath==null) return;
            string staging=preferencePath+".tmp";
            try
            {
                using(var stream=new System.IO.FileStream(staging,System.IO.FileMode.Create,System.IO.FileAccess.Write,System.IO.FileShare.None))
                {
                    stream.Write(System.Text.Encoding.ASCII.GetBytes(enabled?"auto":"manual"));
                    stream.Flush(flushToDisk:true);
                }
                System.IO.File.Move(staging,preferencePath,true);
            }
            catch(System.Exception ex) when(ex is System.IO.IOException or System.UnauthorizedAccessException)
            { GD.PushWarning("Local wave preference could not be saved."); }
        }
        QaTrace("world-start");
        var world = new SettlementView { Session = session };
        AddChild(world);
        QaTrace("world-ready");
        if(!smoke)
        {
            double fraction=(startupObserved-saveAnchor).TotalSeconds;
            if(fraction>=0 && fraction<1) world.RestoreIndustrialFraction(fraction);
        }
        // Advance the high-water anchor only for actual processed industrial seconds.
        // A wall-clock adjustment while playing cannot silently move the saved anchor.
        world.IndustrialSecondAdvanced+=()=>saveAnchor=saveAnchor.AddSeconds(1);
        var saveError=new AcceptDialog {Title=Tr("settlement.save_error"),DialogText=Tr("settlement.save_failed")};
        AddChild(saveError);
        bool Persist()
        {
            if(saveStore==null) return true;
            try
            {
                saveRevision=saveStore.Save(session,saveAnchor,saveRevision);
                return true;
            }
            catch(System.Exception ex)
            {
                GD.PushError("Civilization save failed: "+ex.Message);
                if(!saveError.Visible) saveError.PopupCentered();
                return false;
            }
        }
        void SafeExit()
        {
            if(Persist())
            {
                if(qaMode!=null) GD.Print("TOWER_PERSISTENCE_"+qaMode.ToUpperInvariant()+"_OK");
                GetTree().Quit();
            }
            else if(qaMode!=null) GetTree().Quit(1);
        }
        safeExit=SafeExit;
        if(!smoke) GetTree().AutoAcceptQuit=false;
        PanelContainer Corner(LayoutPreset anchor, float left, float top, float right, float bottom)
        {
            var panel = new PanelContainer();
            AddChild(panel);
            panel.SetAnchorsAndOffsetsPreset(anchor);
            panel.OffsetLeft = left; panel.OffsetTop = top;
            panel.OffsetRight = right; panel.OffsetBottom = bottom;
            var style = new StyleBoxFlat
            {
                BgColor = new Color("#223035e6"), BorderColor = new Color("#49616b"),
                ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 10, ContentMarginBottom = 10
            };
            style.SetBorderWidthAll(1);
            style.SetCornerRadiusAll(8);
            panel.AddThemeStyleboxOverride("panel", style);
            return panel;
        }
        var center = Corner(LayoutPreset.TopRight, -396, 88, -16, 88);
        center.Visible = false;
        var column = new VBoxContainer();
        column.Alignment = BoxContainer.AlignmentMode.Center;
        column.AddThemeConstantOverride("separation", 5);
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
        footprint.Toggled += large => world.SetFootprint(large);
        var rotate = new Button { Text = Tr("settlement.rotate") };
        rotate.Pressed += () => world.RotateFootprint();
        column.AddChild(rotate);
        var clear = new Button { Text = Tr("settlement.clear_preview"), Disabled = true };
        clear.Pressed += () => world.ClearSelectedVegetation();
        column.AddChild(clear);
        var resource = new Label();
        column.AddChild(resource);
        var management = new Label { Text = Tr("settlement.management_hint") };
        column.AddChild(management);
        var territoryInfo=new Label {Visible=false,AutowrapMode=TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize=new Vector2(290,0)};
        column.AddChild(territoryInfo);
        var territoryBuy=new Button {Text=Tr("settlement.territory_buy"),Visible=false,Disabled=true};
        column.AddChild(territoryBuy);
        var refreshHydro=CreateHydroControls(column,()=>world,()=>{Persist();});
        var territoryDialog=new ConfirmationDialog {Title=Tr("settlement.territory_buy")};
        AddChild(territoryDialog);
        SettlementTile? pendingTerritory=null;
        var shortcuts = new HBoxContainer();
        column.AddChild(shortcuts);
        var hq = new Button { Text = Tr("settlement.hq") };
        var research = new Button { Text = Tr("settlement.research") };
        var commanders = new Button { Text = Tr("settlement.commanders") };
        P0Art.SetIcon(hq,"settlement","hq");
        P0Art.SetIcon(research,"settlement","tower-research");
        P0Art.SetIcon(commanders,"settlement","commanders");
        shortcuts.AddChild(hq); shortcuts.AddChild(research); shortcuts.AddChild(commanders);
        hq.Pressed += () => world.InspectTile(StartingRegion.HeadquartersOrigin);
        research.Pressed += () => world.InspectTile(StartingRegion.TowerResearchOrigin);
        commanders.Pressed += () => world.InspectTile(StartingRegion.CommandersOrigin);
        var inventoryButton = new Button { Text = Tr("settlement.inventory") };
        column.AddChild(inventoryButton);
        var stockPanel = Corner(LayoutPreset.TopLeft, 16, 184, 348, 184);
        stockPanel.Visible = false;
        var pinLabels = new System.Collections.Generic.Dictionary<string, Label>();
        var pinNames = new System.Collections.Generic.Dictionary<string, string>();
        // The growing resource catalog must remain accessible on small screens.
        var stockScroll=new ScrollContainer { HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,
            FollowFocus=true, SizeFlagsVertical=SizeFlags.ExpandFill };
        stockPanel.AddChild(stockScroll);
        var stockRows = new VBoxContainer { SizeFlagsHorizontal=SizeFlags.ExpandFill };
        stockRows.AddThemeConstantOverride("separation", 8);
        stockScroll.AddChild(stockRows);
        stockRows.AddChild(new Label { Text = Tr("settlement.inventory_title") });
        var gridStatus=new Label { Visible=false, AutowrapMode=TextServer.AutowrapMode.WordSmart };
        stockRows.AddChild(gridStatus);
        var gridActual=new Label { Visible=false, AutowrapMode=TextServer.AutowrapMode.WordSmart };
        stockRows.AddChild(gridActual);
        stockRows.AddChild(new Label { Text = Tr("settlement.raw_materials") });
        var stockLabels = new System.Collections.Generic.Dictionary<string, Label>();
        foreach (string id in new[] { "wood", "stone", "copper", "iron", "coal", "plank", "processed-stone", "copper-ingot", "iron-ingot", "copper-wire", "iron-plate", "gears", "oil", "refined-fuel", "gold" })
        {
            var stock = session.Inventory.Get(id);
            if (id == "plank")
                stockRows.AddChild(new Label { Text = Tr("settlement.crafted_materials") });
            if (id == "oil")
                stockRows.AddChild(new Label { Text = Tr("settlement.liquid_materials") });
            if (stock.Category == MaterialCategory.Expedition)
                stockRows.AddChild(new Label { Text = Tr("settlement.expedition_materials") });
            string name = id switch
            {
                "wood" => Tr("settlement.mat_wood"), "stone" => Tr("settlement.mat_stone"),
                "copper" => Tr("settlement.mat_copper"), "iron" => Tr("settlement.mat_iron"),
                "gold" => Tr("settlement.mat_gold"),
                "processed-stone" => Tr("settlement.mat_processed_stone"),
                "coal" => Tr("settlement.mat_coal"),
                "oil" => Tr("settlement.mat_oil"),
                "copper-ingot" => Tr("settlement.mat_copper_ingot"),
                "iron-ingot" => Tr("settlement.mat_iron_ingot"),
                "refined-fuel" => Tr("settlement.mat_refined_fuel"),
                "copper-wire" => Tr("settlement.mat_copper_wire"),
                "iron-plate" => Tr("settlement.mat_iron_plate"),
                "gears" => Tr("settlement.mat_gears"),
                _ => Tr("settlement.mat_plank")
            };
            var row = new HBoxContainer();
            row.AddChild(new Label { Text = name, CustomMinimumSize = new Vector2(104, 0) });
            var amount = new Label { Text = stock.Capacity==null?stock.Quantity.ToString("N0"):string.Format(System.Globalization.CultureInfo.CurrentCulture, "{0:N0} / {1:N0}", stock.Quantity, stock.Capacity) };
            row.AddChild(amount);
            stockLabels.Add(id, amount);
            pinNames.Add(id, name);
            var pin = new CheckButton { Text = Tr("settlement.pin"), ButtonPressed = id is "wood" or "stone" };
            row.AddChild(pin);
            var pinLabel = new Label { Visible = pin.ButtonPressed };
            pinLabels.Add(id, pinLabel);
            pin.Toggled += enabled => pinLabel.Visible = enabled;
            stockRows.AddChild(row);
        }

        var buildPanel = Corner(LayoutPreset.BottomLeft, 16, -410, 436, -76);
        buildPanel.Visible = false;
        // A bounded scroll region prevents long catalog categories and hints
        // from expanding downward into the separately anchored Build toggle.
        var buildScroll=new ScrollContainer { HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode=ScrollContainer.ScrollMode.Auto, FollowFocus=true };
        buildPanel.AddChild(buildScroll);
        var buildColumn = new VBoxContainer { SizeFlagsHorizontal=SizeFlags.ExpandFill };
        buildScroll.AddChild(buildColumn);
        var categoryChoice = new OptionButton();
        categoryChoice.AddItem(Tr("settlement.category_extraction"));
        categoryChoice.AddItem(Tr("settlement.category_storage"));
        categoryChoice.AddItem(Tr("settlement.category_manufacturing"));
        categoryChoice.AddItem(Tr("settlement.category_power"));
        categoryChoice.AddItem(Tr("settlement.category_transport"));
        categoryChoice.AddItem(Tr("settlement.category_regional"));
        buildColumn.AddChild(categoryChoice);
        var cards = new GridContainer { Columns = 2 };
        buildColumn.AddChild(cards);
        var catalogButtons = new System.Collections.Generic.Dictionary<string, Button>();
        var inspectMode = new Button { Text = Tr("settlement.inspect_mode") };
        buildColumn.AddChild(inspectMode);
        var cost = new Label { AutowrapMode=TextServer.AutowrapMode.WordSmart };
        buildColumn.AddChild(cost);
        var buildStatus = new Label { Text = Tr("settlement.build_hint"), AutowrapMode=TextServer.AutowrapMode.WordSmart };
        buildColumn.AddChild(buildStatus);
        var build = new Button { Text = Tr("settlement.build"), Disabled = true };
        buildColumn.AddChild(build);
        string BuildingName(string id) => id switch
        {
            SettlementView.RegionalExtractionType=>Tr("settlement.regional_extraction"),
            SettlementView.RegionalManufacturingType=>Tr("settlement.regional_manufacturing"),
            "lumber" => Tr("settlement.build_lumber"),
            "quarry" => Tr("settlement.build_quarry"),
            "copper-mine" => Tr("settlement.build_copper"),
            "raw-warehouse" => Tr("settlement.build_raw_warehouse"),
            "crafted-warehouse" => Tr("settlement.build_crafted_warehouse"),
            "workshop" => Tr("settlement.build_workshop"),
            "stone-processing-plant" => Tr("settlement.build_stone_plant"),
            "coal-mine" => Tr("settlement.build_coal"),
            "oil-pump" => Tr("settlement.build_oil_pump"),
            "liquid-storage-tank" => Tr("settlement.build_liquid_tank"),
            "smelter" => Tr("settlement.build_smelter"),
            "oil-refinery" => Tr("settlement.build_refinery"),
            "manufacturing-plant" => Tr("settlement.build_factory"),
            "basic-generator" => Tr("settlement.build_generator"),
            "oil-power-plant" => Tr("settlement.build_oil_power"),
            "solar-panel-station" => Tr("settlement.build_solar"),
            _ => Tr("settlement.build_iron")
        };
        var stats = new Label();
        column.AddChild(stats);
        var removeRoad=new Button {Text=Tr("settlement.road_remove"),Visible=false};
        column.AddChild(removeRoad);
        var roadDialog=new ConfirmationDialog {Title=Tr("settlement.road_remove"),DialogText=Tr("settlement.road_remove_confirm")};
        AddChild(roadDialog);
        SettlementTile? pendingRoad=null;
        removeRoad.Pressed+=()=>
        {
            if(!center.Visible || !removeRoad.Visible || !world.SelectedRoad || world.SelectedBuildType!=null ||
                world.IsMoving || session.ManagementLocked)return;
            if(world.SelectedTile is not SettlementTile tile ||
                session.PreviewRoadRemoval(tile) is not RoadRemovalImpact impact)return;
            pendingRoad=tile;
            roadDialog.Title=removeRoad.Text;
            roadDialog.DialogText=(world.SelectedBridge?Tr("settlement.bridge_remove_confirm"):Tr("settlement.road_remove_confirm"))+"\n"+
                string.Format(Tr("settlement.road_remove_impact"),
                    impact.DisconnectedRoads,impact.ExtractorsLosingBonus,impact.ManufacturersLosingBonus);
            roadDialog.PopupCentered();
        };
        roadDialog.Confirmed+=()=>
        {
            if(pendingRoad is SettlementTile tile && center.Visible && removeRoad.Visible)
                world.RemoveSelectedRoad(tile);
            pendingRoad=null;
        };
        var removeRegional=new Button {Text=Tr("settlement.regional_remove"),Visible=false};
        column.AddChild(removeRegional);
        var regionalDialog=new ConfirmationDialog {Title=Tr("settlement.regional_remove"),DialogText=Tr("settlement.regional_remove_confirm")};
        AddChild(regionalDialog);
        RegionalCenterProposal? pendingRegional=null;
        removeRegional.Pressed+=()=>
        {
            if(!center.Visible || !removeRegional.Visible || world.SelectedBuildType!=null ||
                world.IsMoving || session.ManagementLocked || world.SelectedRegionalCenter is not RegionalCenterProposal selectedCenter)return;
            pendingRegional=selectedCenter;regionalDialog.PopupCentered();
        };
        regionalDialog.Canceled+=()=>pendingRegional=null;
        regionalDialog.Confirmed+=()=>
        {
            if(pendingRegional is RegionalCenterProposal expected && center.Visible && removeRegional.Visible)
                world.RemoveSelectedRegionalCenter(expected);
            pendingRegional=null;
        };
        var recipeChoice=new OptionButton {Visible=false};
        column.AddChild(recipeChoice);
        var lockedRecipes=new Label {Visible=false,AutowrapMode=TextServer.AutowrapMode.WordSmart};
        column.AddChild(lockedRecipes);
        var recipePreview=new Label { Visible=false, AutowrapMode=TextServer.AutowrapMode.WordSmart };
        column.AddChild(recipePreview);
        var dependencyButton=new Button { Text=Tr("settlement.dependency_open"),Visible=false };
        column.AddChild(dependencyButton);
        // A separate bounded dialog avoids growing the already busy right
        // management panel. Snapshot only: no live tree rebuild every tick.
        var dependencyDialog=new AcceptDialog { Title=Tr("settlement.dependency_open"),
            Exclusive=true };
        AddChild(dependencyDialog);
        var dependencyScroll=new ScrollContainer { HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,
            CustomMinimumSize=new Vector2(490,245) };
        dependencyDialog.AddChild(dependencyScroll);
        var dependencyLabel=new Label { AutowrapMode=TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal=Control.SizeFlags.ExpandFill };
        dependencyScroll.AddChild(dependencyLabel);
        long? dependencyInstance=null;
        System.Collections.Generic.IReadOnlyList<ManufacturingRecipe> recipeOptions=System.Array.Empty<ManufacturingRecipe>();
        var productionControls = new HBoxContainer { Visible = false };
        column.AddChild(productionControls);
        var productionChoice = new OptionButton();
        productionChoice.AddItem(Tr("settlement.mode_continuous"));
        productionChoice.AddItem(Tr("settlement.mode_quantity"));
        productionChoice.AddItem(Tr("settlement.mode_target"));
        productionChoice.AddItem(Tr("settlement.mode_paused"));
        productionControls.AddChild(productionChoice);
        var productionUnits = new SpinBox { MinValue = 1, MaxValue = SettlementManufacturing.MaximumRequestedUnits, Step = 1, Value = 1, CustomMinimumSize = new Vector2(90, 0), Visible = false };
        productionControls.AddChild(productionUnits);
        var applyProduction = new Button { Text = Tr("settlement.mode_apply") };
        productionControls.AddChild(applyProduction);
        long? editingWorkshop = null;
        int editingWorkshopHq=0;
        productionChoice.ItemSelected += index => productionUnits.Visible = index == 1 || index == 2;
        var upgradeOverview = new Button { Text = Tr("settlement.upgrades"), Visible = false };
        column.AddChild(upgradeOverview);
        var upgradeBranch=new OptionButton {Visible=false};
        upgradeBranch.AddItem(Tr("settlement.upgrade_speed"));
        upgradeBranch.AddItem(Tr("settlement.upgrade_power"));
        upgradeBranch.AddItem(Tr("settlement.upgrade_material"));
        upgradeBranch.AddItem(Tr("settlement.upgrade_fuel"));
        upgradeBranch.Select(0);
        column.AddChild(upgradeBranch);
        var upgradeDetails = new Label { Visible = false, AutowrapMode=TextServer.AutowrapMode.WordSmart };
        column.AddChild(upgradeDetails);
        long? upgradeInstance = null;
        bool showUpgradeDetails = false;
        var upgrade = new Button { Text = Tr("settlement.upgrade"), Visible = false };
        column.AddChild(upgrade);
        // HQ uses one shared contextual panel regardless of physical selection
        // or the HQ shortcut. Mining and Combat are its two primary tabs.
        var hqTabs=new TabContainer { Visible=false, CustomMinimumSize=new Vector2(320,315) };
        column.AddChild(hqTabs);
        var hqMining=new VBoxContainer();
        hqTabs.AddChild(hqMining);
        hqTabs.SetTabTitle(0,Tr("settlement.hq_mining"));
        var hqMiningCost=new Label();
        hqMining.AddChild(hqMiningCost);
        var hqMiningBuy=new Button { Text=Tr("settlement.upgrade_hq") };
        hqMining.AddChild(hqMiningBuy);
        var hqMiningStats=new Label();
        hqMining.AddChild(hqMiningStats);
        var hqScroll=new ScrollContainer { HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled };
        hqTabs.AddChild(hqScroll);
        hqTabs.SetTabTitle(1,Tr("settlement.hq_combat"));
        var hqCombat=new VBoxContainer { SizeFlagsHorizontal=Control.SizeFlags.ExpandFill };
        hqScroll.AddChild(hqCombat);
        var hqRows=new System.Collections.Generic.Dictionary<HeadquartersAttribute,(Label Detail,Button Buy)>();
        string CombatName(HeadquartersAttribute a)=>a switch
        {
            HeadquartersAttribute.MaximumHealth=>Tr("settlement.hq_hp"),
            HeadquartersAttribute.Regeneration=>Tr("settlement.hq_regen"),
            HeadquartersAttribute.TowerDamage=>Tr("settlement.hq_damage"),
            HeadquartersAttribute.TowerAttackSpeed=>Tr("settlement.hq_speed"),
            HeadquartersAttribute.ResourceYield=>Tr("settlement.hq_yield"),
            HeadquartersAttribute.EnemyCoins=>Tr("settlement.hq_coins"),
            _=>Tr("settlement.hq_refund")
        };
        string CombatBenefit(HeadquartersAttribute a)=>a switch
        {
            HeadquartersAttribute.MaximumHealth=>Tr("settlement.hq_benefit_hp"),
            HeadquartersAttribute.Regeneration=>Tr("settlement.hq_benefit_regen"),
            HeadquartersAttribute.ResourceYield=>Tr("settlement.hq_benefit_percent5"),
            HeadquartersAttribute.SellRefund=>Tr("settlement.hq_benefit_refund"),
            _=>Tr("settlement.hq_benefit_percent25")
        };
        foreach(var attribute in System.Enum.GetValues<HeadquartersAttribute>())
        {
            var card=new VBoxContainer();
            var label=new Label { AutowrapMode=TextServer.AutowrapMode.WordSmart };
            var buy=new Button { Text=Tr("settlement.upgrade") };
            card.AddChild(label);
            card.AddChild(buy);
            hqCombat.AddChild(card);
            hqRows.Add(attribute,(label,buy));
        }
        var hqCombatStats=new Label { AutowrapMode=TextServer.AutowrapMode.WordSmart };
        hqCombat.AddChild(hqCombatStats);
        var hqExclusions=new Label { Text=Tr("settlement.hq_commander_only"), AutowrapMode=TextServer.AutowrapMode.WordSmart };
        hqCombat.AddChild(hqExclusions);
        string UpgradeStatus(UpgradeResult result)=>result switch
        {
            UpgradeResult.HeadquartersTier=>Tr("settlement.tier_locked"),
            UpgradeResult.PlayerLevel=>Tr("settlement.player_level_locked"),
            UpgradeResult.StartingAccess=>Tr("settlement.reserve_start"),
            UpgradeResult.InsufficientMaterials=>Tr("settlement.build_unaffordable"),
            UpgradeResult.RecipeUnavailable=>Tr("settlement.hq_recipe_pending"),
            _=>""
        };
        string MaterialCost(System.Collections.Generic.IReadOnlyList<MaterialAmount> amounts)=>string.Join(" · ",
            amounts.Select(a=>$"{pinNames[a.ResourceId]} {a.Quantity}"));
        string OwnedMaterialCost(System.Collections.Generic.IReadOnlyList<MaterialAmount> amounts)=>string.Join(" · ",
            amounts.Select(a=>$"{pinNames[a.ResourceId]} {session.Inventory.Get(a.ResourceId).Quantity}/{a.Quantity}"));
        string RefundText(System.Collections.Generic.IReadOnlyList<MaterialAmount> amounts)=>
            amounts.Count==0?Tr("settlement.no_refund").ToString():MaterialCost(amounts);
        void RefreshHeadquarters()
        {
            hqMiningCost.Text=MaterialCost(SettlementProgression.HeadquartersCost(session.HeadquartersLevel));
            var miningGate=session.CheckHeadquartersUpgrade();
            hqMiningBuy.Disabled=miningGate!=UpgradeResult.Allowed;
            hqMiningStats.Text=string.Format(Tr("settlement.hq_progress"),session.HeadquartersLevel,session.PlayerLevel,session.MaximumUpgradeTier)
                +"\n"+UpgradeStatus(miningGate);
            var snapshot=session.CaptureCombatHeadquarters();
            foreach(var pair in hqRows)
            {
                var attribute=pair.Key;
                int tier=session.CombatTiers.At(attribute);
                var result=session.CheckCombatUpgrade(attribute);
                var recipe=HeadquartersCombatProgression.Cost(attribute,tier+1);
                pair.Value.Detail.Text=string.Format(Tr("settlement.hq_attribute_tier"),CombatName(attribute),tier,session.MaximumUpgradeTier)
                    +"\n"+CombatBenefit(attribute)+(recipe==null?"":" · "+MaterialCost(recipe))
                    +(result==UpgradeResult.Allowed?"":"\n"+UpgradeStatus(result));
                pair.Value.Buy.Disabled=result!=UpgradeResult.Allowed;
            }
            hqCombatStats.Text=string.Format(Tr("settlement.hq_combat_stats"),snapshot.MaximumHealth,
                snapshot.RegenerationPerSecond,snapshot.DamageBonusPercent,snapshot.AttackSpeedBonusPercent,
                snapshot.ResourceYieldBonusPercent,snapshot.EnemyCoinBonusPercent,snapshot.SellRefundPercent);
        }
        var researchBranch=new OptionButton { Visible=false };
        researchBranch.AddItem(Tr("expedition.branch_a"));
        researchBranch.AddItem(Tr("expedition.branch_b"));
        researchBranch.AddItem(Tr("expedition.branch_c"));
        researchBranch.AddItem(Tr("settlement.research_ballista"));
        researchBranch.AddItem(Tr("settlement.research_slowing"));
        researchBranch.AddItem(Tr("settlement.research_anti_air"));
        researchBranch.Select(0);
        column.AddChild(researchBranch);
        var researchRecipe=new Label { Visible=false, AutowrapMode=TextServer.AutowrapMode.WordSmart };
        column.AddChild(researchRecipe);
        var researchBuy=new Button { Text=Tr("settlement.research_buy"),Visible=false };
        column.AddChild(researchBuy);
        var commanderInfo=new Label { Visible=false, AutowrapMode=TextServer.AutowrapMode.WordSmart };
        column.AddChild(commanderInfo);
        var commanderAssign=new Button { Visible=false };
        column.AddChild(commanderAssign);
        var manageRow = new HBoxContainer();
        column.AddChild(manageRow);
        var move = new Button { Text = Tr("settlement.move"), Disabled = true };
        var cancelMove = new Button { Text = Tr("settlement.cancel_move"), Visible = false };
        var demolish = new Button { Text = Tr("settlement.demolish"), Disabled = true };
        manageRow.AddChild(move); manageRow.AddChild(cancelMove); manageRow.AddChild(demolish);
        var dialog = new ConfirmationDialog();
        AddChild(dialog);
        long? pendingDemolition = null;
        System.Collections.Generic.IReadOnlyList<MaterialAmount> BuildCosts(string type)=>type==SettlementView.RoadBuildType?
            SettlementSession.RoadCost: type==SettlementView.BridgeBuildType?SettlementSession.BridgeCost: SettlementView.RegionalType(type)!=null?RegionalCommandPreview.ProposedCost: SettlementSession.Definition(type).Costs;
        int BuildMinimum(string type)=>type is SettlementView.RoadBuildType or SettlementView.BridgeBuildType?1: SettlementView.RegionalType(type)!=null?
            RegionalCommandPreview.MinimumHeadquartersLevel:session.MinimumBuildingHeadquartersLevel(type);
        string RegionalName(RegionalSpecialization kind)=>BuildingName(kind==RegionalSpecialization.Extraction?
            SettlementView.RegionalExtractionType:SettlementView.RegionalManufacturingType);
        void RefreshBuild()
        {
            foreach (var pair in catalogButtons)
            {
                var costs=BuildCosts(pair.Key);
                bool affordable = session.Inventory.TryBatch(costs, []) != null;
                int required=BuildMinimum(pair.Key);
                bool locked=session.HeadquartersLevel<required;
                string name=pair.Key switch {SettlementView.RoadBuildType=>Tr("settlement.road"),
                    SettlementView.BridgeBuildType=>Tr("settlement.bridge"),_=>BuildingName(pair.Key)};
                string label=locked?string.Format(Tr("settlement.build_locked_card"),name,required):name;
                if(pair.Value.Text!=label)pair.Value.Text=label;
                string tooltip=name+"\n"+string.Format(Tr("settlement.build_cost"),MaterialCost(costs))+
                    (locked?"\n"+string.Format(Tr("settlement.build_unlock"),required):"");
                if(pair.Value.TooltipText!=tooltip)pair.Value.TooltipText=tooltip;
                pair.Value.Modulate = affordable && !locked ? Colors.White : new Color("#a1a7ad");
                pair.Value.SetPressedNoSignal(world.SelectedBuildType == pair.Key);
            }
            if (world.SelectedBuildType is string type)
            {
                var costs=BuildCosts(type);
                cost.Text = string.Format(Tr("settlement.owned_cost"), OwnedMaterialCost(costs));
            }
            else cost.Text = "";
            bool selectedLocked=world.SelectedBuildType is string selectedType &&
                selectedType!=SettlementView.RoadBuildType &&
                session.HeadquartersLevel<BuildMinimum(selectedType);
            var result = selectedLocked?BuildResult.HeadquartersUnlock:world.SelectedBuildResult;
            build.Disabled = result != BuildResult.Allowed;
            buildStatus.Text = result switch
            {
                BuildResult.Allowed => Tr("settlement.build_ready"),
                BuildResult.InvalidTerrain => world.SelectedBuildType==SettlementView.BridgeBuildType?
                    Tr("settlement.bridge_invalid"):Tr("settlement.build_invalid"),
                BuildResult.Occupied => Tr("settlement.occupied"),
                BuildResult.NoEligibleDeposit => Tr("settlement.build_adjacent"),
                BuildResult.DepositLimit => Tr("settlement.build_deposit_limit"),
                BuildResult.PlayerLimit => Tr("settlement.build_player_limit"),
                BuildResult.HeadquartersLimit => Tr("settlement.build_hq_limit"),
                BuildResult.HeadquartersUnlock => string.Format(Tr("settlement.build_unlock"),
                    BuildMinimum(world.SelectedBuildType!)),
                BuildResult.StartingAccess => Tr("settlement.reserve_start"),
                BuildResult.InsufficientMaterials => Tr("settlement.build_unaffordable"),
                _ => Tr("settlement.build_hint")
            };
        }
        string TerritoryStatus(TerritoryPurchaseStatus status)=>status switch
        {
            TerritoryPurchaseStatus.Allowed=>Tr("settlement.territory_ready"),
            TerritoryPurchaseStatus.NotAdjacent=>Tr("settlement.territory_adjacent"),
            TerritoryPurchaseStatus.PlayerLevel=>Tr("settlement.player_level_locked"),
            TerritoryPurchaseStatus.ExpeditionVictory=>Tr("settlement.territory_victory_locked"),
            TerritoryPurchas…46126 tokens truncated…       // full storage where InventoryChanged need not fire.
                long toNext=SettlementEvents.IntervalSeconds-session.EventElapsedSeconds%SettlementEvents.IntervalSeconds;
                session.AdvanceOffline(toNext-1);
                RefreshSettlementEvent();
                bool eventOk=!eventIndicator.Visible && eventIndicator.Text.Length==0;
                world.AdvanceIndustrialSecond();
                eventOk &= eventIndicator.Visible && eventIndicator.Text.Contains("+20%") &&
                    eventIndicator.Text.EndsWith("2:00",System.StringComparison.Ordinal);
                var eventWitness=session.Fingerprint();
                RefreshSettlementEvent();RefreshSettlementEvent();
                eventOk &= session.Fingerprint()==eventWitness;
                world.AdvanceIndustrialSecond();
                eventOk &= eventIndicator.Visible && eventIndicator.Text.EndsWith("1:59",System.StringComparison.Ordinal);
                hud.Visible=false;
                eventOk &= !eventIndicator.IsVisibleInTree();
                hud.Visible=true;
                session.AdvanceOffline(118);
                RefreshSettlementEvent();
                eventOk &= eventIndicator.Visible && eventIndicator.Text.EndsWith("0:01",System.StringComparison.Ordinal);
                world.AdvanceIndustrialSecond();
                eventOk &= !eventIndicator.Visible && eventIndicator.Text.Length==0;
                if(!eventOk){GD.PushError("Settlement event status smoke failed.");GetTree().Quit(1);return;}
                GD.Print("TOWER_SETTLEMENT_EVENT_UI_OK");
                categoryChoice.Select(0);PopulateCategory(0);
                bool unlockUiOk=session.HeadquartersLevel==2 && session.StagedIndustrialUnlocks &&
                    catalogButtons["copper-mine"].Text==BuildingName("copper-mine") &&
                    catalogButtons["oil-pump"].Text.Contains("HQ 3");
                catalogButtons["oil-pump"].EmitSignal(Button.SignalName.Pressed);
                world.InspectTile(new(15,1));
                unlockUiOk &= build.Disabled && buildStatus.Text.Contains("HQ 3");
                world.SelectBuildType(null);
                if(!unlockUiOk){GD.PushError("Staged catalog unlock UI smoke failed.");GetTree().Quit(1);return;}
                categoryChoice.Select(5);PopulateCategory(5);
                unlockUiOk &= catalogButtons.Count==2 && catalogButtons.Values.All(c=>c.Text.Contains("HQ 4"));
                catalogButtons[SettlementView.RegionalExtractionType].EmitSignal(Button.SignalName.Pressed);
                unlockUiOk &= build.Disabled && buildStatus.Text.Contains("HQ 4");
                world.SelectBuildType(null);
                if(!unlockUiOk){GD.PushError("Regional catalog HQ lock smoke failed.");GetTree().Quit(1);return;}
                GD.Print("TOWER_STAGED_CATALOG_UI_OK");

                // Reuse the earned-victory staged settlement instead of
                // creating another native scene or granting XP/materials.
                void RequireStagedUi(bool ok,string message)
                {
                    if(!ok)throw new System.InvalidOperationException("Staged recipe UI: "+message);
                }
                void BuildStaged(string type,SettlementTile tile)
                {
                    for(int sec=0;sec<240 && session.CheckBuild(type,tile)!=BuildResult.Allowed;sec++)
                        world.AdvanceIndustrialSecond();
                    world.SelectBuildType(type);world.InspectTile(tile);
                    RequireStagedUi(world.BuildSelected()==BuildResult.Allowed,"construct "+type);
                    world.SelectBuildType(null);
                }
                try
                {
                    BuildStaged("raw-warehouse",new(5,4));
                    BuildStaged("crafted-warehouse",new(5,3));
                    BuildStaged("stone-processing-plant",new(6,6));
                    // Keep the same paid connected edge through real facility
                    // construction. HQ changes alone must not replace vehicles.
                    var fleetA=new SettlementTile(8,6);
                    var fleetB=new SettlementTile(9,6);
                    foreach(var tile in new[]{fleetA,fleetB})
                    {
                        for(int sec=0;sec<240 && session.CheckRoad(tile)!=BuildResult.Allowed;sec++)
                            world.AdvanceIndustrialSecond();
                        world.SelectBuildType(SettlementView.RoadBuildType);world.InspectTile(tile);
                        RequireStagedUi(world.BuildSelected()==BuildResult.Allowed,"paid fleet road");
                    }
                    world.SelectBuildType(null);
                    RequireStagedUi(world.RenderedRoadVehicles==1 && world.RenderedRoadVehicleStyle==TransportVehicleStyle.Cart,
                        "early connected road renders cart");
                    for(int sec=0;sec<240 && session.CheckHeadquartersUpgrade()!=UpgradeResult.Allowed;sec++)
                        world.AdvanceIndustrialSecond();
                    hq.EmitSignal(Button.SignalName.Pressed);hqTabs.CurrentTab=0;RefreshManagement();
                    RequireStagedUi(!hqMiningBuy.Disabled,"earned HQ3 available");
                    hqMiningBuy.EmitSignal(Button.SignalName.Pressed);
                    RequireStagedUi(session.HeadquartersLevel==3,"paid HQ3");
                    RequireStagedUi(world.RenderedRoadVehicleStyle==TransportVehicleStyle.Cart,
                        "HQ upgrade alone retains cart");
                    BuildStaged("copper-mine",new(4,12));
                    BuildStaged("iron-mine",new(13,12));
                    BuildStaged("coal-mine",new(1,14));
                    BuildStaged("smelter",new(6,4));
                    RequireStagedUi(world.RenderedRoadVehicles==1 && world.RenderedRoadVehicleStyle==TransportVehicleStyle.IndustrialHauler,
                        "installed smelter changes cart to hauler");
                    BuildStaged("manufacturing-plant",new(7,4));
                    BuildStaged("basic-generator",new(8,4));
                    world.InspectTile(new(7,4));
                    long stagedFactory=session.BuildingAt(new(7,4))!.Id;
                    string beforeLockedRecipe=session.Fingerprint();
                    RequireStagedUi(center.Visible && recipeChoice.Visible && recipeChoice.ItemCount==2 &&
                        lockedRecipes.Visible && lockedRecipes.Text.Contains("Gears (HQ 4)") &&
                        !recipeOptions.Any(r=>r.Id=="make-gears"),"HQ3 upcoming gear only");
                    RequireStagedUi(DependencyText(SettlementManufacturing.GearRecipe).Contains("HQ 4") &&
                        !session.TrySetManufacturingOrder(stagedFactory,"make-gears",ProductionMode.Quantity,1) &&
                        session.Fingerprint()==beforeLockedRecipe,"locked recipe and dependency threshold");
                    recipeChoice.Select(1);recipeChoice.EmitSignal("item_selected",1L);
                    RequireStagedUi(recipePreview.Visible && session.Fingerprint()==beforeLockedRecipe,"eligible draft is read-only");
                    productionChoice.Select((int)ProductionMode.Paused);
                    applyProduction.EmitSignal(Button.SignalName.Pressed);
                    RequireStagedUi(session.Buildings.Single(b=>b.Id==stagedFactory).RecipeId=="make-iron-plate","HQ3 eligible recipe applied");
                    for(int sec=0;sec<240 && session.CheckHeadquartersUpgrade()!=UpgradeResult.Allowed;sec++)
                        world.AdvanceIndustrialSecond();
                    hq.EmitSignal(Button.SignalName.Pressed);hqTabs.CurrentTab=0;RefreshManagement();
                    RequireStagedUi(!hqMiningBuy.Disabled,"earned HQ4 available");
                    hqMiningBuy.EmitSignal(Button.SignalName.Pressed);
                    RequireStagedUi(session.HeadquartersLevel==4,"paid HQ4");
                    world.InspectTile(new(7,4));
                    RequireStagedUi(recipeChoice.ItemCount==3 && !lockedRecipes.Visible &&
                        recipeChoice.Selected==1 && recipeOptions[2].Id=="make-gears","gear automatically available with saved active recipe");
                    // Produce the actual prerequisites before choosing gear.
                    long stagedSmelter=session.BuildingAt(new(6,4))!.Id;
                    RequireStagedUi(session.TrySetManufacturingOrder(stagedSmelter,"smelt-iron",ProductionMode.Quantity,1),"order iron");
                    for(int sec=0;sec<240 && session.CheckManufacturing(stagedSmelter)!=ManufacturingStatus.OrderComplete;sec++)
                        world.AdvanceIndustrialSecond();
                    RequireStagedUi(session.CheckManufacturing(stagedSmelter)==ManufacturingStatus.OrderComplete,"smelt iron");
                    RequireStagedUi(session.TrySetManufacturingOrder(stagedFactory,"make-iron-plate",ProductionMode.Quantity,1),"order plate");
                    for(int sec=0;sec<240 && session.CheckManufacturing(stagedFactory)!=ManufacturingStatus.OrderComplete;sec++)
                        world.AdvanceIndustrialSecond();
                    RequireStagedUi(session.CheckManufacturing(stagedFactory)==ManufacturingStatus.OrderComplete,"make plate");
                    recipeChoice.Select(2);recipeChoice.EmitSignal("item_selected",2L);
                    string beforeGearDraft=session.Fingerprint();
                    RequireStagedUi(recipePreview.Visible && OpenDependencies() &&
                        dependencyLabel.Text.Contains("HQ 4") && dependencyLabel.Text.Contains("Iron plate 1") &&
                        session.Fingerprint()==beforeGearDraft,"HQ4 gear dependency and draft");
                    dependencyDialog.Hide();
                    productionChoice.Select((int)ProductionMode.Quantity);productionUnits.Value=1;
                    applyProduction.EmitSignal(Button.SignalName.Pressed);
                    RequireStagedUi(session.Buildings.Single(b=>b.Id==stagedFactory).RecipeId=="make-gears","apply unlocked gear");
                    for(int sec=0;sec<240 && session.CheckManufacturing(stagedFactory)!=ManufacturingStatus.OrderComplete;sec++)
                        world.AdvanceIndustrialSecond();
                    RequireStagedUi(session.Inventory.Get("gears").Quantity==1 &&
                        session.CheckManufacturing(stagedFactory)==ManufacturingStatus.OrderComplete,"actual powered gear output");
                    GD.Print("TOWER_STAGED_RECIPE_UI_OK");
                    RequireStagedUi(session.TrySetManufacturingOrder(stagedSmelter,"smelt-iron",ProductionMode.Continuous,0),"replenish regional construction iron");
                    var regionalTile=new SettlementTile(6,3);
                    for(int sec=0;sec<240 && session.CheckRegionalCenter(regionalTile,RegionalSpecialization.Extraction)!=BuildResult.Allowed;sec++)
                        world.AdvanceIndustrialSecond();
                    categoryChoice.Select(5);PopulateCategory(5);buildPanel.Visible=true;
                    RequireStagedUi(catalogButtons.Values.All(c=>!c.Text.Contains("HQ 4")),"regional catalog unlocked");
                    catalogButtons[SettlementView.RegionalExtractionType].EmitSignal(Button.SignalName.Pressed);
                    world.InspectTile(regionalTile);
                    RequireStagedUi(!build.Disabled && cost.Text.Contains("Iron ingot"),"regional construction ready");
                    build.EmitSignal(Button.SignalName.Pressed);
                    RequireStagedUi(session.HasRegionalCenter(regionalTile) && world.RenderedRegionalCenters==1,"paid regional build via catalog");
                    world.SelectBuildType(null);world.InspectTile(regionalTile);
                    // Center (6,3) is one tile from the four-cell radius
                    // extending past the northern owned boundary. Only
                    // owned cells are rendered: 40 of the 41 diamond cells.
                    RequireStagedUi(!session.Region.OwnsTile(new(6,-1)),"regional fixture northern plot unowned");
                    RequireStagedUi(center.Visible && removeRegional.Visible && stats.Text.Contains("10%") &&
                        manageRow.Visible && !move.Disabled,"regional coverage inspection controls");
                    RequireStagedUi(world.VisibleRegionalCoverageTiles==40,
                        $"regional boundary coverage: expected 40, actual {world.VisibleRegionalCoverageTiles}");
                    world.InspectTile(new(4,3));
                    RequireStagedUi(stats.Text.Contains("Regional bonus: +10%") && world.VisibleRegionalCoverageTiles==0,"covered extraction UI");
                    world.InspectTile(regionalTile);
                    string beforeMove=session.Fingerprint();
                    move.EmitSignal(Button.SignalName.Pressed);
                    RequireStagedUi(world.MovingRegionalOrigin==regionalTile && cancelMove.Visible,"regional relocation starts");
                    world.InspectTile(new(7,7));
                    RequireStagedUi(move.Disabled && world.VisibleRegionalCoverageTiles==0,"occupied destination rejected");
                    move.EmitSignal(Button.SignalName.Pressed);
                    RequireStagedUi(session.Fingerprint()==beforeMove && world.IsMoving,"invalid move is atomic");
                    cancelMove.EmitSignal(Button.SignalName.Pressed);
                    RequireStagedUi(!world.IsMoving && world.MovingRegionalOrigin==null && !cancelMove.Visible &&
                        world.VisibleRegionalCoverageTiles==0,"regional cancel clears current world move and preview");
                    RequireStagedUi(session.Fingerprint()==beforeMove,"regional cancel preserves settlement fingerprint");
                    world.InspectTile(regionalTile);
                    move.EmitSignal(Button.SignalName.Pressed);
                    var destination=new SettlementTile(6,2);
                    world.InspectTile(destination);
                    RequireStagedUi(!move.Disabled && session.Fingerprint()==beforeMove,"valid coverage preview is read-only");
                    // Moving one tile north clips four markers, not one.
                    RequireStagedUi(world.VisibleRegionalCoverageTiles==37,
                        $"regional destination boundary coverage: expected 37, actual {world.VisibleRegionalCoverageTiles}");
                    var beforeMoveStock=session.Inventory;
                    move.EmitSignal(Button.SignalName.Pressed);
                    RequireStagedUi(!world.IsMoving && session.RegionalCenterAt(destination)?.Specialization==RegionalSpecialization.Extraction &&
                        !session.HasRegionalCenter(regionalTile) && world.RenderedRegionalCenters==1 &&
                        session.Inventory.Materials.Values.SequenceEqual(beforeMoveStock.Materials.Values),"free regional relocation retains specialization and visual");
                    RequireStagedUi(world.VisibleRegionalCoverageTiles==37,"confirmed relocation retains clipped coverage");
                    world.InspectTile(new(4,3));
                    RequireStagedUi(stats.Text.Contains("Regional bonus: +10%"),"relocated coverage applies");
                    regionalTile=destination;
                    world.InspectTile(regionalTile);
                    string regionalBefore=session.Fingerprint();
                    removeRegional.EmitSignal(Button.SignalName.Pressed);
                    regionalDialog.EmitSignal(ConfirmationDialog.SignalName.Canceled);regionalDialog.Hide();
                    regionalDialog.EmitSignal(ConfirmationDialog.SignalName.Confirmed);
                    RequireStagedUi(session.Fingerprint()==regionalBefore,"canceled regional removal safe");
                    removeRegional.EmitSignal(Button.SignalName.Pressed);
                    regionalDialog.EmitSignal(ConfirmationDialog.SignalName.Confirmed);regionalDialog.Hide();
                    RequireStagedUi(!session.HasRegionalCenter(regionalTile) && world.RenderedRegionalCenters==0 &&
                        world.VisibleRegionalCoverageTiles==0,"confirmed regional removal hides coverage");
                    GD.Print("TOWER_REGIONAL_CENTER_UI_OK");

                    // Earn a real copper component for the solar facility.
                    RequireStagedUi(session.TrySetManufacturingOrder(stagedSmelter,"smelt-copper",ProductionMode.Quantity,1),
                        "order copper for fleet technology");
                    for(int sec=0;sec<240 && session.CheckManufacturing(stagedSmelter)!=ManufacturingStatus.OrderComplete;sec++)
                        world.AdvanceIndustrialSecond();
                    RequireStagedUi(session.CheckManufacturing(stagedSmelter)==ManufacturingStatus.OrderComplete,"smelt copper for solar");
                    RequireStagedUi(session.TrySetManufacturingOrder(stagedFactory,"make-copper-wire",ProductionMode.Quantity,1),
                        "order wire for solar");
                    for(int sec=0;sec<240 && session.CheckManufacturing(stagedFactory)!=ManufacturingStatus.OrderComplete;sec++)
                        world.AdvanceIndustrialSecond();
                    RequireStagedUi(session.CheckManufacturing(stagedFactory)==ManufacturingStatus.OrderComplete,"produce wire for solar");
                    RequireStagedUi(session.HeadquartersLevel==4 && world.RenderedRoadVehicleStyle==TransportVehicleStyle.IndustrialHauler,
                        "HQ4 without solar retains hauler");
                    BuildStaged("solar-panel-station",new(9,4));
                    RequireStagedUi(world.RenderedRoadVehicles==1 && world.RenderedRoadVehicleStyle==TransportVehicleStyle.ElectricCarrier,
                        "paid solar construction changes hauler to carrier");
                    string fleetBefore=session.Fingerprint();
                    var reopenedFleet=new SettlementView{Session=session};
                    AddChild(reopenedFleet);
                    bool fleetRestored=reopenedFleet.RenderedRoadVehicles==1 &&
                        reopenedFleet.RenderedRoadVehicleStyle==TransportVehicleStyle.ElectricCarrier &&
                        reopenedFleet.RenderedRoads==2 && session.Fingerprint()==fleetBefore;
                    RemoveChild(reopenedFleet);reopenedFleet.QueueFree();
                    world.SetWorldInteraction(true);
                    RequireStagedUi(fleetRestored,"recreated view restores electric fleet without mutation");
                    world.InspectTile(new(9,4));
                    long fleetSolarId=session.BuildingAt(new(9,4))!.Id;
                    RequireStagedUi(world.DemolishSelected(fleetSolarId) && world.RenderedRoadVehicles==1 &&
                        world.RenderedRoadVehicleStyle==TransportVehicleStyle.IndustrialHauler,"demolish solar restores hauler");
                    world.InspectTile(fleetA);
                    RequireStagedUi(world.RemoveSelectedRoad(fleetA) && world.RenderedRoadVehicles==0,
                        "disconnect fleet from headquarters");
                    world.InspectTile(fleetB);
                    RequireStagedUi(world.RemoveSelectedRoad(fleetB) && world.RenderedRoads==0,
                        "remove remaining isolated road");
                    GD.Print("TOWER_TRANSPORT_EVOLUTION_UI_OK");

                    // The same v4 settlement has two legitimately earned
                    // gems left. Win the authored T2 battle for the outer
                    // purchase; do not grant XP/currency or edit a checkpoint.
                    for(int sec=0;sec<240 && session.CheckAntiAirResearch()!=UpgradeResult.Allowed;sec++)
                        world.AdvanceIndustrialSecond();
                    RequireStagedUi(session.TryResearchAntiAir()==UpgradeResult.Allowed,"outer paid anti-air research");
                    var outerUiBattle=session.BeginStarterExpedition(2)??throw new System.InvalidOperationException("Outer T2 entry refused.");
                    RequireStagedUi(outerUiBattle.TryPlaceTower(BattleTowerCatalog.AntiAir.Id,new(2000,4500))==TowerPlacementResult.Allowed,
                        "outer T2 actual air defense");
                    int outerUiPosition=0;
                    for(int waveIndex=0;waveIndex<22 && !outerUiBattle.IsTerminal;waveIndex++)
                    {
                        while(outerUiBattle.Coins>=BattleTowerCatalog.Starter.Cost && outerUiPosition<positions.Length)
                            outerUiBattle.TryPlaceTower(BattleTowerCatalog.Starter.Id,positions[outerUiPosition++]);
                        foreach(var tower in outerUiBattle.Towers.ToArray())
                            for(int branch=0;branch<2;branch++)
                                if(outerUiBattle.CheckTowerUpgrade(tower.Id,branch)==TowerUpgradeResult.Allowed)
                                    outerUiBattle.TryUpgradeTower(tower.Id,branch);
                        RequireStagedUi(outerUiBattle.StartWave(),"outer T2 authored wave");
                        outerUiBattle.AdvanceHost(System.TimeSpan.FromSeconds(100));
                        RequireStagedUi(session.SyncExpeditionRewards(),"outer T2 actual reward receipt");
                    }
                    RequireStagedUi(outerUiBattle.Phase==ExpeditionPhase.Completed &&
                        outerUiBattle.Towers.Any(t=>t.TypeId==BattleTowerCatalog.AntiAir.Id && t.Kills>0) &&
                        session.HighestStarterVictory==2 && session.Gems==6 && session.Keys==3,
                        "outer T2 earned victory and currency");
                    RequireStagedUi(session.FinishExpedition(),"outer T2 return");
                    RefreshStock();RefreshProgress();
                    world.SelectBuildType(null);world.InspectTile(outerUiDeposit.Tile);
                    string outerUiBefore=session.Fingerprint();
                    long outerUiXp=session.Experience,outerUiKeys=session.Keys,outerUiGold=session.Inventory.Get("gold").Quantity;
                    RequireStagedUi(territoryBuy.Visible && !territoryBuy.Disabled &&
                        territoryInfo.Text.Contains(string.Format(Tr("settlement.territory_victory"),2)) &&
                        session.Territories.Check(outerUiPlot,session.PlayerLevel,session.HighestStarterVictory,session.Gems)==TerritoryPurchaseStatus.Allowed,
                        "earned outer purchase available");
                    territoryBuy.EmitSignal(Button.SignalName.Pressed);
                    RequireStagedUi(territoryDialog.Visible && pendingTerritory==outerUiPlot &&
                        territoryDialog.DialogText.Contains("No keys or collectible rewards"),"outer confirmation warning");
                    territoryDialog.EmitSignal(ConfirmationDialog.SignalName.Canceled);territoryDialog.Hide();
                    territoryDialog.EmitSignal(ConfirmationDialog.SignalName.Confirmed);
                    RequireStagedUi(pendingTerritory==null && session.Fingerprint()==outerUiBefore,"outer cancel atomic");
                    territoryBuy.EmitSignal(Button.SignalName.Pressed);
                    world.InspectTile(new(47,47));
                    territoryDialog.EmitSignal(ConfirmationDialog.SignalName.Confirmed);territoryDialog.Hide();
                    RequireStagedUi(pendingTerritory==null && session.Fingerprint()==outerUiBefore,"outer stale confirmation rejected");
                    world.InspectTile(outerUiDeposit.Tile);
                    territoryBuy.EmitSignal(Button.SignalName.Pressed);
                    territoryDialog.EmitSignal(ConfirmationDialog.SignalName.Confirmed);territoryDialog.Hide();
                    var outerUiReveal=session.Territories.Reveal(outerUiPlot)??throw new System.InvalidOperationException("Outer purchase reveal missing.");
                    RequireStagedUi(session.Gems==3 && session.Experience==outerUiXp && session.Keys==outerUiKeys &&
                        session.Inventory.Get("gold").Quantity==outerUiGold &&
                        world.RenderedOwnedPlots==3 && world.RenderedBiomeSurfaces==25 && world.BiomeSurfaceBuilds==27 &&
                        session.Region.OwnsTile(outerUiSite) && !territoryBuy.Visible &&
                        territoryInfo.Text.Contains(string.Format(Tr("settlement.territory_owned"),outerUiReveal.RichnessPercent)) &&
                        currencyLabel.Text==string.Format(Tr("settlement.earned_currencies"),session.Experience,session.Keys,session.Gems),
                        "outer purchase exact debit, localized reveal and one surface rebuild");
                    string outerUiPurchased=session.Fingerprint();
                    territoryDialog.EmitSignal(ConfirmationDialog.SignalName.Confirmed);
                    world.RefreshTerritoryArt();
                    RequireStagedUi(session.Fingerprint()==outerUiPurchased && world.BiomeSurfaceBuilds==27,"outer purchase idempotent");

                    var outerUiClear=OuterWorldGeneration.Generate(session.Territories.Seed,outerUiPlot).Features
                        .First(p=>p.Value==SettlementTerrain.Vegetation).Key;
                    int outerUiTrees=world.RenderedVegetation;
                    world.InspectTile(outerUiClear);
                    RequireStagedUi(clear.Visible && !clear.Disabled,"outer clearing available");
                    clear.EmitSignal(Button.SignalName.Pressed);
                    RequireStagedUi(session.Region.TerrainAt(outerUiClear)==SettlementTerrain.Grass &&
                        world.RenderedVegetation==outerUiTrees-1,"outer clearing actual visual removal");
                    string outerUiType=outerUiDeposit.ResourceId=="wood"?"lumber":"quarry";
                    for(int sec=0;sec<240 && session.CheckBuild(outerUiType,outerUiSite)!=BuildResult.Allowed;sec++)
                        world.AdvanceIndustrialSecond();
                    categoryChoice.Select(0);PopulateCategory(0);buildPanel.Visible=true;
                    catalogButtons[outerUiType].EmitSignal(Button.SignalName.Pressed);
                    world.InspectTile(outerUiSite);
                    RequireStagedUi(!build.Disabled,"outer paid construction available");
                    int outerUiBuildingCount=world.RenderedExtractionBuildings;
                    build.EmitSignal(Button.SignalName.Pressed);
                    world.SelectBuildType(null);
                    var outerUiBuilding=session.BuildingAt(outerUiSite)??throw new System.InvalidOperationException("Outer construction missing.");
                    RequireStagedUi(outerUiBuilding.DepositId==outerUiDeposit.Id &&
                        world.RenderedExtractionBuildings==outerUiBuildingCount+1,"outer native extractor deposit binding");

                    // A real isolated disk save, not merely a recreated view
                    // over the same session. Clean it up in every outcome.
                    string outerUiDir=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"tower-native-outer-"+System.Guid.NewGuid().ToString("N"));
                    try
                    {
                        var outerUiStore=new SettlementSaveStore(System.IO.Path.Combine(outerUiDir,"civilization.json"));
                        string outerUiFingerprint=session.Fingerprint();
                        RequireStagedUi(outerUiStore.Save(session,System.DateTimeOffset.UnixEpoch,0)==1,"outer native disk save");
                        var outerUiRestored=outerUiStore.Load()?.Session??throw new System.InvalidOperationException("Outer native restore missing.");
                        RequireStagedUi(outerUiRestored.Fingerprint()==outerUiFingerprint &&
                            outerUiRestored.Territories.PolicyVersion==TerritoryLedger.ExpandedWorldVersion &&
                            outerUiRestored.Territories.Seed==123 && outerUiRestored.Territories.Reveal(outerUiPlot)==outerUiReveal,
                            "outer restored policy, ownership and exact state");
                        RemoveChild(world);world.QueueFree();
                        session=outerUiRestored;
                        world=new SettlementView{Session=session};AddChild(world);
                        world.TileSelected+=OnTileSelected;
                        world.InventoryChanged+=RefreshStock;
                        world.InventoryChanged+=RefreshProgress;
                        world.IndustrialSecondAdvanced+=RefreshSettlementEvent;
                        world.GamepadMenuFocus=buildToggle;
                        RefreshStock();RefreshProgress();RefreshSettlementEvent();
                        world.InspectTile(outerUiDeposit.Tile);
                        RequireStagedUi(world.IsReady && world.RenderedGroundPlots==25 &&
                            world.RenderedOwnedPlots==3 && world.RenderedBiomeSurfaces==25 && world.BiomeSurfaceBuilds==25 &&
                            world.RenderedDeposits==30 && world.RenderedVegetation==outerUiTrees-1 &&
                            world.RenderedExtractionBuildings==outerUiBuildingCount+1 &&
                            territoryInfo.Text.Contains(string.Format(Tr("settlement.territory_owned"),outerUiReveal.RichnessPercent)) &&
                            !territoryBuy.Visible,"outer native restored surfaces, clearing and territory UI");
                        world.InspectTile(outerUiSite);
                        RequireStagedUi(world.SelectedBuilding?.Id==outerUiBuilding.Id &&
                            session.Fingerprint()==outerUiFingerprint,"outer native restored extractor inspection");
                    }
                    finally
                    {
                        if(System.IO.Directory.Exists(outerUiDir))System.IO.Directory.Delete(outerUiDir,true);
                    }
                    GD.Print("TOWER_EXPANDED_WORLD_PURCHASE_RESTORE_OK earned=7 spent=4 remaining=3 owned=3");
                    // Reuse this earned HQ4 settlement after its outer-world
                    // witness. Exercise real native entry and return handlers
                    // with the second route, and the same startup restore path.
                    expeditionTier.Select(5);RefreshExpeditionAccess();
                    RequireStagedUi(!expeditionButton.Disabled && session.HighestExpeditionVictory(2)==0 &&
                        expeditionIntel.Text==string.Format(Tr("expedition.intel_standard"),10),"L2T1 earned HQ entry ready");
                    long uplandsNativeGold=session.Inventory.Get("gold").Quantity,uplandsNativeXp=session.Experience,
                        uplandsNativeKeys=session.Keys,uplandsNativeGems=session.Gems;
                    expeditionButton.EmitSignal(Button.SignalName.Pressed);
                    var uplandsNativeView=expedition??throw new System.InvalidOperationException("Native L2 entry missing.");
                    uplandsNativeView.SetAutoControl(false);
                    RequireStagedUi(session.OwnedExpeditionLevel==2 && session.OwnedExpeditionTier==1 &&
                        uplandsNativeView.ExpeditionIdentityText=="Expedition L2T1" && uplandsNativeView.IsReady &&
                        uplandsNativeView.HasCurrentCamera && uplandsNativeView.RenderedSegments==5 &&
                        uplandsNativeView.RenderedObstacles==0 &&
                        uplandsNativeView.Run.Plan.Route.Points[0]==new BattlefieldPoint(0,11000) &&
                        !world.WorldInteractionEnabled && !hud.Visible,"L2 actual route and native identity");
                    RequireStagedUi(uplandsNativeView.PlaceTower(new(4500,9000),StarterCommander.Id)==TowerPlacementResult.Allowed,
                        "L2 native free commander");
                    var uplandsNativeSites=new BattlefieldPoint[]{
                        new(2000,9000),new(4000,9000),new(4500,6500),new(7500,5500),
                        new(8000,2500),new(10000,2500),new(12000,5500),new(14500,5500),
                        new(17500,5500),new(17500,8500),new(19500,8500),new(22000,8500),
                        new(22000,11500),new(19500,11500),new(10000,5500),new(4500,12500),
                        new(2000,12500),new(7500,9000),new(14500,8500),new(17500,11500)
                    };
                    int uplandsNativeNext=0;
                    void PrepareUplandsNative(ExpeditionView battleView)
                    {
                        while(battleView.Run.Coins>=BattleTowerCatalog.Starter.Cost && uplandsNativeNext<uplandsNativeSites.Length)
                            battleView.PlaceTower(uplandsNativeSites[uplandsNativeNext++]);
                        foreach(var tower in battleView.Run.Towers.ToArray())
                            for(int branch=0;branch<2;branch++)
                                if(battleView.Run.CheckTowerUpgrade(tower.Id,branch)==TowerUpgradeResult.Allowed)
                                    RequireStagedUi(battleView.UpgradeTower(tower.Id,branch)==TowerUpgradeResult.Allowed,"L2 native paid tower upgrade");
                    }
                    PrepareUplandsNative(uplandsNativeView);
                    RequireStagedUi(uplandsNativeView.StartWave(),"L2 native start first wave");
                    uplandsNativeView.AdvancePreview(System.TimeSpan.FromMilliseconds(100));
                    RequireStagedUi(uplandsNativeView.RenderedEnemies==1 &&
                        uplandsNativeView.Run.EncounterTick==1,"L2 native active enemy spawn");
                    string uplandsNativeDir=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"tower-native-uplands-"+System.Guid.NewGuid().ToString("N"));
                    try
                    {
                        var uplandsNativeStore=new SettlementSaveStore(System.IO.Path.Combine(uplandsNativeDir,"civilization.json"));
                        var uplandsNativeRun=uplandsNativeView.Run;
                        int uplandsNativeTowerCount=uplandsNativeView.RenderedTowers;
                        RequireStagedUi(uplandsNativeStore.Save(session,System.DateTimeOffset.UnixEpoch,0)==1,"L2 active disk checkpoint");
                        var uplandsNativeLoaded=uplandsNativeStore.Load()?.Session??throw new System.InvalidOperationException("Native L2 checkpoint missing.");
                        RequireStagedUi(uplandsNativeLoaded.Fingerprint()==session.Fingerprint(),"L2 disk settlement exact");
                        DetachExpeditionView();
                        // All settlement buildings and terrain are identical in
                        // this disk snapshot; retain the existing rendered world.
                        session=uplandsNativeLoaded;world.Session=session;
                        expeditionTier.Select(0);
                        RestoreOwnedExpeditionView();
                        uplandsNativeView=expedition??throw new System.InvalidOperationException("Native L2 restore view missing.");
                        RequireStagedUi(expeditionTier.Selected==5 && uplandsNativeView.ExpeditionIdentityText=="Expedition L2T1" &&
                            uplandsNativeView.IsReady && uplandsNativeView.Run.Plan.ContentVersion==ExpeditionCatalog.LevelTwoVersion &&
                            uplandsNativeView.Run.Speed==0 && uplandsNativeView.Run.EncounterTick==1 &&
                            uplandsNativeView.RenderedTowers==uplandsNativeTowerCount && uplandsNativeView.RenderedEnemies==1 &&
                            uplandsNativeView.Run.Towers.SequenceEqual(uplandsNativeRun.Towers) &&
                            uplandsNativeView.Run.ActiveEnemies.SequenceEqual(uplandsNativeRun.ActiveEnemies),
                            "L2 native exact active restore and paused selection");
                        RequireStagedUi(uplandsNativeView.AdvancePreview(System.TimeSpan.FromSeconds(1))==0,"L2 native restored pause");
                        uplandsNativeView.SetSpeed(1);
                        uplandsNativeView.AdvancePreview(System.TimeSpan.FromSeconds(100));
                        for(int encounter=1;encounter<11 && !uplandsNativeView.Run.IsTerminal;encounter++)
                        {
                            PrepareUplandsNative(uplandsNativeView);
                            RequireStagedUi(uplandsNativeView.StartWave(),"L2 native authored wave");
                            uplandsNativeView.AdvancePreview(System.TimeSpan.FromSeconds(100));
                        }
                        var uplandsNativeVictory=uplandsNativeView.Run;
                        RequireStagedUi(uplandsNativeVictory.Phase==ExpeditionPhase.Completed &&
                            uplandsNativeVictory.CompletedEncounters==11 && uplandsNativeView.ResultsVisible &&
                            uplandsNativeView.ResultsTitle==Tr("expedition.victory_title") &&
                            uplandsNativeView.ResultsSubtitle.Contains("L2T1") &&
                            session.HighestExpeditionVictory(2)==1 && session.HighestStarterVictory==2 &&
                            session.Inventory.Get("gold").Quantity==uplandsNativeGold+uplandsNativeVictory.BankedRewards.Resources+uplandsNativeVictory.CompletionRewards.Resources &&
                            session.Experience==uplandsNativeXp+uplandsNativeVictory.BankedRewards.Xp+uplandsNativeVictory.CompletionRewards.Xp &&
                            session.Keys==uplandsNativeKeys+1 && session.Gems==uplandsNativeGems+3 &&
                            !session.SyncExpeditionRewards(),"L2 native real victory and exact receipts");
                        uplandsNativeView.ActivateReturnControl();
                        RequireStagedUi(expedition==null && !session.ManagementLocked && world.WorldInteractionEnabled &&
                            world.HasCurrentCamera && hud.Visible && expeditionTier.Selected==5 &&
                            expeditionAccess.Text.Contains("Replay"),"L2 native return and replay");
                        expeditionTier.Select(6);RefreshExpeditionAccess();
                        RequireStagedUi(!expeditionButton.Disabled && expeditionIntel.Text.Contains(Tr("expedition.intel_air_ready")),
                            "L2T2 earned native unlock and air intel");
                        expeditionTier.Select(7);RefreshExpeditionAccess();
                        RequireStagedUi(expeditionButton.Disabled && expeditionAccess.Text.Contains("L2T2"),
                            "L2T3 native sequential gate");
                        RequireStagedUi(uplandsNativeStore.Save(session,System.DateTimeOffset.UnixEpoch,1)==2 &&
                            uplandsNativeStore.Load()!.Session.Fingerprint()==session.Fingerprint(),"L2 returned victory disk save");
                        GD.Print("TOWER_M06_NATIVE_L2_VICTORY_RESTORE_OK");
                    }
                    finally
                    {
                        if(System.IO.Directory.Exists(uplandsNativeDir))System.IO.Directory.Delete(uplandsNativeDir,true);
                    }
                }
                catch(System.Exception ex){GD.PushError(ex.Message);GetTree().Quit(1);return;}
            }
            P0Art.Report();
            if(System.Environment.GetEnvironmentVariable("TOWER_P0_MODE")=="required" &&
                (!P0Art.VerifyPackage() || P0Art.AttachedCount==0 || P0Art.FallbackCount!=0 ||
                    P0Art.BuildingFacingChecks==0 || P0Art.BuildingFacingFailures!=0))
            {GD.PushError("P0 integrated model verification failed.");GetTree().Quit(1);return;}
            GD.Print($"P0_BUILDING_FACING checks={P0Art.BuildingFacingChecks} failures={P0Art.BuildingFacingFailures}");
            if(System.Environment.GetEnvironmentVariable("TOWER_EXPANSION_MODE")=="required" && !ExpansionArt.Verify())
            {GD.PushError("P1/P2 proposal package verification failed.");GetTree().Quit(1);return;}
            GD.Print("TOWER_BOOTSTRAP_SMOKE_OK");
            FinishSmoke(GetTree(),this);
        }
    }
}
