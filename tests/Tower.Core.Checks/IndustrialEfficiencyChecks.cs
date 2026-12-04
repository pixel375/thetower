using Tower.Core;

internal static class IndustrialEfficiencyChecks
{
    public static int Run()
    {
        int checks=0;
        void Require(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException("Efficiency foundation: "+message);
            checks++;
        }
        void Reject(Action action,string message)
        {
            try{action();}
            catch(ArgumentException){checks++;return;}
            throw new InvalidOperationException("Efficiency foundation accepted "+message);
        }

        foreach(var recipe in SettlementManufacturing.Recipes)
        {
            var neutral=IndustrialEfficiency.Project(recipe.BuildingId,recipe.Id,default);
            Require(ReferenceEquals(neutral,recipe),"neutral uses authored recipe "+recipe.Id);
            foreach(var rates in new[]{new IndustrialEfficiencyRates(1,1),new(2500,2500),
                new(5000,5000),new(9999,9999)})
            {
                var projected=IndustrialEfficiency.Project(recipe.BuildingId,recipe.Id,rates);
                Require(projected.Id==recipe.Id && projected.BuildingId==recipe.BuildingId &&
                    projected.Output==recipe.Output && projected.Outputs.SequenceEqual(recipe.Outputs) &&
                    projected.Work==recipe.Work && projected.MinimumHeadquartersLevel==recipe.MinimumHeadquartersLevel,
                    "identity, output, work and gate unchanged "+recipe.Id);
                Require(projected.Inputs.Select(i=>i.ResourceId).SequenceEqual(recipe.Inputs.Select(i=>i.ResourceId)),
                    "dependency edges unchanged "+recipe.Id);
                for(int i=0;i<recipe.Inputs.Count;i++)
                    Require(projected.Inputs[i].Quantity>=1 &&
                        projected.Inputs[i].Quantity<=recipe.Inputs[i].Quantity,
                        "no free ingredient or increased debit "+recipe.Id);
                Require(recipe.RequiredPower==0?projected.RequiredPower==0:
                    projected.RequiredPower>=1 && projected.RequiredPower<=recipe.RequiredPower,
                    "no free powered recipe "+recipe.Id);
                Require(ReferenceEquals(SettlementManufacturing.FindRecipe(recipe.BuildingId,recipe.Id),recipe),
                    "authored registry unchanged "+recipe.Id);
            }
        }
        Require(IndustrialEfficiency.Discount(3,5000)==2,"round cost up");
        Require(IndustrialEfficiency.Discount(1,9999)==1,"single unit remains payable");
        Require(IndustrialEfficiency.Discount(long.MaxValue,0)==long.MaxValue,"no overflow");
        Require(IndustrialEfficiency.Discount(0,9999)==0,"unpowered remains unpowered");
        Reject(()=>IndustrialEfficiency.Discount(-1,0),"negative authored amount");
        Reject(()=>IndustrialEfficiency.Discount(1,-1),"negative rate");
        Reject(()=>IndustrialEfficiency.Discount(1,10000),"free recipe rate");
        Reject(()=>IndustrialEfficiency.Project("workshop","",default),"implicit recipe");
        Reject(()=>IndustrialEfficiency.Project("workshop","smelt-iron",default),"wrong facility");
        Reject(()=>IndustrialEfficiency.Project("workshop","make-plank",new(0,10000)),"invalid rate on unpowered recipe");

        // Existing whole-batch planner sees distinct actual costs for two
        // facilities, not a shared global discount. This is an isolated test.
        var stock=SettlementInventory.CreateNew();
        var normal=SettlementManufacturing.WorkshopRecipe;
        var efficient=IndustrialEfficiency.Project("workshop","make-plank",new(5000,0));
        Require(efficient.Inputs.Single().Quantity==1 && normal.Inputs.Single().Quantity==2,
            "research changes only the projected instance");
        var plan=ManufacturingBatchPlanner.Plan(stock,new[]{
            new ManufacturingBatchDemand(1,normal,ProductionMode.Continuous,0),
            new ManufacturingBatchDemand(2,efficient,ProductionMode.Continuous,0)},0);
        Require(plan.SelectedIds.Count==2,"both mixed-cost batches admitted");
        Require(plan.ProjectedInventory.Get("wood").Quantity==1 &&
            plan.ProjectedInventory.Get("plank").Quantity==2,"exact mixed-cost debit and output");
        Require(stock.Get("wood").Quantity==4 && stock.Get("plank").Quantity==0,
            "projection never mutates original stock");
        var gear=IndustrialEfficiency.Project("manufacturing-plant","make-gears",new(5000,5000));
        Require(gear.RequiredPower==20 && gear.Inputs.Single().Quantity==1,
            "independent power reduction without zero material");
        var gearStock=stock.TryBatch([], [new("iron-plate",1)])!;
        var power=IndustrialPowerAdmission.Plan(gearStock,new[]{
            new IndustrialPowerCandidate(new ManufacturingBatchDemand(3,gear,ProductionMode.Continuous,0),
                gear.RequiredPower)},20,Array.Empty<FuelGenerator>());
        Require(power.AdmittedIds.SequenceEqual(new long[]{3}) &&
            power.Fuel.Delivery.Demand==20 && power.Fuel.Delivery.Served==20,
            "projected power demand admitted at exact reduced rate");
        Require(gearStock.Get("iron-plate").Quantity==1,"admission is not a debit");
        Console.WriteLine("TOWER_M05_EFFICIENCY_FOUNDATION_OK recipes="+SettlementManufacturing.Recipes.Count);
        return checks;
    }
}
