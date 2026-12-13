using Godot;
using Tower.Core;
using System.Collections.Generic;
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
    private string FacilityActivityText(FacilityActivityState state) => state switch
    {
        FacilityActivityState.Working => Tr("settlement.oil_activity_working"),
        FacilityActivityState.NoStorage => Tr("settlement.oil_activity_no_storage"),
        FacilityActivityState.OilFull => Tr("settlement.oil_activity_oil_full"),
        FacilityActivityState.StorageFull => Tr("settlement.activity_storage_full"),
        FacilityActivityState.MissingInputs => Tr("settlement.oil_activity_input"),
        FacilityActivityState.OutputFull => Tr("settlement.oil_activity_output"),
        FacilityActivityState.StartingReserve => Tr("settlement.reserve_start"),
        FacilityActivityState.Paused => Tr("settlement.mode_paused"),
        FacilityActivityState.OrderComplete => Tr("settlement.order_complete"),
        FacilityActivityState.TargetReached => Tr("settlement.target_reached"),
        FacilityActivityState.NoFuel => Tr("settlement.oil_activity_fuel"),
        _ => Tr("settlement.oil_activity_waiting")
    };

    public override void _Ready()
    {
        // CSV import generates the translation before runtime; load here rather than
        // asking the engine to load a not-yet-imported resource on a clean editor boot.
        var english = GD.Load<Translation>("res://i18n/bootstrap.en.translation");
        if (english != null) TranslationServer.AddTranslation(english);
        var userArgs=OS.GetCmdlineUserArgs();
        if(userArgs.Contains("--terrain-art-audit"))
        {
            SettlementView.AuditTerrainArt(this);
            return;
        }
        bool oilActivityQa=userArgs.Contains("--oil-activity-qa");
        const string firstSessionArg="--first-session-qa=";
        var firstSessionMode=userArgs.FirstOrDefault(a=>a.StartsWith(firstSessionArg,System.StringComparison.Ordinal))
            ?.Substring(firstSessionArg.Length);
        if(firstSessionMode is not (null or "play" or "loss" or "resume" or "post" or "existing"))
        {GD.PushError("Unknown first-session QA phase.");GetTree().Quit(1);return;}
        bool smoke = System.Array.Exists(userArgs, arg => arg == "--smoke-test");
        string? qaMode=userArgs.FirstOrDefault(a=>a.StartsWith("--persistence-qa=",System.StringComparison.Ordinal))?.Substring("--persistence-qa=".Length);
        string? qaId=userArgs.FirstOrDefault(a=>a.StartsWith("--persistence-id=",System.StringComparison.Ordinal))?.Substring("--persistence-id=".Length);
        if(qaMode!=null && (smoke || DisplayServer.GetName()!="headless" || qaMode is not ("seed" or "resume" or "recover" or "crash-seed" or "crash-resume" or "uplands-seed" or "uplands-resume" or "uplands-recover") ||
            string.IsNullOrEmpty(qaId) || qaId.Length>64 || !qaId.All(c=>char.IsAsciiLetterOrDigit(c)||c=='-')))
        {
            GD.PushError("Invalid persistence QA arguments.");GetTree().Quit(1);return;
        }
        string qaDirectory=qaMode==null?"":OS.GetEnvironment("TOWER_PERSISTENCE_QA_DIR");
        if(qaDirectory.Length>0 &&
            (!System.IO.Path.IsPathFullyQualified(qaDirectory) || !System.IO.Directory.Exists(qaDirectory)))
        {GD.PushError("Persistence QA needs an existing absolute directory.");GetTree().Quit(1);return;}
        string QaFile(string name)=>qaDirectory.Length>0?System.IO.Path.Combine(qaDirectory,name):
            ProjectSettings.GlobalizePath("user://"+name);
        bool settlementMenuQa=userArgs.Contains("--settlement-menu-smoke");
        if(firstSessionMode!=null && (smoke || oilActivityQa || qaMode!=null || settlementMenuQa))
        {GD.PushError("First-session QA runs separately from other checks.");GetTree().Quit(1);return;}
        if(oilActivityQa && (smoke || qaMode!=null || settlementMenuQa))
        {GD.PushError("Oil activity QA runs in its own disposable settlement.");GetTree().Quit(1);return;}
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
        var session = oilActivityQa?OilActivityFixture():settlementMenuQa && settlementMenuQaStep==0
            ?new SettlementSession(stagedIndustrialUnlocks:true,expandedWorld:true,riverFrontier:true)
            :!smoke && qaMode==null?FreshSettlement():
                new SettlementSession(stagedIndustrialUnlocks:!smoke,expandedWorld:!smoke);
        SettlementSlots? slots=!smoke && !oilActivityQa && qaMode==null?new(settlementMenuQa?
            SettlementMenuQaRoot:ProjectSettings.GlobalizePath("user://")):null;
        int activeSlot=0;
        SettlementSaveStore? saveStore=null;
        long saveRevision=0;
        var qaEpoch=new System.DateTimeOffset(2026,1,1,0,0,0,System.TimeSpan.Zero);
        var startupObserved=qaMode switch {"seed" or "crash-seed"=>qaEpoch,"resume" or "crash-resume"=>qaEpoch.AddHours(8),"recover" or "uplands-seed"=>qaEpoch.AddHours(9),"uplands-resume"=>qaEpoch.AddHours(10),"uplands-recover"=>qaEpoch.AddHours(11),_=>System.DateTimeOffset.UtcNow};
        var saveAnchor=startupObserved;
        OfflineProductionReport? offlineReport=null;
        bool recovered=false;
        if(!smoke && !oilActivityQa)
        {
            try
            {
                activeSlot=slots?.Active()??0;
                string savePath=slots?.SavePath(activeSlot)??
                    QaFile($"qa-persistence-{qaId}.json");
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
        string? preferencePath=smoke || oilActivityQa?null:qaMode==null
            ?ProjectSettings.GlobalizePath("user://wave-preference-v1.txt"):QaFile($"qa-wave-preference-{qaId}.txt");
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
        var resourceGroup=new VBoxContainer{Visible=false};
        var resourceRow=new HBoxContainer();
        var resourceIcon=new TextureRect {CustomMinimumSize=new Vector2(24,24),
            ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,MouseFilter=MouseFilterEnum.Ignore};
        var resource = new Label {SizeFlagsHorizontal=SizeFlags.ExpandFill,
            AutowrapMode=TextServer.AutowrapMode.WordSmart};
        var resourceDetail=new Label {Visible=false,AutowrapMode=TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize=new Vector2(290,0)};
        resourceRow.AddChild(resourceIcon);resourceRow.AddChild(resource);
        resourceGroup.AddChild(resourceRow);resourceGroup.AddChild(resourceDetail);
        column.AddChild(resourceGroup);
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
        var pinRows = new System.Collections.Generic.Dictionary<string, HBoxContainer>();
        var pinControls = new System.Collections.Generic.Dictionary<string,CheckButton>();
        var pinNames = new System.Collections.Generic.Dictionary<string, string>();
        // The growing resource catalog must remain accessible on small screens.
        var stockScroll=new ScrollContainer { HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,
            FollowFocus=true, SizeFlagsVertical=SizeFlags.ExpandFill };
        stockPanel.AddChild(stockScroll);
        var stockRows = new VBoxContainer { SizeFlagsHorizontal=SizeFlags.ExpandFill };
        stockRows.AddThemeConstantOverride("separation", 8);
        stockScroll.AddChild(stockRows);
        stockRows.AddChild(new Label { Text = Tr("settlement.inventory_title") });
        var sourceEntry=new Button {Name="MaterialSourcesButton",Text=Tr("settlement.material_sources")};
        stockRows.AddChild(sourceEntry);
        var gridStatus=new Label { Visible=false, AutowrapMode=TextServer.AutowrapMode.WordSmart };
        stockRows.AddChild(gridStatus);
        var gridActual=new Label { Visible=false, AutowrapMode=TextServer.AutowrapMode.WordSmart };
        stockRows.AddChild(gridActual);
        stockRows.AddChild(new Label { Text = Tr("settlement.raw_materials") });
        var stockLabels = new System.Collections.Generic.Dictionary<string, Label>();
        var resourceArt=new ResourceIconQa();
        var resourceArtSlots=new System.Collections.Generic.Dictionary<string,TextureRect>();
        var resourceArtRows=new System.Collections.Generic.Dictionary<string,HBoxContainer>();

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
            if(resourceArt.Enabled)
            {
                var slot=resourceArt.AddSlot(row,id);
                resourceArtRows.Add(id,row);
                resourceArtSlots.Add(id,slot);
            }
            row.AddChild(new Label { Text = name, CustomMinimumSize = new Vector2(104, 0) });
            var amount = new Label { Text = stock.Capacity==null?stock.Quantity.ToString("N0"):string.Format(System.Globalization.CultureInfo.CurrentCulture, "{0:N0} / {1:N0}", stock.Quantity, stock.Capacity) };
            row.AddChild(amount);
            stockLabels.Add(id, amount);
            pinNames.Add(id, name);
            var pin = new CheckButton { Text = Tr("settlement.pin"), ButtonPressed = id is "wood" or "stone" };
            row.AddChild(pin);
            var pinRow = new HBoxContainer { Visible=pin.ButtonPressed, MouseFilter=MouseFilterEnum.Ignore };
            if(resourceArt.Find(id)!=null)resourceArt.AddSlot(pinRow,id,16);
            var pinLabel = new Label();
            pinRow.AddChild(pinLabel);
            pinRows.Add(id,pinRow);
            pinControls.Add(id,pin);
            pinLabels.Add(id,pinLabel);
            pin.Toggled += enabled => pinRow.Visible = enabled;
            stockRows.AddChild(row);
        }

        var buildPanel = Corner(LayoutPreset.BottomLeft, 16, -410, 436, -76);
        buildPanel.Visible = false;
        var buildLayout = new VBoxContainer();
        buildPanel.AddChild(buildLayout);
        var categoryChoice = new OptionButton();
        categoryChoice.AddItem(Tr("settlement.category_extraction"));
        categoryChoice.AddItem(Tr("settlement.category_storage"));
        categoryChoice.AddItem(Tr("settlement.category_manufacturing"));
        categoryChoice.AddItem(Tr("settlement.category_power"));
        categoryChoice.AddItem(Tr("settlement.category_transport"));
        categoryChoice.AddItem(Tr("settlement.category_regional"));
        buildLayout.AddChild(categoryChoice);
        var starterBuildTip=new Label { Name="StarterBuildTip",AutowrapMode=TextServer.AutowrapMode.WordSmart,Visible=false };
        starterBuildTip.AddThemeColorOverride("font_color",new Color("#c3d9cd"));
        buildLayout.AddChild(starterBuildTip);
        // Category and purchase stay visible while the catalog scrolls.
        var buildScroll=new ScrollContainer { HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode=ScrollContainer.ScrollMode.Auto, FollowFocus=true,
            SizeFlagsVertical=SizeFlags.ExpandFill };
        buildLayout.AddChild(buildScroll);
        var buildColumn = new VBoxContainer { SizeFlagsHorizontal=SizeFlags.ExpandFill };
        buildScroll.AddChild(buildColumn);
        var cards = new GridContainer { Columns = 2 };
        buildColumn.AddChild(cards);
        var catalogButtons = new System.Collections.Generic.Dictionary<string, Button>();
        var inspectMode = new Button { Text = Tr("settlement.inspect_mode") };
        buildColumn.AddChild(inspectMode);
        var cost = CostReadout("BuildMaterialCost");
        buildColumn.AddChild(cost);
        var buildStatus = new Label { Text = Tr("settlement.build_hint"), AutowrapMode=TextServer.AutowrapMode.WordSmart };
        buildColumn.AddChild(buildStatus);
        var findExtractionSite=new Button { Name="FindExtractionSite",Text=Tr("settlement.find_extraction_site"),Visible=false };
        buildColumn.AddChild(findExtractionSite);
        var roadRunToggle=new Button {Text=Tr("settlement.road_run_start"),Visible=false};
        buildColumn.AddChild(roadRunToggle);
        roadRunToggle.Pressed+=()=>{if(roadRunToggle.IsVisibleInTree() && !roadRunToggle.Disabled)world.ToggleRoadRun();};
        var roadRunTurn=new Button {Text=Tr("settlement.road_run_turn"),Visible=false};
        buildColumn.AddChild(roadRunTurn);
        roadRunTurn.Pressed+=()=>{if(roadRunTurn.IsVisibleInTree())world.TurnRoadRun();};
        var build = new Button { Text = Tr("settlement.build"), Disabled = true };
        buildLayout.AddChild(build);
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
        var activeRecipeReadout=RecipeReadout("ActiveRecipeReadout");
        column.AddChild(activeRecipeReadout);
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
        var recipePreview=RecipeReadout("DraftRecipeReadout");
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
        var hqMiningCost=CostReadout("MiningMaterialCost");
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
        RichTextLabel CostReadout(string name)=>new()
        {
            Name=name,Visible=false,FitContent=true,ScrollActive=false,
            AutowrapMode=TextServer.AutowrapMode.WordSmart,
            FocusMode=FocusModeEnum.None,MouseFilter=MouseFilterEnum.Ignore
        };
        RichTextLabel RecipeReadout(string name)
        {
            var label=CostReadout(name);
            label.CustomMaximumSize=new Vector2(350,-1);
            return label;
        }
        void SetCost(RichTextLabel label,System.Collections.Generic.IReadOnlyList<MaterialAmount> amounts,
            bool compareOwned=false)
        {
            string plain=amounts.Count==0?"":compareOwned
                ?string.Format(Tr("settlement.owned_cost"),OwnedMaterialCost(amounts)):MaterialCost(amounts);
            if(label.AccessibilityName==plain)return;
            label.AccessibilityName=plain;
            label.Visible=plain.Length>0;
            label.Clear();
            if(!label.Visible)return;
            const string marker="\u001f";
            string format=compareOwned?string.Format(Tr("settlement.owned_cost"),marker):marker;
            int split=format.IndexOf(marker,System.StringComparison.Ordinal);
            if(split<0 || format.LastIndexOf(marker,System.StringComparison.Ordinal)!=split)
            {
                label.AddText(plain);
                return;
            }
            label.AddText(format[..split]);
            AppendMaterials(label,amounts,compareOwned);
            label.AddText(format[(split+marker.Length)..]);
        }
        void AppendMaterials(RichTextLabel label,IReadOnlyList<MaterialAmount> amounts,bool compareOwned=false)
        {
            for(int i=0;i<amounts.Count;i++)
            {
                var amount=amounts[i];
                if(i>0)label.AddText(" · ");
                if(resourceArt.Find(amount.ResourceId) is Texture2D image)
                {
                    label.AddImage(image,width:16f,height:16f,inlineAlign:InlineAlignment.Center);
                    label.AddText("\u00a0");
                }
                string quantity=compareOwned?$"{session.Inventory.Get(amount.ResourceId).Quantity}/{amount.Quantity}":$"{amount.Quantity}";
                label.AddText($"{pinNames[amount.ResourceId]} {quantity}");
            }
        }
        void SetRecipeReadout(RichTextLabel label,string format,ExtractionBuilding facility,
            IReadOnlyList<MaterialAmount> outputs,string suffix="")
        {
            var inputs=IndustrialResearch.NextMaterialCosts(facility);
            string inputText=inputs.Count==0?Tr("settlement.material_prepaid").ToString():MaterialCost(inputs);
            string plain=string.Format(format,inputText,MaterialCost(outputs))+suffix;
            label.Visible=true;
            if(label.AccessibilityName==plain)return;
            label.AccessibilityName=plain;
            label.Clear();
            // Put markers into the translated placeholders. Either segment can
            // move with the locale while preserving its material names and art.
            const char input='\uE000',output='\uE001';
            string tagged=string.Format(format,input,output);
            int next=0;
            for(int i=0;i<tagged.Length;i++)
            {
                if(tagged[i]!=input && tagged[i]!=output)continue;
                label.AddText(tagged[next..i]);
                if(tagged[i]==input && inputs.Count==0)label.AddText(inputText);
                else AppendMaterials(label,tagged[i]==input?inputs:outputs);
                next=i+1;
            }
            label.AddText(tagged[next..]+suffix);
        }
        string RefundText(System.Collections.Generic.IReadOnlyList<MaterialAmount> amounts)=>
            amounts.Count==0?Tr("settlement.no_refund").ToString():MaterialCost(amounts);
        void RefreshHeadquarters()
        {
            SetCost(hqMiningCost,SettlementProgression.HeadquartersCost(session.HeadquartersLevel));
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
        var researchSummary=new Label {Name="ResearchSummary",Visible=false,
            AutowrapMode=TextServer.AutowrapMode.WordSmart};
        column.AddChild(researchSummary);
        var researchBranch=new OptionButton { Visible=false, FitToLongestItem=false };
        string[] researchNames=[
            Tr("expedition.branch_a"),Tr("expedition.branch_b"),Tr("expedition.branch_c"),
            Tr("settlement.research_ballista"),Tr("settlement.research_slowing"),Tr("settlement.research_anti_air")
        ];
        foreach(string name in researchNames)researchBranch.AddItem(name);
        researchBranch.Select(0);
        column.AddChild(researchBranch);
        var researchRecipe=new Label { Name="ResearchDetails", Visible=false,
            AutowrapMode=TextServer.AutowrapMode.WordSmart };
        column.AddChild(researchRecipe);
        var researchCost=CostReadout("ResearchCost");
        column.AddChild(researchCost);
        var researchBuy=new Button { Name="ResearchBuy",Text=Tr("settlement.research_buy"),Visible=false };
        column.AddChild(researchBuy);
        UpgradeResult ResearchGate(int branch)=>branch switch
        {
            5=>session.CheckAntiAirResearch(),
            4=>session.CheckSlowingResearch(),
            3=>session.CheckBallistaResearch(),
            _=>session.CheckStarterResearch(branch)
        };
        IReadOnlyList<MaterialAmount> ResearchCosts(int branch)=>branch switch
        {
            5=>SettlementSession.AntiAirResearchCost,
            4=>SettlementSession.SlowingResearchCost,
            3=>SettlementSession.BallistaResearchCost,
            _=>SettlementSession.StarterResearchRecipe(branch)
        };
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
        string PlacementHint(SettlementTile tile,PlacementResult result,bool building)
            => result switch
            {
                PlacementResult.Allowed=>Tr("settlement.allowed"),
                PlacementResult.Unowned=>Tr("settlement.unowned"),
                PlacementResult.Occupied=>Tr("settlement.occupied"),
                PlacementResult.ProtectedDeposit=>Tr("settlement.deposit"),
                PlacementResult.Unsuitable when session.Region.ContainsTile(tile) &&
                    session.Region.TerrainAt(tile)==SettlementTerrain.Rock=>Tr("settlement.site_rock"),
                PlacementResult.Unsuitable when session.Region.ContainsTile(tile) &&
                    session.Region.TerrainAt(tile)==SettlementTerrain.Water=>Tr("settlement.site_water"),
                PlacementResult.Unsuitable=>Tr("settlement.rock"),
                PlacementResult.NeedsClearing=>Tr("settlement.vegetation"),
                PlacementResult.OutsidePreview=>Tr("settlement.outside"),
                _=>building?Tr("settlement.build_invalid"):Tr("settlement.outside")
            };
        SettlementTile? FindEarlyExtractionTile(string type)
        {
            string resource=SettlementSession.Definition(type).ResourceId;
            var neighbors=new[]{new SettlementTile(-1,0),new SettlementTile(1,0),
                new SettlementTile(0,-1),new SettlementTile(0,1)};
            foreach(var deposit in session.Region.OwnedDeposits.Where(d=>d.ResourceId==resource))
                foreach(var offset in neighbors)
                {
                    var tile=new SettlementTile(deposit.Tile.X+offset.X,deposit.Tile.Z+offset.Z);
                    if(session.CheckBuild(type,tile) is BuildResult.Allowed or BuildResult.InsufficientMaterials
                        or BuildResult.StartingAccess)return tile;
                }
            return null;
        }
        findExtractionSite.Pressed+=()=>
        {
            if(!findExtractionSite.IsVisibleInTree() || world.SelectedBuildType is not string type)return;
            if(FindEarlyExtractionTile(type) is not SettlementTile target)
            {
                buildStatus.Text=Tr("settlement.no_extraction_site");
                return;
            }
            world.PanCameraTo(new Vector3(target.X+.5f,0,target.Z+.5f));
            world.InspectTile(target);
        };
        void RefreshBuild()
        {
            bool earlyChoice=world.SelectedBuildType is "lumber" or "quarry" or "copper-mine";
            starterBuildTip.Visible=categoryChoice.Selected==0 && world.SelectedBuildType==null &&
                session.HeadquartersLevel==1 && (!session.Buildings.Any(b=>b.TypeId=="lumber") ||
                !session.Buildings.Any(b=>b.TypeId=="quarry"));
            if(starterBuildTip.Visible)
                starterBuildTip.Text=!session.Buildings.Any(b=>b.TypeId=="lumber")
                    ?string.Format(Tr("settlement.first_wood"),BuildingName("lumber"))
                    :string.Format(Tr("settlement.first_stone"),BuildingName("quarry"));

            // Resolve the site only on request so refreshing stock does not scan the map.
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
            var roadRun=world.SelectedRoadRun;
            roadRunTurn.Visible=world.CanTurnRoadRun;
            roadRunTurn.Text=world.RoadRunCorner switch {
                SettlementSession.RoadRunTurn.RowFirst=>Tr("settlement.road_run_row_first"),
                SettlementSession.RoadRunTurn.ColumnFirst=>Tr("settlement.road_run_column_first"),
                _=>Tr("settlement.road_run_turn")};
            roadRunToggle.Visible=world.SelectedBuildType==SettlementView.RoadBuildType;
            roadRunToggle.Disabled=world.RoadRunStart==null && !world.CanStartRoadRun;
            roadRunToggle.Text=roadRun==null?Tr("settlement.road_run_start"):Tr("settlement.road_run_cancel");
            build.Text=roadRun==null?Tr("settlement.build"):Tr("settlement.road_run_build");
            SetCost(cost,roadRun?.Cost??(world.SelectedBuildType is string type?BuildCosts(type):[]),compareOwned:true);
            bool selectedLocked=world.SelectedBuildType is string selectedType &&
                selectedType!=SettlementView.RoadBuildType &&
                session.HeadquartersLevel<BuildMinimum(selectedType);
            findExtractionSite.Visible=earlyChoice && !selectedLocked;
            var result = selectedLocked?BuildResult.HeadquartersUnlock:world.SelectedBuildResult;
            build.Disabled = result != BuildResult.Allowed;
            buildStatus.Text = result switch
            {
                BuildResult.Allowed when roadRun!=null && world.CanTurnRoadRun=>
                    string.Format(Tr("settlement.road_run_turn_ready"),roadRun.NewTiles.Count),
                BuildResult.Allowed when roadRun!=null=>string.Format(Tr("settlement.road_run_ready"),roadRun.NewTiles.Count),
                BuildResult.Allowed => Tr("settlement.build_ready"),
                BuildResult.InvalidTerrain when roadRun is {Cells.Count:0} && world.CanTurnRoadRun=>
                    Tr("settlement.road_run_turn_hint"),
                BuildResult.InvalidTerrain when roadRun is {Cells.Count:0}=>Tr("settlement.road_run_straight"),
                _ when roadRun?.BlockedTile is SettlementTile blocked && session.HasBridge(blocked)=>Tr("settlement.road_run_bridge"),
                _ when roadRun?.BlockedTile is SettlementTile blocked && roadRun.BlockedPlacement is PlacementResult reason=>
                    PlacementHint(blocked,reason,building:true),
                BuildResult.NoSelection when roadRun!=null=>Tr("settlement.road_run_already"),
                // Bridge checks the whole landing/span, not just the clicked tile.
                BuildResult.InvalidTerrain when world.SelectedBuildType==SettlementView.BridgeBuildType=>
                    Tr("settlement.bridge_invalid"),
                BuildResult.InvalidTerrain when world.SelectedTile is SettlementTile location=>
                    PlacementHint(location,session.Region.CheckPlacement(location,1,1),building:true),
                BuildResult.InvalidTerrain=>Tr("settlement.build_invalid"),
                BuildResult.ExpeditionInProgress=>Tr("settlement.upgrade_expedition_locked"),
                BuildResult.Occupied when world.SelectedBuildType==SettlementView.RoadBuildType &&
                    world.SelectedTile is SettlementTile existing && session.HasOrdinaryRoad(existing)=>
                    Tr("settlement.road_existing_tile"),
                BuildResult.Occupied => Tr("settlement.occupied"),
                BuildResult.NoEligibleDeposit when earlyChoice =>
                    string.Format(Tr("settlement.build_adjacent_named"),pinNames[SettlementSession.Definition(world.SelectedBuildType!).ResourceId]),
                BuildResult.NoEligibleDeposit => Tr("settlement.build_adjacent"),
                BuildResult.DepositLimit => Tr("settlement.build_deposit_limit"),
                BuildResult.PlayerLimit => Tr("settlement.build_player_limit"),
                BuildResult.HeadquartersLimit => Tr("settlement.build_hq_limit"),
                BuildResult.HeadquartersUnlock => string.Format(Tr("settlement.build_unlock"),
                    BuildMinimum(world.SelectedBuildType!)),
                BuildResult.StartingAccess => Tr("settlement.reserve_start"),
                BuildResult.InsufficientMaterials when earlyChoice => string.Format(Tr("settlement.build_shortfall"),
                    MaterialCost(BuildCosts(world.SelectedBuildType!).Select(item =>
                        new MaterialAmount(item.ResourceId,item.Quantity-session.Inventory.Get(item.ResourceId).Quantity))
                        .Where(item=>item.Quantity>0).ToArray())),
                BuildResult.InsufficientMaterials => Tr("settlement.build_unaffordable"),
                BuildResult.NoSelection when earlyChoice => string.Format(Tr("settlement.build_adjacent_named"),
                    pinNames[SettlementSession.Definition(world.SelectedBuildType!).ResourceId]),
                _ => Tr("settlement.build_hint")
            };
        }
        string TerritoryStatus(TerritoryPurchaseStatus status)=>status switch
        {
            TerritoryPurchaseStatus.Allowed=>Tr("settlement.territory_ready"),
            TerritoryPurchaseStatus.NotAdjacent=>Tr("settlement.territory_adjacent"),
            TerritoryPurchaseStatus.PlayerLevel=>Tr("settlement.player_level_locked"),
            TerritoryPurchaseStatus.ExpeditionVictory=>Tr("settlement.territory_victory_locked"),
            TerritoryPurchaseStatus.InsufficientGems=>Tr("settlement.territory_gems_locked"),
            TerritoryPurchaseStatus.ManagementLocked=>Tr("settlement.territory_locked"),
            _=>Tr("settlement.territory_unavailable")
        };
        bool TerritoryContext()=>world.SelectedTerritory is TerritoryPreview plot &&
            !world.IsMoving && world.SelectedBuilding==null && !world.SelectedRoad && world.SelectedRegionalCenter==null &&
            (!session.Territories.Owns(plot.Plot) || world.SelectedBuildType==null);
        void RefreshTerritory()
        {
            territoryInfo.Visible=TerritoryContext();
            territoryBuy.Visible=false;territoryBuy.Disabled=true;
            if(!territoryInfo.Visible || world.SelectedTerritory is not TerritoryPreview plot)return;
            string biome=plot.Biome switch
            {
                TerritoryBiome.Woodland=>Tr("settlement.biome_woodland"),
                TerritoryBiome.RockyUplands=>Tr("settlement.biome_rocky"),
                TerritoryBiome.Frozen=>Tr("settlement.biome_frozen"),
                TerritoryBiome.Arid=>Tr("settlement.biome_arid"),
                _=>Tr("settlement.biome_grassland")
            };
            string summary=string.Format(Tr("settlement.territory_summary"),plot.Plot.X,plot.Plot.Z,biome,pinNames[plot.Deposit.ResourceId]);
            if(session.Territories.Reveal(plot.Plot) is TerritoryReveal reveal)
                territoryInfo.Text=summary+"\n"+string.Format(Tr("settlement.territory_owned"),reveal.RichnessPercent);
            else
            {
                var gate=session.Territories.Check(plot.Plot,session.PlayerLevel,session.HighestStarterVictory,session.Gems,session.ManagementLocked);
                territoryInfo.Text=summary+"\n"+string.Format(Tr("settlement.territory_cost"),plot.GemCost,session.Gems,plot.RequiredLevel)
                    +(plot.RequiredVictory>0?"\n"+string.Format(Tr("settlement.territory_victory"),plot.RequiredVictory):"")+"\n"+TerritoryStatus(gate);
                territoryBuy.Visible=true;territoryBuy.Disabled=gate!=TerritoryPurchaseStatus.Allowed;
            }
        }
        // Quantity describes each immediate recipe batch, not the total
        // demand for a whole order. Installed facilities may be busy or blocked.
        string DependencyText(ManufacturingRecipe recipe)
        {
            var root=IndustrialDependencies.Inspect(recipe.Output.ResourceId,recipe.Output.Quantity);
            var lines=new System.Collections.Generic.List<string>{
                Tr("settlement.dependency_explanation")};
            void Append(IndustrialDependency node,int depth)
            {
                var stock=session.Inventory.Get(node.MaterialId);
                int installed=session.Buildings.Count(b=>b.TypeId==node.FacilityId);
                string indent=depth==0?"":new string('—',depth)+" ";
                lines.Add(indent+string.Format(Tr("settlement.dependency_material"),
                    pinNames[node.MaterialId],node.Quantity,stock.Quantity,stock.Capacity));
                int minimum=session.MinimumBuildingHeadquartersLevel(node.FacilityId);
                if(node.RecipeId is string recipeId)
                    minimum=System.Math.Max(minimum,session.MinimumRecipeHeadquartersLevel(
                        SettlementManufacturing.Recipes.Single(r=>r.Id==recipeId)));
                lines.Add(indent+string.Format(Tr("settlement.dependency_facility"),
                    BuildingName(node.FacilityId),installed,minimum,node.Work));
                if(node.RequiredPower>0)
                    lines.Add(indent+string.Format(Tr("settlement.dependency_power"),node.RequiredPower));
                foreach(var input in node.Inputs)Append(input,depth+1);
            }
            Append(root,0);
            return string.Join("\n",lines);
        }
        bool OpenDependencies()
        {
            if(!center.Visible || !dependencyButton.Visible || session.ManagementLocked ||
                world.IsMoving || world.SelectedBuilding is not ExtractionBuilding facility ||
                editingWorkshop!=facility.Id || recipeChoice.Selected<0 || recipeChoice.Selected>=recipeOptions.Count)
                return false;
            dependencyLabel.Text=DependencyText(recipeOptions[recipeChoice.Selected]);
            dependencyInstance=facility.Id;
            dependencyScroll.ScrollVertical=0;
            dependencyDialog.PopupCentered(new Vector2I(540,340));
            return true;
        }
        string NextIngredientText(ExtractionBuilding facility)
        {
            var costs=IndustrialResearch.NextMaterialCosts(facility);
            return costs.Count==0?Tr("settlement.material_prepaid").ToString():MaterialCost(costs);
        }
        string IndustrialEffectText(IndustrialUpgradeEffect effect)
        {
            string name=effect.Kind switch
            {
                IndustrialEffectKind.Manufacturing=>Tr("settlement.benefit_work"),
                IndustrialEffectKind.Generation=>Tr("settlement.benefit_generation"),
                IndustrialEffectKind.Storage=>Tr("settlement.benefit_capacity"),
                _=>Tr("settlement.benefit_output")
            };
            return effect.Next is long next
                ? string.Format(Tr("settlement.upgrade_effect_next"),name,effect.Current,next)
                : string.Format(Tr("settlement.upgrade_effect_current"),name,effect.Current);
        }
        string MoveDestinationHint(bool canConfirm)
        {
            if(session.ManagementLocked)return Tr("settlement.territory_locked");
            if(canConfirm)return Tr("settlement.move_ready");
            if(world.SelectedTile is not SettlementTile target)return Tr("settlement.move_hint");
            var placement=session.CheckPlacement(target,1,1,false);
            if(placement!=PlacementResult.Allowed)return PlacementHint(target,placement,building:false);
            if(world.MovingBuildingId is long id)
            {
                var deposit=session.InspectRelocationDeposit(id,target);
                if(deposit==BuildResult.NoEligibleDeposit)return Tr("settlement.build_adjacent");
                if(deposit==BuildResult.DepositLimit)return Tr("settlement.build_deposit_limit");
            }
            return Tr("settlement.move_invalid");
        }
        void RefreshManagement(PowerBalance? preview=null)
        {
            world.RefreshFacilityActivity();
            var facility = world.SelectedBuilding;
            bool moving = world.IsMoving;
            move.Text = moving ? Tr("settlement.confirm_move") : Tr("settlement.move");
            bool canConfirmMove=moving && world.CanConfirmMove;
            move.Disabled = session.ManagementLocked || (moving ? !canConfirmMove : facility == null && world.SelectedRegionalCenter==null);
            cancelMove.Visible = moving;
            demolish.Disabled = moving || facility == null;
            stats.Text = "";
            removeRoad.Text=world.SelectedBridge?Tr("settlement.bridge_remove"):Tr("settlement.road_remove");
            removeRoad.Visible=!moving && world.SelectedRoad && world.SelectedBuildType==null && !session.ManagementLocked;
            removeRegional.Visible=!moving && world.SelectedRegionalCenter!=null && world.SelectedBuildType==null && !session.ManagementLocked;
            upgradeDetails.Text = "";
            RefreshTerritory();
            refreshHydro();
            bool workshopSelected = !moving && facility != null && SettlementSession.Definition(facility.TypeId).IsManufacturing;
            productionControls.Visible = workshopSelected;
            activeRecipeReadout.Visible=workshopSelected;
            dependencyButton.Visible=workshopSelected;
            if(dependencyInstance!=null && (!workshopSelected || dependencyInstance!=facility?.Id || !center.Visible))
            {
                dependencyDialog.Hide();
                dependencyInstance=null;
            }
            // Do not overwrite the player's draft every time the live inventory refreshes.
            if (!workshopSelected)
            {
                editingWorkshop=null;recipeChoice.Visible=false;
                lockedRecipes.Visible=false;lockedRecipes.Text="";
                recipeOptions=System.Array.Empty<ManufacturingRecipe>();
            }
            else if (facility != null && (editingWorkshop != facility.Id || editingWorkshopHq!=session.HeadquartersLevel))
            {
                editingWorkshop = facility.Id;
                editingWorkshopHq=session.HeadquartersLevel;
                recipeOptions=session.EligibleManufacturingRecipes(facility.TypeId);
                var upcoming=SettlementManufacturing.Recipes.Where(r=>r.BuildingId==facility.TypeId &&
                    session.MinimumRecipeHeadquartersLevel(r)>session.HeadquartersLevel)
                    .Select(r=>string.Format(Tr("settlement.recipe_unlock_item"),
                        pinNames[r.Output.ResourceId],session.MinimumRecipeHeadquartersLevel(r))).ToArray();
                lockedRecipes.Visible=upcoming.Length>0;
                lockedRecipes.Text=upcoming.Length>0?Tr("settlement.recipe_unlock_header")+" "+string.Join(" · ",upcoming):"";
                recipeChoice.Clear();
                var activeRecipe=SettlementManufacturing.ActiveRecipe(facility);
                for(int index=0;index<recipeOptions.Count;index++)
                {
                    var option=recipeOptions[index];
                    recipeChoice.AddItem(pinNames[option.Output.ResourceId]+(option.RequiredPower>0?" · ⚡":""));
                    if(option.Id==activeRecipe.Id)recipeChoice.Select(index);
                }
                recipeChoice.Visible=recipeOptions.Count>1;
                productionChoice.Select((int)facility.Mode);
                productionUnits.Visible = facility.Mode is ProductionMode.Quantity or ProductionMode.TargetInventory;
                productionUnits.Value = System.Math.Max(1, facility.OrderUnits);
            }
            recipePreview.Visible=false;
            if(workshopSelected && facility!=null && recipeChoice.Selected>=0 &&
                recipeChoice.Selected<recipeOptions.Count)
            {
                var draft=recipeOptions[recipeChoice.Selected];
                if(draft.Id!=SettlementManufacturing.ActiveRecipe(facility).Id)
                {
                    // Changing recipes starts a fresh material epoch. Keep
                    // purchased research but never preview another recipe's credit.
                    var projected=facility with {RecipeId=draft.Id,MaterialEpochBatches=0};
                    var projectedRecipe=SettlementManufacturing.ActiveRecipe(projected);
                    string notes="";
                    if(projectedRecipe.RequiredPower>0 && facility.PowerEfficiencyNodes>0)
                        notes+="\n"+string.Format(Tr("settlement.recipe_draft_power"),projectedRecipe.RequiredPower);
                    if(facility.MaterialEfficiencyNodes>0)notes+="\n"+Tr("settlement.recipe_epoch_reset");
                    SetRecipeReadout(recipePreview,Tr("settlement.recipe_after_apply"),projected,projectedRecipe.Outputs,notes);
                }
            }
            bool selectedHq=!moving && world.SelectedManagement=="hq";
            if(selectedHq && !hqTabs.Visible) hqTabs.CurrentTab=0;
            hqTabs.Visible=selectedHq;
            if(selectedHq) RefreshHeadquarters();
            bool selectedCommander=!moving && world.SelectedManagement=="commanders";
            commanderInfo.Visible=commanderAssign.Visible=selectedCommander;
            if(selectedCommander)
            {
                bool mining=session.CommanderRole==StarterCommanderRole.Mining;
                commanderInfo.Text=Tr("settlement.starter_commander")+"\n"+(mining?Tr("settlement.commander_mining"):Tr("settlement.commander_available"))+"\n"+Tr("settlement.commander_fixed");
                commanderAssign.Text=mining?Tr("settlement.commander_release"):Tr("settlement.commander_assign");
                commanderAssign.Disabled=session.ManagementLocked;
            }
            bool selectedResearch=!moving && world.SelectedManagement=="tower-research";
            researchSummary.Visible=researchBranch.Visible=researchRecipe.Visible=researchBuy.Visible=selectedResearch;
            if(!selectedResearch) researchCost.Hide();
            else
            {
                int branch=researchBranch.Selected, ready=0, researched=0;
                var gate=UpgradeResult.RecipeUnavailable;
                for(int i=0;i<researchNames.Length;i++)
                {
                    var state=ResearchGate(i);
                    if(i==branch)gate=state;
                    if(state==UpgradeResult.Allowed)ready++;
                    if(state==UpgradeResult.Complete)researched++;
                    string status=state switch
                    {
                        UpgradeResult.Allowed=>Tr("settlement.research_ready"),
                        UpgradeResult.Complete=>Tr("settlement.research_done"),
                        UpgradeResult.InsufficientMaterials=>Tr("settlement.research_missing"),
                        _=>Tr("settlement.research_locked")
                    };
                    string option=string.Format(Tr("settlement.research_option_status"),researchNames[i],status);
                    if(researchBranch.GetItemText(i)!=option)researchBranch.SetItemText(i,option);
                }
                researchSummary.Text=string.Format(Tr("settlement.research_overview"),researched,researchNames.Length,ready);
                string name=researchNames[branch];
                string description=branch switch
                {
                    5=>Tr("settlement.anti_air_recipe"),
                    4=>Tr("settlement.slowing_recipe"),
                    3=>Tr("settlement.ballista_recipe"),
                    _=>string.Format(Tr("settlement.research_branch_t1"),name)
                };
                bool complete=gate==UpgradeResult.Complete;
                if(complete)
                {
                    string unlocked=branch<3?string.Format(Tr("settlement.research_branch_complete"),name):
                        string.Format(Tr("settlement.research_base_complete"),name,description);
                    researchRecipe.Text=unlocked+"\n"+(branch<3?Tr("settlement.research_upgrade_next"):Tr("settlement.research_base_next"));
                    SetCost(researchCost,[]);
                }
                else
                {
                    string status=gate switch
                    {
                        UpgradeResult.ExpeditionInProgress=>Tr("settlement.upgrade_expedition_locked"),
                        UpgradeResult.InsufficientMaterials when ResearchCosts(branch).Any(a=>
                            a.ResourceId=="gold" && session.Inventory.Get("gold").Quantity<a.Quantity)
                            =>Tr("settlement.research_earn_gold"),
                        UpgradeResult.InsufficientMaterials=>"",
                        _=>UpgradeStatus(gate)
                    };
                    researchRecipe.Text=description+"\n"+string.Format(Tr("settlement.research_xp"),SettlementSession.StarterResearchXp)
                        +(status.Length==0?"":"\n"+status);
                    SetCost(researchCost,ResearchCosts(branch),true);
                    // Hiding the inspector must not leave an unchanged-cost row hidden when reopened.
                    researchCost.Visible=true;
                }
                researchBuy.Text=complete?Tr("settlement.research_done"):Tr("settlement.research_buy");
                researchBuy.Disabled=gate!=UpgradeResult.Allowed;
            }
            long? selectedUpgradeId = moving ? null : facility?.Id;
            if (upgradeInstance != selectedUpgradeId)
            {
                upgradeInstance = selectedUpgradeId;
                showUpgradeDetails = false;
                upgradeBranch.Select(0);
            }
            upgradeOverview.Visible = selectedUpgradeId != null;
            upgradeOverview.Text = showUpgradeDetails ? Tr("settlement.hide_upgrades") : Tr("settlement.upgrades");
            upgradeDetails.Visible = selectedUpgradeId != null && showUpgradeDetails;
            upgrade.Visible = upgradeDetails.Visible;
            bool supportsPower=facility!=null && IndustrialResearch.SupportsPower(facility.TypeId);
            bool supportsFuel=facility!=null && SettlementSession.GeneratorFuel(facility.TypeId)!=null;
            upgradeBranch.Visible=upgradeDetails.Visible && (workshopSelected || supportsFuel);
            upgradeBranch.SetItemText(0,supportsFuel?Tr("settlement.upgrade_generation"):Tr("settlement.upgrade_speed"));
            upgradeBranch.SetItemDisabled(1,!supportsPower);
            upgradeBranch.SetItemDisabled(2,!workshopSelected);
            upgradeBranch.SetItemDisabled(3,!supportsFuel);
            if(upgradeBranch.Selected<0 || upgradeBranch.IsItemDisabled(upgradeBranch.Selected))upgradeBranch.Select(0);
            upgrade.Disabled = true;
            if (moving) stats.Text = MoveDestinationHint(canConfirmMove);
            else if(world.SelectedRoad && world.SelectedTile is SettlementTile roadTile)
                stats.Text=session.InspectTransport().HeadquartersConnectedRoads.Contains(roadTile)?Tr("settlement.road_connected"):Tr("settlement.road_disconnected");
            else if(world.SelectedRegionalCenter is RegionalCenterProposal regional)
            {
                int covered=session.Buildings.Count(b=>
                    RegionalCommandPreview.Covers(regional.Tile,b.Tile) &&
                    (regional.Specialization==RegionalSpecialization.Extraction?SettlementSession.Definition(b.TypeId).IsExtraction:
                        SettlementSession.Definition(b.TypeId).IsManufacturing));
                stats.Text=string.Format(Tr("settlement.regional_stats"),RegionalCommandPreview.Radius,RegionalCommandPreview.BonusPercent,covered);
            }
            else if (facility != null)
            {
                var def = SettlementSession.Definition(facility.TypeId);
                bool hasActivity=FacilityActivity.Applies(facility.TypeId);
                if (def.IsManufacturing)
                {
                    var status = session.CheckManufacturing(facility.Id);
                    string statusText = status switch
                    {
                        ManufacturingStatus.MissingInputs => Tr("settlement.manufacturing_inputs"),
                        ManufacturingStatus.OutputFull => Tr("settlement.manufacturing_full"),
                        ManufacturingStatus.StartingAccess => Tr("settlement.reserve_start"),
                        ManufacturingStatus.OrderComplete => Tr("settlement.order_complete"),
                        ManufacturingStatus.TargetReached => Tr("settlement.target_reached"),
                        ManufacturingStatus.Paused => Tr("settlement.mode_paused"),
                        _ => Tr("settlement.manufacturing_active")
                    };
                    string order = facility.Mode switch
                    {
                        ProductionMode.Quantity => string.Format(Tr("settlement.order_remaining"), facility.OrderUnits),
                        ProductionMode.TargetInventory => string.Format(Tr("settlement.order_target"), facility.OrderUnits),
                        ProductionMode.Paused => Tr("settlement.mode_paused"),
                        _ => Tr("settlement.mode_continuous")
                    };
                    var active=SettlementManufacturing.ActiveRecipe(facility);
                    if(workshopSelected)
                        SetRecipeReadout(activeRecipeReadout,Tr("settlement.generic_recipe"),facility,active.Outputs);
                    stats.Text = order + "\n" +
                        string.Format(Tr("settlement.manufacturing_stats"), facility.LifetimeOutput, facility.ElapsedSeconds, active.Work) +
                        (hasActivity?"":"\n"+statusText);
                    if(session.ManufacturingTransportBonus(facility)>0)
                        stats.Text+="\n"+string.Format(Tr("settlement.manufacturing_road_bonus"),session.ManufacturingTransportBonus(facility));
                    if(facility.MaterialEfficiencyNodes>0)
                        stats.Text+="\n"+string.Format(Tr("settlement.material_next_batch"),IndustrialResearch.MaterialSavings(facility.MaterialEfficiencyNodes)/100);
                    if(active.RequiredPower>0)
                    {
                        stats.Text+="\n"+RecipePowerText(active.RequiredPower,preview??session.PowerPreview());
                    }
                }
                else if(def.IsGenerator)
                {
                    string? fuel=SettlementSession.GeneratorFuel(facility.TypeId);
                    stats.Text=fuel==null?string.Format(Tr("settlement.renewable_stats"),SettlementSession.GeneratorCapacity(facility)):
                        string.Format(Tr("settlement.generator_stats"),SettlementSession.GeneratorCapacity(facility),pinNames[fuel],
                            SettlementSession.GeneratorFuelYield(facility),
                            session.PowerCarry.Fuel.FirstOrDefault(x=>x.FacilityId==facility.Id)?.Credit??0);
                    if(fuel!=null && session.LastPowerTick?.Generators.FirstOrDefault(x=>x.FacilityId==facility.Id) is FuelGeneratorDispatch sample)
                        stats.Text+="\n"+string.Format(Tr("settlement.generator_last"),sample.Generated,sample.FuelDebited);
                    else if(fuel==null)
                        stats.Text+="\n"+GridText(session,preview);
                }
                else stats.Text = def.WarehouseCategory != null
                    ? string.Format(Tr("settlement.warehouse_stats"), SettlementProgression.WarehouseBonus(def, facility.PurchasedNodes))
                    : string.Format(Tr("settlement.production_stats"), facility.LifetimeOutput, SettlementProgression.ExtractionOutput(facility.PurchasedNodes), def.IntervalSeconds);
                if(def.IsExtraction && session.ExtractionTransportBonus(facility)>0)
                    stats.Text+="\n"+string.Format(Tr("settlement.extraction_road_bonus"),session.ExtractionTransportBonus(facility));
                if(session.RegionalProductionBonus(facility)>0)
                    stats.Text+="\n"+string.Format(Tr("settlement.regional_bonus"),session.RegionalProductionBonus(facility));
                if(def.IsExtraction && session.DepositRichnessPercent(facility.DepositId)!=100)
                    stats.Text+="\n"+string.Format(Tr("settlement.extraction_richness"),session.DepositRichnessPercent(facility.DepositId));
                if(!hasActivity && def.IsExtraction && session.Inventory.Get(def.ResourceId) is MaterialStock extractionStock &&
                    extractionStock.Quantity>=extractionStock.Capacity!.Value)
                    stats.Text+="\n"+Tr("settlement.extraction_full");
                if(hasActivity)stats.Text=FacilityActivityText(FacilityActivity.Read(session,facility))+"\n"+stats.Text;
                upgrade.Text = Tr("settlement.upgrade");
                bool powerBranch=upgradeBranch.Visible && supportsPower && upgradeBranch.Selected==1;
                bool materialBranch=upgradeBranch.Visible && upgradeBranch.Selected==2;
                bool fuelBranch=upgradeBranch.Visible && supportsFuel && upgradeBranch.Selected==3;
                var result = fuelBranch?session.CheckFuelResearch(facility.Id):materialBranch?session.CheckMaterialResearch(facility.Id):
                    powerBranch?session.CheckPowerResearch(facility.Id):session.CheckUpgrade(facility.Id);
                upgrade.Disabled = result != UpgradeResult.Allowed;
                string level = string.Format(Tr("settlement.building_level"), IndustrialResearch.DisplayLevel(facility));
                if(showUpgradeDetails)
                {
                    if(fuelBranch)
                    {
                        int nodes=facility.FuelEfficiencyNodes;
                        long current=SettlementSession.GeneratorFuelYield(facility);
                        upgradeDetails.Text=level+"\n"+string.Format(Tr("settlement.fuel_research_current"),current);
                        if(nodes<2)
                        {
                            long next=IndustrialResearch.FuelYield(SettlementSession.GeneratorFuelYield(facility.TypeId),nodes+1);
                            var cost=IndustrialResearch.FuelNodeCost(nodes+1);
                            upgradeDetails.Text+="\n"+string.Format(Tr("settlement.fuel_research_next"),next)
                                +"\n"+string.Format(Tr("settlement.node_cost"),nodes+1,cost[0].Quantity,cost[1].Quantity)
                                +"\n"+string.Format(Tr("settlement.upgrade_owned"),OwnedMaterialCost(cost));
                        }
                        else upgradeDetails.Text+="\n"+Tr("settlement.upgrade_complete");
                        if(result==UpgradeResult.ExpeditionInProgress)
                            upgradeDetails.Text+="\n"+Tr("settlement.upgrade_expedition_locked");
                        else if(result!=UpgradeResult.Allowed && result!=UpgradeResult.Complete)
                            upgradeDetails.Text+="\n"+UpgradeStatus(result);
                        upgradeDetails.Text+="\n"+Tr("settlement.fuel_research_scope");
                    }
                    else if(powerBranch || materialBranch)
                    {
                        int nodes=materialBranch?facility.MaterialEfficiencyNodes:facility.PowerEfficiencyNodes;
                        int Savings(int n)=>materialBranch?IndustrialResearch.MaterialSavings(n):IndustrialResearch.PowerSavings(n);
                        int current=Savings(nodes)/100;
                        upgradeDetails.Text=level+"\n"+string.Format(materialBranch?Tr("settlement.material_research_current"):Tr("settlement.power_research_current"),current);
                        if(nodes<2)
                        {
                            var cost=materialBranch?IndustrialResearch.MaterialNodeCost(nodes+1):IndustrialResearch.PowerNodeCost(nodes+1);
                            upgradeDetails.Text+="\n"+string.Format(Tr("settlement.power_research_next"),Savings(nodes+1)/100)
                                +"\n"+string.Format(Tr("settlement.node_cost"),nodes+1,cost[0].Quantity,cost[1].Quantity)
                                +"\n"+string.Format(Tr("settlement.upgrade_owned"),OwnedMaterialCost(cost));
                        }
                        else upgradeDetails.Text+="\n"+Tr("settlement.upgrade_complete");
                        if(result==UpgradeResult.ExpeditionInProgress)
                            upgradeDetails.Text+="\n"+Tr("settlement.upgrade_expedition_locked");
                        else if(result!=UpgradeResult.Allowed && result!=UpgradeResult.Complete)
                            upgradeDetails.Text+="\n"+UpgradeStatus(result);
                        upgradeDetails.Text+="\n"+(materialBranch?Tr("settlement.material_research_scope"):Tr("settlement.power_research_scope"));
                    }
                    else
                    {
                    var effect=SettlementProgression.InspectEffect(facility);
                    upgradeDetails.Text=level+"\n"+IndustrialEffectText(effect);
                    if(effect.Next==null)
                        upgradeDetails.Text+="\n"+Tr("settlement.upgrade_complete");
                    else
                    {
                        var node=SettlementProgression.NodeCost(facility.PurchasedNodes+1);
                        upgradeDetails.Text+="\n"+string.Format(Tr("settlement.node_cost"),facility.PurchasedNodes+1,node[0].Quantity,node[1].Quantity)
                            +"\n"+string.Format(Tr("settlement.upgrade_owned"),OwnedMaterialCost(node));
                    }
                    if(result==UpgradeResult.ExpeditionInProgress)
                        upgradeDetails.Text+="\n"+Tr("settlement.upgrade_expedition_locked");
                    else if(result!=UpgradeResult.Allowed && result!=UpgradeResult.Complete)
                        upgradeDetails.Text+="\n"+UpgradeStatus(result);
                    upgradeDetails.Text+="\n"+Tr("settlement.upgrade_nominal");
                    }
                }
            }

        }
        bool ApplyProduction()
        {
            var facility = world.SelectedBuilding;
            if (!center.Visible || !productionControls.Visible || session.ManagementLocked ||
                world.IsMoving || facility == null || facility.Id != editingWorkshop) return false;
            var mode = (ProductionMode)productionChoice.Selected;
            long units = mode is ProductionMode.Quantity or ProductionMode.TargetInventory ? (long)productionUnits.Value : 0;
            int selectedRecipe=recipeChoice.Selected;
            if(selectedRecipe<0 || selectedRecipe>=recipeOptions.Count)return false;
            bool applied = session.TrySetManufacturingOrder(facility.Id,recipeOptions[selectedRecipe].Id,mode,units);
            if (applied) RefreshManagement();
            return applied;
        }
        dependencyButton.Pressed+=()=>OpenDependencies();
        recipeChoice.ItemSelected += _=>RefreshManagement();
        applyProduction.Pressed += () => ApplyProduction();
        upgradeOverview.Pressed += () =>
        {
            showUpgradeDetails = !showUpgradeDetails;
            RefreshManagement();
        };
        upgradeBranch.ItemSelected+=_=>RefreshManagement();
        upgrade.Pressed += () =>
        {
            if(!center.Visible || !upgrade.Visible || upgrade.Disabled || !showUpgradeDetails ||
                session.ManagementLocked || world.IsMoving ||
                world.SelectedBuilding is not ExtractionBuilding selected || selected.Id!=upgradeInstance)return;
            if(upgradeBranch.Visible && upgradeBranch.Selected==3)world.ResearchFuelSelected();
            else if(upgradeBranch.Visible && upgradeBranch.Selected==2)world.ResearchMaterialSelected();
            else if(upgradeBranch.Visible && upgradeBranch.Selected==1)world.ResearchPowerSelected();
            else world.UpgradeSelected();
            RefreshStock();
        };
        move.Pressed += () =>
        {
            if(!center.Visible || !manageRow.Visible || move.Disabled || session.ManagementLocked)return;
            if (world.IsMoving)
            {
                if (!world.ConfirmMove()) stats.Text = Tr("settlement.move_invalid");
            }
            else if (world.BeginMove())
            {
                SetCost(cost,[]);
                RefreshManagement();
            }
        };
        // Resolve the current view when pressed, not the original view
        // that may have been detached during settlement replacement.
        cancelMove.Pressed += () => world.CancelMove();
        demolish.Pressed += () =>
        {
            if(!center.Visible || !manageRow.Visible || demolish.Disabled || world.IsMoving || session.ManagementLocked ||
                world.SelectedBuilding is not ExtractionBuilding facility) return;
            pendingDemolition = facility.Id;
            var refund = session.DemolitionRefund(facility.Id);
            dialog.DialogText = string.Format(Tr("settlement.demolish_confirm"), RefundText(refund));
            dialog.PopupCentered();
        };
        dialog.Confirmed += () =>
        {
            if (pendingDemolition is long id && !world.DemolishSelected(id)) stats.Text = Tr("settlement.reserve_start");
            pendingDemolition = null;
        };
        territoryBuy.Pressed+=()=>
        {
            if(!center.Visible || !territoryBuy.Visible || territoryBuy.Disabled || !world.WorldInteractionEnabled ||
                !TerritoryContext() || world.SelectedTerritory is not TerritoryPreview plot ||
                session.Territories.Check(plot.Plot,session.PlayerLevel,session.HighestStarterVictory,session.Gems,session.ManagementLocked)!=TerritoryPurchaseStatus.Allowed)return;
            pendingTerritory=plot.Plot;
            territoryDialog.DialogText=string.Format(Tr("settlement.territory_confirm"),plot.GemCost);
            territoryDialog.PopupCentered(new Vector2I(460,200));
        };
        territoryDialog.Canceled+=()=>pendingTerritory=null;
        territoryDialog.Confirmed+=()=>
        {
            var expected=pendingTerritory;pendingTerritory=null;
            if(expected is not SettlementTile plot || !center.Visible || !TerritoryContext())return;
            var result=world.PurchaseSelectedTerritory(plot,true);
            if(result==TerritoryPurchaseStatus.Allowed)Persist();
            else RefreshTerritory();
        };
        string RecipePowerText(long required,PowerBalance grid) => grid.Demand==0
            ? string.Format(Tr("settlement.power_status_idle"),required)
            : string.Format(Tr("settlement.power_status"),required,grid.Served,grid.Demand,grid.Efficiency/10000);
        string GridText(SettlementSession source,PowerBalance? preview=null)
        {
            var grid=preview??source.PowerPreview();
            if(grid.Demand==0)return string.Format(Tr("settlement.grid_idle"),source.InstalledPowerCapacity);
            return string.Format(Tr("settlement.grid_summary"),source.InstalledPowerCapacity,
                grid.Served,grid.Demand,grid.Efficiency/10000);
        }
        string GridActualText(SettlementSession source)
        {
            var tick=source.LastPowerTick;
            if(tick==null)return Tr("settlement.grid_no_sample");
            string fuel=tick.FuelDebits.Count==0?Tr("settlement.grid_no_fuel").ToString():MaterialCost(tick.FuelDebits);
            return string.Format(Tr("settlement.grid_actual"),tick.Delivery.RenewableUsed,
                tick.Delivery.FuelRequested,fuel);
        }
        void RefreshStock()
        {
            // One immutable projection for this refresh, shared by inventory and inspection.
            var preview=session.PowerPreview();
            gridStatus.Visible=gridActual.Visible=session.InstalledPowerCapacity>0 || preview.Demand>0;
            if(gridStatus.Visible)
            {
                gridStatus.Text=GridText(session,preview);
                gridActual.Text=GridActualText(session);
                gridStatus.Modulate=preview.Shortage?new Color("#ffca82"):Colors.White;
            }
            foreach (var pair in stockLabels)
            {
                var stock = session.Inventory.Get(pair.Key);
                pair.Value.Text = stock.Capacity==null?stock.Quantity.ToString("N0"):string.Format(System.Globalization.CultureInfo.CurrentCulture, "{0:N0} / {1:N0}", stock.Quantity, stock.Capacity);
                pinLabels[pair.Key].Text = pinNames[pair.Key] + "  " + pair.Value.Text;
            }
            RefreshBuild();
            RefreshManagement(preview);
        }
        // Register HQ purchase callbacks only after every control captured by
        // RefreshStock/RefreshManagement is definitely assigned.
        bool CanManageHq(int tab)=>world.SelectedManagement=="hq" &&
            !world.IsMoving && hqTabs.IsVisibleInTree() && hqTabs.CurrentTab==tab;
        foreach(var pair in hqRows)
        {
            var captured=pair.Key;
            pair.Value.Buy.Pressed+=()=>
            {
                if(!CanManageHq(1)) return;
                session.TryUpgradeCombat(captured);
                RefreshStock();
            };
        }
        hqMiningBuy.Pressed+=()=>
        {
            if(!CanManageHq(0)) return;
            if(session.TryUpgradeHeadquarters()==UpgradeResult.Allowed)world.RefreshHeadquartersArt();
            RefreshStock();
        };
        researchBuy.Pressed+=()=>
        {
            if(world.SelectedManagement!="tower-research" || !researchBuy.IsVisibleInTree() || researchBuy.Disabled) return;
            if(researchBranch.Selected==5) session.TryResearchAntiAir();
            else if(researchBranch.Selected==4) session.TryResearchSlowing();
            else if(researchBranch.Selected==3) session.TryResearchBallista();
            else session.TryResearchStarter(researchBranch.Selected);
            RefreshStock();
        };
        researchBranch.ItemSelected+=_=>RefreshManagement();
        bool HasFocusIn(Control panel)=>GetViewport().GuiGetFocusOwner() is Control focused &&
            (focused==panel || panel.IsAncestorOf(focused));
        void PopulateCategory(int category)
        {
            int priorCard=GetViewport().GuiGetFocusOwner() is Control focused && focused.GetParent()==cards
                ?focused.GetIndex():-1;
            foreach (Node child in cards.GetChildren())
            {
                cards.RemoveChild(child);
                child.QueueFree();
            }
            catalogButtons.Clear();
            if(category==4)
            {
                var roadCard=new Button {Text=Tr("settlement.road"),ToggleMode=true,
                    CustomMinimumSize=new Vector2(160,48),SizeFlagsHorizontal=SizeFlags.ExpandFill,
                    TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis,Alignment=HorizontalAlignment.Left,
                    TooltipText=Tr("settlement.road")+"\n"+string.Format(Tr("settlement.build_cost"),MaterialCost(SettlementSession.RoadCost))};
                roadCard.Pressed+=()=>{world.SelectBuildType(SettlementView.RoadBuildType);RefreshBuild();};
                cards.AddChild(roadCard);
                catalogButtons.Add(SettlementView.RoadBuildType,roadCard);
                if(session.Region.HasRiverFrontier)
                {
                    var bridgeCard=new Button{Text=Tr("settlement.bridge"),ToggleMode=true,
                        CustomMinimumSize=new Vector2(160,48),SizeFlagsHorizontal=SizeFlags.ExpandFill,
                        TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis,Alignment=HorizontalAlignment.Left};
                    bridgeCard.Pressed+=()=>{world.SelectBuildType(SettlementView.BridgeBuildType);RefreshBuild();};
                    cards.AddChild(bridgeCard);catalogButtons.Add(SettlementView.BridgeBuildType,bridgeCard);
                }
            }
            if(category==5)
                foreach(string type in new[]{SettlementView.RegionalExtractionType,SettlementView.RegionalManufacturingType})
                {
                    var card=new Button {Text=BuildingName(type),ToggleMode=true,
                        CustomMinimumSize=new Vector2(160,48),SizeFlagsHorizontal=SizeFlags.ExpandFill,
                        TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis,Alignment=HorizontalAlignment.Left};
                    card.Pressed+=()=>{world.SelectBuildType(type);RefreshBuild();};
                    cards.AddChild(card);catalogButtons.Add(type,card);
                }
            foreach (var def in SettlementSession.Definitions)
            {
                int group = def.IsGenerator ? 3 : def.IsExtraction ? 0 : def.IsManufacturing ? 2 : 1;
                if (group != category) continue;
                var card = new Button
                {
                    Text = BuildingName(def.Id),
                    TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis,
                    Alignment=HorizontalAlignment.Left,
                    ToggleMode = true,
                    CustomMinimumSize = new Vector2(160, 48),
                    SizeFlagsHorizontal = SizeFlags.ExpandFill,
                    TooltipText = BuildingName(def.Id)+"\n"+string.Format(Tr("settlement.build_cost"), MaterialCost(def.Costs))
                };
                card.AddThemeColorOverride("font_color", def.IsExtraction ? new Color("#dbccac") :
                    def.IsManufacturing ? new Color("#e3bc86") : new Color("#b1d2da"));
                string typeId = def.Id;
                var cardIcon=def.IsGenerator || typeId is "stone-processing-plant" or "coal-mine" or "oil-pump" or "liquid-storage-tank" or "smelter" or "oil-refinery" or "manufacturing-plant"
                    ?ExpansionArt.Icon("settlement",typeId):P0Art.Icon("settlement",typeId);
                if(cardIcon!=null) P0Art.SetFixedBuildIcon(card,cardIcon);
                card.Pressed += () => { world.SelectBuildType(typeId); RefreshBuild(); };
                cards.AddChild(card);
                catalogButtons.Add(typeId, card);
            }
            world.SelectBuildType(null);
            RefreshBuild();
            if(priorCard>=0 && buildPanel.IsVisibleInTree())
            {
                Control next=cards.GetChildCount()==0?categoryChoice:
                    cards.GetChild<Control>(System.Math.Min(priorCard,cards.GetChildCount()-1));
                next.GrabFocus();
            }
        }
        categoryChoice.ItemSelected += index => PopulateCategory((int)index);
        inspectMode.Pressed += () => { world.SelectBuildType(null); RefreshBuild(); };
        PopulateCategory(0);
        world.InventoryChanged += RefreshStock;
        build.Pressed += () => { world.BuildSelected(); RefreshStock(); };
        void OnTileSelected(SettlementTile tile,PlacementResult result)
        {
            center.Visible = world.IsHydroContext() || world.SelectedBuilding != null || world.SelectedManagement != null ||
                world.SelectedResource != null || world.CanClearSelected || world.IsMoving || world.SelectedRoad || world.SelectedRegionalCenter!=null || TerritoryContext();
            clear.Disabled = !world.CanClearSelected;
            clear.Visible = world.CanClearSelected;
            manageRow.Visible = world.SelectedBuilding != null || world.SelectedRegionalCenter!=null || world.IsMoving;
            var selectedDeposit=world.SelectedDeposit;
            resourceGroup.Visible=selectedDeposit.HasValue;
            resourceIcon.Texture=selectedDeposit is SettlementDeposit source?resourceArt.Find(source.ResourceId):null;
            resourceIcon.Visible=resourceIcon.Texture!=null;
            resourceDetail.Visible=false;resourceDetail.Text="";
            if(selectedDeposit is SettlementDeposit deposit && session.Region.OwnsTile(tile))
            {
                var extractor=SettlementSession.Definitions.FirstOrDefault(d=>d.IsExtraction && d.ResourceId==deposit.ResourceId);
                resourceDetail.Text=string.Format(Tr("settlement.extraction_richness"),session.DepositRichnessPercent(deposit.Id));
                if(extractor!=null)resourceDetail.Text+="\n"+string.Format(Tr("settlement.deposit_extractor"),BuildingName(extractor.Id));
                resourceDetail.Visible=true;
            }
            RefreshBuild();
            RefreshManagement();
            string? movingName=world.MovingFacility is ExtractionBuilding pickedUp?BuildingName(pickedUp.TypeId):
                world.MovingRegionalOrigin is SettlementTile origin && session.RegionalCenterAt(origin) is RegionalCenterProposal pickedUpCenter?
                    RegionalName(pickedUpCenter.Specialization):null;
            management.Text = movingName!=null ? string.Format(Tr("settlement.move_title"),movingName):world.SelectedManagement switch
            {
                "hq" => string.Format(Tr("settlement.hq_info"), session.HeadquartersLevel),
                "tower-research" => Tr("settlement.research_info"),
                "commanders" => Tr("settlement.commanders_info"),
                _ => world.SelectedBuilding is ExtractionBuilding facility ? BuildingName(facility.TypeId) : world.SelectedRoad?(world.SelectedBridge?Tr("settlement.bridge"):Tr("settlement.road")):world.SelectedRegionalCenter is RegionalCenterProposal regional?RegionalName(regional.Specialization):TerritoryContext()?Tr("settlement.territory_title"):Tr("settlement.management_hint")
            };
            resource.Text = world.SelectedResource switch
            {
                "wood" => Tr("settlement.resource_wood"),
                "stone" => Tr("settlement.resource_stone"),
                "copper" => Tr("settlement.resource_copper"),
                "iron" => Tr("settlement.resource_iron"),
                "coal" => Tr("settlement.resource_coal"),
                "oil" => Tr("settlement.resource_oil"),
                _ => ""
            };
            bool installedTransport=world.SelectedRoad && !world.IsMoving &&
                (world.SelectedBuildType==null || world.SelectedBuildType==SettlementView.RoadBuildType &&
                 world.RoadRunStart==null && session.HasOrdinaryRoad(tile));
            selection.Text = world.IsMoving?"":installedTransport?Tr(world.SelectedBridge?"settlement.bridge":"settlement.road"):
                world.IsHydroContext()?Tr("settlement.hydro_water"):PlacementHint(tile,result,building:false);
        }
        world.TileSelected += OnTileSelected;
        var reset = new Button { Text = Tr("settlement.reset_camera") };
        reset.Pressed += () => world.ResetCamera();
        column.AddChild(reset);
        var privacy = new Label { Text = Tr("bootstrap.diagnostics_info"), HorizontalAlignment = HorizontalAlignment.Center };
        column.AddChild(privacy);
        var diagnostics = new Button { Text = Tr("bootstrap.diagnostics_export") };
        column.AddChild(diagnostics);
        var reportStatus = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        column.AddChild(reportStatus);
        ExpeditionRun? lastDiagnosticRun=null;
        int lastDiagnosticTier=0;
        int lastDiagnosticLevel=1;
        System.Action<bool>? expeditionReportStatus=null;
        void ExportPlaytestReport()
        {
            try
            {
                // Pressing this disclosed, local-only action is explicit consent.
                Tower.Core.DiagnosticReportWriter.WritePlaytest(ProjectSettings.GlobalizePath("user://"),true,
                    session,lastDiagnosticRun,lastDiagnosticTier,Engine.GetFramesPerSecond(),lastDiagnosticLevel);
                reportStatus.Text = Tr("bootstrap.diagnostics_saved");
                if(session.OwnedExpedition!=null)
                    expeditionReportStatus?.Invoke(true);
            }
            catch (System.Exception)
            {
                reportStatus.Text = Tr("bootstrap.diagnostics_failed");
                if(session.OwnedExpedition!=null)
                    expeditionReportStatus?.Invoke(false);
            }
        }
        diagnostics.Pressed += ExportPlaytestReport;
        var exit = new Button { Text = Tr("bootstrap.exit") };
        exit.Pressed += SafeExit;
        column.AddChild(exit);
        // Move existing controls into small corner groups; the right panel opens only
        // for selected buildings/deposits/clearing and active relocation.
        var hud = Corner(LayoutPreset.TopLeft, 16, 16, 348, 16);
        var hudRows = new VBoxContainer();
        hud.AddChild(hudRows);
        var hudButtons = new HBoxContainer();
        hudRows.AddChild(hudButtons);
        inventoryButton.Reparent(hudButtons, false);
        var statsButton = new Button { Text = Tr("settlement.statistics") };
        hudButtons.AddChild(statsButton);
        var levelLabel = new Label { Text = string.Format(Tr("settlement.player_level"), session.PlayerLevel) };
        hudRows.AddChild(levelLabel);
        var currencyLabel=new Label();
        hudRows.AddChild(currencyLabel);
        // Passive status only: no claim, intrusive popup, or countdown when
        // no event is active. Refresh independently of credited inventory.
        var eventIndicator=new Label {Visible=false,Modulate=new Color("#b1e5a2"),
            MouseFilter=MouseFilterEnum.Ignore,AutowrapMode=TextServer.AutowrapMode.WordSmart};
        hudRows.AddChild(eventIndicator);
        void RefreshSettlementEvent()
        {
            var window=session.EventWindow;
            eventIndicator.Visible=window.Active;
            if(!window.Active)
            {
                if(eventIndicator.Text.Length!=0)eventIndicator.Text="";
                return;
            }
            string remaining=System.TimeSpan.FromSeconds(window.SecondsUntilChange).ToString(@"m\:ss");
            eventIndicator.Text=string.Format(Tr("settlement.event_active"),100/SettlementEvents.BonusWorkInterval,remaining);
        }
        world.IndustrialSecondAdvanced+=RefreshSettlementEvent;
        RefreshSettlementEvent();
        void RefreshProgress()
        {
            levelLabel.Text=string.Format(Tr("settlement.player_level"),session.PlayerLevel);
            currencyLabel.Text=string.Format(Tr("settlement.earned_currencies"),session.Experience,session.Keys,session.Gems);
        }
        world.InventoryChanged+=RefreshProgress;
        researchBuy.Pressed+=RefreshProgress;
        RefreshProgress();
        var tracked = new VBoxContainer();
        hudRows.AddChild(tracked);
        var trackerToggle = new CheckButton { Text = Tr("settlement.tracked"), ButtonPressed = true };
        hudRows.AddChild(trackerToggle);
        trackerToggle.Toggled += enabled => tracked.Visible = enabled;
        foreach (var pair in pinRows) tracked.AddChild(pair.Value);
        // Position detail panels below the current HUD height, not a fixed viewport pixel.
        void PositionInventory()
        {
            // Leave room above the build toggle, and preserve a usable viewport
            // even when the player pins many resources in the HUD.
            float bottom=System.Math.Max(120,Size.Y-76);
            stockPanel.OffsetTop=System.Math.Min(hud.Position.Y+hud.Size.Y+8,bottom-100);
            stockPanel.OffsetBottom=bottom;
        }
        Resized += PositionInventory;
        hud.Resized += PositionInventory;
        PositionInventory();
        // Reuse the existing Statistics entry rather than crowd the HUD.
        // Bounded snapshot tabs; no scene-tree rebuild on industrial ticks.
        var statistics = new AcceptDialog { Title = Tr("settlement.statistics"), Exclusive=true };
        AddChild(statistics);
        var monitorRoot=new VBoxContainer {CustomMinimumSize=new Vector2(580,340)};
        statistics.AddChild(monitorRoot);
        var monitorRefresh=new Button {Text=Tr("settlement.monitor_refresh")};
        monitorRoot.AddChild(monitorRefresh);
        var monitorTabs=new TabContainer {SizeFlagsVertical=SizeFlags.ExpandFill};
        monitorRoot.AddChild(monitorTabs);
        Label MonitorTab(string name)
        {
            var scroll=new ScrollContainer {HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,FollowFocus=true};
            monitorTabs.AddChild(scroll);
            monitorTabs.SetTabTitle(monitorTabs.GetTabCount()-1,name);
            var label=new Label {AutowrapMode=TextServer.AutowrapMode.WordSmart,
                SizeFlagsHorizontal=SizeFlags.ExpandFill};
            scroll.AddChild(label);
            return label;
        }
        var monitorOverview=MonitorTab(Tr("settlement.monitor_overview"));
        var monitorResources=MonitorTab(Tr("settlement.monitor_resources"));
        var facilityTab=new VBoxContainer();
        monitorTabs.AddChild(facilityTab);
        monitorTabs.SetTabTitle(monitorTabs.GetTabCount()-1,Tr("settlement.monitor_facilities"));
        var issuesOnly=new CheckButton {Name="ConstrainedFacilitiesOnly",Text=Tr("settlement.monitor_constrained_only")};
        facilityTab.AddChild(issuesOnly);
        var facilityScroll=new ScrollContainer {HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,
            FollowFocus=true,SizeFlagsVertical=SizeFlags.ExpandFill};
        facilityTab.AddChild(facilityScroll);
        var facilityRows=new VBoxContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill};
        facilityScroll.AddChild(facilityRows);
        var monitorFacilitySnapshot=System.Array.Empty<IndustrialFacilityMonitor>();
        var monitorLifetime=MonitorTab(Tr("settlement.monitor_lifetime"));
        var monitorAdvice=MonitorTab(Tr("settlement.monitor_advice"));
        string Rate(decimal? value)=>value?.ToString("0.##")??Tr("settlement.monitor_unknown").ToString();
        string MonitorCondition(IndustrialFacilityCondition condition)=>condition switch
        {
            IndustrialFacilityCondition.MissingInputs=>Tr("settlement.manufacturing_inputs"),
            IndustrialFacilityCondition.StorageFull=>Tr("settlement.manufacturing_full"),
            IndustrialFacilityCondition.StartingReserve=>Tr("settlement.reserve_start"),
            IndustrialFacilityCondition.Paused=>Tr("settlement.mode_paused"),
            IndustrialFacilityCondition.OrderComplete=>Tr("settlement.order_complete"),
            IndustrialFacilityCondition.TargetReached=>Tr("settlement.target_reached"),
            IndustrialFacilityCondition.SharedMaterialConstraint=>Tr("settlement.monitor_shared"),
            IndustrialFacilityCondition.PowerShortage=>Tr("settlement.monitor_shortage"),
            IndustrialFacilityCondition.GeneratorIdle=>Tr("settlement.monitor_idle"),
            IndustrialFacilityCondition.Generating=>Tr("settlement.monitor_generating"),
            IndustrialFacilityCondition.FuelUnavailable=>Tr("settlement.monitor_fuel_unavailable"),
            IndustrialFacilityCondition.StorageProvider=>Tr("settlement.category_storage"),
            _=>Tr("settlement.monitor_ready")
        };
        bool IsConstrained(IndustrialFacilityMonitor row)=>row.Condition is
            IndustrialFacilityCondition.MissingInputs or IndustrialFacilityCondition.StorageFull or
            IndustrialFacilityCondition.StartingReserve or IndustrialFacilityCondition.SharedMaterialConstraint or
            IndustrialFacilityCondition.PowerShortage or IndustrialFacilityCondition.FuelUnavailable;
        void LocateFacility(long id)
        {
            if(!statistics.Visible || session.ManagementLocked || world.IsMoving || !world.WorldInteractionEnabled)return;
            // Resolve against the live settlement, not the potentially stale snapshot.
            var facility=session.Buildings.FirstOrDefault(b=>b.Id==id);
            if(facility==null){RefreshIndustryMonitor();return;}
            statistics.Hide();
            CloseConstruction();
            world.PanCameraTo(new Vector3(facility.Tile.X+.5f,0,facility.Tile.Z+.5f));
            world.InspectTile(facility.Tile);
        }
        void RenderFacilityRows(bool resetScroll)
        {
            if(resetScroll)facilityScroll.ScrollVertical=0;
            var focused=facilityScroll.GetViewport().GuiGetFocusOwner();
            string? priorControl=focused!=null && facilityRows.IsAncestorOf(focused)?focused.Name.ToString():null;
            foreach(var node in facilityRows.GetChildren()){facilityRows.RemoveChild(node);node.QueueFree();}
            var visible=issuesOnly.ButtonPressed?monitorFacilitySnapshot.Where(IsConstrained).ToArray():monitorFacilitySnapshot;
            if(visible.Length==0)
                facilityRows.AddChild(new Label {Text=issuesOnly.ButtonPressed?
                    Tr("settlement.monitor_no_constraints"):Tr("settlement.monitor_no_facilities")});
            foreach(var row in visible)
            {
                var line=new HBoxContainer();
                facilityRows.AddChild(line);
                string name=BuildingName(row.TypeId)+" #"+row.FacilityId;
                var details=new Label {SizeFlagsHorizontal=SizeFlags.ExpandFill,AutowrapMode=TextServer.AutowrapMode.WordSmart,
                    Text=name
                        +(row.RecipeId==null?"":" · "+pinNames[SettlementManufacturing.FindRecipe(row.TypeId,row.RecipeId)!.Output.ResourceId])
                        +"\n"+MonitorCondition(row.Condition)
                        +(row.MissingMaterialIds.Count==0?"":" · "+string.Join(", ",row.MissingMaterialIds.Select(id=>pinNames[id])))
                        +(row.RequestedPower>0?"\n"+string.Format(Tr("settlement.dependency_power"),row.RequestedPower):"")
                        +(row.ProjectedGeneration is long generation?"\n"+string.Format(Tr("settlement.monitor_generation"),generation):"")};
                line.AddChild(details);
                var locate=new Button {Name=$"LocateFacility{row.FacilityId}",Text=Tr("settlement.monitor_locate"),
                    TooltipText=name,AccessibilityName=Tr("settlement.monitor_locate")+": "+name,
                    SizeFlagsVertical=SizeFlags.ShrinkCenter};
                line.AddChild(locate);
                locate.Pressed+=()=>LocateFacility(row.FacilityId);
                if(priorControl!=null && locate.Name.ToString()==priorControl)locate.GrabFocus();
                facilityRows.AddChild(new HSeparator());
            }
            if(priorControl!=null && facilityRows.FindChild(priorControl,true,false)==null &&
                issuesOnly.IsVisibleInTree())issuesOnly.GrabFocus();
        }
        issuesOnly.Toggled+=_=>RenderFacilityRows(true);
        bool RefreshIndustryMonitor()
        {
            if(session.ManagementLocked || !statistics.Visible)return false;
            var snapshot=session.InspectIndustry();
            var constrained=snapshot.Facilities.Where(IsConstrained).ToArray();
            monitorOverview.Text=string.Format(Tr("settlement.monitor_observed"),snapshot.ObservedSeconds)
                +"\n"+GridText(session,snapshot.CurrentPower)+"\n"+GridActualText(session)
                +"\n\n"+string.Format(Tr("settlement.monitor_summary"),snapshot.Facilities.Count,constrained.Length)
                +"\n"+string.Join("\n",constrained.GroupBy(x=>x.Condition)
                    .Select(g=>MonitorCondition(g.Key)+": "+g.Count()))
                +"\n\n"+Tr("settlement.monitor_explanation");
            monitorResources.Text=string.Join("\n\n",snapshot.Resources.Select(row=>
                pinNames[row.MaterialId]+" · "+row.Stock+"/"+row.Capacity
                +"\n"+string.Format(Tr("settlement.monitor_actual"),Rate(row.ActualProductionPerMinute),
                    Rate(row.ActualConsumptionPerMinute),Rate(row.ActualNetPerMinute))
                +"\n"+string.Format(Tr("settlement.monitor_nominal"),Rate(row.NominalProductionPerMinute),
                    Rate(row.NominalRecipeConsumptionPerMinute))
                +(row.SecondsToFull is decimal full?"\n"+string.Format(Tr("settlement.monitor_full_estimate"),Rate(full/60m)):
                    row.SecondsToEmpty is decimal empty?"\n"+string.Format(Tr("settlement.monitor_empty_estimate"),Rate(empty/60m)):"")));
            monitorFacilitySnapshot=snapshot.Facilities.ToArray();
            RenderFacilityRows(false);
            var advice=IndustrialRecommendations.Inspect(snapshot);
            string AdviceText(IndustrialRecommendation row)
            {
                string material=row.MaterialId==null?"":pinNames[row.MaterialId];
                string message=row.Kind switch
                {
                    IndustrialRecommendationKind.ReviewInputSupply=>string.Format(Tr("settlement.advice_input"),material),
                    IndustrialRecommendationKind.ReviewStorage=>string.Format(Tr("settlement.advice_storage"),material),
                    IndustrialRecommendationKind.ProtectStartingReserve=>Tr("settlement.advice_reserve"),
                    IndustrialRecommendationKind.ReviewSharedOrders=>Tr("settlement.advice_shared"),
                    IndustrialRecommendationKind.ReviewPower=>Tr("settlement.advice_power"),
                    _=>string.Format(Tr("settlement.advice_fuel"),material)
                };
                return message+"\n"+string.Format(Tr("settlement.advice_affected"),row.FacilityIds.Count);
            }
            monitorAdvice.Text=Tr("settlement.advice_explanation")+"\n\n"+(advice.Count==0?
                Tr("settlement.advice_none").ToString():string.Join("\n\n",advice.Select(AdviceText)));
            var lines = new System.Collections.Generic.List<string>();
            foreach (var def in SettlementSession.Definitions)
            {
                if (def.WarehouseCategory != null || def.IsGenerator) continue;
                long total = 0;
                foreach (var instance in session.Buildings)
                    if (instance.TypeId == def.Id) total += instance.LifetimeOutput;
                lines.Add(BuildingName(def.Id) + ": " + total.ToString(System.Globalization.CultureInfo.CurrentCulture));
            }
            monitorLifetime.Text=Tr("settlement.statistics_explanation")+"\n\n"+string.Join("\n",lines);
            return true;
        }
        bool OpenIndustryMonitor()
        {
            if(session.ManagementLocked || !statsButton.IsVisibleInTree() || world.IsMoving)return false;
            monitorTabs.CurrentTab=0;
            statistics.PopupCentered(new Vector2I(640,440));
            return RefreshIndustryMonitor();
        }
        statsButton.Pressed += ()=>OpenIndustryMonitor();
        monitorRefresh.Pressed += ()=>RefreshIndustryMonitor();

        var topRight = Corner(LayoutPreset.TopRight, -396, 16, -16, 16);
        var topButtons = new HBoxContainer();
        topRight.AddChild(topButtons);
        shortcuts.Reparent(topButtons, false);
        var menuButton = new Button { Text = Tr("settlement.menu") };
        topButtons.AddChild(menuButton);
        var menuPanel = Corner(LayoutPreset.TopRight, -396, 88, -16, 88);
        menuPanel.Visible = false;
        var menuRows = new VBoxContainer();
        menuPanel.AddChild(menuRows);
        title.Reparent(menuRows, false);
        detail.Reparent(menuRows, false);
        explanation.Reparent(menuRows, false);
        instructions.Reparent(menuRows, false);
        reset.Reparent(menuRows, false);
        privacy.Reparent(menuRows, false);
        diagnostics.Reparent(menuRows, false);
        reportStatus.Reparent(menuRows, false);
        exit.Reparent(menuRows, false);
        foreach (var label in new[] { explanation, instructions, privacy, reportStatus, stats, upgradeDetails, buildStatus, management, selection })
        {
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.CustomMinimumSize = new Vector2(290, 0);
        }
        var help = new Button { Text = Tr("settlement.help") };
        menuRows.AddChild(help);
        var revisionId=SettlementView.GameRevision;
        var displayRevision=revisionId is {Length:40} && revisionId.All(char.IsAsciiHexDigit)
            ?revisionId:Tr("settlement.build_local");
        var artStatus=new Label { Name="BuildArtStatus",Text=string.Format(Tr("settlement.build_art_status"),
            displayRevision,resourceArt.LoadedCount,ResourceIconQa.Expected.Length),
            AutowrapMode=TextServer.AutowrapMode.WordSmart,MouseFilter=MouseFilterEnum.Ignore };
        artStatus.AddThemeFontSizeOverride("font_size",14);
        menuRows.AddChild(artStatus);
        var depositArtStatus=new Label{Name="DepositArtStatus",MouseFilter=MouseFilterEnum.Ignore};
        depositArtStatus.AddThemeFontSizeOverride("font_size",14);
        menuRows.AddChild(depositArtStatus);
        var terrainArtStatus=new Label{Name="TerrainArtStatus",MouseFilter=MouseFilterEnum.Ignore,
            AutowrapMode=TextServer.AutowrapMode.WordSmart};
        terrainArtStatus.AddThemeFontSizeOverride("font_size",14);
        menuRows.AddChild(terrainArtStatus);
        var landmarkArtStatus=new Label{Name="LandmarkArtStatus",MouseFilter=MouseFilterEnum.Ignore,
            AutowrapMode=TextServer.AutowrapMode.WordSmart};
        landmarkArtStatus.AddThemeFontSizeOverride("font_size",14);
        menuRows.AddChild(landmarkArtStatus);
        var compareDeposits=new CheckButton{Name="CompareBundledDeposits",Text=Tr("settlement.compare_bundled_deposits"),
            TooltipText=Tr("settlement.compare_bundled_deposits_hint")};
        menuRows.AddChild(compareDeposits);
        void RefreshDepositArtStatus()
        {
            depositArtStatus.Text=string.Format(Tr("settlement.deposit_art_status"),
                world.VisibleBundledDepositKindCount,SettlementView.PackagedDepositKindCount);
            terrainArtStatus.Text=world.TerrainArtStatus;
            terrainArtStatus.Visible=terrainArtStatus.Text.Length>0;
            landmarkArtStatus.Visible=SettlementModelArt.LandmarkIds.Any(SettlementModelArt.HasPack);
            landmarkArtStatus.Text=string.Format(Tr("settlement.landmark_art_status"),world.AuthoredLandmarkCount);
            compareDeposits.Visible=world.CanCompareBundledDeposits;
            compareDeposits.SetPressedNoSignal(world.ComparingBundledDeposits);
        }
        compareDeposits.Toggled+=show=>
        {
            world.SetBundledDepositComparison(show);
            RefreshDepositArtStatus();
        };
        RefreshDepositArtStatus();
        var helpDialog = new AcceptDialog { Title = Tr("settlement.help") };
        AddChild(helpDialog);
        help.Pressed += () =>
        {
            helpDialog.DialogText = Tr("settlement.help_controls") + "\n\n" + Tr("settlement.help_gamepad") + "\n\n" + Tr("settlement.help_build") +
                "\n\n" + Tr("settlement.help_inventory") + "\n\n" + Tr("settlement.help_manufacturing");
            helpDialog.PopupCentered(new Vector2I(640, 420));
        };
        menuButton.Pressed += () =>
        {
            menuPanel.Visible = !menuPanel.Visible;
            if (menuPanel.Visible) { center.Visible = false;RefreshDepositArtStatus(); }
        };
        world.TileSelected += (_, _) => menuPanel.Visible = false;
        if(slots is { } menuSlots)
        {
            string SlotTitle(int slot)=>slot==0?Tr("settlement.slot_original"):
                string.Format(Tr("settlement.slot_number"),slot);
            string mapLabel=session.Region.LayoutVersion switch
            {
                StartingRegion.RiverBendLayoutVersion=>Tr("settlement.map_bends"),
                StartingRegion.RiverLayoutVersion=>Tr("settlement.map_straight"),
                _=>Tr("settlement.map_no_river")
            };
            string activeSummaryText=string.Format(Tr("settlement.slot_current"),SlotTitle(activeSlot),mapLabel);
            var activeSettlement=new Label{Name="ActiveSettlement",Text=activeSummaryText,
                AutowrapMode=TextServer.AutowrapMode.WordSmart,MouseFilter=MouseFilterEnum.Ignore};
            menuRows.AddChild(activeSettlement);
            menuRows.MoveChild(activeSettlement,2);
            var slotRow=new HBoxContainer();
            menuRows.AddChild(slotRow);
            menuRows.MoveChild(slotRow,3);
            var startSettlement=new Button{Text=Tr("settlement.new_settlement"),
                TooltipText=Tr("settlement.new_settlement_hint")};
            var switchSettlement=new Button{Text=Tr("settlement.switch_settlement"),TooltipText=SlotTitle(activeSlot)};
            slotRow.AddChild(startSettlement);slotRow.AddChild(switchSettlement);
            switchSettlement.Disabled=menuSlots.List().Count<2;
            var chooseSettlement=new ConfirmationDialog{Title=Tr("settlement.switch_settlement"),
                OkButtonText=Tr("settlement.open_settlement")};
            var switchBody=new VBoxContainer{CustomMinimumSize=new Vector2(290,0)};
            // Let the modal measure this one-line summary before opening;
            // wrapping at an unallocated width inflated its initial height.
            var currentSettlement=new Label{Name="CurrentSettlement",Text=activeSummaryText,
                MouseFilter=MouseFilterEnum.Ignore};
            switchBody.AddChild(currentSettlement);
            var slotOptions=new OptionButton();
            switchBody.AddChild(slotOptions);
            chooseSettlement.AddChild(switchBody);
            AddChild(chooseSettlement);
            var slotError=new AcceptDialog{Title=Tr("settlement.save_error"),
                DialogText=Tr("settlement.slot_failed")};
            AddChild(slotError);
            bool changingSettlement=false;
            void ChangeSettlement(int? requested)
            {
                if(changingSettlement || requested==activeSlot || !Persist())return;
                changingSettlement=true;
                try
                {
                    int chosen=requested??menuSlots.Create(FreshSettlement(),System.DateTimeOffset.UtcNow);
                    menuSlots.Select(chosen);
                    Callable.From(()=>
                    {
                        if(GetTree().ReloadCurrentScene()==Error.Ok)return;
                        try{menuSlots.Select(activeSlot);}
                        catch(System.Exception ex){GD.PushError("Settlement selector could not be restored: "+ex.Message);}
                        changingSettlement=false;slotError.PopupCentered();
                        if(settlementMenuQa)GetTree().Quit(1);
                    }).CallDeferred();
                }
                catch(System.Exception ex)
                {
                    GD.PushError("Settlement change refused: "+ex.Message);
                    changingSettlement=false;slotError.PopupCentered();
                    if(settlementMenuQa)GetTree().Quit(1);
                }
            }
            startSettlement.Pressed+=()=>ChangeSettlement(null);
            switchSettlement.Pressed+=()=>
            {
                slotOptions.Clear();
                foreach(int slot in menuSlots.List())
                    if(slot!=activeSlot)slotOptions.AddItem(SlotTitle(slot),slot);
                if(slotOptions.ItemCount==0)return;
                slotOptions.Select(0);
                chooseSettlement.PopupCentered();
                slotOptions.GrabFocus();
            };
            chooseSettlement.Canceled+=()=>Callable.From(()=>
            {
                if(!chooseSettlement.Visible && switchSettlement.IsVisibleInTree() && !switchSettlement.Disabled)
                    switchSettlement.GrabFocus();
            }).CallDeferred();
            chooseSettlement.Confirmed+=()=>
            {
                if(slotOptions.Selected>=0)ChangeSettlement(slotOptions.GetSelectedId());
            };
            if(settlementMenuQa)
                Callable.From(()=>
                {
                    try
                    {
                        void Check(bool ok,string message)
                        {
                            if(!ok)throw new System.InvalidOperationException(message);
                        }
                        menuButton.EmitSignal(Button.SignalName.Pressed);
                        Check(menuPanel.Visible && startSettlement.IsVisibleInTree(),"New Settlement is available from Menu.");
                        var activeSummary=menuRows.GetNodeOrNull<Label>("ActiveSettlement");
                        Check(activeSummary!=null && activeSummary.IsVisibleInTree() &&
                            activeSummary.Text.Contains(SlotTitle(activeSlot)) &&
                            activeSummary.Text.Contains(session.Region.LayoutVersion==StartingRegion.RiverBendLayoutVersion?
                                "River bends":"Straight river"),"The menu must identify the loaded settlement and map.");
                        if(settlementMenuQaStep==0)
                        {
                            Check(activeSlot==0 && menuSlots.List().Count==1 &&
                                session.Region.LayoutVersion==StartingRegion.RiverLayoutVersion,
                                "Original straight-river settlement must load first.");
                            Check(session.TryBuild("lumber",new(4,3))==BuildResult.Allowed,"Mark original with paid construction.");
                            settlementMenuQaStep=1;
                            startSettlement.EmitSignal(Button.SignalName.Pressed);
                        }
                        else if(settlementMenuQaStep==1)
                        {
                            Check(activeSlot==1 && session.BuildingAt(new(4,3))==null &&
                                session.Region.LayoutVersion==StartingRegion.RiverBendLayoutVersion && world.RenderedRiverChunks>0,
                                "Reload opens a distinct rendered settlement with river bends.");
                            Check(session.TryBuild("quarry",new(13,3))==BuildResult.Allowed,"Mark second save independently.");
                            switchSettlement.EmitSignal(Button.SignalName.Pressed);
                            var currentHint=chooseSettlement.FindChild("CurrentSettlement",recursive:true,owned:false) as Label;
                            Check(chooseSettlement.Visible && slotOptions.GetSelectedId()==0 && slotOptions.ItemCount==1 &&
                                chooseSettlement.Size.Y<=300 && currentHint!=null &&
                                currentHint.IsVisibleInTree() && currentHint.Text==activeSummary!.Text,
                                "Switch shows the active save without offering it as a destination.");
                            var beforeCancel=session.Fingerprint();
                            chooseSettlement.EmitSignal(ConfirmationDialog.SignalName.Canceled);
                            chooseSettlement.Hide();
                            Check(menuPanel.Visible && session.Fingerprint()==beforeCancel &&
                                menuSlots.Active()==activeSlot,"Cancel keeps the current settlement and progress.");
                            switchSettlement.EmitSignal(Button.SignalName.Pressed);
                            Check(chooseSettlement.Visible && slotOptions.GetSelectedId()==0,"Switch can be reopened after cancel.");
                            settlementMenuQaStep=2;
                            chooseSettlement.EmitSignal(AcceptDialog.SignalName.Confirmed);
                        }
                        else
                        {
                            Check(activeSlot==0 && session.BuildingAt(new(4,3))?.TypeId=="lumber" &&
                                session.BuildingAt(new(13,3))==null && session.Region.LayoutVersion==StartingRegion.RiverLayoutVersion,
                                "Original straight river and progress restored.");
                            var alternate=new SettlementSaveStore(menuSlots.SavePath(1)).Load()!.Session;
                            Check(alternate.BuildingAt(new(13,3))?.TypeId=="quarry" && menuSlots.List().Count==2 &&
                                alternate.Region.LayoutVersion==StartingRegion.RiverBendLayoutVersion,
                                "Alternate progress and river bends survive the switch back.");
                            System.IO.Directory.Delete(SettlementMenuQaRoot,true);
                            GD.Print("TOWER_NEW_SETTLEMENT_MENU_OK");
                            GetTree().AutoAcceptQuit=true;
                            GetTree().Quit(0);
                        }
                    }
                    catch(System.Exception ex){GD.PushError("Settlement menu smoke: "+ex.Message);GetTree().Quit(1);}
                }).CallDeferred();
        }

        var buildTogglePanel = Corner(LayoutPreset.BottomLeft, 16, -60, 180, -16);
        var buildToggle = new Button { Text = Tr("settlement.open_build") };
        buildTogglePanel.AddChild(buildToggle);
        world.GamepadMenuFocus=buildToggle;
        void CloseConstruction()
        {
            buildPanel.Visible = false;
            world.SelectBuildType(null);
        }
        inventoryButton.Pressed += () =>
        {
            bool open = !stockPanel.Visible;
            bool fromButton=inventoryButton.HasFocus();
            bool restore=!open && HasFocusIn(stockPanel);
            if (open) CloseConstruction();
            stockPanel.Visible = open;
            if(open && fromButton && !world.WorldCursorActive)pinControls["wood"].GrabFocus();
            else if(restore)inventoryButton.GrabFocus();
        };
        var sourceGuide=new AcceptDialog {Name="MaterialSourcesDialog",Title=Tr("settlement.material_sources"),Exclusive=true};
        AddChild(sourceGuide);
        sourceGuide.GetOkButton().Text=Tr("settlement.close");
        var guideRows=new VBoxContainer {CustomMinimumSize=new Vector2(370,0)};
        guideRows.AddThemeConstantOverride("separation",8);
        sourceGuide.AddChild(guideRows);
        var sourceMaterialRow=new HBoxContainer();
        guideRows.AddChild(sourceMaterialRow);
        var sourceIcon=resourceArt.AddSlot(sourceMaterialRow,"wood",26);
        var sourceMaterial=new OptionButton {Name="SourceMaterial",SizeFlagsHorizontal=SizeFlags.ExpandFill};
        foreach(var pair in pinNames)
        {
            sourceMaterial.AddItem(pair.Value);
            sourceMaterial.SetItemMetadata(sourceMaterial.ItemCount-1,pair.Key);
        }
        sourceMaterial.Select(0);
        sourceMaterialRow.AddChild(sourceMaterial);
        // Give wrapping a real width before the first popup is measured.
        var sourceInformation=new Label {Name="SourceInformation",AutowrapMode=TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize=new Vector2(356,0)};
        guideRows.AddChild(sourceInformation);
        var showSource=new Button {Name="ShowSourceOnMap",Text=Tr("settlement.source_locate")};
        guideRows.AddChild(showSource);
        var materialSources=IndustrialDependencies.InspectCatalog().ToDictionary(node=>node.MaterialId);
        var sourceRecipes=SettlementManufacturing.Recipes.ToDictionary(recipe=>recipe.Id);
        string SourceMaterialId()=>sourceMaterial.GetItemMetadata(sourceMaterial.Selected).AsString();
        bool SourceContext()=>stockPanel.Visible && world.WorldInteractionEnabled &&
            !world.IsMoving && !session.ManagementLocked;
        bool MatchesSourceRecipe(ExtractionBuilding facility,IndustrialDependency source)=>
            source.RecipeId is not string recipeId ||
            SettlementManufacturing.FindRecipe(facility.TypeId,facility.RecipeId)?.Id==recipeId;
        void RefreshSourceGuide()
        {
            string material=SourceMaterialId();
            var stock=session.Inventory.Get(material);
            sourceIcon.Texture=resourceArt.Find(material);
            sourceIcon.Visible=sourceIcon.Texture!=null;
            string quantity=stock.Capacity is long capacity?$"{stock.Quantity} / {capacity}":stock.Quantity.ToString();
            string stockLine=string.Format(Tr("settlement.source_stock"),quantity);
            showSource.Visible=materialSources.ContainsKey(material);
            showSource.Disabled=true;
            if(!materialSources.TryGetValue(material,out var source))
            {
                sourceInformation.Text=stockLine+"\n\n"+Tr("settlement.source_gold");
                return;
            }
            var installed=session.Buildings.Where(f=>f.TypeId==source.FacilityId).ToArray();
            var recipe=source.RecipeId is string recipeId?sourceRecipes[recipeId]:null;
            int hq=session.MinimumBuildingHeadquartersLevel(source.FacilityId);
            if(recipe!=null) hq=System.Math.Max(hq,session.MinimumRecipeHeadquartersLevel(recipe));
            var info=new List<string>{stockLine,"",
                string.Format(Tr("settlement.source_facility"),BuildingName(source.FacilityId),session.HeadquartersLevel,hq)};
            if(recipe==null)
                info.Add(Tr("settlement.source_extract"));
            else
            {
                info.Add(string.Format(Tr("settlement.source_recipe"),MaterialCost(recipe.Inputs),
                    MaterialCost(recipe.Outputs)));
                if(recipe.RequiredPower>0)info.Add(string.Format(Tr("settlement.source_power"),recipe.RequiredPower));
            }
            info.Add(recipe==null
                ?string.Format(Tr("settlement.source_installed"),installed.Length)
                :string.Format(Tr("settlement.source_configured"),installed.Length,installed.Count(f=>MatchesSourceRecipe(f,source))));
            sourceInformation.Text=string.Join("\n",info);
            showSource.Disabled=installed.Length==0;
        }
        sourceEntry.Pressed+=()=>
        {
            if(!SourceContext() || sourceGuide.Visible)return;
            RefreshSourceGuide();
            sourceGuide.PopupCentered(new Vector2I(400,250));
            sourceMaterial.GrabFocus();
        };
        sourceGuide.VisibilityChanged+=()=>
        {
            if(!sourceGuide.Visible && SourceContext())sourceEntry.GrabFocus();
        };
        sourceMaterial.ItemSelected+=_=>RefreshSourceGuide();
        world.IndustrialSecondAdvanced+=()=>{if(sourceGuide.Visible)RefreshSourceGuide();};
        showSource.Pressed+=()=>
        {
            if(!sourceGuide.Visible || !SourceContext() ||
                !materialSources.TryGetValue(SourceMaterialId(),out var source))return;
            var target=session.Buildings.Where(f=>f.TypeId==source.FacilityId)
                .OrderByDescending(f=>MatchesSourceRecipe(f,source)).ThenBy(f=>f.Id).FirstOrDefault();
            if(target==null){RefreshSourceGuide();return;}
            stockPanel.Hide();
            sourceGuide.Hide();
            CloseConstruction();
            world.PanCameraTo(new Vector3(target.Tile.X+.5f,0,target.Tile.Z+.5f));
            world.InspectTile(target.Tile);
        };
        buildToggle.Pressed += () =>
        {
            if (buildPanel.Visible)
            {
                bool restore=HasFocusIn(buildPanel);
                CloseConstruction();
                if(restore)buildToggle.GrabFocus();
            }
            else
            {
                stockPanel.Visible = false;
                buildPanel.Visible = true;
                if(buildToggle.HasFocus() && !world.WorldCursorActive)categoryChoice.GrabFocus();
            }
        };
        var closeContext = new Button { Text = Tr("settlement.close") };
        column.AddChild(closeContext);
        closeContext.Pressed += () =>
        {
            world.ClearInspection();
            center.Visible = false;
            RefreshBuild();
            RefreshManagement();
        };
        // Keep development footprint tools accessible in the menu; actual buildings have
        // their own fixed footprints in this prototype.
        footprint.Reparent(menuRows, false);
        rotate.Reparent(menuRows, false);
        clear.Visible = false;
        manageRow.Visible = false;
        resourceGroup.Visible=false;
        RefreshStock();
        var expeditionButton = new Button { Text = Tr("expedition.open_preview") };
        var expeditionEntry = Corner(LayoutPreset.BottomRight, -286, -204, -16, -16);
        // Both panels share the right edge. Leave the menu controls unobstructed
        // and restore the expedition card when the player returns to the map.
        menuPanel.VisibilityChanged += ()=>
            expeditionEntry.Visible=topRight.IsVisibleInTree() && !menuPanel.Visible;
        var expeditionOptions=new VBoxContainer();
        expeditionEntry.AddChild(expeditionOptions);
        var expeditionTier=new OptionButton();
        var expeditionEntries=ExpeditionCatalog.Entries.ToArray();
        foreach(var entry in expeditionEntries) expeditionTier.AddItem($"L{entry.Identity.Level}T{entry.Identity.Tier}");
        expeditionTier.Select(0);
        expeditionOptions.AddChild(expeditionTier);
        var expeditionAccess=new Label {AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new Vector2(220,0)};
        expeditionOptions.AddChild(expeditionAccess);
        var expeditionIntel=new Label {AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new Vector2(220,0)};
        expeditionOptions.AddChild(expeditionIntel);
        var commanderAccessButton=new Button {Name="ExpeditionCommanderAccess",Text=Tr("expedition.open_commander_access"),Visible=false};
        expeditionOptions.AddChild(commanderAccessButton);
        var expeditionPrepButton=new Button {Name="ExpeditionCombatPrep",Text=Tr("expedition.hq_prep"),
            TooltipText=Tr("expedition.hq_prep_tip"),Visible=false };
        expeditionOptions.AddChild(expeditionPrepButton);
        expeditionPrepButton.Pressed+=()=>
        {
            hq.EmitSignal(Button.SignalName.Pressed);
            hqTabs.CurrentTab=1;
        };
        commanderAccessButton.Pressed+=()=>commanders.EmitSignal(Button.SignalName.Pressed);
        expeditionOptions.AddChild(expeditionButton);
        void RefreshExpeditionAccess()
        {
            var entry=expeditionEntries[expeditionTier.Selected];
            var identity=entry.Identity;
            var gate=session.CheckExpeditionAccess(identity);
            expeditionButton.Disabled=gate!=ExpeditionAccess.Allowed;
            commanderAccessButton.Visible=gate==ExpeditionAccess.CommanderAssigned;
            expeditionPrepButton.Visible=gate==ExpeditionAccess.Allowed && identity==new ExpeditionIdentity(1,1)
                && !session.StarterVictory && (session.CombatTiers.TowerDamage==0 || session.CombatTiers.TowerAttackSpeed==0);
            expeditionButton.Text=gate==ExpeditionAccess.Allowed?
                Tr("expedition.prepare_action"):Tr("expedition.open_preview");
            expeditionAccess.Text=gate switch
            {
                ExpeditionAccess.Allowed=>string.Format(identity.Tier<=session.HighestExpeditionVictory(identity.Level)?Tr("expedition.access_replay"):Tr("expedition.access_ready"),entry.RequiredHeadquartersLevel,session.HeadquartersLevel),
                ExpeditionAccess.CommanderAssigned=>Tr("expedition.commander_assigned"),
                ExpeditionAccess.PreviousVictory=>string.Format(Tr("expedition.access_previous"),identity.Level,identity.Tier-1),
                ExpeditionAccess.HeadquartersLevel=>string.Format(Tr("expedition.access_hq"),entry.RequiredHeadquartersLevel,session.HeadquartersLevel),
                _=>Tr("expedition.access_pending")
            };
            // Describe authored content independently of entry eligibility.
            // Unavailable future tiers have no invented wave or reward data.
            expeditionIntel.Visible=entry.ContentReady;
            expeditionIntel.Text="";
            if(entry.Plan is { } plan)
            {
                int miniBosses=plan.Encounters.Count(e=>e.MiniBoss);
                expeditionIntel.Text=miniBosses==0
                    ?string.Format(Tr("expedition.intel_standard"),plan.OrdinaryWaveCount)
                    :string.Format(Tr("expedition.intel_mixed"),plan.OrdinaryWaveCount,miniBosses);
                bool flight=plan.Encounters.SelectMany(e=>e.Spawns)
                    .Any(s=>plan.Enemies[s.EnemyId].Movement!=EnemyMovement.Ground);
                if(flight) expeditionIntel.Text+="\n"+(session.AntiAirUnlocked
                    ?Tr("expedition.intel_air_ready"):Tr("expedition.intel_air_missing"));
            }
        }
        commanderAssign.Pressed+=()=>
        {
            if(world.SelectedManagement!="commanders" || !commanderAssign.IsVisibleInTree()) return;
            session.TryAssignStarterMining(session.CommanderRole!=StarterCommanderRole.Mining);
            RefreshStock();RefreshExpeditionAccess();
        };
        expeditionTier.ItemSelected+=_=>RefreshExpeditionAccess();
        researchBuy.Pressed+=RefreshExpeditionAccess;
        hqMiningBuy.Pressed+=RefreshExpeditionAccess;
        RefreshExpeditionAccess();
        ExpeditionView? expedition = null;
        bool terminalSaved=false;
        void PersistTerminalOnce(){if(!terminalSaved) terminalSaved=Persist();}
        bool SaveWaveBoundary()
        {
            if(session.SyncExpeditionRewards()){RefreshStock();RefreshProgress();}
            bool saved=Persist();
            if(expedition?.Run.IsTerminal==true) terminalSaved=saved;
            return saved;
        }
        void SyncOwnedRewards()
        {
            if(session.SyncExpeditionRewards()){RefreshStock();RefreshProgress();bool saved=Persist();if(expedition?.Run.IsTerminal==true) terminalSaved=saved;}
            else if(expedition?.Run.IsTerminal==true) PersistTerminalOnce();
        }
        void DetachExpeditionView()
        {
            if(expedition==null)return;
            var closing=expedition;
            expedition = null;
            closing.Visible = false;
            closing.SetProcess(false);
            closing.SetProcessUnhandledInput(false);
            closing.ReturnRequested -= CloseExpedition;
            closing.RetryRequested -= RetryExpedition;
            closing.ResearchRequested -= ReturnToResearch;
            closing.ResultProgression=null;
            closing.ProgressChanged -= SyncOwnedRewards;
            closing.CheckpointBoundary=null;
            closing.SaveExitRequested -= SafeExit;
            closing.AutoPreferenceChanged -= SetAutoPreference;
            closing.DiagnosticExportRequested -= ExportPlaytestReport;
            expeditionReportStatus=null;
            RemoveChild(closing);
            closing.QueueFree();
        }
        bool ReturnFromExpedition()
        {
            if(expedition==null || !expedition.Run.IsTerminal) return false;
            if(!terminalSaved && !SaveWaveBoundary()) return false;
            int finishedTier=session.OwnedExpeditionTier;
            int finishedLevel=session.OwnedExpeditionLevel;
            if(!session.FinishExpedition()) return false;
            lastDiagnosticRun=expedition.Run;
            lastDiagnosticTier=finishedTier;
            lastDiagnosticLevel=finishedLevel;
            DetachExpeditionView();
            world.SetWorldInteraction(true);
            hud.Visible = topRight.Visible = buildTogglePanel.Visible = expeditionEntry.Visible = true;
            RefreshStock();
            RefreshProgress();
            RefreshSettlementEvent();
            RefreshExpeditionAccess();
            return Persist();
        }
        void CloseExpedition()=>ReturnFromExpedition();
        void RetryExpedition()
        {
            if(expedition?.Run.Phase==ExpeditionPhase.Failed && ReturnFromExpedition())
                OpenExpedition();
        }
        void ReturnToResearch()
        {
            if(!ReturnFromExpedition()) return;
            researchBranch.Select(0);
            research.EmitSignal(Button.SignalName.Pressed);
        }
        string ExpeditionResultProgress(ExpeditionRun run)
        {
            var total=run.BankedRewards+run.CompletionRewards;
            if(total==default)return "";
            string text=terminalSaved?Tr("expedition.rewards_saved"):Tr("expedition.rewards_pending");
            if(total.Resources>0)text+="\n"+Tr("expedition.spend_gold_research");
            if(run.Phase==ExpeditionPhase.Completed)
            {
                var next=new ExpeditionIdentity(session.OwnedExpeditionLevel,session.OwnedExpeditionTier+1);
                if(ExpeditionCatalog.Check(next,session.HeadquartersLevel,session.ExpeditionVictories,false,false)==ExpeditionAccess.Allowed)
                    text+="\n"+string.Format(Tr("expedition.next_tier_ready"),next.Level,next.Tier);
            }
            return text;
        }
        void OpenExpedition()
        {
            if (expedition != null) return;
            var owned=session.BeginExpedition(expeditionEntries[expeditionTier.Selected].Identity);
            if(owned==null) return;
            owned.SetAuto(autoPreference);
            ShowOwnedExpedition(owned);
            Persist();
        }
        void ShowOwnedExpedition(ExpeditionRun owned)
        {
            terminalSaved=owned.IsTerminal && saveStore!=null;
            CloseConstruction();
            world.ClearInspection();
            RefreshManagement();
            statistics.Hide();
            roadDialog.Hide();pendingRoad=null;
            regionalDialog.Hide();pendingRegional=null;
            center.Visible = stockPanel.Visible = menuPanel.Visible = false;
            hud.Visible = topRight.Visible = buildTogglePanel.Visible = expeditionEntry.Visible = false;
            world.SetWorldInteraction(false);
            expedition = new ExpeditionView();
            expedition.ConfigureOwnedRun(owned,session.OwnedExpeditionTier,session.OwnedExpeditionLevel);
            expedition.ProgressChanged += SyncOwnedRewards;
            expedition.CheckpointBoundary=SaveWaveBoundary;
            expedition.ReturnRequested += CloseExpedition;
            expedition.RetryRequested += RetryExpedition;
            expedition.ResearchRequested += ReturnToResearch;
            expedition.ResultProgression=()=>ExpeditionResultProgress(owned);
            expedition.SaveExitRequested += SafeExit;
            expedition.AutoPreferenceChanged += SetAutoPreference;
            expedition.DiagnosticExportRequested += ExportPlaytestReport;
            expeditionReportStatus=expedition.ShowDiagnosticResult;
            AddChild(expedition);
        }
        expeditionButton.Pressed += OpenExpedition;
        string OfflineSummaryText(OfflineProductionReport report)
        {
            string text=string.Format(Tr("settlement.offline_elapsed"),System.TimeSpan.FromSeconds(report.ElapsedSeconds).ToString(@"d\.hh\:mm\:ss"));
            foreach(var flow in report.GrossMaterialFlow)
                text+="\n"+string.Format(Tr("settlement.offline_gross"),pinNames[flow.MaterialId],
                    flow.Produced,flow.Consumed,flow.Net.ToString("+#;-#;0"));
            if(report.FullMaterials.Count>0)
                text+="\n"+Tr("settlement.offline_full")+": "+string.Join(", ",report.FullMaterials.Select(id=>pinNames[id]));
            if(report.PowerShortageSeconds>0)
                text+="\n"+string.Format(Tr("settlement.offline_power_shortage"),
                    System.TimeSpan.FromSeconds(report.PowerShortageSeconds).ToString(@"d\.hh\:mm\:ss"));
            return text;
        }
        void RestoreOwnedExpeditionView()
        {
            if(session.OwnedExpedition is not { } restoredRun)return;
            int restoredSelection=System.Array.FindIndex(expeditionEntries,e=>e.Identity==new ExpeditionIdentity(session.OwnedExpeditionLevel,session.OwnedExpeditionTier));
            if(restoredSelection<0) throw new System.InvalidOperationException("Restored expedition missing from catalog.");
            expeditionTier.Select(restoredSelection);
            RefreshExpeditionAccess();
            // Require explicit resume of an active wave after reopening.
            if(restoredRun.Phase==ExpeditionPhase.Active) restoredRun.SetSpeed(0);
            ShowOwnedExpedition(restoredRun);
        }
        if(!smoke)
        {
            RestoreOwnedExpeditionView();
            var autosave=new Timer {WaitTime=15,Autostart=true};
            AddChild(autosave);
            autosave.Timeout+=()=>Persist();
            if(firstSessionMode==null && qaMode==null && (offlineReport is {ElapsedSeconds:>=60} || recovered))
            {
                var summary=new AcceptDialog {Title=Tr("settlement.welcome_back")};
                AddChild(summary);
                string report=recovered?Tr("settlement.recovered_backup")+"\n":"";
                if(offlineReport!=null)report+=OfflineSummaryText(offlineReport);
                var reportScroll=new ScrollContainer {HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,
                    CustomMinimumSize=new Vector2(520,240),FollowFocus=true};
                summary.AddChild(reportScroll);
                reportScroll.AddChild(new Label {Text=report,AutowrapMode=TextServer.AutowrapMode.WordSmart,
                    SizeFlagsHorizontal=SizeFlags.ExpandFill});
                summary.PopupCentered(new Vector2I(580,340));
            }
        }
        if(firstSessionMode!=null)
        {
            void BuyFirstExtractor(string id)
            {
                if(!buildPanel.Visible)buildToggle.EmitSignal(Button.SignalName.Pressed);
                categoryChoice.Select(0);
                categoryChoice.EmitSignal(OptionButton.SignalName.ItemSelected,0);
                if(session.Buildings.Count==0 && id=="lumber" && (!starterBuildTip.Visible || !starterBuildTip.Text.Contains(BuildingName(id))))
                    throw new System.InvalidOperationException("Fresh Build guidance unavailable.");
                catalogButtons[id].EmitSignal(Button.SignalName.Pressed);
                if(!findExtractionSite.Visible)throw new System.InvalidOperationException("Extraction site control unavailable.");
                findExtractionSite.EmitSignal(Button.SignalName.Pressed);
                for(int i=0;i<35 && build.Disabled;i++)world.AdvanceIndustrialSecond();
                if(build.Disabled)throw new System.InvalidOperationException("First extractor placement: "+buildStatus.Text);
                build.EmitSignal(Button.SignalName.Pressed);
                CloseConstruction();
            }
            void BuyFirstCombat(HeadquartersAttribute attribute)
            {
                expeditionPrepButton.EmitSignal(Button.SignalName.Pressed);
                hqRows[attribute].Buy.EmitSignal(Button.SignalName.Pressed);
            }
            void VerifyFirstPanel(string id,bool active)
            {
                if(!center.Visible || management.Text!=BuildingName(id) || !active ||
                    !stats.Text.Contains(Tr("settlement.oil_activity_working").ToString()))
                    throw new System.InvalidOperationException("Working extractor panel: "+id);
            }
            void BuyFirstHeadquartersTier()
            {
                hq.EmitSignal(Button.SignalName.Pressed);
                hqTabs.CurrentTab=0;
                hqMiningBuy.EmitSignal(Button.SignalName.Pressed);
            }
            RunFirstSessionQa(firstSessionMode,session,world,BuyFirstExtractor,BuyFirstCombat,
                ()=>expeditionButton.EmitSignal(Button.SignalName.Pressed),()=>expedition,
                ()=>researchBuy.EmitSignal(Button.SignalName.Pressed),BuyFirstHeadquartersTier,VerifyFirstPanel,SafeExit);
            return;
        }
        if(oilActivityQa)
        {
            void BuyOilFixture(string id,SettlementTile tile)
            {
                if(!buildPanel.Visible)buildToggle.EmitSignal(Button.SignalName.Pressed);
                int category=4;
                if(id!=SettlementView.RoadBuildType)
                {
                    var definition=SettlementSession.Definition(id);
                    category=definition.IsGenerator?3:definition.IsExtraction?0:definition.IsManufacturing?2:1;
                }
                categoryChoice.Select(category);
                categoryChoice.EmitSignal(OptionButton.SignalName.ItemSelected,category);
                catalogButtons[id].EmitSignal(Button.SignalName.Pressed);
                world.InspectTile(tile);
                if(build.Disabled)throw new System.InvalidOperationException("Fixture build button disabled: "+id);
                build.EmitSignal(Button.SignalName.Pressed);
            }
            void SelectOilRecipe(ExtractionBuilding site,string recipe,ProductionMode mode,long quantity)
            {
                CloseConstruction();
                world.InspectTile(site.Tile);
                int index=System.Array.FindIndex(recipeOptions.ToArray(),option=>option.Id==recipe);
                if(index<0)throw new System.InvalidOperationException("Recipe unavailable: "+recipe);
                recipeChoice.Select(index);
                recipeChoice.EmitSignal(OptionButton.SignalName.ItemSelected,index);
                productionChoice.Select((int)mode);
                productionChoice.EmitSignal(OptionButton.SignalName.ItemSelected,(int)mode);
                productionUnits.Value=quantity;
                applyProduction.EmitSignal(Button.SignalName.Pressed);
            }
            RunOilActivityQa(world,session,BuyOilFixture,CloseConstruction,
                tile=>world.InspectTile(tile),()=>center.Visible?stats.Text:"",SelectOilRecipe);
            return;
        }
        // Separate-process native QA uses a unique disposable file, never the
        // ordinary civilization. It drives the real entry/return/exit handlers.
        if(qaMode!=null)
        {
            QaTrace("qa-controls-ready");
            void Require(bool ok,string message)
            {
                if(!ok) throw new System.InvalidOperationException("Persistence QA: "+message);
            }
            try
            {
                // All isolated process QA files are seeded by the current
                // game entry. Assert policy survives normal restart, backup
                // recovery and forced termination, not just in-memory smoke.
                Require(session.Territories.PolicyVersion==TerritoryLedger.ExpandedWorldVersion &&
                    session.Territories.Seed==1000 && session.Region.MaximumPlotCount==25 &&
                    world.IsReady && world.RenderedGroundPlots==25 && world.RenderedBiomeSurfaces==25 &&
                    world.RenderedDeposits==30 && world.RenderedOwnedPlots==1,
                    "expanded world entry and restoration");
                GD.Print("TOWER_PERSISTENCE_EXPANDED_WORLD_OK mode="+qaMode);
                if(qaMode is "seed" or "crash-seed")
                {
                    Require(!session.ManagementLocked && session.Experience==0 && session.StagedIndustrialUnlocks,"fresh staged settlement");
                    Require(session.Gems==0 && session.Keys==0 && session.Territories.Plots.Count==24 &&
                        session.Territories.Plots.All(p=>session.Territories.Reveal(p.Plot)==null),
                        "fresh expanded world grants no resources or discoveries");
                    categoryChoice.Select(0);PopulateCategory(0);
                    Require(catalogButtons["copper-mine"].Text.Contains("HQ 2") &&
                        catalogButtons["copper-mine"].TooltipText.Contains("HQ 2"),"locked catalog indicator");
                    catalogButtons["copper-mine"].EmitSignal(Button.SignalName.Pressed);
                    Require(build.Disabled && buildStatus.Text.Contains("HQ 2"),"locked without tile selection");
                    world.InspectTile(new(4,12));
                    string lockedFingerprint=session.Fingerprint();
                    build.EmitSignal(Button.SignalName.Pressed);
                    Require(build.Disabled && !session.Buildings.Any(b=>b.TypeId=="copper-mine") &&
                        session.Fingerprint()==lockedFingerprint,"locked build cannot spend");
                    world.SelectBuildType(null);
                    world.SelectBuildType("lumber");world.InspectTile(new(4,3));
                    Require(world.BuildSelected()==BuildResult.Allowed,"build lumber");
                    world.SelectBuildType("quarry");world.InspectTile(new(13,3));
                    Require(world.BuildSelected()==BuildResult.Allowed,"build quarry");
                    QaTrace("seed-expedition-entry");
                    expeditionButton.EmitSignal(Button.SignalName.Pressed);
                    Require(expedition!=null,"open actual expedition");
                    QaTrace("seed-expedition-ready");
                    var seeded=expedition!;
                    QaTrace("seed-place-commander-start");
                    Require(seeded.PlaceTower(new BattlefieldPoint(2000,4500),StarterCommander.Id)==TowerPlacementResult.Allowed,"deploy commander");
                    QaTrace("seed-place-commander-complete");
                    Require(seeded.PlaceTower(new BattlefieldPoint(4000,1500))==TowerPlacementResult.Allowed,"deploy ordinary tower");
                    QaTrace("seed-place-tower-complete");
                    if(qaMode=="crash-seed")
                    {
                        seeded.SetAutoControl(true);
                        Require(seeded.StartWave(),"start automatic wave");
                        for(int tick=0;tick<1000 && seeded.Run.CompletedEncounters==0;tick++)
                            seeded.AdvancePreview(System.TimeSpan.FromMilliseconds(100));
                        Require(seeded.Run.CompletedEncounters==1 && seeded.Run.EncounterTick==0 && seeded.Run.Phase==ExpeditionPhase.Active,"exact automatic checkpoint");
                        Require(session.Experience==5 && session.Inventory.Get("gold").Quantity==20,"banked checkpoint");
                        seeded.AdvancePreview(System.TimeSpan.FromMilliseconds(1375));
                        Require(seeded.Run.EncounterTick==13,"unsaved in-progress ticks");
                        // Freeze without invoking safe exit. Godot's log may
                        // remain buffered until exit, so signal through a dedicated
                        // CreateNew, flushed file in the isolated runner directory.
                        GetTree().Paused=true;
                        string? readyPath=System.Environment.GetEnvironmentVariable("TOWER_QA_CRASH_READY");
                        Require(!string.IsNullOrEmpty(readyPath) && System.IO.Path.IsPathFullyQualified(readyPath) &&
                            System.IO.Path.GetFileName(readyPath)=="tower-crash-"+qaId+".ready","valid isolated readiness path");
                        using(var ready=new System.IO.FileStream(readyPath!,System.IO.FileMode.CreateNew,System.IO.FileAccess.Write,System.IO.FileShare.Read))
                        {
                            ready.Write(System.Text.Encoding.ASCII.GetBytes(qaId!));
                            ready.Flush(flushToDisk:true);
                        }
                        GD.Print("TOWER_PERSISTENCE_CRASH_READY");
                        return;
                    }
                    Require(seeded.StartWave(),"start first wave");
                    QaTrace("seed-first-wave-start");
                    seeded.AdvancePreview(System.TimeSpan.FromSeconds(30));
                    QaTrace("seed-first-wave-complete");
                    Require(session.Experience==5 && session.Inventory.Get("gold").Quantity==20,"bank first completed wave");
                    Require(seeded.StartWave(),"start second wave");
                    QaTrace("seed-second-wave-start");
                    seeded.AdvancePreview(System.TimeSpan.FromMilliseconds(1375));
                    QaTrace("seed-second-wave-checkpoint");
                    Require(seeded.Run.EncounterTick==13 && seeded.Run.Phase==ExpeditionPhase.Active,"mid-wave checkpoint");
                    seeded.SetAutoControl(true);
                    QaTrace("seed-save-exit-start");
                    seeded.ActivateSaveExitControl();
                    QaTrace("seed-save-exit-requested");
                    return;
                }
                // Continue the real seed/resume/recover file. It has earned
                // two ordinary L1 waves, not a granted HQ or any victory.
                if(qaMode=="uplands-seed")
                {
                    Require(!recovered && !session.ManagementLocked && session.HighestStarterVictory==0 &&
                        session.HighestExpeditionVictory(2)==0 && session.Experience==10 &&
                        session.Inventory.Get("gold").Quantity==40,"uplands earned returned baseline");
                    for(int branch=0;branch<2;branch++)
                    {
                        for(int sec=0;sec<30;sec++)world.AdvanceIndustrialSecond();
                        Require(session.TryResearchStarter(branch)==UpgradeResult.Allowed,"uplands paid starter research");
                    }
                    for(int sec=0;sec<30;sec++)world.AdvanceIndustrialSecond();
                    Require(session.TryUpgradeHeadquarters()==UpgradeResult.Allowed && session.HeadquartersLevel==2,"uplands paid HQ2");
                    foreach(var attribute in new[]{HeadquartersAttribute.MaximumHealth,HeadquartersAttribute.Regeneration,
                        HeadquartersAttribute.TowerDamage,HeadquartersAttribute.TowerAttackSpeed,
                        HeadquartersAttribute.ResourceYield,HeadquartersAttribute.EnemyCoins})
                    {
                        for(int sec=0;sec<30;sec++)world.AdvanceIndustrialSecond();
                        Require(session.TryUpgradeCombat(attribute)==UpgradeResult.Allowed,"uplands paid combat upgrade");
                    }
                    RefreshStock();RefreshProgress();
                    expeditionTier.Select(5);RefreshExpeditionAccess();
                    Require(!expeditionButton.Disabled && session.HighestStarterVictory==0,"uplands independent native entry");
                    expeditionButton.EmitSignal(Button.SignalName.Pressed);
                    var uplandsSeed=expedition??throw new System.InvalidOperationException("Uplands seed entry refused.");
                    uplandsSeed.SetAutoControl(false);
                    Require(uplandsSeed.ExpeditionIdentityText=="Expedition L2T1" &&
                        uplandsSeed.Run.Plan.ContentVersion==ExpeditionCatalog.LevelTwoVersion &&
                        uplandsSeed.PlaceTower(new(4500,9000),StarterCommander.Id)==TowerPlacementResult.Allowed,"uplands commander and identity");
                    foreach(var site in new BattlefieldPoint[]{new(2000,9000),new(4500,6500),new(7500,5500),new(8000,2500)})
                        Require(uplandsSeed.PlaceTower(site)==TowerPlacementResult.Allowed,"uplands paid tower");
                    Require(uplandsSeed.StartWave(),"uplands first wave");
                    uplandsSeed.AdvancePreview(System.TimeSpan.FromSeconds(100));
                    Require(uplandsSeed.Run.CompletedEncounters==1 && session.Experience==25 &&
                        session.Inventory.Get("gold").Quantity==41 && !session.SyncExpeditionRewards(),"uplands first bank exact");
                    Require(uplandsSeed.StartWave(),"uplands second wave");
                    // At tick 13 the opening scout may already be dead, while the
                    // second scout is not scheduled until tick 14. Checkpoint the
                    // first spawn instead, retaining a 75 ms fractional tick.
                    long uplandsTicks=uplandsSeed.AdvancePreview(System.TimeSpan.FromMilliseconds(175));
                    GD.Print($"TOWER_UPLANDS_CHECKPOINT ticks={uplandsTicks} cursor={uplandsSeed.Run.EncounterTick} phase={uplandsSeed.Run.Phase} spawned={uplandsSeed.Run.Spawned} live={uplandsSeed.Run.ActiveEnemies.Count} rendered={uplandsSeed.RenderedEnemies} towers={uplandsSeed.RenderedTowers}");
                    Require(uplandsTicks==1 && uplandsSeed.Run.EncounterTick==1 && uplandsSeed.Run.Phase==ExpeditionPhase.Active &&
                        uplandsSeed.Run.Spawned==1 && uplandsSeed.Run.ActiveEnemies.Count==1 &&
                        uplandsSeed.Run.ActiveEnemies[0] is {Id:5,TypeId:"scout",Distance:350} &&
                        uplandsSeed.RenderedEnemies==1 && uplandsSeed.RenderedTowers==5,"uplands active checkpoint");
                    uplandsSeed.SetAutoControl(true);
                    uplandsSeed.ActivateSaveExitControl();return;
                }
                if(qaMode=="uplands-resume")
                {
                    Require(!recovered && offlineReport is {ElapsedSeconds:>0} && session.HeadquartersLevel==2 &&
                        session.HighestStarterVictory==0 && session.HighestExpeditionVictory(2)==0,"uplands restart independent progress");
                    var uplandsResume=expedition??throw new System.InvalidOperationException("Uplands restored battlefield missing.");
                    Require(expeditionTier.Selected==5 && uplandsResume.ExpeditionIdentityText=="Expedition L2T1" &&
                        session.OwnedExpeditionLevel==2 && session.OwnedExpeditionTier==1 &&
                        uplandsResume.Run.Plan.ContentVersion==ExpeditionCatalog.LevelTwoVersion &&
                        uplandsResume.Run.CompletedEncounters==1 && uplandsResume.Run.EncounterTick==1 &&
                        uplandsResume.Run.Spawned==1 && uplandsResume.Run.ActiveEnemies.Count==1 &&
                        uplandsResume.Run.ActiveEnemies[0] is {Id:5,TypeId:"scout",Distance:350} &&
                        uplandsResume.Run.Speed==0 && uplandsResume.Run.Phase==ExpeditionPhase.Active &&
                        uplandsResume.Run.Auto && autoPreference && uplandsResume.RenderedTowers==5 &&
                        uplandsResume.RenderedEnemies==uplandsResume.Run.ActiveEnemies.Count &&
                        uplandsResume.RenderedEnemies>0 && !world.WorldInteractionEnabled,"uplands exact paused native restore");
                    Require(session.Experience==25 && session.Inventory.Get("gold").Quantity==41 &&
                        !session.SyncExpeditionRewards() && uplandsResume.AdvancePreview(System.TimeSpan.FromSeconds(1))==0,
                        "uplands frozen checkpoint no duplicated bank");
                    uplandsResume.SetAutoControl(false);uplandsResume.SetSpeed(1);
                    Require(uplandsResume.AdvancePreview(System.TimeSpan.FromMilliseconds(25))==1 &&
                        uplandsResume.Run.EncounterTick==2,"uplands fractional tick restored across process");
                    uplandsResume.AdvancePreview(System.TimeSpan.FromSeconds(100));
                    Require(uplandsResume.Run.CompletedEncounters==2 && session.Experience==30 &&
                        session.Inventory.Get("gold").Quantity==62,"uplands resumed bank exact");
                    uplandsResume.ActivateReturnControl();uplandsResume.ConfirmWithdrawalControl();
                    Require(uplandsResume.ResultsVisible && uplandsResume.ResultsSubtitle.Contains("L2T1"),"uplands restored withdrawal identity");
                    uplandsResume.ActivateReturnControl();
                    Require(!session.ManagementLocked && expedition==null && world.WorldInteractionEnabled &&
                        session.HighestExpeditionVictory(2)==0 && session.HighestStarterVictory==0 &&
                        session.Keys==0 && session.Gems==0,"uplands restored return without victory grants");
                    SafeExit();return;
                }
                if(qaMode=="uplands-recover")
                {
                    Require(recovered && !session.ManagementLocked && expedition==null && session.HeadquartersLevel==2 &&
                        session.Experience==30 && session.Inventory.Get("gold").Quantity==62 &&
                        session.HighestStarterVictory==0 && session.HighestExpeditionVictory(2)==0 &&
                        session.Keys==0 && session.Gems==0 && !autoPreference,"uplands backup preserves returned bank and HQ");
                    expeditionTier.Select(5);RefreshExpeditionAccess();
                    Require(!expeditionButton.Disabled,"uplands backup replay available");
                    expeditionTier.Select(6);RefreshExpeditionAccess();
                    Require(expeditionButton.Disabled && expeditionAccess.Text.Contains("L2T1"),"uplands backup next tier still locked");
                    SafeExit();return;
                }
                if(qaMode=="crash-resume")
                {
                    Require(!recovered && offlineReport?.ElapsedSeconds==28800 && session.StagedIndustrialUnlocks,"crash offline elapsed and policy");
                    Require(expedition!=null && session.ManagementLocked,"crash restored owned expedition");
                    var crashRun=expedition!;
                    Require(crashRun.Run.CompletedEncounters==1 && crashRun.Run.EncounterTick==0 && crashRun.Run.Speed==0 && crashRun.Run.Auto,"crash recovered last wave boundary not unsaved ticks");
                    Require(session.Experience==5 && session.Inventory.Get("gold").Quantity==20 && !session.SyncExpeditionRewards(),"crash bank restored exactly once");
                    Require(crashRun.RenderedTowers==2 && crashRun.RenderedEnemies==0,"crash checkpoint visuals");
                    Require(autoPreference,"auto preference persisted independently after crash");
                    crashRun.SetAutoControl(false);crashRun.SetSpeed(1);
                    crashRun.AdvancePreview(System.TimeSpan.FromSeconds(30));
                    Require(session.Experience==10 && session.Inventory.Get("gold").Quantity==40,"crash resumed wave bank once");
                    crashRun.ActivateReturnControl();crashRun.ConfirmWithdrawalControl();crashRun.ActivateReturnControl();
                    Require(!session.ManagementLocked,"crash restored return");
                    SafeExit();return;
                }
                if(qaMode=="resume")
                {
                    Require(!recovered && offlineReport?.ElapsedSeconds==28800 && session.StagedIndustrialUnlocks,"exact offline catch-up and policy");
                    Require(session.Inventory.Get("wood").Quantity==12 && session.Inventory.Get("stone").Quantity==12,"offline stock caps");
                    Require(world.RenderedExtractionBuildings==2 && !world.WorldInteractionEnabled,"restored settlement visuals and lock");
                    Require(expedition!=null,"restored battlefield");
                    var restored=expedition!;
                    Require(restored.Run.EncounterTick==13 && restored.Run.Speed==0 && restored.Run.Phase==ExpeditionPhase.Active,"paused exact checkpoint");
                    Require(autoPreference && restored.Run.Auto,"auto preference and checkpoint survive restart");
                    restored.SetAutoControl(false);
                    Require(restored.RenderedTowers==2 && restored.RenderedEnemies==restored.Run.ActiveEnemies.Count,"restored battle visuals");
                    Require(session.Experience==5 && session.Inventory.Get("gold").Quantity==20 && !session.SyncExpeditionRewards(),"no repeated reward");
                    Require(restored.PlaceTower(new BattlefieldPoint(6000,4500),StarterCommander.Id)==TowerPlacementResult.CommanderAlreadyPlaced,"no second commander");
                    restored.SetSpeed(1);restored.AdvancePreview(System.TimeSpan.FromSeconds(30));
                    Require(session.Experience==10 && session.Inventory.Get("gold").Quantity==40,"resumed wave banks once");
                    restored.ActivateReturnControl();restored.ConfirmWithdrawalControl();restored.ActivateReturnControl();
                    Require(!session.ManagementLocked && expedition==null && world.WorldInteractionEnabled,"return restores settlement");
                    SafeExit();return;
                }
                Require(recovered && !session.ManagementLocked && session.StagedIndustrialUnlocks,"corrupt primary restored valid staged backup");
                Require(!autoPreference,"manual preference survives another restart independently of backup");
                Require(session.Experience==10 && session.Inventory.Get("gold").Quantity==40,"backup preserves banked progress");
                Require(world.RenderedExtractionBuildings==2,"backup restored buildings");
                SafeExit();return;
            }
            catch(System.Exception ex){GD.PushError(ex.Message);GetTree().Quit(1);return;}
        }
        if (smoke)
        {
            if(!OS.HasFeature("editor"))
            {
                var missing=new System.Collections.Generic.List<string>();
                int icons=LocalUiArtPack.CheckExportedIcons(missing);
                int deposits=world.CheckExportedDeposits(missing);
                if(missing.Count>0)
                {GD.PushError("Exported build is missing bundled art: "+string.Join(", ",missing));GetTree().Quit(1);return;}
                GD.Print($"TOWER_EXPORTED_ART_OK icons={icons} deposits={deposits}");
            }
            var optionalReliefKinds=new[]{("wood","Wood"),("copper","Copper")}.Where(k=>
                Godot.FileAccess.FileExists($"res://art/packs/{k.Item2}.towerpack")).ToArray();
            if(optionalReliefKinds.Length>0 &&
                !world.VerifyAdditionalBundledReliefs(optionalReliefKinds))
            {GD.PushError("Forest or copper relief present but not usable in the settlement.");GetTree().Quit(1);return;}
            if(!LocalUiArtPack.VerifyBundledFallback())
            {GD.PushError("A stale local art file displaced a bundled inventory or reward icon.");GetTree().Quit(1);return;}
            menuButton.EmitSignal(Button.SignalName.Pressed);
            if(expeditionEntry.Visible){GD.PushError("Expedition card covers the open settlement menu.");GetTree().Quit(1);return;}
            bool compareOk=menuPanel.Visible && compareDeposits.Visible==world.CanCompareBundledDeposits &&
                !compareDeposits.ButtonPressed && depositArtStatus.Text==string.Format(Tr("settlement.deposit_art_status"),
                    world.VisibleBundledDepositKindCount,SettlementView.PackagedDepositKindCount) &&
                world.VerifyDepositComparison(compareDeposits,depositArtStatus);
            menuButton.EmitSignal(Button.SignalName.Pressed);
            if(!expeditionEntry.Visible){GD.PushError("Expedition card did not return on close.");GetTree().Quit(1);return;}
            GD.Print("TOWER_SETTLEMENT_MENU_CLEAR_OK card_restored=true");
            if(!compareOk){GD.PushError("Deposit art menu comparison or save isolation failed.");GetTree().Quit(1);return;}
            var view=GetViewport();
            string beforeFocus=session.Fingerprint();
            bool focusOk=world.HandleWorldGamepad(JoyButton.Y) && world.WorldCursorActive &&
                world.HandleWorldGamepad(JoyButton.B) && !world.WorldCursorActive &&
                view.GuiGetFocusOwner()==buildToggle;
            buildToggle.EmitSignal(Button.SignalName.Pressed);
            focusOk &= buildPanel.Visible && view.GuiGetFocusOwner()==categoryChoice;
            var oldCard=catalogButtons["lumber"];
            oldCard.GrabFocus();
            oldCard.EmitSignal(Button.SignalName.Pressed);
            focusOk &= world.SelectedBuildType=="lumber";
            categoryChoice.Select(1);
            categoryChoice.EmitSignal(OptionButton.SignalName.ItemSelected,1);
            focusOk &= view.GuiGetFocusOwner()==cards.GetChild(0) && world.SelectedBuildType==null;
            buildToggle.EmitSignal(Button.SignalName.Pressed);
            focusOk &= !buildPanel.Visible && view.GuiGetFocusOwner()==buildToggle;
            categoryChoice.Select(0);PopulateCategory(0);

            inventoryButton.GrabFocus();
            inventoryButton.EmitSignal(Button.SignalName.Pressed);
            focusOk &= stockPanel.Visible && view.GuiGetFocusOwner()==pinControls["wood"];
            if(stockPanel.FindChild("MaterialSourcesButton",true,false) is not Button sourceTestEntry ||
                GetNodeOrNull<AcceptDialog>("MaterialSourcesDialog") is not AcceptDialog sourceTestGuide)
            {GD.PushError("Inventory lacks the material source guide.");GetTree().Quit(1);return;}
            string beforeSources=session.Fingerprint();
            sourceTestEntry.EmitSignal(Button.SignalName.Pressed);
            var sourcePicker=sourceTestGuide.FindChild("SourceMaterial",true,false) as OptionButton;
            var sourceText=sourceTestGuide.FindChild("SourceInformation",true,false) as Label;
            var sourceJump=sourceTestGuide.FindChild("ShowSourceOnMap",true,false) as Button;
            if(sourcePicker==null || sourceText==null || sourceJump==null ||
                !sourceTestGuide.Visible || sourcePicker.ItemCount!=15 || !sourceText.Text.Contains("Lumber") || !sourceJump.Disabled)
            {GD.PushError("Fresh material source and unavailable building state are wrong.");GetTree().Quit(1);return;}
            void SelectSource(string material)
            {
                sourcePicker.Select(Enumerable.Range(0,sourcePicker.ItemCount).Single(i=>sourcePicker.GetItemMetadata(i).AsString()==material));
                sourcePicker.EmitSignal(OptionButton.SignalName.ItemSelected,(long)sourcePicker.Selected);
            }
            SelectSource("gears");
            bool correctSources=sourceText.Text.Contains("Manufacturing Plant",System.StringComparison.OrdinalIgnoreCase) &&
                sourceText.Text.Contains("40 power") && sourceText.Text.Contains("Iron plate 1") && sourceJump.Disabled;
            SelectSource("gold");
            correctSources &= sourceText.Text.Contains("expedition waves",System.StringComparison.OrdinalIgnoreCase) &&
                !sourceJump.Visible && session.Fingerprint()==beforeSources;
            sourceTestGuide.Hide();
            if(!correctSources || view.GuiGetFocusOwner()!=sourceTestEntry)
            {GD.PushError("Gold, powered recipes, focus or source-guide read-only behavior failed.");GetTree().Quit(1);return;}
            // Existing focus test still expects the inventory button rather than a mouse-only path.

            inventoryButton.EmitSignal(Button.SignalName.Pressed);
            focusOk &= !stockPanel.Visible && view.GuiGetFocusOwner()==inventoryButton;

            view.GuiReleaseFocus();
            buildToggle.EmitSignal(Button.SignalName.Pressed);
            focusOk &= buildPanel.Visible && view.GuiGetFocusOwner()==null;
            buildToggle.EmitSignal(Button.SignalName.Pressed);
            focusOk &= !buildPanel.Visible && view.GuiGetFocusOwner()==null && session.Fingerprint()==beforeFocus;
            if(!focusOk){GD.PushError("Settlement panel navigation lost focus, selection, or world cursor state.");GetTree().Quit(1);return;}
            GD.Print("TOWER_SETTLEMENT_PANEL_FOCUS_OK build=true inventory=true category_rebuild=true world_cursor=true");
        }
        // A fresh play session must show the world rather than all detailed panels.
        // Exercise the real toggle handlers before the rest of the headless smoke.
        bool panelSwitching = true;
        if (smoke)
        {
            buildToggle.EmitSignal(Button.SignalName.Pressed);
            panelSwitching = buildPanel.Visible && !stockPanel.Visible;
            // Every category must retain the scroll boundary, a readable fixed
            // icon when available, and the full untruncated name in its tooltip.
            bool requireIcons=System.Environment.GetEnvironmentVariable("TOWER_P0_MODE")=="required" &&
                System.Environment.GetEnvironmentVariable("TOWER_EXPANSION_MODE")=="required";
            int[] expectedCards={6,3,5,3};
            for(int category=0;category<expectedCards.Length;category++)
            {
                categoryChoice.Select(category);PopulateCategory(category);
                panelSwitching &= catalogButtons.Count==expectedCards[category] &&
                    catalogButtons.Values.All(card=>!card.ExpandIcon && card.TextOverrunBehavior==TextServer.OverrunBehavior.TrimEllipsis &&
                        card.TooltipText.StartsWith(card.Text+"\n",System.StringComparison.Ordinal) &&
                        (card.Icon==null?!requireIcons:card.Icon.GetWidth()==24 && card.Icon.GetHeight()==24));
            }
            categoryChoice.Select(0);PopulateCategory(0);
            panelSwitching &= buildLayout.GetParent()==buildPanel && buildScroll.GetParent()==buildLayout &&
                categoryChoice.GetParent()==buildLayout && build.GetParent()==buildLayout &&
                buildColumn.GetParent()==buildScroll && buildScroll.FollowFocus && buildPanel.OffsetBottom<buildTogglePanel.OffsetTop;
            inventoryButton.EmitSignal(Button.SignalName.Pressed);
            if(resourceArt.Enabled || System.IO.Path.IsPathFullyQualified(OS.GetEnvironment("TOWER_RESOURCE_UI_QA_ROOT")))
            {
                bool artOk=resourceArtRows.Count==stockLabels.Count
                    && resourceArtSlots.Where(x=>x.Value.Texture!=null).Select(x=>x.Key).ToHashSet().SetEquals(ResourceIconQa.Expected);
                foreach(var pair in resourceArtRows)
                {
                    var slot=resourceArtSlots[pair.Key];
                    var row=pair.Value;
                    artOk &= slot.FocusMode==FocusModeEnum.None && slot.MouseFilter==MouseFilterEnum.Ignore
                        && slot.CustomMinimumSize==new Vector2(24,24) && row.GetChild(0)==slot
                        && row.GetChild(1) is Label materialName && materialName.Text==pinNames[pair.Key]
                        && row.GetChild(2)==stockLabels[pair.Key] && row.GetChild(3) is CheckButton;
                    artOk &= row.GetCombinedMinimumSize().X<=308;
                }
                if(!artOk)
                    GD.PushError("Private resource art changed inventory row text, input or size.");
                else
                    GD.Print("TOWER_PRIVATE_RESOURCE_UI_OK icons=15 processed_stone_candidate=true unchanged_labels_pins=true max_row_width=308");
                panelSwitching &= artOk;
            }
            panelSwitching = panelSwitching && stockPanel.Visible && !buildPanel.Visible && world.SelectedBuildType == null;
            inventoryButton.EmitSignal(Button.SignalName.Pressed);
        }
        if (smoke)
        {
            bool trackerArt=pinLabels["wood"].GetParent() is HBoxContainer woodRow &&
                woodRow.Visible && !pinLabels["copper"].GetParent<Control>().Visible &&
                (resourceArt.Find("wood") is not Texture2D art
                    ?woodRow.GetNodeOrNull<TextureRect>("MaterialArt")==null
                    :woodRow.GetNodeOrNull<TextureRect>("MaterialArt") is TextureRect icon &&
                     icon.Texture==art && icon.FocusMode==FocusModeEnum.None &&
                     icon.MouseFilter==MouseFilterEnum.Ignore && icon.CustomMinimumSize==new Vector2(16,16));
            pinControls["copper"].ButtonPressed=true;
            trackerArt &= pinLabels["copper"].GetParent<Control>().Visible;
            pinControls["copper"].ButtonPressed=false;
            trackerArt &= !pinLabels["copper"].GetParent<Control>().Visible;
            if(!trackerArt){GD.PushError("Tracked stock is missing compact, non-interactive resource art.");GetTree().Quit(1);return;}
            bool costArt=buildColumn.GetNodeOrNull<RichTextLabel>("BuildMaterialCost") is { ScrollActive:false, FitContent:true } &&
                hqMining.GetNodeOrNull<RichTextLabel>("MiningMaterialCost") is { ScrollActive:false, FitContent:true };
            var fixtureCost=new[]{new MaterialAmount("wood",2),new MaterialAmount("processed-stone",3),new MaterialAmount("copper",1)};
            var beforeReadouts=session.Fingerprint();
            SetCost(cost,fixtureCost,compareOwned:true);
            SetCost(hqMiningCost,fixtureCost);
            costArt &= cost.FocusMode==FocusModeEnum.None && hqMiningCost.FocusMode==FocusModeEnum.None &&
                cost.MouseFilter==MouseFilterEnum.Ignore && hqMiningCost.MouseFilter==MouseFilterEnum.Ignore &&
                cost.AccessibilityName==string.Format(Tr("settlement.owned_cost"),OwnedMaterialCost(fixtureCost)) &&
                hqMiningCost.AccessibilityName==MaterialCost(fixtureCost) &&
                cost.GetParsedText().Contains("Processed stone ") &&
                hqMiningCost.GetParsedText().Contains("Processed stone 3") &&
                session.Fingerprint()==beforeReadouts;
            var narrow=CostReadout("CostWidthProbe");
            AddChild(narrow);
            narrow.Size=new Vector2(176,0);
            SetCost(narrow,fixtureCost,compareOwned:true);
            int narrowLineCount=narrow.GetLineCount();
            narrow.Size=new Vector2(640,0);
            costArt &= narrowLineCount>1 && narrow.GetLineCount()==1;
            narrow.QueueFree();
            SetCost(cost,[]);
            RefreshHeadquarters();
            costArt &= !cost.Visible && cost.GetParsedText().Length==0;
            if(!costArt){GD.PushError("Construction and HQ mining cost art changed text, focus or layout.");GetTree().Quit(1);return;}
            GD.Print("TOWER_TRACKED_AND_COST_ART_OK two_cost_panels=true narrow_wrap=true noninteractive=true");
        }
        bool cleanHud = panelSwitching && !center.Visible && !stockPanel.Visible && !buildPanel.Visible && !menuPanel.Visible &&
            inventoryButton.GetParent() == hudButtons && buildToggle.GetParent() == buildTogglePanel &&
            stockRows.GetParent()==stockScroll && stockScroll.GetParent()==stockPanel && stockScroll.FollowFocus &&
            stockPanel.OffsetBottom-stockPanel.OffsetTop>=100 &&
            !eventIndicator.Visible && eventIndicator.Text.Length==0 &&
            tracked.GetChildCount() == 15 && pinRows["wood"].Visible && !pinRows["copper"].Visible &&
            catalogButtons.Count == 6 && !catalogButtons["lumber"].Disabled && !upgradeOverview.Visible;


        // Smoke exercises a disposable in-memory preview; it never writes saves or grants resources.
        if (smoke)
        {
            var random = new Tower.Core.DeterministicRandom(0);
            string beforeTerritory=session.Fingerprint();
            world.InspectTile(new(16,5));
            bool territoryUiOk=center.Visible && territoryInfo.Visible && territoryBuy.Visible && territoryBuy.Disabled &&
                territoryInfo.Text.Contains("Gems 1") && !territoryInfo.Text.Contains("Richness") &&
                world.RenderedOwnedPlots==1 && world.SelectedTerritory?.Plot==new SettlementTile(1,0);
            territoryBuy.EmitSignal(Button.SignalName.Pressed);
            territoryDialog.EmitSignal(ConfirmationDialog.SignalName.Confirmed);
            territoryUiOk &= !territoryDialog.Visible && session.Fingerprint()==beforeTerritory &&
                world.PurchaseSelectedTerritory(new(-1,0),true)==TerritoryPurchaseStatus.UnknownPlot;
            world.InspectTile(new(16,16));
            territoryUiOk &= territoryInfo.Text.Contains("L1T1") && territoryInfo.Text.Contains("adjacent");
            world.ClearInspection();center.Visible=false;RefreshManagement();
            territoryUiOk &= !territoryInfo.Visible && !territoryBuy.Visible && world.RenderedOwnedPlots==1;
            if(!territoryUiOk){GD.PushError("Territory inspection and purchase guard smoke failed.");GetTree().Quit(1);return;}
            GD.Print("TOWER_TERRITORY_UI_GUARDS_OK");
            world.ResetCamera();
            if(!world.HandleWorldGamepad(JoyButton.Y) || !world.WorldCursorActive ||
                !world.HandleWorldGamepad(JoyButton.A) || world.SelectedTile!=new SettlementTile(8,8) ||
                !world.HandleWorldGamepad(JoyButton.B) || world.WorldCursorActive)
            {
                GD.PushError("Settlement gamepad world reticle smoke failed.");GetTree().Quit(1);return;
            }
            int initialVegetation=world.RenderedVegetation;
            var beforeBuildFeedback=session.Fingerprint();
            var unownedBuildSite=new SettlementTile(16,16);
            var rockBuildSite=(from z in Enumerable.Range(0,StartingRegion.PlotSize)
                from x in Enumerable.Range(0,StartingRegion.PlotSize)
                let tile=new SettlementTile(x,z)
                where session.Region.TerrainAt(tile)==SettlementTerrain.Rock
                select tile).First();
            foreach(string type in new[]{SettlementView.RoadBuildType,"lumber"})
            {
                world.SelectBuildType(type);
                world.InspectTile(new(1,5));
                bool exact=build.Disabled && buildStatus.Text==Tr("settlement.vegetation") &&
                    !clear.Disabled && clear.Visible;
                world.InspectTile(unownedBuildSite);
                exact &= build.Disabled && buildStatus.Text==Tr("settlement.unowned") && !clear.Visible;
                world.InspectTile(new(3,3));
                exact &= build.Disabled && buildStatus.Text==Tr("settlement.deposit");
                world.InspectTile(rockBuildSite);
                exact &= build.Disabled && buildStatus.Text=="Rock blocks construction here.";
                if(!exact || session.Fingerprint()!=beforeBuildFeedback)
                {
                    GD.PushError($"Construction feedback did not explain vegetation, ownership, protected deposits and rock for {type}.");
                    GetTree().Quit(1);return;
                }
            }
            world.SelectBuildType(SettlementView.RoadBuildType);
            world.InspectTile(new(1,5));
            if(!world.IsClearingHintAmber())
            {GD.PushError("Road preview treated clearable vegetation as a permanently blocked tile.");GetTree().Quit(1);return;}
            world.SelectBuildType(null);
            GD.Print("TOWER_BUILD_SITE_FEEDBACK_OK modes=road,facility terrain=vegetation,unowned,deposit,rock save_unchanged=true");
            bool inspection = world.InspectTile(new(1, 5)) == Tower.Core.PlacementResult.NeedsClearing &&
                !clear.Disabled && world.ClearSelectedVegetation() && clear.Disabled &&
                world.InspectTile(new(1, 5)) == Tower.Core.PlacementResult.Allowed &&
                world.RenderedVegetation==initialVegetation-1 && world.VerifyVegetationArtFit();
            world.SelectBuildType(SettlementView.RoadBuildType);
            world.InspectTile(new(1,5));
            var clearedRoadStatus=session.CheckRoad(new(1,5));
            string expectedClearedStatus=clearedRoadStatus switch
            {
                BuildResult.Allowed=>Tr("settlement.build_ready"),
                BuildResult.StartingAccess=>Tr("settlement.reserve_start"),
                BuildResult.InsufficientMaterials=>Tr("settlement.build_unaffordable"),
                _=>""
            };
            if(expectedClearedStatus.Length==0 || buildStatus.Text!=expectedClearedStatus ||
                build.Disabled!=(clearedRoadStatus!=BuildResult.Allowed) || clear.Visible)
            {GD.PushError($"Cleared road tile has stale feedback: {clearedRoadStatus} {buildStatus.Text}.");GetTree().Quit(1);return;}
            world.SelectBuildType(null);
            world.SetFootprint(true);
            bool rotation = world.InspectTile(new(6, 7)) == Tower.Core.PlacementResult.Occupied;
            world.RotateFootprint();
            rotation = rotation && world.InspectTile(new(6, 7)) == Tower.Core.PlacementResult.Allowed;
            world.SetFootprint(false);
            if(!world.VerifyLandmarkTierMapping())
            {GD.PushError("Headquarters landmark tier or fallback failed.");GetTree().Quit(1);return;}
            if(!world.VerifyLandmarkInput(id=>id switch
            {
                "hq"=>hqTabs.Visible && hqTabs.GetTabCount()==2,
                "tower-research"=>researchBranch.Visible && researchBuy.Visible,
                "commanders"=>commanderInfo.Visible && commanderAssign.Visible,
                _=>false
            }))
            {GD.PushError("Landmark input or management panel failed.");GetTree().Quit(1);return;}
            bool centers = world.InspectTile(StartingRegion.TowerResearchOrigin) == PlacementResult.Occupied && management.Text == "Tower Research Center";
            string beforeResearchPeek=session.Fingerprint();
            if(column.GetNodeOrNull<RichTextLabel>("ResearchCost") is not {Visible:true} startingResearchCost ||
                !startingResearchCost.AccessibilityName.Contains("Gold 0/10",System.StringComparison.Ordinal) ||
                !researchBranch.GetItemText(0).Contains("Needs materials",System.StringComparison.Ordinal) ||
                !researchBranch.GetItemText(5).Contains("Needs materials",System.StringComparison.Ordinal) ||
                !researchBuy.Disabled || !researchRecipe.Text.Contains("Earn gold",System.StringComparison.Ordinal))
            { GD.PushError("Fresh tower research does not show owned/required stock and six unlock states.");GetTree().Quit(1);return; }
            researchBuy.EmitSignal(Button.SignalName.Pressed);
            if(session.Fingerprint()!=beforeResearchPeek)
            { GD.PushError("Unavailable tower research spent stock or changed progress.");GetTree().Quit(1);return; }
            centers = centers && world.InspectTile(StartingRegion.CommandersOrigin) == PlacementResult.Occupied && management.Text == "Commanders Center";
            var outsideDeposit=session.Region.PreviewDeposits.First(d=>!session.Region.OwnsTile(d.Tile));
            world.InspectTile(outsideDeposit.Tile);
            bool hiddenDepositDetails=resourceGroup.Visible && !resourceDetail.Visible && resourceDetail.Text.Length==0;
            world.InspectTile(new(3, 3));
            if(!hiddenDepositDetails || !resourceGroup.Visible || !resourceDetail.Visible ||
                !resourceDetail.Text.Contains("Deposit productivity: 100%") ||
                !resourceDetail.Text.Contains("Lumber") || resourceIcon.Visible!=(resourceArt.Find("wood")!=null))
            { GD.PushError("Deposit inspection cues or the unowned information guard failed.");GetTree().Quit(1);return; }
            GD.Print("TOWER_DEPOSIT_INSPECTION_UI_OK owned_details=true hidden_outside=true existing_resource_icon=true");
            bool volumeDisclosed=false;
            void ObserveVolume(SettlementTile tile,PlacementResult _)
            {
                if(world.SelectedDeposit.HasValue && !session.Region.OwnsTile(tile))
                    volumeDisclosed|=resourceDetail.Visible || resourceDetail.Text.Length!=0;
            }
            world.TileSelected+=ObserveVolume;
            bool oldComparison=world.ComparingBundledDeposits;
            bool volumePicked;
            try
            {
                if(world.CanCompareBundledDeposits)world.SetBundledDepositComparison(true);
                volumePicked=session.Region.PreviewDeposits.Where(d=>d.ResourceId is "wood" or "copper")
                    .All(world.VerifyVolumeDepositTarget);
            }
            finally
            {
                world.TileSelected-=ObserveVolume;
                world.SetBundledDepositComparison(oldComparison);
                RefreshDepositArtStatus();
            }
            if(!volumePicked || volumeDisclosed)
            {GD.PushError("Volumetric deposit picking or privacy failed.");GetTree().Quit(1);return;}

            if(!world.VerifyBundledDepositReuse())
            {GD.PushError("A new settlement rebuilt the shipped deposit art.");GetTree().Quit(1);return;}
            if(!SettlementView.VerifyTransparentDepositTarget())
            {GD.PushError("A transparent deposit cutout intercepted the ray.");GetTree().Quit(1);return;}
            if(SettlementView.DepositTargetWitnesses.All(witness=>world.HasVisibleRelief(
                session.Region.PreviewDeposits.First(d=>d.ResourceId==witness.Resource).Tile)))
            {
                int distantChecked=0;
                foreach(var (materialId,point) in SettlementView.DepositTargetWitnesses)
                {
                    var bundled=session.Region.PreviewDeposits.First(d=>d.ResourceId==materialId);
                    bool disclosed=false;
                    void Observe(SettlementTile tile,PlacementResult _)
                    {
                        if(world.SelectedDeposit.HasValue && !session.Region.OwnsTile(tile))
                            disclosed|=resourceDetail.Visible || resourceDetail.Text.Length!=0;
                    }
                    world.TileSelected+=Observe;
                    bool targets=world.VerifyBundledDepositTarget(bundled,point);
                    var distant=session.Region.PreviewDeposits.FirstOrDefault(d=>d.ResourceId==materialId&&!session.Region.OwnsTile(d.Tile));
                    if(distant.ResourceId!=null)
                    {
                        targets&=world.VerifyBundledDepositTarget(distant,point);
                        distantChecked++;
                    }
                    world.TileSelected-=Observe;
                    if(!targets||disclosed)
                    {GD.PushError("Bundled deposit surface targeting smoke failed.");GetTree().Quit(1);return;}
                }
                if(distantChecked==0)
                {GD.PushError("No unowned deposit targeting witness.");GetTree().Quit(1);return;}
                GD.Print($"TOWER_BUNDLED_DEPOSIT_TARGETING_OK kinds=4 unowned={distantChecked} zooms=2 mouse=true controller=true build_grid=true");
            }

            var inspectionResources=world.SharedVisualResourceCounts;
            for(int repeat=0;repeat<8;repeat++)
            {
                world.InspectTile(StartingRegion.HeadquartersOrigin);
                world.InspectTile(new(1,5));
                world.InspectTile(new(3,3));
            }
            if(world.SharedVisualResourceCounts!=inspectionResources ||
                world.RenderedVegetation!=initialVegetation-1)
            {
                GD.PushError("Settlement repeated selection resource reuse or vegetation isolation failed.");
                GetTree().Quit(1);return;
            }
            if (!cleanHud || title.Text != "THE TOWER" || exit.Text != "Exit" ||
                detail.Text != "Development build · Starting settlement" ||
                explanation.Text != "Build extraction facilities and a workshop." || !world.IsReady || world.RenderedDeposits != 14 || world.RenderedManagementBuildings != 3 || session.Inventory.Get("wood").Quantity != 4 || english == null || !inspection || !rotation || !centers ||
                resource.Text != "Wood deposit" || !clear.Disabled ||
                instructions.Text != "WASD / arrows / middle drag: pan · Wheel: zoom" ||
                reset.Text != "Reset camera" ||
                random.NextUInt64() != 0xE220A8397B1DCDAFUL ||
                Tower.Core.PrototypeContent.LoadEmbedded().ContentVersion != "bootstrap-v1" ||
                diagnostics.Text != "Export local diagnostic report" ||
                privacy.Text != "Includes game progress and performance only. Local report replaces the previous one." ||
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
            world.SelectBuildType("lumber");
            world.InspectTile(new(4, 3));
            bool built = !build.Disabled && world.BuildSelected() == BuildResult.Allowed &&
                world.RenderedExtractionBuildings == 1 && session.Inventory.Get("wood").Quantity == 2 &&
                stockLabels["wood"].Text == "2 / 12" && build.Disabled;
            world.AdvanceIndustrialSecond();
            world.AdvanceIndustrialSecond();
            if (!built || session.Inventory.Get("wood").Quantity != 3 || stockLabels["wood"].Text != "3 / 12")
            {
                GD.PushError("Settlement construction or automatic inventory refresh failed.");
                GetTree().Quit(1);
                return;
            }
            world.SelectBuildType(null);
            var moveOrigin=new SettlementTile(4,3);
            var validLumberDestination=new SettlementTile(3,4);
            var lumberId=world.SelectedBuilding!.Id;
            var moveBefore=session.Fingerprint();
            move.EmitSignal(Button.SignalName.Pressed);
            bool movePreview=world.MovingBuildingId==lumberId && cancelMove.Visible;
            world.InspectTile(new(8,6));
            movePreview &= move.Disabled && management.Text.Contains("Moving: Lumber") &&
                stats.Text=="Select a tile next to the matching deposit";
            world.InspectTile(new(7,7));
            movePreview &= move.Disabled && stats.Text=="Occupied building footprint";
            world.InspectTile(new(16,4));
            movePreview &= move.Disabled && stats.Text=="Unowned land";
            world.InspectTile(new(3,3));
            movePreview &= move.Disabled && stats.Text=="Protected resource deposit";
            cancelMove.EmitSignal(Button.SignalName.Pressed);
            movePreview &= !world.IsMoving && world.SelectedTile==moveOrigin &&
                world.SelectedBuilding?.Id==lumberId && !cancelMove.Visible &&
                session.Fingerprint()==moveBefore;
            if(!movePreview){GD.PushError("Relocation preview loses the source or does not explain and recover from rejected destinations.");GetTree().Quit(1);return;}
            move.EmitSignal(Button.SignalName.Pressed);
            world.InspectTile(validLumberDestination);
            bool moved = !move.Disabled && stats.Text.Contains("Valid destination") && session.Fingerprint()==moveBefore;
            move.EmitSignal(Button.SignalName.Pressed);
            moved &= !world.IsMoving && session.BuildingAt(moveOrigin)==null &&
                session.BuildingAt(validLumberDestination) is {LifetimeOutput:1} movedLumber &&
                movedLumber.Id==lumberId;
            GD.Print("TOWER_RELOCATION_FEEDBACK_OK ordinary=true cancel_restores_selection=true rejected=4");
            var testBuilding = world.SelectedBuilding!;
            bool guarded = !world.DemolishSelected(testBuilding.Id);
            world.SelectBuildType("quarry");
            world.InspectTile(new(13,3));
            bool quarryBuilt = world.BuildSelected() == BuildResult.Allowed;
            world.AdvanceIndustrialSecond();
            world.AdvanceIndustrialSecond();
            world.SelectBuildType(null);
            world.InspectTile(new(3,4));
            bool removed = guarded && quarryBuilt && world.DemolishSelected(testBuilding.Id) &&
                world.RenderedExtractionBuildings == 1 && session.Inventory.Get("wood").Quantity == 3;
            if (!moved || !removed)
            {
                GD.PushError("Settlement relocation or demolition failed.");
                GetTree().Quit(1);
                return;
            }
            // Fresh session has no facilities prebuilt; use the live view to construct a workshop.
            world.SelectBuildType("lumber");
            world.InspectTile(new(4,3));
            var rebuildResources=world.SharedVisualResourceCounts;
            bool restored = world.BuildSelected() == BuildResult.Allowed &&
                world.SharedVisualResourceCounts==rebuildResources &&
                world.RenderedExtractionBuildings==2;
            for (int i = 0; i < 4; i++) world.AdvanceIndustrialSecond();
            world.SelectBuildType("workshop");
            world.InspectTile(new(6,5));
            bool workshopBuilt = world.BuildSelected() == BuildResult.Allowed;
            for (int i = 0; i < 12; i++) world.AdvanceIndustrialSecond();
            if (!restored || !workshopBuilt || session.Inventory.Get("plank").Quantity < 1 ||
                session.BuildingAt(new(6,5))?.LifetimeOutput < 1 ||
                !activeRecipeReadout.Visible ||
                !activeRecipeReadout.GetParsedText().Contains("plank", System.StringComparison.OrdinalIgnoreCase))
            {
                GD.PushError("Settlement manufacturing smoke failed.");
                GetTree().Quit(1);
                return;
            }
            long smokeWorkshop = session.BuildingAt(new(6,5))!.Id;
            string beforeSourceJump=session.Fingerprint();
            float sourceZoom=world.CameraZoom;
            inventoryButton.EmitSignal(Button.SignalName.Pressed);
            sourceEntry.EmitSignal(Button.SignalName.Pressed);
            sourceMaterial.Select(Enumerable.Range(0,sourceMaterial.ItemCount).Single(i=>sourceMaterial.GetItemMetadata(i).AsString()=="plank"));
            sourceMaterial.EmitSignal(OptionButton.SignalName.ItemSelected,(long)sourceMaterial.Selected);
            bool workshopSource=sourceGuide.Visible && !showSource.Disabled &&
                sourceInformation.Text.Contains("Wood 2 → Plank 1") && sourceInformation.Text.Contains("1 configured");
            showSource.EmitSignal(Button.SignalName.Pressed);
            if(!workshopSource || sourceGuide.Visible || stockPanel.Visible || world.SelectedBuilding?.Id!=smokeWorkshop ||
                world.CameraZoom!=sourceZoom || session.Fingerprint()!=beforeSourceJump)
            {GD.PushError("Inventory recipe source and map navigation failed.");GetTree().Quit(1);return;}
            GD.Print("TOWER_MATERIAL_SOURCES_UI_OK materials=15 raw_crafted_gold=true locate_owned=true");
            long beforeOrder = session.Inventory.Get("plank").Quantity;
            productionChoice.Select((int)ProductionMode.Quantity);
            productionUnits.Value = 1;
            bool configured = ApplyProduction();
            for (int i = 0; i < 48; i++) world.AdvanceIndustrialSecond();
            if (!configured || session.Inventory.Get("plank").Quantity != beforeOrder + 1 ||
                session.CheckManufacturing(smokeWorkshop) != ManufacturingStatus.OrderComplete ||
                !stats.Text.Contains("Order complete", System.StringComparison.Ordinal))
            {
                GD.PushError("Settlement quantity production smoke failed.");
                GetTree().Quit(1);
                return;
            }
            if (!center.Visible || !productionControls.Visible || !upgradeOverview.Visible || upgrade.Visible || pinLabels["plank"].Text != "Plank  " + stockLabels["plank"].Text)
            {
                GD.PushError("Settlement contextual HUD or tracked inventory smoke failed.");
                GetTree().Quit(1);
                return;
            }
            string hiddenUpgradeBefore=session.Fingerprint();
            upgrade.EmitSignal(Button.SignalName.Pressed);
            bool hiddenUpgradeSafe=session.Fingerprint()==hiddenUpgradeBefore;
            showUpgradeDetails = true;
            RefreshManagement();
            if (!hiddenUpgradeSafe || !upgradeDetails.Visible || !upgrade.Visible ||
                world.SelectedBuilding?.Id != smokeWorkshop ||
                !upgradeDetails.Text.Contains("Nominal work per second: 1 → 2") ||
                !upgradeDetails.Text.Contains("T1: 3 wood + 2 stone") ||
                !upgradeDetails.Text.Contains("Owned / required:") ||
                session.Fingerprint()!=hiddenUpgradeBefore ||
                IndustrialEffectText(new(IndustrialEffectKind.Generation,40,80))!="Installed generation capacity: 40 → 80" ||
                IndustrialEffectText(new(IndustrialEffectKind.Storage,8,12))!="Added capacity per material: 8 → 12" ||
                IndustrialEffectText(new(IndustrialEffectKind.Extraction,3,null))!="Base units per cycle: 3")
            {
                GD.PushError("Settlement expanded upgrade view smoke failed.");
                GetTree().Quit(1);
                return;
            }
            GD.Print("TOWER_INDUSTRIAL_UPGRADE_UI_OK");
            world.ClearInspection();
            center.Visible = false;
            RefreshManagement();
            if (center.Visible || productionControls.Visible || upgrade.Visible || world.SelectedTile != null)
            {
                GD.PushError("Settlement selection close smoke failed.");
                GetTree().Quit(1);
                return;
            }
            // Actual HQ selection and tab purchase signal, using mined stock only.
            hq.EmitSignal(Button.SignalName.Pressed);
            if(!hqTabs.Visible || hqTabs.CurrentTab!=0 || !hqMiningBuy.Disabled)
            {
                GD.PushError("HQ Mining tab or level gate smoke failed.");
                GetTree().Quit(1);
                return;
            }
            var hqWrongTabBefore=session.Fingerprint();
            hqRows[HeadquartersAttribute.ResourceYield].Buy.EmitSignal(Button.SignalName.Pressed);
            if(session.Fingerprint()!=hqWrongTabBefore)
            {
                GD.PushError("HQ inactive tab purchase smoke failed.");
                GetTree().Quit(1);
                return;
            }
            hqTabs.CurrentTab=1;
            long hqWoodBefore=session.Inventory.Get("wood").Quantity;
            long hqStoneBefore=session.Inventory.Get("stone").Quantity;
            var yieldBuy=hqRows[HeadquartersAttribute.ResourceYield].Buy;
            if(yieldBuy.Disabled)
            {
                GD.PushError("HQ Combat upgrade unexpectedly unavailable.");
                GetTree().Quit(1);
                return;
            }
            yieldBuy.EmitSignal(Button.SignalName.Pressed);
            if(session.CombatTiers.ResourceYield!=1 || !yieldBuy.Disabled ||
                session.Inventory.Get("wood").Quantity!=hqWoodBefore-3 ||
                session.Inventory.Get("stone").Quantity!=hqStoneBefore-2)
            {
                GD.PushError("HQ paid combat upgrade or next-tier gate smoke failed.");
                GetTree().Quit(1);
                return;
            }
            var hqPurchasedBefore=session.Fingerprint();
            yieldBuy.EmitSignal(Button.SignalName.Pressed);
            if(session.Fingerprint()!=hqPurchasedBefore)
            {
                GD.PushError("HQ duplicate tier purchase smoke failed.");
                GetTree().Quit(1);
                return;
            }
            center.Visible=false;
            hqRows[HeadquartersAttribute.MaximumHealth].Buy.EmitSignal(Button.SignalName.Pressed);
            if(session.Fingerprint()!=hqPurchasedBefore)
            {
                GD.PushError("Hidden HQ interface purchase smoke failed.");
                GetTree().Quit(1);
                return;
            }
            world.ClearInspection();
            center.Visible=false;
            RefreshManagement();
            var packagedBattle = new ExpeditionRun(ExpeditionPlan.Starter);
            if (packagedBattle.Plan.Encounters.Count != 11 || !packagedBattle.StartWave() ||
                packagedBattle.AdvanceHost(System.TimeSpan.FromMilliseconds(100)) != 1 ||
                packagedBattle.ActiveEnemies.Count != 1)
            {
                GD.PushError("Packaged expedition scheduler smoke failed.");
                GetTree().Quit(1);
                return;
            }
            // Real screen transition and native rendered-node checks.
            expeditionTier.Select(1);RefreshExpeditionAccess();
            if(!expeditionButton.Disabled || session.CheckExpeditionAccess(2)!=ExpeditionAccess.PreviousVictory ||
                !expeditionIntel.Visible ||
                !expeditionIntel.Text.Contains(string.Format(Tr("expedition.intel_mixed"),20,1)) ||
                !expeditionIntel.Text.Contains(Tr("expedition.intel_air_missing")))
            {
                GD.PushError("Locked expedition selection smoke failed.");GetTree().Quit(1);return;
            }
            expeditionButton.EmitSignal(Button.SignalName.Pressed);
            if(expedition!=null || session.ManagementLocked)
            {
                GD.PushError("Locked expedition entry bypass smoke failed.");GetTree().Quit(1);return;
            }
            expeditionTier.Select(2);RefreshExpeditionAccess();
            if(!expeditionButton.Disabled || !expeditionIntel.Visible ||
                !expeditionIntel.Text.Contains(string.Format(Tr("expedition.intel_mixed"),30,2)) ||
                !expeditionAccess.Text.Contains("L1T2"))
            {
                GD.PushError("Authored locked tier intelligence smoke failed.");GetTree().Quit(1);return;
            }
            if(expeditionTier.ItemCount!=10)
            {
                GD.PushError("Expedition catalog selection count smoke failed.");GetTree().Quit(1);return;
            }
            expeditionTier.Select(5);RefreshExpeditionAccess();
            if(!expeditionButton.Disabled || expeditionIntel.Text!=string.Format(Tr("expedition.intel_standard"),10) ||
                expeditionAccess.Text!=string.Format(Tr("expedition.access_hq"),2,session.HeadquartersLevel))
            {
                GD.PushError("Higher-level HQ gate smoke failed.");GetTree().Quit(1);return;
            }
            expeditionButton.EmitSignal(Button.SignalName.Pressed);
            if(expedition!=null || session.ManagementLocked)
            {
                GD.PushError("Higher-level locked entry bypass smoke failed.");GetTree().Quit(1);return;
            }
            GD.Print("TOWER_M06_NATIVE_CATALOG_OK entries=10");
            expeditionTier.Select(0);RefreshExpeditionAccess();
            if(expeditionButton.Disabled || !expeditionIntel.Visible ||
                expeditionIntel.Text!=string.Format(Tr("expedition.intel_standard"),10))
            {
                GD.PushError("Starter expedition intelligence smoke failed.");GetTree().Quit(1);return;
            }
            commanders.EmitSignal(Button.SignalName.Pressed);
            commanderAssign.EmitSignal(Button.SignalName.Pressed);
            if(session.CommanderRole!=StarterCommanderRole.Mining || !expeditionButton.Disabled)
            {
                GD.PushError("Commander mining assignment smoke failed.");GetTree().Quit(1);return;
            }
            commanderAssign.EmitSignal(Button.SignalName.Pressed);
            if(session.CommanderRole!=StarterCommanderRole.Available || expeditionButton.Disabled)
            {
                GD.PushError("Commander release smoke failed.");GetTree().Quit(1);return;
            }
            world.ClearInspection();center.Visible=false;RefreshManagement();
            string beforePreview = session.Fingerprint();
            expeditionButton.EmitSignal(Button.SignalName.Pressed);
            var battlefield = expedition;
            if (battlefield == null || !battlefield.IsReady || !battlefield.HasCurrentCamera ||
                world.WorldInteractionEnabled || hud.Visible || !battlefield.CanStart ||
                battlefield.Run.Headquarters.ResourceYieldBonusPercent != 5 ||
                battlefield.HealthText != "HQ 100 / 100" || battlefield.HeadquartersHealthValue!=100 || battlefield.WaveText != "Wave 1 / 10" ||
                !battlefield.StartWave() || battlefield.AdvancePreview(System.TimeSpan.FromMilliseconds(100)) != 1 ||
                battlefield.RenderedEnemies != 1 || battlefield.RenderedObstacles != 1)
            {
                GD.PushError("Expedition screen entry or spawning smoke failed.");
                GetTree().Quit(1);
                return;
            }
            long visualId = battlefield.Run.ActiveEnemies[0].Id;
            Vector3 initialPosition = battlefield.EnemyPosition(visualId);
            battlefield.SetSpeed(0);
            if (battlefield.AdvancePreview(System.TimeSpan.FromSeconds(1)) != 0 ||
                battlefield.EnemyPosition(visualId) != initialPosition)
            {
                GD.PushError("Expedition screen pause smoke failed.");
                GetTree().Quit(1);
                return;
            }
            battlefield.SetSpeed(4);
            int authoritativeDistance=battlefield.Run.ActiveEnemies[0].Distance;
            // Half of a simulation tick at 4x: position must move while combat
            // distance remains identical. Pause freezes the fractional pose.
            if(battlefield.AdvancePreview(System.TimeSpan.FromMilliseconds(12.5))!=0 ||
                battlefield.Run.ActiveEnemies[0].Distance!=authoritativeDistance ||
                System.Math.Abs(battlefield.EnemyPosition(visualId).DistanceTo(initialPosition)-authoritativeDistance/2000f)>.001f)
            {GD.PushError("Enemy render interpolation between ticks failed.");GetTree().Quit(1);return;}
            Vector3 halfway=battlefield.EnemyPosition(visualId);
            battlefield.SetSpeed(0);
            if(battlefield.AdvancePreview(System.TimeSpan.FromMilliseconds(100))!=0 || battlefield.EnemyPosition(visualId)!=halfway)
            {GD.PushError("Enemy render interpolation pause failed.");GetTree().Quit(1);return;}
            battlefield.SetSpeed(4);
            if (battlefield.AdvancePreview(System.TimeSpan.FromMilliseconds(87.5)) != 4 ||
                battlefield.EnemyPosition(visualId) == initialPosition ||
                session.Fingerprint() != beforePreview)
            {
                GD.PushError("Expedition screen movement or isolation smoke failed.");
                GetTree().Quit(1);
                return;
            }
            // Exercise actual render route sampling at and around a corner,
            // and diagonal direct flight at fractional distance.
            var cornerBefore=ExpeditionView.RenderRoutePose(BattlefieldRoute.Starter,EnemyMovement.Ground,7999.5);
            var cornerAfter=ExpeditionView.RenderRoutePose(BattlefieldRoute.Starter,EnemyMovement.Ground,8000.5);
            var air=ExpeditionView.RenderRoutePose(BattlefieldRoute.Starter,EnemyMovement.AdvancedFlying,
                BattlefieldGeometry.TravelLength(BattlefieldRoute.Starter,EnemyMovement.AdvancedFlying)*.5);
            if(cornerBefore.Position.DistanceTo(new Vector3(7.9995f,0,3))>.0001f ||
                cornerAfter.Position.DistanceTo(new Vector3(8,0,3.0005f))>.0001f ||
                cornerBefore.Heading.Dot(Vector3.Right)<.999f || cornerAfter.Heading.Dot(Vector3.Back)<.999f ||
                air.Position.DistanceTo(new Vector3(12,2.5f,5))>.0001f)
            {GD.PushError("Enemy path interpolation corner or direct flight failed.");GetTree().Quit(1);return;}
            GD.Print("TOWER_ENEMY_RENDER_INTERPOLATION_OK");
            battlefield.SetSpeed(0);
            if (battlefield.PlaceTower(new BattlefieldPoint(3200,6000)) != TowerPlacementResult.Allowed ||
                battlefield.RenderedTowers != 1 || battlefield.CoinText != "Coins 90" ||
                battlefield.PlaceTower(new BattlefieldPoint(3200,6000)) != TowerPlacementResult.Occupied ||
                session.Fingerprint() != beforePreview)
            {
                GD.PushError("Expedition tower placement smoke failed.");
                GetTree().Quit(1);
                return;
            }
            battlefield.InspectTower(new BattlefieldPoint(3200,6000));
            long upgradedTower = battlefield.Run.Towers[0].Id;
            if (!battlefield.UpgradeControlsVisible || !battlefield.TowerDetailsVisible ||
                battlefield.GeneralWaveInfoVisible || battlefield.GeneralRewardsVisible ||
                !battlefield.PersistentCombatControlsVisible || battlefield.VisibleCoverageMarkers == 0 ||
                battlefield.UpgradeTower(upgradedTower,0) != TowerUpgradeResult.NotUnlocked ||
                battlefield.CoinText != "Coins 90" ||
                battlefield.Run.Towers[0].Tiers != default ||
                !battlefield.SellTower(upgradedTower) ||
                battlefield.UpgradeControlsVisible || battlefield.TowerDetailsVisible ||
                !battlefield.GeneralWaveInfoVisible || !battlefield.GeneralRewardsVisible ||
                !battlefield.PersistentCombatControlsVisible ||
                battlefield.RenderedTowers != 0 || battlefield.CoinText != "Coins 105" ||
                session.Fingerprint() != beforePreview)
            {
                GD.PushError("Expedition placement, sale or inventory isolation smoke failed.");
                GetTree().Quit(1);
                return;
            }
            if (battlefield.PlaceTower(new BattlefieldPoint(3000,4500)) != TowerPlacementResult.Allowed)
            {
                GD.PushError("Combat tower placement smoke failed.");
                GetTree().Quit(1);
                return;
            }
            battlefield.InspectTower(new BattlefieldPoint(3000,4500));
            battlefield.SetPlacementMode(false);
            if(battlefield.TowerDetailsVisible || !battlefield.GeneralWaveInfoVisible ||
                !battlefield.GeneralRewardsVisible || !battlefield.PersistentCombatControlsVisible)
            {
                GD.PushError("Combat contextual sidebar deselect smoke failed.");GetTree().Quit(1);return;
            }
            battlefield.InspectTower(new BattlefieldPoint(3000,4500));
            battlefield.SetSpeed(1);
            if (battlefield.AdvancePreview(System.TimeSpan.FromMilliseconds(100)) != 1 ||
                battlefield.Run.Towers[0].DamageDealt != 4 || battlefield.VisibleShots != 1 || battlefield.VisibleDamageNumbers != 1 ||
                battlefield.Run.ActiveEnemies[0].Health != 8)
            {
                GD.PushError("Actual tower attack or visual shot smoke failed.");
                GetTree().Quit(1);
                return;
            }
            battlefield.SetAutoControl(true);
            if(!autoPreference || !battlefield.Run.Auto)
            {
                GD.PushError("Auto preference UI toggle smoke failed.");GetTree().Quit(1);return;
            }
            int beforeConfirmTick=battlefield.Run.EncounterTick;
            var beforeConfirmRisk=battlefield.Run.AtRiskRewards;
            battlefield.ActivateReturnControl();
            if(!battlefield.WithdrawalPending || battlefield.Run.Phase!=ExpeditionPhase.Active ||
                battlefield.Run.Speed!=0 || battlefield.AdvancePreview(System.TimeSpan.FromSeconds(1))!=0 ||
                battlefield.Run.EncounterTick!=beforeConfirmTick || battlefield.Run.AtRiskRewards!=beforeConfirmRisk)
            {
                GD.PushError("Withdrawal confirmation must freeze without forfeiting.");GetTree().Quit(1);return;
            }
            battlefield.CancelWithdrawalControl();
            if(battlefield.WithdrawalPending || battlefield.Run.Phase!=ExpeditionPhase.Active ||
                battlefield.Run.Speed!=1 || battlefield.Run.AtRiskRewards!=beforeConfirmRisk)
            {
                GD.PushError("Withdrawal cancellation must restore previous speed and rewards.");GetTree().Quit(1);return;
            }
            battlefield.ActivateReturnControl();
            battlefield.ConfirmWithdrawalControl();
            if(expedition!=battlefield || battlefield.Run.Phase!=ExpeditionPhase.Withdrawn ||
                battlefield.Run.AtRiskRewards!=default || battlefield.CanStart ||
                !battlefield.ResultsVisible || battlefield.ResultsTitle!=Tr("expedition.withdrawn") ||
                battlefield.VisibleDamageNumbers!=0 || !battlefield.RewardSummaryText.Contains("At risk: 0 gold",System.StringComparison.Ordinal) ||
                session.Fingerprint()!=beforePreview)
            {
                GD.PushError("Expedition withdrawal summary or settlement isolation smoke failed.");
                GetTree().Quit(1);
                return;
            }
            battlefield.ActivateReturnControl();
            if (expedition != null || !world.WorldInteractionEnabled || !world.HasCurrentCamera ||
                !hud.Visible || session.Fingerprint() != beforePreview)
            {
                GD.PushError("Expedition return smoke failed.");
                GetTree().Quit(1);
                return;
            }
            expeditionButton.EmitSignal(Button.SignalName.Pressed);
            var linkedBattle=expedition;
            if(linkedBattle==null || !linkedBattle.Run.Auto)
            {
                GD.PushError("Auto preference across expedition smoke failed.");GetTree().Quit(1);return;
            }
            linkedBattle.SetAutoControl(false);
            if(linkedBattle==null || !linkedBattle.StartWave())
            {
                GD.PushError("Connected expedition reentry failed.");
                GetTree().Quit(1);return;
            }
            // Industrial time is independent of expedition speed and pause.
            linkedBattle.SetSpeed(0);
            long woodBeforeLinked=session.Inventory.Get("wood").Quantity;
            world.AdvanceIndustrialSecond();world.AdvanceIndustrialSecond();
            if(session.Inventory.Get("wood").Quantity<=woodBeforeLinked || session.Experience!=0)
            {
                GD.PushError("Connected background industrial production failed.");
                GetTree().Quit(1);return;
            }
            linkedBattle.SetSpeed(1);
            linkedBattle.AdvancePreview(System.TimeSpan.FromSeconds(30));
            if(session.Inventory.Get("gold").Quantity!=21 || session.Experience!=5 ||
                linkedBattle.Run.Phase!=ExpeditionPhase.Preparation || linkedBattle.HeadquartersHealthValue!=linkedBattle.Run.Health || !session.ManagementLocked)
            {
                GD.PushError("Connected completed-wave settlement failed.");
                GetTree().Quit(1);return;
            }
            linkedBattle.ActivateReturnControl();linkedBattle.ConfirmWithdrawalControl();linkedBattle.ActivateReturnControl();
            research.EmitSignal(Button.SignalName.Pressed);
            if(expedition!=null || session.ManagementLocked || !researchBuy.Visible || researchBuy.Disabled)
            {
                GD.PushError("Connected research access failed.");
                GetTree().Quit(1);return;
            }
            researchBuy.EmitSignal(Button.SignalName.Pressed);
            if(session.StarterUnlocks.A!=1 || session.Inventory.Get("gold").Quantity!=11 || session.Experience!=10 || session.PlayerLevel!=2 || !levelLabel.Text.Contains("2",System.StringComparison.Ordinal))
            {
                GD.PushError("Connected combat-to-research purchase failed.");
                GetTree().Quit(1);return;
            }
            if(!researchBranch.GetItemText(0).Contains("Researched",System.StringComparison.Ordinal) ||
                !researchBuy.Disabled || startingResearchCost.Visible ||
                !researchRecipe.Text.Contains("battle coins",System.StringComparison.Ordinal))
            { GD.PushError("Paid starter research did not distinguish permanent unlock from battle purchase.");GetTree().Quit(1);return; }
            GD.Print("TOWER_RESEARCH_PLANNING_UI_OK six_options=true bought_once=true battle_purchase_explained=true");
            expeditionButton.EmitSignal(Button.SignalName.Pressed);
            if(expedition==null || expedition.Run.UnlockedTiers(BattleTowerCatalog.Starter.Id).A!=1)
            {
                GD.PushError("Connected research-to-combat snapshot failed.");
                GetTree().Quit(1);return;
            }
            if(expedition.PlaceTower(new BattlefieldPoint(2000,4500),StarterCommander.Id)!=TowerPlacementResult.Allowed || expedition.Run.Coins!=120 ||
                expedition.PlaceTower(new BattlefieldPoint(4000,4500),StarterCommander.Id)!=TowerPlacementResult.CommanderAlreadyPlaced || expedition.SellTower(expedition.Run.Towers[0].Id))
            {
                GD.PushError("Single free commander deployment smoke failed.");GetTree().Quit(1);return;
            }
            expedition.ActivateReturnControl();expedition.ConfirmWithdrawalControl();expedition.ActivateReturnControl();
            // Isolated world-reticle smoke: center on free ground, place,
            // inspect, and return to GUI without synthesizing a mouse event.
            var cursorView=new ExpeditionView();
            world.SetWorldInteraction(false);
            AddChild(cursorView);
            cursorView.SetPlacementMode(true);
            if(!cursorView.HandleWorldGamepad(JoyButton.Y) || !cursorView.WorldCursorActive ||
                !cursorView.HandleWorldGamepad(JoyButton.A) || cursorView.Run.Towers.Count!=1 ||
                cursorView.Run.Towers[0].Position!=new BattlefieldPoint(12000,8000))
            {
                GD.PushError("Expedition gamepad world reticle placement smoke failed.");GetTree().Quit(1);return;
            }
            cursorView.SetPlacementMode(false);
            if(!cursorView.HandleWorldGamepad(JoyButton.A) || !cursorView.UpgradeControlsVisible ||
                !cursorView.HandleWorldGamepad(JoyButton.B) || cursorView.WorldCursorActive)
            {
                GD.PushError("Expedition gamepad world reticle inspection smoke failed.");GetTree().Quit(1);return;
            }
            RemoveChild(cursorView);cursorView.QueueFree();
            world.SetWorldInteraction(true);
            // Actual rendered wave intelligence: mixed flight, deploy/sell advice,
            // active remaining counts, and removal of the next-wave label at final.
            var airSmokeWaves=new System.Collections.Generic.List<ExpeditionEncounter>();
            for(int i=0;i<10;i++) airSmokeWaves.Add(new(false,new ScheduledEnemy[]{new(0,"winged-scout"),new(12,"guard")}));
            airSmokeWaves.Add(new(true,new ScheduledEnemy[]{new(0,"guard"),new(1,"final-guardian")}));
            var airSmokePlan=new ExpeditionPlan(BattlefieldRoute.Starter,ExpeditionPlan.StarterTierTwo.Enemies.Values,airSmokeWaves);
            world.SetWorldInteraction(false);
            var noAirView=new ExpeditionView();
            noAirView.ConfigureDefenseSmoke(airSmokePlan);
            AddChild(noAirView);
            if(!noAirView.CompositionText.Contains(Tr("expedition.upcoming")) ||
                !noAirView.CompositionText.Contains(Tr("expedition.air_research_advice")) ||
                noAirView.CompositionText.Contains(Tr("expedition.air_deploy_advice")))
            {
                GD.PushError("Mixed wave intelligence missing-air-loadout smoke failed.");
                GetTree().Quit(1);return;
            }
            RemoveChild(noAirView);noAirView.QueueFree();
            var airView=new ExpeditionView();
            airView.ConfigureDefenseSmoke(airSmokePlan,BattleTowerCatalog.AntiAir.Id);
            AddChild(airView);
            if(!airView.CompositionText.Contains(Tr("expedition.air_deploy_advice")) ||
                !airView.CompositionText.Contains(Tr("expedition.enemy_winged")+" × 1") ||
                airView.PlaceTower(new BattlefieldPoint(2000,4500),BattleTowerCatalog.AntiAir.Id)!=TowerPlacementResult.Allowed ||
                airView.CompositionText.Contains(Tr("expedition.air_deploy_advice")) ||
                !airView.SellTower(airView.Run.Towers[0].Id) ||
                !airView.CompositionText.Contains(Tr("expedition.air_deploy_advice")) ||
                !airView.StartWave())
            {
                GD.PushError("Mixed wave intelligence or air defense advice smoke failed.");
                GetTree().Quit(1);return;
            }
            airView.AdvancePreview(System.TimeSpan.FromMilliseconds(100));
            if(!airView.CompositionText.Contains(Tr("expedition.remaining")) ||
                !airView.CompositionText.Contains(Tr("expedition.next_wave")) ||
                !airView.CompositionText.Contains(Tr("expedition.enemy_guard")+" × 1"))
            {
                GD.PushError("Active wave intelligence smoke failed.");
                GetTree().Quit(1);return;
            }
            RemoveChild(airView);airView.QueueFree();
            world.SetWorldInteraction(true);
            var shieldSmokeWaves = new System.Collections.Generic.List<ExpeditionEncounter>();
            for (int i=0;i<10;i++) shieldSmokeWaves.Add(new(false,new ScheduledEnemy[]{new(0,"guard")}));
            shieldSmokeWaves.Add(new(true,new ScheduledEnemy[]{new(0,"guard"),new(1,"final-guardian")}));
            var shieldSmokePlan = new ExpeditionPlan(BattlefieldRoute.Starter, ExpeditionPlan.Starter.Enemies.Values, shieldSmokeWaves);
            var shieldView = new ExpeditionView();
            shieldView.ConfigureDefenseSmoke(shieldSmokePlan);
            world.SetWorldInteraction(false);
            AddChild(shieldView);
            bool defensePlaced = shieldView.PlaceTower(new BattlefieldPoint(2000,4500)) == TowerPlacementResult.Allowed;
            shieldView.StartWave();
            shieldView.AdvancePreview(System.TimeSpan.FromSeconds(.1));
            if (!defensePlaced || shieldView.Run.ActiveEnemies.Count != 1 ||
                shieldView.Run.ActiveEnemies[0].Health != 24 || shieldView.Run.ActiveEnemies[0].Shield != 3 ||
                !shieldView.ShieldVisible(shieldView.Run.ActiveEnemies[0].Id))
            {
                GD.PushError("Shield damage and indicator smoke failed.");
                GetTree().Quit(1);
                return;
            }
            shieldView.AdvancePreview(System.TimeSpan.FromSeconds(.8));
            if (shieldView.Run.ActiveEnemies.Count != 1 || shieldView.Run.ActiveEnemies[0].Shield != 0 ||
                shieldView.ShieldVisible(shieldView.Run.ActiveEnemies[0].Id))
            {
                GD.PushError("Shield depletion indicator smoke failed.");
                GetTree().Quit(1);
                return;
            }
            // Repeated guard spawns must reuse geometry/materials, while each
            // spawned enemy still starts with its own full shield and health.
            var guardResources=shieldView.SharedVisualResourceCounts;
            // The direct damage seam is available only in this non-reward test
            // fixture. Drive the actual final encounter and its master bar.
            shieldView.Run.ApplyDamage(shieldView.Run.ActiveEnemies[0].Id,int.MaxValue);
            shieldView.AdvancePreview(System.TimeSpan.FromMilliseconds(100));
            for(int i=1;i<10;i++)
            {
                shieldView.StartWave();
                shieldView.AdvancePreview(System.TimeSpan.FromMilliseconds(100));
                if(shieldView.SharedVisualResourceCounts!=guardResources ||
                    shieldView.Run.ActiveEnemies.Count!=1 ||
                    shieldView.Run.ActiveEnemies[0].Health!=24 ||
                    !shieldView.ShieldVisible(shieldView.Run.ActiveEnemies[0].Id))
                {
                    GD.PushError("Repeated guard visual resource reuse or independent health/shield smoke failed.");
                    GetTree().Quit(1);return;
                }
                shieldView.Run.ApplyDamage(shieldView.Run.ActiveEnemies[0].Id,int.MaxValue);
                shieldView.AdvancePreview(System.TimeSpan.FromMilliseconds(100));
            }
            if(!shieldView.StartWave() || shieldView.AdvancePreview(System.TimeSpan.FromMilliseconds(200))!=2 ||
                !shieldView.BossBarVisible || shieldView.Run.EncounterIndex!=10 ||
                !shieldView.CompositionText.Contains(Tr("expedition.remaining")) ||
                shieldView.CompositionText.Contains(Tr("expedition.next_wave")))
            {
                GD.PushError("Final boss master health bar smoke failed.");
                GetTree().Quit(1);
                return;
            }
            RemoveChild(shieldView);
            shieldView.QueueFree();
            // Actual tower damage, not ApplyDamage, completes a small reward-enabled
            // fixture. Verify the final tick opens the results and preserves payout.
            var resultEnemies=new ExpeditionEnemyDefinition[]{
                new("scout",1,100,1),new("final-guardian",1,100,1,true,0)};
            var resultWaves=new System.Collections.Generic.List<ExpeditionEncounter>();
            for(int i=0;i<10;i++) resultWaves.Add(new(false,new ScheduledEnemy[]{new(0,"scout")},completionCoins:10));
            // Standard final encounters must contain ordinary enemies as well
            // as exactly one final boss. Preserve the production validator.
            resultWaves.Add(new(true,new ScheduledEnemy[]{new(0,"scout"),new(10,"final-guardian")}));
            var resultPlan=new ExpeditionPlan(BattlefieldRoute.Starter,resultEnemies,resultWaves);
            var resultRun=new ExpeditionRun(resultPlan,previewRewards:true);
            var resultView=new ExpeditionView();
            resultView.ConfigureOwnedRun(resultRun);
            AddChild(resultView);
            bool returned=false;
            resultView.ReturnRequested+=()=>returned=true;
            if(resultView.ResultsVisible || resultView.PlaceTower(new BattlefieldPoint(2000,4500))!=TowerPlacementResult.Allowed)
            {
                GD.PushError("Victory screen initial state failed.");GetTree().Quit(1);return;
            }
            var liveArt=resultView.FindChild("ConnectedRewardBreakdown",true,false) as RichTextLabel;
            if(resultView.ResultArtEnabled && (liveArt==null || !liveArt.IsVisibleInTree() ||
                liveArt.FocusMode!=FocusModeEnum.None || liveArt.MouseFilter!=MouseFilterEnum.Ignore ||
                liveArt.GetParsedText().Replace("\uFFFC","").Replace("  "," ")!=resultView.RewardSummaryText))
            {GD.PushError("Owned expedition is missing readable live reward art and amounts.");GetTree().Quit(1);return;}
            for(int i=0;i<11;i++)
            {
                if(!resultView.StartWave())
                {GD.PushError("Victory fixture wave start failed.");GetTree().Quit(1);return;}
                if(i==0 && resultView.ResultArtEnabled &&
                    (resultView.LiveRewardIconSequence!="g" ||
                        !liveArt!.GetParsedText().Replace("  "," ").Contains("At risk: 20 gold · 5 XP")))
                {GD.PushError("Live reward art does not follow the active wave.");GetTree().Quit(1);return;}
                resultView.AdvancePreview(System.TimeSpan.FromSeconds(30));
                if(i<10 && resultView.ResultsVisible)
                {GD.PushError("Victory screen opened prematurely.");GetTree().Quit(1);return;}
                if(i==0 && resultView.ResultArtEnabled &&
                    (resultView.LiveRewardIconSequence!="g" ||
                     liveArt!.GetParsedText().Replace("\uFFFC","").Replace("  "," ")!=resultView.RewardSummaryText ||
                     !liveArt.GetParsedText().Replace("  "," ").Contains("Banked: 20 gold · 5 XP")))
                {GD.PushError($"Live reward icon and text do not match the completed wave: icons={resultView.LiveRewardIconSequence} rich=[{liveArt?.GetParsedText()}] plain=[{resultView.RewardSummaryText}].");GetTree().Quit(1);return;}
            }
            var expectedTotal=resultRun.BankedRewards+resultRun.CompletionRewards;
            string totalText=string.Format(Tr("expedition.gold_reward_line"),Tr("expedition.result_total"),
                expectedTotal.Resources,expectedTotal.Xp,expectedTotal.Keys,expectedTotal.Gems);
            if(resultRun.Phase!=ExpeditionPhase.Completed || resultRun.CompletedEncounters!=11 ||
                resultRun.BankedRewards!=new PreviewRewards(200,50,0,0) ||
                resultRun.CompletionRewards!=new PreviewRewards(40,20,1,3) ||
                !resultView.ResultsVisible || resultView.ResultsTitle!=Tr("expedition.victory_title") ||
                resultView.ResultsTotal!=totalText || resultView.BossBarVisible || !resultView.VerifyResultArt("coin,key,gem") ||
                resultView.AdvancePreview(System.TimeSpan.FromSeconds(1))!=0)
            {
                GD.PushError("Victory screen final tick or reward total failed.");GetTree().Quit(1);return;
            }
            var namedRewardAmounts=new[]{"240 gold","70 XP","1 key","3 gems"};
            if(resultView.ResultArtEnabled)
            {
                if(!resultView.VerifyNamedRewardTotals(namedRewardAmounts,"coin,key,gem") ||
                    !resultView.VerifyNamedRewardsWithMissingArt(namedRewardAmounts))
                {GD.PushError("Expedition reward art is not adjacent to its named total or missing art obscures a reward.");GetTree().Quit(1);return;}
                if(resultView.LiveRewardIconSequence!="ggkm" ||
                    liveArt!.GetParsedText().Replace("\uFFFC","").Replace("  "," ")!=resultView.RewardSummaryText)
                {GD.PushError("Live rewards do not match the banked and bonus art.");GetTree().Quit(1);return;}
                GD.Print("TOWER_EXPEDITION_LIVE_REWARDS_OK banked=true at_risk_text=true bonus=true wave_coins_text=true");
                GD.Print("TOWER_NAMED_REWARD_TOTALS_OK adjacent=true xp_text=true missing_art_readable=true");
            }
            resultView.ActivateReturnControl();
            if(!returned){GD.PushError("Victory return control failed.");GetTree().Quit(1);return;}
            RemoveChild(resultView);resultView.QueueFree();
            // Reopening a terminal checkpoint uses the same ready-time results
            // path; no reward is created by rendering it a second time.
            var reopenedResult=new ExpeditionView();
            reopenedResult.ConfigureOwnedRun(resultRun);
            AddChild(reopenedResult);
            if(!reopenedResult.ResultsVisible || reopenedResult.ResultsTotal!=totalText ||
                resultRun.BankedRewards+resultRun.CompletionRewards!=expectedTotal || !reopenedResult.VerifyResultArt("coin,key,gem"))
            {GD.PushError("Terminal result reopen failed.");GetTree().Quit(1);return;}
            RemoveChild(reopenedResult);reopenedResult.QueueFree();
            var defeatRun=new ExpeditionRun(resultPlan,maximumHealth:1,previewRewards:true);
            var defeatView=new ExpeditionView();
            defeatView.ConfigureOwnedRun(defeatRun);
            AddChild(defeatView);
            defeatView.StartWave();defeatView.AdvancePreview(System.TimeSpan.FromSeconds(100));
            if(defeatRun.Phase!=ExpeditionPhase.Failed || !defeatView.ResultsVisible ||
                defeatView.ResultsTitle!=Tr("expedition.defeat_title") || defeatRun.CompletionRewards!=default || !defeatView.VerifyResultArt(""))
            {GD.PushError("Defeat result screen failed.");GetTree().Quit(1);return;}
            RemoveChild(defeatView);defeatView.QueueFree();
            if(resultView.ResultArtEnabled)
                GD.Print("TOWER_PRIVATE_REWARD_UI_OK connected_gold_keys_gems=true victory_reopen_stable=true no_empty_payout_icons=true");
            GD.Print("TOWER_TERMINAL_RESULTS_OK victory=240gold/70xp/1key/3gems defeat=verified withdrawal=verified");
            world.SetWorldInteraction(true);
            var effectView=new ExpeditionView();
            string burnSmokeId=BattleTowerCatalog.BurnPreview.Id;
            effectView.ConfigureDefenseSmoke(shieldSmokePlan,burnSmokeId);
            world.SetWorldInteraction(false);
            AddChild(effectView);
            if(effectView.PlaceTower(new BattlefieldPoint(2000,4500),burnSmokeId)!=TowerPlacementResult.Allowed ||
                !effectView.StartWave())
            {
                GD.PushError("Status preview fixture placement failed.");
                GetTree().Quit(1);
                return;
            }
            effectView.AdvancePreview(System.TimeSpan.FromMilliseconds(100));
            if(effectView.Run.ActiveEnemies.Count!=1 || !effectView.EffectVisible(effectView.Run.ActiveEnemies[0].Id,StatusKind.Burn))
            {
                GD.PushError("Status effect indicator smoke failed.");
                GetTree().Quit(1);
                return;
            }
            long effectEnemy=effectView.Run.ActiveEnemies[0].Id;
            effectView.SellTower(effectView.Run.Towers[0].Id);
            effectView.AdvancePreview(System.TimeSpan.FromSeconds(3));
            if(effectView.Run.ActiveEnemies.Count!=1 || effectView.EffectVisible(effectEnemy,StatusKind.Burn))
            {
                GD.PushError("Status effect indicator expiration smoke failed.");
                GetTree().Quit(1);
                return;
            }
            RemoveChild(effectView);
            effectView.QueueFree();
            world.SetWorldInteraction(false);
            var starSession=new SettlementSession();
            var starWorld=new SettlementView {Session=starSession};
            AddChild(starWorld);
            starWorld.SelectBuildType("lumber");starWorld.InspectTile(new(4,3));
            bool starOk=starWorld.BuildSelected()==BuildResult.Allowed;
            long starBuilding=starSession.BuildingAt(new(4,3))?.Id??0;
            starOk &= starWorld.BuildingStarCount(starBuilding)==0;
            starWorld.SelectBuildType("quarry");starWorld.InspectTile(new(13,3));
            starOk &= starWorld.BuildSelected()==BuildResult.Allowed;
            for(int sec=0;sec<24;sec++)starWorld.AdvanceIndustrialSecond();
            starWorld.SelectBuildType(null);starWorld.InspectTile(new(4,3));
            starOk &= starWorld.UpgradeSelected()==UpgradeResult.Allowed && starWorld.BuildingStarCount(starBuilding)==1;
            starOk &= starWorld.UpgradeSelected()==UpgradeResult.HeadquartersTier && starWorld.BuildingStarCount(starBuilding)==1;
            starOk &= starWorld.BeginMove();starWorld.InspectTile(new(3,4));
            starOk &= starWorld.ConfirmMove() && starWorld.BuildingStarCount(starBuilding)==1;
            RemoveChild(starWorld);starWorld.QueueFree();
            var reopenedStars=new SettlementView{Session=starSession};AddChild(reopenedStars);
            starOk &= reopenedStars.BuildingStarCount(starBuilding)==1;
            reopenedStars.InspectTile(new(3,4));
            starOk &= reopenedStars.DemolishSelected(starBuilding) && reopenedStars.BuildingStarCount(starBuilding)==0;
            RemoveChild(reopenedStars);reopenedStars.QueueFree();
            var tierRun=new ExpeditionRun(ExpeditionPlan.Starter,
                permanentTierSnapshot:new System.Collections.Generic.Dictionary<string,TowerTiers>
                    {[BattleTowerCatalog.Starter.Id]=new(5,5,5)},previewRewards:true);
            var tierView=new ExpeditionView();tierView.ConfigureOwnedRun(tierRun);AddChild(tierView);
            starOk &= tierView.PlaceTower(new BattlefieldPoint(3000,6000))==TowerPlacementResult.Allowed;
            long tierTower=tierRun.Towers.Single().Id;
            starOk &= tierView.TowerStarCount(tierTower)==0;
            if(!tierView.VerifyTowerAim(tierTower))
            {GD.PushError("Tower foundation stationary attachment aim smoke failed.");GetTree().Quit(1);return;}
            GD.Print("TOWER_STATIONARY_BASE_AIM_OK");
            for(int i=0;i<2;i++)
                starOk &= tierView.UpgradeTower(tierTower,1)==TowerUpgradeResult.Allowed && tierView.TowerStarCount(tierTower)==i+1;
            for(int i=0;i<5;i++)
                starOk &= tierView.UpgradeTower(tierTower,0)==TowerUpgradeResult.Allowed &&
                    tierView.TowerStarCount(tierTower)==System.Math.Max(2,i+1);
            starOk &= tierRun.Towers.Single().Tiers==new TowerTiers(5,2,0);
            starOk &= tierView.UpgradeTower(tierTower,0)!=TowerUpgradeResult.Allowed && tierView.TowerStarCount(tierTower)==5;
            RemoveChild(tierView);tierView.QueueFree();
            var reopenedTierView=new ExpeditionView();reopenedTierView.ConfigureOwnedRun(tierRun);AddChild(reopenedTierView);
            starOk &= reopenedTierView.TowerStarCount(tierTower)==5 && reopenedTierView.SellTower(tierTower) &&
                reopenedTierView.TowerStarCount(tierTower)==0;
            RemoveChild(reopenedTierView);reopenedTierView.QueueFree();
            if(!starOk){GD.PushError("Tier star upgrade/relocation/reopen/removal smoke failed.");GetTree().Quit(1);return;}
            GD.Print("TOWER_TIER_STARS_OK building=1 tower=5 branch=5-2-0");
            var plantSession=new SettlementSession();
            var plantView=new SettlementView{Session=plantSession};AddChild(plantView);
            plantView.SelectBuildType("lumber");plantView.InspectTile(new(4,3));
            bool plantOk=plantView.BuildSelected()==BuildResult.Allowed;
            plantView.SelectBuildType("quarry");plantView.InspectTile(new(13,3));
            plantOk &= plantView.BuildSelected()==BuildResult.Allowed;
            for(int sec=0;sec<16;sec++)plantView.AdvanceIndustrialSecond();
            plantView.SelectBuildType(SettlementManufacturing.StonePlantId);plantView.InspectTile(new(6,5));
            plantOk &= plantView.BuildSelected()==BuildResult.Allowed;
            long plantId=plantSession.BuildingAt(new(6,5))?.Id??0;
            for(int sec=0;sec<40;sec++)plantView.AdvanceIndustrialSecond();
            plantOk &= plantSession.Inventory.Get(SettlementManufacturing.ProcessedStoneId).Quantity==4;
            if(System.Environment.GetEnvironmentVariable("TOWER_EXPANSION_MODE")=="required")
                plantOk &= plantView.HasBuildingModel(plantId);
            plantView.SelectBuildType("coal-mine");plantView.InspectTile(new(1,14));
            plantOk &= plantView.BuildSelected()==BuildResult.Allowed;
            long coalId=plantSession.BuildingAt(new(1,14))?.Id??0;
            for(int sec=0;sec<35;sec++)plantView.AdvanceIndustrialSecond();
            plantOk &= plantSession.Inventory.Get("coal").Quantity==6;
            if(System.Environment.GetEnvironmentVariable("TOWER_EXPANSION_MODE")=="required")
                plantOk &= plantView.HasBuildingModel(coalId);
            if(plantOk)GD.Print("TOWER_P1_COAL_MINE_OK");
            plantView.SelectBuildType("oil-pump");plantView.InspectTile(new(15,1));
            plantOk &= plantView.BuildSelected()==BuildResult.Allowed;
            long oilId=plantSession.BuildingAt(new(15,1))?.Id??0;
            for(int sec=0;sec<12;sec++)plantView.AdvanceIndustrialSecond();
            plantOk &= plantSession.Inventory.Get("oil").Quantity==0 && plantSession.Inventory.Get("oil").Capacity==0;
            plantView.SelectBuildType("liquid-storage-tank");plantView.InspectTile(new(6,6));
            plantOk &= plantView.BuildSelected()==BuildResult.Allowed;
            long tankId=plantSession.BuildingAt(new(6,6))?.Id??0;
            for(int sec=0;sec<60;sec++)plantView.AdvanceIndustrialSecond();
            plantOk &= plantSession.Inventory.Get("oil").Quantity==8;
            if(System.Environment.GetEnvironmentVariable("TOWER_EXPANSION_MODE")=="required")
                plantOk &= plantView.HasBuildingModel(oilId) && plantView.HasBuildingModel(tankId);
            if(plantOk)GD.Print("TOWER_P1_OIL_STORAGE_OK");
            plantView.SelectBuildType("copper-mine");plantView.InspectTile(new(4,12));
            plantOk &= plantView.BuildSelected()==BuildResult.Allowed;
            for(int sec=0;sec<12;sec++)plantView.AdvanceIndustrialSecond();
            plantView.SelectBuildType("iron-mine");plantView.InspectTile(new(13,12));
            plantOk &= plantView.BuildSelected()==BuildResult.Allowed;
            for(int sec=0;sec<20;sec++)plantView.AdvanceIndustrialSecond();
            plantView.SelectBuildType("smelter");plantView.InspectTile(new(6,4));
            plantOk &= plantView.BuildSelected()==BuildResult.Allowed;
            long smelterId=plantSession.BuildingAt(new(6,4))?.Id??0;
            plantOk &= plantSession.TrySetManufacturingOrder(smelterId,"smelt-copper",ProductionMode.Quantity,1);
            for(int sec=0;sec<15;sec++)plantView.AdvanceIndustrialSecond();
            plantOk &= plantSession.Inventory.Get("copper-ingot").Quantity==1;
            plantOk &= plantSession.TrySetManufacturingOrder(smelterId,"smelt-iron",ProductionMode.Quantity,1);
            for(int sec=0;sec<15;sec++)plantView.AdvanceIndustrialSecond();
            plantOk &= plantSession.Inventory.Get("iron-ingot").Quantity==1;
            if(System.Environment.GetEnvironmentVariable("TOWER_EXPANSION_MODE")=="required")
                plantOk &= plantView.HasBuildingModel(smelterId);
            if(plantOk)GD.Print("TOWER_P1_SMELTER_OK");
            plantView.SelectBuildType(SettlementManufacturing.RefineryId);plantView.InspectTile(new(5,5));
            plantOk &= plantView.BuildSelected()==BuildResult.Allowed;
            long refineryId=plantSession.BuildingAt(new(5,5))?.Id??0;
            plantOk &= plantSession.TrySetManufacturingOrder(refineryId,"refine-fuel",ProductionMode.Quantity,2);
            for(int sec=0;sec<35;sec++)plantView.AdvanceIndustrialSecond();
            plantOk &= plantSession.Inventory.Get("refined-fuel").Quantity==2 &&
                plantSession.Inventory.Get("refined-fuel").Capacity==8 &&
                plantSession.CheckManufacturing(refineryId)==ManufacturingStatus.OrderComplete;
            if(System.Environment.GetEnvironmentVariable("TOWER_EXPANSION_MODE")=="required")
                plantOk &= plantView.HasBuildingModel(refineryId);
            if(plantOk)GD.Print("TOWER_P1_REFINERY_OK");
            plantOk &= plantSession.TrySetManufacturingOrder(smelterId,"smelt-iron",ProductionMode.Quantity,1);
            for(int sec=0;sec<40;sec++)plantView.AdvanceIndustrialSecond();
            plantView.SelectBuildType(SettlementManufacturing.FactoryId);plantView.InspectTile(new(7,5));
            plantOk &= plantView.BuildSelected()==BuildResult.Allowed;
            long factoryId=plantSession.BuildingAt(new(7,5))?.Id??0;
            plantOk &= plantSession.TrySetManufacturingOrder(factoryId,"make-copper-wire",ProductionMode.Quantity,1);
            for(int sec=0;sec<12;sec++)plantView.AdvanceIndustrialSecond();
            plantOk &= plantSession.Inventory.Get("copper-wire").Quantity==1 &&
                plantSession.Inventory.Get("copper-ingot").Quantity==0;
            plantOk &= plantSession.TrySetManufacturingOrder(factoryId,"make-iron-plate",ProductionMode.Quantity,1);
            for(int sec=0;sec<15;sec++)plantView.AdvanceIndustrialSecond();
            plantOk &= plantSession.Inventory.Get("iron-plate").Quantity==1 &&
                plantSession.Inventory.Get("iron-ingot").Quantity==0;
            if(System.Environment.GetEnvironmentVariable("TOWER_EXPANSION_MODE")=="required")
                plantOk &= plantView.HasBuildingModel(factoryId);
            if(plantOk)GD.Print("TOWER_P1_MANUFACTURING_PLANT_OK");
            // Let the unpowered construction supply chain replenish after
            // the factory build; every generator is still constructed at cost.
            for(int sec=0;sec<40;sec++)plantView.AdvanceIndustrialSecond();
            plantView.SelectBuildType("basic-generator");plantView.InspectTile(new(8,4));
            plantOk &= plantView.BuildSelected()==BuildResult.Allowed;
            long basicId=plantSession.BuildingAt(new(8,4))?.Id??0;
            for(int sec=0;sec<40;sec++)plantView.AdvanceIndustrialSecond();
            plantView.SelectBuildType("solar-panel-station");plantView.InspectTile(new(9,4));
            plantOk &= plantView.BuildSelected()==BuildResult.Allowed;
            long solarId=plantSession.BuildingAt(new(9,4))?.Id??0;
            for(int sec=0;sec<40;sec++)plantView.AdvanceIndustrialSecond();
            plantView.SelectBuildType("oil-power-plant");plantView.InspectTile(new(10,4));
            plantOk &= plantView.BuildSelected()==BuildResult.Allowed;
            long oilPowerId=plantSession.BuildingAt(new(10,4))?.Id??0;
            string displayFingerprint=plantSession.Fingerprint();
            var idlePreview=plantSession.PowerPreview();
            plantOk &= idlePreview.Demand==0 && GridText(plantSession,idlePreview)=="Power idle · Capacity 80" &&
                RecipePowerText(40,idlePreview)=="Recipe power: 40 · Grid idle" &&
                plantSession.Fingerprint()==displayFingerprint;
            plantOk &= plantSession.TrySetManufacturingOrder(factoryId,"make-gears",ProductionMode.Quantity,1);
            var activePreview=plantSession.PowerPreview();
            plantOk &= activePreview.Efficiency==SettlementPower.FullEfficiency &&
                GridText(plantSession,activePreview)=="Power 40/40 · 100% · Capacity 80" &&
                RecipePowerText(40,activePreview)=="Recipe power: 40 · Grid 40/40 · 100%";
            for(int sec=0;sec<12;sec++)plantView.AdvanceIndustrialSecond();
            plantOk &= plantSession.Inventory.Get("gears").Quantity==1;
            if(System.Environment.GetEnvironmentVariable("TOWER_EXPANSION_MODE")=="required")
                plantOk &= plantView.HasBuildingModel(basicId) && plantView.HasBuildingModel(solarId) && plantView.HasBuildingModel(oilPowerId);
            if(plantOk)GD.Print("TOWER_P4_GENERATION_OK");
            plantOk &= plantSession.InstalledPowerCapacity==80 &&
                plantSession.LastPowerTick is { } finalPower && finalPower.Delivery.Served==40 &&
                finalPower.Delivery.RenewableUsed==20 &&
                GridText(plantSession)=="Power idle · Capacity 80" && GridActualText(plantSession).Contains("20");
            if(plantOk)GD.Print("TOWER_POWER_MONITOR_OK");
            // Reuse this validated fixture for the later contextual research UI smoke.
            plantView.Visible=false;plantView.SetWorldInteraction(false);
            if(!plantOk){GD.PushError("P1 stone-processing construction/model/production smoke failed.");GetTree().Quit(1);return;}
            GD.Print("TOWER_P1_STONE_PLANT_OK");
            var sampleCosts=new MaterialAmount[]{new("wood",2),new("processed-stone",3),new("copper",1)};
            string sampleOwned=OwnedMaterialCost(sampleCosts);
            if(MaterialCost(sampleCosts)!="Wood 2 · Processed stone 3 · Copper 1" ||
                !sampleOwned.Contains("Processed stone "+session.Inventory.Get("processed-stone").Quantity+"/3") ||
                RefundText(System.Array.Empty<MaterialAmount>())!=Tr("settlement.no_refund").ToString() ||
                RefundText(new MaterialAmount[]{new("processed-stone",1)})!="Processed stone 1")
            {GD.PushError("Generic industrial material cost/refund smoke failed.");GetTree().Quit(1);return;}
            GD.Print("TOWER_GENERIC_CONSTRUCTION_COST_OK");
            GD.Print("TOWER_INDUSTRIAL_INVENTORY_SCROLL_OK");
            world.SetWorldInteraction(true);
            // Exercise the actual settlement management controls, rather than
            // only applying production orders through the isolated core fixture.
            world.SelectBuildType(SettlementManufacturing.StonePlantId);world.InspectTile(new(6,6));
            bool recipeUiOk=world.BuildSelected()==BuildResult.Allowed;
            for(int sec=0;sec<48;sec++)world.AdvanceIndustrialSecond();
            world.SelectBuildType(SettlementManufacturing.SmelterId);world.InspectTile(new(6,4));
            recipeUiOk &= world.BuildSelected()==BuildResult.Allowed;
            long uiSmelterId=session.BuildingAt(new(6,4))?.Id??0;
            recipeUiOk &= uiSmelterId>0 && center.Visible && recipeChoice.Visible &&
                recipeChoice.ItemCount==2 && recipeChoice.Selected==0 && !recipePreview.Visible;
            if(!recipeUiOk){GD.PushError("Smelter management UI setup failed.");GetTree().Quit(1);return;}
            if(column.GetNodeOrNull<RichTextLabel>("ActiveRecipeReadout") is not {Visible:true} activeRecipeProbe ||
                !activeRecipeProbe.GetParsedText().Contains("Copper 2") ||
                !activeRecipeProbe.GetParsedText().Contains("Copper ingot 1") ||
                activeRecipeProbe.FocusMode!=FocusModeEnum.None || activeRecipeProbe.MouseFilter!=MouseFilterEnum.Ignore ||
                (resourceArt.Find("copper")!=null &&
                    activeRecipeProbe.GetTotalCharacterCount()<=activeRecipeProbe.AccessibilityName.Length))
            {GD.PushError("Workshop does not show a named, material-aware active recipe.");GetTree().Quit(1);return;}
            string beforeDraft=session.Fingerprint();
            recipeUiOk &= dependencyButton.Visible && OpenDependencies() &&
                dependencyLabel.Text.Contains("Copper ingot 1") &&
                dependencyLabel.Text.Contains("Copper 2") && dependencyLabel.Text.Contains("Coal 1") &&
                session.Fingerprint()==beforeDraft;
            dependencyDialog.Hide();
            recipeChoice.Select(1);recipeChoice.EmitSignal("item_selected",1L);
            recipeUiOk &= recipePreview.Visible && recipePreview.GetParsedText().Contains("Iron 2") &&
                recipePreview.GetParsedText().Contains("Iron ingot 1") &&
                session.Fingerprint()==beforeDraft && activeRecipeReadout.GetParsedText().Contains("Copper 2");
            RefreshManagement();
            recipeUiOk &= recipeChoice.Selected==1 && recipePreview.Visible;
            recipeUiOk &= OpenDependencies() && dependencyLabel.Text.Contains("Iron ingot 1") &&
                dependencyLabel.Text.Contains("Iron 2") && !dependencyLabel.Text.Contains("Copper 2") &&
                session.Fingerprint()==beforeDraft;
            dependencyDialog.Hide();
            string gearTree=DependencyText(SettlementManufacturing.GearRecipe);
            recipeUiOk &= gearTree.Contains("Gears 1") && gearTree.Contains("Iron plate 1") &&
                gearTree.Contains("Iron ingot 1") && gearTree.Contains("Iron 2") &&
                gearTree.Contains("Coal 1") && gearTree.Contains("Power demand: 40");

            productionChoice.Select((int)ProductionMode.Paused);
            center.Visible=false;
            applyProduction.EmitSignal(Button.SignalName.Pressed);
            recipeUiOk &= session.Fingerprint()==beforeDraft;
            center.Visible=true;
            applyProduction.EmitSignal(Button.SignalName.Pressed);
            var selectedSmelter=session.BuildingAt(new(6,4));
            recipeUiOk &= selectedSmelter?.RecipeId=="smelt-iron" &&
                selectedSmelter?.Mode==ProductionMode.Paused && !recipePreview.Visible &&
                activeRecipeReadout.GetParsedText().Contains("Iron 2");
            world.SelectBuildType(null);world.ClearInspection();RefreshManagement();
            recipeUiOk &= !recipeChoice.Visible && !recipePreview.Visible && !activeRecipeReadout.Visible &&
                !ApplyProduction() &&
                !dependencyButton.Visible && !OpenDependencies();
            world.InspectTile(new(6,5));
            recipeUiOk &= !recipeChoice.Visible && !recipePreview.Visible && recipeChoice.ItemCount==1;
            world.InspectTile(new(6,4));
            recipeUiOk &= recipeChoice.Visible && recipeChoice.Selected==1 && !recipePreview.Visible &&
                productionChoice.Selected==(int)ProductionMode.Paused;
            if(!recipeUiOk){GD.PushError("Manufacturing recipe draft/apply/reselection smoke failed.");GetTree().Quit(1);return;}
            GD.Print("TOWER_WORKSHOP_RECIPE_ART_OK current_and_draft=true same_quantities=true noninteractive=true");
            GD.Print("TOWER_MANUFACTURING_RECIPE_UI_OK");
            GD.Print("TOWER_INDUSTRIAL_DEPENDENCY_UI_OK");
            // Reuse the fully earned industrial fixture instead of creating
            // another native model tree. Actual controls and payment reducer.
            RemoveChild(world);world.QueueFree();
            session=plantSession;world=plantView;world.Visible=true;
            world.TileSelected+=OnTileSelected;world.InventoryChanged+=RefreshStock;
            world.InventoryChanged+=RefreshProgress;world.IndustrialSecondAdvanced+=RefreshSettlementEvent;
            world.GamepadMenuFocus=buildToggle;world.SetWorldInteraction(true);
            for(int sec=0;sec<120 && session.CheckPowerResearch(factoryId)!=UpgradeResult.Allowed;sec++)
                world.AdvanceIndustrialSecond();
            world.SelectBuildType(null);world.InspectTile(new(7,5));
            bool powerUiOk=center.Visible && upgradeOverview.Visible && !upgradeBranch.Visible;
            upgradeOverview.EmitSignal(Button.SignalName.Pressed);
            powerUiOk &= upgradeBranch.Visible && upgradeBranch.Selected==0;
            upgradeBranch.Select(1);upgradeBranch.EmitSignal("item_selected",1L);
            powerUiOk &= upgradeDetails.Text.Contains("Power savings: 0%") &&
                upgradeDetails.Text.Contains("Next: 10%") && !upgrade.Disabled;
            string beforePowerUi=session.Fingerprint();
            center.Visible=false;upgrade.EmitSignal(Button.SignalName.Pressed);
            powerUiOk &= session.Fingerprint()==beforePowerUi;
            center.Visible=true;upgrade.EmitSignal(Button.SignalName.Pressed);
            var paidFactory=session.BuildingAt(new(7,5));
            powerUiOk &= paidFactory?.PowerEfficiencyNodes==1 && paidFactory.PurchasedNodes==0 &&
                upgradeDetails.Text.Contains("Power savings: 10%") &&
                upgradeDetails.Text.Contains("Next: 20%") && upgrade.Disabled &&
                world.BuildingStarCount(factoryId)==1 && stats.Text.Contains("Recipe power: 36");
            string lockedPowerUi=session.Fingerprint();
            upgrade.EmitSignal(Button.SignalName.Pressed);
            powerUiOk &= session.Fingerprint()==lockedPowerUi;
            world.InspectTile(new(6,4));
            powerUiOk &= !upgradeBranch.Visible && upgradeBranch.Selected==0 && !upgrade.Visible;
            if(!powerUiOk){GD.PushError("Facility electricity research UI smoke failed.");GetTree().Quit(1);return;}
            GD.Print("TOWER_POWER_RESEARCH_UI_OK");
            for(int sec=0;sec<120 && session.CheckMaterialResearch(factoryId)!=UpgradeResult.Allowed;sec++)
                world.AdvanceIndustrialSecond();
            world.InspectTile(new(7,5));upgradeOverview.EmitSignal(Button.SignalName.Pressed);
            upgradeBranch.Select(2);upgradeBranch.EmitSignal("item_selected",2L);
            bool materialUiOk=upgradeBranch.Visible && !upgrade.Disabled &&
                upgradeDetails.Text.Contains("Material savings: 0%") && upgradeDetails.Text.Contains("Next: 10%");
            string beforeMaterialUi=session.Fingerprint();
            center.Visible=false;upgrade.EmitSignal(Button.SignalName.Pressed);
            materialUiOk &= session.Fingerprint()==beforeMaterialUi;
            center.Visible=true;upgrade.EmitSignal(Button.SignalName.Pressed);
            var paidMaterial=session.BuildingAt(new(7,5))!;
            materialUiOk &= paidMaterial.MaterialEfficiencyNodes==1 && paidMaterial.PowerEfficiencyNodes==1 &&
                paidMaterial.PurchasedNodes==0 && IndustrialResearch.DisplayLevel(paidMaterial)==3 &&
                upgradeDetails.Text.Contains("Material savings: 10%") && upgrade.Disabled &&
                stats.Text.Contains("10% material savings") && world.BuildingStarCount(factoryId)==1;
            var prepaid=paidMaterial with {RecipeId="make-gears",MaterialEpochBatches=9};
            var prepaidProbe=RecipeReadout("PrepaidRecipeProbe");
            AddChild(prepaidProbe);
            SetRecipeReadout(prepaidProbe,Tr("settlement.generic_recipe"),prepaid,
                SettlementManufacturing.ActiveRecipe(prepaid).Outputs);
            materialUiOk &= NextIngredientText(prepaid)=="Prepaid (no new ingredients)" &&
                prepaidProbe.GetParsedText().Contains("Prepaid (no new ingredients)") &&
                !prepaidProbe.GetParsedText().Contains("Iron plate") &&
                prepaidProbe.GetParsedText().Contains("Gears 1");
            prepaidProbe.QueueFree();
            string beforeLockedMaterial=session.Fingerprint();
            upgrade.EmitSignal(Button.SignalName.Pressed);
            materialUiOk &= session.Fingerprint()==beforeLockedMaterial;
            recipeChoice.Select(1);recipeChoice.EmitSignal("item_selected",1L);
            materialUiOk &= recipePreview.Visible && recipePreview.GetParsedText().Contains("Changing recipes resets prepaid rounding") &&
                session.Fingerprint()==beforeLockedMaterial;
            world.InspectTile(new(6,4));upgradeOverview.EmitSignal(Button.SignalName.Pressed);
            materialUiOk &= upgradeBranch.Visible && upgradeBranch.Selected==0 && upgradeBranch.IsItemDisabled(1) &&
                !upgradeBranch.IsItemDisabled(2);
            upgradeBranch.Select(2);upgradeBranch.EmitSignal("item_selected",2L);
            materialUiOk &= upgradeDetails.Text.Contains("Material savings: 0%");
            if(!materialUiOk){GD.PushError("Facility material research UI smoke failed.");GetTree().Quit(1);return;}
            GD.Print("TOWER_MATERIAL_RESEARCH_UI_OK");
            var coalUi=session.Buildings.Single(b=>b.TypeId=="basic-generator");
            for(int sec=0;sec<120 && session.CheckFuelResearch(coalUi.Id)!=UpgradeResult.Allowed;sec++)
                world.AdvanceIndustrialSecond();
            world.InspectTile(coalUi.Tile);upgradeOverview.EmitSignal(Button.SignalName.Pressed);
            bool fuelUiOk=upgradeBranch.Visible && upgradeBranch.Selected==0 &&
                upgradeBranch.IsItemDisabled(1) && upgradeBranch.IsItemDisabled(2) &&
                !upgradeBranch.IsItemDisabled(3);
            upgradeBranch.Select(3);upgradeBranch.EmitSignal("item_selected",3L);
            fuelUiOk &= !upgrade.Disabled && upgradeDetails.Text.Contains("Fuel yield: 120") &&
                upgradeDetails.Text.Contains("Next yield: 132");
            var fuelUiStock=session.Inventory;
            string beforeFuelUi=session.Fingerprint();
            long beforeFuelCapacity=session.InstalledPowerCapacity;
            center.Visible=false;upgrade.EmitSignal(Button.SignalName.Pressed);
            fuelUiOk &= session.Fingerprint()==beforeFuelUi;
            center.Visible=true;upgrade.EmitSignal(Button.SignalName.Pressed);
            var paidFuel=session.Buildings.Single(b=>b.Id==coalUi.Id);
            fuelUiOk &= paidFuel.FuelEfficiencyNodes==1 && paidFuel.PurchasedNodes==coalUi.PurchasedNodes &&
                stats.Text.Contains("Yield: 132") && upgradeDetails.Text.Contains("Fuel yield: 132") &&
                upgradeDetails.Text.Contains("Next yield: 144") && upgrade.Disabled &&
                world.BuildingStarCount(coalUi.Id)==1 && session.InstalledPowerCapacity==beforeFuelCapacity;
            foreach(var ingredient in IndustrialResearch.FuelNodeCost(1))
                fuelUiOk &= session.Inventory.Get(ingredient.ResourceId).Quantity==
                    fuelUiStock.Get(ingredient.ResourceId).Quantity-ingredient.Quantity;
            string lockedFuelUi=session.Fingerprint();
            upgrade.EmitSignal(Button.SignalName.Pressed);
            fuelUiOk &= session.Fingerprint()==lockedFuelUi;
            var solarUi=session.Buildings.Single(b=>b.TypeId=="solar-panel-station");
            world.InspectTile(solarUi.Tile);upgradeOverview.EmitSignal(Button.SignalName.Pressed);
            fuelUiOk &= !upgradeBranch.Visible && upgradeBranch.Selected==0 && upgradeBranch.IsItemDisabled(3);
            if(!fuelUiOk){GD.PushError("Generator fuel research UI smoke failed.");GetTree().Quit(1);return;}
            GD.Print("TOWER_FUEL_RESEARCH_UI_OK");
            string beforeIndustryUi=session.Fingerprint();
            bool industryUiOk=OpenIndustryMonitor() && statistics.Visible && monitorTabs.GetTabCount()==5 &&
                monitorOverview.Text.Contains("Observed:") && monitorResources.Text.Contains("Wood") &&
                monitorResources.Text.Contains("Actual/min") && facilityRows.GetChildren().OfType<HBoxContainer>().Any(line=>line.GetChild<Label>(0).Text.Contains("Basic Generator") &&
                    line.GetChild<Label>(0).Text.Contains("Projected generation:")) &&
                monitorLifetime.Text.Length>0 && monitorAdvice.Text.Contains("Suggestions only");
            monitorTabs.CurrentTab=4;
            monitorRefresh.EmitSignal(Button.SignalName.Pressed);
            industryUiOk &= monitorTabs.CurrentTab==4 && monitorAdvice.Text.Length>0 && session.Fingerprint()==beforeIndustryUi;
            statistics.Hide();
            industryUiOk &= !RefreshIndustryMonitor() && session.Fingerprint()==beforeIndustryUi;
            var reportFixture=new OfflineProductionReport(60,60,0,System.Array.Empty<OfflineMaterialChange>(),
                System.Array.Empty<OfflineWorkshopStatus>(),System.Array.Empty<string>())
                {GrossMaterialFlow=new[]{new IndustrialMaterialFlow("coal",3,3)},PowerShortageSeconds=4};
            string formattedReport=OfflineSummaryText(reportFixture);
            industryUiOk &= formattedReport.Contains("Coal: +3 / -3 / net 0") &&
                formattedReport.Contains("Power shortage duration:");
            industryUiOk &= OpenIndustryMonitor();
            monitorTabs.CurrentTab=2;
            var issueFilter=statistics.FindChild("ConstrainedFacilitiesOnly",true,false) as CheckButton;
            Button? Locate(long id)=>statistics.FindChild($"LocateFacility{id}",true,false) as Button;
            if(issueFilter==null || Locate(coalUi.Id)==null || Locate(solarUi.Id)==null)
            {GD.PushError("Industry monitor lacks constraint filtering or facility map controls.");GetTree().Quit(1);return;}
            var manualSnapshot=session.InspectIndustry();
            var expectedConstrained=manualSnapshot.Facilities.Where(row=>row.Condition is
                IndustrialFacilityCondition.MissingInputs or IndustrialFacilityCondition.StorageFull or
                IndustrialFacilityCondition.StartingReserve or IndustrialFacilityCondition.SharedMaterialConstraint or
                IndustrialFacilityCondition.PowerShortage or IndustrialFacilityCondition.FuelUnavailable)
                .Select(row=>row.FacilityId).ToHashSet();
            industryUiOk &= expectedConstrained.Count>0 && expectedConstrained.Count<manualSnapshot.Facilities.Count &&
                manualSnapshot.Facilities.All(row=>Locate(row.FacilityId)!=null);
            var accessibleLocator=Locate(coalUi.Id)!;
            industryUiOk &= accessibleLocator.AccessibilityName.Contains("Basic Generator");
            issueFilter.ButtonPressed=true;
            industryUiOk &= manualSnapshot.Facilities.All(row=>
                (Locate(row.FacilityId)!=null)==expectedConstrained.Contains(row.FacilityId));
            monitorRefresh.EmitSignal(Button.SignalName.Pressed);
            industryUiOk &= issueFilter.ButtonPressed && monitorTabs.CurrentTab==2 &&
                manualSnapshot.Facilities.All(row=>(Locate(row.FacilityId)!=null)==expectedConstrained.Contains(row.FacilityId));
            issueFilter.ButtonPressed=false;
            buildPanel.Visible=true;
            world.SelectBuildType("lumber");
            world.PanCameraTo(new Vector3(-1000,0,-1000));
            var activeCamera=world.GetViewport().GetCamera3D()!;
            var previousCameraPosition=activeCamera.Position;
            var previousZoom=activeCamera.Size;
            Locate(coalUi.Id)!.EmitSignal(Button.SignalName.Pressed);
            industryUiOk &= !statistics.Visible && !buildPanel.Visible && world.SelectedBuildType==null &&
                world.SelectedBuilding?.Id==coalUi.Id && world.SelectedTile==coalUi.Tile &&
                activeCamera.Position!=previousCameraPosition && activeCamera.Size==previousZoom &&
                management.Text.Contains("Basic Generator") && session.Fingerprint()==beforeIndustryUi;
            Locate(solarUi.Id)!.EmitSignal(Button.SignalName.Pressed);
            industryUiOk &= world.SelectedBuilding?.Id==coalUi.Id && session.Fingerprint()==beforeIndustryUi;
            industryUiOk &= OpenIndustryMonitor();
            monitorTabs.CurrentTab=2;
            Locate(solarUi.Id)!.EmitSignal(Button.SignalName.Pressed);
            industryUiOk &= !statistics.Visible && world.SelectedBuilding?.Id==solarUi.Id &&
                world.SelectedTile==solarUi.Tile && session.Fingerprint()==beforeIndustryUi;
            if(!industryUiOk){GD.PushError("Industry monitoring and offline report UI smoke failed.");GetTree().Quit(1);return;}
            GD.Print($"TOWER_INDUSTRIAL_MONITOR_UI_OK mapped=2 constrained={expectedConstrained.Count} facilities={manualSnapshot.Facilities.Count}");
            // Real paid road construction via the catalog and contextual
            // removal handlers, without altering the earlier industrial tests.
            var roadTile=new SettlementTile(8,6);
            for(int sec=0;sec<120 && session.CheckRoad(roadTile)!=BuildResult.Allowed;sec++)
                world.AdvanceIndustrialSecond();
            categoryChoice.Select(4);PopulateCategory(4);
            buildPanel.Visible=true;
            catalogButtons[SettlementView.RoadBuildType].EmitSignal(Button.SignalName.Pressed);
            world.InspectTile(roadTile);
            var beforeRoad=session.Inventory;
            bool roadOk=!build.Disabled && cost.GetParsedText().Contains("Wood");
            build.EmitSignal(Button.SignalName.Pressed);
            roadOk &= session.HasRoad(roadTile) && world.RenderedRoads==1 && build.Disabled &&
                session.Inventory.Get("wood").Quantity==beforeRoad.Get("wood").Quantity-1 &&
                session.Inventory.Get("stone").Quantity==beforeRoad.Get("stone").Quantity-1;
            world.SelectBuildType(null);world.InspectTile(roadTile);
            roadOk &= center.Visible && removeRoad.Visible && stats.Text.Contains("Connected");
            removeRoad.EmitSignal(Button.SignalName.Pressed);
            roadOk &= roadDialog.Visible && roadDialog.DialogText.Contains("Road tiles disconnected:") &&
                roadDialog.DialogText.Contains("Manufacturers losing bonus:") &&
                session.HasRoad(roadTile);
            roadDialog.EmitSignal("confirmed");roadDialog.Hide();
            roadOk &= !session.HasRoad(roadTile) && world.RenderedRoads==0 &&
                !removeRoad.Visible && session.Inventory.Get("wood").Quantity==beforeRoad.Get("wood").Quantity-1;
            categoryChoice.Select(0);PopulateCategory(0);buildPanel.Visible=false;
            if(!roadOk){GD.PushError("Optional road construction UI smoke failed.");GetTree().Quit(1);return;}
            GD.Print("TOWER_ROAD_UI_OK");
            // Cosmetic road activity must not affect the settlement reducer.
            // A single connected tile has no edge to animate.
            var cartA=new SettlementTile(8,6);
            var cartB=new SettlementTile(9,6);
            if(!world.VerifyRoadMeshVariants() || !world.VerifyRoadSurfaceMaterials()){GD.PushError("Road grid mesh variants failed.");GetTree().Quit(1);return;}
            bool cartOk=world.RenderedRoadVehicles==0;
            foreach(var tile in new[]{cartA,cartB})
            {
                for(int sec=0;sec<240 && session.CheckRoad(tile)!=BuildResult.Allowed;sec++)
                    world.AdvanceIndustrialSecond();
                string roadBefore=session.Fingerprint();
                world.SelectBuildType(SettlementView.RoadBuildType);world.InspectTile(tile);
                var ghost=world.GetNodeOrNull<Node3D>("RoadPlacementPreview");
                bool joined=tile==cartB;
                bool ghostOk=ghost is { Visible:true } && ghost.GetChildCount()==5 &&
                    ghost.GetChild(0) is MeshInstance3D candidate && candidate.Visible &&
                    candidate.GetAabb().Size.X==(joined?.875f:.75f) &&
                    ghost.GetChild<MeshInstance3D>(4).Visible==joined &&
                    ghost.GetChildren().OfType<MeshInstance3D>().Count(node=>node.Visible)==(joined?2:1) &&
                    session.Fingerprint()==roadBefore;
                if(!ghostOk || world.SelectionOutlineVisible)
                {GD.PushError("Road shape or joins are obscured by the generic grid outline.");GetTree().Quit(1);return;}
                if(joined)
                {
                    world.ClearInspection();
                    cartOk &= !ghost!.Visible && session.Fingerprint()==roadBefore && world.RoadMeshHasClosedEdge(cartA,1);
                    world.InspectTile(tile);
                }
                cartOk &= world.BuildSelected()==BuildResult.Allowed && !ghost!.Visible && world.SelectionOutlineVisible;
            }
            GD.Print("TOWER_ROAD_PLACEMENT_PREVIEW_OK isolated=true connected=true occupied_hidden=true clear_safe=true");
            world.SelectBuildType(null);
            if(!world.RoadMeshesMeet(cartA,cartB)){GD.PushError("Real road cells do not meet at shared edge.");GetTree().Quit(1);return;}
            string inspectRoadBefore=session.Fingerprint();
            world.SetFootprint(true);world.RotateFootprint();
            foreach(var road in new[]{cartA,cartB})
            {
                world.InspectTile(road);
                if(world.SelectionOutlineVisible || !world.VerifyInstalledRoadOutline(road) || !removeRoad.Visible ||
                    selection.Text!=Tr("settlement.road") || session.Fingerprint()!=inspectRoadBefore)
                {
                    GD.PushError($"Road inspection must identify the installed road, not draw a generic blocking footprint. selected={road} status={selection.Text}");
                    GetTree().Quit(1);return;
                }
            }
            var installedRoadMark=world.GetNodeOrNull<MeshInstance3D>("InstalledRoadInspection");
            world.SelectBuildType(SettlementView.RoadBuildType);
            if(installedRoadMark?.Visible!=false || !world.SelectionOutlineVisible)
            {GD.PushError("Installed road outline appeared in build mode.");GetTree().Quit(1);return;}
            world.SelectBuildType(null);
            world.ClearInspection();
            if(installedRoadMark.Visible || world.SelectionOutlineVisible)
            {GD.PushError("Road outline remained after clearing.");GetTree().Quit(1);return;}
            world.RotateFootprint();world.SetFootprint(false);
            GD.Print("TOWER_INSTALLED_ROAD_INSPECTION_OK exact_masks=16 label=true clear=true");
            string cartBefore=session.Fingerprint();
            var cartStart=world.FirstRoadVehiclePosition;
            world.UpdateRoadVehicles(1);
            cartOk &= world.RenderedRoadVehicles==1 && world.RenderedRoadVehicleStyle==session.InspectTransportVehicleStyle() && cartStart.HasValue &&
                world.FirstRoadVehiclePosition.HasValue && cartStart!=world.FirstRoadVehiclePosition &&
                session.Fingerprint()==cartBefore;
            world.SetWorldInteraction(false);
            var hiddenCart=world.FirstRoadVehiclePosition;
            world.UpdateRoadVehicles(1);
            cartOk &= world.FirstRoadVehiclePosition==hiddenCart && session.Fingerprint()==cartBefore;
            world.SetWorldInteraction(true);
            world.InspectTile(cartB);
            cartOk &= world.RemoveSelectedRoad(cartB) && world.RenderedRoadVehicles==0 && !installedRoadMark.Visible;
            if(!world.RoadMeshHasClosedEdge(cartA,1)){GD.PushError("Road edge still open after removing its neighbor.");GetTree().Quit(1);return;}
            world.InspectTile(cartA);
            cartOk &= world.RemoveSelectedRoad(cartA) && world.RenderedRoads==0;
            if(!cartOk){GD.PushError("Cosmetic connected road activity smoke failed.");GetTree().Quit(1);return;}
            GD.Print("TOWER_ROAD_ACTIVITY_UI_OK");
            GD.Print("TOWER_ROAD_EXACT_GRID_SEAMS_OK");
            if(!SettlementView.VerifyPointerMapNavigation(this))
            {GD.PushError("Pointer map navigation regression.");GetTree().Quit(1);return;}
            if(!SettlementView.VerifyVegetationTargeting(this))
            {GD.PushError("Vegetation targeting regression.");GetTree().Quit(1);return;}
            var existingCamera=GetViewport().GetCamera3D();
            var frontier=new SettlementView{Session=new SettlementSession(expandedWorld:true,riverFrontier:true),Visible=false};
            AddChild(frontier);
            bool riverViewOk=frontier.IsReady && frontier.RenderedRiverChunks==10 &&
                frontier.VerifyRiverSeam(new(0,-2),new(1,-2)) &&
                frontier.VerifyRiverSeam(new(-1,-1),new(0,-1)) &&
                frontier.VerifyRiverSeam(new(0,-2),new(0,-1)) &&
                !frontier.VerifyRiverSeam(new(0,-2),new(0,0)) && frontier.VerifyBridgeArt() && frontier.VerifyRiverMaterialFit();
            bool hydroViewOk=frontier.VerifyHydroModelFootprint();
            bool bridgePreviewOk=frontier.VerifyBridgePlacementPreview() && frontier.VerifyInstalledBridgeInspection();
            bool hydroOutlineOk=frontier.VerifyHydroSelectionOutline();
            bool biomeFit=frontier.VerifyBiomeFit() && frontier.VerifyOwnedGridSeams() && world.VerifyOwnedGridSeams();
            bool knollFit=frontier.VerifyRockKnolls();
            bool depositsFit=frontier.VerifyDepositFallbackFit();
            bool vegetationFit=frontier.VerifyVegetationArtFit();
            RemoveChild(frontier);frontier.QueueFree();existingCamera?.MakeCurrent();
            if(!riverViewOk){GD.PushError("Settlement frontier river mesh/flow seam smoke failed.");GetTree().Quit(1);return;}
            GD.Print("TOWER_RIVER_TERRAIN_NATIVE_OK");
            if(!SettlementRiverBendMesh.Verify()){GD.PushError("Settlement bend mesh grid proof failed.");GetTree().Quit(1);return;}
            GD.Print("TOWER_RIVER_BEND_MESH_NATIVE_OK");
            var bendView=new SettlementView{Session=new SettlementSession(expandedWorld:true,
                riverFrontier:true,riverBends:true),Visible=false};
            AddChild(bendView);
            bool bentWorldOk=bendView.VerifyOwnedGridSeams() && bendView.VerifyBentRenderFit() && bendView.VerifyHydroSelectionOutline() && bendView.VerifyInstalledBridgeInspection();
            RemoveChild(bendView);bendView.QueueFree();existingCamera?.MakeCurrent();
            if(!bentWorldOk){GD.PushError("Playable bend terrain fit failed.");GetTree().Quit(1);return;}
            GD.Print("TOWER_RIVER_BEND_WORLD_NATIVE_OK");
            if(!SettlementView.VerifyCrossingTraffic(this,false) || !SettlementView.VerifyCrossingTraffic(this,true))
            {GD.PushError("Connected bridge traffic regression.");GetTree().Quit(1);return;}
            GD.Print("TOWER_BRIDGE_ART_NATIVE_OK");
            if(!hydroViewOk){GD.PushError("Hydro footprint and rotor smoke failed.");GetTree().Quit(1);return;}
            GD.Print("TOWER_HYDRO_MODEL_NATIVE_OK");
            if(!bridgePreviewOk || !hydroOutlineOk)
            {GD.PushError($"Placement preview verification failed: bridge={bridgePreviewOk}, hydro={hydroOutlineOk}.");GetTree().Quit(1);return;}
            GD.Print("TOWER_BRIDGE_PLACEMENT_NATIVE_OK");
            GD.Print("TOWER_HYDRO_SELECTION_NATIVE_OK");
            if(!biomeFit || !knollFit || !depositsFit || !vegetationFit)
            {GD.PushError($"Terrain asset fit failed: biome={biomeFit}, knolls={knollFit}, deposits={depositsFit}, vegetation={vegetationFit}.");GetTree().Quit(1);return;}
            GD.Print("TOWER_GRID_FIT_BIOMES_OK");
            GD.Print("TOWER_GRID_FIT_KNOLLS_OK");
            GD.Print("TOWER_DEPOSIT_ASSET_FIT_OK");
            GD.Print("TOWER_VEGETATION_ART_FIT_OK");
            // Final isolated native purchase witness. Earn the same real T1
            // victory as the deterministic campaign checks, without grants.
            // Replace the disposable smoke world only after all earlier tests.
            {
                var landBuyer=new SettlementSession(stagedIndustrialUnlocks:true,expandedWorld:true,worldSeed:123);
                bool landOk=landBuyer.TryBuild("lumber",new(4,3))==BuildResult.Allowed &&
                    landBuyer.TryBuild("quarry",new(13,3))==BuildResult.Allowed;
                var seedBattle=landBuyer.BeginStarterExpedition()??throw new System.InvalidOperationException("Territory seed expedition refused.");
                for(int i=0;i<2;i++)
                {
                    landOk &= seedBattle.StartWave();
                    seedBattle.AdvanceHost(System.TimeSpan.FromSeconds(30));
                    landOk &= landBuyer.SyncExpeditionRewards();
                }
                seedBattle.Withdraw();landOk &= landBuyer.FinishExpedition();
                for(int branch=0;branch<2;branch++)
                {
                    landBuyer.AdvanceOffline(30);
                    landOk &= landBuyer.TryResearchStarter(branch)==UpgradeResult.Allowed;
                }
                landBuyer.AdvanceOffline(30);
                landOk &= landBuyer.TryUpgradeHeadquarters()==UpgradeResult.Allowed;
                foreach(var attribute in new[]{HeadquartersAttribute.MaximumHealth,HeadquartersAttribute.Regeneration,
                    HeadquartersAttribute.TowerDamage,HeadquartersAttribute.TowerAttackSpeed,
                    HeadquartersAttribute.ResourceYield,HeadquartersAttribute.EnemyCoins})
                {
                    landBuyer.AdvanceOffline(30);
                    landOk &= landBuyer.TryUpgradeCombat(attribute)==UpgradeResult.Allowed;
                }
                var landBattle=landBuyer.BeginStarterExpedition()??throw new System.InvalidOperationException("Territory earning expedition refused.");
                var positions=new BattlefieldPoint[]{new(2000,4500),new(4000,1500),new(6000,4500),new(6500,8500),
                    new(9500,8500),new(9500,10500),new(12000,10500),new(14500,13500),
                    new(16500,10500),new(19500,9500),new(19500,5500),new(22000,5500),
                    new(22000,8500),new(10000,13500),new(4500,1500),new(2000,1500),new(6000,1500),new(6500,6500)};
                int nextPosition=0;
                for(int waveIndex=0;waveIndex<11 && !landBattle.IsTerminal;waveIndex++)
                {
                    while(landBattle.Coins>=BattleTowerCatalog.Starter.Cost && nextPosition<positions.Length)
                        landBattle.TryPlaceTower(BattleTowerCatalog.Starter.Id,positions[nextPosition++]);
                    foreach(var tower in landBattle.Towers.ToArray())
                        for(int branch=0;branch<2;branch++)
                            if(landBattle.CheckTowerUpgrade(tower.Id,branch)==TowerUpgradeResult.Allowed)
                                landBattle.TryUpgradeTower(tower.Id,branch);
                    landOk &= landBattle.StartWave();
                    landBattle.AdvanceHost(System.TimeSpan.FromSeconds(100));
                    landBuyer.SyncExpeditionRewards();
                }
                landOk &= landBattle.Phase==ExpeditionPhase.Completed && landBuyer.Gems==3 && landBuyer.HighestStarterVictory==1;
                landOk &= landBuyer.FinishExpedition();
                if(!landOk){GD.PushError("Territory earned-victory fixture failed.");GetTree().Quit(1);return;}
                RemoveChild(world);world.QueueFree();
                session=landBuyer;
                world=new SettlementView {Session=session};
                AddChild(world);
                world.TileSelected+=OnTileSelected;
                world.InventoryChanged+=RefreshStock;
                world.InventoryChanged+=RefreshProgress;
                world.IndustrialSecondAdvanced+=RefreshSettlementEvent;
                world.GamepadMenuFocus=buildToggle;
                RefreshStock();RefreshProgress();RefreshSettlementEvent();
                string beforeBiomeInspection=session.Fingerprint();
                // Use the existing earned native fixture to avoid adding a
                // second expanded scene or an extra large asset allocation.
                var expectedTrees=0;
                for(int z=session.Region.MinimumTile;z<session.Region.MaximumTileExclusive;z++)
                    for(int x=session.Region.MinimumTile;x<session.Region.MaximumTileExclusive;x++)
                        if(session.Region.TerrainAt(new(x,z))==SettlementTerrain.Vegetation)expectedTrees++;
                bool expandedViewOk=world.IsReady && world.RenderedGroundPlots==25 && world.RenderedBiomeSurfaces==25 &&
                    world.BiomeSurfaceBuilds==25 && world.RenderedDeposits==30 && world.RenderedVegetation==expectedTrees;
                world.PanCameraTo(new Vector3(-1000,0,1000));
                expandedViewOk &= world.CameraFocus==new Vector3(-24,0,40);
                world.PanCameraTo(new Vector3(1000,0,-1000));
                expandedViewOk &= world.CameraFocus==new Vector3(40,0,-24);
                world.SetCameraZoom(1000);expandedViewOk &= world.CameraZoom==76f;
                world.SetCameraZoom(1);expandedViewOk &= world.CameraZoom==8f;
                world.ResetCamera();expandedViewOk &= world.CameraFocus==new Vector3(8,0,8) && world.CameraZoom==24f;
                foreach(var corner in new[]{new SettlementTile(-32,-32),new SettlementTile(47,-32),
                    new SettlementTile(-32,47),new SettlementTile(47,47)})
                    expandedViewOk &= world.InspectTile(corner)==PlacementResult.Unowned && world.SelectionOutlineVisible &&
                        world.SelectedTerritory?.Plot==StartingRegion.PlotOf(corner);
                expandedViewOk &= world.InspectTile(new(48,47))==PlacementResult.OutsidePreview &&
                    !world.SelectionOutlineVisible && world.SelectedTerritory==null;
                expandedViewOk &= world.InspectTile(new(-33,-32))==PlacementResult.OutsidePreview &&
                    !world.SelectionOutlineVisible && world.SelectedTerritory==null;
                expandedViewOk &= session.Fingerprint()==beforeBiomeInspection;
                if(!expandedViewOk){GD.PushError("Expanded settlement surface/deposit/camera/boundary smoke failed.");GetTree().Quit(1);return;}
                GD.Print("TOWER_EXPANDED_WORLD_VIEW_OK plots=25 deposits=30");
                world.InspectTile(new(-8,-8));
                landOk &= center.Visible && territoryInfo.Text.Contains("Frozen uplands") && territoryInfo.Text.Contains(pinNames["coal"]) &&
                    territoryBuy.Disabled && session.Territories.Plots.Single(p=>p.Plot==new SettlementTile(-1,-1)).RequiredLevel==4;
                world.InspectTile(new(-8,24));
                landOk &= center.Visible && territoryInfo.Text.Contains("Arid plains") && territoryInfo.Text.Contains(pinNames["oil"]) &&
                    territoryBuy.Disabled && session.Territories.Plots.Single(p=>p.Plot==new SettlementTile(-1,1)).RequiredLevel==5 &&
                    session.Fingerprint()==beforeBiomeInspection && world.RenderedBiomeSurfaces==25 && world.BiomeSurfaceBuilds==25;
                world.InspectTile(new(16,5));
                var beforePurchase=session.Fingerprint();
                landOk &= center.Visible && territoryBuy.Visible && !territoryBuy.Disabled && world.RenderedOwnedPlots==1 &&
                    world.RenderedBiomeSurfaces==25 && world.BiomeSurfaceBuilds==25;
                territoryBuy.EmitSignal(Button.SignalName.Pressed);
                landOk &= territoryDialog.Visible && territoryDialog.DialogText.Contains("No keys or collectible rewards") && pendingTerritory==new SettlementTile(1,0);
                territoryDialog.EmitSignal(ConfirmationDialog.SignalName.Canceled);territoryDialog.Hide();
                territoryDialog.EmitSignal(ConfirmationDialog.SignalName.Confirmed);
                landOk &= pendingTerritory==null && session.Fingerprint()==beforePurchase;
                territoryBuy.EmitSignal(Button.SignalName.Pressed);
                world.InspectTile(new(-1,5));
                territoryDialog.EmitSignal(ConfirmationDialog.SignalName.Confirmed);territoryDialog.Hide();
                landOk &= session.Fingerprint()==beforePurchase && pendingTerritory==null;
                world.InspectTile(new(16,5));
                territoryBuy.EmitSignal(Button.SignalName.Pressed);
                territoryDialog.EmitSignal(ConfirmationDialog.SignalName.Confirmed);territoryDialog.Hide();
                landOk &= session.Territories.PolicyVersion==TerritoryLedger.ExpandedWorldVersion &&
                    session.Territories.Reveal(new(1,0)) is TerritoryReveal nativeBiomeReveal &&
                    nativeBiomeReveal.RichnessPercent>=110 && nativeBiomeReveal.RichnessPercent<=150 &&
                    territoryInfo.Text.Contains(string.Format(Tr("settlement.territory_owned"),nativeBiomeReveal.RichnessPercent)) &&
                    session.Gems==2 && session.Territories.Owns(new(1,0)) && world.RenderedOwnedPlots==2 &&
                    session.Region.OwnsTile(new(16,5)) && territoryInfo.Text.Contains("Richness") && !territoryBuy.Visible &&
                    currencyLabel.Text==string.Format(Tr("settlement.earned_currencies"),session.Experience,session.Keys,session.Gems);
                string afterPurchase=session.Fingerprint();
                territoryDialog.EmitSignal(ConfirmationDialog.SignalName.Confirmed);
                world.RefreshTerritoryArt();world.RefreshTerritoryArt();
                landOk &= session.Fingerprint()==afterPurchase && world.RenderedOwnedPlots==2 &&
                    world.RenderedBiomeSurfaces==25 && world.BiomeSurfaceBuilds==26;
                if(!landOk){GD.PushError("Territory successful purchase/cancel/stale selection/visual refresh smoke failed.");GetTree().Quit(1);return;}
                GD.Print("TOWER_TERRITORY_PURCHASE_OK earned=3 spent=1 remaining=2 owned=2");
                var outerUiPlot=new SettlementTile(2,0);
                var outerUiPreview=session.Territories.Plots.Single(p=>p.Plot==outerUiPlot);
                var outerUiDeposit=outerUiPreview.Deposit;
                var outerUiSite=new SettlementTile(outerUiDeposit.Tile.X+1,outerUiDeposit.Tile.Z);
                world.InspectTile(outerUiDeposit.Tile);
                bool outerLocked=territoryInfo.Visible && territoryBuy.Visible && territoryBuy.Disabled &&
                    territoryInfo.Text.Contains(pinNames[outerUiDeposit.ResourceId]) &&
                    territoryInfo.Text.Contains(string.Format(Tr("settlement.territory_victory"),2)) &&
                    !territoryInfo.Text.Contains("Richness") && session.Territories.Reveal(outerUiPlot)==null &&
                    session.CheckBuild(outerUiDeposit.ResourceId=="wood"?"lumber":"quarry",outerUiSite)==BuildResult.InvalidTerrain;
                territoryBuy.EmitSignal(Button.SignalName.Pressed);
                territoryDialog.EmitSignal(ConfirmationDialog.SignalName.Confirmed);
                outerLocked &= pendingTerritory==null && session.Fingerprint()==afterPurchase;
                if(!outerLocked){GD.PushError("Outer territory locked preview smoke failed.");GetTree().Quit(1);return;}
                // Advance the disposable session to the next event, including
                // full storage where InventoryChanged need not fire.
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
                    RequireStagedUi(!build.Disabled && cost.GetParsedText().Contains("Iron ingot"),"regional construction ready");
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
                    RequireStagedUi(move.Disabled && world.VisibleRegionalCoverageTiles==0 &&
                        management.Text.Contains("Moving:") && stats.Text=="Occupied building footprint","occupied destination rejected");
                    move.EmitSignal(Button.SignalName.Pressed);
                    RequireStagedUi(session.Fingerprint()==beforeMove && world.IsMoving,"invalid move is atomic");
                    cancelMove.EmitSignal(Button.SignalName.Pressed);
                    RequireStagedUi(!world.IsMoving && world.MovingRegionalOrigin==null && !cancelMove.Visible &&
                        world.SelectedTile==regionalTile && world.SelectedRegionalCenter!=null &&
                        world.VisibleRegionalCoverageTiles>0,"regional cancel restores the source and its actual coverage");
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
                    world.InspectTile(StartingRegion.TowerResearchOrigin);
                    researchBranch.Select(5);
                    RefreshManagement();
                    long beforeAntiAirGold=session.Inventory.Get("gold").Quantity;
                    RequireStagedUi(!researchBuy.Disabled && startingResearchCost.Visible,"outer ready anti-air research");
                    researchBuy.EmitSignal(Button.SignalName.Pressed);
                    RequireStagedUi(session.AntiAirUnlocked && researchBuy.Disabled && !startingResearchCost.Visible &&
                        researchRecipe.Text.Contains("Flying targets only",System.StringComparison.Ordinal) &&
                        !researchRecipe.Text.Contains("Starter",System.StringComparison.Ordinal) &&
                        session.Inventory.Get("gold").Quantity==beforeAntiAirGold-20,"outer anti-air unlock has distinct real completion");
                    researchBranch.Select(0);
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
            if(artStatus.GetParent()!=menuRows || !artStatus.Text.Contains(displayRevision) ||
                !artStatus.Text.Contains($"{resourceArt.LoadedCount}/{ResourceIconQa.Expected.Length}"))
            {GD.PushError("Build and inventory art status is missing from the menu.");GetTree().Quit(1);return;}
            GD.Print($"TOWER_BUILD_ART_STATUS_OK build={displayRevision} inventory={resourceArt.LoadedCount}/{ResourceIconQa.Expected.Length}");
            RefreshDepositArtStatus();
            if(depositArtStatus.GetParent()!=menuRows || depositArtStatus.Text!=string.Format(Tr("settlement.deposit_art_status"),
                world.VisibleBundledDepositKindCount,SettlementView.PackagedDepositKindCount))
            { GD.PushError("Deposit art menu status did not reflect the active scene.");GetTree().Quit(1);return; }
            GD.Print($"TOWER_DEPOSIT_ART_MENU_OK kinds={world.VisibleBundledDepositKindCount} packaged={SettlementView.PackagedDepositKindCount}");
            if(terrainArtStatus.Text!=world.TerrainArtStatus ||
                terrainArtStatus.Visible!=(world.TerrainArtStatus.Length>0))
            {GD.PushError("Terrain art menu did not reflect the loaded surfaces.");GetTree().Quit(1);return;}
            var runOrigin=Enumerable.Range(0,16)
                .SelectMany(z=>Enumerable.Range(0,13).Select(x=>new SettlementTile(x,z)))
                .First(t=>Enumerable.Range(0,3).All(n=>
                    session.CheckPlacement(new(t.X+n,t.Z),1,1,false)==PlacementResult.Allowed));
            var runEnd=new SettlementTile(runOrigin.X+2,runOrigin.Z);
            for(int sec=0;sec<150 && session.PreviewRoadRun(runOrigin,runEnd).Result!=BuildResult.Allowed;sec++)
                world.AdvanceIndustrialSecond();
            categoryChoice.Select(4);PopulateCategory(4);
            buildPanel.Visible=true;
            catalogButtons[SettlementView.RoadBuildType].EmitSignal(Button.SignalName.Pressed);
            world.InspectTile(runOrigin);
            var runFingerprint=session.Fingerprint();
            int runRoads=world.RenderedRoads;
            long runWood=session.Inventory.Get("wood").Quantity;
            long runStone=session.Inventory.Get("stone").Quantity;
            roadRunToggle.EmitSignal(Button.SignalName.Pressed);
            world.InspectTile(new(runEnd.X,runEnd.Z+1));
            bool runOk=build.Disabled && world.VisibleRoadRunPieces==0 &&
                buildStatus.Text.Contains("same row or column") && roadRunTurn.Visible && session.Fingerprint()==runFingerprint;
            build.EmitSignal(Button.SignalName.Pressed);
            runOk &= session.Fingerprint()==runFingerprint;
            roadRunToggle.EmitSignal(Button.SignalName.Pressed);
            runOk &= world.RoadRunStart==null && world.VisibleRoadRunPieces==0 && session.Fingerprint()==runFingerprint;
            world.InspectTile(runOrigin);
            roadRunToggle.EmitSignal(Button.SignalName.Pressed);
            world.InspectTile(runEnd);
            runOk &= world.VisibleRoadRunPieces==3 && !build.Disabled && build.Text=="Build road run" &&
                buildStatus.Text.Contains("3 new road tiles") && cost.GetParsedText().Contains("Wood") &&
                session.Fingerprint()==runFingerprint;
            build.EmitSignal(Button.SignalName.Pressed);
            runOk &= world.RoadRunStart==null && world.VisibleRoadRunPieces==0 && world.RenderedRoads==runRoads+3 &&
                buildStatus.Text=="A road is already built on this tile." && selection.Text=="Basic road" &&
                session.Inventory.Get("wood").Quantity==runWood-3 && session.Inventory.Get("stone").Quantity==runStone-3 &&
                world.RoadMeshesMeet(runOrigin,new(runOrigin.X+1,runOrigin.Z)) &&
                world.RoadMeshesMeet(new(runOrigin.X+1,runOrigin.Z),runEnd);
            if(!runOk){GD.PushError("Straight road run controls, atomic purchase or mesh seams failed.");GetTree().Quit(1);return;}
            var bendSource=Enumerable.Range(0,15).SelectMany(z=>Enumerable.Range(0,15).Select(x=>new SettlementTile(x,z)))
                .First(t=>new[]{t,new SettlementTile(t.X+1,t.Z),new SettlementTile(t.X,t.Z+1),new SettlementTile(t.X+1,t.Z+1)}
                    .All(t=>session.CheckPlacement(t,1,1,false)==PlacementResult.Allowed));
            var bendTarget=new SettlementTile(bendSource.X+1,bendSource.Z+1);
            var bendRow=new SettlementTile(bendTarget.X,bendSource.Z);
            var bendCol=new SettlementTile(bendSource.X,bendTarget.Z);
            for(int sec=0;sec<120 && session.PreviewRoadRun(bendSource,bendTarget,SettlementSession.RoadRunTurn.RowFirst).Result!=BuildResult.Allowed;sec++)
                world.AdvanceIndustrialSecond();
            world.InspectTile(bendSource);
            var bendFingerprint=session.Fingerprint();
            roadRunToggle.EmitSignal(Button.SignalName.Pressed);
            world.InspectTile(bendTarget);
            bool bendOk=build.Disabled && roadRunTurn.Visible && world.VisibleRoadRunPieces==0;
            roadRunTurn.EmitSignal(Button.SignalName.Pressed);
            bendOk &= !build.Disabled && world.VisibleRoadRunPieces==3 &&
                world.SelectedRoadRun!.Cells.SequenceEqual(new[]{bendSource,bendRow,bendTarget});
            roadRunTurn.EmitSignal(Button.SignalName.Pressed);
            bendOk &= !build.Disabled && world.VisibleRoadRunPieces==3 &&
                world.SelectedRoadRun!.Cells.SequenceEqual(new[]{bendSource,bendCol,bendTarget}) &&
                session.Fingerprint()==bendFingerprint;
            roadRunToggle.EmitSignal(Button.SignalName.Pressed);
            bendOk &= world.RoadRunCorner==SettlementSession.RoadRunTurn.None && !roadRunTurn.Visible &&
                session.Fingerprint()==bendFingerprint;
            world.InspectTile(bendSource);
            roadRunToggle.EmitSignal(Button.SignalName.Pressed);
            world.InspectTile(bendTarget);
            roadRunTurn.EmitSignal(Button.SignalName.Pressed);
            roadRunTurn.EmitSignal(Button.SignalName.Pressed);
            long bendWood=session.Inventory.Get("wood").Quantity;
            build.EmitSignal(Button.SignalName.Pressed);
            bendOk &= !session.HasRoad(bendRow) && world.RoadMeshesMeet(bendSource,bendCol) &&
                world.RoadMeshesMeet(bendCol,bendTarget) && session.Inventory.Get("wood").Quantity==bendWood-3 &&
                world.RoadRunCorner==SettlementSession.RoadRunTurn.None && world.VisibleRoadRunPieces==0;
            if(!bendOk){GD.PushError("Road turn selection, cancel, or installed grid seams failed.");GetTree().Quit(1);return;}
            GD.Print("TOWER_ROAD_TURN_UI_OK two_corners=true exact_seams=2 cancel_read_only=true");
            CloseConstruction();
            GD.Print("TOWER_ROAD_RUN_UI_OK preview=3 built=3 seams=2 cost=3wood+3stone");
            GD.Print("TOWER_BOOTSTRAP_SMOKE_OK");
            FinishSmoke(GetTree(),this);
        }
    }
}
