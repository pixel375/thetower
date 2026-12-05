using Tower.Core;

internal static class IndustrialMaterialAccountingChecks
{
    public static int Run()
    {
        int checks=0;
        void Require(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException("Material accounting: "+message);
            checks++;
        }
        void Reject(Action action,string message)
        {
            try{action();}
            catch(Exception e) when(e is ArgumentException or OverflowException){checks++;return;}
            throw new InvalidOperationException("Material accounting accepted "+message);
        }
        MaterialEfficiencyBatch Next(MaterialEfficiencyEpoch e)=>IndustrialMaterialAccounting.Next(e,
            e.FacilityId,e.BuildingId,e.RecipeId,e.SavingsBasisPoints);
        foreach(var recipe in SettlementManufacturing.Recipes)
        foreach(int savings in new[]{0,1,1000,2000})
        {
            var epoch=new MaterialEfficiencyEpoch(1,recipe.BuildingId,recipe.Id,savings);
            var totals=recipe.Inputs.ToDictionary(x=>x.ResourceId,_=>0L);
            for(int n=1;n<=100;n++)
            {
                var batch=Next(epoch);
                Require(batch.NextEpoch.CompletedBatches==n &&
                    batch.Debits.SequenceEqual(Next(epoch).Debits),"read-only deterministic quote");
                foreach(var input in recipe.Inputs)
                {
                    long debit=batch.Debits.Where(x=>x.ResourceId==input.ResourceId).Sum(x=>x.Quantity);
                    totals[input.ResourceId]+=debit;
                    long exactNumerator=input.Quantity*n*(10000-savings);
                    Require(debit>=0 && debit<=input.Quantity &&
                        totals[input.ResourceId]==(exactNumerator+9999)/10000,
                        "prefix fully prepaid "+recipe.Id+"/"+input.ResourceId);
                    if(n==1 || savings==0)Require(debit==input.Quantity,"first/neutral cost");
                }
                epoch=batch.NextEpoch;
            }
        }
        var gear=new MaterialEfficiencyEpoch(7,"manufacturing-plant","make-gears",1000);
        var stock=SettlementInventory.CreateNew().TryBatch([], [new("iron-plate",1)])!;
        var first=Next(gear);
        Require(first.Debits.Single().Quantity==1,"first gear not free");
        // Full output storage must leave the accounting epoch unchanged.
        var full=stock.WithCapacity("gears",0);
        Require(full.TryBatch(first.Debits,SettlementManufacturing.GearRecipe.Outputs)==null &&
            gear.CompletedBatches==0,"blocked output never advances epoch");
        var empty=SettlementInventory.CreateNew();
        Require(empty.TryBatch(first.Debits,SettlementManufacturing.GearRecipe.Outputs)==null &&
            gear.CompletedBatches==0,"missing input never advances epoch");
        // An isolated paid material exchange witness; power and actual work
        // remain the existing powered reducer's responsibility in live play.
        long paid=0;
        for(int n=1;n<=10;n++)
        {
            var quote=Next(gear);
            if(quote.Debits.Count>0 && stock.Get("iron-plate").Quantity==0)
                stock=stock.TryBatch([], [new("iron-plate",1)])!;
            var committed=stock.TryBatch(quote.Debits,SettlementManufacturing.GearRecipe.Outputs);
            Require(committed!=null,"material exchange fits");
            paid+=quote.Debits.Sum(x=>x.Quantity);
            gear=quote.NextEpoch;
            stock=committed!.TryBatch([new("gears",1)],[])!;
        }
        Require(paid==9 && gear.CompletedBatches==10,"ten gear material completions pay nine plates");
        var newEpoch=new MaterialEfficiencyEpoch(7,"manufacturing-plant","make-gears",1000);
        Require(Next(newEpoch).Debits.Single().Quantity==1,"restart forfeits prepayment without grant");
        Reject(()=>IndustrialMaterialAccounting.Next(gear,8,gear.BuildingId,gear.RecipeId,1000),"other facility");
        Reject(()=>IndustrialMaterialAccounting.Next(gear,7,gear.BuildingId,"make-iron-plate",1000),"other recipe");
        Reject(()=>IndustrialMaterialAccounting.Next(gear,7,gear.BuildingId,gear.RecipeId,2000),"changed research rate");
        Reject(()=>Next(gear with {CompletedBatches=-1}),"negative completions");
        Reject(()=>Next(gear with {SavingsBasisPoints=2001}),"above prototype cap");
        Reject(()=>Next(gear with {RecipeId="unknown"}),"unknown recipe");
        Reject(()=>Next(gear with {CompletedBatches=long.MaxValue}),"epoch overflow");
        var huge=gear with {CompletedBatches=long.MaxValue-1};
        var hugeQuote=Next(huge);
        Require(hugeQuote.NextEpoch.CompletedBatches==long.MaxValue &&
            hugeQuote.Debits.Sum(x=>x.Quantity)<=1,"large count exact arithmetic");
        // The prior nine paid completions are a synthetic epoch fixture.
        // Only a validated future settlement owner can create a live epoch.
        var prepaid=new ManufacturingBatchDemand(7,SettlementManufacturing.GearRecipe,
            ProductionMode.Quantity,1){MaterialEpoch=gear with {CompletedBatches=9}};
        var unpaid=new ManufacturingBatchDemand(8,SettlementManufacturing.GearRecipe,ProductionMode.Quantity,1)
            {MaterialEpoch=new MaterialEfficiencyEpoch(8,"manufacturing-plant","make-gears",1000)};
        var mixed=ManufacturingBatchPlanner.Plan(empty,new[]{unpaid,prepaid},0);
        Require(mixed.SelectedIds.SequenceEqual(new long[]{7}) &&
            mixed.ProjectedInventory.Get("gears").Quantity==1 &&
            mixed.ProjectedInventory.Get("iron-plate").Quantity==0 &&
            mixed.CompletedMaterialEpochs.Count==1 &&
            mixed.CompletedMaterialEpochs[7].CompletedBatches==10,"prepaid batch admitted without fresh input");
        var both=ManufacturingBatchPlanner.Plan(empty.TryBatch([], [new("iron-plate",1)])!,
            new[]{unpaid,prepaid},0);
        Require(both.SelectedIds.Count==2 && both.ProjectedInventory.Get("gears").Quantity==2 &&
            both.ProjectedInventory.Get("iron-plate").Quantity==0 &&
            both.CompletedMaterialEpochs[8].CompletedBatches==1,"mixed costs exact shared allocation");
        var capped=ManufacturingBatchPlanner.Plan(empty.WithCapacity("gears",0),new[]{prepaid},0);
        Require(capped.SelectedIds.Count==0 && capped.CompletedMaterialEpochs.Count==0,
            "prepaid does not bypass storage");
        var paused=ManufacturingBatchPlanner.Plan(empty,new[]{prepaid with {Mode=ProductionMode.Paused,Units=0}},0);
        Require(paused.SelectedIds.Count==0 && paused.CompletedMaterialEpochs.Count==0,"pause does not spend prepayment");
        var target=ManufacturingBatchPlanner.Plan(empty,new[]{prepaid with {Mode=ProductionMode.TargetInventory,Units=1},
            new ManufacturingBatchDemand(9,SettlementManufacturing.GearRecipe,ProductionMode.TargetInventory,1)
            {MaterialEpoch=prepaid.MaterialEpoch! with {FacilityId=9}}},0);
        Require(target.SelectedIds.Count==1 && target.CompletedMaterialEpochs.Count==1 &&
            target.ProjectedInventory.Get("gears").Quantity==1,"prepaid still respects shared target");
        Reject(()=>ManufacturingBatchPlanner.Plan(empty,new[]{prepaid with {FacilityId=42}},0),"wrong owner in planner");
        Reject(()=>ManufacturingBatchPlanner.Plan(empty,new[]{prepaid with {Recipe=SettlementManufacturing.GearRecipe with {Inputs=Array.Empty<MaterialAmount>()}}},0),
            "synthetic empty recipe");
        Reject(()=>ManufacturingBatchPlanner.Plan(empty,new[]{prepaid with {Recipe=SettlementManufacturing.GearRecipe with {Output=new("gold",1)}}},0),
            "substituted output");

        var candidate=new IndustrialPowerCandidate(prepaid,40);
        var op=new PoweredOperation(candidate,1,11);
        var blackout=IndustrialPoweredTick.Plan(empty,new[]{op},0,Array.Empty<FuelGenerator>());
        Require(blackout.Operations.Single().Admitted && !blackout.Operations.Single().Completed &&
            blackout.CompletedMaterialEpochs.Count==0 && blackout.ProjectedInventory.Get("gears").Quantity==0,
            "prepaid batch still needs electricity");
        var partial=IndustrialPoweredTick.Plan(empty,new[]{op},20,Array.Empty<FuelGenerator>());
        Require(!partial.Operations.Single().Completed && partial.Operations.Single().Remainder==500000 &&
            partial.CompletedMaterialEpochs.Count==0,"partial work does not advance accounting");
        var completeTick=IndustrialPoweredTick.Plan(empty,new[]{op},40,Array.Empty<FuelGenerator>());
        Require(completeTick.Operations.Single().Completed && completeTick.Operations.Single().OrderUnits==0 &&
            completeTick.CompletedMaterialEpochs[7].CompletedBatches==10 &&
            completeTick.ProjectedInventory.Get("gears").Quantity==1 &&
            !completeTick.Admission.ProtectedInputs.ContainsKey("iron-plate"),"actual powered completion advances prepaid epoch");
        var nextPaid=prepaid with {MaterialEpoch=completeTick.CompletedMaterialEpochs[7]};
        var nextTick=IndustrialPoweredTick.Plan(completeTick.ProjectedInventory,
            new[]{new PoweredOperation(new IndustrialPowerCandidate(nextPaid,40),1,11)},40,Array.Empty<FuelGenerator>());
        Require(!nextTick.Operations.Single().Admitted && nextTick.CompletedMaterialEpochs.Count==0,
            "next batch must pay again");
        Require(empty.Get("gears").Quantity==0 && prepaid.MaterialEpoch!.CompletedBatches==9,
            "planning never mutates opening stock or epoch");
        // Combined contention: two fresh plate consumers and one prepaid
        // consumer share one plate, half electrical supply and one paid fuel.
        var combinedRecipe=IndustrialEfficiency.Project("manufacturing-plant","make-gears",new(0,1000));
        var combinedStock=empty.TryBatch([], [new("iron-plate",1),new("coal",1)])!;
        PoweredOperation Combined(long id,long count)=>new(new IndustrialPowerCandidate(
            new ManufacturingBatchDemand(id,combinedRecipe,ProductionMode.Quantity,1)
            {MaterialEpoch=new MaterialEfficiencyEpoch(id,"manufacturing-plant","make-gears",1000,count)},36),2,11);
        var combined=IndustrialPoweredTick.Plan(combinedStock,
            new[]{Combined(11,0),Combined(12,0),Combined(13,9)},18,
            new[]{new FuelGenerator(20,"coal",18,132)});
        Require(combined.Admission.AdmittedIds.Count==2 && combined.Admission.AdmittedIds.Contains(13) &&
            combined.Admission.DeferredIds.Count==1,"prepaid and one competing paid batch admitted");
        Require(combined.Admission.Fuel.Delivery.Demand==72 &&
            combined.Admission.Fuel.Delivery.Served==36 &&
            combined.Admission.Fuel.Delivery.Efficiency==500000,"shared proportional shortage with researched power");
        Require(combined.Operations.Count(x=>x.Completed)==2 &&
            combined.CompletedMaterialEpochs.Count==2 &&
            combined.CompletedMaterialEpochs[13].CompletedBatches==10 &&
            combined.ProjectedInventory.Get("iron-plate").Quantity==0 &&
            combined.ProjectedInventory.Get("gears").Quantity==2,"exact combined material completion");
        Require(combined.Admission.Fuel.Delivery.RenewableUsed==18 &&
            combined.Admission.Fuel.Debits.Single().Quantity==1 &&
            combined.Admission.Fuel.Generators.Single().NextCredit==114 &&
            combined.ProjectedInventory.Get("coal").Quantity==0,"renewable first and researched fuel conservation");
        Require(combined.NextCursor!=0 && combined.NextCursor!=13 &&
            combined.Admission.ContestedIds.SequenceEqual(new long[]{11,12}),"rotate scarce paid batch only");
        Require(combinedStock.Get("iron-plate").Quantity==1 && combinedStock.Get("coal").Quantity==1 &&
            combinedStock.Get("gears").Quantity==0,"combined planner is read only");
        Console.WriteLine("TOWER_M05_COMBINED_RESEARCH_ALLOCATION_OK");
        Console.WriteLine("TOWER_M05_PREPAID_ALLOCATION_OK");
        Console.WriteLine("TOWER_M05_MATERIAL_ACCOUNTING_OK recipes="+SettlementManufacturing.Recipes.Count);
        return checks;
    }
}
