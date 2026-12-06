using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tower.Core;

public sealed record LoadedSettlement(long Revision,DateTimeOffset AnchorUtc,SettlementSession Session,bool RecoveredFromBackup);

/// <summary>Local single-slot durable storage foundation. Revision and offline
/// anchor are committed with the settlement in a checksummed payload. This
/// is corruption detection, not authentication or server-side ownership proof.</summary>
public sealed class SettlementSaveStore
{
    private const int Schema=27;
    private const int MaxBytes=1_048_576;
    private static readonly JsonSerializerOptions Json=new()
    {
        MaxDepth=24,UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters=true
    };
    private sealed record Payload(int Schema,long Revision,DateTimeOffset AnchorUtc,SettlementSaveState State);
    private sealed record Envelope(byte[] Payload,string Sha256);
    private sealed record Candidate(byte[] Bytes,LoadedSettlement Loaded,string Digest);
    private readonly string primary,backup,lockPath;
    public SettlementSaveStore(string path)
    {
        primary=Path.GetFullPath(path);
        backup=primary+".bak";lockPath=primary+".lock";
    }

    private FileStream Acquire()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(primary)!);
        return new FileStream(lockPath,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
    }

    public LoadedSettlement? Load()
    {
        using var guard=Acquire();
        return Latest()?.Loaded;
    }

    private Candidate? Read(string path,bool recovered)
    {
        if(!File.Exists(path)) return null;
        try
        {
            using var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
            if(file.Length<1 || file.Length>MaxBytes) return null;
            byte[] bytes=new byte[(int)file.Length];
            file.ReadExactly(bytes);
            var envelope=JsonSerializer.Deserialize<Envelope>(bytes,Json);
            if(envelope==null || envelope.Payload==null || envelope.Sha256==null) return null;
            string digest=Convert.ToHexString(SHA256.HashData(envelope.Payload));
            if(!string.Equals(digest,envelope.Sha256,StringComparison.Ordinal)) return null;
            var payload=JsonSerializer.Deserialize<Payload>(envelope.Payload,Json);
            if(payload==null || payload.State==null || payload.Revision<1 || payload.AnchorUtc.Offset!=TimeSpan.Zero) return null;
            if(payload.Schema is not (2 or 3 or 4 or 5 or 6 or 7 or 8 or 9 or 10 or 11 or 12 or 13 or 14 or 15 or 16 or 17 or 18 or 19 or 20 or 21 or 22 or 23 or 24 or 25 or 26 or Schema)) throw new NotSupportedException("Unsupported save schema.");
            if(payload.Schema==2 && payload.State.BallistaUnlocked) return null;
            if(payload.Schema<4 && payload.State.SlowingUnlocked) return null;
            if(payload.Schema<5 && (payload.State.AntiAirUnlocked || payload.State.Expedition?.Run?.ContentVersion==ExpeditionPlan.AirVersion)) return null;
            if(payload.Schema<6 && (payload.State.ManufacturingCredits==null || payload.State.ManufacturingCredits.Count!=0)) return null;
            var state=payload.State;
            if(payload.Schema<7)
            {
                // Only the exact historical catalog can migrate; never accept
                // pre-v7 processed stock or plant records, even if zero.
                if(state.Rules!="settlement-industry-v11" || state.InventoryVersion!="settlement-materials-v2" ||
                    state.Quantities==null || state.Quantities.Count!=6 ||
                    state.Quantities.ContainsKey(SettlementManufacturing.ProcessedStoneId) ||
                    state.Buildings==null || state.Buildings.Any(b=>b==null || b.TypeId==SettlementManufacturing.StonePlantId))return null;
                var quantities=new Dictionary<string,long>(state.Quantities,StringComparer.Ordinal)
                    {[SettlementManufacturing.ProcessedStoneId]=0};
                state=state with {Rules="settlement-industry-v12",InventoryVersion="settlement-materials-v3",Quantities=quantities};
            }
            if(payload.Schema<8)
            {
                if(state.Rules!="settlement-industry-v12" || state.InventoryVersion!="settlement-materials-v3" ||
                    state.RegionVersion!="settlement-region-v3" || state.Quantities==null ||
                    state.Quantities.Count!=7 || state.Quantities.ContainsKey("coal") ||
                    state.Buildings==null || state.Buildings.Any(b=>b==null || b.TypeId=="coal-mine" ||
                        b.DepositId=="deposit.coal-1" || b.DepositId=="deposit.oil-1" ||
                        b.Tile==new SettlementTile(0,14) || b.Tile==new SettlementTile(15,0)))return null;
                var quantities=new Dictionary<string,long>(state.Quantities,StringComparer.Ordinal){["coal"]=0};
                state=state with {Rules="settlement-industry-v13",RegionVersion="settlement-region-v4",
                    InventoryVersion="settlement-materials-v4",Quantities=quantities};
            }
            if(payload.Schema<9)
            {
                if(state.Rules!="settlement-industry-v13" || state.InventoryVersion!="settlement-materials-v4" ||
                    state.RegionVersion!="settlement-region-v4" || state.Quantities==null ||
                    state.Quantities.Count!=8 || state.Quantities.ContainsKey("oil") ||
                    state.Buildings==null || state.Buildings.Any(b=>b==null ||
                        b.TypeId=="oil-pump" || b.TypeId=="liquid-storage-tank" || b.DepositId=="deposit.oil-1"))return null;
                var quantities=new Dictionary<string,long>(state.Quantities,StringComparer.Ordinal){["oil"]=0};
                state=state with {Rules="settlement-industry-v14",InventoryVersion="settlement-materials-v5",Quantities=quantities};
            }
            if(payload.Schema<10)
            {
                if(state.Rules!="settlement-industry-v14" || state.InventoryVersion!="settlement-materials-v5" ||
                    state.RegionVersion!="settlement-region-v4" || state.Quantities==null ||
                    state.Quantities.Count!=9 || state.Quantities.ContainsKey("copper-ingot") ||
                    state.Quantities.ContainsKey("iron-ingot") || state.Buildings==null ||
                    state.Buildings.Any(b=>b==null || b.TypeId=="smelter" || b.RecipeId!=""))return null;
                var quantities=new Dictionary<string,long>(state.Quantities,StringComparer.Ordinal)
                    {["copper-ingot"]=0,["iron-ingot"]=0};
                state=state with {Rules="settlement-industry-v15",InventoryVersion="settlement-materials-v6",Quantities=quantities};
            }
            if(payload.Schema<11)
            {
                if(state.Rules!="settlement-industry-v15" || state.InventoryVersion!="settlement-materials-v6" ||
                    state.RegionVersion!="settlement-region-v4" || state.Quantities==null ||
                    state.Quantities.Count!=11 || state.Quantities.ContainsKey(SettlementManufacturing.RefinedFuelId) ||
                    state.Buildings==null || state.Buildings.Any(b=>b==null || b.TypeId==SettlementManufacturing.RefineryId))return null;
                var quantities=new Dictionary<string,long>(state.Quantities,StringComparer.Ordinal)
                    {[SettlementManufacturing.RefinedFuelId]=0};
                state=state with {Rules="settlement-industry-v16",InventoryVersion="settlement-materials-v7",Quantities=quantities};
            }
            if(payload.Schema<12)
            {
                if(state.Rules!="settlement-industry-v16" || state.InventoryVersion!="settlement-materials-v7" ||
                    state.RegionVersion!="settlement-region-v4" || state.Quantities==null ||
                    state.Quantities.Count!=12 || state.Quantities.ContainsKey("copper-wire") ||
                    state.Quantities.ContainsKey("iron-plate") || state.Buildings==null ||
                    state.Buildings.Any(b=>b==null || b.TypeId==SettlementManufacturing.FactoryId))return null;
                var quantities=new Dictionary<string,long>(state.Quantities,StringComparer.Ordinal)
                    {["copper-wire"]=0,["iron-plate"]=0};
                state=state with {Rules="settlement-industry-v17",InventoryVersion="settlement-materials-v8",Quantities=quantities};
            }
            if(payload.Schema<13)
            {
                if(state.Rules!="settlement-industry-v17" || state.InventoryVersion!="settlement-materials-v8" ||
                    state.RegionVersion!="settlement-region-v4" || state.Quantities==null ||
                    state.Quantities.Count!=14 || state.Quantities.ContainsKey("gears") ||
                    state.Buildings==null || state.Buildings.Any(b=>b==null ||
                        b.TypeId==ExtractionDefinition.BasicGeneratorId || b.RecipeId=="make-gears") ||
                    state.PoweredCursor!=0 || state.PowerCarry==null || state.PowerCarry.Work==null ||
                    state.PowerCarry.Fuel==null || state.PowerCarry.Work.Length!=0 || state.PowerCarry.Fuel.Length!=0)return null;
                var quantities=new Dictionary<string,long>(state.Quantities,StringComparer.Ordinal){["gears"]=0};
                state=state with {Rules="settlement-industry-v18",InventoryVersion="settlement-materials-v9",Quantities=quantities};
            }
            if(payload.Schema<14)
            {
                if(state.Rules!="settlement-industry-v18" || state.InventoryVersion!="settlement-materials-v9" ||
                    state.Buildings==null || state.Buildings.Any(b=>b==null ||
                        b.TypeId is ExtractionDefinition.OilGeneratorId or ExtractionDefinition.SolarGeneratorId))return null;
                state=state with {Rules="settlement-industry-v19"};
            }
            if(payload.Schema<15)
            {
                // Historical saves cannot claim any new territory fields.
                if(state.Territory!=null)return null;
                state=state with {Territory=TerritoryLedger.Create().Capture()};
            }
            else if(state.Territory==null)return null;
            if(payload.Schema<16)
            {
                if(state.Rules!="settlement-industry-v19" || state.Buildings==null ||
                    state.Buildings.Any(b=>b==null || b.RichnessCarry!=0))return null;
                state=state with {Rules="settlement-industry-v20"};
            }
            if(payload.Schema<17)
            {
                if(state.Rules!="settlement-industry-v20" || state.EventElapsedSeconds!=null)return null;
                state=state with {Rules="settlement-industry-v21",EventElapsedSeconds=0};
            }
            if(payload.Schema<18)
            {
                if(state.Rules!="settlement-industry-v21" || state.Buildings==null ||
                    state.Buildings.Any(b=>b==null || b.PowerEfficiencyNodes!=0))return null;
                state=state with {Rules="settlement-industry-v22"};
            }
            if(payload.Schema<19)
            {
                if(state.Rules!="settlement-industry-v22" || state.Buildings==null ||
                    state.Buildings.Any(b=>b==null || b.MaterialEfficiencyNodes!=0 || b.MaterialEpochBatches!=0))return null;
                state=state with {Rules="settlement-industry-v23"};
            }
            if(payload.Schema<20)
            {
                if(state.Rules!="settlement-industry-v23" || state.Buildings==null ||
                    state.Buildings.Any(b=>b==null || b.FuelEfficiencyNodes!=0))return null;
                state=state with {Rules="settlement-industry-v24"};
            }
            if(payload.Schema<21)
            {
                if(state.Rules!="settlement-industry-v24" || state.Roads==null || state.Roads.Length!=0)return null;
                state=state with {Rules="settlement-industry-v25"};
            }
            if(payload.Schema<22)
            {
                if(state.Rules!="settlement-industry-v25" || state.Buildings==null ||
                    state.Buildings.Any(b=>b==null || b.TransportCarry!=0))return null;
                state=state with {Rules="settlement-industry-v26"};
            }
            if(payload.Schema<23)
            {
                if(state.Rules!="settlement-industry-v26" || state.Buildings==null ||
                    state.Buildings.Any(b=>b==null || b.ManufacturingTransportCarry!=0))return null;
                state=state with {Rules="settlement-industry-v27"};
            }
            if(payload.Schema<24)
            {
                if(state.Rules!="settlement-industry-v27" || state.StagedIndustrialUnlocks)return null;
                state=state with {Rules="settlement-industry-v28"};
            }
            if(payload.Schema<25)
            {
                if(state.Rules!="settlement-industry-v28" || state.RegionalCenters==null || state.RegionalCenters.Length!=0)return null;
                state=state with {Rules="settlement-industry-v29"};
            }
            if(payload.Schema<26)
            {
                if(state.Rules!="settlement-industry-v29" || state.Buildings==null ||
                    state.Buildings.Any(b=>b==null || b.ExtractionBonusSubCarry!=0 || b.TransportCarry is <0 or >90 || b.TransportCarry%10!=0))return null;
                state=state with {Rules="settlement-industry-v30"};
            }
            if(payload.Schema<27)
            {
                if(state.Rules!="settlement-industry-v30" || state.HighestStarterVictory is <0 or >2 ||
                    state.HigherExpeditionVictories==null || state.HigherExpeditionVictories.Count!=0 ||
                    (state.Expedition is { } legacy && (legacy.Level!=1 || legacy.Tier is <1 or >2)))return null;
                state=state with {Rules=SettlementSession.RulesVersion};
            }
            var session=SettlementSession.RestoreSaveState(state);
            return new(bytes,new(payload.Revision,payload.AnchorUtc,session,recovered),digest);
        }
        catch(Exception e) when(e is JsonException or FormatException or ArgumentException or OverflowException or EndOfStreamException)
        { return null; }
    }

    private Candidate? Latest()
    {
        var a=Read(primary,false);
        var b=Read(backup,true);
        if(a==null && b==null)
        {
            if(File.Exists(primary)||File.Exists(backup)) throw new InvalidDataException("No valid settlement save or backup.");
            return null;
        }
        if(a!=null && b!=null && a.Loaded.Revision==b.Loaded.Revision && a.Digest!=b.Digest)
            throw new InvalidDataException("Conflicting settlement save revisions.");
        return a!=null && (b==null || a.Loaded.Revision>=b.Loaded.Revision)?a:b;
    }

    public long Save(SettlementSession session,DateTimeOffset anchorUtc,long expectedRevision)
    {
        ArgumentNullException.ThrowIfNull(session);
        if(expectedRevision<0) throw new ArgumentOutOfRangeException(nameof(expectedRevision));
        using var guard=Acquire();
        var previous=Latest();
        if((previous?.Loaded.Revision??0)!=expectedRevision) throw new InvalidOperationException("Stale settlement save revision.");
        anchorUtc=anchorUtc.ToUniversalTime();
        if(previous!=null && anchorUtc<previous.Loaded.AnchorUtc) throw new InvalidOperationException("Offline clock cannot rewind.");
        var snapshot=session.CaptureSaveState();
        _=SettlementSession.RestoreSaveState(snapshot);
        long revision=checked(expectedRevision+1);
        byte[] payload=JsonSerializer.SerializeToUtf8Bytes(new Payload(Schema,revision,anchorUtc,snapshot),Json);
        byte[] bytes=JsonSerializer.SerializeToUtf8Bytes(new Envelope(payload,Convert.ToHexString(SHA256.HashData(payload))),Json);
        if(bytes.Length>MaxBytes) throw new InvalidDataException("Settlement save exceeds format bound.");
        // Preserve the last validated generation, even when the primary is
        // corrupt. Each replacement uses a flushed temp file in the same directory.
        if(previous!=null) Replace(backup,previous.Bytes);
        Replace(primary,bytes);
        return revision;
    }

    private static void Replace(string destination,byte[] bytes)
    {
        string temp=destination+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                file.Write(bytes);
                file.Flush(flushToDisk:true);
            }
            File.Move(temp,destination,overwrite:true);
        }
        finally { if(File.Exists(temp)) File.Delete(temp); }
    }
}
