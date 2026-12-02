using Godot;
using Tower.Core;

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
        var session = new SettlementSession();
        var world = new SettlementView { Session = session };
        AddChild(world);
        var center = new PanelContainer { Position = new Vector2(16, 16) };
        AddChild(center);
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
        footprint.Toggled += world.SetFootprint;
        var rotate = new Button { Text = Tr("settlement.rotate") };
        rotate.Pressed += world.RotateFootprint;
        column.AddChild(rotate);
        var clear = new Button { Text = Tr("settlement.clear_preview"), Disabled = true };
        clear.Pressed += () => world.ClearSelectedVegetation();
        column.AddChild(clear);
        var resource = new Label();
        column.AddChild(resource);
        var management = new Label { Text = Tr("settlement.management_hint") };
        column.AddChild(management);
        var shortcuts = new HBoxContainer();
        column.AddChild(shortcuts);
        var hq = new Button { Text = Tr("settlement.hq") };
        var research = new Button { Text = Tr("settlement.research") };
        var commanders = new Button { Text = Tr("settlement.commanders") };
        shortcuts.AddChild(hq); shortcuts.AddChild(research); shortcuts.AddChild(commanders);
        hq.Pressed += () => world.InspectTile(StartingRegion.HeadquartersOrigin);
        research.Pressed += () => world.InspectTile(StartingRegion.TowerResearchOrigin);
        commanders.Pressed += () => world.InspectTile(StartingRegion.CommandersOrigin);
        var inventoryButton = new Button { Text = Tr("settlement.inventory") };
        column.AddChild(inventoryButton);
        var stockPanel = new PanelContainer { Visible = false };
        AddChild(stockPanel);
        stockPanel.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight);
        stockPanel.Position = new Vector2(GetViewportRect().Size.X - 290, 16);
        var stockRows = new VBoxContainer();
        stockRows.AddThemeConstantOverride("separation", 8);
        stockPanel.AddChild(stockRows);
        stockRows.AddChild(new Label { Text = Tr("settlement.inventory_title") });
        stockRows.AddChild(new Label { Text = Tr("settlement.raw_materials") });
        var stockLabels = new System.Collections.Generic.Dictionary<string, Label>();
        foreach (string id in new[] { "wood", "stone", "copper", "iron", "plank" })
        {
            var stock = session.Inventory.Get(id);
            if (stock.Category == MaterialCategory.Crafted)
                stockRows.AddChild(new Label { Text = Tr("settlement.crafted_materials") });
            string name = id switch
            {
                "wood" => Tr("settlement.mat_wood"), "stone" => Tr("settlement.mat_stone"),
                "copper" => Tr("settlement.mat_copper"), "iron" => Tr("settlement.mat_iron"),
                _ => Tr("settlement.mat_plank")
            };
            var row = new HBoxContainer();
            row.AddChild(new Label { Text = name, CustomMinimumSize = new Vector2(104, 0) });
            var amount = new Label { Text = string.Format(System.Globalization.CultureInfo.CurrentCulture, "{0:N0} / {1:N0}", stock.Quantity, stock.Capacity) };
            row.AddChild(amount);
            stockLabels.Add(id, amount);
            stockRows.AddChild(row);
        }
        inventoryButton.Pressed += () => stockPanel.Visible = !stockPanel.Visible;
        var buildPanel = new PanelContainer();
        AddChild(buildPanel);
        buildPanel.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft);
        buildPanel.OffsetLeft = 16;
        buildPanel.OffsetRight = 320;
        buildPanel.OffsetTop = -154;
        buildPanel.OffsetBottom = -16;
        var buildColumn = new VBoxContainer();
        buildPanel.AddChild(buildColumn);
        var buildChoice = new OptionButton();
        buildChoice.AddItem(Tr("settlement.inspect_mode"));
        buildChoice.AddItem(Tr("settlement.build_lumber"));
        buildChoice.AddItem(Tr("settlement.build_quarry"));
        buildChoice.AddItem(Tr("settlement.build_copper"));
        buildChoice.AddItem(Tr("settlement.build_iron"));
        buildChoice.AddItem(Tr("settlement.build_raw_warehouse"));
        buildChoice.AddItem(Tr("settlement.build_crafted_warehouse"));
        buildChoice.AddItem(Tr("settlement.build_workshop"));
        buildColumn.AddChild(buildChoice);
        var cost = new Label();
        buildColumn.AddChild(cost);
        var buildStatus = new Label { Text = Tr("settlement.build_hint") };
        buildColumn.AddChild(buildStatus);
        var build = new Button { Text = Tr("settlement.build"), Disabled = true };
        buildColumn.AddChild(build);
        string BuildingName(string id) => id switch
        {
            "lumber" => Tr("settlement.build_lumber"),
            "quarry" => Tr("settlement.build_quarry"),
            "copper-mine" => Tr("settlement.build_copper"),
            "raw-warehouse" => Tr("settlement.build_raw_warehouse"),
            "crafted-warehouse" => Tr("settlement.build_crafted_warehouse"),
            "workshop" => Tr("settlement.build_workshop"),
            _ => Tr("settlement.build_iron")
        };
        var stats = new Label();
        column.AddChild(stats);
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
        productionChoice.ItemSelected += index => productionUnits.Visible = index == 1 || index == 2;
        var upgradeDetails = new Label();
        column.AddChild(upgradeDetails);
        var upgrade = new Button { Text = Tr("settlement.upgrade"), Visible = false };
        column.AddChild(upgrade);
        var manageRow = new HBoxContainer();
        column.AddChild(manageRow);
        var move = new Button { Text = Tr("settlement.move"), Disabled = true };
        var cancelMove = new Button { Text = Tr("settlement.cancel_move"), Visible = false };
        var demolish = new Button { Text = Tr("settlement.demolish"), Disabled = true };
        manageRow.AddChild(move); manageRow.AddChild(cancelMove); manageRow.AddChild(demolish);
        var dialog = new ConfirmationDialog();
        AddChild(dialog);
        long? pendingDemolition = null;
        void RefreshBuild()
        {
            var result = world.SelectedBuildResult;
            build.Disabled = result != BuildResult.Allowed;
            buildStatus.Text = result switch
            {
                BuildResult.Allowed => Tr("settlement.build_ready"),
                BuildResult.InvalidTerrain => Tr("settlement.build_invalid"),
                BuildResult.Occupied => Tr("settlement.occupied"),
                BuildResult.NoEligibleDeposit => Tr("settlement.build_adjacent"),
                BuildResult.DepositLimit => Tr("settlement.build_deposit_limit"),
                BuildResult.PlayerLimit => Tr("settlement.build_player_limit"),
                BuildResult.HeadquartersLimit => Tr("settlement.build_hq_limit"),
                BuildResult.StartingAccess => Tr("settlement.reserve_start"),
                BuildResult.InsufficientMaterials => Tr("settlement.build_unaffordable"),
                _ => Tr("settlement.build_hint")
            };
        }
        void RefreshManagement()
        {
            var facility = world.SelectedBuilding;
            bool moving = world.MovingBuildingId != null;
            move.Text = moving ? Tr("settlement.confirm_move") : Tr("settlement.move");
            move.Disabled = !moving && facility == null;
            cancelMove.Visible = moving;
            demolish.Disabled = moving || facility == null;
            stats.Text = "";
            upgradeDetails.Text = "";
            bool workshopSelected = !moving && facility != null && SettlementSession.Definition(facility.TypeId).IsManufacturing;
            productionControls.Visible = workshopSelected;
            // Do not overwrite the player's draft every time the live inventory refreshes.
            if (!workshopSelected) editingWorkshop = null;
            else if (facility != null && editingWorkshop != facility.Id)
            {
                editingWorkshop = facility.Id;
                productionChoice.Select((int)facility.Mode);
                productionUnits.Visible = facility.Mode is ProductionMode.Quantity or ProductionMode.TargetInventory;
                productionUnits.Value = System.Math.Max(1, facility.OrderUnits);
            }
            upgrade.Visible = !moving && (facility != null || world.SelectedManagement == "hq");
            upgrade.Disabled = true;
            if (moving) stats.Text = Tr("settlement.move_hint");
            else if (facility != null)
            {
                var def = SettlementSession.Definition(facility.TypeId);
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
                    stats.Text = Tr("settlement.plank_recipe") + "\n" + order + "\n" +
                        string.Format(Tr("settlement.manufacturing_stats"), facility.LifetimeOutput, facility.ElapsedSeconds, SettlementManufacturing.RequiredWork) +
                        "\n" + statusText;
                }
                else stats.Text = def.WarehouseCategory != null
                    ? string.Format(Tr("settlement.warehouse_stats"), SettlementProgression.WarehouseBonus(def, facility.PurchasedNodes))
                    : string.Format(Tr("settlement.production_stats"), facility.LifetimeOutput, SettlementProgression.ExtractionOutput(facility.PurchasedNodes), def.IntervalSeconds);
                upgrade.Text = Tr("settlement.upgrade");
                var result = session.CheckUpgrade(facility.Id);
                upgrade.Disabled = result != UpgradeResult.Allowed;
                string level = string.Format(Tr("settlement.building_level"), SettlementProgression.DisplayLevel(facility.PurchasedNodes));
                if (result == UpgradeResult.Complete) upgradeDetails.Text = level + " · " + Tr("settlement.upgrade_complete");
                else
                {
                    var node = SettlementProgression.NodeCost(facility.PurchasedNodes + 1);
                    upgradeDetails.Text = level + "\n" + string.Format(Tr("settlement.node_cost"), facility.PurchasedNodes + 1, node[0].Quantity, node[1].Quantity);
                    if (result == UpgradeResult.HeadquartersTier) upgradeDetails.Text += "\n" + Tr("settlement.tier_locked");
                    else if (result == UpgradeResult.StartingAccess) upgradeDetails.Text += "\n" + Tr("settlement.reserve_start");
                    else if (result == UpgradeResult.InsufficientMaterials) upgradeDetails.Text += "\n" + Tr("settlement.build_unaffordable");
                }
            }
            else if (world.SelectedManagement == "hq")
            {
                upgrade.Text = Tr("settlement.upgrade_hq");
                var costs = SettlementProgression.HeadquartersCost(session.HeadquartersLevel);
                upgradeDetails.Text = string.Format(Tr("settlement.hq_progress"), session.HeadquartersLevel, session.PlayerLevel, session.MaximumUpgradeTier) +
                    "\n" + string.Format(Tr("settlement.build_cost"), costs[0].Quantity, costs[1].Quantity);
                var result = session.CheckHeadquartersUpgrade();
                upgrade.Disabled = result != UpgradeResult.Allowed;
                if (result == UpgradeResult.PlayerLevel) upgradeDetails.Text += "\n" + Tr("settlement.player_level_locked");
            }
        }
        bool ApplyProduction()
        {
            var facility = world.SelectedBuilding;
            if (world.MovingBuildingId != null || facility == null || facility.Id != editingWorkshop) return false;
            var mode = (ProductionMode)productionChoice.Selected;
            long units = mode is ProductionMode.Quantity or ProductionMode.TargetInventory ? (long)productionUnits.Value : 0;
            bool applied = session.TrySetProductionMode(facility.Id, mode, units);
            if (applied) RefreshManagement();
            return applied;
        }
        applyProduction.Pressed += () => ApplyProduction();
        upgrade.Pressed += () =>
        {
            if (world.SelectedManagement == "hq") session.TryUpgradeHeadquarters();
            else world.UpgradeSelected();
            RefreshStock();
        };
        move.Pressed += () =>
        {
            if (world.MovingBuildingId != null)
            {
                if (!world.ConfirmMove()) stats.Text = Tr("settlement.move_invalid");
            }
            else if (world.BeginMove())
            {
                buildChoice.Select(0);
                cost.Text = "";
                RefreshManagement();
            }
        };
        cancelMove.Pressed += world.CancelMove;
        demolish.Pressed += () =>
        {
            if (world.SelectedBuilding is not ExtractionBuilding facility) return;
            pendingDemolition = facility.Id;
            var refund = session.DemolitionRefund(facility.Id);
            long wood = 0, stone = 0;
            foreach (var item in refund) { if (item.ResourceId == "wood") wood = item.Quantity; if (item.ResourceId == "stone") stone = item.Quantity; }
            dialog.DialogText = string.Format(Tr("settlement.demolish_confirm"), wood, stone);
            dialog.PopupCentered();
        };
        dialog.Confirmed += () =>
        {
            if (pendingDemolition is long id && !world.DemolishSelected(id)) stats.Text = Tr("settlement.reserve_start");
            pendingDemolition = null;
        };
        void RefreshStock()
        {
            foreach (var pair in stockLabels)
            {
                var stock = session.Inventory.Get(pair.Key);
                pair.Value.Text = string.Format(System.Globalization.CultureInfo.CurrentCulture, "{0:N0} / {1:N0}", stock.Quantity, stock.Capacity);
            }
            RefreshBuild();
            RefreshManagement();
        }
        buildChoice.ItemSelected += index =>
        {
            if (index == 0)
            {
                cost.Text = "";
                world.SelectBuildType(null);
            }
            else
            {
                var def = SettlementSession.Definitions[(int)index - 1];
                cost.Text = string.Format(System.Globalization.CultureInfo.CurrentCulture, Tr("settlement.build_cost"), def.Costs[0].Quantity, def.Costs[1].Quantity);
                world.SelectBuildType(def.Id);
            }
            RefreshBuild();
        };
        world.InventoryChanged += RefreshStock;
        build.Pressed += () => { world.BuildSelected(); RefreshStock(); };
        world.TileSelected += (_, result) =>
        {
            clear.Disabled = !world.CanClearSelected;
            RefreshBuild();
            RefreshManagement();
            management.Text = world.SelectedManagement switch
            {
                "hq" => string.Format(Tr("settlement.hq_info"), session.HeadquartersLevel),
                "tower-research" => Tr("settlement.research_info"),
                "commanders" => Tr("settlement.commanders_info"),
                _ => world.SelectedBuilding is ExtractionBuilding facility ? BuildingName(facility.TypeId) : Tr("settlement.management_hint")
            };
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
            bool centers = world.InspectTile(StartingRegion.TowerResearchOrigin) == PlacementResult.Occupied && management.Text == "Tower Research Center · Unlocks coming later.";
            centers = centers && world.InspectTile(StartingRegion.CommandersOrigin) == PlacementResult.Occupied && management.Text == "Commanders Center · Management coming later.";
            world.InspectTile(new(3, 3));
            if (title.Text != "THE TOWER" || exit.Text != "Exit" ||
                detail.Text != "Development build · Starting settlement" ||
                explanation.Text != "Build extraction facilities and a workshop." || !world.IsReady || world.RenderedDeposits != 12 || world.RenderedManagementBuildings != 3 || session.Inventory.Get("wood").Quantity != 4 || english == null || !inspection || !rotation || !centers ||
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
            bool moved = world.BeginMove();
            world.InspectTile(new(3, 4));
            moved = moved && world.ConfirmMove() && session.BuildingAt(new(4, 3)) == null &&
                session.BuildingAt(new(3, 4))?.LifetimeOutput == 1;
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
            bool restored = world.BuildSelected() == BuildResult.Allowed;
            for (int i = 0; i < 4; i++) world.AdvanceIndustrialSecond();
            world.SelectBuildType("workshop");
            world.InspectTile(new(6,5));
            bool workshopBuilt = world.BuildSelected() == BuildResult.Allowed;
            for (int i = 0; i < 12; i++) world.AdvanceIndustrialSecond();
            if (!restored || !workshopBuilt || session.Inventory.Get("plank").Quantity < 1 ||
                session.BuildingAt(new(6,5))?.LifetimeOutput < 1 ||
                !stats.Text.Contains("plank", System.StringComparison.OrdinalIgnoreCase))
            {
                GD.PushError("Settlement manufacturing smoke failed.");
                GetTree().Quit(1);
                return;
            }
            long smokeWorkshop = session.BuildingAt(new(6,5))!.Id;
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
            GD.Print("TOWER_BOOTSTRAP_SMOKE_OK");
            GetTree().Quit(0);
        }
    }
}
