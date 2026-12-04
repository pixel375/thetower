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
        Console.WriteLine("TOWER_M05_MATERIAL_ACCOUNTING_OK recipes="+SettlementManufacturing.Recipes.Count);
        return checks;
    }
}
