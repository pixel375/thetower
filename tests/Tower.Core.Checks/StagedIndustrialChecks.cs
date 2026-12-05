using Tower.Core;

/// <summary>Earned HQ1–4 witness constrained by the proposed unlock table.
/// Exercises actual staged construction and recipe guards, without changing
/// the ordinary production reducer or the legacy prototype policy.</summary>
internal static class StagedIndustrialChecks
{
    public static int Run()
    {
        var s=new SettlementSession(stagedIndustrialUnlocks:true);
        int checks=0;
        void Require(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException("Staged industry: "+message);
            checks++;
        }
        void Until(Func<bool> condition,string message)
        {
            for(int t=0;t<240 && !condition();t++)s.AdvanceOneSecond();
            Require(condition(),message);
        }
        long Build(string type,SettlementTile tile)
        {
            Require(IndustrialUnlockSchedule.BuildingLevel(type)<=s.HeadquartersLevel,"candidate construction threshold "+type);
            Until(()=>s.CheckBuild(type,tile)==BuildResult.Allowed,"afford "+type);
            var stock=s.Inventory;
            Require(s.TryBuild(type,tile)==BuildResult.Allowed,"construct "+type);
            foreach(var c in SettlementSession.Definition(type).Costs)
                Require(s.Inventory.Get(c.ResourceId).Quantity==stock.Get(c.ResourceId).Quantity-c.Quantity,"exact cost "+type+"/"+c.ResourceId);
            return s.BuildingAt(tile)!.Id;
        }
        var completedRecipes=new HashSet<string>(StringComparer.Ordinal);
        void Order(long id,string recipeId)
        {
            Require(IndustrialUnlockSchedule.RecipeLevel(recipeId)<=s.HeadquartersLevel,"candidate recipe threshold "+recipeId);
            var b=s.Buildings.Single(x=>x.Id==id);
            var recipe=SettlementManufacturing.FindRecipe(b.TypeId,recipeId)!;
            long before=s.Inventory.Get(recipe.Output.ResourceId).Quantity;
            Require(s.TrySetManufacturingOrder(id,recipeId,ProductionMode.Quantity,1),"select "+recipeId);
            Until(()=>s.CheckManufacturing(id)==ManufacturingStatus.OrderComplete,"finish "+recipeId);
            Require(s.Inventory.Get(recipe.Output.ResourceId).Quantity==before+recipe.Output.Quantity,"exact output "+recipeId);
            completedRecipes.Add(recipeId);
        }
        void StageComplete(int level)
        {
            Require(s.HeadquartersLevel==level && s.StagedIndustrialUnlocks,"actual HQ stage "+level);
            string beforeLocks=s.Fingerprint();
            foreach(var item in IndustrialUnlockSchedule.Buildings.Where(x=>x.Value>level))
                Require(s.CheckBuild(item.Key,new(0,0))==BuildResult.HeadquartersUnlock &&
                    s.TryBuild(item.Key,new(0,0))==BuildResult.HeadquartersUnlock,"locked facility "+item.Key);
            Require(s.Fingerprint()==beforeLocks,"rejected construction nonmutation");
            Require(s.Buildings.Select(x=>x.TypeId).ToHashSet(StringComparer.Ordinal).SetEquals(
                IndustrialUnlockSchedule.Buildings.Where(x=>x.Value<=level).Select(x=>x.Key)),
                "all and only staged facilities constructed HQ"+level);
            Require(completedRecipes.SetEquals(IndustrialUnlockSchedule.Recipes.Where(x=>x.Value<=level).Select(x=>x.Key)),
                "all and only staged recipes completed HQ"+level);
            Require(s.Inventory.Materials.Values.All(x=>x.Quantity>=0 && (x.Capacity is not long cap || x.Quantity<=cap)),
                "inventory capacity HQ"+level);
            Console.WriteLine($"TOWER_M05_STAGED_HQ level={level} xp={s.Experience} facilities={s.Buildings.Count} recipes={completedRecipes.Count}");
        }
        void EarnNextHQ()
        {
            int old=s.HeadquartersLevel;
            long oldXp=s.Experience,oldGold=s.Inventory.Get("gold").Quantity;
            s.AdvanceOffline(60);
            Require(s.Experience==oldXp,"industry grants no passive XP");
            Require(s.CheckHeadquartersUpgrade()==UpgradeResult.PlayerLevel,"HQ must wait for earned player level");
            var run=s.BeginStarterExpedition()??throw new InvalidOperationException("Staged expedition refused.");
            Require(s.TryUpgradeHeadquarters()==UpgradeResult.ExpeditionInProgress,"HQ locked during expedition");
            for(int wave=0;wave<2;wave++)
            {
                Require(run.StartWave(),"start earned wave");
                run.AdvanceHost(TimeSpan.FromSeconds(30));
                Require(s.SyncExpeditionRewards(),"bank completed wave");
                Require(!s.SyncExpeditionRewards(),"cannot bank wave twice");
            }
            run.Withdraw();
            Require(s.FinishExpedition(),"return from earned waves");
            Require(s.Experience==oldXp+10 && s.Inventory.Get("gold").Quantity==oldGold+40 &&
                s.PlayerLevel==old+1,"exact earned level and gold");
            Until(()=>s.CheckHeadquartersUpgrade()==UpgradeResult.Allowed,"afford HQ"+(old+1));
            var stock=s.Inventory;
            Require(s.TryUpgradeHeadquarters()==UpgradeResult.Allowed && s.HeadquartersLevel==old+1,"paid HQ upgrade");
            foreach(var cost in SettlementProgression.HeadquartersCost(old))
                Require(s.Inventory.Get(cost.ResourceId).Quantity==stock.Get(cost.ResourceId).Quantity-cost.Quantity,"exact HQ debit "+cost.ResourceId);
            Require(s.Experience==oldXp+10,"HQ purchase grants no additional XP");
        }

        Build("lumber",new(4,3));
        Build("quarry",new(13,3));
        Build("raw-warehouse",new(5,4));
        Build("crafted-warehouse",new(5,3));
        long workshop=Build("workshop",new(6,5));
        Order(workshop,"make-plank");
        long stone=Build("stone-processing-plant",new(6,6));
        Order(stone,"process-stone");
        StageComplete(1);
        Require(s.TrySetProductionMode(stone,ProductionMode.Continuous,0),"replenish stone for later stages");
        EarnNextHQ();

        Build("copper-mine",new(4,12));
        Build("iron-mine",new(13,12));
        Build("coal-mine",new(1,14));
        long smelter=Build("smelter",new(6,4));
        Order(smelter,"smelt-copper");
        Order(smelter,"smelt-iron");
        Build("basic-generator",new(8,4));
        StageComplete(2);
        EarnNextHQ();

        Build("oil-pump",new(15,1));
        Build("liquid-storage-tank",new(5,5));
        long refinery=Build("oil-refinery",new(7,5));
        Order(refinery,"refine-fuel");
        Order(smelter,"smelt-iron");
        long factory=Build("manufacturing-plant",new(7,4));
        Order(factory,"make-copper-wire");
        Order(factory,"make-iron-plate");
        Build("oil-power-plant",new(10,4));
        StageComplete(3);
        string beforeRecipeLock=s.Fingerprint();
        Require(!s.TrySetManufacturingOrder(factory,"make-gears",ProductionMode.Quantity,1) &&
            s.EligibleManufacturingRecipes("manufacturing-plant").Count==2 &&
            s.Fingerprint()==beforeRecipeLock,"HQ3 gear lock is atomic");
        EarnNextHQ();
        Require(s.EligibleManufacturingRecipes("manufacturing-plant").Count==3,"HQ4 automatically unlocks gear");

        Build("solar-panel-station",new(9,4));
        Order(factory,"make-gears");
        StageComplete(4);
        Require(s.InstalledPowerCapacity==80 && s.Inventory.Get("gears").Quantity==1 &&
            s.Experience==30 && s.Keys==0 && s.Gems==0,"earned powered industry without artificial grants");
        string dir=Path.Combine(Path.GetTempPath(),"tower-staged-industry-"+Guid.NewGuid().ToString("N"));
        try
        {
            var store=new SettlementSaveStore(Path.Combine(dir,"settlement.json"));
            var anchor=new DateTimeOffset(2026,1,1,0,0,0,TimeSpan.Zero);
            Require(store.Save(s,anchor,0)==1,"save earned HQ4 industry");
            var restored=store.Load()!.Session;
            Require(restored.StagedIndustrialUnlocks && restored.HeadquartersLevel==4 && restored.Fingerprint()==s.Fingerprint(),"earned HQ4 save roundtrip");
            for(int t=0;t<60;t++)s.AdvanceOneSecond();
            restored.AdvanceOffline(60);
            Require(restored.Fingerprint()==s.Fingerprint(),"earned staged settlement offline parity");

            // Recompute the checksum to test semantic validation, not checksum failure.
            var envelope=System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(dir,"settlement.json")))!.AsObject();
            var payload=System.Text.Json.Nodes.JsonNode.Parse(Convert.FromBase64String(envelope["Payload"]!.GetValue<string>()))!.AsObject();
            void Reject(string name,int schema,int hq,string rules)
            {
                var altered=payload.DeepClone().AsObject();
                altered["Schema"]=schema;
                var state=altered["State"]!.AsObject();
                state["HeadquartersLevel"]=hq;
                state["Rules"]=rules;
                byte[] bytes=System.Text.Encoding.UTF8.GetBytes(altered.ToJsonString());
                var wrapper=envelope.DeepClone().AsObject();
                wrapper["Payload"]=Convert.ToBase64String(bytes);
                wrapper["Sha256"]=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
                string path=Path.Combine(dir,name+".json");
                File.WriteAllText(path,wrapper.ToJsonString());
                bool rejected=false;
                try{rejected=new SettlementSaveStore(path).Load()==null;}
                catch(InvalidDataException){rejected=true;}
                Require(rejected,"reject "+name);
            }
            Reject("locked-solar",24,3,SettlementSession.RulesVersion);
            Reject("future-policy",23,4,"settlement-industry-v27");
        }
        finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
        Console.WriteLine("TOWER_M05_EARNED_STAGED_INDUSTRY_OK");
        return checks;
    }
}
