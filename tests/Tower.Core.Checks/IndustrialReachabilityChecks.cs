using Tower.Core;

/// <summary>One legal fresh HQ1 settlement, no test stock injections, save
/// editing, rewards, demolition refunds, upgrades or territory purchases
/// during construction; paid upgrade validation follows the initial witness.
/// A bounded witness for current provisional construction and production,
/// not a proof that every player ordering or future unlock is reachable.</summary>
internal static class IndustrialReachabilityChecks
{
    public static int Run()
    {
        int checks=0;
        var settlement=new SettlementSession();
        void Require(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException("Industrial reachability: "+message);
            checks++;
        }
        void Until(Func<bool> condition,string message)
        {
            const int limit=240;
            for(int second=0;second<limit && !condition();second++)
                settlement.AdvanceOneSecond();
            Require(condition(),message+" within "+limit+" active seconds");
        }
        long Build(string type,SettlementTile tile)
        {
            Until(()=>
            {
                var status=settlement.CheckBuild(type,tile);
                if(status!=BuildResult.Allowed && status!=BuildResult.InsufficientMaterials)
                    throw new InvalidOperationException("Industrial reachability: "+type+" blocked by "+status);
                return status==BuildResult.Allowed;
            },"afford "+type);
            var def=SettlementSession.Definition(type);
            var before=settlement.Inventory;
            Require(settlement.TryBuild(type,tile)==BuildResult.Allowed,"construct "+type);
            foreach(var cost in def.Costs)
                Require(settlement.Inventory.Get(cost.ResourceId).Quantity==
                    before.Get(cost.ResourceId).Quantity-cost.Quantity,"pay "+type+" / "+cost.ResourceId);
            if(def.WarehouseCategory is MaterialCategory category)
                foreach(var stock in before.Materials.Values.Where(x=>x.Category==category))
                    Require(settlement.Inventory.Get(stock.Id).Capacity==stock.Capacity+def.CapacityBonus,
                        "storage expansion "+stock.Id);
            return settlement.BuildingAt(tile)!.Id;
        }
        void Order(long facility,string recipeId)
        {
            var building=settlement.Buildings.Single(x=>x.Id==facility);
            var recipe=SettlementManufacturing.FindRecipe(building.TypeId,recipeId)
                ?? throw new InvalidOperationException("Missing witness recipe "+recipeId);
            long before=settlement.Inventory.Get(recipe.Output.ResourceId).Quantity;
            Require(settlement.TrySetManufacturingOrder(facility,recipeId,ProductionMode.Quantity,1),
                "select "+recipeId);
            Until(()=>settlement.CheckManufacturing(facility)==ManufacturingStatus.OrderComplete,
                "complete "+recipeId);
            Require(settlement.Inventory.Get(recipe.Output.ResourceId).Quantity==before+recipe.Output.Quantity,
                "credit exactly one batch "+recipeId);
        }

        Require(settlement.HeadquartersLevel==1 && settlement.PlayerLevel==1,"fresh HQ1");
        Require(settlement.Buildings.Count==0,"no prebuilt facilities");
        Require(settlement.Inventory.Get("oil").Capacity==0 && settlement.Inventory.Get("refined-fuel").Capacity==0,
            "liquid storage initially locked by capacity");
        Build("lumber",new(4,3));
        Build("quarry",new(13,3));
        Build("raw-warehouse",new(5,4));
        Build("crafted-warehouse",new(5,3));
        long workshop=Build("workshop",new(6,5));
        Order(workshop,"make-plank");
        long stone=Build("stone-processing-plant",new(6,6));
        Order(stone,"process-stone");
        // Keep the intermediate producer working whenever there is room.
        Require(settlement.TrySetProductionMode(stone,ProductionMode.Continuous,0),"replenish processed stone");
        Build("copper-mine",new(4,12));
        Build("iron-mine",new(13,12));
        Build("coal-mine",new(1,14));
        Build("oil-pump",new(15,1));
        for(int i=0;i<20;i++)settlement.AdvanceOneSecond();
        Require(settlement.Inventory.Get("oil").Quantity==0,"oil pump cannot bypass zero capacity");
        Build("liquid-storage-tank",new(5,5));
        Until(()=>settlement.Inventory.Get("oil").Quantity>=2,"earn refinery oil");
        long smelter=Build("smelter",new(6,4));
        Order(smelter,"smelt-copper");
        Order(smelter,"smelt-iron");
        long refinery=Build("oil-refinery",new(7,5));
        Order(refinery,"refine-fuel");
        Order(smelter,"smelt-iron");
        long factory=Build("manufacturing-plant",new(7,4));
        Order(factory,"make-copper-wire");
        Order(factory,"make-iron-plate");
        Require(settlement.TrySetManufacturingOrder(factory,"make-gears",ProductionMode.Quantity,1),"gear order in blackout");
        for(int i=0;i<20;i++)settlement.AdvanceOneSecond();
        Require(settlement.Inventory.Get("gears").Quantity==0 &&
            settlement.Buildings.Single(x=>x.Id==factory).ElapsedSeconds==0,"blackout cannot progress gear work");
        Build("basic-generator",new(8,4));
        Require(settlement.PowerPreview().Efficiency==500000,"coal generator supplies half demand");
        Until(()=>settlement.CheckManufacturing(factory)==ManufacturingStatus.OrderComplete,"coal-powered gear");
        Require(settlement.Inventory.Get("gears").Quantity==1 &&
            settlement.Inventory.Get("iron-plate").Quantity==0,"first gear paid its plate");
        Build("solar-panel-station",new(9,4));
        Build("oil-power-plant",new(10,4));
        Order(smelter,"smelt-iron");
        Order(factory,"make-iron-plate");
        Order(factory,"make-gears");
        Require(settlement.Inventory.Get("gears").Quantity==2,"second powered gear");
        Require(settlement.InstalledPowerCapacity==80,"all three base generators installed");
        Require(settlement.Buildings.Select(x=>x.TypeId).OrderBy(x=>x,StringComparer.Ordinal)
            .SequenceEqual(SettlementSession.Definitions.Select(x=>x.Id).OrderBy(x=>x,StringComparer.Ordinal)),
            "all authored facilities coexist on starting plot");
        Require(settlement.Buildings.Count(x=>SettlementSession.Definition(x.TypeId).IsExtraction)==6,
            "all six extraction sites");
        Require(settlement.Inventory.Materials.Values.All(x=>x.Quantity>=0 &&
            (x.Capacity is not long cap || x.Quantity<=cap)),"all stock within capacity");
        Require(settlement.HeadquartersLevel==1 && settlement.PlayerLevel==1 &&
            settlement.Experience==0 && settlement.Gems==0 && settlement.Keys==0 &&
            settlement.Inventory.Get("gold").Quantity==0 && settlement.Territories.OwnedPlots.Count==1,
            "no progression or expedition grants required for current catalog");
        Console.WriteLine("TOWER_M05_INDUSTRIAL_REACHABILITY_OK facilities="+settlement.Buildings.Count+
            " recipes="+SettlementManufacturing.Recipes.Count+" power="+settlement.InstalledPowerCapacity);
        // Test each actual facility's projected node effect against the
        // purchased state. The second node stays HQ-gated in this fixture.
        foreach(var original in settlement.Buildings.ToArray())
        {
            var def=SettlementSession.Definition(original.TypeId);
            Until(()=>settlement.CheckUpgrade(original.Id)==UpgradeResult.Allowed,
                "afford first node "+def.Id);
            string beforePreview=settlement.Fingerprint();
            var effect=SettlementProgression.InspectEffect(original);
            var expectedKind=def.IsExtraction?IndustrialEffectKind.Extraction:
                def.IsManufacturing?IndustrialEffectKind.Manufacturing:
                def.IsGenerator?IndustrialEffectKind.Generation:IndustrialEffectKind.Storage;
            long expectedBase=def.IsGenerator?(def.Id==ExtractionDefinition.OilGeneratorId?40:20):
                def.WarehouseCategory!=null?def.CapacityBonus:1;
            long expectedDelta=def.IsGenerator?expectedBase:def.WarehouseCategory!=null?4:1;
            Require(effect.Kind==expectedKind && effect.Current==expectedBase &&
                effect.Next==expectedBase+expectedDelta,"base/next effect "+def.Id);
            Require(settlement.Fingerprint()==beforePreview,"preview is read-only "+def.Id);
            var before=settlement.Inventory;
            Require(settlement.TryUpgrade(original.Id)==UpgradeResult.Allowed,"purchase node "+def.Id);
            var upgraded=settlement.Buildings.Single(b=>b.Id==original.Id);
            Require(upgraded.PurchasedNodes==1,"paid node state "+def.Id);
            foreach(var cost in SettlementProgression.NodeCost(1))
                Require(settlement.Inventory.Get(cost.ResourceId).Quantity==
                    before.Get(cost.ResourceId).Quantity-cost.Quantity,"exact node debit "+def.Id);
            var current=SettlementProgression.InspectEffect(upgraded);
            Require(current.Current==effect.Next && current.Next==expectedBase+2*expectedDelta,
                "effect after purchase "+def.Id);
            if(def.WarehouseCategory is MaterialCategory category)
                foreach(var stock in before.Materials.Values.Where(s=>s.Category==category))
                    Require(settlement.Inventory.Get(stock.Id).Capacity==stock.Capacity+expectedDelta,
                        "actual warehouse increase "+stock.Id);
            Require(settlement.CheckUpgrade(original.Id)==UpgradeResult.HeadquartersTier,
                "second node stays gated "+def.Id);
            string locked=settlement.Fingerprint();
            Require(settlement.TryUpgrade(original.Id)==UpgradeResult.HeadquartersTier &&
                settlement.Fingerprint()==locked,"locked purchase atomic "+def.Id);
            var complete=SettlementProgression.InspectEffect(upgraded with {PurchasedNodes=2});
            Require(complete.Current==current.Next && complete.Next==null,"complete effect "+def.Id);
        }
        Require(settlement.InstalledPowerCapacity==160,"paid generator capacity doubled");
        Console.WriteLine("TOWER_M05_INDUSTRIAL_UPGRADE_EFFECTS_OK facilities="+settlement.Buildings.Count);
        return checks;
    }
}
