using Tower.Core;
using System.Reflection;

// Busy-water, paid installation, signed save envelope and real power tick.
internal static class TerrainHydroChecks
{
    internal static int Run()
    {
        int checks=0;
        void Require(bool x,string label){if(!x)throw new InvalidOperationException(label);checks++;}
        var type=typeof(SettlementSession);
        object? Invoke(object? owner,string name,params object?[] args)=>type.GetMethod(name,BindingFlags.Instance|BindingFlags.Static|BindingFlags.NonPublic)?.Invoke(owner,args);
        var initial=new SettlementSession(expandedWorld:true,riverFrontier:true);
        Require(initial.CheckHydro(new(1,-17))==BuildResult.InvalidTerrain,"unowned water/gate");
        Require(initial.CheckHydro(new(int.MaxValue,-16))==BuildResult.InvalidTerrain,"overflows cannot leave world");
        Require(new SettlementSession(expandedWorld:true).CheckHydro(new(1,-16))==BuildResult.InvalidTerrain,"legacy worlds dry");
        Require(SettlementHydro.HasBypass(new[]{new SettlementTile(0,-18),new SettlementTile(3,-16)}),"spaced plants, stable bypass turns in gap");
        Require(!SettlementHydro.HasBypass(new[]{new SettlementTile(0,-18),new SettlementTile(2,-16)}),"offset plants block transition without overlap");
        Require(!SettlementHydro.HasBypass(new[]{new SettlementTile(0,-18),new SettlementTile(0,-16)}),"four rows obstructed");
        var raw=(SettlementSaveState)Invoke(initial,"CaptureSaveState")!;
        raw.Quantities["wood"]=20;raw.Quantities["iron-plate"]=3;raw.Quantities["stone"]=12;raw.Quantities["processed-stone"]=12;raw.Quantities["copper-wire"]=6;
        var owned=raw with { Experience=70, HeadquartersLevel=3, HighestStarterVictory=2,Territory=raw.Territory! with {OwnedPlots=new[] {new SettlementTile(0,0),new SettlementTile(0,-1),new SettlementTile(0,-2)}}};
        var s=(SettlementSession)Invoke(null,"RestoreSaveState",owned)!;
        Require(s.CheckHydro(new(1,-14))==BuildResult.InvalidTerrain,"dry footprint");
        Require(s.CheckHydro(new(15,-16))==BuildResult.InvalidTerrain,"all owned across x edge");
        // Reserve a fixture crossing with two genuinely clear landings.
        var crossingX=Enumerable.Range(0,10).First(x=>
            s.Region.CheckPlacement(new(x,-19),1,1)==PlacementResult.Allowed &&
            s.Region.CheckPlacement(new(x,-14),1,1)==PlacementResult.Allowed);
        var origin=new SettlementTile(crossingX,-18);
        var neighborInside=new SettlementTile(crossingX+1,-17);
        Require(s.TryBuildHydro(origin)==BuildResult.Allowed,"paid install");
        Require(s.Inventory.Get("wood").Quantity==16 && s.Inventory.Get("processed-stone").Quantity==10 && s.Inventory.Get("copper-wire").Quantity==5,"exact price");
        Require(s.HydroAt(neighborInside)==origin && s.HydroOccupies(origin),"full footprint");
        Require(s.CheckHydro(neighborInside)==BuildResult.Occupied,"overlap rejected");
        Require(s.CheckHydro(new(crossingX+2,-16))==BuildResult.InvalidTerrain,"adjacent offset bypass blocked");
        Require(s.HydroPowerCapacity==SettlementHydro.Capacity,"renewable capacity");
        Require(s.InstalledPowerCapacity==24 && s.PowerPreview().RenewableAvailable==24,"real grid sees installed hydro");
        var saveDir=Path.Combine(Path.GetTempPath(),"tower-hydro-power-qa-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(saveDir);
        try
        {
            var save=new SettlementSaveStore(Path.Combine(saveDir,"hydro.json"));
            save.Save(s,DateTimeOffset.UnixEpoch,0);
            var loaded=save.Load()!.Session;
            Require(loaded.HydroAt(neighborInside)==origin && loaded.PowerPreview().RenewableAvailable==24,"restore footprint and power");
            Require(s.Fingerprint()==loaded.Fingerprint(),"canonical restore");
            Require(loaded.TryBuildHydro(new(crossingX+3,-16))==BuildResult.Allowed,"install second on alternate bank with actual bypass");
            Require(loaded.TryBuild("manufacturing-plant",new(7,4))==BuildResult.Allowed,"paid factory");
            var factory=loaded.BuildingAt(new(7,4))!;
            Require(loaded.TrySetManufacturingOrder(factory.Id,"make-gears",ProductionMode.Continuous,0),"configure powered recipe");
            Require(loaded.PowerPreview().RenewableUsed==40,"existing gear process draws from renewable hydro");
            save.Save(loaded,DateTimeOffset.UnixEpoch,1);
            var offline=save.Load()!.Session;
            for(int i=0;i<15;i++)loaded.AdvanceOneSecond();
            offline.AdvanceOffline(15);
            Require(loaded.Inventory.Get("gears").Quantity>0 && loaded.LastPowerTick?.FuelDebits.Count==0,"hydro powers real output without fuel");
            Require(loaded.Fingerprint()==offline.Fingerprint(),"online/offline equivalent");
        }
        finally {Directory.Delete(saveDir,true);}

        Require(s.CheckBridge(origin)==BuildResult.Occupied,"bridge rejects occupied hydro footprint");
        Require(s.TryRemoveHydro(neighborInside) && s.HydroPlants.Count==0 && s.HydroPowerCapacity==0,"whole plant removal through footprint");
        Require(!s.TryRemoveHydro(origin),"no duplicate removal");
        Require(s.TryBuildBridge(origin)==BuildResult.Allowed,"bridge fits same crossing after whole hydro removal");
        Require(s.CheckHydro(origin)==BuildResult.Occupied,"hydro rejects installed bridge footprint");
        Console.WriteLine($"TOWER_HYDRO_CHECKS_OK assertions={checks}");
        return checks;
    }
}
