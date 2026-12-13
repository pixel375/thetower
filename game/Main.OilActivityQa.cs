using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using Tower.Core;

namespace Tower.Game;

public partial class Main
{
    private static SettlementSession OilActivityFixture()
    {
        const BindingFlags access = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        var session = new SettlementSession(stagedIndustrialUnlocks:true, expandedWorld:true,
            riverFrontier:true, riverBends:true);
        var type = typeof(SettlementSession);
        var seed = (SettlementSaveState)type.GetMethod("CaptureSaveState", access)!.Invoke(session, null)!;
        return (SettlementSession)type.GetMethod("RestoreSaveState", access)!.Invoke(null,
            [seed with { HeadquartersLevel = 4, Experience = 30 }])!;
    }

    private async void RunOilActivityQa(SettlementView world, SettlementSession session,
        Action<string, SettlementTile> buyInMenu, Action closeBuild, Action<SettlementTile> inspect,
        Func<string> panel, Action<ExtractionBuilding, string, ProductionMode, long> order)
    {
        var tree = GetTree();
        bool graphical = DisplayServer.GetName() != "headless";
        string output = OS.GetEnvironment("TOWER_OIL_QA_DIR");
        string expectedBeam = OS.GetEnvironment("TOWER_OIL_QA_BEAM");
        try
        {
            world.SetProcess(false);
            if (graphical)
            {
                Check(Path.IsPathFullyQualified(output) && Directory.Exists(output), "capture directory");
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            }

            Buy("lumber", new(4,3));
            Buy("quarry", new(13,3));
            Buy(SettlementManufacturing.StonePlantId, new(6,5));
            Check(session.CheckBuild(FacilityActivity.Pump, new(11,1)) == BuildResult.NoEligibleDeposit, "remote pump");
            var pump = Buy(FacilityActivity.Pump, new(15,1))!;
            Check(session.Region.OwnedDeposits.Any(d => d.Id == pump.DepositId && d.ResourceId == "oil" &&
                Math.Abs(d.Tile.X - pump.Tile.X) + Math.Abs(d.Tile.Z - pump.Tile.Z) == 1), "oil deposit binding");
            var pumpLamp = world.ActivityIndicator(pump.Id)!;
            var rest = pumpLamp.BeamPose;
            if (expectedBeam is "yes" or "no")
                Check(rest.HasValue == (expectedBeam == "yes"), "GLB source and pivot");
            Check(world.OilFacilityFits(pump), "pump fits its tile");
            var approach = session.CheckRoad(new(15,2));
            Check(approach is BuildResult.Allowed or BuildResult.InsufficientMaterials,
                $"pump leaves the approach legal: {approach}");
            Wait(12);
            Check(Stock("oil") == 0 && session.Inventory.Get("oil").Capacity == 0, "no crude storage");
            await Verify(pump, FacilityActivityState.NoStorage, "pump-no-storage");

            Buy("iron-mine", new(13,12));
            Buy("coal-mine", new(1,14));
            var smelter = Buy(SettlementManufacturing.SmelterId, new(6,4))!;
            Order(smelter, "smelt-iron", ProductionMode.Quantity, 2);
            Until(() => Stock("iron-ingot") == 2, "two iron ingots");
            var refinery = Buy(SettlementManufacturing.RefineryId, new(13,2))!;
            Order(refinery, "refine-fuel", ProductionMode.Quantity, 1);
            await Verify(refinery, FacilityActivityState.MissingInputs, "refinery-missing-oil");
            Order(refinery, "refine-fuel", ProductionMode.Paused, 0);
            await Verify(refinery, FacilityActivityState.Paused, null);
            WriteFixture("start.json");

            Buy("liquid-storage-tank", new(14,1));
            Check(session.Inventory.Get("oil").Capacity == 8 && session.Inventory.Get("refined-fuel").Capacity == 8, "liquid capacity");
            Tick();
            await Verify(pump, FacilityActivityState.Working, "pump-working");
            pumpLamp.Animate(.3);
            if (rest.HasValue) Check(pumpLamp.BeamPose != rest, "beam moves during production");
            Until(() => Stock("oil") == 8, "tank fills");
            Check(Current(pump).LifetimeOutput == 8, "eight crude credited");
            await Verify(pump, FacilityActivityState.OilFull, "pump-full");
            pumpLamp.Animate(.3);
            Check(pumpLamp.BeamPose == rest, "beam at rest when blocked");
            Wait(6);
            Check(Current(pump).LifetimeOutput == 8, "full storage blocks output");

            var plant = Buy(ExtractionDefinition.OilGeneratorId, new(14,3))!;
            var factory = Buy(SettlementManufacturing.FactoryId, new(12,5))!;
            Order(factory, "make-iron-plate", ProductionMode.Quantity, 1);
            Until(() => Stock("iron-plate") == 1, "gear input produced");
            Order(refinery, "refine-fuel", ProductionMode.Quantity, 1);
            Tick();
            await Verify(refinery, FacilityActivityState.Working, "refinery-working");
            Until(() => Stock("refined-fuel") == 1, "first refined fuel");
            Check(Current(refinery).LifetimeOutput == 1 && session.InstalledPowerCapacity == 40, "recipe and nameplate");
            Order(factory, "make-gears", ProductionMode.Quantity, 1);
            Tick();
            await Verify(plant, FacilityActivityState.Working, "plant-working");
            Check(Stock("refined-fuel") == 0, "fuel debit during first dispatch");
            Wait(5);
            Check(Current(factory).ElapsedSeconds == 6 && Stock("iron-plate") == 1 &&
                session.LastPowerTick?.Delivery.Served == 40, "six powered ticks from one fuel unit");
            Tick();
            await Verify(plant, FacilityActivityState.NoFuel, "plant-no-fuel");
            Check(Current(factory).ElapsedSeconds == 6 && Stock("gears") == 0, "outage preserves gear order");
            Order(refinery, "refine-fuel", ProductionMode.Quantity, 1);
            Until(() => Stock("refined-fuel") == 1, "refinery works during outage");
            Check(session.LastPowerTick?.Delivery.Served == 0, "new fuel waits for next tick");
            Tick();
            await Verify(plant, FacilityActivityState.Working, "plant-recovered");
            Until(() => Stock("gears") == 1, "gear order resumes");
            Check(Current(refinery).LifetimeOutput == 2 && Stock("refined-fuel") == 0 &&
                Stock("iron-plate") == 0, "two refined fuel units support one gear");
            Tick();
            await Verify(plant, FacilityActivityState.Idle, null);
            Order(refinery, "refine-fuel", ProductionMode.Continuous, 0);
            Until(() => Stock("refined-fuel") == 8, "refined fuel fills tank", 230);
            Until(() => Stock("oil") >= 2, "crude available to isolate full output");
            await Verify(refinery, FacilityActivityState.OutputFull, "refinery-full");

            foreach (var cell in new SettlementTile[] { new(8,6),new(9,6),new(10,6),new(11,6),new(12,6),
                new(13,6),new(13,5),new(13,4),new(14,4),new(15,4),new(15,3),new(15,2),new(14,2) })
                Buy(SettlementView.RoadBuildType, cell);
            var transport = session.InspectTransport();
            Check(new[] {pump, refinery, factory}.All(site =>
                transport.Facilities.Any(row => row.FacilityId == site.Id && row.Connected)) &&
                world.RenderedRoadVehicles > 0, "paid roads connect oil district");
            foreach (var site in new[] {pump, refinery, plant})
            {
                string beforeAim = session.Fingerprint();
                foreach (float zoom in new[] {14f, 20f})
                {
                    world.SetCameraZoom(zoom);
                    Check(world.AimAtProductionFacility(site, reticle:false) && panel().Length>0, "mouse panel "+site.TypeId);
                    Check(world.AimAtProductionFacility(site, reticle:true) && panel().Length>0, "reticle panel "+site.TypeId);
                }
                Check(session.Fingerprint()==beforeAim, "targeting preserves settlement");
            }
            Until(() => Stock("oil") == 8, "crude stock reaches cap before reopen");

            var temporary = Directory.CreateTempSubdirectory("tower-oil-activity-");
            try
            {
                var saver = new SettlementSaveStore(Path.Combine(temporary.FullName, "oil.json"));
                string signature = session.Fingerprint();
                saver.Save(session, DateTimeOffset.UtcNow, 0);
                var loaded = saver.Load();
                Check(loaded?.Session.Fingerprint() == signature, "oil district save and reopen");
                Check(FacilityActivity.Read(loaded!.Session, loaded.Session.BuildingAt(pump.Tile)!) == FacilityActivityState.OilFull &&
                    FacilityActivity.Read(loaded.Session, loaded.Session.BuildingAt(refinery.Tile)!) == FacilityActivityState.OutputFull &&
                    FacilityActivity.Read(loaded.Session, loaded.Session.BuildingAt(plant.Tile)!) == FacilityActivityState.Idle,
                    "loaded status derived from stock and dispatch");
            }
            finally { temporary.Delete(recursive:true); }

            WriteFixture("oil.json");
            GD.Print($"TOWER_OIL_ACTIVITY_QA_OK hq=4 roads={session.Roads.Count} carts={world.RenderedRoadVehicles} mouse=true reticle=true beam={rest.HasValue}");
            if (graphical) tree.Quit(0);
            else FinishSmoke(tree,this);
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            tree.Quit(1);
        }

        static void Check(bool condition, string operation)
        {
            if (!condition) throw new InvalidOperationException($"Oil activity QA failed: {operation}");
        }
        long Stock(string id) => session.Inventory.Get(id).Quantity;
        ExtractionBuilding Current(ExtractionBuilding facility) => session.BuildingAt(facility.Tile)!;
        void Tick()
        {
            var before = session.Inventory;
            world.AdvanceIndustrialSecond();
            var flow = session.LastIndustrialFlow!.Materials;
            Check(before.Materials.Values.All(stock => Stock(stock.Id) - stock.Quantity ==
                (flow.FirstOrDefault(row => row.MaterialId == stock.Id)?.Net ?? 0)), "tick material accounting");
        }
        void Wait(int count)
        {
            for (int i=0; i<count; i++) Tick();
        }
        void Until(Func<bool> condition, string description, int limit=150)
        {
            for (int i=0; i<limit && !condition(); i++) Tick();
            Check(condition(), description);
        }
        ExtractionBuilding? Buy(string id, SettlementTile tile)
        {
            bool road = id == SettlementView.RoadBuildType;
            BuildResult Result() => road ? session.CheckRoad(tile) : session.CheckBuild(id,tile);
            for (int i=0; i<160 && Result() is BuildResult.InsufficientMaterials or BuildResult.StartingAccess; i++) Tick();
            Check(Result() == BuildResult.Allowed, $"legal {id} at {tile}: {Result()}");
            var before = session.Inventory;
            var cost = road ? SettlementSession.RoadCost : SettlementSession.Definition(id).Costs;
            buyInMenu(id,tile);
            Check(before.Materials.Values.All(stock => Stock(stock.Id) ==
                stock.Quantity - cost.Where(row => row.ResourceId == stock.Id).Sum(row => row.Quantity)), $"menu price {id}");
            closeBuild();
            if (road)
            {
                Check(session.HasRoad(tile), "road built");
                return null;
            }
            var built = session.BuildingAt(tile);
            Check(built?.TypeId == id && session.CheckBuild(id,tile) == BuildResult.Occupied, $"single-cell occupancy {id}");
            return built;
        }
        void Order(ExtractionBuilding site,string recipe,ProductionMode mode,long quantity)
        {
            order(site,recipe,mode,quantity);
            Check(Current(site).Mode == mode && Current(site).OrderUnits == quantity &&
                SettlementManufacturing.ActiveRecipe(Current(site)).Id == recipe, $"recipe controls {recipe}");
        }
        async Task Verify(ExtractionBuilding site,FacilityActivityState want,string? imageName)
        {
            inspect(site.Tile);
            string firstLine = panel().Split('\n')[0];
            Check(world.SelectedBuilding?.Id == site.Id && world.ActivityIndicator(site.Id)?.State == want &&
                firstLine == FacilityActivityText(want), $"panel and world {site.TypeId} {want}: {firstLine}");
            GD.Print($"TOWER_OIL_STATE {site.TypeId} {want} panel={firstLine}");
            if (!graphical || imageName == null) return;
            world.PanCameraTo(new Vector3(11.8f,0,4.4f));
            world.SetCameraZoom(14);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.SavePng(Path.Combine(output,imageName+".png")) == Error.Ok, imageName);
        }
        void WriteFixture(string name)
        {
            if (!graphical) return;
            var store = new SettlementSaveStore(Path.Combine(output,name));
            store.Save(session,DateTimeOffset.UtcNow,store.Load()?.Revision ?? 0);
        }
    }
}
