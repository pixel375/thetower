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
            if(level<4)Require(s.TryBuildRegionalCenter(new(2,2),RegionalSpecialization.Extraction)==BuildResult.HeadquartersUnlock,"regional HQ lock");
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
        Require(s.InspectTransportVehicleStyle()==TransportVehicleStyle.Cart,"early installed industry shows carts");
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
        Require(s.InspectTransportVehicleStyle()==TransportVehicleStyle.IndustrialHauler,"installed smelter and generator support haulers");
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
        Require(s.InspectTransportVehicleStyle()==TransportVehicleStyle.IndustrialHauler,"HQ alone does not change transportation");
        Require(s.EligibleManufacturingRecipes("manufacturing-plant").Count==3,"HQ4 automatically unlocks gear");

        Build("solar-panel-station",new(9,4));
        Require(s.InspectTransportVehicleStyle()==TransportVehicleStyle.ElectricCarrier,"installed factory and solar support electric carrier");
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
            string transportStyleBefore=restored.Fingerprint();
            Require(restored.InspectTransportVehicleStyle()==TransportVehicleStyle.ElectricCarrier &&
                restored.Fingerprint()==transportStyleBefore,"restored fleet style is derived and read-only");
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
            Reject("locked-solar",26,3,SettlementSession.RulesVersion);
            Reject("future-policy",23,4,"settlement-industry-v27");

            // Consolidated QC: extend the same legitimately earned HQ4
            // settlement with paid roads, individual research and competing
            // production. Compare physical gross flows across a split restart.
            SettlementTile[] route=[new(7,6),new(9,7),new(9,6),new(9,5),
                new(10,5),new(11,5),new(12,5),new(13,5),new(13,4)];
            foreach(var tile in route)
            {
                Until(()=>s.CheckRoad(tile)==BuildResult.Allowed,"afford QC road");
                Require(s.TryBuildRoad(tile)==BuildResult.Allowed,"paid QC road");
            }
            Require(s.ExtractionTransportBonus(s.BuildingAt(new(13,3))!)==10 &&
                s.ManufacturingTransportBonus(s.Buildings.Single(b=>b.Id==stone))==10 &&
                s.ExtractionTransportBonus(s.BuildingAt(new(4,3))!)==0,"combined connected and unconnected industry");
            long secondFactory=Build("manufacturing-plant",new(11,4));
            long coalPlant=s.Buildings.Single(b=>b.TypeId=="basic-generator").Id;
            Until(()=>s.CheckMaterialResearch(factory)==UpgradeResult.Allowed,"afford material efficiency");
            Require(s.TryResearchMaterial(factory)==UpgradeResult.Allowed,"paid material efficiency");
            Until(()=>s.CheckPowerResearch(factory)==UpgradeResult.Allowed,"afford power efficiency");
            Require(s.TryResearchPower(factory)==UpgradeResult.Allowed,"paid power efficiency");
            Until(()=>s.CheckFuelResearch(coalPlant)==UpgradeResult.Allowed,"afford fuel efficiency");
            Require(s.TryResearchFuel(coalPlant)==UpgradeResult.Allowed,"paid fuel efficiency");
            Require(s.TrySetManufacturingOrder(smelter,"smelt-iron",ProductionMode.Continuous,0) &&
                s.TrySetManufacturingOrder(refinery,"refine-fuel",ProductionMode.Continuous,0) &&
                s.TrySetManufacturingOrder(secondFactory,"make-iron-plate",ProductionMode.Continuous,0) &&
                s.TrySetManufacturingOrder(factory,"make-gears",ProductionMode.Continuous,0),
                "configure complete active industry");
            // A fresh paid order prevents a completed finite order from
            // making a parity test pass solely because nothing is operating.
            long openingGear=s.Buildings.Single(b=>b.Id==factory).LifetimeOutput;
            long xp=s.Experience,keys=s.Keys,gems=s.Gems,gold=s.Inventory.Get("gold").Quantity;
            Require(store.Save(s,anchor,1)==2,"persist mixed QC setup");
            var offlineSession=store.Load()!.Session;
            var samples=new List<IndustrialMaterialFlow>();
            const int duration=120;
            for(int t=0;t<duration;t++)
            {
                var opening=s.Inventory;
                s.AdvanceOneSecond();
                var sample=s.LastIndustrialFlow!;
                samples.AddRange(sample.Materials);
                foreach(var material in s.Inventory.Materials.Values)
                {
                    long net=sample.Materials.Where(x=>x.MaterialId==material.Id).Sum(x=>x.Net);
                    Require(material.Quantity-opening.Get(material.Id).Quantity==net,"mixed per-tick net "+material.Id);
                    Require(material.Quantity>=0 && (material.Capacity is not long cap || material.Quantity<=cap),
                        "mixed stock bounds "+material.Id);
                }
            }
            var firstReport=offlineSession.AdvanceOffline(37);
            Require(store.Save(offlineSession,anchor.AddSeconds(37),2)==3,"persist partial offline QC");
            offlineSession=store.Load()!.Session;
            var secondReport=offlineSession.AdvanceOffline(83);
            IndustrialMaterialFlow[] Aggregate(IEnumerable<IndustrialMaterialFlow> rows)=>rows
                .GroupBy(x=>x.MaterialId,StringComparer.Ordinal).OrderBy(x=>x.Key,StringComparer.Ordinal)
                .Select(x=>new IndustrialMaterialFlow(x.Key,x.Sum(y=>y.Produced),x.Sum(y=>y.Consumed))).ToArray();
            Require(offlineSession.Fingerprint()==s.Fingerprint(),"combined online vs split offline restart fingerprint");
            Require(Aggregate(firstReport.GrossMaterialFlow.Concat(secondReport.GrossMaterialFlow)).SequenceEqual(Aggregate(samples)),
                "combined offline gross equals online gross");
            Require(firstReport.ElapsedSeconds+secondReport.ElapsedSeconds==duration,"combined elapsed time exact");
            Require(s.Buildings.Single(b=>b.Id==factory).LifetimeOutput>openingGear &&
                samples.Any(x=>x.MaterialId=="iron-plate" && x.Consumed>0) &&
                samples.Any(x=>x.MaterialId=="coal" && x.Consumed>0),"actual powered and material activity");
            Require(s.Experience==xp && s.Keys==keys && s.Gems==gems && s.Inventory.Get("gold").Quantity==gold,
                "mixed industry grants no passive expedition rewards");
            Console.WriteLine("TOWER_M05_CONSOLIDATED_INDUSTRY_QC_OK");

            // Paid regional center ledger on the same earned settlement.
            // Stop the plate consumer and replenish iron for construction.
            Require(s.TrySetProductionMode(factory,ProductionMode.Paused,0) &&
                s.TrySetProductionMode(secondFactory,ProductionMode.Paused,0),"pause regional construction consumers");
            var centerTile=new SettlementTile(6,3);
            Until(()=>s.CheckRegionalCenter(centerTile,RegionalSpecialization.Extraction)==BuildResult.Allowed,"afford regional center");
            var centerStock=s.Inventory;
            Require(s.TryBuildRegionalCenter(centerTile,RegionalSpecialization.Extraction)==BuildResult.Allowed &&
                s.HasRegionalCenter(centerTile),"paid extraction center");
            foreach(var cost in RegionalCommandPreview.ProposedCost)
                Require(s.Inventory.Get(cost.ResourceId).Quantity==centerStock.Get(cost.ResourceId).Quantity-cost.Quantity,
                    "regional exact cost "+cost.ResourceId);
            string centerBefore=s.Fingerprint();
            Require(s.TryBuildRegionalCenter(centerTile,RegionalSpecialization.Manufacturing)==BuildResult.Occupied &&
                s.TryBuildRoad(centerTile)==BuildResult.Occupied &&
                s.CheckBuild("workshop",centerTile)==BuildResult.Occupied &&
                s.CheckPlacement(centerTile,1,1,false)==PlacementResult.Occupied &&
                !s.TryRelocate(new Dictionary<long,SettlementTile>{{workshop,centerTile}}) &&
                !s.TryRelocateRegionalCenter(centerTile,new(7,7)) && s.Fingerprint()==centerBefore,
                "regional center protects occupancy and rejects invalid actions atomically");
            Require(s.InspectRegionalCoverage().Facilities.Single(x=>x.FacilityId==s.BuildingAt(new(4,3))!.Id).BonusPercent==10,
                "paid center preview covers lumber");
            Require(s.TryRelocateRegionalCenter(centerTile,new(6,2)) && !s.HasRegionalCenter(centerTile) &&
                s.RegionalCenters.Single().Specialization==RegionalSpecialization.Extraction,"free relocation preserves specialization");
            var regionalStore=new SettlementSaveStore(Path.Combine(dir,"regional.json"));
            Require(regionalStore.Save(s,anchor,0)==1,"save paid center");
            var regionalRestored=regionalStore.Load()!.Session;
            Require(regionalRestored.RegionalCenters.SequenceEqual(s.RegionalCenters) &&
                regionalRestored.Fingerprint()==s.Fingerprint(),"regional save roundtrip");
            var beforeRemoval=regionalRestored.Inventory;
            Require(regionalRestored.TryRemoveRegionalCenter(new(6,2)) && regionalRestored.RegionalCenters.Count==0 &&
                regionalRestored.Inventory.Materials.Values.SequenceEqual(beforeRemoval.Materials.Values),
                "removal restores occupancy without refund");
            Console.WriteLine("TOWER_M05_REGIONAL_CENTER_LEDGER_OK");

            // The restored and original paid centers must affect the actual
            // economy, not merely the coverage preview. Compare nominal
            // extraction and observed active/offline work after a paid debit.
            var lumber=s.BuildingAt(new(4,3))!;
            Require(s.RegionalProductionBonus(lumber)==10 &&
                s.RegionalProductionBonus(s.BuildingAt(new(13,3))!)==0,
                "specialized live extraction coverage");
            Require(s.InspectIndustry().Resources.Single(x=>x.MaterialId=="wood").NominalProductionPerMinute==33m,
                "regional nominal extraction rate");
            var manufacturingTile=new SettlementTile(6,2);
            Require(s.TryRelocateRegionalCenter(manufacturingTile,new(6,1)),"move first center away");
            manufacturingTile=new(6,3);
            Until(()=>s.CheckRegionalCenter(manufacturingTile,RegionalSpecialization.Manufacturing)==BuildResult.Allowed,
                "afford manufacturing center");
            Require(s.TryBuildRegionalCenter(manufacturingTile,RegionalSpecialization.Manufacturing)==BuildResult.Allowed,
                "paid manufacturing center");
            Require(s.RegionalProductionBonus(s.Buildings.Single(b=>b.Id==factory))==10 &&
                s.RegionalProductionBonus(s.Buildings.Single(b=>b.Id==stone))==10 &&
                s.ManufacturingTransportBonus(s.Buildings.Single(b=>b.Id==stone))==10,
                "regional manufacturing and road bonuses both eligible");
            Require(s.TrySetManufacturingOrder(secondFactory,"make-iron-plate",ProductionMode.Continuous,0) &&
                s.TrySetManufacturingOrder(factory,"make-gears",ProductionMode.Continuous,0),"resume mixed regional work");
            long beforeRegionalGear=s.Buildings.Single(b=>b.Id==factory).LifetimeOutput;
            Require(regionalStore.Save(s,anchor,1)==2,"save mixed regional production");
            var regionOffline=regionalStore.Load()!.Session;
            for(int t=0;t<120;t++)s.AdvanceOneSecond();
            regionOffline.AdvanceOffline(120);
            Require(s.Fingerprint()==regionOffline.Fingerprint(),"mixed regional active offline parity");
            Require(s.Buildings.Single(b=>b.Id==factory).LifetimeOutput>beforeRegionalGear,"actual powered regional production");
            Console.WriteLine("TOWER_M05_REGIONAL_PRODUCTION_OK");

            // Exercise nonstacking live ownership, not just a hypothetical
            // preview. Keep the existing paid manufacturing center active.
            Require(s.TrySetProductionMode(factory,ProductionMode.Paused,0) &&
                s.TrySetProductionMode(secondFactory,ProductionMode.Paused,0),"pause iron consumers for overlap fixture");
            var overlapTile=new SettlementTile(3,2);
            Until(()=>s.CheckRegionalCenter(overlapTile,RegionalSpecialization.Extraction)==BuildResult.Allowed,
                "afford second extraction center");
            Require(s.TryBuildRegionalCenter(overlapTile,RegionalSpecialization.Extraction)==BuildResult.Allowed,
                "pay for overlapping center");
            Require(s.RegionalCenters.Count==3 && s.RegionalProductionBonus(s.BuildingAt(new(4,3))!)==10 &&
                s.InspectIndustry().Resources.Single(x=>x.MaterialId=="wood").NominalProductionPerMinute==33m,
                "live overlapping centers do not stack");
            var overlapStore=new SettlementSaveStore(Path.Combine(dir,"overlap.json"));
            Require(overlapStore.Save(s,anchor,0)==1,"persist overlapping centers");
            var overlapEnvelope=System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(dir,"overlap.json")))!.AsObject();
            var overlapPayload=System.Text.Json.Nodes.JsonNode.Parse(
                Convert.FromBase64String(overlapEnvelope["Payload"]!.GetValue<string>()))!.AsObject();
            void CheckRegionalSnapshot(string name,Action<System.Text.Json.Nodes.JsonObject> alter,bool valid)
            {
                var body=overlapPayload.DeepClone().AsObject();
                alter(body);
                byte[] bytes=System.Text.Encoding.UTF8.GetBytes(body.ToJsonString());
                var wrapper=overlapEnvelope.DeepClone().AsObject();
                wrapper["Payload"]=Convert.ToBase64String(bytes);
                wrapper["Sha256"]=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
                string snapshotPath=Path.Combine(dir,name+".json");
                File.WriteAllText(snapshotPath,wrapper.ToJsonString());
                SettlementSession? loaded=null;
                try{loaded=new SettlementSaveStore(snapshotPath).Load()?.Session;}
                catch(InvalidDataException){}
                Require(valid?loaded!=null && loaded.Fingerprint()==s.Fingerprint():loaded==null,
                    "regional semantic snapshot "+name);
            }
            // Positive control proves the rewritten envelope is readable.
            CheckRegionalSnapshot("regional-positive",_=>{},true);
            CheckRegionalSnapshot("regional-duplicate",body=>
            {
                var centers=body["State"]!["RegionalCenters"]!.AsArray();
                centers.Add(centers[0]!.DeepClone());
            },false);
            CheckRegionalSnapshot("regional-invalid-specialization",body=>
                body["State"]!["RegionalCenters"]![0]!["Specialization"]=999,false);
            CheckRegionalSnapshot("regional-occupied",body=>
            {
                body["State"]!["RegionalCenters"]![0]!["Tile"]=System.Text.Json.Nodes.JsonNode.Parse("{\"X\":4,\"Z\":3}");
            },false);
            CheckRegionalSnapshot("regional-old-schema",body=>
            {
                body["Schema"]=24;
                body["State"]!["Rules"]="settlement-industry-v28";
            },false);
            var overlapRestored=overlapStore.Load()!.Session;
            Require(overlapRestored.TryRemoveRegionalCenter(overlapTile) &&
                overlapRestored.RegionalProductionBonus(overlapRestored.BuildingAt(new(4,3))!)==10,
                "remove one overlapping center preserves other bonus");
            Require(overlapRestored.TryRemoveRegionalCenter(new(6,1)) &&
                overlapRestored.RegionalProductionBonus(overlapRestored.BuildingAt(new(4,3))!)==0 &&
                overlapRestored.InspectIndustry().Resources.Single(x=>x.MaterialId=="wood").NominalProductionPerMinute==30m,
                "remove last extraction center restores baseline without disabling production");
            Require(overlapRestored.RegionalProductionBonus(overlapRestored.Buildings.Single(b=>b.Id==factory))==10,
                "independent manufacturing coverage retained");
            Console.WriteLine("TOWER_M05_REGIONAL_OWNERSHIP_QC_OK");
        }
        finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
        Console.WriteLine("TOWER_M05_EARNED_STAGED_INDUSTRY_OK");
        return checks;
    }
}
