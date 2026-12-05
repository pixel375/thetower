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

        Require(IndustrialUnlockSchedule.Audit(IndustrialUnlockSchedule.Buildings,
            IndustrialUnlockSchedule.Recipes).Count==0,"staged catalog has sustainable structural dependencies");
        Require(IndustrialUnlockSchedule.BuildingLevel("lumber")==1 &&
            IndustrialUnlockSchedule.BuildingLevel("quarry")==1 &&
            IndustrialUnlockSchedule.RecipeLevel("make-plank")==1 &&
            IndustrialUnlockSchedule.RecipeLevel("process-stone")==1 &&
            IndustrialUnlockSchedule.RecipeLevel("make-gears")==4,"starter and advanced availability distinct");
        var delayedStorage=IndustrialUnlockSchedule.Buildings.ToDictionary(x=>x.Key,x=>x.Value);
        delayedStorage["liquid-storage-tank"]=4;
        Require(IndustrialUnlockSchedule.Audit(delayedStorage,IndustrialUnlockSchedule.Recipes)
            .Any(x=>x.Contains("HQ3: unreachable recipe refine-fuel")),"audit rejects premature refinery without liquid capacity");
        var delayedCoal=IndustrialUnlockSchedule.Buildings.ToDictionary(x=>x.Key,x=>x.Value);
        delayedCoal["coal-mine"]=3;
        Require(IndustrialUnlockSchedule.Audit(delayedCoal,IndustrialUnlockSchedule.Recipes)
            .Any(x=>x.Contains("HQ2: unreachable recipe smelt-copper")),"audit rejects premature smelting without coal");
        var prematureGears=IndustrialUnlockSchedule.Recipes.ToDictionary(x=>x.Key,x=>x.Value);
        prematureGears["make-gears"]=2;
        Require(IndustrialUnlockSchedule.Audit(IndustrialUnlockSchedule.Buildings,prematureGears)
            .Any(x=>x.Contains("HQ2: unreachable recipe make-gears")),"audit rejects premature recipe");
        var incomplete=IndustrialUnlockSchedule.Buildings.ToDictionary(x=>x.Key,x=>x.Value);
        incomplete.Remove("lumber");
        Require(IndustrialUnlockSchedule.Audit(incomplete,IndustrialUnlockSchedule.Recipes).Count>0,"audit rejects incomplete schedule");
        Console.WriteLine("TOWER_M05_UNLOCK_SCHEDULE_OK");
        checks+=StagedIndustrialChecks.Run();

        var initialMonitor=settlement.InspectIndustry();
        Require(initialMonitor.ObservedSeconds==0 && initialMonitor.Facilities.Count==0 &&
            initialMonitor.Resources.All(x=>x.ActualProductionPerMinute==null && x.ActualConsumptionPerMinute==null &&
                x.SecondsToFull==null && x.SecondsToEmpty==null),"unobserved rates unknown");
        Require(initialMonitor.Resources.All(x=>x.MaterialId!="gold"),"expedition resources excluded from industrial rates");
        Require(IndustrialRecommendations.Inspect(initialMonitor).Count==0,"no advice for unused empty settlement");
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
        // Preview a legal optional transport network without spending or
        // changing the earned settlement. Roads are hypothetical only.
        string transportBefore=settlement.Fingerprint();
        SettlementTile[] route=[new(7,6),new(7,5),new(7,4),new(7,3),new(6,3),new(6,4),
            new(8,6),new(9,6),new(9,5),new(10,5),new(11,5),new(12,5),new(13,5),new(13,4),
            new(7,6),new(1,1)];
        var transport=OptionalTransport.Inspect(settlement,route);
        Require(transport.Valid && transport.Roads.Count==15 &&
            transport.HeadquartersConnectedRoads.Count==14,"legal branched network and duplicate tile deduplication");
        Require(transport.Facilities.Single(x=>x.FacilityId==workshop).Connected &&
            transport.Facilities.Single(x=>x.FacilityId==stone).Connected &&
            transport.Facilities.Single(x=>x.FacilityId==settlement.BuildingAt(new(13,3))!.Id).Connected,
            "orthogonal HQ road connection reaches eligible industrial facilities");
        Require(!transport.Facilities.Single(x=>x.FacilityId==settlement.BuildingAt(new(4,3))!.Id).Connected &&
            transport.Facilities.All(x=>x.FacilityId!=settlement.BuildingAt(new(5,4))!.Id),
            "unconnected extraction and ineligible warehouse distinguished");
        var severed=OptionalTransport.Inspect(settlement,route.Where(t=>t!=new SettlementTile(13,4) && t!=new SettlementTile(13,5)));
        Require(!severed.Facilities.Single(x=>x.FacilityId==settlement.BuildingAt(new(13,3))!.Id).Connected,
            "removing connecting road removes hypothetical connection");
        var diagonal=OptionalTransport.Inspect(settlement,new SettlementTile[]{new(7,6),new(6,5)});
        Require(!diagonal.Valid && diagonal.Issues.Single().Status==PlacementResult.Occupied &&
            diagonal.HeadquartersConnectedRoads.Count==0,"occupied road plan fails closed");
        var invalid=OptionalTransport.Inspect(settlement,new SettlementTile[]{
            new(7,7),new(3,3),new(1,5),new(0,15),new(-1,0),new(int.MaxValue,0)});
        Require(!invalid.Valid && invalid.Issues.Select(x=>x.Status).ToHashSet().SetEquals(new[]{
            PlacementResult.Occupied,PlacementResult.ProtectedDeposit,PlacementResult.NeedsClearing,
            PlacementResult.Unsuitable,PlacementResult.Unowned,PlacementResult.OutsidePreview}),
            "HQ deposit vegetation rock unowned and outside rejected");
        var diagonalOnly=OptionalTransport.Inspect(settlement,new SettlementTile[]{new(6,9)});
        Require(diagonalOnly.Valid && diagonalOnly.HeadquartersConnectedRoads.Count==0,
            "diagonal HQ touch not connected");
        var reversed=OptionalTransport.Inspect(settlement,route.Reverse());
        Require(transport.Roads.SequenceEqual(reversed.Roads) &&
            transport.HeadquartersConnectedRoads.SequenceEqual(reversed.HeadquartersConnectedRoads) &&
            transport.Facilities.SequenceEqual(reversed.Facilities),"order-independent topology");
        Require(settlement.Fingerprint()==transportBefore,"transport inspection never changes inventory or work");
        Console.WriteLine("TOWER_M05_TRANSPORT_TOPOLOGY_OK");
        // Read-only regional coverage proposals; no construction or live
        // regional modifier in this pass. Use the real paid HQ1 facilities.
        string regionalBefore=settlement.Fingerprint();
        var extractCenter=new RegionalCenterProposal(new(6,3),RegionalSpecialization.Extraction);
        var secondCenter=new RegionalCenterProposal(new(6,4),RegionalSpecialization.Extraction);
        var manufacturingCenter=new RegionalCenterProposal(new(7,5),RegionalSpecialization.Manufacturing);
        var regional=RegionalCommandPreview.Inspect(settlement,new[]{extractCenter,secondCenter,manufacturingCenter,extractCenter});
        long lumberId=settlement.BuildingAt(new(4,3))!.Id;
        long quarryId=settlement.BuildingAt(new(13,3))!.Id;
        Require(regional.Valid && regional.Centers.Count==3 &&
            regional.Facilities.Single(x=>x.FacilityId==lumberId).BonusPercent==10 &&
            regional.Facilities.Single(x=>x.FacilityId==quarryId).BonusPercent==0 &&
            regional.Facilities.Single(x=>x.FacilityId==workshop).BonusPercent==10 &&
            regional.Facilities.Single(x=>x.FacilityId==stone).BonusPercent==10 &&
            regional.Facilities.All(x=>x.FacilityId!=settlement.BuildingAt(new(5,4))!.Id),
            "regional specialization, radius, overlap, duplicate and ineligible storage");
        Require(RegionalCommandPreview.Covers(new(0,0),new(2,2)) &&
            !RegionalCommandPreview.Covers(new(0,0),new(3,2)) &&
            !RegionalCommandPreview.Covers(new(int.MinValue,0),new(int.MaxValue,0)),
            "regional Manhattan radius and overflow safety");
        var reversedRegional=RegionalCommandPreview.Inspect(settlement,regional.Centers.Reverse());
        Require(reversedRegional.Centers.SequenceEqual(regional.Centers) &&
            reversedRegional.Facilities.SequenceEqual(regional.Facilities),"regional input order independence");
        var emptyRegional=RegionalCommandPreview.Inspect(settlement,Array.Empty<RegionalCenterProposal>());
        Require(emptyRegional.Valid && emptyRegional.Facilities.All(x=>x.BonusPercent==0),"no coverage required");
        var badRegional=RegionalCommandPreview.Inspect(settlement,new[]{
            extractCenter,extractCenter with {Specialization=RegionalSpecialization.Manufacturing},
            new RegionalCenterProposal(new(4,3),RegionalSpecialization.Extraction),
            new RegionalCenterProposal(new(7,7),RegionalSpecialization.Extraction),
            new RegionalCenterProposal(new(-1,0),RegionalSpecialization.Extraction),
            new RegionalCenterProposal(new(1,5),RegionalSpecialization.Extraction)});
        Require(!badRegional.Valid && badRegional.Issues.Count==5 &&
            badRegional.Issues.Any(x=>x.Status==PlacementResult.Unowned) &&
            badRegional.Issues.Any(x=>x.Status==PlacementResult.NeedsClearing) &&
            badRegional.Facilities.All(x=>x.BonusPercent==0),"illegal regional plan fails closed");
        Require(RegionalCommandPreview.MinimumHeadquartersLevel==4 &&
            RegionalCommandPreview.ProposedCost.All(c=>IndustrialDependencies.Inspect(c.ResourceId,c.Quantity)!=null),
            "proposed regional cost has authored sources");
        Require(settlement.Fingerprint()==regionalBefore,"regional preview never spends or grants");
        Console.WriteLine("TOWER_M05_REGIONAL_COVERAGE_PREVIEW_OK");
        // Use a disposable restored copy to keep the existing reachability
        // witness unchanged, including its original construction costs.
        string roadDir=Path.Combine(Path.GetTempPath(),"tower-road-"+Guid.NewGuid().ToString("N"));
        try
        {
            string path=Path.Combine(roadDir,"settlement.json");
            var store=new SettlementSaveStore(path);
            var anchor=new DateTimeOffset(2026,1,1,0,0,0,TimeSpan.Zero);
            Require(store.Save(settlement,anchor,0)==1,"save road fixture");
            var builder=store.Load()!.Session;
            var first=new SettlementTile(7,6);
            var second=new SettlementTile(7,5);
            builder.AdvanceOffline(60);
            var stock=builder.Inventory;
            Require(builder.TryBuildRoad(first)==BuildResult.Allowed &&
                builder.TryBuildRoad(second)==BuildResult.Allowed,"pay for two road cells");
            foreach(var cost in SettlementSession.RoadCost)
                Require(builder.Inventory.Get(cost.ResourceId).Quantity==stock.Get(cost.ResourceId).Quantity-2*cost.Quantity,
                    "road exact debit "+cost.ResourceId);
            string paid=builder.Fingerprint();
            Require(builder.TryBuildRoad(first)==BuildResult.Occupied &&
                builder.TryBuildRoad(new(7,7))==BuildResult.InvalidTerrain &&
                builder.TryBuildRoad(new(-1,0))==BuildResult.InvalidTerrain &&
                builder.Fingerprint()==paid,"invalid road build does not spend");
            Require(builder.CheckPlacement(first,1,1,false)==PlacementResult.Occupied &&
                builder.CheckBuild("workshop",first)==BuildResult.Occupied &&
                !builder.TryRelocate(new Dictionary<long,SettlementTile>{{workshop,first}}),
                "road blocks building and relocation");
            Require(builder.InspectTransport().HeadquartersConnectedRoads.Count==2 &&
                builder.InspectTransport().Facilities.Single(x=>x.FacilityId==workshop).Connected,"installed roads connect");
            var rootImpact=builder.PreviewRoadRemoval(first);
            var tipImpact=builder.PreviewRoadRemoval(second);
            Require(rootImpact==new RoadRemovalImpact(1,0,2),"root removal disconnects remaining road and two manufacturers");
            Require(tipImpact==new RoadRemovalImpact(0,0,1),"tip removal leaves alternate facility connection intact");
            Require(builder.PreviewRoadRemoval(new(0,0))==null && builder.Fingerprint()==paid,
                "missing road preview unavailable and all previews nonmutating");
            Require(store.Save(builder,anchor,1)==2,"persist roads");
            var loaded=store.Load()!.Session;
            Require(loaded.Fingerprint()==paid && loaded.Roads.SequenceEqual(builder.Roads),"road roundtrip");
            var beforeRemoval=loaded.Inventory;
            Require(loaded.TryRemoveRoad(first) && !loaded.TryRemoveRoad(first) &&
                loaded.InspectTransport().HeadquartersConnectedRoads.Count==0 &&
                loaded.Inventory.Materials.Values.SequenceEqual(beforeRemoval.Materials.Values),
                "removal disconnects without refund");
            Require(loaded.CheckPlacement(first,1,1,false)==PlacementResult.Allowed,"removal frees tile");
            var locked=loaded.BeginStarterExpedition();
            Require(locked!=null && loaded.PreviewRoadRemoval(second)==null &&
                loaded.TryBuildRoad(first)==BuildResult.ExpeditionInProgress &&
                !loaded.TryRemoveRoad(second),"expedition locks road management");
            // Corrupt checksummed snapshots, without touching the actual save.
            var envelope=System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!.AsObject();
            byte[] payload=Convert.FromBase64String(envelope["Payload"]!.GetValue<string>());
            void AlterRoadSave(string name,int schema,SettlementTile[]? cells,bool accepted)
            {
                var copy=System.Text.Json.Nodes.JsonNode.Parse(payload)!.AsObject();
                copy["Schema"]=schema;
                var data=copy["State"]!.AsObject();
                if(schema==20)data["Rules"]="settlement-industry-v24";
                if(schema==21)data["Rules"]="settlement-industry-v25";
                if(schema==22)data["Rules"]="settlement-industry-v26";
                if(schema==23)data["Rules"]="settlement-industry-v27";
                if(cells==null)data.Remove("Roads");
                else data["Roads"]=System.Text.Json.JsonSerializer.SerializeToNode(cells);
                byte[] bytes=System.Text.Encoding.UTF8.GetBytes(copy.ToJsonString());
                var modified=envelope.DeepClone().AsObject();
                modified["Payload"]=Convert.ToBase64String(bytes);
                modified["Sha256"]=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
                string altered=Path.Combine(roadDir,name+".json");
                File.WriteAllText(altered,modified.ToJsonString());
                SettlementSession? result=null;
                try{result=new SettlementSaveStore(altered).Load()?.Session;}
                catch(InvalidDataException) when(!accepted){}
                Require((result!=null)==accepted,"road save validation "+name);
                if(accepted)Require(!result!.StagedIndustrialUnlocks && result.Roads.ToHashSet().SetEquals(cells??Array.Empty<SettlementTile>()),"legacy save preserves policy and eligible roads");
            }
            AlterRoadSave("legacy20",20,null,true);
            AlterRoadSave("legacy20-future",20,[first],false);
            AlterRoadSave("legacy21",21,[first,second],true);
            AlterRoadSave("legacy22",22,[first,second],true);
            AlterRoadSave("legacy23",23,[first,second],true);
            AlterRoadSave("duplicate21",21,[first,first],false);
            AlterRoadSave("building21",21,[new(6,5)],false);
            AlterRoadSave("deposit21",21,[new(3,3)],false);
            AlterRoadSave("unowned21",21,[new(-1,0)],false);
            Require(builder.ManufacturingTransportBonus(builder.BuildingAt(new(6,5))!)==10,
                "connected ordinary workshop bonus");
            Require(builder.TrySetProductionMode(workshop,ProductionMode.Quantity,2),"two paid road workshop batches");
            long outputBefore=builder.BuildingAt(new(6,5))!.LifetimeOutput;
            Require(builder.InspectIndustry().Resources.Single(x=>x.MaterialId=="plank").NominalProductionPerMinute==11m,
                "nominal manufacturing road work");
            builder.AdvanceOffline(5);
            var partial=builder.BuildingAt(new(6,5))!;
            Require(partial.ElapsedSeconds==5 && partial.ManufacturingTransportCarry==50 &&
                partial.LifetimeOutput==outputBefore,"five seconds exact ordinary road work");
            Require(store.Save(builder,anchor,2)==3,"save ordinary road work");
            var resumed=store.Load()!.Session;
            Require(resumed.Fingerprint()==builder.Fingerprint(),"ordinary road work roundtrip");
            for(int t=0;t<5;t++)builder.AdvanceOneSecond();
            resumed.AdvanceOffline(5);
            Require(resumed.Fingerprint()==builder.Fingerprint(),"ordinary road online offline parity");
            partial=resumed.BuildingAt(new(6,5))!;
            Require(partial.LifetimeOutput==outputBefore+1 && partial.ElapsedSeconds==5 &&
                partial.ManufacturingTransportCarry==0 && partial.OrderUnits==1,"ten seconds eleven work and one exact batch");
            Require(resumed.TryRemoveRoad(first) && resumed.ManufacturingTransportBonus(partial)==0,
                "manufacturing disconnect immediately");
            resumed.AdvanceOneSecond();
            partial=resumed.BuildingAt(new(6,5))!;
            Require(partial.LifetimeOutput==outputBefore+2 && partial.OrderUnits==0 && partial.ElapsedSeconds==0 &&
                partial.ManufacturingTransportCarry==0,"ordinary finite order clears carry");
            Console.WriteLine("TOWER_M05_ROAD_MANUFACTURING_OK");
        }
        finally{if(Directory.Exists(roadDir))Directory.Delete(roadDir,true);}
        Console.WriteLine("TOWER_M05_ROAD_PERSISTENCE_OK");
        // Separate legal HQ1 road yield witness. Fill initial stocks,
        // then pay for eleven road cells to create eleven units of output room.
        var roadEconomy=new SettlementSession();
        Require(roadEconomy.TryBuild("lumber",new(4,3))==BuildResult.Allowed,"transport yield lumber");
        roadEconomy.AdvanceOffline(10);
        Require(roadEconomy.TryBuild("quarry",new(13,3))==BuildResult.Allowed,"transport yield quarry");
        roadEconomy.AdvanceOffline(60);
        SettlementTile[] paidRoute=[new(9,7),new(9,6),new(9,5),new(10,5),new(11,5),new(12,5),
            new(13,5),new(13,4),new(14,4),new(14,3),new(14,2)];
        foreach(var tile in paidRoute)
            Require(roadEconomy.TryBuildRoad(tile)==BuildResult.Allowed,"paid extraction route");
        var q=roadEconomy.BuildingAt(new(13,3))!;
        var l=roadEconomy.BuildingAt(new(4,3))!;
        Require(roadEconomy.ExtractionTransportBonus(q)==10 && roadEconomy.ExtractionTransportBonus(l)==0,
            "connected nonstacking bonus and independent unconnected production");
        // Two adjacent connected cells do not double the bonus.
        long beforeYield=q.LifetimeOutput;
        long beforeStock=roadEconomy.Inventory.Get("stone").Quantity;
        roadEconomy.AdvanceOffline(10);
        q=roadEconomy.BuildingAt(q.Tile)!;
        Require(q.TransportCarry==50 && q.LifetimeOutput==beforeYield+5 &&
            roadEconomy.Inventory.Get("stone").Quantity==beforeStock+5,"five paid productive cycles carry exact fraction");
        Require(roadEconomy.InspectIndustry().Resources.Single(x=>x.MaterialId=="stone").NominalProductionPerMinute==33m,
            "nominal rate includes road bonus");
        string bonusDir=Path.Combine(Path.GetTempPath(),"tower-road-yield-"+Guid.NewGuid().ToString("N"));
        try
        {
            var store=new SettlementSaveStore(Path.Combine(bonusDir,"settlement.json"));
            var anchor=new DateTimeOffset(2026,1,1,0,0,0,TimeSpan.Zero);
            Require(store.Save(roadEconomy,anchor,0)==1,"fractional road yield saved");
            var restored=store.Load()!.Session;
            Require(restored.Fingerprint()==roadEconomy.Fingerprint(),"road carry roundtrip");
            for(int second=0;second<60;second++)roadEconomy.AdvanceOneSecond();
            restored.AdvanceOffline(60);
            Require(restored.Fingerprint()==roadEconomy.Fingerprint(),"road yield online/offline parity");
            q=restored.BuildingAt(q.Tile)!;
            Require(q.TransportCarry==0 && q.LifetimeOutput==beforeYield+11 && restored.Inventory.Get("stone").Quantity==12,"one actual bonus unit and exact full-store cap");
            int carry=q.TransportCarry;
            restored.AdvanceOffline(3600);
            Require(restored.BuildingAt(q.Tile)!.TransportCarry==carry,"idle full storage cannot accumulate transport work");
            string beforeImpact=restored.Fingerprint();
            Require(restored.PreviewRoadRemoval(new(9,7))==new RoadRemovalImpact(10,1,0) &&
                restored.Fingerprint()==beforeImpact,"branched extraction removal impact and no mutation");
            Require(restored.TryRemoveRoad(new(9,7)) && restored.ExtractionTransportBonus(q)==0,
                "disconnection invalidates cached road benefit");
            Require(restored.ExtractionTransportBonus(l)==0,"unconnected baseline unchanged");
        }
        finally{if(Directory.Exists(bonusDir))Directory.Delete(bonusDir,true);}
        Console.WriteLine("TOWER_M05_ROAD_YIELD_OK");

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
        string beforeInspect=settlement.Fingerprint();
        var blackoutMonitor=settlement.InspectIndustry();
        Require(blackoutMonitor.CurrentPower.Demand==40 && blackoutMonitor.CurrentPower.Served==0 &&
            blackoutMonitor.Facilities.Single(x=>x.FacilityId==factory).Condition==IndustrialFacilityCondition.PowerShortage,
            "blackout classified independently from inputs");
        Require(IndustrialRecommendations.Inspect(blackoutMonitor).Any(x=>x.Kind==IndustrialRecommendationKind.ReviewPower),
            "blackout advice");
        Require(settlement.Fingerprint()==beforeInspect,"monitor never advances economy");
        Build("basic-generator",new(8,4));
        Require(settlement.PowerPreview().Efficiency==500000,"coal generator supplies half demand");
        var halfMonitor=settlement.InspectIndustry();
        Require(halfMonitor.CurrentPower.Efficiency==500000 &&
            halfMonitor.Facilities.Single(x=>x.TypeId=="basic-generator").ProjectedGeneration==20 &&
            halfMonitor.Facilities.Single(x=>x.FacilityId==factory).RequestedPower==40,
            "projected generation and requested demand distinguished");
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
        // First dedicated research branch: distinct from purchased speed nodes.
        Require(settlement.CheckPowerResearch(workshop)==UpgradeResult.RecipeUnavailable,
            "unpowered-only facility has no electricity branch");
        Order(smelter,"smelt-iron");
        Order(factory,"make-iron-plate");
        Until(()=>settlement.CheckPowerResearch(factory)==UpgradeResult.Allowed,"afford power research");
        Require(settlement.TrySetManufacturingOrder(factory,"make-gears",ProductionMode.Quantity,1),"research power witness order");
        Require(settlement.PowerPreview().Demand==40,"speed nodes do not lower demand");
        var beforeResearch=settlement.Inventory;
        Require(settlement.TryResearchPower(factory)==UpgradeResult.Allowed,"purchase individual power research");
        foreach(var cost in IndustrialResearch.PowerNodeCost(1))
            Require(settlement.Inventory.Get(cost.ResourceId).Quantity==beforeResearch.Get(cost.ResourceId).Quantity-cost.Quantity,
                "research cost "+cost.ResourceId);
        var researched=settlement.Buildings.Single(b=>b.Id==factory);
        Require(researched.PurchasedNodes==1 && researched.PowerEfficiencyNodes==1 &&
            IndustrialResearch.DisplayLevel(researched)==3,"independent branches and combined level");
        Require(settlement.PowerPreview().Demand==36,"paid ten percent power saving");
        string lockedResearch=settlement.Fingerprint();
        Require(settlement.TryResearchPower(factory)==UpgradeResult.HeadquartersTier &&
            settlement.Fingerprint()==lockedResearch,"second research HQ gate");
        Require(settlement.TryRelocate(new Dictionary<long,SettlementTile>{{factory,new(11,4)}}),
            "relocate researched facility");
        Require(settlement.BuildingAt(new(11,4))!.PowerEfficiencyNodes==1,"research follows instance");
        string dir=Path.Combine(Path.GetTempPath(),"tower-research-"+Guid.NewGuid().ToString("N"));
        try
        {
            var store=new SettlementSaveStore(Path.Combine(dir,"settlement.json"));
            var anchor=new DateTimeOffset(2026,1,1,0,0,0,TimeSpan.Zero);
            Require(store.Save(settlement,anchor,0)==1,"save research");
            var restored=store.Load()!.Session;
            // A checksummed payload is not an entitlement: validate the
            // schema and authored research ownership even with a valid digest.
            var envelope=System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(dir,"settlement.json")))!.AsObject();
            var originalPayload=Convert.FromBase64String(envelope["Payload"]!.GetValue<string>());
            void CheckAlteredSave(string name,int schema,int nodes,bool accepted)
            {
                var copy=System.Text.Json.Nodes.JsonNode.Parse(originalPayload)!.AsObject();
                copy["Schema"]=schema;
                var state=copy["State"]!.AsObject();
                if(schema==17)state["Rules"]="settlement-industry-v21";
                if(schema==18)state["Rules"]="settlement-industry-v22";
                var row=state["Buildings"]!.AsArray().Single(b=>b!["Id"]!.GetValue<long>()==factory)!;
                if(nodes==0)row.AsObject().Remove("PowerEfficiencyNodes");
                else row["PowerEfficiencyNodes"]=nodes;
                byte[] bytes=System.Text.Encoding.UTF8.GetBytes(copy.ToJsonString());
                var modified=envelope.DeepClone().AsObject();
                modified["Payload"]=Convert.ToBase64String(bytes);
                modified["Sha256"]=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
                string path=Path.Combine(dir,name+".json");
                File.WriteAllText(path,modified.ToJsonString());
                SettlementSession? loaded=null;
                try{loaded=new SettlementSaveStore(path).Load()?.Session;}
                catch(InvalidDataException) when(!accepted){}
                Require((loaded!=null)==accepted,"save validation "+name);
                if(accepted)Require(loaded!.Buildings.Single(b=>b.Id==factory).PowerEfficiencyNodes==0 &&
                    loaded.PowerPreview().Demand==40,"legacy save has no research");
            }
            CheckAlteredSave("legacy17-zero",17,0,true);
            CheckAlteredSave("legacy17-future-research",17,1,false);
            CheckAlteredSave("legacy18-zero-material",18,0,true);
            CheckAlteredSave("invalid18-negative",18,-1,false);
            CheckAlteredSave("invalid18-hq-tier",18,2,false);
            CheckAlteredSave("invalid18-overflow-tier",18,3,false);
            Require(restored.Fingerprint()==settlement.Fingerprint() &&
                restored.PowerPreview().Demand==36,"restored research and power");
            for(int i=0;i<30;i++)settlement.AdvanceOneSecond();
            restored.AdvanceOffline(30);
            Require(restored.Fingerprint()==settlement.Fingerprint(),"research online/offline parity");
            Require(restored.Inventory.Get("gears").Quantity==3,"researched production completed");
            Require(restored.DemolitionRefund(factory).Single(x=>x.ResourceId=="wood").Quantity==5,
                "refund includes paid research once");
            Require(restored.TryDemolish(factory),"demolish researched facility");
            restored.AdvanceOffline(120);
            Require(restored.TryBuild("manufacturing-plant",new(11,4))==BuildResult.Allowed,
                "replace demolished facility");
            Require(restored.BuildingAt(new(11,4))!.PowerEfficiencyNodes==0,"new facility inherits no research");
        }
        finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
        Require(IndustrialResearch.PowerSavings(2)==2000,"second coefficient authored");
        Require(!IndustrialResearch.ValidPowerOwnership(researched with {PowerEfficiencyNodes=2},1),
            "invalid saved tier rejected");
        Require(!IndustrialResearch.ValidPowerOwnership(researched with {TypeId="workshop"},1),
            "invalid saved facility rejected");
        Console.WriteLine("TOWER_M05_POWER_RESEARCH_OK");
        // Actual paid material research, unpowered and powered reducers.
        Until(()=>settlement.CheckMaterialResearch(workshop)==UpgradeResult.Allowed,"afford workshop material research");
        var beforeMaterial=settlement.Inventory;
        Require(settlement.TryResearchMaterial(workshop)==UpgradeResult.Allowed,"buy workshop material research");
        foreach(var cost in IndustrialResearch.MaterialNodeCost(1))
            Require(settlement.Inventory.Get(cost.ResourceId).Quantity==beforeMaterial.Get(cost.ResourceId).Quantity-cost.Quantity,
                "material research debit "+cost.ResourceId);
        Require(settlement.CheckMaterialResearch(workshop)==UpgradeResult.HeadquartersTier,"material second tier gated");
        Require(settlement.TrySetProductionMode(workshop,ProductionMode.Quantity,5),"five plank order");
        Until(()=>settlement.Buildings.Single(b=>b.Id==workshop).MaterialEpochBatches==4,"four paid planks");
        Require(IndustrialResearch.NextMaterialCosts(settlement.Buildings.Single(b=>b.Id==workshop)).Single().Quantity==1,
            "fifth plank has reduced material debit");
        Until(()=>settlement.CheckManufacturing(workshop)==ManufacturingStatus.OrderComplete,"five planks complete");
        Require(settlement.Buildings.Single(b=>b.Id==workshop).MaterialEpochBatches==5,"unpowered epoch advances");
        Require(settlement.TrySetProductionMode(workshop,ProductionMode.Paused,0) &&
            settlement.Buildings.Single(b=>b.Id==workshop).MaterialEpochBatches==5,"pause retains paid credit");
        for(int i=0;i<9;i++)
        {
            Order(smelter,"smelt-iron");
            Order(factory,"make-iron-plate");
        }
        Until(()=>settlement.CheckMaterialResearch(factory)==UpgradeResult.Allowed,"afford factory material research");
        Require(settlement.TryResearchMaterial(factory)==UpgradeResult.Allowed,"buy factory material research");
        Require(settlement.Inventory.Get("iron-plate").Quantity==9,"nine available plates");
        Require(settlement.TrySetManufacturingOrder(factory,"make-gears",ProductionMode.Quantity,10),"ten gear order");
        Until(()=>settlement.Buildings.Single(b=>b.Id==factory).MaterialEpochBatches==9,"nine powered material completions");
        var prepaidFactory=settlement.Buildings.Single(b=>b.Id==factory);
        Require(prepaidFactory.MaterialEfficiencyNodes==1 && IndustrialResearch.DisplayLevel(prepaidFactory)==4 &&
            settlement.Inventory.Get("iron-plate").Quantity==0 &&
            IndustrialResearch.NextMaterialCosts(prepaidFactory).Count==0,"tenth gear prepaid with no stock");
        Require(!IndustrialResearch.ValidMaterialOwnership(prepaidFactory with {MaterialEpochBatches=prepaidFactory.LifetimeOutput+1},1),
            "impossible epoch exceeds lifetime");
        string materialDir=Path.Combine(Path.GetTempPath(),"tower-material-"+Guid.NewGuid().ToString("N"));
        try
        {
            var store=new SettlementSaveStore(Path.Combine(materialDir,"settlement.json"));
            var anchor=new DateTimeOffset(2026,1,1,0,0,0,TimeSpan.Zero);
            Require(store.Save(settlement,anchor,0)==1,"save prepaid gear");
            var restored=store.Load()!.Session;
            Require(restored.Fingerprint()==settlement.Fingerprint(),"restore prepaid epoch");
            // Verify actual save-loader rejection even when the checksum
            // has been recomputed. This is validation, not authentication.
            var envelope=System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(materialDir,"settlement.json")))!.AsObject();
            byte[] originalPayload=Convert.FromBase64String(envelope["Payload"]!.GetValue<string>());
            void AlterMaterialSave(string name,int schema,int nodes,long batches,bool accepted,bool clearAll=false)
            {
                var copy=System.Text.Json.Nodes.JsonNode.Parse(originalPayload)!.AsObject();
                copy["Schema"]=schema;
                var state=copy["State"]!.AsObject();
                if(schema==18)state["Rules"]="settlement-industry-v22";
                var rows=state["Buildings"]!.AsArray();
                if(clearAll)
                    foreach(var row in rows)
                    {
                        row!.AsObject().Remove("MaterialEfficiencyNodes");
                        row.AsObject().Remove("MaterialEpochBatches");
                    }
                var target=rows.Single(b=>b!["Id"]!.GetValue<long>()==factory)!;
                target["MaterialEfficiencyNodes"]=nodes;
                target["MaterialEpochBatches"]=batches;
                byte[] bytes=System.Text.Encoding.UTF8.GetBytes(copy.ToJsonString());
                var modified=envelope.DeepClone().AsObject();
                modified["Payload"]=Convert.ToBase64String(bytes);
                modified["Sha256"]=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
                string path=Path.Combine(materialDir,name+".json");
                File.WriteAllText(path,modified.ToJsonString());
                SettlementSession? loaded=null;
                try{loaded=new SettlementSaveStore(path).Load()?.Session;}
                catch(InvalidDataException) when(!accepted){}
                Require((loaded!=null)==accepted,"material save validation "+name);
                if(accepted)Require(loaded!.Buildings.All(b=>b.MaterialEfficiencyNodes==0 && b.MaterialEpochBatches==0),
                    "legacy material ownership remains zero");
            }
            AlterMaterialSave("legacy18-no-material",18,0,0,true,true);
            AlterMaterialSave("legacy18-future-material",18,1,9,false,true);
            AlterMaterialSave("invalid22-negative-epoch",22,1,-1,false);
            AlterMaterialSave("invalid22-epoch-without-research",22,0,9,false);
            AlterMaterialSave("invalid22-exceeds-lifetime",22,1,prepaidFactory.LifetimeOutput+1,false);
            AlterMaterialSave("invalid22-hq-tier",22,2,9,false);
            AlterMaterialSave("invalid22-negative-tier",22,-1,0,false);

            for(int i=0;i<30;i++)settlement.AdvanceOneSecond();
            restored.AdvanceOffline(30);
            Require(restored.Fingerprint()==settlement.Fingerprint(),"material online/offline parity");
            Require(restored.Inventory.Get("gears").Quantity==13 &&
                restored.Buildings.Single(b=>b.Id==factory).MaterialEpochBatches==10 &&
                restored.CheckManufacturing(factory)==ManufacturingStatus.OrderComplete,"ten gears consume nine plates");
            Require(restored.TrySetManufacturingOrder(factory,"make-iron-plate",ProductionMode.Paused,0) &&
                restored.Buildings.Single(b=>b.Id==factory).MaterialEpochBatches==0,"switch recipe discards old epoch");
        }
        finally{if(Directory.Exists(materialDir))Directory.Delete(materialDir,true);}
        Console.WriteLine("TOWER_M05_LIVE_MATERIAL_RESEARCH_OK");

        // Independent generator efficiency changes usable output per future
        // paid fuel unit, not installed capacity or old prepaid fuel credit.
        long coalPlant=settlement.Buildings.Single(b=>b.TypeId=="basic-generator").Id;
        long solarPlant=settlement.Buildings.Single(b=>b.TypeId=="solar-panel-station").Id;
        long oilPlant=settlement.Buildings.Single(b=>b.TypeId=="oil-power-plant").Id;
        Require(settlement.CheckFuelResearch(solarPlant)==UpgradeResult.RecipeUnavailable,"solar has no fuel branch");
        Require(settlement.TryDemolish(solarPlant),"remove renewable supply in test witness");
        Order(smelter,"smelt-iron");
        Order(factory,"make-iron-plate");
        Require(settlement.TrySetManufacturingOrder(factory,"make-gears",ProductionMode.Quantity,1),"fuel research powered order");
        Until(()=>settlement.PowerCarry.Fuel.Any(c=>c.FacilityId==coalPlant) &&
            settlement.CheckFuelResearch(coalPlant)==UpgradeResult.Allowed,"earned partial fuel credit and research cost");
        var previousCredit=settlement.PowerCarry.Fuel.Single(c=>c.FacilityId==coalPlant);
        var previousFuelStock=settlement.Inventory;
        long installed=settlement.InstalledPowerCapacity;
        Require(settlement.TryResearchFuel(coalPlant)==UpgradeResult.Allowed,"buy individual generator efficiency");
        var upgradedCoal=settlement.Buildings.Single(b=>b.Id==coalPlant);
        var upgradedCredit=settlement.PowerCarry.Fuel.Single(c=>c.FacilityId==coalPlant);
        Require(upgradedCoal.FuelEfficiencyNodes==1 && IndustrialResearch.DisplayLevel(upgradedCoal)==3 &&
            SettlementSession.GeneratorFuelYield(upgradedCoal)==132 && settlement.InstalledPowerCapacity==installed,
            "fuel yield independent of capacity");
        Require(upgradedCredit.Credit==previousCredit.Credit && upgradedCredit.OutputPerFuelUnit==132,
            "previously paid fuel credit unchanged");
        Require(SettlementSession.GeneratorFuelYield(settlement.Buildings.Single(b=>b.Id==oilPlant))==240,
            "other plant does not inherit research");
        foreach(var cost in IndustrialResearch.FuelNodeCost(1))
            Require(settlement.Inventory.Get(cost.ResourceId).Quantity==previousFuelStock.Get(cost.ResourceId).Quantity-cost.Quantity,
                "fuel research payment "+cost.ResourceId);
        string lockedFuel=settlement.Fingerprint();
        Require(settlement.TryResearchFuel(coalPlant)==UpgradeResult.HeadquartersTier &&
            settlement.Fingerprint()==lockedFuel,"second fuel tier locked without debit");
        Require(!IndustrialResearch.ValidFuelOwnership(upgradedCoal with {FuelEfficiencyNodes=2},1) &&
            !IndustrialResearch.ValidFuelOwnership(upgradedCoal with {TypeId="solar-panel-station"},1),"invalid fuel research state");
        string fuelDir=Path.Combine(Path.GetTempPath(),"tower-fuel-research-"+Guid.NewGuid().ToString("N"));
        try
        {
            var store=new SettlementSaveStore(Path.Combine(fuelDir,"settlement.json"));
            var anchor=new DateTimeOffset(2026,1,1,0,0,0,TimeSpan.Zero);
            Require(store.Save(settlement,anchor,0)==1,"save upgraded fuel credit");
            var restored=store.Load()!.Session;
            Require(restored.Fingerprint()==settlement.Fingerprint(),"restore fuel ownership and credit");
            // Explicitly exercise migration and corrupt ownership/rate
            // rejection using isolated checksummed copies, never live saves.
            var envelope=System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(fuelDir,"settlement.json")))!.AsObject();
            byte[] originalPayload=Convert.FromBase64String(envelope["Payload"]!.GetValue<string>());
            void AlterFuelSave(string name,int schema,int nodes,long yield,long credit,bool accepted,bool solar=false)
            {
                var copy=System.Text.Json.Nodes.JsonNode.Parse(originalPayload)!.AsObject();
                copy["Schema"]=schema;
                var state=copy["State"]!.AsObject();
                if(schema==19)state["Rules"]="settlement-industry-v23";
                var rows=state["Buildings"]!.AsArray();
                var row=rows.Single(b=>b!["Id"]!.GetValue<long>()==coalPlant)!;
                if(schema==19 && nodes==0)row.AsObject().Remove("FuelEfficiencyNodes");
                else row["FuelEfficiencyNodes"]=nodes;
                if(solar)row["TypeId"]="solar-panel-station";
                var fuel=state["PowerCarry"]!["Fuel"]!.AsArray().Single(c=>c!["FacilityId"]!.GetValue<long>()==coalPlant)!;
                fuel["OutputPerFuelUnit"]=yield;fuel["Credit"]=credit;
                byte[] bytes=System.Text.Encoding.UTF8.GetBytes(copy.ToJsonString());
                var modified=envelope.DeepClone().AsObject();
                modified["Payload"]=Convert.ToBase64String(bytes);
                modified["Sha256"]=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
                string path=Path.Combine(fuelDir,name+".json");
                File.WriteAllText(path,modified.ToJsonString());
                SettlementSession? loaded=null;
                try{loaded=new SettlementSaveStore(path).Load()?.Session;}
                catch(InvalidDataException) when(!accepted){}
                Require((loaded!=null)==accepted,"fuel save validation "+name);
                if(accepted)Require(loaded!.Buildings.Single(b=>b.Id==coalPlant).FuelEfficiencyNodes==0 &&
                    loaded.PowerCarry.Fuel.Single(c=>c.FacilityId==coalPlant).Credit==credit,
                    "legacy fuel credit retained without research");
            }
            AlterFuelSave("legacy19-no-fuel-research",19,0,120,previousCredit.Credit,true);
            AlterFuelSave("legacy19-future-fuel-research",19,1,132,previousCredit.Credit,false);
            AlterFuelSave("invalid22-fuel-negative",22,-1,132,previousCredit.Credit,false);
            AlterFuelSave("invalid22-fuel-hq-tier",22,2,144,previousCredit.Credit,false);
            AlterFuelSave("invalid22-fuel-old-rate",22,1,120,previousCredit.Credit,false);
            AlterFuelSave("invalid22-fuel-excess-credit",22,1,132,132,false);
            AlterFuelSave("invalid22-solar-fuel-research",22,1,132,previousCredit.Credit,false,true);

            for(int i=0;i<30;i++)settlement.AdvanceOneSecond();
            restored.AdvanceOffline(30);
            Require(restored.Fingerprint()==settlement.Fingerprint(),"fuel efficiency online/offline parity");
            Require(restored.CheckManufacturing(factory)==ManufacturingStatus.OrderComplete,"fuel researched gear completes");
        }
        finally{if(Directory.Exists(fuelDir))Directory.Delete(fuelDir,true);}
        Require(IndustrialResearch.FuelYield(120,2)==144 && IndustrialResearch.FuelYield(240,2)==288,
            "provisional second tier yields");
        var generatorStock=SettlementInventory.CreateNew().TryBatch([], [new("coal",1)])!;
        var demand=new[]{new PowerDemand(2,132)};
        var plan=PowerFuelDispatch.Plan(generatorStock,demand,0,new[]{new FuelGenerator(1,"coal",132,132)});
        Require(plan.Delivery.Served==132 && plan.Debits.Single().Quantity==1 &&
            plan.Generators.Single().NextCredit==0,"new fuel unit provides improved yield");
        var renewable=PowerFuelDispatch.Plan(generatorStock,demand,132,new[]{new FuelGenerator(1,"coal",132,132)});
        Require(renewable.Debits.Count==0 && renewable.Generators.Single().Generated==0,
            "researched generation still renewable-first");
        Console.WriteLine("TOWER_M05_FUEL_RESEARCH_OK");
        // Measure exact physical movement, not differences in stock alone.
        // No management calls occur within a sampled industrial second.
        var flowDir=Path.Combine(Path.GetTempPath(),"tower-flow-"+Guid.NewGuid().ToString("N"));
        try
        {
            var store=new SettlementSaveStore(Path.Combine(flowDir,"settlement.json"));
            var anchor=new DateTimeOffset(2026,1,1,0,0,0,TimeSpan.Zero);
            Order(smelter,"smelt-iron");
            Order(factory,"make-iron-plate");
            Require(settlement.TrySetManufacturingOrder(factory,"make-gears",ProductionMode.Quantity,1),
                "flow measurement powered gear");
            Require(store.Save(settlement,anchor,0)==1,"flow fixture save");
            var restored=store.Load()!.Session;
            Require(restored.LastIndustrialFlow==null,"loaded flow sample unknown");
            long gearsProduced=0,platesConsumed=0,fuelConsumed=0;
            var samples=new List<IndustrialFlowSample>();
            for(int i=0;i<30;i++)
            {
                var opening=settlement.Inventory;
                var buildingOpening=settlement.Buildings.Single(b=>b.Id==factory);
                settlement.AdvanceOneSecond();
                var sample=settlement.LastIndustrialFlow!;
                samples.Add(sample);
                Require(sample.ElapsedSecond==settlement.EventElapsedSeconds,"flow timestamp");
                Require(sample.Materials.Select(x=>x.MaterialId).Distinct().Count()==sample.Materials.Count,
                    "unique flow material");
                foreach(var stock in settlement.Inventory.Materials.Values)
                {
                    var row=sample.Materials.SingleOrDefault(x=>x.MaterialId==stock.Id);
                    Require((row?.Net??0)==stock.Quantity-opening.Get(stock.Id).Quantity,
                        "physical net reconciles "+stock.Id);
                    if(row!=null)Require(row.Produced>=0 && row.Consumed>=0 &&
                        (row.Produced>0 || row.Consumed>0),"nonnegative gross movement");
                }
                var gear=sample.Materials.SingleOrDefault(x=>x.MaterialId=="gears");
                var plate=sample.Materials.SingleOrDefault(x=>x.MaterialId=="iron-plate");
                long output=settlement.Buildings.Single(b=>b.Id==factory).LifetimeOutput-buildingOpening.LifetimeOutput;
                Require((gear?.Produced??0)==output,"actual powered completion measured");
                if(output>0)
                    Require((plate?.Consumed??0)==IndustrialResearch.NextMaterialCosts(buildingOpening).Sum(x=>x.Quantity),
                        "actual researched debit measured");
                var fuel=settlement.LastPowerTick!.FuelDebits.Sum(x=>x.Quantity);
                fuelConsumed+=fuel;
                gearsProduced+=gear?.Produced??0;
                platesConsumed+=plate?.Consumed??0;
                foreach(var debit in settlement.LastPowerTick.FuelDebits)
                    Require(sample.Materials.Single(x=>x.MaterialId==debit.ResourceId).Consumed>=debit.Quantity,
                        "fuel debit included");
            }
            var offline=restored.AdvanceOffline(30);
            Require(restored.Fingerprint()==settlement.Fingerprint(),"telemetry excluded from durable state");
            var expected=samples.SelectMany(x=>x.Materials).GroupBy(x=>x.MaterialId,StringComparer.Ordinal)
                .OrderBy(x=>x.Key,StringComparer.Ordinal)
                .Select(x=>new IndustrialMaterialFlow(x.Key,x.Sum(y=>y.Produced),x.Sum(y=>y.Consumed))).ToArray();
            Require(offline.GrossMaterialFlow.SequenceEqual(expected),"offline gross equals actual online samples");
            Require(restored.RecentIndustrialFlow().ObservedSeconds==30 &&
                restored.RecentIndustrialFlow().Materials.SequenceEqual(expected),"partial window uses observed time");
            Require(offline.MaterialChanges.All(x=>offline.GrossMaterialFlow.Single(y=>y.MaterialId==x.MaterialId).Net==x.NetChange),
                "offline gross reconciles net");
            var noTime=restored.AdvanceOffline(0);
            Require(noTime.GrossMaterialFlow.Count==0 && restored.RecentIndustrialFlow().ObservedSeconds==30,
                "zero duration does not duplicate totals or advance window");
            // Compare a complete trailing window with a direct reconstruction.
            for(int i=0;i<45;i++)
            {
                settlement.AdvanceOneSecond();
                samples.Add(settlement.LastIndustrialFlow!);
            }
            restored.AdvanceOffline(45);
            var expectedWindow=samples.TakeLast(60).SelectMany(x=>x.Materials)
                .GroupBy(x=>x.MaterialId,StringComparer.Ordinal).OrderBy(x=>x.Key,StringComparer.Ordinal)
                .Select(x=>new IndustrialMaterialFlow(x.Key,x.Sum(y=>y.Produced),x.Sum(y=>y.Consumed))).ToArray();
            Require(restored.RecentIndustrialFlow().ObservedSeconds==60 &&
                restored.RecentIndustrialFlow().Materials.SequenceEqual(expectedWindow) &&
                settlement.RecentIndustrialFlow().Materials.SequenceEqual(expectedWindow),
                "online/offline trailing window expires old samples exactly");
            Require(restored.Fingerprint()==settlement.Fingerprint(),"split catch-up preserves state");
            Require(gearsProduced==1 && platesConsumed==1,"one real gear and its actual plate debit");
            Require(fuelConsumed>=0,"fuel count nonnegative");
            // Long stalled offline skips must not present stale single-tick samples.
            restored.AdvanceOffline(3600);
            Require(restored.LastIndustrialFlow==null,"skipped tail has no current flow sample");
            Require(restored.RecentIndustrialFlow().ObservedSeconds==60 && restored.RecentIndustrialFlow().Materials.Count==0,
                "long idle skip expires all activity without retaining stale rates");
            string idleFingerprint=restored.Fingerprint();
            var idleMonitor=restored.InspectIndustry();
            Require(idleMonitor.ObservedSeconds==60 && idleMonitor.Resources.All(x=>
                x.ActualProductionPerMinute==0 && x.ActualConsumptionPerMinute==0 &&
                x.SecondsToFull==null && x.SecondsToEmpty==null),"observed idle zero is not unknown");
            Require(idleMonitor.Facilities.Any(x=>x.Condition==IndustrialFacilityCondition.StorageFull) &&
                idleMonitor.Facilities.Single(x=>x.FacilityId==factory).Condition==IndustrialFacilityCondition.OrderComplete,
                "full storage and completed order distinguished");
            Require(restored.Fingerprint()==idleFingerprint,"idle inspection read only");
            Require(restored.TrySetProductionMode(workshop,ProductionMode.Paused,0),"monitor pause witness");
            Require(restored.InspectIndustry().Facilities.Single(x=>x.FacilityId==workshop).Condition==
                IndustrialFacilityCondition.Paused,"pause classified");
            Require(restored.TrySetManufacturingOrder(factory,"make-gears",ProductionMode.Quantity,1),"monitor missing input witness");
            var missingMonitor=restored.InspectIndustry();
            var factoryMonitor=missingMonitor.Facilities.Single(x=>x.FacilityId==factory);
            Require(factoryMonitor.Condition==IndustrialFacilityCondition.MissingInputs &&
                factoryMonitor.MissingMaterialIds.SequenceEqual(new[]{"iron-plate"}),"missing exact current ingredient");
            var plateMonitor=missingMonitor.Resources.Single(x=>x.MaterialId=="iron-plate");
            Require(plateMonitor.NominalRecipeConsumptionPerMinute==9m &&
                plateMonitor.ActualConsumptionPerMinute==0,"nominal researched consumption distinct from actual");
            string adviceBefore=restored.Fingerprint();
            var advice=IndustrialRecommendations.Inspect(missingMonitor);
            Require(advice.Any(x=>x.Kind==IndustrialRecommendationKind.ReviewInputSupply && x.MaterialId=="iron-plate" &&
                x.FacilityIds.Contains(factory)),"specific missing input advice");
            Require(advice.Any(x=>x.Kind==IndustrialRecommendationKind.ReviewStorage),"full storage advice");
            Require(advice.All(x=>!x.FacilityIds.Contains(workshop)),"paused order not treated as bottleneck");
            Require(restored.Fingerprint()==adviceBefore,"advice never changes settlement");
        }
        finally{if(Directory.Exists(flowDir))Directory.Delete(flowDir,true);}
        Console.WriteLine("TOWER_M05_INDUSTRIAL_MONITOR_OK");
        Console.WriteLine("TOWER_M05_INDUSTRIAL_FLOW_OK");
        return checks;
    }
}
