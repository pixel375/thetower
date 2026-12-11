using Tower.Core;

// Ordinary managed assertion failures must fail CI without aborting the
// process and invoking the SteamOS desktop crash collector. Native faults
// are not caught or suppressed by this boundary.
try
{
    RunChecks(args);
}
catch (Exception error)
{
    Console.Error.WriteLine("TOWER_CORE_CHECKS_FAILED");
    Console.Error.WriteLine(error);
    Environment.ExitCode = 1;
}

static void RunChecks(string[] args)
{
int checks = 0;
void Equal<T>(T expected, T actual, string label) where T : IEquatable<T>
{
    if (!expected.Equals(actual))
        throw new InvalidOperationException($"{label}: expected {expected}, actual {actual}");
    checks++;
}
void Throws<T>(Action action, string label) where T : Exception
{
    try { action(); }
    catch (T) { checks++; return; }
    throw new InvalidOperationException($"{label}: expected {typeof(T).Name}");
}

// The live new-world preset must have no overlay on historical layout or
// protected deposits, and both layouts must round-trip with the same identity.
var oldTerrain = new SettlementSession(expandedWorld:true);
var riverTerrain = new SettlementSession(expandedWorld:true,riverFrontier:true);
Equal("settlement-region-v4",oldTerrain.Region.LayoutVersion,"legacy expanded layout id");
Equal("settlement-region-river-v1",riverTerrain.Region.LayoutVersion,"river layout id");
const int riverNorth=-18, riverSouth=-14;
for(int x=riverTerrain.Region.MinimumTile;x<riverTerrain.Region.MaximumTileExclusive;x++)
for(int z=riverNorth-1;z<=riverSouth;z++)
{
    var t = new SettlementTile(x,z);
    Equal(z>=riverNorth && z<riverSouth,riverTerrain.Region.TerrainAt(t)==SettlementTerrain.Water,"continuous four-cell frontage");
    Equal(false,oldTerrain.Region.TerrainAt(t)==SettlementTerrain.Water,"legacy map remains dry");
}
for(ulong seed=0;seed<64;seed++)
{
    var profile = new StartingRegion(expandedWorld:true,worldSeed:seed,riverFrontier:true);
    var legacy = new StartingRegion(expandedWorld:true,worldSeed:seed);
    Equal(true,legacy.PreviewDeposits.SequenceEqual(profile.PreviewDeposits),"protected deposit identity, material and position");
    foreach(var d in profile.PreviewDeposits)
    {
        Equal(true,profile.TerrainAt(d.Tile)==SettlementTerrain.Deposit,"protected deposit not overwritten");
        Equal(false,new[]{new SettlementTile(d.Tile.X-1,d.Tile.Z),new SettlementTile(d.Tile.X+1,d.Tile.Z),
            new SettlementTile(d.Tile.X,d.Tile.Z-1),new SettlementTile(d.Tile.X,d.Tile.Z+1)}
            .Any(t=>profile.ContainsTile(t)&&profile.TerrainAt(t)==SettlementTerrain.Water),"extractor approach remains dry");
    }
}
var riverSaveDir=Path.Combine(Path.GetTempPath(),"tower-river-layout-"+Guid.NewGuid().ToString("N"));
try
{
    Directory.CreateDirectory(riverSaveDir);
    var bentTerrain=new SettlementSession(expandedWorld:true,worldSeed:907,riverFrontier:true,riverBends:true);
    Throws<ArgumentException>(()=>new SettlementSession(expandedWorld:true,riverBends:true),"bent session requires river");
    Throws<ArgumentException>(()=>new SettlementSession(riverFrontier:true,riverBends:true),"bent session requires expanded territory");
    foreach(var test in new[]{oldTerrain,riverTerrain,bentTerrain})
    {
        var path=Path.Combine(riverSaveDir,test.Region.LayoutVersion+".json");
        var store=new SettlementSaveStore(path);
        store.Save(test,DateTimeOffset.UnixEpoch,0);
        var storedBytes=File.ReadAllBytes(path);
        var reopened=store.Load()!.Session;
        Equal(true,storedBytes.SequenceEqual(File.ReadAllBytes(path)),"reading does not rewrite original layout bytes");
        Equal(test.Region.LayoutVersion,reopened.Region.LayoutVersion,"layout round-trip");
        Equal(test.Fingerprint(),reopened.Fingerprint(),"save restores the exact grid");
        Equal(test.Territories.Seed,reopened.Territories.Seed,"layout round-trip restores world seed");
        for(int x=test.Region.MinimumTile;x<test.Region.MaximumTileExclusive;x++)
        {
            bool wet=test.Region.TryGetRiverCrossSection(x,out int north,out int south);
            Equal(wet,reopened.Region.TryGetRiverCrossSection(x,out int actualNorth,out int actualSouth),"restored column has same channel");
            if(wet)Equal((north,south),(actualNorth,actualSouth),"restored column profile matches");
        }
    }
}
finally { Directory.Delete(riverSaveDir,true); }
Console.WriteLine("TOWER_RIVER_TERRAIN_CORE_OK");

// Exercise the versioned bend terrain independently of the game’s new-world preset.
Equal(false,oldTerrain.Region.TryGetRiverCrossSection(0,out _,out _),"dry world has no river cross section");
Equal(false,riverTerrain.Region.TryGetRiverCrossSection(riverTerrain.Region.MaximumTileExclusive,out _,out _),"out of world has no cross section");
Equal(true,riverTerrain.Region.IsStraightRiverStation(riverTerrain.Region.MinimumTile),"straight station valid at west edge");
for(ulong seed=0;seed<64;seed++)
{
    var candidate = new StartingRegion(expandedWorld:true,worldSeed:seed,riverFrontier:true,riverBends:true);
    Equal("settlement-region-river-v2",candidate.LayoutVersion,"bent proof has a distinct layout ID");
    Equal(candidate.Fingerprint(),new StartingRegion(expandedWorld:true,worldSeed:seed,
        riverFrontier:true,riverBends:true).Fingerprint(),"bent topology deterministic per world seed");
    int transitions=0, lastNorth=0, lastSouth=0;
    for(int x=candidate.MinimumTile;x<candidate.MaximumTileExclusive;x++)
    {
        Equal(true,candidate.TryGetRiverCrossSection(x,out int north,out int south),"bent channel reaches both world edges");
        Equal(4,south-north,"four wet cells at every column");
        if(x>candidate.MinimumTile && north!=lastNorth)
        {
            transitions++;
            Equal(3,Math.Min(south,lastSouth)-Math.Max(north,lastNorth),"bend has cardinal wet overlap");
            Equal(false,candidate.IsStraightRiverStation(x),"bend east station rejects perpendicular bridge");
            Equal(false,candidate.IsStraightRiverStation(x-1),"bend west station rejects perpendicular bridge");
            var dryNorth=new SettlementTile(x,Math.Min(north,lastNorth)-1);
            Equal(true,OptionalTransport.CanTraverse(candidate,dryNorth,new(x-1,dryNorth.Z)),
                "dry adjacent plots still connect alongside a bent river");
        }
        for(int z=north-1;z<=south;z++)
            Equal(z>=north && z<south,candidate.TerrainAt(new(x,z))==SettlementTerrain.Water,"bent grid matches route contract");
        lastNorth=north;lastSouth=south;
    }
    Equal(true,transitions>=2,"bent design contains a real offset and a return");
    Equal(true,SettlementHydro.HasBypass(candidate,[]),"river remains navigably connected without hydro");
    bool testedBypassTransition=false;
    for(int x=candidate.MinimumTile+2;x<candidate.MaximumTileExclusive-1;x++)
    {
        candidate.TryGetRiverCrossSection(x-2,out int approachNorth,out _);
        candidate.TryGetRiverCrossSection(x-1,out int previousNorth,out _);
        candidate.TryGetRiverCrossSection(x,out int currentNorth,out _);
        if(currentNorth<=previousNorth || approachNorth!=previousNorth)continue;
        testedBypassTransition=true;
        // All four occupied cells are wet, but half would sit in a different
        // cross section. The working channel and water wheel are not rotated.
        Equal(false,SettlementHydro.HasBypass(candidate,[new(x-1,currentNorth)]),
            "hydro footprint cannot straddle a bend");
        Equal(true,SettlementHydro.HasBypass(candidate,[new(x-2,previousNorth),new(x,currentNorth+2)]),
            "opposite plants preserve flow through shared wet row");
        Equal(false,SettlementHydro.HasBypass(candidate,[new(x-2,previousNorth+2),new(x,currentNorth)]),
            "bypass does not jump diagonally between opposing plant footprints");
        break;
    }

    Equal(true,testedBypassTransition,"genuine offset has testable two-cell approaches");
    foreach(var d in candidate.PreviewDeposits)
    {
        Equal(true,candidate.TerrainAt(d.Tile)==SettlementTerrain.Deposit,"bent river preserves deposit");
        foreach(var tile in new SettlementTile[]{new(d.Tile.X-1,d.Tile.Z),new(d.Tile.X+1,d.Tile.Z),
            new(d.Tile.X,d.Tile.Z-1),new(d.Tile.X,d.Tile.Z+1)})
            Equal(false,candidate.ContainsTile(tile) && candidate.TerrainAt(tile)==SettlementTerrain.Water,
                "bent river preserves cardinal extractor access");
    }
}
Throws<ArgumentException>(()=>new StartingRegion(expandedWorld:true,riverBends:true),"bend proof requires river capability");
Console.WriteLine("TOWER_RIVER_ROUTE_CORE_OK");


// Separate settlements must not rewrite or rename the legacy user's save.
var slotsQaRoot=Path.Combine(Path.GetTempPath(),"tower-slots-"+Guid.NewGuid().ToString("N"));
try
{
    var slots=new SettlementSlots(slotsQaRoot);
    Equal(0,slots.Active(),"initial save defaults to original");
    Equal("civilization-v2.json",Path.GetFileName(slots.SavePath(0)),"legacy filename unchanged");
    var originalSlots=new SettlementSaveStore(slots.SavePath(0));
    var originalRun=new SettlementSession(expandedWorld:true);
    originalSlots.Save(originalRun,DateTimeOffset.UnixEpoch,0);
    var originalBytes=File.ReadAllBytes(slots.SavePath(0));
    var newRun=new SettlementSession(expandedWorld:true,riverFrontier:true);
    int slotA=slots.Create(newRun,DateTimeOffset.UnixEpoch);
    int slotB=slots.Create(newRun,DateTimeOffset.UnixEpoch);
    Equal(true,slotA!=slotB && slots.List().SequenceEqual(new[]{0,slotA,slotB}),"separate numbered saves");
    Equal(true,File.ReadAllBytes(slots.SavePath(0)).SequenceEqual(originalBytes),"new saves leave original disk bytes untouched");
    slots.Select(slotA);
    Equal(slotA,new SettlementSlots(slotsQaRoot).Active(),"active slot durable");
    Equal(true,new SettlementSaveStore(slots.SavePath(slotA)).Load()!.Session.Region.HasRiverFrontier,"fresh slot has real river map");
    slots.Select(0);
    Equal(false,originalSlots.Load()!.Session.Region.HasRiverFrontier,"original terrain restored unchanged");
    Throws<FileNotFoundException>(()=>slots.Select(999),"missing slot cannot become active");
    Throws<ArgumentOutOfRangeException>(()=>slots.SavePath(-1),"save path rejects invalid id");
    Equal(0,slots.Active(),"refused switch leaves selection intact");
}
finally { if(Directory.Exists(slotsQaRoot))Directory.Delete(slotsQaRoot,true); }
Console.WriteLine("TOWER_SETTLEMENT_SLOTS_CORE_OK");

checks += TerrainHydroChecks.Run();

var rng = new DeterministicRandom(0);
Equal(0xE220A8397B1DCDAFUL, rng.NextUInt64(), "RNG golden 1");
Equal(0x6E789E6AA1B965F4UL, rng.NextUInt64(), "RNG golden 2");
Equal(0x06C45D188009454FUL, rng.NextUInt64(), "RNG golden 3");
var restored = new DeterministicRandom(rng.State);
for (int i = 0; i < 1000; i++)
    Equal(rng.NextUInt64(), restored.NextUInt64(), "RNG restore");
Equal(0UL, rng.NextBelow(1), "single outcome");
Throws<ArgumentOutOfRangeException>(() => rng.NextBelow(0), "zero bound");
foreach (ulong bound in new ulong[] { 2, 3, 10, 1000, ulong.MaxValue })
    for (int i = 0; i < 1000; i++)
        Equal(true, rng.NextBelow(bound) < bound, "bounded RNG");

var clock = new SimulationTicks(30);
Equal(30L, clock.Accumulate(TimeSpan.FromSeconds(1), 1), "1x");
Equal(60L, clock.Accumulate(TimeSpan.FromSeconds(1), 2), "2x");
Equal(120L, clock.Accumulate(TimeSpan.FromSeconds(1), 4), "4x");
Equal(0L, clock.Accumulate(TimeSpan.FromHours(1), 0), "paused");
var fragmented = new SimulationTicks(30);
long total = 0;
for (int i = 0; i < 1000; i++)
    total += fragmented.Accumulate(TimeSpan.FromMilliseconds(1), 1);
Equal(30L, total, "frame partition invariance");
Equal(0L, fragmented.FractionalUnits, "exact remainder");
Equal(0L, clock.Accumulate(TimeSpan.FromMilliseconds(1), 1), "subtick");
long remainder = clock.FractionalUnits;
clock.Accumulate(TimeSpan.FromHours(1), 0);
Equal(remainder, clock.FractionalUnits, "pause preserves remainder");
var resumed = new SimulationTicks(30, remainder);
Equal(clock.Accumulate(TimeSpan.FromMilliseconds(99), 1),
      resumed.Accumulate(TimeSpan.FromMilliseconds(99), 1), "restore remainder");
Throws<ArgumentOutOfRangeException>(() => clock.Accumulate(TimeSpan.FromSeconds(1), 3), "invalid speed");
Throws<ArgumentOutOfRangeException>(() => clock.Accumulate(TimeSpan.FromTicks(-1), 1), "negative elapsed");
Throws<ArgumentOutOfRangeException>(() => new SimulationTicks(0), "zero tick rate");
remainder = clock.FractionalUnits;
Throws<OverflowException>(() => clock.Accumulate(TimeSpan.MaxValue, 4), "overflow");
Equal(remainder, clock.FractionalUnits, "overflow atomic");

// Preliminary schema and ordering fixtures. No fixture values are gameplay balance.
Equal(true, StableId.IsValid("resource.test-ore"), "stable id");
foreach (string invalid in new[] { "", "Ore", "a..b", "a/", "a-", "é", "a b" })
    Equal(false, StableId.IsValid(invalid), "invalid id");
var embedded = PrototypeContent.LoadEmbedded();
Equal("bootstrap-v1", embedded.ContentVersion, "embedded catalog version");
Equal(0, embedded.Resources.Count, "no premature resource definitions");
Equal(64, embedded.SourceSha256.Length, "digest length");
const string fixture = """
{
  "schemaVersion": 1,
  "rulesVersion": "test-rules-v1",
  "contentVersion": "test-catalog-v1",
  "resources": [
    {"id":"test.ore","nameKey":"test.ore.name"},
    {"id":"test.bar","nameKey":"test.bar.name"}
  ],
  "recipes": [
    {"id":"test.recipe","nameKey":"test.recipe.name",
     "inputs":[{"resourceId":"test.ore","quantity":2}],
     "outputs":[{"resourceId":"test.bar","quantity":1}]}
  ]
}
""";
var catalog = PrototypeContent.Parse(fixture);
Equal("test.bar", catalog.Resources.Keys.First(), "ordinal catalog iteration");
Equal(2L, catalog.Recipes["test.recipe"].Inputs[0].Quantity, "recipe quantity");
Equal(catalog.SourceSha256, PrototypeContent.Parse(fixture).SourceSha256, "repeatable content hash");
Equal(catalog.SourceSha256, PrototypeContent.Parse(fixture.Replace("\n", "\r\n")).SourceSha256, "cross-platform line endings");
Throws<FormatException>(() => PrototypeContent.Parse(fixture.Replace("\"schemaVersion\": 1", "\"schemaVersion\": 2")), "unknown schema");
Throws<FormatException>(() => PrototypeContent.Parse(fixture.Replace("\"schemaVersion\": 1", "\"schemaVersion\": \"1\"")), "schema type");
Throws<FormatException>(() => PrototypeContent.Parse(fixture.Replace("\"schemaVersion\": 1", "\"schemaVersion\": 1, \"schemaVersion\": 1")), "duplicate field");
Throws<FormatException>(() => PrototypeContent.Parse(fixture.Replace("\"schemaVersion\": 1", "\"schemaVersion\": 1, \"surprise\": 0")), "unknown field");
Throws<FormatException>(() => PrototypeContent.Parse(fixture.Replace("\"id\":\"test.bar\"", "\"id\":\"test.ore\"")), "duplicate resource");
Throws<FormatException>(() => PrototypeContent.Parse(fixture.Replace("\"resourceId\":\"test.ore\"", "\"resourceId\":\"test.missing\"")), "unknown input");
Throws<FormatException>(() => PrototypeContent.Parse(fixture.Replace("\"quantity\":2", "\"quantity\":0")), "zero quantity");
Throws<FormatException>(() => PrototypeContent.Parse(fixture.Replace("\"quantity\":2", "\"quantity\":1.5")), "fractional quantity");
Throws<FormatException>(() => PrototypeContent.Parse(fixture.Replace("{\"resourceId\":\"test.ore\",\"quantity\":2}", "{\"resourceId\":\"test.ore\",\"quantity\":2},{\"resourceId\":\"test.ore\",\"quantity\":1}")), "duplicate material");

var cursor = new CommandCursor();
cursor.Accept(new OrderedCommand<string>(0, 0, "test-first"));
cursor.Accept(new OrderedCommand<string>(0, 1, "test-second"));
Equal(0L, cursor.CompletedTicks, "commands do not advance paused ticks");
Equal(2L, cursor.NextSequence, "same-boundary sequence");
Throws<InvalidOperationException>(() => cursor.Accept(new OrderedCommand<string>(0, 1, "duplicate")), "duplicate command");
Throws<InvalidOperationException>(() => cursor.Accept(new OrderedCommand<string>(0, 3, "gap")), "sequence gap");
Throws<InvalidOperationException>(() => cursor.Accept(new OrderedCommand<string>(1, 2, "future")), "future command");
Equal(2L, cursor.NextSequence, "rejected commands atomic");
cursor.CompleteTick();
Throws<InvalidOperationException>(() => cursor.Accept(new OrderedCommand<string>(0, 2, "late")), "late command");
cursor.Accept(new OrderedCommand<string>(1, 2, "test-third"));
Equal(3L, cursor.NextSequence, "next boundary sequence");
var overflowCursor = new CommandCursor(long.MaxValue, long.MaxValue);
Throws<OverflowException>(() => overflowCursor.CompleteTick(), "tick overflow");
Equal(long.MaxValue, overflowCursor.CompletedTicks, "tick overflow atomic");
Equal(false, overflowCursor.CanAccept(new OrderedCommand<int>(long.MaxValue, long.MaxValue, 1)), "sequence overflow rejected");


// Immutable transition fixtures: counters are test data, not gameplay mechanics.
var streams = new RandomStreams(123);
Equal(0x1591E17AF19D2263UL, streams.InitialState("test.combat"), "stream derivation golden");
var combatOnly = streams.DrawBelow("test.combat", 1000);
var otherFirst = streams.DrawBelow("test.industry", 1000);
var afterIndustry = otherFirst.Streams.DrawBelow("test.combat", 1000);
Equal(combatOnly.Value, afterIndustry.Value, "independent stream draw");
Equal(combatOnly.Streams.States["test.combat"], afterIndustry.Streams.States["test.combat"], "independent stream state");
Equal(0, streams.States.Count, "original stream bank immutable");
Equal(1, combatOnly.Streams.States.Count, "only used stream recorded");
Throws<ArgumentOutOfRangeException>(() => streams.DrawBelow("test.combat", 0), "invalid bound");
Throws<ArgumentException>(() => streams.DrawBelow("BAD", 2), "invalid stream id");

Equal("dc9fa0fe27033c59b6c94d6c3de5ff125a3b3b0ce9ad338d9c06fe3ca4b4d0a3",
    CanonicalState.Digest(w => { w.Id("tower.test.v1"); w.Int64(-7); w.UInt64(9);
        w.Count(2); w.Id("a"); w.Id("b"); }), "canonical binary golden");
Throws<ArgumentOutOfRangeException>(() => CanonicalState.Digest(w => w.Count(-1)), "negative collection size");

var initialFrame = new DeterministicFrame<long>(0, streams);
Transition<long> Add(long value, RandomStreams bank, long amount)
    => new(checked(value + amount), bank);
Transition<long> Roll(long value, RandomStreams bank)
{
    var draw = bank.DrawBelow("test.combat", 100);
    return new(checked(value + (long)draw.Value), draw.Streams);
}
string Hash(DeterministicFrame<long> frame, string schema = "test-state-v1")
    => frame.Fingerprint(embedded, schema, (w, v) => w.Int64(v));

var firstFrame = initialFrame.Apply(new OrderedCommand<long>(0, 0, 3), Add);
var secondFrame = firstFrame.Apply(new OrderedCommand<long>(0, 1, 7), Add);
Equal(10L, secondFrame.State, "ordered paused state");
Equal(0L, secondFrame.CompletedTicks, "paused transition retains tick");
Equal(2L, secondFrame.NextSequence, "sequence advances");
Equal(0L, initialFrame.State, "original frame unchanged");
string beforeFailure = Hash(secondFrame);
Throws<InvalidOperationException>(() => secondFrame.Apply(new OrderedCommand<long>(0, 1, 2), Add), "duplicate state transition rejected");
Throws<OverflowException>(() => secondFrame.Apply(new OrderedCommand<long>(0, 2, long.MaxValue), Add), "reducer overflow");
Throws<InvalidOperationException>(() => secondFrame.Advance((v, bank) =>
{
    _ = bank.DrawBelow("test.combat", 100);
    throw new InvalidOperationException("fixture failure after RNG draw");
}), "failed tick with RNG draw");
Equal(beforeFailure, Hash(secondFrame), "failed transitions preserve state, cursor and RNG");
Equal(0, secondFrame.Streams.States.Count, "no RNG consumed on failure");
var advanced = secondFrame.Advance(Roll);
var replayed = new DeterministicFrame<long>(0, new RandomStreams(123))
    .Apply(new OrderedCommand<long>(0, 0, 3), Add)
    .Apply(new OrderedCommand<long>(0, 1, 7), Add).Advance(Roll);
Equal(Hash(advanced), Hash(replayed), "deterministic replay fingerprint");
Equal(88L, advanced.State, "replay counter golden");
Equal("7241ec2359f533b49b38b56bf7fb62f5e829532db6a631703a47a96d7024b33b", Hash(advanced), "replay fingerprint golden");
Equal(1L, advanced.CompletedTicks, "successful tick advances");
Equal(2L, advanced.NextSequence, "tick retains sequence");
Equal(false, Hash(advanced) == Hash(secondFrame), "changed tick/state changes hash");
Equal(false, Hash(advanced) == Hash(advanced, "test-state-v2"), "schema version in hash");
// Same streams used in different orders: their canonical order is ordinal.
var left = new DeterministicFrame<long>(0, afterIndustry.Streams);
var right = new DeterministicFrame<long>(0, combatOnly.Streams.DrawBelow("test.industry", 1000).Streams);
Equal(Hash(left), Hash(right), "canonical stream map ordering");


// Isolated local snapshot tests; all files live in a disposable test directory.
var scope = Guid.Parse("99fa9ed6-4189-4c43-b94c-b342a706c581");
var wrongScope = Guid.Parse("ed8e040e-3b59-4741-ae36-9b2b93760492");
string snapshotDir = Path.Combine(Path.GetTempPath(), "tower-checks-" + Guid.NewGuid().ToString("N"));
try
{
    var store = new LocalSnapshotStore(snapshotDir, scope);
    Equal(true, store.Read().Origin == SnapshotOrigin.Missing, "new local store");
    File.WriteAllBytes(Path.Combine(snapshotDir, "stage-abandoned.tmp"), new byte[] { 99 });
    Equal(true, store.Read().Origin == SnapshotOrigin.Missing, "uncommitted stage ignored");
    byte[] firstPayload = { 1, 2, 3 };
    var saved1 = store.Commit(null, firstPayload);
    firstPayload[0] = 99;
    Equal(1L, saved1.Revision, "first revision");
    Equal(new string('0', 64), saved1.ParentFingerprint, "root ancestry");
    Equal(true, saved1.CopyPayload().SequenceEqual(new byte[] { 1, 2, 3 }), "copy input bytes");
    byte[] mutableCopy = saved1.CopyPayload();
    mutableCopy[0] = 99;
    Equal((byte)1, saved1.CopyPayload()[0], "copy output bytes");
    Equal(saved1.Fingerprint, store.Read().Snapshot!.Fingerprint, "read saved revision");
    Throws<InvalidOperationException>(() => store.Commit(null, new byte[] { 4 }), "reject second initialization");
    var saved2 = store.Commit(saved1.Fingerprint, new byte[] { 4 });
    Equal(2L, saved2.Revision, "second revision");
    Equal(saved1.Fingerprint, saved2.ParentFingerprint, "parent revision link");
    Throws<InvalidOperationException>(() => store.Commit(saved1.Fingerprint, new byte[] { 5 }), "reject stale revision");
    Equal(saved2.Fingerprint, store.Read().Snapshot!.Fingerprint, "stale write unchanged");
    var saved3 = store.Commit(saved2.Fingerprint, new byte[] { 5, 6 });
    Equal(3L, saved3.Revision, "third revision");
    Equal(saved2.Fingerprint, saved3.ParentFingerprint, "second parent link");

    string primaryPath = Path.Combine(snapshotDir, "current.snapshot");
    string backupPath = Path.Combine(snapshotDir, "previous.snapshot");
    byte[] primaryBytes = File.ReadAllBytes(primaryPath);
    byte[] backupBytes = File.ReadAllBytes(backupPath);
    Equal(saved2.Fingerprint, LocalSnapshot.Decode(backupBytes, scope).Fingerprint, "previous revision rotated");
    Throws<InvalidOperationException>(() => LocalSnapshot.Decode(primaryBytes, wrongScope), "reject wrong scope");
    Throws<InvalidOperationException>(() => new LocalSnapshotStore(snapshotDir, wrongScope).Read(), "wrong scope no fallback");
    Throws<FormatException>(() => LocalSnapshot.Decode(primaryBytes.AsSpan(0, primaryBytes.Length - 1), scope), "truncated snapshot");
    var incompatible = (byte[])primaryBytes.Clone();
    incompatible[8] = 2;
    File.WriteAllBytes(primaryPath, incompatible);
    Throws<NotSupportedException>(() => store.Read(), "future format no fallback");
    File.WriteAllBytes(primaryPath, primaryBytes);
    var corrupt = (byte[])primaryBytes.Clone();
    corrupt[72] ^= 0xff;
    File.WriteAllBytes(primaryPath, corrupt);
    var recovered = store.Read();
    Equal(true, recovered.Origin == SnapshotOrigin.RecoveryBackup, "corrupt primary recovers previous");
    Equal(saved2.Fingerprint, recovered.Snapshot!.Fingerprint, "recovery revision");
    Throws<InvalidOperationException>(() => store.Commit(saved2.Fingerprint, new byte[] { 7 }), "recovery must reconcile before writing");
    Equal(true, File.ReadAllBytes(primaryPath).SequenceEqual(corrupt), "failed write preserves corrupt evidence");
    File.Delete(primaryPath);
    Equal(true, store.Read().Origin == SnapshotOrigin.RecoveryBackup, "missing primary recovery");
    Throws<InvalidOperationException>(() => store.Commit(null, new byte[] { 8 }), "cannot recreate over backup");
    File.WriteAllBytes(primaryPath, corrupt);
    File.Delete(backupPath);
    Throws<FormatException>(() => store.Read(), "corruption without backup fails");
    Throws<FormatException>(() => store.Commit(null, new byte[] { 9 }), "no new save over corrupt primary");
    Equal(true, File.Exists(Path.Combine(snapshotDir, "stage-abandoned.tmp")), "unrelated staged evidence preserved");
}
finally
{
    if (Directory.Exists(snapshotDir)) Directory.Delete(snapshotDir, recursive: true);
}


// Controlled local repair and conservative revision comparison.
string repairDir = Path.Combine(Path.GetTempPath(), "tower-repair-" + Guid.NewGuid().ToString("N"));
try
{
    var primaryStore = new LocalSnapshotStore(Path.Combine(repairDir, "main"), scope);
    var branchStore = new LocalSnapshotStore(Path.Combine(repairDir, "branch"), scope);
    var foreignStore = new LocalSnapshotStore(Path.Combine(repairDir, "foreign"), wrongScope);
    var rev1 = primaryStore.Commit(null, new byte[] { 1 });
    var sameRoot = branchStore.Commit(null, new byte[] { 1 });
    var foreign = foreignStore.Commit(null, new byte[] { 1 });
    var rev2 = primaryStore.Commit(rev1.Fingerprint, new byte[] { 2 });
    var branch2 = branchStore.Commit(sameRoot.Fingerprint, new byte[] { 9 });
    var rev3 = primaryStore.Commit(rev2.Fingerprint, new byte[] { 3 });
    Equal(true, SnapshotRelations.Compare(rev1, sameRoot) == SnapshotRelation.Identical, "identical revision");
    Equal(true, SnapshotRelations.Compare(rev1, rev2) == SnapshotRelation.LeftIsDirectParent, "direct parent");
    Equal(true, SnapshotRelations.Compare(rev2, rev1) == SnapshotRelation.RightIsDirectParent, "reverse parent");
    Equal(true, SnapshotRelations.Compare(rev1, rev3) == SnapshotRelation.UnprovenAncestry, "gap not presumed ancestor");
    Equal(true, SnapshotRelations.Compare(rev2, branch2) == SnapshotRelation.DifferentAtSameRevision, "same revision fork");
    Equal(true, SnapshotRelations.Compare(branch2, rev3) == SnapshotRelation.UnprovenAncestry, "wrong parent fingerprint");
    Equal(true, SnapshotRelations.Compare(rev1, foreign) == SnapshotRelation.DifferentScope, "unrelated scope");
    Throws<InvalidOperationException>(() => primaryStore.RepairFromBackup(rev2.Fingerprint), "healthy primary cannot roll back");

    string mainDir = Path.Combine(repairDir, "main");
    string currentPath = Path.Combine(mainDir, "current.snapshot");
    string previousPath = Path.Combine(mainDir, "previous.snapshot");
    byte[] damaged = File.ReadAllBytes(currentPath);
    damaged[72] ^= 0xff;
    File.WriteAllBytes(currentPath, damaged);
    byte[] previous = File.ReadAllBytes(previousPath);
    Throws<InvalidOperationException>(() => primaryStore.RepairFromBackup(rev1.Fingerprint), "wrong recovery fingerprint");
    Equal(true, File.ReadAllBytes(currentPath).SequenceEqual(damaged), "failed repair leaves primary");
    var repair = primaryStore.RepairFromBackup(rev2.Fingerprint);
    Equal(rev2.Fingerprint, repair.Fingerprint, "repair restores exact backup revision");
    Equal(2L, repair.Revision, "repair does not create progress");
    Equal(true, primaryStore.Read().Origin == SnapshotOrigin.Primary, "repaired primary available");
    Equal(true, File.ReadAllBytes(previousPath).SequenceEqual(previous), "backup preserved during repair");
    string[] evidence = Directory.GetFiles(mainDir, "corrupt-*.snapshot");
    Equal(1, evidence.Length, "one evidence file");
    Equal(true, File.ReadAllBytes(evidence[0]).SequenceEqual(damaged), "damaged evidence preserved");
    Throws<InvalidOperationException>(() => primaryStore.RepairFromBackup(rev2.Fingerprint), "repeated repair cannot roll back");
    var resumedSave = primaryStore.Commit(repair.Fingerprint, new byte[] { 4 });
    Equal(3L, resumedSave.Revision, "ordinary commit after repair");
    Equal(rev2.Fingerprint, resumedSave.ParentFingerprint, "resumed ancestry");
    Equal(true, SnapshotRelations.Compare(rev3, resumedSave) == SnapshotRelation.DifferentAtSameRevision, "repair fork detectable");
    File.Delete(currentPath);
    var missingRepair = primaryStore.RepairFromBackup(rev2.Fingerprint);
    Equal(rev2.Fingerprint, missingRepair.Fingerprint, "missing primary repair");
    Equal(1, Directory.GetFiles(mainDir, "corrupt-*.snapshot").Length, "missing file produces no evidence copy");

    var future = File.ReadAllBytes(currentPath);
    future[8] = 2;
    File.WriteAllBytes(currentPath, future);
    Throws<NotSupportedException>(() => primaryStore.RepairFromBackup(rev2.Fingerprint), "incompatible primary not repaired");
    Equal(true, File.ReadAllBytes(currentPath).SequenceEqual(future), "incompatible bytes preserved");
    File.WriteAllBytes(currentPath, previous);
    Throws<InvalidOperationException>(() => new LocalSnapshotStore(mainDir, wrongScope).RepairFromBackup(rev2.Fingerprint),
        "wrong scope repair rejected after compatible primary");
}
finally
{
    if (Directory.Exists(repairDir)) Directory.Delete(repairDir, recursive: true);
}

// Shared PHP/C# unsigned arithmetic parity vector; not a gameplay benchmark.
var parityRng = new DeterministicRandom(ulong.MaxValue);
using (var parityHash = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256))
{
    byte[] parityBytes = new byte[8];
    for (int i = 0; i < 10000; i++)
    {
        System.Buffers.Binary.BinaryPrimitives.WriteUInt64LittleEndian(parityBytes, parityRng.NextUInt64());
        parityHash.AppendData(parityBytes);
    }
    Equal("93bddfd47aad3685494c680b612627a069ec3cd2e1cc57f9f9eabbfb1975838a",
        Convert.ToHexString(parityHash.GetHashAndReset()).ToLowerInvariant(), "PHP/C# 10000-draw parity");
}

// Bounded synthetic verifier parity, not gameplay or production eligibility.
var replayCommands = new OrderedCommand<long>[] { new OrderedCommand<long>(0, 0, 3), new OrderedCommand<long>(0, 1, 2), new OrderedCommand<long>(2, 2, 5), new OrderedCommand<long>(7, 3, 8) };
string ReplayFixture(long ticks, params OrderedCommand<long>[] commands)
    => ReplaySpike.Replay(ReplaySpike.Version, ReplaySpike.Anchor, ticks, commands);
Equal(ReplaySpike.Golden, ReplayFixture(8, replayCommands), "bounded replay golden");
Equal(true, ReplaySpike.Matches(ReplaySpike.Version, ReplaySpike.Anchor, 8, replayCommands, ReplaySpike.Golden), "matching claim");
Equal(false, ReplaySpike.Matches(ReplaySpike.Version, ReplaySpike.Anchor, 8, replayCommands, new string('0', 64)), "false claim");
Equal(false, ReplayFixture(8, new OrderedCommand<long>(0, 0, 3)) == ReplaySpike.Golden, "changed legal journal changes digest");
Throws<InvalidOperationException>(() => ReplaySpike.Replay("test.replay.v2", ReplaySpike.Anchor, 8, replayCommands), "wrong rules version");
Throws<InvalidOperationException>(() => ReplaySpike.Replay(ReplaySpike.Version, "test.foreign", 8, replayCommands), "wrong anchor");
Throws<InvalidOperationException>(() => ReplayFixture(-1), "negative replay budget");
Throws<InvalidOperationException>(() => ReplayFixture(129), "tick budget");
Throws<InvalidOperationException>(() => ReplayFixture(8, Enumerable.Repeat(new OrderedCommand<long>(0, 0, 1), 257).ToArray()), "command budget");
Throws<InvalidOperationException>(() => ReplayFixture(8, new OrderedCommand<long>(0, 0, 3), new OrderedCommand<long>(0, 0, 2)), "duplicate sequence");
Throws<InvalidOperationException>(() => ReplayFixture(8, new OrderedCommand<long>(0, 1, 3)), "sequence gap");
Throws<InvalidOperationException>(() => ReplayFixture(8, new OrderedCommand<long>(2, 0, 3), new OrderedCommand<long>(1, 1, 2)), "late command");
Throws<InvalidOperationException>(() => ReplayFixture(8, new OrderedCommand<long>(8, 0, 1)), "command at end boundary");
Throws<InvalidOperationException>(() => ReplayFixture(8, new OrderedCommand<long>(0, 0, 11)), "insufficient stock");
Throws<InvalidOperationException>(() => ReplayFixture(8, new OrderedCommand<long>(0, 0, 0)), "zero amount");
Throws<InvalidOperationException>(() => ReplayFixture(8, new OrderedCommand<long>(0, 0, 17)), "amount bound");
Throws<InvalidOperationException>(() => ReplayFixture(8, new OrderedCommand<long>(-1, 0, 1)), "negative command tick");
Equal(ReplaySpike.Golden, ReplayFixture(8, replayCommands), "failed replay cannot mutate anchor");

// Isolated authoritative-transaction model: synthetic counters, never real rewards.
var mockRequest = new MockRewardLedger.Request("test.request-a", "test.session-a", 1, 8, ReplaySpike.Golden);
var ledger = new MockRewardLedger();
Equal((1L, 0L, 0, 0), ledger.Inspect(), "mock starting state");
Throws<InvalidOperationException>(() => ledger.Claim("test.foreign", mockRequest, replayCommands), "wrong authenticated actor");
Throws<InvalidOperationException>(() => ledger.Claim(MockRewardLedger.Actor, mockRequest with { Session = "test.missing" }, replayCommands), "unknown session");
Throws<InvalidOperationException>(() => ledger.Claim(MockRewardLedger.Actor, mockRequest with { Revision = 2 }, replayCommands), "wrong anchor revision");
Throws<InvalidOperationException>(() => ledger.Claim(MockRewardLedger.Actor, mockRequest with { ClaimedDigest = new string('0', 64) }, replayCommands), "false outcome");
var otherJournal = new OrderedCommand<long>[] { new(0, 0, 3) };
Throws<InvalidOperationException>(() => ledger.Claim(MockRewardLedger.Actor, mockRequest with { ClaimedDigest = ReplayFixture(8, otherJournal) }, otherJournal), "valid but ineligible outcome");
Equal((1L, 0L, 0, 0), ledger.Inspect(), "failed eligibility cannot mutate state");
Throws<InvalidOperationException>(() => ledger.Claim(MockRewardLedger.Actor, mockRequest, replayCommands, failBeforeCommit: true), "injected rollback");
Equal((1L, 0L, 0, 0), ledger.Inspect(), "rollback leaves all state unchanged");
var mockReceipt = ledger.Claim(MockRewardLedger.Actor, mockRequest, replayCommands);
Equal((2L, 1L, 1, 1), ledger.Inspect(), "atomic grant");
Equal(1L, mockReceipt.Units, "server derived synthetic units");
Equal("test.opportunity-a", mockReceipt.Opportunity, "server derived opportunity");
Equal(ReplaySpike.Golden, mockReceipt.OutcomeDigest, "verified receipt digest");
Equal(mockReceipt, ledger.Claim(MockRewardLedger.Actor, mockRequest, replayCommands.ToArray()), "lost-response retry");
Throws<InvalidOperationException>(() => ledger.Claim(MockRewardLedger.Actor, mockRequest with { Ticks = 7 }, replayCommands), "conflicting retry body");
Throws<InvalidOperationException>(() => ledger.Claim(MockRewardLedger.Actor, mockRequest, otherJournal), "conflicting retry journal");
Throws<InvalidOperationException>(() => ledger.Claim("test.foreign", mockRequest, replayCommands), "foreign receipt access");
Throws<InvalidOperationException>(() => ledger.Claim(MockRewardLedger.Actor, mockRequest with { Id = "test.request-duplicate" }, replayCommands), "different request same opportunity");
Throws<InvalidOperationException>(() => ledger.Claim(MockRewardLedger.Actor, mockRequest with { Id = "test.request-alias", Session = "test.session-alias" }, replayCommands), "different session same opportunity");
Throws<InvalidOperationException>(() => ledger.Claim(MockRewardLedger.Actor, mockRequest with { Id = "test.request-stale", Session = "test.session-stale" }, replayCommands), "stale different opportunity");
Equal((2L, 1L, 1, 1), ledger.Inspect(), "rejections and retries leave state unchanged");
var secondRequest = mockRequest with { Id = "test.request-b", Session = "test.session-b", Revision = 2 };
var secondReceipt = ledger.Claim(MockRewardLedger.Actor, secondRequest, replayCommands);
Equal(3L, secondReceipt.Revision, "next eligible revision");
Equal((3L, 2L, 2, 2), ledger.Inspect(), "second eligible opportunity");
Equal(mockReceipt, ledger.Claim(MockRewardLedger.Actor, mockRequest, replayCommands), "old committed receipt after later progression");
Equal((3L, 2L, 2, 2), ledger.Inspect(), "old receipt retrieval does not mutate progression");

var sameRace = new MockRewardLedger();
var sameReceipts = new MockRewardLedger.Receipt[32];
Parallel.For(0, sameReceipts.Length, i =>
    sameReceipts[i] = sameRace.Claim(MockRewardLedger.Actor, mockRequest, replayCommands));
Equal(true, sameReceipts.All(r => r == sameReceipts[0]), "parallel identical retries share receipt");
Equal((2L, 1L, 1, 1), sameRace.Inspect(), "parallel identical retry single grant");

var conflictRace = new MockRewardLedger();
var acceptedClaims = new bool[32];
Parallel.For(0, acceptedClaims.Length, i =>
{
    try
    {
        conflictRace.Claim(MockRewardLedger.Actor, mockRequest with
        {
            Id = $"test.race-{i}", Session = i % 2 == 0 ? "test.session-a" : "test.session-alias"
        }, replayCommands);
        acceptedClaims[i] = true;
    }
    catch (InvalidOperationException) { }
});
Equal(1, acceptedClaims.Count(x => x), "parallel competing claims single winner");
Equal((2L, 1L, 1, 1), conflictRace.Inspect(), "parallel competing claims single mutation");

// Explicit consent and closed diagnostic schema: no arbitrary user or device data.
Throws<InvalidOperationException>(() => BootstrapDiagnostics.Create(false), "diagnostic consent required");
string diagnosticJson = BootstrapDiagnostics.Create(true);
Equal(diagnosticJson, BootstrapDiagnostics.Create(true), "reproducible diagnostic report");
using (var diagnosticDoc = System.Text.Json.JsonDocument.Parse(diagnosticJson))
{
    var report = diagnosticDoc.RootElement;
    var allowed = new[] { "schemaVersion", "gameVersion", "scenario", "rulesVersion",
        "contentVersion", "contentSha256", "resourceCount", "recipeCount", "rngAlgorithm", "rngProbe" };
    Equal(true, report.EnumerateObject().Select(p => p.Name).OrderBy(x => x, StringComparer.Ordinal)
        .SequenceEqual(allowed.OrderBy(x => x, StringComparer.Ordinal)), "diagnostic field allowlist");
    Equal(1, report.GetProperty("schemaVersion").GetInt32(), "diagnostic schema");
    Equal(embedded.SourceSha256, report.GetProperty("contentSha256").GetString()!, "diagnostic content identity");
    Equal("e220a8397b1dcdaf", report.GetProperty("rngProbe").GetString()!, "diagnostic deterministic probe");
    Equal(0, report.GetProperty("resourceCount").GetInt32(), "bootstrap resource count");
    Equal(0, report.GetProperty("recipeCount").GetInt32(), "bootstrap recipe count");
}

// Explicit consent and safe diagnostic replacement in a disposable directory.
string diagnosticDirectory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "tower-report-" + Guid.NewGuid().ToString("N"));
System.IO.Directory.CreateDirectory(diagnosticDirectory);
try
{
    string reportPath = System.IO.Path.Combine(diagnosticDirectory, DiagnosticReportWriter.FileName);
    Throws<InvalidOperationException>(() => DiagnosticReportWriter.Write(diagnosticDirectory, false), "no consent cannot create report");
    Equal(false, System.IO.File.Exists(reportPath), "no report without consent");
    DiagnosticReportWriter.Write(diagnosticDirectory, true);
    Equal(diagnosticJson, System.IO.File.ReadAllText(reportPath), "local report contents");
    System.IO.File.WriteAllText(reportPath, "previous report");
    Throws<InvalidOperationException>(() => DiagnosticReportWriter.Write(diagnosticDirectory, false), "no consent cannot overwrite report");
    Equal("previous report", System.IO.File.ReadAllText(reportPath), "previous report preserved without consent");
    DiagnosticReportWriter.Write(diagnosticDirectory, true);
    Equal(diagnosticJson, System.IO.File.ReadAllText(reportPath), "replace report after explicit consent");
    Equal(1, System.IO.Directory.GetFiles(diagnosticDirectory).Length, "no stage left on success");
    System.IO.File.Delete(reportPath);
    System.IO.Directory.CreateDirectory(reportPath);
    string sentinel = System.IO.Path.Combine(reportPath, "sentinel");
    System.IO.File.WriteAllText(sentinel, "preserve");
    bool rejected = false;
    try { DiagnosticReportWriter.Write(diagnosticDirectory, true); }
    catch (IOException) { rejected = true; }
    catch (UnauthorizedAccessException) { rejected = true; }
    Equal(true, rejected, "blocked destination rejected");
    Equal("preserve", System.IO.File.ReadAllText(sentinel), "blocked destination remains intact");
    Equal(0, System.IO.Directory.GetFiles(diagnosticDirectory).Length, "no stage left on failed replacement");
}
finally
{
    System.IO.Directory.Delete(diagnosticDirectory, recursive: true);
}

// REV-06/B owner-approved local activity restrictions; no reward/save mutation.
var civA = Guid.Parse("00000000-0000-0000-0000-000000000001");
var civB = Guid.Parse("00000000-0000-0000-0000-000000000002");
var civC = Guid.Parse("00000000-0000-0000-0000-000000000003");
var activityEntries = new Dictionary<Guid, ExpeditionActivity> { [civA] = ExpeditionActivity.None, [civB] = ExpeditionActivity.None, [civC] = ExpeditionActivity.None };
var idlePolicy = new CivilizationActivityPolicy(activityEntries);
Equal(true, idlePolicy.CanSwitch, "idle switch");
Equal(true, idlePolicy.CanManage(civA), "idle management");
Equal(false, idlePolicy.IsParticipatingLoadoutLocked(civA), "idle loadout policy");
var activeA = idlePolicy.Start(civA);
Equal(true, activeA.HasRunning, "running expedition");
Equal(false, activeA.CanSwitch, "running switch blocked");
Equal(false, activeA.CanManage(civA), "active civilization locked");
Equal(false, activeA.CanManage(civB), "other civilization locked during active combat");
Equal(true, activeA.IsParticipatingLoadoutLocked(civA), "running loadout locked");
Throws<InvalidOperationException>(() => activeA.Start(civB), "second running rejected");
Throws<InvalidOperationException>(() => activeA.Start(civA), "duplicate start rejected");
Throws<InvalidOperationException>(() => activeA.Resume(civA), "running cannot resume");
Equal(true, idlePolicy.CanManage(civA), "immutable original policy");
var suspendedA = activeA.Suspend(civA);
Equal(true, suspendedA.CanSwitch, "suspension permits switching");
Equal(false, suspendedA.HasRunning, "no running expedition");
Equal(false, suspendedA.CanManage(civA), "suspended settlement locked");
Equal(true, suspendedA.CanManage(civB), "independent settlement permitted");
Equal(true, suspendedA.IsParticipatingLoadoutLocked(civA), "suspended loadout locked");
Throws<InvalidOperationException>(() => suspendedA.Start(civA), "cannot replace suspended run");
Throws<InvalidOperationException>(() => suspendedA.Complete(civA), "suspended completion rejected");
var activeB = suspendedA.Start(civB);
Throws<InvalidOperationException>(() => activeB.Resume(civA), "cannot resume while another runs");
Throws<InvalidOperationException>(() => activeB.Withdraw(civA), "cannot switch to withdraw during combat");
var twoSuspended = activeB.Suspend(civB);
Equal(true, twoSuspended.CanSwitch, "two suspended allowed");
Equal((int)ExpeditionActivity.Suspended, (int)twoSuspended.Get(civA), "first suspension retained");
Equal((int)ExpeditionActivity.Suspended, (int)twoSuspended.Get(civB), "second suspension retained");
Equal(true, twoSuspended.CanManage(civC), "third civilization playable");
var resumedA = twoSuspended.Resume(civA);
var completedA = resumedA.Complete(civA);
Equal(true, completedA.CanManage(civA), "completion unlocks management");
Equal(false, completedA.CanManage(civB), "other suspension remains locked");
Equal(false, completedA.IsParticipatingLoadoutLocked(civA), "completion unlocks participating loadout policy");
var withdrawnB = completedA.Withdraw(civB);
Equal(true, withdrawnB.CanManage(civB), "withdraw unlocks management");
Throws<InvalidOperationException>(() => withdrawnB.Withdraw(civB), "duplicate withdrawal rejected");
Throws<ArgumentException>(() => idlePolicy.Get(Guid.Empty), "unknown civilization rejected");
Throws<ArgumentException>(() => new CivilizationActivityPolicy(new[] { KeyValuePair.Create(civA, ExpeditionActivity.Running), KeyValuePair.Create(civB, ExpeditionActivity.Running) }), "invalid two-running snapshot");
Throws<ArgumentException>(() => new CivilizationActivityPolicy(new[] { KeyValuePair.Create(civA, ExpeditionActivity.None), KeyValuePair.Create(civA, ExpeditionActivity.Suspended) }), "duplicate civilization");
Throws<ArgumentException>(() => new CivilizationActivityPolicy(new[] { KeyValuePair.Create(Guid.Empty, ExpeditionActivity.None) }), "empty civilization ID");
Throws<ArgumentException>(() => new CivilizationActivityPolicy(new[] { KeyValuePair.Create(civA, (ExpeditionActivity)99) }), "invalid activity value");
activityEntries[civA] = ExpeditionActivity.Running;
Equal(true, idlePolicy.CanManage(civA), "input map copied");

// Authored starting terrain and placement validation (provisional M02.01).
var startingRegion = new StartingRegion();
Equal(6, startingRegion.Deposits.Count, "essential and new deposits");
Equal(6, startingRegion.Deposits.Select(d => d.ResourceId).Distinct().Count(), "distinct resource types");
Equal(6, startingRegion.Deposits.Select(d => d.Id).Distinct().Count(), "distinct deposit identities");
Equal(startingRegion.Fingerprint(), new StartingRegion().Fingerprint(), "stable authored terrain");
foreach (var deposit in startingRegion.Deposits)
{
    Equal(true, StartingRegion.Owned(deposit.Tile), "starting deposit owned");
    Equal((int)SettlementTerrain.Deposit, (int)startingRegion.TerrainAt(deposit.Tile), "deposit terrain");
    Equal((int)PlacementResult.ProtectedDeposit, (int)startingRegion.CheckPlacement(deposit.Tile, 1, 1), "deposit protected");
    Equal((int)PlacementResult.Allowed, (int)startingRegion.CheckPlacement((deposit.ResourceId=="oil"?new SettlementTile(15,1):new SettlementTile(deposit.Tile.X + 1, deposit.Tile.Z)), 1, 1), "adjacent buildable tile");
}
Equal(new SettlementTile(-1,-1), StartingRegion.PlotOf(new(-1,-16)), "negative plot floor");
Equal(new SettlementTile(-2,1), StartingRegion.PlotOf(new(-17,16)), "negative plot boundary");
Equal(new SettlementTile(0,0), StartingRegion.PlotOf(new(15,15)), "central plot");
Equal((int)PlacementResult.Allowed, (int)startingRegion.CheckPlacement(new(5,5), 2, 2), "valid footprint");
Equal((int)PlacementResult.Occupied, (int)startingRegion.CheckPlacement(new(6,7), 2, 1), "HQ overlap");
Equal((int)PlacementResult.Allowed, (int)startingRegion.CheckPlacement(new(6,7), 2, 1, true), "rotated footprint avoids HQ");
Equal((int)PlacementResult.NeedsClearing, (int)startingRegion.CheckPlacement(new(1,5), 1, 1), "basic vegetation clearing needed");
Equal((int)PlacementResult.Unsuitable, (int)startingRegion.CheckPlacement(new(0,15), 1, 1), "major rock unsuitable");
Equal((int)PlacementResult.Unowned, (int)startingRegion.CheckPlacement(new(15,5), 2, 1), "cross-plot footprint rejected");
Equal((int)PlacementResult.Unowned, (int)startingRegion.CheckPlacement(new(-1,5), 1, 1), "unowned negative plot");
Equal((int)PlacementResult.OutsidePreview, (int)startingRegion.CheckPlacement(new(31,5), 2, 1), "preview boundary");
Equal((int)PlacementResult.OutsidePreview, (int)startingRegion.CheckPlacement(new(int.MaxValue,5), 2, 1), "extreme origin rejected");
Equal((int)PlacementResult.InvalidFootprint, (int)startingRegion.CheckPlacement(new(5,5), 0, 1), "zero footprint rejected");
Equal((int)PlacementResult.InvalidFootprint, (int)startingRegion.CheckPlacement(new(5,5), 17, 1), "oversized footprint rejected");
Throws<ArgumentOutOfRangeException>(() => startingRegion.TerrainAt(new(-17,0)), "outside terrain rejected");

// Deterministic visible neighboring terrain and safe in-memory vegetation clearing.
var previewRegion = new StartingRegion();
Equal(14, previewRegion.PreviewDeposits.Count, "all preview deposits");
Equal(14, previewRegion.PreviewDeposits.Select(d => d.Id).Distinct().Count(), "preview IDs unique");
Equal(14, previewRegion.PreviewDeposits.Select(d => d.Tile).Distinct().Count(), "preview deposit tiles unique");
Equal(previewRegion.Fingerprint(), new StartingRegion().Fingerprint(), "preview terrain reproducible");
foreach (var deposit in previewRegion.PreviewDeposits.Where(d => !StartingRegion.Owned(d.Tile)))
{
    Equal((int)SettlementTerrain.Deposit, (int)previewRegion.TerrainAt(deposit.Tile), "visible unowned deposit");
    Equal((int)PlacementResult.Unowned, (int)previewRegion.CheckPlacement(deposit.Tile, 1, 1), "unowned deposit cannot build");
    Equal(false, previewRegion.TryClearVegetation(deposit.Tile), "unowned deposit protected");
}
string beforeClear = previewRegion.Fingerprint();
Equal(false, previewRegion.TryClearVegetation(new(3,3)), "wood deposit cannot clear");
Equal(false, previewRegion.TryClearVegetation(new(7,7)), "HQ cannot clear");
Equal(false, previewRegion.TryClearVegetation(new(0,14)), "major rock cannot clear");
Equal(false, previewRegion.TryClearVegetation(new(5,5)), "grass cannot clear");
Equal(false, previewRegion.TryClearVegetation(new(int.MaxValue,0)), "outside cannot clear");
Equal(beforeClear, previewRegion.Fingerprint(), "rejected clearing no mutation");
Equal(true, previewRegion.TryClearVegetation(new(1,5)), "ordinary vegetation cleared");
Equal((int)SettlementTerrain.Grass, (int)previewRegion.TerrainAt(new(1,5)), "cleared grass");
Equal((int)PlacementResult.Allowed, (int)previewRegion.CheckPlacement(new(1,5),1,1), "cleared tile buildable");
Equal(false, previewRegion.TryClearVegetation(new(1,5)), "repeat clearing rejected");
Equal(false, beforeClear == previewRegion.Fingerprint(), "clearing affects fingerprint");
Equal((int)SettlementTerrain.Vegetation, (int)new StartingRegion().TerrainAt(new(1,5)), "other region unchanged");

// M05.01 bounded immutable expansion foundation. No live currency is granted.
var territory=TerritoryLedger.Create(123);
Equal(8,territory.Plots.Count,"territory all existing preview plots");
Equal(8,territory.Plots.Select(p=>p.Id).Distinct().Count(),"territory stable unique plot identities");
Equal(1,territory.OwnedPlots.Count,"territory home only initially");
Equal(true,territory.Owns(TerritoryLedger.Home),"territory home protected");
Equal(true,territory.Plots.SequenceEqual(TerritoryLedger.Create(123).Plots),"territory public previews reproducible");
// Public biome blend describes existing terrain without changing any saved
// topology, richness, costs, deposits or ownership.
Equal((int)TerritoryBiome.Grassland,(int)territory.BiomeAtPlot(TerritoryLedger.Home),"biome guaranteed home grassland");
Equal(new BiomeBlend(10000,0,0),territory.BiomeAtVertex(8,8),"biome central center remains grassland");
Equal(new BiomeBlend(5000,5000,0),territory.BiomeAtVertex(16,8),"biome east shared border blends woodland");
Equal(new BiomeBlend(0,10000,0),territory.BiomeAtVertex(24,8),"biome east center woodland");
Equal(new BiomeBlend(0,0,10000),territory.BiomeAtVertex(24,24),"biome southeast center rocky");
Equal(new BiomeBlend(0,0,0,10000,0),territory.BiomeAtVertex(-8,-8),"biome northwest frozen center");
Equal(new BiomeBlend(0,0,0,0,10000),territory.BiomeAtVertex(-8,24),"biome southwest arid center");
Equal(5000,territory.BiomeAtVertex(0,-8).Frozen,"biome frozen border blends naturally");
Equal(5000,territory.BiomeAtVertex(0,24).Arid,"biome arid border blends naturally");
Equal(5,territory.Plots.Select(p=>p.Biome).Append(territory.BiomeAtPlot(TerritoryLedger.Home)).Distinct().Count(),"five visible biome profiles");
for(int bz=-16;bz<=32;bz++)
    for(int bx=-16;bx<=32;bx++)
    {
        var blend=territory.BiomeAtVertex(bx,bz);
        Equal(10000,blend.Grassland+blend.Woodland+blend.RockyUplands+blend.Frozen+blend.Arid,"biome normalized sample");
        Equal(true,blend.Grassland>=0 && blend.Woodland>=0 && blend.RockyUplands>=0 && blend.Frozen>=0 && blend.Arid>=0,"biome nonnegative sample");
    }
Throws<ArgumentOutOfRangeException>(()=>territory.BiomeAtVertex(int.MaxValue,0),"biome outside rejected");
foreach(var plot in territory.Plots)
{
    Equal(true,previewRegion.PreviewDeposits.Contains(plot.Deposit),"territory reuses existing deposits");
    Equal(true,territory.Reveal(plot.Plot)==null,"territory hidden richness before purchase");
}
// Versioned richness changes no public deposits, gates or starting stock.
var biomePolicy=TerritoryLedger.Create(123,biomeRichness:true);
Equal(TerritoryLedger.BiomeRichnessVersion,biomePolicy.Capture().Version,"new biome richness policy durable");
Equal(true,territory.Plots.SequenceEqual(biomePolicy.Plots),"biome richness preserves public layout and gates");
Equal(TerritoryLedger.Version,territory.Capture().Version,"legacy policy remains unchanged");
foreach(ulong sampleSeed in new ulong[]{0,1,123,1000,ulong.MaxValue})
{
    var legacy=TerritoryLedger.Create(sampleSeed);
    var specialized=TerritoryLedger.Create(sampleSeed,biomeRichness:true);
    var allPlots=specialized.Plots.Select(x=>x.Plot).Append(TerritoryLedger.Home).ToArray();
    legacy=TerritoryLedger.Restore(legacy.Capture() with {OwnedPlots=allPlots},3,1);
    specialized=TerritoryLedger.Restore(specialized.Capture() with {OwnedPlots=allPlots},3,1);
    foreach(var plot in specialized.Plots)
    {
        var reveal=specialized.Reveal(plot.Plot)??throw new InvalidOperationException("Biome richness missing");
        var old=legacy.Reveal(plot.Plot)??throw new InvalidOperationException("Legacy richness missing");
        int min=plot.Biome is TerritoryBiome.Frozen or TerritoryBiome.Arid?120:
            plot.Biome is TerritoryBiome.Woodland or TerritoryBiome.RockyUplands?110:100;
        int max=plot.Biome==TerritoryBiome.Grassland?130:150;
        Equal(true,reveal.RichnessPercent>=min && reveal.RichnessPercent<=max,"specialized richness range");
        Equal(old.OpportunityId,reveal.OpportunityId,"biome opportunity identity preserved");
        Equal(reveal,TerritoryLedger.Restore(specialized.Capture(),3,1).Reveal(plot.Plot)!,"biome richness deterministic restore");
    }
}
var newBiomeSession=new SettlementSession(stagedIndustrialUnlocks:true,biomeRichness:true);
Equal(TerritoryLedger.BiomeRichnessVersion,newBiomeSession.Territories.Capture().Version,"new settlement policy opt-in");
Equal(true,newBiomeSession.Region.Deposits.All(d=>newBiomeSession.DepositRichnessPercent(d.Id)==100),"essential starting deposits unchanged");
Equal(true,biomePolicy.Plots.All(x=>biomePolicy.Reveal(x.Plot)==null),"new policy keeps richness hidden");
Throws<FormatException>(()=>TerritoryLedger.Restore(biomePolicy.Capture() with {Version="unknown-biome-policy"},3,1),"unknown biome policy rejected");
// v3 corner specializations preserve all old geometry and both legacy
// policies. Test actual ledger purchase guards and the versioned live region.
var specializedWorld=TerritoryLedger.Create(123,specializedResources:true);
var specializedRegion=new StartingRegion(specializedResources:true);
// The earlier previewRegion fixture deliberately cleared (1,5). Compare
// pristine generation against pristine generation, not that mutated world.
var pristineLegacyRegion=new StartingRegion();
Equal((int)SettlementTerrain.Grass,(int)previewRegion.TerrainAt(new(1,5)),"earlier clearing fixture remains mutated");
Equal((int)SettlementTerrain.Vegetation,(int)pristineLegacyRegion.TerrainAt(new(1,5)),"v3 baseline is pristine");
Equal(TerritoryLedger.SpecializedBiomeVersion,specializedWorld.PolicyVersion,"v3 world policy");
Equal(true,previewRegion.Deposits.SequenceEqual(specializedRegion.Deposits),"v3 all essential starting deposits unchanged");
Equal(true,previewRegion.PreviewDeposits.Select(d=>(d.Id,d.Tile)).SequenceEqual(
    specializedRegion.PreviewDeposits.Select(d=>(d.Id,d.Tile))),"v3 deposit identity and position preserved");
for(int z=-16;z<32;z++)
    for(int x=-16;x<32;x++)
        Equal((int)pristineLegacyRegion.TerrainAt(new(x,z)),(int)specializedRegion.TerrainAt(new(x,z)),$"v3 original terrain preserved at ({x},{z})");
// Candidate next world ring: pure coordinate-addressed generation, not live
// authority. Inner v1-v3 policy/geometry remains untouched.
var outerCoordinates=OuterWorldGeneration.Coordinates();
Equal(16,outerCoordinates.Count,"outer ring sixteen additional plots");
Equal(16,outerCoordinates.Distinct().Count(),"outer coordinates unique");
Equal(false,OuterWorldGeneration.Contains(new(1,1)),"outer excludes authored world");
Equal(false,OuterWorldGeneration.Contains(new(int.MinValue,int.MaxValue)),"outer rejects extreme coordinate safely");
Throws<ArgumentOutOfRangeException>(()=>OuterWorldGeneration.Generate(0,new(0,0)),"outer cannot overwrite home");
Throws<ArgumentOutOfRangeException>(()=>OuterWorldGeneration.Generate(0,new(3,0)),"outer bounded expansion");
var outerBaseline=outerCoordinates.ToDictionary(p=>p,p=>OuterWorldGeneration.Fingerprint(OuterWorldGeneration.Generate(1000,p)));
Equal(16,outerBaseline.Values.Distinct().Count(),"outer coordinate identity distinct");
Equal(true,outerCoordinates.Reverse().All(p=>outerBaseline[p]==OuterWorldGeneration.Fingerprint(OuterWorldGeneration.Generate(1000,p))),
    "outer generation independent of exploration order");
Equal(true,outerCoordinates.Any(p=>outerBaseline[p]!=OuterWorldGeneration.Fingerprint(OuterWorldGeneration.Generate(1001,p))),
    "outer seed changes generated content");
foreach(ulong outerSeed in new ulong[]{0,1,1000,ulong.MaxValue})
{
    var generated=outerCoordinates.Select(p=>OuterWorldGeneration.Generate(outerSeed,p)).ToArray();
    Equal(16,generated.Select(p=>p.Preview.Id).Distinct().Count(),"outer stable plot identities");
    Equal(16,generated.Select(p=>p.Preview.Deposit.Id).Distinct().Count(),"outer stable deposit identities");
    Equal(5,generated.Select(p=>p.Preview.Biome).Distinct().Count(),"outer five climate profiles");
    foreach(var item in generated)
    {
        var p=item.Preview;
        var d=p.Deposit;
        Equal(true,StableId.IsValid(p.Id) && StableId.IsValid(d.Id),"outer stable keys valid");
        Equal(true,specializedWorld.Plots.All(i=>i.Id!=p.Id && i.Deposit.Id!=d.Id),"outer inner identity namespace separate");
        Equal(p.Plot,StartingRegion.PlotOf(d.Tile),"outer deposit contained in plot");
        Equal(false,StartingRegion.InPreview(d.Tile),"outer does not overlap authored terrain");
        Equal((int)SettlementTerrain.Deposit,(int)item.Features[d.Tile],"outer protected deposit");
        Equal(1,item.Features.Count(x=>x.Value==SettlementTerrain.Deposit),"outer single deposit");
        Equal(true,item.Features.Keys.All(t=>StartingRegion.PlotOf(t)==p.Plot),"outer features confined to plot");
        foreach(var t in new[]{new SettlementTile(d.Tile.X+1,d.Tile.Z),new SettlementTile(d.Tile.X-1,d.Tile.Z),
            new SettlementTile(d.Tile.X,d.Tile.Z+1),new SettlementTile(d.Tile.X,d.Tile.Z-1)})
        {
            Equal(p.Plot,StartingRegion.PlotOf(t),"outer guaranteed access in same plot");
            Equal(false,item.Features.ContainsKey(t),"outer guaranteed grass extraction access");
        }
        Equal(true,p.Biome switch
        {
            TerritoryBiome.Frozen=>d.ResourceId is "coal" or "iron",
            TerritoryBiome.Arid=>d.ResourceId is "oil" or "stone",
            TerritoryBiome.Woodland=>d.ResourceId is "wood" or "stone",
            TerritoryBiome.RockyUplands=>d.ResourceId is "iron" or "stone" or "copper",
            _=>d.ResourceId is "wood" or "stone" or "copper" or "iron"
        },"outer specialized resource distribution");
        Equal(2,p.RequiredVictory,"outer candidate T2 requirement");
        Equal(true,p.RequiredLevel>=6 && p.GemCost>=3,"outer candidate progression");
        Equal(p.Id,OuterWorldGeneration.Generate(1000,p.Plot).Preview.Id,"outer identity independent of seed");
    }
}
Equal(8,specializedWorld.Plots.Count,"outer candidate does not activate expansion");
Console.WriteLine("TOWER_M05_OUTER_WORLD_GENERATION_OK");
// v4 explicitly opts into the expanded bounds; old worlds never acquire
// outer plots or change their existing geometry or discovery identity.
var outerLedger=TerritoryLedger.Create(123,expandedWorld:true);
var outerRegion=new StartingRegion(expandedWorld:true,worldSeed:123);
Equal(TerritoryLedger.ExpandedWorldVersion,outerLedger.PolicyVersion,"v4 policy durable");
Equal(24,outerLedger.Plots.Count,"v4 all 24 preview plots");
Equal(30,outerRegion.PreviewDeposits.Count,"v4 starting and preview deposits");
Equal(25,outerRegion.MaximumPlotCount,"v4 plot bound");
Equal(-32,outerRegion.MinimumTile,"v4 negative bound");
Equal(48,outerRegion.MaximumTileExclusive,"v4 positive bound");
Equal(true,specializedWorld.Plots.All(p=>outerLedger.Plots.Contains(p)),"v4 inner previews unchanged");
Equal(true,specializedRegion.PreviewDeposits.All(d=>outerRegion.PreviewDeposits.Contains(d)),"v4 inner deposits unchanged");
for(int vz=-16;vz<32;vz++)
    for(int vx=-16;vx<32;vx++)
        Equal((int)specializedRegion.TerrainAt(new(vx,vz)),(int)outerRegion.TerrainAt(new(vx,vz)),"v4 inner terrain unchanged");
for(int vz=-32;vz<=48;vz++)
    for(int vx=-32;vx<=48;vx++)
    {
        var blend=outerLedger.BiomeAtVertex(vx,vz);
        Equal(10000,blend.Grassland+blend.Woodland+blend.RockyUplands+blend.Frozen+blend.Arid,"v4 normalized blend");
    }
var outerTarget=new SettlementTile(2,0);
var outerPreview=outerLedger.Plots.Single(p=>p.Plot==outerTarget);
Equal(OuterWorldGeneration.Generate(123,outerTarget).Preview,outerPreview,"v4 exact generated preview");
Equal(true,outerRegion.ContainsTile(outerPreview.Deposit.Tile),"v4 includes outer deposit");
Equal(false,specializedRegion.ContainsTile(outerPreview.Deposit.Tile),"v3 excludes outer deposit");
Equal((int)PlacementResult.Unowned,(int)outerRegion.CheckPlacement(outerPreview.Deposit.Tile,1,1),"v4 outer initially unowned");
Equal((int)TerritoryPurchaseStatus.NotAdjacent,(int)outerLedger.Check(outerTarget,8,2,20),"v4 cannot skip inner approach");
var outerApproach=outerLedger.Purchase(new(1,0),8,2,20,true);
Equal((int)TerritoryPurchaseStatus.Allowed,(int)outerApproach.Status,"v4 ledger approach");
Equal((int)TerritoryPurchaseStatus.ExpeditionVictory,(int)outerApproach.Ledger.Check(outerTarget,8,1,19),"v4 T2 gate");
var outerAcquisition=outerApproach.Ledger.Purchase(outerTarget,8,2,19,true);
Equal((int)TerritoryPurchaseStatus.Allowed,(int)outerAcquisition.Status,"v4 outer ledger purchase");
Equal(16L,outerAcquisition.GemsRemaining,"v4 outer exact debit");
var outerReopened=TerritoryLedger.Restore(outerAcquisition.Ledger.Capture(),8,2);
Equal(outerPreview,outerReopened.Plots.Single(p=>p.Plot==outerTarget),"v4 exact seed restoration");
Equal(outerAcquisition.Ledger.Reveal(outerTarget)!,outerReopened.Reveal(outerTarget)!,"v4 exact richness restoration");
Throws<FormatException>(()=>TerritoryLedger.Restore(outerAcquisition.Ledger.Capture() with {Version=TerritoryLedger.SpecializedBiomeVersion},8,2),"v3 cannot claim outer territory");
Throws<FormatException>(()=>TerritoryLedger.Restore(outerAcquisition.Ledger.Capture() with {OwnedPlots=new[]{TerritoryLedger.Home,outerTarget}},8,2),"v4 disconnected ownership rejected");

var frozenPlotV3=new SettlementTile(-1,-1);
var aridPlotV3=new SettlementTile(-1,1);
Equal("coal",specializedWorld.Plots.Single(x=>x.Plot==frozenPlotV3).Deposit.ResourceId,"v3 frozen coal");
Equal("oil",specializedWorld.Plots.Single(x=>x.Plot==aridPlotV3).Deposit.ResourceId,"v3 arid oil");
foreach(var plot in specializedWorld.Plots.Where(x=>x.Plot!=frozenPlotV3 && x.Plot!=aridPlotV3))
    Equal(biomePolicy.Plots.Single(x=>x.Plot==plot.Plot),plot,"v3 other plot content unchanged");
var v3Approach=specializedWorld.Purchase(new(-1,0),2,0,10,true);
Equal((int)TerritoryPurchaseStatus.Allowed,(int)v3Approach.Status,"v3 approach paid");
foreach(var corner in new[]{frozenPlotV3,aridPlotV3})
{
    var target=v3Approach.Ledger.Plots.Single(x=>x.Plot==corner);
    Equal((int)TerritoryPurchaseStatus.PlayerLevel,(int)v3Approach.Ledger.Check(corner,target.RequiredLevel-1,1,9),"v3 corner level gate");
    Equal((int)TerritoryPurchaseStatus.ExpeditionVictory,(int)v3Approach.Ledger.Check(corner,target.RequiredLevel,0,9),"v3 corner victory gate");
    Equal((int)TerritoryPurchaseStatus.InsufficientGems,(int)v3Approach.Ledger.Check(corner,target.RequiredLevel,1,target.GemCost-1),"v3 corner gem gate");
    var purchaseV3=v3Approach.Ledger.Purchase(corner,target.RequiredLevel,1,9,true);
    Equal((int)TerritoryPurchaseStatus.Allowed,(int)purchaseV3.Status,"v3 corner purchased");
    Equal(9-target.GemCost,purchaseV3.GemsRemaining,"v3 exact corner cost");
    var restoredV3=TerritoryLedger.Restore(purchaseV3.Ledger.Capture(),target.RequiredLevel,1);
    Equal(target,restoredV3.Plots.Single(x=>x.Plot==corner),"v3 resource and progression restored");
    Equal(true,restoredV3.Reveal(corner) is TerritoryReveal revealV3 && revealV3.RichnessPercent>=120 && revealV3.RichnessPercent<=150,
        "v3 specialized richness retained");
    Throws<FormatException>(()=>TerritoryLedger.Restore(purchaseV3.Ledger.Capture(),target.RequiredLevel-1,1),"v3 ineligible corner checkpoint rejected");
}
var v3Session=new SettlementSession(stagedIndustrialUnlocks:true,specializedResources:true);
Equal(true,v3Session.Region.PreviewDeposits.SequenceEqual(specializedRegion.PreviewDeposits),"v3 session uses same preview as ledger");
Equal(true,new SettlementSession(biomeRichness:true).Region.PreviewDeposits.SequenceEqual(previewRegion.PreviewDeposits),"v2 live preview remains original");
string v3SaveDir=Path.Combine(Path.GetTempPath(),"tower-biome-v3-"+Guid.NewGuid().ToString("N"));
try
{
    var v3Store=new SettlementSaveStore(Path.Combine(v3SaveDir,"settlement.json"));
    Equal((int)BuildResult.Allowed,(int)v3Session.TryBuild("lumber",new(4,3)),"v3 actual starting extractor");
    Equal(true,v3Session.TryClear(new(1,5)),"v3 actual vegetation clearing");
    Equal(1L,v3Store.Save(v3Session,DateTimeOffset.UnixEpoch,0),"v3 save");
    var reopenedV3=v3Store.Load()!.Session;
    Equal(v3Session.Fingerprint(),reopenedV3.Fingerprint(),"v3 full world restore");
    Equal(TerritoryLedger.SpecializedBiomeVersion,reopenedV3.Territories.PolicyVersion,"v3 restored policy");
    Equal((int)SettlementTerrain.Grass,(int)reopenedV3.Region.TerrainAt(new(1,5)),"v3 restored clearing");
    Equal((int)SettlementTerrain.Vegetation,(int)reopenedV3.Region.TerrainAt(new(2,5)),"v3 uncleared neighbor preserved");
    Equal(true,reopenedV3.Region.PreviewDeposits.SequenceEqual(specializedRegion.PreviewDeposits),"v3 restored region exact resource types");
}
finally{if(Directory.Exists(v3SaveDir))Directory.Delete(v3SaveDir,true);}
var eastPlot=new SettlementTile(1,0);
var specialPlot=new SettlementTile(1,1);
Equal((int)TerritoryPurchaseStatus.UnknownPlot,(int)territory.Check(new(int.MaxValue,int.MinValue),9,9,100),"territory invalid coordinates rejected");
Equal((int)TerritoryPurchaseStatus.AlreadyOwned,(int)territory.Check(TerritoryLedger.Home,9,9,100),"territory cannot repurchase home");
Equal((int)TerritoryPurchaseStatus.NotAdjacent,(int)territory.Check(specialPlot,9,9,100),"territory no diagonal jumps");
Equal((int)TerritoryPurchaseStatus.PlayerLevel,(int)territory.Check(eastPlot,1,0,10),"territory level gate");
Equal((int)TerritoryPurchaseStatus.InsufficientGems,(int)territory.Check(eastPlot,2,0,0),"territory gem gate");
Equal((int)TerritoryPurchaseStatus.ManagementLocked,(int)territory.Check(eastPlot,2,0,10,true),"territory expedition management gate");
var offlineWarning=territory.Purchase(eastPlot,2,0,10,false);
Equal((int)TerritoryPurchaseStatus.OfflineWarningRequired,(int)offlineWarning.Status,"territory offline warning");
Equal(10L,offlineWarning.GemsRemaining,"territory warning no spend");
Equal(true,ReferenceEquals(territory,offlineWarning.Ledger),"territory warning no mutation");
var eastPurchase=territory.Purchase(eastPlot,2,0,10,false,true);
Equal((int)TerritoryPurchaseStatus.Allowed,(int)eastPurchase.Status,"territory acknowledged ordinary offline purchase");
Equal(9L,eastPurchase.GemsRemaining,"territory exact gem debit");
Equal(false,territory.Owns(eastPlot),"territory original ledger immutable");
Equal(true,eastPurchase.Ledger.Owns(eastPlot),"territory new ownership");
Equal(territory.BiomeAtVertex(16,8),eastPurchase.Ledger.BiomeAtVertex(16,8),"biome ownership never changes blend");
var westBiomePurchase=territory.Purchase(new(-1,0),2,0,10,true);
Equal((int)TerritoryPurchaseStatus.Allowed,(int)westBiomePurchase.Status,"biome west approach purchase unchanged");
foreach(var climate in new[]{new SettlementTile(-1,-1),new SettlementTile(-1,1)})
{
    var acquired=westBiomePurchase.Ledger.Purchase(climate,2,0,westBiomePurchase.GemsRemaining,true);
    Equal((int)TerritoryPurchaseStatus.Allowed,(int)acquired.Status,"corner biome existing adjacency and price preserved");
    var restoredClimate=TerritoryLedger.Restore(acquired.Ledger.Capture(),2,0);
    var acquiredClimateReveal=acquired.Ledger.Reveal(climate)??throw new InvalidOperationException("Purchased corner discovery missing.");
    var restoredClimateReveal=restoredClimate.Reveal(climate)??throw new InvalidOperationException("Restored corner discovery missing.");
    Equal(acquiredClimateReveal,restoredClimateReveal,"corner discovery stable across restore");
    Equal((int)territory.BiomeAtPlot(climate),(int)restoredClimate.BiomeAtPlot(climate),"corner climate stable across restore");
    Equal(territory.BiomeAtVertex(climate.X*16+8,climate.Z*16+8),
        restoredClimate.BiomeAtVertex(climate.X*16+8,climate.Z*16+8),"corner blend independent of ownership");
}
var revealedEast=eastPurchase.Ledger.Reveal(eastPlot)??throw new InvalidOperationException("territory reveal missing");
Equal(true,revealedEast.RichnessPercent>=100 && revealedEast.RichnessPercent<=150,"territory provisional richness bound");
var eastRepeat=TerritoryLedger.Create(123).Purchase(eastPlot,2,0,10,true);
Equal(revealedEast,eastRepeat.Ledger.Reveal(eastPlot)!,"territory stable reveal across online offline acquisition");
var duplicatePlot=eastPurchase.Ledger.Purchase(eastPlot,2,0,9,true);
Equal((int)TerritoryPurchaseStatus.AlreadyOwned,(int)duplicatePlot.Status,"territory duplicate purchase rejected");
Equal(9L,duplicatePlot.GemsRemaining,"territory duplicate no debit");
Equal((int)TerritoryPurchaseStatus.ExpeditionVictory,(int)eastPurchase.Ledger.Check(specialPlot,3,0,9),"territory special visible victory gate");
var specialPurchase=eastPurchase.Ledger.Purchase(specialPlot,3,1,9,true);
Equal((int)TerritoryPurchaseStatus.Allowed,(int)specialPurchase.Status,"territory special purchase after victory");
Equal(7L,specialPurchase.GemsRemaining,"territory special exact debit");
Equal(3,specialPurchase.Ledger.OwnedPlots.Count,"territory contiguous ownership");
Equal(false,revealedEast.OpportunityId==specialPurchase.Ledger.Reveal(specialPlot)!.OpportunityId,"territory distinct discovery opportunities");
Equal(revealedEast,specialPurchase.Ledger.Reveal(eastPlot)!,"territory later expansion no reroll");
Throws<ArgumentOutOfRangeException>(()=>territory.Check(eastPlot,2,0,-1),"territory negative gems rejected");

// D-11 beneficial-only schedule. Pure deterministic clock before live integration.
Equal(new SettlementEventWindow(0,false,3600,false),SettlementEvents.Inspect(0),"event fresh civilization quiet");
Equal(new SettlementEventWindow(0,false,1,false),SettlementEvents.Inspect(3599),"event pre-boundary quiet");
Equal(new SettlementEventWindow(1,true,120,false),SettlementEvents.Inspect(3600),"event first window begins");
Equal(new SettlementEventWindow(1,true,116,true),SettlementEvents.Inspect(3604),"event first bonus work tick");
Equal(new SettlementEventWindow(1,true,1,true),SettlementEvents.Inspect(3719),"event last bonus work tick");
Equal(new SettlementEventWindow(0,false,3480,false),SettlementEvents.Inspect(3720),"event ends without penalty");
Equal(new SettlementEventWindow(2,true,120,false),SettlementEvents.Inspect(7200),"event second stable ordinal");
Equal(new SettlementEventAdvance(3600,0),SettlementEvents.Advance(0,3600),"event no early bonus");
Equal(new SettlementEventAdvance(3720,24),SettlementEvents.Advance(3600,120),"event bounded bonus opportunities");
Equal(new SettlementEventAdvance(7200,24),SettlementEvents.Advance(0,7200),"event no backlog between windows");
Equal(new SettlementEventAdvance(3604,0),SettlementEvents.Advance(3604,0),"event zero duration");
long eventWitness=0;
for(int second=0;second<10800;second++)
{
    bool bonus=SettlementEvents.Inspect(second).BonusWorkNextSecond;
    var one=SettlementEvents.Advance(second,1);
    Equal((long)second+1,one.ElapsedSeconds,"event clock exact");
    Equal(bonus?1L:0L,one.BonusExtractionWork,"event single tick projection parity");
    eventWitness+=one.BonusExtractionWork;
}
Equal(eventWitness,SettlementEvents.Advance(0,10800).BonusExtractionWork,"event batch matches live clock");
var eventFirst=SettlementEvents.Advance(3500,171);
var eventSecond=SettlementEvents.Advance(eventFirst.ElapsedSeconds,4000);
var eventWhole=SettlementEvents.Advance(3500,4171);
Equal(eventWhole.ElapsedSeconds,eventSecond.ElapsedSeconds,"event split elapsed parity");
Equal(eventWhole.BonusExtractionWork,eventFirst.BonusExtractionWork+eventSecond.BonusExtractionWork,"event split bonus parity");
var hugeEvent=SettlementEvents.Advance(0,long.MaxValue);
Equal(long.MaxValue,hugeEvent.ElapsedSeconds,"event large catchup bounded");
Equal(true,hugeEvent.BonusExtractionWork>=0 && hugeEvent.BonusExtractionWork<long.MaxValue/5,"event large catchup nonnegative");
Throws<OverflowException>(()=>SettlementEvents.Advance(long.MaxValue,1),"event clock overflow rejected");
Throws<ArgumentOutOfRangeException>(()=>SettlementEvents.Inspect(-1),"event negative clock rejected");
Throws<ArgumentOutOfRangeException>(()=>SettlementEvents.Advance(0,-1),"event negative elapsed rejected");

// Real event work, storage caps, migration, restart and offline phase parity.
var eventLive=new SettlementSession();
var eventIdle=eventLive.AdvanceOffline(3600);
Equal(3600L,eventIdle.SkippedIdleSeconds,"event empty settlement skips safely");
Equal(3600L,eventLive.EventElapsedSeconds,"event idle time still advances");
Equal(true,eventLive.EventWindow.Active,"event live window active");
Equal((int)BuildResult.Allowed,(int)eventLive.TryBuild("lumber",new(4,3)),"event paid lumber");
for(int i=0;i<4;i++)eventLive.AdvanceOneSecond();
Equal(4L,eventLive.Inventory.Get("wood").Quantity,"event base first four seconds");
Equal(true,eventLive.EventWindow.BonusWorkNextSecond,"event next tick bonus ready");
string eventDir=Path.Combine(Path.GetTempPath(),"tower-event-"+Guid.NewGuid().ToString("N"));
try
{
    string eventPath=Path.Combine(eventDir,"civilization.json");
    var eventStore=new SettlementSaveStore(eventPath);
    Equal(1L,eventStore.Save(eventLive,DateTimeOffset.UnixEpoch,0),"event partial window durable save");
    var eventOffline=eventStore.Load()!.Session;
    Equal(eventLive.Fingerprint(),eventOffline.Fingerprint(),"event partial window exact restore");
    for(int i=0;i<6;i++)eventLive.AdvanceOneSecond();
    eventOffline.AdvanceOffline(6);
    Equal(8L,eventLive.Inventory.Get("wood").Quantity,"event ten seconds yield six wood after build");
    Equal(6L,eventLive.BuildingAt(new(4,3))!.LifetimeOutput,"event actual extra extraction output");
    Equal(eventLive.Fingerprint(),eventOffline.Fingerprint(),"event active online offline parity");
    for(int i=0;i<120;i++)eventLive.AdvanceOneSecond();
    var cappedEvent=eventOffline.AdvanceOffline(120);
    Equal(true,cappedEvent.SkippedIdleSeconds>0,"event cap allows idle skipping across expiry");
    Equal(12L,eventLive.Inventory.Get("wood").Quantity,"event storage cap retained");
    Equal(false,eventLive.EventWindow.Active,"event expiration no penalty");
    Equal(eventLive.Fingerprint(),eventOffline.Fingerprint(),"event full storage expiry phase parity");
    Equal(true,eventLive.TryAssignStarterMining(true),"event commander may coexist");
    Equal(true,eventOffline.TryAssignStarterMining(true),"event offline commander may coexist");
    for(int i=0;i<3600;i++)eventLive.AdvanceOneSecond();
    eventOffline.AdvanceOffline(3600);
    Equal(eventLive.Fingerprint(),eventOffline.Fingerprint(),"event commander and bonus skip phase parity");
    Equal(0L,eventLive.Experience+eventLive.Keys+eventLive.Gems,"event no restricted or passive XP");
    var eventMigrated=new SettlementSaveStore(HistoricalSave(eventPath,Path.Combine(eventDir,"legacy16.json"),16)).Load()!.Session;
    Equal(0L,eventMigrated.EventElapsedSeconds,"event schema16 starts fresh clock");
    Equal(4L,eventMigrated.Inventory.Get("wood").Quantity,"event schema16 preserves stock");
    var eventForged=new SettlementSaveStore(HistoricalSave(eventPath,Path.Combine(eventDir,"forged16.json"),16,retainFutureFlags:true));
    Throws<InvalidDataException>(()=>eventForged.Load(),"event historical schema rejects future clock");
}
finally{if(Directory.Exists(eventDir))Directory.Delete(eventDir,true);}
var eventHugeSession=new SettlementSession();
eventHugeSession.AdvanceOffline(long.MaxValue);
Equal(long.MaxValue,eventHugeSession.EventElapsedSeconds,"event huge idle skip safe");
Throws<OverflowException>(()=>eventHugeSession.AdvanceOneSecond(),"event live clock overflow rejected");
Throws<OverflowException>(()=>eventHugeSession.AdvanceOffline(1),"event offline clock overflow rejected");
Equal(long.MaxValue,eventHugeSession.EventElapsedSeconds,"event overflow no clock mutation");

// Preplaced management buildings and provisional starting inventory.
var initialSettlement = new StartingRegion();
foreach (var origin in new[] { StartingRegion.HeadquartersOrigin, StartingRegion.TowerResearchOrigin, StartingRegion.CommandersOrigin })
    for (int dz = 0; dz < 2; dz++)
        for (int dx = 0; dx < 2; dx++)
        {
            var tile = new SettlementTile(origin.X + dx, origin.Z + dz);
            Equal((int)PlacementResult.Occupied, (int)initialSettlement.CheckPlacement(tile, 1, 1), "management footprint occupied");
            Equal(false, initialSettlement.TryClearVegetation(tile), "management footprint protected");
        }
Equal("hq", initialSettlement.ManagementBuildingAt(new(8,8))!, "HQ identity");
Equal("tower-research", initialSettlement.ManagementBuildingAt(new(5,8))!, "research identity");
Equal("commanders", initialSettlement.ManagementBuildingAt(new(11,8))!, "commanders identity");
var startingStock = SettlementInventory.CreateNew();
Equal(15, startingStock.Materials.Count, "starting catalog");
Equal(0L,startingStock.Get("copper-wire").Quantity,"wire starts empty");
Equal(0L,startingStock.Get("iron-plate").Quantity,"plates start empty");
Equal(0L,startingStock.Get("refined-fuel").Quantity,"fuel starts empty");
Equal(0L,startingStock.Get("refined-fuel").Capacity!.Value,"fuel requires liquid storage");
Equal(0L,startingStock.Get("copper-ingot").Quantity,"copper ingot starts empty");
Equal(0L,startingStock.Get("iron-ingot").Quantity,"iron ingot starts empty");
Equal(0L,startingStock.Get("oil").Quantity,"oil starts empty");
Equal(0L,startingStock.Get("oil").Capacity!.Value,"no oil storage before tank");
Equal((int)MaterialCategory.Liquid,(int)startingStock.Get("oil").Category,"distinct liquid category");
Equal(0L,startingStock.Get("coal").Quantity,"coal starts empty");
Equal(0L,startingStock.Get("processed-stone").Quantity,"new crafted resource starts empty");
Equal(4L, startingStock.Get("wood").Quantity, "starting wood");
Equal(2L, startingStock.Get("stone").Quantity, "starting stone");
Equal(0L, startingStock.Get("plank").Quantity, "no starting crafted stock");
var rawWarehouse = startingStock.AddWarehouseCapacity(MaterialCategory.Raw, 5);
Equal(17L, rawWarehouse.Get("wood").Capacity!.Value, "raw warehouse adds wood capacity");
Equal(11L, rawWarehouse.Get("iron").Capacity!.Value, "raw warehouse adds iron capacity");
Equal(4L, rawWarehouse.Get("plank").Capacity!.Value, "raw warehouse not crafted capacity");
var craftedWarehouse = rawWarehouse.AddWarehouseCapacity(MaterialCategory.Crafted, 3);
Equal(7L, craftedWarehouse.Get("plank").Capacity!.Value, "crafted warehouse capacity");
Equal(17L, craftedWarehouse.Get("wood").Capacity!.Value, "crafted warehouse not raw capacity");
Equal(0L,craftedWarehouse.Get("oil").Capacity!.Value,"solid storage cannot hold oil");
var liquidWarehouse=craftedWarehouse.AddWarehouseCapacity(MaterialCategory.Liquid,8);
Equal(8L,liquidWarehouse.Get("oil").Capacity!.Value,"liquid storage contributes capacity");
Equal(8L,liquidWarehouse.Get("refined-fuel").Capacity!.Value,"fuel uses same liquid storage category");
Equal(7L,liquidWarehouse.Get("plank").Capacity!.Value,"liquid tank not solid capacity");
var reduced = startingStock.WithCapacity("wood", 1);
Equal(4L, reduced.Get("wood").Quantity, "overcapacity retained");
Equal(true, reduced.TryBatch([], [new("wood", 1)]) is null, "blocked production above capacity");
var consumed = reduced.TryBatch([new("wood", 3)], [])!;
Equal(1L, consumed.Get("wood").Quantity, "overcapacity can consume");
Equal(4L, reduced.Get("wood").Quantity, "immutable inventory");
Equal(true, startingStock.TryBatch([new("wood", 5)], []) is null, "unaffordable rejected");
Equal(true, startingStock.TryBatch([new("wood", 1)], [new("plank", 5)]) is null, "blocked output rejects entire batch");
Equal(4L, startingStock.Get("wood").Quantity, "blocked output preserves inputs");
var craft = startingStock.TryBatch([new("wood", 2)], [new("plank", 1)])!;
Equal(2L, craft.Get("wood").Quantity, "crafted input cost");
Equal(1L, craft.Get("plank").Quantity, "crafted output");
Equal(4L, SettlementInventory.CreateNew().Get("wood").Quantity, "independent new civilizations");
Throws<ArgumentException>(() => startingStock.TryBatch([new("wood", 1), new("wood", 1)], []), "duplicate costs rejected");
Throws<ArgumentException>(() => startingStock.TryBatch([], [new("wood", -1)]), "negative output rejected");
Throws<ArgumentException>(() => startingStock.Get("unknown"), "unknown material rejected");
Throws<ArgumentException>(() => startingStock.WithCapacity("wood", -1), "negative capacity rejected");
Throws<OverflowException>(() => startingStock.AddWarehouseCapacity(MaterialCategory.Raw, long.MaxValue), "warehouse overflow rejected");
var expeditionFixture = SettlementInventory.ParseStarting("""{"version":"test-v1","materials":[{"id":"test-expedition","category":"expedition","stock":0,"capacity":null}]}""");
Equal(true, expeditionFixture.Get("test-expedition").Capacity is null, "expedition capacity uncapped");
Throws<InvalidOperationException>(() => expeditionFixture.TryBatch([], [new("test-expedition", 1)]), "ordinary production cannot mint expedition materials");
Throws<ArgumentException>(() => expeditionFixture.WithCapacity("test-expedition", 2), "no expedition capacity override");
Throws<FormatException>(() => SettlementInventory.ParseStarting("""{"version":"test-v1","version":"test-v2","materials":[]}"""), "duplicate manifest field");
Throws<FormatException>(() => SettlementInventory.ParseStarting("""{"version":"test-v1","materials":[{"id":"wood","category":"raw","stock":3,"capacity":2}]}"""), "invalid starting stock");

// Actual starting settlement construction and extraction sequence, not the Python witness.
var playSession = new SettlementSession();
Equal(0, playSession.Buildings.Count, "no free industrial facilities");
Equal(1, playSession.PlayerLevel, "starting player level");
Equal(1, playSession.HeadquartersLevel, "starting HQ level");
Equal((int)BuildResult.InvalidTerrain, (int)playSession.TryBuild("lumber", new(3,3)), "deposit protected");
Equal((int)BuildResult.InvalidTerrain, (int)playSession.TryBuild("lumber", new(-1,3)), "unowned land protected");
Equal((int)BuildResult.InvalidTerrain, (int)playSession.TryBuild("lumber", new(7,7)), "HQ protected");
Equal((int)BuildResult.NoEligibleDeposit, (int)playSession.TryBuild("lumber", new(11,3)), "wrong deposit");
Equal(4L, playSession.Inventory.Get("wood").Quantity, "rejected construction preserves stock");
Equal((int)BuildResult.Allowed, (int)playSession.TryBuild("lumber", new(4,3)), "first lumber facility");
Equal(2L, playSession.Inventory.Get("wood").Quantity, "lumber cost wood");
Equal(1L, playSession.Inventory.Get("stone").Quantity, "lumber cost stone");
Equal((int)BuildResult.Occupied, (int)playSession.TryBuild("lumber", new(4,3)), "duplicate placement rejected");
Equal((int)BuildResult.DepositLimit, (int)playSession.TryBuild("lumber", new(3,4)), "deposit cap");
Equal((int)PlacementResult.Occupied, (int)playSession.CheckPlacement(new(4,2),1,2,false), "footprint overlap");
Equal((int)BuildResult.InsufficientMaterials, (int)playSession.TryBuild("copper-mine", new(4,12)), "unaffordable purchase");
Equal((int)BuildResult.Allowed, (int)playSession.TryBuild("quarry", new(13,3)), "first quarry");
Equal(0L, playSession.Inventory.Get("wood").Quantity, "initial wood spent");
Equal(0L, playSession.Inventory.Get("stone").Quantity, "initial stone spent");
Equal(0L, playSession.AdvanceOneSecond(), "no premature production");
Equal(2L, playSession.AdvanceOneSecond(), "automatic wood and stone");
Equal(1L, playSession.Inventory.Get("wood").Quantity, "wood produced");
for (int i = 0; i < 6; i++) playSession.AdvanceOneSecond();
Equal(4L, playSession.Inventory.Get("wood").Quantity, "foundational production reaches copper and iron costs");
Equal(4L, playSession.Inventory.Get("stone").Quantity, "foundational stone production");
Equal((int)BuildResult.Allowed, (int)playSession.TryBuild("copper-mine", new(4,12)), "copper facility reachable");
Equal((int)BuildResult.Allowed, (int)playSession.TryBuild("iron-mine", new(13,12)), "iron facility reachable");
Equal(4, playSession.Buildings.Count, "four independent extraction facilities");
for (int i = 0; i < 4; i++) playSession.AdvanceOneSecond();
Equal(1L, playSession.Inventory.Get("copper").Quantity, "copper produced");
Equal(1L, playSession.Inventory.Get("iron").Quantity, "iron produced");
for (int i = 0; i < 100; i++) playSession.AdvanceOneSecond();
Equal(12L, playSession.Inventory.Get("wood").Quantity, "wood stops at capacity");
Equal(12L, playSession.Inventory.Get("stone").Quantity, "stone stops at capacity");
Equal(6L, playSession.Inventory.Get("copper").Quantity, "copper stops at capacity");
Equal(6L, playSession.Inventory.Get("iron").Quantity, "iron stops at capacity");
Equal(0L, playSession.AdvanceOneSecond(), "no output while full");
Equal(0, new SettlementSession().Buildings.Count, "new civilization independent");
Equal(4L, new SettlementSession().Inventory.Get("wood").Quantity, "new civilization starting entitlement");

// Warehouse lifecycle, stable IDs, atomic relocation and partial refunds.
var managementSession = new SettlementSession();
Equal((int)BuildResult.Allowed, (int)managementSession.TryBuild("lumber", new(4,3)), "management lumber");
Equal((int)BuildResult.Allowed, (int)managementSession.TryBuild("quarry", new(13,3)), "management quarry");
for (int i = 0; i < 24; i++) managementSession.AdvanceOneSecond();
Equal((int)BuildResult.Allowed, (int)managementSession.TryBuild("raw-warehouse", new(6,5)), "raw warehouse build");
Equal(24L, managementSession.Inventory.Get("wood").Capacity!.Value, "raw capacity contribution");
Equal(18L, managementSession.Inventory.Get("iron").Capacity!.Value, "raw capacity all raw");
Equal(4L, managementSession.Inventory.Get("plank").Capacity!.Value, "raw does not affect crafted");
Equal((int)BuildResult.HeadquartersLimit, (int)managementSession.TryBuild("raw-warehouse", new(6,6)), "HQ warehouse cap");
Equal((int)BuildResult.Allowed, (int)managementSession.TryBuild("crafted-warehouse", new(6,6)), "crafted warehouse build");
Equal(12L, managementSession.Inventory.Get("plank").Capacity!.Value, "crafted capacity contribution");
Equal(24L, managementSession.Inventory.Get("wood").Capacity!.Value, "crafted does not affect raw");
var lumberInstance = managementSession.BuildingAt(new(4,3))!;
var rawInstance = managementSession.BuildingAt(new(6,5))!;
var craftedInstance = managementSession.BuildingAt(new(6,6))!;
long originalWood = managementSession.Inventory.Get("wood").Quantity;
Equal(false, managementSession.TryRelocate(new Dictionary<long, SettlementTile> { [lumberInstance.Id] = new(6,4) }), "relocation requires deposit");
Equal(false, managementSession.TryRelocate(new Dictionary<long, SettlementTile> { [rawInstance.Id] = new(7,7) }), "HQ protected from move");
Equal(false, managementSession.TryRelocate(new Dictionary<long, SettlementTile> { [rawInstance.Id] = new(6,6) }), "move collision");
Equal(false, managementSession.TryRelocate(new Dictionary<long, SettlementTile> { [rawInstance.Id] = new(6,4), [craftedInstance.Id] = new(6,4) }), "batch collision atomic");
Equal(rawInstance, managementSession.BuildingAt(new(6,5))!, "invalid batch retains old layout");
Equal(true, managementSession.TryRelocate(new Dictionary<long, SettlementTile> { [rawInstance.Id] = new(6,6), [craftedInstance.Id] = new(6,5) }), "atomic warehouse swap");
Equal(rawInstance.Id, managementSession.BuildingAt(new(6,6))!.Id, "warehouse identity retained");
Equal(true, managementSession.TryRelocate(new Dictionary<long, SettlementTile> { [lumberInstance.Id] = new(3,4) }), "free adjacent relocation");
Equal(lumberInstance.LifetimeOutput, managementSession.BuildingAt(new(3,4))!.LifetimeOutput, "production history retained");
Equal(lumberInstance.ElapsedSeconds, managementSession.BuildingAt(new(3,4))!.ElapsedSeconds, "progress retained");
Equal(originalWood, managementSession.Inventory.Get("wood").Quantity, "relocation free");
for (int i = 0; i < 80; i++) managementSession.AdvanceOneSecond();
Equal(24L, managementSession.Inventory.Get("wood").Quantity, "warehouse expands actual production");
Equal(true, managementSession.TryDemolish(rawInstance.Id), "demolish warehouse");
Equal(12L, managementSession.Inventory.Get("wood").Capacity!.Value, "warehouse capacity removed");
Equal(26L, managementSession.Inventory.Get("wood").Quantity, "overcap holdings and refund retained");
Equal(12L, managementSession.Inventory.Get("plank").Capacity!.Value, "crafted warehouse retained");
Equal(false, managementSession.TryDemolish(rawInstance.Id), "duplicate refund rejected");
Equal(true, managementSession.TryDemolish(lumberInstance.Id), "demolish extractor");
Equal(27L, managementSession.Inventory.Get("wood").Quantity, "partial refund only");
Equal((int)BuildResult.Allowed, (int)managementSession.TryBuild("lumber", new(4,3)), "rebuild extractor");
Equal(true, managementSession.BuildingAt(new(4,3))!.Id > craftedInstance.Id, "instance ID never reused");
Equal(25L, managementSession.Inventory.Get("wood").Quantity, "rebuild consumes materials");
Equal(0L, managementSession.BuildingAt(new(4,3))!.LifetimeOutput, "new building has new history");

// Individual upgrade ownership and early-economy protection.
var upgradeSession = new SettlementSession();
Equal((int)BuildResult.StartingAccess, (int)upgradeSession.TryBuild("raw-warehouse", new(6,5)), "starting stock protected from warehouse deadlock");
Equal(4L, upgradeSession.Inventory.Get("wood").Quantity, "rejected early warehouse preserves stock");
Equal((int)BuildResult.Allowed, (int)upgradeSession.TryBuild("lumber", new(4,3)), "foundational lumber");
long upgradedId = upgradeSession.BuildingAt(new(4,3))!.Id;
Equal(false, upgradeSession.TryDemolish(upgradedId), "cannot demolish into starting deadlock");
Equal((int)BuildResult.Allowed, (int)upgradeSession.TryBuild("quarry", new(13,3)), "foundational quarry");
long unchangedId = upgradeSession.BuildingAt(new(13,3))!.Id;
Equal((int)UpgradeResult.InsufficientMaterials, (int)upgradeSession.TryUpgrade(upgradedId), "unaffordable node");
for (int i = 0; i < 12; i++) upgradeSession.AdvanceOneSecond();
Equal((int)UpgradeResult.Allowed, (int)upgradeSession.TryUpgrade(upgradedId), "T1 production node");
Equal(3L, upgradeSession.Inventory.Get("wood").Quantity, "upgrade cost paid");
Equal(4L, upgradeSession.Inventory.Get("stone").Quantity, "upgrade stone cost paid");
Equal(1, upgradeSession.BuildingAt(new(4,3))!.PurchasedNodes, "individual node purchased");
Equal(2, SettlementProgression.DisplayLevel(upgradeSession.BuildingAt(new(4,3))!.PurchasedNodes), "derived level");
Equal(0, upgradeSession.BuildingAt(new(13,3))!.PurchasedNodes, "other instance unchanged");
Equal((int)UpgradeResult.HeadquartersTier, (int)upgradeSession.TryUpgrade(upgradedId), "T2 HQ gate");
Equal((int)UpgradeResult.PlayerLevel, (int)upgradeSession.TryUpgradeHeadquarters(), "HQ cannot exceed player");
Equal(1, upgradeSession.HeadquartersLevel, "HQ not changed automatically");
upgradeSession.AdvanceOneSecond(); upgradeSession.AdvanceOneSecond();
Equal(5L, upgradeSession.Inventory.Get("wood").Quantity, "linear +1 production");
Equal(5L, upgradeSession.Inventory.Get("stone").Quantity, "other production unchanged");
Equal(true, upgradeSession.TryRelocate(new Dictionary<long, SettlementTile> { [upgradedId] = new(3,4) }), "upgrade relocation");
Equal(1, upgradeSession.BuildingAt(new(3,4))!.PurchasedNodes, "node retained on move");
Equal(2L, upgradeSession.DemolitionRefund(upgradedId).Single(a => a.ResourceId == "wood").Quantity, "refund includes paid node");
Equal(1L, upgradeSession.DemolitionRefund(upgradedId).Single(a => a.ResourceId == "stone").Quantity, "refund stone includes paid node");
Equal((int)BuildResult.Allowed, (int)upgradeSession.TryBuild("raw-warehouse", new(6,5)), "warehouse after extraction");
long upgradeWarehouseId = upgradeSession.BuildingAt(new(6,5))!.Id;
for (int i = 0; i < 12; i++) upgradeSession.AdvanceOneSecond();
Equal((int)UpgradeResult.Allowed, (int)upgradeSession.TryUpgrade(upgradeWarehouseId), "warehouse node");
Equal(28L, upgradeSession.Inventory.Get("wood").Capacity!.Value, "warehouse upgrade additive");
Equal(4L, upgradeSession.Inventory.Get("plank").Capacity!.Value, "crafted unaffected");
Equal(true, upgradeSession.TryDemolish(upgradeWarehouseId), "upgraded warehouse removal");
Equal(12L, upgradeSession.Inventory.Get("wood").Capacity!.Value, "remove entire capacity contribution");
Equal(0, upgradeSession.BuildingAt(new(13,3))!.PurchasedNodes, "unrelated upgrade state unchanged");
Equal((int)UpgradeResult.UnknownBuilding, (int)upgradeSession.TryUpgrade(999), "unknown instance rejected");
Equal(1, SettlementProgression.MaximumTier(1), "HQ 1 T1");
Equal(1, SettlementProgression.MaximumTier(10), "HQ 10 T1");
Equal(2, SettlementProgression.MaximumTier(11), "HQ 11 T2");
Equal(3, SettlementProgression.MaximumTier(30), "HQ 30 T3");
Equal(4, SettlementProgression.MaximumTier(31), "HQ 31 T4");
Equal((int)UpgradeResult.Allowed, (int)SettlementProgression.CheckNode(1,11), "T2 allowed at HQ11");
Equal((int)UpgradeResult.Complete, (int)SettlementProgression.CheckNode(2,11), "no duplicate node after branch complete");
Equal((int)UpgradeResult.Allowed, (int)SettlementProgression.CheckHeadquarters(1,2), "HQ allowed when player ahead");
Throws<ArgumentOutOfRangeException>(() => SettlementProgression.CheckHeadquarters(2,1), "invalid HQ above player");

// Real manufacturing loop: initial stock -> extractors -> workshop -> crafted materials.
var factorySession = new SettlementSession();
Equal((int)BuildResult.StartingAccess, (int)factorySession.TryBuild("workshop", new(6,5)), "workshop cannot strand initial extraction");
Equal((int)BuildResult.Allowed, (int)factorySession.TryBuild("lumber", new(4,3)), "factory lumber");
Equal((int)BuildResult.Allowed, (int)factorySession.TryBuild("quarry", new(13,3)), "factory quarry");
for (int i = 0; i < 4; i++) factorySession.AdvanceOneSecond();
Equal((int)BuildResult.Allowed, (int)factorySession.TryBuild("workshop", new(6,5)), "workshop reachable with actual economy");
long workshopId = factorySession.BuildingAt(new(6,5))!.Id;
Equal((int)BuildResult.HeadquartersLimit, (int)factorySession.TryBuild("workshop", new(6,6)), "workshop HQ allowance");
Equal((int)ManufacturingStatus.MissingInputs, (int)factorySession.CheckManufacturing(workshopId), "zero starting inputs");
Equal(0L, factorySession.Inventory.Get("wood").Quantity, "construction cost paid");
factorySession.AdvanceOneSecond();
Equal(0, factorySession.BuildingAt(new(6,5))!.ElapsedSeconds, "missing inputs do not accumulate work");
Equal(0L, factorySession.Inventory.Get("plank").Quantity, "no premature output");
for (int i = 0; i < 100; i++) factorySession.AdvanceOneSecond();
Equal(4L, factorySession.Inventory.Get("plank").Quantity, "first crafted storage fills");
Equal(4L, factorySession.BuildingAt(new(6,5))!.LifetimeOutput, "actual credited crafted quantity");
Equal((int)ManufacturingStatus.OutputFull, (int)factorySession.CheckManufacturing(workshopId), "full output blocks recipe");
Equal(12L, factorySession.Inventory.Get("wood").Quantity, "raw production remains independent");
long factoryWood = factorySession.Inventory.Get("wood").Quantity;
int stoppedWork = factorySession.BuildingAt(new(6,5))!.ElapsedSeconds;
for (int i = 0; i < 12; i++) factorySession.AdvanceOneSecond();
Equal(factoryWood, factorySession.Inventory.Get("wood").Quantity, "blocked output never consumes input");
Equal(stoppedWork, factorySession.BuildingAt(new(6,5))!.ElapsedSeconds, "no blocked work backlog");
Equal((int)BuildResult.Allowed, (int)factorySession.TryBuild("crafted-warehouse", new(6,6)), "crafted storage expansion reachable");
Equal((int)ManufacturingStatus.Ready, (int)factorySession.CheckManufacturing(workshopId), "storage expansion resumes work");
Equal((int)UpgradeResult.Allowed, (int)factorySession.TryUpgrade(workshopId), "workshop upgrade");
Equal(2, SettlementManufacturing.WorkPerSecond(factorySession.BuildingAt(new(6,5))!.PurchasedNodes), "linear manufacturing speed");
long priorPlank = factorySession.Inventory.Get("plank").Quantity;
for (int i = 0; i < 3; i++) factorySession.AdvanceOneSecond();
Equal(priorPlank + 1, factorySession.Inventory.Get("plank").Quantity, "upgraded work completes in three seconds");
var beforeWorkshopMove = factorySession.BuildingAt(new(6,5))!;
Equal(true, factorySession.TryRelocate(new Dictionary<long, SettlementTile> { [workshopId] = new(6,4) }), "workshop relocates without deposit");
Equal(beforeWorkshopMove with { Tile = new(6,4) }, factorySession.BuildingAt(new(6,4))!, "workshop progress preserved");
Equal(true, factorySession.TryDemolish(workshopId), "workshop demolition");
Equal(priorPlank + 1, factorySession.Inventory.Get("plank").Quantity, "demolition preserves manufactured stock");
Equal(false, factorySession.TryDemolish(workshopId), "no repeated refund");
Throws<ArgumentException>(() => factorySession.CheckManufacturing(workshopId), "unknown workshop rejected");
// Compiled recipe registry: proposed art cannot create an entitlement.
var authoredRecipe=SettlementManufacturing.RecipeFor("workshop");
Equal("make-plank",authoredRecipe.Id,"stable workshop recipe ID");
Equal(6,authoredRecipe.Work,"unchanged work requirement");
Equal("plank",authoredRecipe.Output.ResourceId,"unchanged target material");
Equal(1L,authoredRecipe.Output.Quantity,"one output unit per completed batch");
Equal(8,SettlementManufacturing.Recipes.Count,"eight compiled recipes enabled");
var dependencyCatalog=IndustrialDependencies.InspectCatalog();
Equal(14,dependencyCatalog.Count,"industrial dependency all non-expedition materials");
Equal(14,dependencyCatalog.Select(d=>d.MaterialId).Distinct().Count(),"industrial dependency unique materials");
var gearDependency=IndustrialDependencies.Inspect("gears");
Equal("manufacturing-plant",gearDependency.FacilityId,"industrial gears producer");
Equal("make-gears",gearDependency.RecipeId!,"industrial gears recipe");
Equal(40L,gearDependency.RequiredPower,"industrial gears power visible");
Equal(12,gearDependency.Work,"industrial gears authored work");
var plateDependency=gearDependency.Inputs.Single();
Equal("iron-plate",plateDependency.MaterialId,"industrial gears input");
Equal(1L,plateDependency.Quantity,"industrial gear input quantity");
var ingotDependency=plateDependency.Inputs.Single();
Equal("iron-ingot",ingotDependency.MaterialId,"industrial plates input");
Equal("smelter",ingotDependency.FacilityId,"industrial ingot producer");
Equal(2,ingotDependency.Inputs.Count,"industrial smelter multiple inputs");
Equal(2L,ingotDependency.Inputs.Single(i=>i.MaterialId=="iron").Quantity,"industrial iron quantity");
Equal(1L,ingotDependency.Inputs.Single(i=>i.MaterialId=="coal").Quantity,"industrial coal quantity");
Equal("iron-mine",ingotDependency.Inputs.Single(i=>i.MaterialId=="iron").FacilityId,"industrial iron source");
Equal("coal-mine",ingotDependency.Inputs.Single(i=>i.MaterialId=="coal").FacilityId,"industrial coal source");
Equal(0,ingotDependency.Inputs.Sum(i=>i.Inputs.Count),"industrial extraction terminal");
var fuelDependency=IndustrialDependencies.Inspect("refined-fuel");
Equal("oil-pump",fuelDependency.Inputs.Single().FacilityId,"industrial fuel source");
Equal(2L,fuelDependency.Inputs.Single().Quantity,"industrial fuel raw input");
Throws<ArgumentException>(()=>IndustrialDependencies.Inspect("gold"),"industrial no gold source");
Throws<ArgumentException>(()=>IndustrialDependencies.Inspect("missing"),"industrial unknown material");
Throws<ArgumentOutOfRangeException>(()=>IndustrialDependencies.Inspect("wood",0),"industrial positive quantities");
foreach(var def in SettlementSession.Definitions)
    foreach(var cost in def.Costs)
        Equal(true,dependencyCatalog.Any(d=>d.MaterialId==cost.ResourceId),"industrial construction material source "+def.Id);

Equal(true,SettlementManufacturing.FindRecipe("lumber-mill")==null,"proposal art does not activate manufacturing");
Equal(2,SettlementManufacturing.EligibleRecipes("smelter",1).Count,"two eligible smelter recipes");
Equal(true,SettlementManufacturing.FindRecipe("workshop","smelt-iron")==null,"recipe cannot cross facility types");
Equal("refine-fuel",SettlementManufacturing.RecipeFor("oil-refinery").Id,"refinery recipe enabled");
Equal(3,SettlementManufacturing.EligibleRecipes("manufacturing-plant",1).Count,"three factory recipes");
Throws<ArgumentException>(()=>SettlementManufacturing.RecipeFor("lumber-mill"),"unknown recipe rejected");
// Atomic recipe accounting independent of extraction credit.
var recipeStock = SettlementInventory.CreateNew();
var recipeResult = recipeStock.TryBatch(SettlementManufacturing.Inputs, SettlementManufacturing.Outputs)!;
Equal(2L, recipeResult.Get("wood").Quantity, "recipe consumes exact inputs");
Equal(1L, recipeResult.Get("plank").Quantity, "recipe creates exact output");
Equal(4L, recipeStock.Get("wood").Quantity, "recipe input immutable");
Equal((int)ManufacturingStatus.MissingInputs, (int)SettlementManufacturing.CheckMaterials(recipeResult.TryBatch([new("wood",2)],[])!), "input deficiency");
Equal((int)ManufacturingStatus.OutputFull, (int)SettlementManufacturing.CheckMaterials(recipeStock.WithCapacity("plank",0)), "zero output capacity");
Equal((int)SettlementManufacturing.CheckMaterials(recipeStock),(int)SettlementManufacturing.CheckMaterials(recipeStock,authoredRecipe),"descriptor preflight parity");
Equal(recipeResult.Get("plank").Quantity,recipeStock.TryBatch(authoredRecipe.Inputs,authoredRecipe.Outputs)!.Get("plank").Quantity,"descriptor transaction parity");

// Three production modes plus pause: real session, exact quantities and no material loss on replacement.
var modeSession = new SettlementSession();
Equal((int)BuildResult.Allowed, (int)modeSession.TryBuild("lumber", new(4,3)), "mode lumber");
Equal((int)BuildResult.Allowed, (int)modeSession.TryBuild("quarry", new(13,3)), "mode quarry");
for (int i = 0; i < 4; i++) modeSession.AdvanceOneSecond();
Equal((int)BuildResult.Allowed, (int)modeSession.TryBuild("workshop", new(6,5)), "mode workshop");
long modeId = modeSession.BuildingAt(new(6,5))!.Id;
Equal(false, modeSession.TrySetProductionMode(modeId, (ProductionMode)99, 1), "unknown mode rejected");
Equal(false, modeSession.TrySetProductionMode(modeId, ProductionMode.Quantity, 0), "zero quantity rejected");
Equal(false, modeSession.TrySetProductionMode(modeId, ProductionMode.TargetInventory, -1), "negative target rejected");
Equal(false, modeSession.TrySetProductionMode(modeId, ProductionMode.Quantity, SettlementManufacturing.MaximumRequestedUnits + 1), "oversized order rejected");
Equal(false, modeSession.TrySetProductionMode(modeId, ProductionMode.Continuous, 2), "continuous carries no quantity");
Equal(false, modeSession.TrySetProductionMode(999, ProductionMode.Quantity, 2), "unknown building rejected");
Equal(false, modeSession.TrySetProductionMode(modeSession.BuildingAt(new(4,3))!.Id, ProductionMode.Quantity, 2), "extraction cannot accept orders");
Equal(true, modeSession.TrySetProductionMode(modeId, ProductionMode.Quantity, 2), "quantity configured");
for (int i = 0; i < 100; i++) modeSession.AdvanceOneSecond();
Equal(2L, modeSession.Inventory.Get("plank").Quantity, "quantity stops exactly");
Equal(0L, modeSession.BuildingAt(new(6,5))!.OrderUnits, "quantity decremented on credit");
Equal((int)ManufacturingStatus.OrderComplete, (int)modeSession.CheckManufacturing(modeId), "completed order status");
Equal(0, modeSession.BuildingAt(new(6,5))!.ElapsedSeconds, "completed order no leftover work");
Equal(true, modeSession.TrySetProductionMode(modeId, ProductionMode.TargetInventory, 3), "target configured");
for (int i = 0; i < 100; i++) modeSession.AdvanceOneSecond();
Equal(3L, modeSession.Inventory.Get("plank").Quantity, "target stops exactly");
Equal((int)ManufacturingStatus.TargetReached, (int)modeSession.CheckManufacturing(modeId), "target reached status");
Equal(true, modeSession.TrySetProductionMode(modeId, ProductionMode.TargetInventory, 2), "lower target accepted");
Equal((int)ManufacturingStatus.TargetReached, (int)modeSession.CheckManufacturing(modeId), "existing excess retained");
Equal(3L, modeSession.Inventory.Get("plank").Quantity, "lower target never deletes stock");
Equal((int)ManufacturingStatus.Ready, (int)SettlementManufacturing.CheckGoal(ProductionMode.TargetInventory, 3, 2), "target resumes after consumption");
Equal(true, modeSession.TrySetProductionMode(modeId, ProductionMode.Quantity, 3), "second order configured");
modeSession.AdvanceOneSecond();
var partiallyWorked = modeSession.BuildingAt(new(6,5))!;
Equal(1, partiallyWorked.ElapsedSeconds, "unpaid work accrued");
Equal(true, modeSession.TrySetProductionMode(modeId, ProductionMode.Quantity, 3), "identical setting idempotent");
Equal(partiallyWorked, modeSession.BuildingAt(new(6,5))!, "same order retains work");
long beforePauseWood = modeSession.Inventory.Get("wood").Quantity;
Equal(true, modeSession.TrySetProductionMode(modeId, ProductionMode.Paused, 0), "pause order");
Equal(beforePauseWood, modeSession.Inventory.Get("wood").Quantity, "pause consumes no material");
Equal(0, modeSession.BuildingAt(new(6,5))!.ElapsedSeconds, "replacement discards only uncommitted work");
for (int i = 0; i < 20; i++) modeSession.AdvanceOneSecond();
Equal(3L, modeSession.Inventory.Get("plank").Quantity, "paused no output");
Equal((int)ManufacturingStatus.Paused, (int)modeSession.CheckManufacturing(modeId), "paused status");
Equal(true, modeSession.TrySetProductionMode(modeId, ProductionMode.Quantity, 3), "new order after pause");
for (int i = 0; i < 100; i++) modeSession.AdvanceOneSecond();
Equal(4L, modeSession.Inventory.Get("plank").Quantity, "capacity blocks remaining order");
Equal(2L, modeSession.BuildingAt(new(6,5))!.OrderUnits, "blocked order remainder retained");
Equal((int)ManufacturingStatus.OutputFull, (int)modeSession.CheckManufacturing(modeId), "order blocked by storage");
Equal((int)BuildResult.Allowed, (int)modeSession.TryBuild("crafted-warehouse", new(6,6)), "expand capacity during order");
for (int i = 0; i < 100; i++) modeSession.AdvanceOneSecond();
Equal(6L, modeSession.Inventory.Get("plank").Quantity, "remaining order completed after expansion");
Equal(0L, modeSession.BuildingAt(new(6,5))!.OrderUnits, "no duplicate fulfillment");
Equal(true, modeSession.TrySetProductionMode(modeId, ProductionMode.TargetInventory, 9), "new inventory target");
modeSession.AdvanceOneSecond();
var orderBeforeMove = modeSession.BuildingAt(new(6,5))!;
Equal(true, modeSession.TryRelocate(new Dictionary<long, SettlementTile> { [modeId] = new(6,4) }), "order relocation");
Equal(orderBeforeMove with { Tile = new(6,4) }, modeSession.BuildingAt(new(6,4))!, "order and progress retained");
for (int i = 0; i < 100; i++) modeSession.AdvanceOneSecond();
Equal(9L, modeSession.Inventory.Get("plank").Quantity, "target stops after relocation");
Equal(true, modeSession.TrySetProductionMode(modeId, ProductionMode.Continuous, 0), "continuous mode restored");
for (int i = 0; i < 100; i++) modeSession.AdvanceOneSecond();
Equal(12L, modeSession.Inventory.Get("plank").Quantity, "continuous fills expanded storage");
Equal(12L, modeSession.BuildingAt(new(6,4))!.LifetimeOutput, "actual lifetime output");

// Relocation preview uses exactly the commit validator and never mutates state.
var previewMoveSession = new SettlementSession();
Equal((int)BuildResult.Allowed, (int)previewMoveSession.TryBuild("lumber", new(4,3)), "preview lumber");
var previewMoveBuilding = previewMoveSession.BuildingAt(new(4,3))!;
var previewValid = new Dictionary<long, SettlementTile> { [previewMoveBuilding.Id] = new(3,4) };
var previewInvalid = new Dictionary<long, SettlementTile> { [previewMoveBuilding.Id] = new(7,7) };
Equal((int)BuildResult.Allowed,(int)previewMoveSession.InspectRelocationDeposit(previewMoveBuilding.Id,new(3,4)),
    "move frees its own deposit slot");
Equal((int)BuildResult.NoEligibleDeposit,(int)previewMoveSession.InspectRelocationDeposit(previewMoveBuilding.Id,new(8,6)),
    "relocation explains missing deposit on open land");
Equal((int)BuildResult.NoSelection,(int)previewMoveSession.InspectRelocationDeposit(999,new(3,4)),
    "relocation explanation rejects stale facility");
Equal(true, previewMoveSession.CanRelocate(previewValid), "valid relocation preview");
Equal(false, previewMoveSession.CanRelocate(previewInvalid), "invalid relocation preview");
Equal(false, previewMoveSession.CanRelocate(new Dictionary<long, SettlementTile> { [999] = new(3,4) }), "unknown move preview");
Equal(previewMoveBuilding, previewMoveSession.BuildingAt(new(4,3))!, "preview does not move building");
Equal(2L, previewMoveSession.Inventory.Get("wood").Quantity, "preview does not spend materials");
Equal(false, previewMoveSession.TryRelocate(previewInvalid), "invalid preview agrees with commit");
Equal(true, previewMoveSession.TryRelocate(previewValid), "valid preview agrees with commit");
Equal(previewMoveBuilding.Id, previewMoveSession.BuildingAt(new(3,4))!.Id, "commit retains identity");

// Build several actual roads as one transaction; no private saves.
var cashLimited=new SettlementSession();
var five=new[] {new SettlementTile(0,0),new SettlementTile(0,4)};
var cashBefore=cashLimited.Fingerprint();
Equal((int)BuildResult.InsufficientMaterials,(int)cashLimited.PreviewRoadRun(five[0],five[1]).Result,
    "five-cell vertical quote is unaffordable on starting stock");
Equal((int)BuildResult.InsufficientMaterials,(int)cashLimited.TryBuildRoadRun(five[0],five[1]),
    "insufficient vertical run cannot buy a prefix");
Equal(cashBefore,cashLimited.Fingerprint(),"insufficient run changes no tile or resource");
var roadBatch=new SettlementSession();
var rowStart=Enumerable.Range(0,16).SelectMany(z=>Enumerable.Range(0,12).Select(x=>new SettlementTile(x,z)))
    .First(t=>Enumerable.Range(0,3).All(n=>roadBatch.Region.CheckPlacement(new(t.X+n,t.Z),1,1)==PlacementResult.Allowed));
var rowMiddle=new SettlementTile(rowStart.X+1,rowStart.Z);
var rowEnd=new SettlementTile(rowStart.X+2,rowStart.Z);
roadBatch.TryBuild("lumber",new(4,3));
roadBatch.TryBuild("quarry",new(13,3));
roadBatch.AdvanceOffline(60);
Equal((int)BuildResult.Allowed,(int)roadBatch.TryBuildRoad(rowMiddle),"seed one reused road");
var rowBefore=roadBatch.Fingerprint();
var linePlan=roadBatch.PreviewRoadRun(rowStart,rowEnd);
Equal((int)BuildResult.Allowed,(int)linePlan.Result,"straight run crosses reused road");
Equal(2,linePlan.NewTiles.Count,"only new road cells charged");
Equal(2L,linePlan.Cost.Single(c=>c.ResourceId=="wood").Quantity,"aggregate new wood cost");
Equal(rowBefore,roadBatch.Fingerprint(),"run preview does not spend or change roads");
Equal((int)BuildResult.InvalidTerrain,(int)roadBatch.TryBuildRoadRun(rowStart,new(rowEnd.X,rowEnd.Z+1)),"diagonal run is refused");
Equal(false,roadBatch.TryBuildRoadRun(new(0,7),new(15,7))==BuildResult.Allowed,"line may not pass under HQ");
Equal((int)BuildResult.InvalidTerrain,(int)roadBatch.TryBuildRoadRun(new(int.MinValue,0),new(int.MaxValue,0)),"extreme route stays bounded");
Equal(rowBefore,roadBatch.Fingerprint(),"invalid runs are atomic");
long runOpeningWood=roadBatch.Inventory.Get("wood").Quantity;
Equal((int)BuildResult.Allowed,(int)roadBatch.TryBuildRoadRun(rowStart,rowEnd),"build the real run");
Equal(3,roadBatch.Roads.Count,"all three tiles exist");
Equal(runOpeningWood-2,roadBatch.Inventory.Get("wood").Quantity,"reused tile no extra charge");
var roadRunCommitted=roadBatch.Fingerprint();
Equal((int)BuildResult.NoSelection,(int)roadBatch.TryBuildRoadRun(rowEnd,rowStart),"reverse already-built run does not charge");
Equal(roadRunCommitted,roadBatch.Fingerprint(),"already-built run is read-only");
var roadRunSaveDir=Path.Combine(Path.GetTempPath(),"tower-road-run-"+Guid.NewGuid().ToString("N"));
try
{
    var runStore=new SettlementSaveStore(Path.Combine(roadRunSaveDir,"civilization.json"));
    Equal(1L,runStore.Save(roadBatch,DateTimeOffset.UnixEpoch,0),"road run ordinary save");
    Equal(roadRunCommitted,runStore.Load()!.Session.Fingerprint(),"run reload uses unchanged road save format");
}
finally{if(Directory.Exists(roadRunSaveDir))Directory.Delete(roadRunSaveDir,true);}


var turnGeometry=new SettlementSession();
var startTurn=Enumerable.Range(0,15).SelectMany(z=>Enumerable.Range(0,15).Select(x=>new SettlementTile(x,z)))
    .First(t=>new[]{t,new SettlementTile(t.X+1,t.Z),new SettlementTile(t.X,t.Z+1),new SettlementTile(t.X+1,t.Z+1)}
        .All(t=>turnGeometry.Region.CheckPlacement(t,1,1)==PlacementResult.Allowed));
var endTurn=new SettlementTile(startTurn.X+1,startTurn.Z+1);
var rowCorner=new SettlementTile(endTurn.X,startTurn.Z);
var columnCorner=new SettlementTile(startTurn.X,endTurn.Z);
var turnSnapshot=turnGeometry.Fingerprint();
var quoteRow=turnGeometry.PreviewRoadRun(startTurn,endTurn,SettlementSession.RoadRunTurn.RowFirst);
var quoteCol=turnGeometry.PreviewRoadRun(startTurn,endTurn,SettlementSession.RoadRunTurn.ColumnFirst);
Equal(true,quoteRow.Cells.SequenceEqual(new[]{startTurn,rowCorner,endTurn}),"row-first exact corner");
Equal(true,quoteCol.Cells.SequenceEqual(new[]{startTurn,columnCorner,endTurn}),"column-first exact corner");
Equal(turnSnapshot,turnGeometry.Fingerprint(),"both corner quotes are read-only");
Equal((int)BuildResult.InvalidTerrain,(int)turnGeometry.TryBuildRoadRun(startTurn,endTurn),"diagonal still opt-in");
Equal(turnSnapshot,turnGeometry.Fingerprint(),"default diagonal makes no road or debit");
turnGeometry.TryBuild("lumber",new(4,3));
turnGeometry.TryBuild("quarry",new(13,3));
turnGeometry.AdvanceOffline(60);
Equal((int)BuildResult.Allowed,(int)turnGeometry.TryBuildRoad(columnCorner),"reuse existing bend cell");
var cornerCost=turnGeometry.PreviewRoadRun(startTurn,endTurn,SettlementSession.RoadRunTurn.ColumnFirst);
Equal(2,cornerCost.NewTiles.Count,"corner and reuse counted once");
long turnWood=turnGeometry.Inventory.Get("wood").Quantity;
Equal((int)BuildResult.Allowed,(int)turnGeometry.TryBuildRoadRun(startTurn,endTurn,
    SettlementSession.RoadRunTurn.ColumnFirst),"build chosen turn only");
Equal(turnWood-2,turnGeometry.Inventory.Get("wood").Quantity,"two new cells consumed");
Equal(false,turnGeometry.HasRoad(rowCorner),"unselected corner stayed untouched");
Equal(true,turnGeometry.HasRoad(startTurn) && turnGeometry.HasRoad(columnCorner) &&
    turnGeometry.HasRoad(endTurn),"three chosen cells installed");
var obstaclePair=(from x in Enumerable.Range(1,14) from z in Enumerable.Range(1,14)
    from dx in new[]{-1,1} from dz in new[]{-1,1}
    let start=new SettlementTile(x,z) let end=new SettlementTile(x+dx,z+dz)
    let row=new SettlementTile(end.X,start.Z) let col=new SettlementTile(start.X,end.Z)
    where turnGeometry.CheckPlacement(start,1,1,false)==PlacementResult.Allowed &&
        turnGeometry.CheckPlacement(end,1,1,false)==PlacementResult.Allowed &&
        turnGeometry.CheckPlacement(row,1,1,false)==PlacementResult.Occupied && !turnGeometry.HasOrdinaryRoad(row) &&
        turnGeometry.CheckPlacement(col,1,1,false)==PlacementResult.Allowed
    select (start,end,row)).First();
var turnBlocked=turnGeometry.PreviewRoadRun(obstaclePair.start,obstaclePair.end,SettlementSession.RoadRunTurn.RowFirst);
Equal((int)BuildResult.Occupied,(int)turnBlocked.Result,"row-first stops at the occupied corner");
Equal(obstaclePair.row,turnBlocked.BlockedTile!.Value,"quote identifies the actual blocker");
var turnBlockedBefore=turnGeometry.Fingerprint();
Equal((int)BuildResult.Occupied,(int)turnGeometry.TryBuildRoadRun(obstaclePair.start,obstaclePair.end,
    SettlementSession.RoadRunTurn.RowFirst),"blocked corner cannot charge or auto-flip");
Equal(turnBlockedBefore,turnGeometry.Fingerprint(),"nothing changed on the blocked corner");
Equal((int)BuildResult.Allowed,(int)turnGeometry.PreviewRoadRun(obstaclePair.start,obstaclePair.end,
    SettlementSession.RoadRunTurn.ColumnFirst).Result,"manual flip can route around blocker");


// Equal-demand allocation and deterministic rotating remainder.
Equal("3,5", string.Join(",", WholeBatchAllocation.Select([5L,1L,3L], 2, 1)), "equal batch allocation rotates");
Equal("1,3", string.Join(",", WholeBatchAllocation.Select([5L,1L,3L], 2, 5)), "equal batch wrap");
Equal("1,3,5", string.Join(",", WholeBatchAllocation.Select([5L,1L,3L], 10, 0)), "all feasible batches");
Equal(0, WholeBatchAllocation.Select([1L,3L], 0, 0).Count, "no material availability");
Throws<ArgumentException>(() => WholeBatchAllocation.Select([1L,1L], 1, 0), "duplicate demand rejected");
Throws<ArgumentOutOfRangeException>(() => WholeBatchAllocation.Select([1L], -1, 0), "invalid allocation budget");
long allocationCursor = 0;
var allocationCounts = new Dictionary<long,int> { [1] = 0, [2] = 0, [3] = 0 };
for (int i = 0; i < 90; i++)
{
    allocationCursor = WholeBatchAllocation.Select([3L,1L,2L], 1, allocationCursor).Single();
    allocationCounts[allocationCursor]++;
}
Equal(true, allocationCounts.Values.All(x => x == 30), "equal demand fair over time");
 // Isolated competing-recipe planner fixtures, never live production definitions.
var plannerStock=SettlementInventory.CreateNew();
ManufacturingRecipe PlannerRecipe(string id,MaterialAmount[] inputs,string output)=>
    new(id,id,1,Array.AsReadOnly(inputs),new MaterialAmount(output,1),1);
var smallDemand=new ManufacturingBatchDemand(1,PlannerRecipe("test-small",[new("wood",2)],"plank"),ProductionMode.Continuous,0);
var largeDemand=new ManufacturingBatchDemand(2,PlannerRecipe("test-large",[new("wood",3)],"plank"),ProductionMode.Continuous,0);
var separateDemand=new ManufacturingBatchDemand(3,PlannerRecipe("test-separate",[new("stone",1)],"copper"),ProductionMode.Continuous,0);
var competingDemands=new[]{smallDemand,largeDemand,separateDemand};
var firstPlan=ManufacturingBatchPlanner.Plan(plannerStock,competingDemands,0);
Equal("1,3",string.Join(",",firstPlan.SelectedIds),"competing inputs allocate whole batches");
Equal(1L,firstPlan.NextCursor,"unrelated batch does not overwrite scarce-input cursor");
Equal(800000,firstPlan.IdealShares[1],"small demand receives proportional fraction");
Equal(800000,firstPlan.IdealShares[2],"large demand receives same fraction of requested input");
Equal(ProportionalBatchShares.FullShare,firstPlan.IdealShares[3],"independent demand fully funded");
Equal(0,ManufacturingBatchPlanner.Plan(plannerStock,Array.Empty<ManufacturingBatchDemand>(),0).IdealShares.Count,"empty plan has no shares");
var shareConstraints=new Dictionary<long,IReadOnlyDictionary<string,long>>
{
    [1]=new Dictionary<string,long>{{"wood",4},{"iron",4}},
    [2]=new Dictionary<string,long>{{"wood",3}},
    [3]=new Dictionary<string,long>{{"stone",2}}
};
var shareBudgets=new Dictionary<string,long>{{"wood",4},{"iron",1},{"stone",2}};
var bottleneckShares=ProportionalBatchShares.Calculate(shareConstraints,shareBudgets);
Equal(250000,bottleneckShares[1],"iron bottleneck limits coupled recipe");
Equal(ProportionalBatchShares.FullShare,bottleneckShares[2],"unused wood redistributed");
Equal(ProportionalBatchShares.FullShare,bottleneckShares[3],"independent stone receives full share");
var reverseShares=ProportionalBatchShares.Calculate(shareConstraints.Reverse().ToDictionary(x=>x.Key,x=>x.Value),shareBudgets);
Equal(true,bottleneckShares.All(x=>reverseShares[x.Key]==x.Value),"fractional allocation order independent");
var hugeShare=ProportionalBatchShares.Calculate(new Dictionary<long,IReadOnlyDictionary<string,long>>
{
    [1]=new Dictionary<string,long>{{"wood",long.MaxValue}},
    [2]=new Dictionary<string,long>{{"wood",long.MaxValue}}
},new Dictionary<string,long>{{"wood",long.MaxValue}});
Equal(500000,hugeShare[1],"large integer budget no overflow");
Equal(500000,hugeShare[2],"large integer demand no overflow");
var zeroShare=ProportionalBatchShares.Calculate(shareConstraints,new Dictionary<string,long>{{"wood",0},{"iron",1},{"stone",2}});
Equal(0,zeroShare[1],"zero stock freezes constrained demand");
Equal(0,zeroShare[2],"zero stock freezes competing demand");
Equal(ProportionalBatchShares.FullShare,zeroShare[3],"zero stock does not block independent demand");
var thirds=ProportionalBatchShares.Calculate(new Dictionary<long,IReadOnlyDictionary<string,long>>
{
    [1]=new Dictionary<string,long>{{"wood",1}},
    [2]=new Dictionary<string,long>{{"wood",1}},
    [3]=new Dictionary<string,long>{{"wood",1}}
},new Dictionary<string,long>{{"wood",1}});
Equal(333333,thirds[1],"fractional share rounds down");
Equal(999999,thirds.Values.Sum(),"fractional budget not exceeded");
Throws<ArgumentException>(()=>ProportionalBatchShares.Calculate(shareConstraints,new Dictionary<string,long>{{"wood",4}}),"missing budget rejected");
Equal(2L,firstPlan.ProjectedInventory.Get("wood").Quantity,"exact first debit");
Equal(1L,firstPlan.ProjectedInventory.Get("plank").Quantity,"exact first credit");
Equal(1L,firstPlan.ProjectedInventory.Get("copper").Quantity,"independent output proceeds");
Equal(4L,plannerStock.Get("wood").Quantity,"planner leaves input stock immutable");
var secondPlan=ManufacturingBatchPlanner.Plan(plannerStock,competingDemands.Reverse(),firstPlan.NextCursor);
Equal("2,3",string.Join(",",secondPlan.SelectedIds),"remainder rotates independent of enumeration");
Equal(2L,secondPlan.NextCursor,"second contested winner");
Equal(1L,secondPlan.ProjectedInventory.Get("wood").Quantity,"larger recipe exact debit");
var blockedDemand=new ManufacturingBatchDemand(4,PlannerRecipe("test-blocked",[new("wood",3),new("iron",1)],"plank"),ProductionMode.Continuous,0);
var blockedPlan=ManufacturingBatchPlanner.Plan(plannerStock,new[]{blockedDemand,smallDemand},0);
Equal("1",string.Join(",",blockedPlan.SelectedIds),"missing second input does not reserve first");
var downstreamDemand=new ManufacturingBatchDemand(5,PlannerRecipe("test-downstream",[new("copper",1)],"plank"),ProductionMode.Continuous,0);
var chainPlan=ManufacturingBatchPlanner.Plan(plannerStock,new[]{separateDemand,downstreamDemand},0);
Equal("3",string.Join(",",chainPlan.SelectedIds),"new output not consumed in same allocation round");
var fullPlan=ManufacturingBatchPlanner.Plan(plannerStock.WithCapacity("plank",0),competingDemands,0);
Equal("3",string.Join(",",fullPlan.SelectedIds),"full output leaves unrelated production available");
Equal(1,fullPlan.IdealShares.Count,"blocked factories excluded from demand");
var scarceOutput=ManufacturingBatchPlanner.Plan(plannerStock.WithCapacity("plank",1),new[]{smallDemand,smallDemand with {FacilityId=6}},0);
Equal(500000,scarceOutput.IdealShares[1],"output capacity limits proportional share");
Equal(500000,scarceOutput.IdealShares[6],"shared capacity distributed equally");
Equal(1,scarceOutput.SelectedIds.Count,"whole-batch capacity conserved");
 // Fair rounding ledger is a caller-owned, immutable planning result.
var fairCredits=new Dictionary<long,int>();
IReadOnlyDictionary<long,int> carriedCredits=fairCredits;
long fairCursor=0;
var fairWins=new Dictionary<long,int>{{1,0},{2,0},{3,0}};
for(int round=0;round<60;round++)
{
    var fair=ManufacturingBatchPlanner.Plan(plannerStock,competingDemands.Reverse(),fairCursor,
        fairnessCredits:carriedCredits);
    foreach(long winner in fair.SelectedIds)fairWins[winner]++;
    Equal(true,fair.NextFairnessCredits.Values.All(x=>Math.Abs(x)<=ManufacturingBatchPlanner.CreditLimit),"credit bounded");
    carriedCredits=fair.NextFairnessCredits;fairCursor=fair.NextCursor;
}
Equal(30,fairWins[1],"small recipe shares indivisible shortage fairly");
Equal(30,fairWins[2],"large recipe shares indivisible shortage fairly");
Equal(60,fairWins[3],"unrelated production not starved");
Equal(0,fairCredits.Count,"caller credit ledger unchanged");
var creditPriority=ManufacturingBatchPlanner.Plan(plannerStock,competingDemands,0,
    fairnessCredits:new Dictionary<long,int>{{2,700000}});
Equal("3,2",string.Join(",",creditPriority.SelectedIds.OrderByDescending(x=>x)),"carried deficit prioritizes owed batch");
var explicitReserve=ManufacturingBatchPlanner.Plan(plannerStock,competingDemands,0,
    fairnessCredits:new Dictionary<long,int>(),inputReserves:new Dictionary<string,long>{{"wood",2}});
Equal("1,3",string.Join(",",explicitReserve.SelectedIds.OrderBy(x=>x)),"explicit reserve protects foundational materials");
Equal(2L,explicitReserve.ProjectedInventory.Get("wood").Quantity,"reserve stock retained");
Equal(ProportionalBatchShares.FullShare,explicitReserve.IdealShares[1],"unfundable demand excluded before proportional fill");
Equal(false,explicitReserve.IdealShares.ContainsKey(2),"recipe cannot request protected input");
var prunedCredits=ManufacturingBatchPlanner.Plan(plannerStock,new[]{smallDemand with {Mode=ProductionMode.Paused},separateDemand},0,
    fairnessCredits:new Dictionary<long,int>{{1,500000},{2,500000},{3,0}});
Equal(1,prunedCredits.NextFairnessCredits.Count,"paused or removed facility does not hoard fairness credit");
Throws<ArgumentException>(()=>ManufacturingBatchPlanner.Plan(plannerStock,competingDemands,0,
    fairnessCredits:new Dictionary<long,int>{{1,int.MaxValue}}),"invalid credit rejected");
Throws<ArgumentException>(()=>ManufacturingBatchPlanner.Plan(plannerStock,competingDemands,0,
    inputReserves:new Dictionary<string,long>{{"wood",-1}}),"negative reserve rejected");
// Freeing a slot by consuming existing stock may not increase the initial
// output budget of another factory within this allocation round.
var slotStock=plannerStock.TryBatch([], [new("plank",3)])!;
var consumesPlank=new ManufacturingBatchDemand(8,PlannerRecipe("test-consume-plank",[new("plank",1)],"iron"),ProductionMode.Continuous,0);
var slotPlan=ManufacturingBatchPlanner.Plan(slotStock,new[]{consumesPlank,smallDemand,smallDemand with {FacilityId=9}},7);
Equal(2,slotPlan.SelectedIds.Count,"initial output-space budget not enlarged by same-round consumption");
Equal(3L,slotPlan.ProjectedInventory.Get("plank").Quantity,"consume one and produce one within initial space");

var targetPlan=ManufacturingBatchPlanner.Plan(plannerStock,new[]{smallDemand with {Mode=ProductionMode.TargetInventory,Units=1},
    smallDemand with {FacilityId=6,Mode=ProductionMode.TargetInventory,Units=1}},0);
Equal("1",string.Join(",",targetPlan.SelectedIds),"shared inventory target revalidated");
Equal(500000,targetPlan.IdealShares[1],"shared target bounds proportional share");
Equal(500000,targetPlan.IdealShares[6],"shared target equal share");
Equal(1L,targetPlan.NextCursor,"target scarcity advances remainder cursor");
var higherTargetStock=plannerStock.TryBatch([], [new("wood",4)])!;
var nestedTargets=ManufacturingBatchPlanner.Plan(higherTargetStock,new[]{
    smallDemand with {Mode=ProductionMode.TargetInventory,Units=1},
    smallDemand with {FacilityId=6,Mode=ProductionMode.TargetInventory,Units=1},
    smallDemand with {FacilityId=9,Mode=ProductionMode.TargetInventory,Units=2}},0);
Equal(500000,nestedTargets.IdealShares[1],"lower nested target limits allocation");
Equal(500000,nestedTargets.IdealShares[6],"same lower target shares");
Equal(ProportionalBatchShares.FullShare,nestedTargets.IdealShares[9],"higher target receives remaining ideal share");
Equal("1,9",string.Join(",",nestedTargets.SelectedIds),"nested targets preserve distinct ceilings");
var targetOpeningStock=plannerStock.TryBatch([], [new("plank",1)])!;
var targetAfterConsumption=ManufacturingBatchPlanner.Plan(targetOpeningStock,new[]{consumesPlank,
    smallDemand with {Mode=ProductionMode.TargetInventory,Units=2},
    smallDemand with {FacilityId=9,Mode=ProductionMode.TargetInventory,Units=2}},7);
Equal(2,targetAfterConsumption.SelectedIds.Count,"same-round consumption cannot reopen target budget");
Equal(1L,targetAfterConsumption.ProjectedInventory.Get("plank").Quantity,"gross target allocation conserved");
var targetCreditPlan=ManufacturingBatchPlanner.Plan(plannerStock,new[]{
    smallDemand with {Mode=ProductionMode.TargetInventory,Units=1},
    smallDemand with {FacilityId=6,Mode=ProductionMode.TargetInventory,Units=1}},0,
    fairnessCredits:new Dictionary<long,int>());
Equal(-500000,targetCreditPlan.NextFairnessCredits[1],"target winner debits fractional credit");
Equal(500000,targetCreditPlan.NextFairnessCredits[6],"target loser earns fractional credit");
var targetCreditNext=ManufacturingBatchPlanner.Plan(plannerStock,new[]{
    smallDemand with {Mode=ProductionMode.TargetInventory,Units=1},
    smallDemand with {FacilityId=6,Mode=ProductionMode.TargetInventory,Units=1}},targetCreditPlan.NextCursor,
    fairnessCredits:targetCreditPlan.NextFairnessCredits);
Equal("6",string.Join(",",targetCreditNext.SelectedIds),"reopened target prioritizes previously denied facility");
var reservePlan=ManufacturingBatchPlanner.Plan(plannerStock,new[]{smallDemand,largeDemand},0,stock=>stock.Get("wood").Quantity>=3);
Equal(0,reservePlan.SelectedIds.Count,"reserve rejection consumes nothing");
Equal(4L,reservePlan.ProjectedInventory.Get("wood").Quantity,"reserve remains intact");
Throws<ArgumentException>(()=>ManufacturingBatchPlanner.Plan(plannerStock,new[]{smallDemand,smallDemand},0),"duplicate facility demand refused");
var invalidGold=new ManufacturingBatchDemand(7,PlannerRecipe("test-gold",[new("wood",1)],"gold"),ProductionMode.Continuous,0);
Throws<ArgumentException>(()=>ManufacturingBatchPlanner.Plan(plannerStock,new[]{invalidGold},0),"planner refuses expedition currency");

// Integrated settlement replay: real reducers, no injected materials or player levels.
var qcA = new SettlementSession();
var qcB = new SettlementSession();
Equal(qcA.Fingerprint(), qcB.Fingerprint(), "initial settlement reproducibility");
string initialQcFingerprint = qcA.Fingerprint();
Equal((int)BuildResult.StartingAccess, (int)qcA.TryBuild("raw-warehouse", new(6,5)), "QC initial reserve");
Equal(initialQcFingerprint, qcA.Fingerprint(), "rejected purchase leaves all state unchanged");
foreach (var qc in new[] { qcA, qcB })
{
    Equal((int)BuildResult.Allowed, (int)qc.TryBuild("lumber", new(4,3)), "QC lumber");
    Equal((int)BuildResult.Allowed, (int)qc.TryBuild("quarry", new(13,3)), "QC quarry");
    for (int i = 0; i < 8; i++) qc.AdvanceOneSecond();
    Equal((int)BuildResult.Allowed, (int)qc.TryBuild("copper-mine", new(4,12)), "QC copper");
    Equal((int)BuildResult.Allowed, (int)qc.TryBuild("iron-mine", new(13,12)), "QC iron");
    for (int i = 0; i < 12; i++) qc.AdvanceOneSecond();
    Equal((int)BuildResult.Allowed, (int)qc.TryBuild("workshop", new(6,5)), "QC workshop");
    Equal((int)BuildResult.Allowed, (int)qc.TryBuild("crafted-warehouse", new(6,6)), "QC crafted storage");
    long qcWorkshop = qc.BuildingAt(new(6,5))!.Id;
    Equal(true, qc.TrySetProductionMode(qcWorkshop, ProductionMode.Quantity, 7), "QC finite order");
    for (int i = 0; i < 120; i++)
    {
        var prior = qc.Inventory;
        var before = qc.Buildings.ToDictionary(x => x.Id, x => x.LifetimeOutput);
        long credited = qc.AdvanceOneSecond();
        var delta = qc.Buildings.ToDictionary(x => x.TypeId, x => x.LifetimeOutput - before[x.Id]);
        Equal(delta.Values.Sum(), credited, "QC credited totals");
        Equal(prior.Get("wood").Quantity + delta["lumber"] - 2 * delta["workshop"], qc.Inventory.Get("wood").Quantity, "QC wood conservation");
        Equal(prior.Get("stone").Quantity + delta["quarry"], qc.Inventory.Get("stone").Quantity, "QC stone conservation");
        Equal(prior.Get("copper").Quantity + delta["copper-mine"], qc.Inventory.Get("copper").Quantity, "QC copper conservation");
        Equal(prior.Get("iron").Quantity + delta["iron-mine"], qc.Inventory.Get("iron").Quantity, "QC iron conservation");
        Equal(prior.Get("plank").Quantity + delta["workshop"], qc.Inventory.Get("plank").Quantity, "QC plank conservation");
        Equal(true, qc.Inventory.Materials.Values.All(x => x.Quantity >= 0 && (x.Capacity is long limit ? x.Category != MaterialCategory.Expedition && x.Quantity <= limit : x.Category == MaterialCategory.Expedition)), "QC storage invariants");
    }
    Equal(7L, qc.Inventory.Get("plank").Quantity, "QC order exactly fulfilled");
    Equal(6L, qc.Inventory.Get("copper").Quantity, "QC copper available");
    Equal(6L, qc.Inventory.Get("iron").Quantity, "QC iron available");
    Equal(true, qc.TryRelocate(new Dictionary<long, SettlementTile> { [qcWorkshop] = new(6,4) }), "QC relocate");
    Equal((int)UpgradeResult.Allowed, (int)qc.TryUpgrade(qcWorkshop), "QC upgrade");
}
Equal(qcA.Fingerprint(), qcB.Fingerprint(), "integrated replay exact fingerprint");
Equal(false, initialQcFingerprint == qcA.Fingerprint(), "state witness changes with progress");

// M03.01 fixed path, authored waves and deterministic scheduling.
var starterBattle = ExpeditionPlan.Starter;
Equal(11, starterBattle.Encounters.Count, "ten ordinary waves and one final encounter");
Equal(38000, starterBattle.Route.Length, "starter route length");
Equal(new BattlefieldPoint(8000,3000), starterBattle.Route.PositionAt(8000), "path corner exact");
Equal(new BattlefieldPoint(8000,4000), starterBattle.Route.PositionAt(9000), "path second segment");
Equal(new BattlefieldPoint(24000,7000), starterBattle.Route.PositionAt(starterBattle.Route.Length), "path destination");
Throws<ArgumentOutOfRangeException>(() => starterBattle.Route.PositionAt(-1), "negative path distance");
Throws<ArgumentException>(() => new BattlefieldRoute([new(0,0),new(1,1)]), "diagonal rejected");
Throws<ArgumentException>(() => new ExpeditionEncounter(false,[new(2,"scout"),new(1,"scout")]), "unordered spawns rejected");
Throws<ArgumentException>(() => new ExpeditionPlan(starterBattle.Route,starterBattle.Enemies.Values,starterBattle.Encounters.Take(10)), "missing final rejected");
Equal(1, starterBattle.Encounters[10].Spawns.Count(x => starterBattle.Enemies[x.EnemyId].FinalBoss), "one final boss");
Equal(true, starterBattle.Encounters[10].Spawns.Any(x => !starterBattle.Enemies[x.EnemyId].FinalBoss), "final accompanied");
var battle = new ExpeditionRun(starterBattle);
Equal((int)ExpeditionPhase.Preparation, (int)battle.Phase, "manual start default");
Equal(false, battle.Auto, "manual preference default");
Equal(4, battle.WavePreview()["scout"], "first wave preview");
Equal(0L, battle.AdvanceHost(TimeSpan.FromHours(1)), "preparation no combat time");
Equal(true,battle.StartWave(),"start wave");
Equal(false,battle.StartWave(),"no duplicate start");
Equal(1L,battle.AdvanceHost(TimeSpan.FromMilliseconds(100)),"one active tick");
Equal(1,battle.ActiveEnemies.Count,"first spawn");
Equal(450,battle.ActiveEnemies[0].Distance,"movement integer tick");
long firstEnemy = battle.ActiveEnemies[0].Id;
battle.SetSpeed(0);
Equal(0L,battle.AdvanceHost(TimeSpan.FromSeconds(5)),"pause stops simulation");
Equal(false,battle.ApplyDamage(firstEnemy,1),"no attack while paused");
Equal(450,battle.ActiveEnemies[0].Distance,"paused position retained");
battle.SetSpeed(1);
Equal(true,battle.ApplyDamage(firstEnemy,12),"resolve first enemy");
Equal(false,battle.ApplyDamage(firstEnemy,12),"no duplicate enemy resolution");
battle.AdvanceHost(TimeSpan.FromMilliseconds(900));
Equal(0,battle.ActiveEnemies.Count,"spawn gap empty");
Equal((int)ExpeditionPhase.Active,(int)battle.Phase,"gap not wave completion");
Equal(1,battle.Spawned,"next scheduled spawn not yet due");
Equal(2,ExpeditionRun.BreachDamage(6,12,4),"half health breach");
Equal(1,ExpeditionRun.BreachDamage(1,12,4),"living enemy rounded up");
Equal(4,ExpeditionRun.BreachDamage(12,12,4),"full health breach");
var speedOne = new ExpeditionRun(starterBattle);
var speedFour = new ExpeditionRun(starterBattle);
speedOne.StartWave(); speedFour.StartWave(); speedFour.SetSpeed(4);
speedOne.AdvanceHost(TimeSpan.FromSeconds(2)); speedFour.AdvanceHost(TimeSpan.FromMilliseconds(500));
Equal(speedOne.EncounterTick,speedFour.EncounterTick,"speed tick equivalence");
Equal(string.Join(";",speedOne.ActiveEnemies),string.Join(";",speedFour.ActiveEnemies),"speed state equivalence");
var breachRun = new ExpeditionRun(starterBattle,100);
breachRun.StartWave(); breachRun.AdvanceHost(TimeSpan.FromMilliseconds(100));
breachRun.ApplyDamage(breachRun.ActiveEnemies[0].Id,6);
for(int i=0;i<90;i++) breachRun.AdvanceHost(TimeSpan.FromMilliseconds(100));
Equal(98,breachRun.Health,"actual partial-health breach");
var defeatRun = new ExpeditionRun(starterBattle,1);
defeatRun.StartWave(); defeatRun.AdvanceHost(TimeSpan.FromSeconds(10));
Equal((int)ExpeditionPhase.Failed,(int)defeatRun.Phase,"zero HQ health fails");
Equal(0,defeatRun.Health,"health clamped at zero");
var victoryRun = new ExpeditionRun(starterBattle);
victoryRun.SetAuto(true);
victoryRun.StartWave();
for(int i=0;i<5000 && victoryRun.Phase==ExpeditionPhase.Active;i++)
{
    victoryRun.AdvanceHost(TimeSpan.FromMilliseconds(100));
    foreach(var enemy in victoryRun.ActiveEnemies.ToArray()) victoryRun.ApplyDamage(enemy.Id,enemy.Health);
}
Equal((int)ExpeditionPhase.Completed,(int)victoryRun.Phase,"final boss and all accompanying enemies resolved");
Equal(11,victoryRun.CompletedEncounters,"all encounters completed");
Equal(100,victoryRun.Health,"no breach in attack fixture");
Equal(false,victoryRun.StartWave(),"cannot restart completed expedition");
Equal(0L,victoryRun.AdvanceHost(TimeSpan.FromSeconds(10)),"terminal no combat time");
var finalBreach = new ExpeditionRun(starterBattle,1000);
finalBreach.SetAuto(true); finalBreach.StartWave();
for(int i=0;i<10000 && finalBreach.Phase==ExpeditionPhase.Active;i++)
{
    finalBreach.AdvanceHost(TimeSpan.FromMilliseconds(100));
    foreach(var enemy in finalBreach.ActiveEnemies.ToArray())
        if(!starterBattle.Enemies[enemy.TypeId].FinalBoss) finalBreach.ApplyDamage(enemy.Id,enemy.Health);
}
Equal((int)ExpeditionPhase.Failed,(int)finalBreach.Phase,"final breach mandatory failure despite surviving HQ");
Equal(true,finalBreach.Health>0,"final breach cannot be survived as victory");
Equal(10,finalBreach.CompletedEncounters,"final failure leaves prior completions");
var manualRun = new ExpeditionRun(starterBattle);
manualRun.StartWave();
for(int i=0;i<1000 && manualRun.Phase==ExpeditionPhase.Active;i++)
{
    manualRun.AdvanceHost(TimeSpan.FromMilliseconds(100));
    foreach(var enemy in manualRun.ActiveEnemies.ToArray()) manualRun.ApplyDamage(enemy.Id,enemy.Health);
}
Equal((int)ExpeditionPhase.Preparation,(int)manualRun.Phase,"manual waits after wave");
Equal(1,manualRun.EncounterIndex,"next ordinary wave selected");
Equal(1,manualRun.CompletedEncounters,"one completion");
Equal(0L,manualRun.AdvanceHost(TimeSpan.FromMinutes(10)),"waiting cannot start next wave");

// Run-local tower construction: free placement, explicit loadout and refunds.
var placementRun = new ExpeditionRun(ExpeditionPlan.Starter);
string starterTower = BattleTowerCatalog.Starter.Id;
Equal(120,placementRun.Coins,"preview starting coins");
Equal((int)TowerPlacementResult.UnknownTower,(int)placementRun.TryPlaceTower("unknown",new(3000,6000)),"unknown tower rejected");
var emptyLoadoutRun = new ExpeditionRun(ExpeditionPlan.Starter,selectedLoadout: Array.Empty<string>());
Equal((int)TowerPlacementResult.NotInLoadout,(int)emptyLoadoutRun.TryPlaceTower(starterTower,new(3000,6000)),"loadout required");
Equal((int)TowerPlacementResult.OutsideMap,(int)placementRun.CheckPlacement(starterTower,new(100,6000)),"footprint bounds");
Equal((int)TowerPlacementResult.PathOrObstacle,(int)placementRun.CheckPlacement(starterTower,new(3000,3000)),"path center blocked");
Equal((int)TowerPlacementResult.PathOrObstacle,(int)placementRun.CheckPlacement(starterTower,new(8000,9000)),"vertical path blocked");
Equal((int)TowerPlacementResult.PathOrObstacle,(int)placementRun.CheckPlacement(starterTower,new(23000,8100)),"HQ footprint blocked");
Equal(120,placementRun.Coins,"preview never spends");
Equal((int)TowerPlacementResult.Allowed,(int)placementRun.TryPlaceTower(starterTower,new(3217,6003)),"free placement");
Equal(90,placementRun.Coins,"exact construction cost");
long placedId = placementRun.Towers.Single().Id;
Equal(new BattlefieldPoint(3217,6003),placementRun.Towers.Single().Position,"no forced snap");
Equal(placedId,placementRun.TowerAt(new(3217,6003))!.Id,"physical selection");
Equal((int)TowerPlacementResult.Occupied,(int)placementRun.TryPlaceTower(starterTower,new(3500,6000)),"overlapping footprint rejected");
Equal(90,placementRun.Coins,"invalid placement no debit");
Equal(new BattlefieldPoint(3000,7000),BattleTowerCatalog.Snap(new(3217,6500)),"optional snap");
placementRun.StartWave(); placementRun.SetSpeed(0);
Equal((int)TowerPlacementResult.Allowed,(int)placementRun.TryPlaceTower(starterTower,new(5000,6000)),"paused construction");
Equal(0,placementRun.EncounterTick,"paused construction no tick");
Equal(true,placementRun.TrySellTower(placedId),"paused sale allowed");
Equal(75,placementRun.Coins,"floor fifty percent refund");
Equal(false,placementRun.TrySellTower(placedId),"duplicate sale rejected");
Equal((int)TowerPlacementResult.Allowed,(int)placementRun.TryPlaceTower(starterTower,new(3217,6003)),"rebuild at sold location");
Equal(true,placementRun.TowerAt(new(3217,6003))!.Id>placedId,"stable nonreused tower id");
Equal((int)TowerPlacementResult.Allowed,(int)placementRun.TryPlaceTower(starterTower,new(3000,9000)),"third affordable tower");
Equal((int)TowerPlacementResult.InsufficientCoins,(int)placementRun.TryPlaceTower(starterTower,new(5000,9000)),"unaffordable placement");
Equal(15,placementRun.Coins,"no negative balance");
Equal(3,placementRun.Towers.Count,"quantity limited only by funds and space");
var placementTerminal = new ExpeditionRun(ExpeditionPlan.Starter,1);
placementTerminal.TryPlaceTower(starterTower,new(3000,6000)); placementTerminal.StartWave();
placementTerminal.AdvanceHost(TimeSpan.FromSeconds(15));
Equal((int)TowerPlacementResult.RunEnded,(int)placementTerminal.TryPlaceTower(starterTower,new(5000,6000)),"terminal construction prohibited");
Equal(false,placementTerminal.TrySellTower(placementTerminal.Towers.Single().Id),"terminal sale prohibited");
Equal(120,new ExpeditionRun(ExpeditionPlan.Starter).Coins,"fresh run-local coins");

// Exhaustive specialization states and next transitions.
int validTierVectors = 0;
for(int aTier=0;aTier<=5;aTier++)
for(int bTier=0;bTier<=5;bTier++)
for(int cTier=0;cTier<=5;cTier++)
{
    var tiers = new TowerTiers(aTier,bTier,cTier);
    int[] levels = [aTier,bTier,cTier];
    bool valid = levels.Count(x=>x>0)<=2 && levels.Count(x=>x>2)<=1;
    Equal(valid,tiers.IsValidDeployment,"5-2-0 state enumeration");
    if(!valid) continue;
    validTierVectors++;
    for(int branch=0;branch<3;branch++)
    {
        int[] next=(int[])levels.Clone();
        next[branch]++;
        var expected=next[branch]>5?TowerUpgradeResult.MaximumTier:
            next.Count(x=>x>0)>2||next.Count(x=>x>2)>1?TowerUpgradeResult.CrossPathLimit:TowerUpgradeResult.Allowed;
        Equal((int)expected,(int)TowerSpecialization.Check(tiers,new(5,5,5),branch),"5-2-0 transition enumeration");
    }
}
Equal(64,validTierVectors,"valid deployment vector count");
Equal(true,new TowerTiers(5,5,5).IsValidUnlock,"all permanent branches may unlock");
Equal(false,new TowerTiers(5,5,5).IsValidDeployment,"all permanent tiers not one deployment");
var lockedTierRun=new ExpeditionRun(ExpeditionPlan.Starter);
lockedTierRun.TryPlaceTower(starterTower,new(3000,6000));
Equal((int)TowerUpgradeResult.NotUnlocked,(int)lockedTierRun.TryUpgradeTower(1,0),"missing snapshot fails closed");
Equal(90,lockedTierRun.Coins,"locked upgrade no debit");
var tierSnapshot=new Dictionary<string,TowerTiers>{[starterTower]=new(1,0,2)};
var limitedTierRun=new ExpeditionRun(ExpeditionPlan.Starter,permanentTierSnapshot:tierSnapshot);
tierSnapshot[starterTower]=new(5,5,5);
limitedTierRun.TryPlaceTower(starterTower,new(3000,6000));
Equal(new TowerTiers(1,0,2),limitedTierRun.UnlockedTiers(starterTower),"eligibility snapshot defensive copy");
Equal((int)TowerUpgradeResult.Allowed,(int)limitedTierRun.TryUpgradeTower(1,0),"first unlocked tier");
Equal((int)TowerUpgradeResult.NotUnlocked,(int)limitedTierRun.TryUpgradeTower(1,0),"independent tower eligibility");
Equal((int)TowerUpgradeResult.NotUnlocked,(int)limitedTierRun.TryUpgradeTower(1,1),"independent branch eligibility");
Equal((int)TowerUpgradeResult.InvalidBranch,(int)limitedTierRun.TryUpgradeTower(1,3),"unknown branch rejected");
Equal((int)TowerUpgradeResult.UnknownTower,(int)limitedTierRun.TryUpgradeTower(999,0),"unknown instance rejected");
Equal(85,limitedTierRun.Coins,"only valid upgrade spends");
Throws<ArgumentException>(()=>new ExpeditionRun(ExpeditionPlan.Starter,permanentTierSnapshot:new Dictionary<string,TowerTiers>{[starterTower]=new(6,0,0)}),"invalid eligibility rejected");
var fullTierRun=new ExpeditionRun(ExpeditionPlan.Starter,permanentTierSnapshot:new Dictionary<string,TowerTiers>{[starterTower]=new(5,5,5)});
fullTierRun.TryPlaceTower(starterTower,new(3000,6000));
fullTierRun.StartWave(); fullTierRun.SetSpeed(0);
for(int i=0;i<2;i++) Equal((int)TowerUpgradeResult.Allowed,(int)fullTierRun.TryUpgradeTower(1,1),"secondary purchases");
Equal((int)TowerUpgradeResult.Allowed,(int)fullTierRun.TryUpgradeTower(1,0),"primary purchase");
Equal((int)TowerUpgradeResult.CrossPathLimit,(int)fullTierRun.TryUpgradeTower(1,2),"third branch blocked");
for(int i=1;i<5;i++) Equal((int)TowerUpgradeResult.Allowed,(int)fullTierRun.TryUpgradeTower(1,0),"primary upgrade");
Equal(new TowerTiers(5,2,0),fullTierRun.Towers.Single().Tiers,"maximum legal specialization");
Equal((int)TowerUpgradeResult.CrossPathLimit,(int)fullTierRun.TryUpgradeTower(1,1),"second primary blocked");
Equal((int)TowerUpgradeResult.MaximumTier,(int)fullTierRun.TryUpgradeTower(1,0),"max tier blocked");
Equal(120,fullTierRun.Towers.Single().InvestedCoins,"invested coins includes every upgrade");
Equal(0,fullTierRun.Coins,"full path exact debit");
Equal(0,fullTierRun.EncounterTick,"paused upgrading no simulation");
Equal(true,fullTierRun.TrySellTower(1),"sell upgraded tower");
Equal(60,fullTierRun.Coins,"refund based on actual investment");
Equal((int)TowerPlacementResult.Allowed,(int)fullTierRun.TryPlaceTower(starterTower,new(3000,6000)),"rebuild after upgraded sale");
Equal(default(TowerTiers),fullTierRun.Towers.Single().Tiers,"replacement starts at base");
Equal(30,fullTierRun.Coins,"no profitable upgrade resale");
var costlyTierRun=new ExpeditionRun(ExpeditionPlan.Starter,permanentTierSnapshot:new Dictionary<string,TowerTiers>{[starterTower]=new(5,5,5)});
foreach(var p in new BattlefieldPoint[]{new(3000,6000),new(5000,6000),new(3000,9000),new(5000,9000)}) costlyTierRun.TryPlaceTower(starterTower,p);
Equal((int)TowerUpgradeResult.InsufficientCoins,(int)costlyTierRun.TryUpgradeTower(1,0),"unaffordable tier rejected");
Equal(default(TowerTiers),costlyTierRun.Towers[0].Tiers,"unaffordable upgrade no mutation");
Equal((int)TowerUpgradeResult.RunEnded,(int)placementTerminal.TryUpgradeTower(1,0),"terminal upgrade rejected");

// Preview targeting and actual ordered attacks.
var targetRoute = BattlefieldRoute.Starter;
var targetEnemies = new ExpeditionEnemy[] { new(4,"scout",8,3000), new(2,"guard",20,5000), new(1,"scout",5,1000), new(3,"scout",5,3000), new(5,"guard",24,25000) };
var targetOrigin = new BattlefieldPoint(3000,5000);
Equal(2L,TowerCombat.SelectTarget(targetRoute,targetOrigin,3600,TargetPriority.First,targetEnemies)!.Id,"first eligible");
Equal(1L,TowerCombat.SelectTarget(targetRoute,targetOrigin,3600,TargetPriority.Last,targetEnemies)!.Id,"last eligible");
Equal(2L,TowerCombat.SelectTarget(targetRoute,targetOrigin,3600,TargetPriority.Strongest,targetEnemies)!.Id,"strongest eligible");
Equal(1L,TowerCombat.SelectTarget(targetRoute,targetOrigin,3600,TargetPriority.Weakest,targetEnemies)!.Id,"weakest tie by id");
Equal(3L,TowerCombat.SelectTarget(targetRoute,targetOrigin,3600,TargetPriority.Closest,targetEnemies)!.Id,"closest tie by id");
Equal(true,TowerCombat.SelectTarget(targetRoute,targetOrigin,100,TargetPriority.First,targetEnemies)==null,"out of range");
Equal(new TowerCombatStats(14,6,3600),TowerCombat.Stats(new(5,2,0)),"preview branch effects");
var attackRun = new ExpeditionRun(ExpeditionPlan.Starter, permanentTierSnapshot:new Dictionary<string,TowerTiers>{[starterTower]=new(2,0,0)});
Equal((int)TowerPlacementResult.Allowed,(int)attackRun.TryPlaceTower(starterTower,new(3000,4500)),"attack tower placement");
Equal((int)TargetPriority.First,(int)attackRun.Towers[0].Priority,"default targeting");
Equal(true,attackRun.TrySetTargetPriority(1,TargetPriority.Closest),"target preference changes");
Equal(false,attackRun.TrySetTargetPriority(1,(TargetPriority)99),"invalid priority rejected");
Equal(false,attackRun.TrySetTargetPriority(999,TargetPriority.First),"unknown tower priority rejected");
Equal(90,attackRun.Coins,"no targeting fee");
attackRun.StartWave();
attackRun.AdvanceHost(TimeSpan.FromMilliseconds(100));
Equal(8,attackRun.ActiveEnemies[0].Health,"first actual shot");
Equal(4L,attackRun.Towers[0].DamageDealt,"credited actual damage");
Equal(1,attackRun.RecentShots.Count,"actual shot event");
attackRun.SetSpeed(0);
var pausedAttackTower=attackRun.Towers[0];
attackRun.AdvanceHost(TimeSpan.FromSeconds(10));
Equal(pausedAttackTower,attackRun.Towers[0],"paused cooldown and stats");
Equal(90,attackRun.Coins,"no coins while paused");
Equal((int)TowerUpgradeResult.Allowed,(int)attackRun.TryUpgradeTower(1,0),"damage upgrade for kill fixture");
Equal((int)TowerUpgradeResult.Allowed,(int)attackRun.TryUpgradeTower(1,0),"second damage upgrade for kill fixture");
Equal(true,attackRun.TrySetTargetPriority(1,TargetPriority.First),"focus wounded leading scout");
attackRun.SetSpeed(1);
for(int i=0;i<250&&attackRun.Phase==ExpeditionPhase.Active;i++) attackRun.AdvanceHost(TimeSpan.FromMilliseconds(100));
Equal(true,attackRun.Towers[0].Kills>0,"actual kills");
Equal(attackRun.Towers[0].Kills*2,attackRun.Towers[0].CoinsEarned,"ordinary kill coins");
Equal(75+(int)attackRun.Towers[0].CoinsEarned,attackRun.Coins,"coin conservation");
Equal(0,ExpeditionPlan.Starter.Enemies["final-guardian"].KillCoins,"final boss no kill coins");
var attackSpeed1=new ExpeditionRun(ExpeditionPlan.Starter);
var attackSpeed4=new ExpeditionRun(ExpeditionPlan.Starter);
foreach(var ar in new[]{attackSpeed1,attackSpeed4}) { ar.TryPlaceTower(starterTower,new(3000,4500)); ar.StartWave(); }
attackSpeed4.SetSpeed(4);
attackSpeed1.AdvanceHost(TimeSpan.FromSeconds(4)); attackSpeed4.AdvanceHost(TimeSpan.FromSeconds(1));
Equal(string.Join(";",attackSpeed1.ActiveEnemies),string.Join(";",attackSpeed4.ActiveEnemies),"attack speed equivalence enemies");
Equal(attackSpeed1.Towers[0],attackSpeed4.Towers[0],"attack speed equivalence tower stats");
Equal(attackSpeed1.Coins,attackSpeed4.Coins,"attack speed equivalence coins");

// Actual boss attack fixture: all ordinary kills pay coins, final boss does not.
var rewardFixtureEncounters = Enumerable.Range(0,10)
    .Select(_=>new ExpeditionEncounter(false,[new(0,"fixture-unit")]))
    .Append(new ExpeditionEncounter(true,[new(0,"fixture-unit"),new(1,"fixture-boss")]));
var rewardFixturePlan = new ExpeditionPlan(BattlefieldRoute.Starter,
    [new("fixture-unit",4,100,1,false,2),new("fixture-boss",4,100,1,true,0)],rewardFixtureEncounters);
var rewardFixtureRun = new ExpeditionRun(rewardFixturePlan);
rewardFixtureRun.TryPlaceTower(starterTower,new(2000,4500));
rewardFixtureRun.SetAuto(true); rewardFixtureRun.StartWave();
for(int i=0;i<2000 && rewardFixtureRun.Phase==ExpeditionPhase.Active;i++)
    rewardFixtureRun.AdvanceHost(TimeSpan.FromMilliseconds(100));
Equal((int)ExpeditionPhase.Completed,(int)rewardFixtureRun.Phase,"actual tower final boss victory fixture");
Equal(12L,rewardFixtureRun.Towers[0].Kills,"all fixture units and boss killed");
Equal(22L,rewardFixtureRun.Towers[0].CoinsEarned,"no final boss coins in actual attack");
Equal(112,rewardFixtureRun.Coins,"exact full-run kill coin conservation");

// Physical defense policies and integrated combat against shielded regenerative units.
Equal(new PhysicalHit(0,3),EnemyDefense.ResolvePhysical(4,1,24,6),"armor then shield");
Equal(new PhysicalHit(2,1),EnemyDefense.ResolvePhysical(4,1,24,1),"shield overflow reaches health");
Equal(new PhysicalHit(1,0),EnemyDefense.ResolvePhysical(2,20,24,0),"minimum one physical damage");
Equal(new PhysicalHit(2,0),EnemyDefense.ResolvePhysical(100,0,2,0),"no overkill credit");
var defenseDefinition=new ExpeditionEnemyDefinition("defense-fixture",12,100,4,false,2,1,5,2);
var injuredFixture=new ExpeditionEnemy(1,"defense-fixture",7,0,2);
for(int i=0;i<9;i++) injuredFixture=EnemyDefense.Regenerate(injuredFixture,defenseDefinition);
Equal(7,injuredFixture.Health,"regen not early");
injuredFixture=EnemyDefense.Regenerate(injuredFixture,defenseDefinition);
Equal(9,injuredFixture.Health,"regen after ten active ticks");
Equal(2,injuredFixture.Shield,"regen never restores shields");
for(int i=0;i<100;i++) injuredFixture=EnemyDefense.Regenerate(injuredFixture,defenseDefinition);
Equal(12,injuredFixture.Health,"regen capped at maximum health");
var defenseEncounters=Enumerable.Range(0,10).Select(_=>new ExpeditionEncounter(false,[new(0,"defense-fixture")]))
    .Append(new ExpeditionEncounter(true,[new(0,"defense-fixture"),new(1,"defense-boss")]));
var defensePlan=new ExpeditionPlan(BattlefieldRoute.Starter,[defenseDefinition,new("defense-boss",4,100,1,true,0)],defenseEncounters);
var defenseRun=new ExpeditionRun(defensePlan);
defenseRun.TryPlaceTower(starterTower,new(2000,4500));
defenseRun.StartWave();
defenseRun.AdvanceHost(TimeSpan.FromMilliseconds(100));
Equal(12,defenseRun.ActiveEnemies[0].Health,"first hit shields health");
Equal(2,defenseRun.ActiveEnemies[0].Shield,"actual shield depletion");
Equal(3L,defenseRun.Towers[0].DamageDealt,"actual absorbed damage credited");
Equal(0L,defenseRun.Towers[0].Kills,"shield hit not kill");
Equal(90,defenseRun.Coins,"shield hit no coins");
defenseRun.AdvanceHost(TimeSpan.FromMilliseconds(800));
Equal(11,defenseRun.ActiveEnemies[0].Health,"second hit overflow");
Equal(0,defenseRun.ActiveEnemies[0].Shield,"shield exhausted");
defenseRun.SetSpeed(0);
var frozenDefense=defenseRun.ActiveEnemies[0];
defenseRun.AdvanceHost(TimeSpan.FromSeconds(20));
Equal(frozenDefense,defenseRun.ActiveEnemies[0],"paused regeneration and movement");
defenseRun.SetSpeed(1);
defenseRun.AdvanceHost(TimeSpan.FromMilliseconds(100));
Equal(12,defenseRun.ActiveEnemies[0].Health,"active regeneration after damage");
Equal(0,defenseRun.ActiveEnemies[0].Shield,"no shield recharge");
var shieldBreachRun=new ExpeditionRun(defensePlan);
shieldBreachRun.StartWave();
shieldBreachRun.AdvanceHost(TimeSpan.FromSeconds(40));
Equal(96,shieldBreachRun.Health,"breach based on health only despite shield");
Equal(120,shieldBreachRun.Coins,"breach no coins");

// Geometry and three approved movement categories, with independent aerial targeting.
var losSolid=new BattlefieldObstacle(new(3000,4500),500,2200);
Equal(false,BattlefieldGeometry.HasLineOfSight(new(3000,6000),1100,new(3000,3000),550,[losSolid]),"solid blocks ground line");
Equal(true,BattlefieldGeometry.HasLineOfSight(new(1000,6000),1100,new(1000,3000),550,[losSolid]),"clear line");
Equal(true,BattlefieldGeometry.HasLineOfSight(new(3000,6000),3000,new(3000,3000),3050,[losSolid]),"flight above solid");
Equal(false,BattlefieldGeometry.HasLineOfSight(new(3500,6000),1100,new(3500,3000),550,[losSolid]),"touching edge blocks");
Equal(38000,BattlefieldGeometry.TravelLength(BattlefieldRoute.Starter,EnemyMovement.Flying),"normal flight route length");
Equal(24332,BattlefieldGeometry.TravelLength(BattlefieldRoute.Starter,EnemyMovement.AdvancedFlying),"direct flight length");
Equal(new BattlefieldPoint(24000,7000),BattlefieldGeometry.PositionAt(BattlefieldRoute.Starter,EnemyMovement.AdvancedFlying,24332),"direct flight exact destination");
Equal(new BattlefieldPoint(12000,5000),BattlefieldGeometry.PositionAt(BattlefieldRoute.Starter,EnemyMovement.AdvancedFlying,12166),"direct midpoint");
Equal(new BattlefieldPoint(8000,4000),BattlefieldGeometry.PositionAt(BattlefieldRoute.Starter,EnemyMovement.Flying,9000),"normal flight follows path");
var airWaves=Enumerable.Range(0,10).Select(_=>new ExpeditionEncounter(false,[new(0,"flight-normal"),new(0,"flight-advanced")]))
    .Append(new ExpeditionEncounter(true,[new(0,"flight-normal"),new(1,"flight-boss")]));
var airDefs=new ExpeditionEnemyDefinition[]{new("flight-normal",12,450,2,Movement:EnemyMovement.Flying),
    new("flight-advanced",12,200,2,Movement:EnemyMovement.AdvancedFlying),new("flight-boss",4,100,1,true,0)};
var airPlan=new ExpeditionPlan(BattlefieldRoute.Starter,airDefs,airWaves);
var groundOnlyRun=new ExpeditionRun(airPlan);
groundOnlyRun.TryPlaceTower(starterTower,new(2000,4500)); groundOnlyRun.StartWave();
groundOnlyRun.AdvanceHost(TimeSpan.FromMilliseconds(100));
Equal(2,groundOnlyRun.ActiveEnemies.Count,"two flying categories spawned");
Equal(0L,groundOnlyRun.Towers[0].DamageDealt,"ground tower cannot attack air");
Equal(450,groundOnlyRun.ActiveEnemies[0].Distance,"normal flying movement");
Equal(200,groundOnlyRun.ActiveEnemies[1].Distance,"advanced flying slower fixture");
var dualRun=new ExpeditionRun(airPlan,selectedLoadout:[BattleTowerCatalog.DualPurpose.Id]);
Equal((int)TowerPlacementResult.Allowed,(int)dualRun.TryPlaceTower(BattleTowerCatalog.DualPurpose.Id,new(2000,4500)),"dual placement");
dualRun.StartWave(); dualRun.AdvanceHost(TimeSpan.FromMilliseconds(100));
Equal(4L,dualRun.Towers[0].DamageDealt,"dual targets both flying categories");
Equal(2L,dualRun.RecentShots[0].EnemyId,"first uses actual remaining route distance");
Equal(3050,dualRun.RecentShots[0].TargetHeight,"aerial shot elevation");
var onlyNormal=new ExpeditionEnemy(1,"flight-normal",12,450);
var onlyAdvanced=new ExpeditionEnemy(2,"flight-advanced",12,200);
Equal(1L,TowerCombat.SelectTarget(airPlan.Route,new(2000,4500),3600,TargetPriority.First,[onlyNormal],airPlan,BattleTowerCatalog.DualPurpose)!.Id,"normal air eligible");
Equal(2L,TowerCombat.SelectTarget(airPlan.Route,new(2000,4500),3600,TargetPriority.First,[onlyAdvanced],airPlan,BattleTowerCatalog.DualPurpose)!.Id,"advanced air eligible");
var obstacleWaves=Enumerable.Range(0,10).Select(_=>new ExpeditionEncounter(false,[new(0,"scout")]))
    .Append(new ExpeditionEncounter(true,[new(0,"scout"),new(1,"final-guardian")]));
var obstaclePlan=new ExpeditionPlan(BattlefieldRoute.Starter,ExpeditionPlan.Starter.Enemies.Values,obstacleWaves,[new(new(3000,4800),900,2200)]);
var blockedRun=new ExpeditionRun(obstaclePlan);
Equal((int)TowerPlacementResult.PathOrObstacle,(int)blockedRun.CheckPlacement(starterTower,new(3000,4800)),"obstacle placement blocked");
Equal((int)TowerPlacementResult.Allowed,(int)blockedRun.TryPlaceTower(starterTower,new(3000,6300)),"obstacle fixture tower actually placed"); blockedRun.StartWave();
blockedRun.AdvanceHost(TimeSpan.FromMilliseconds(700));
Equal(0L,blockedRun.Towers[0].DamageDealt,"direct attacks blocked in actual tick");
var behindEnemy=new ExpeditionEnemy(1,"scout",12,3000);
Equal(true,TowerCombat.SelectTarget(obstaclePlan.Route,new(3000,6300),3600,TargetPriority.First,[behindEnemy],obstaclePlan,BattleTowerCatalog.Starter)==null,"blocked eligible enemy excluded");
Equal(1L,TowerCombat.SelectTarget(obstaclePlan.Route,new(3000,6300),3600,TargetPriority.First,[behindEnemy],obstaclePlan,BattleTowerCatalog.Starter with {Indirect=true})!.Id,"indirect bypass seam");
Throws<ArgumentException>(()=>new ExpeditionPlan(BattlefieldRoute.Starter,ExpeditionPlan.Starter.Enemies.Values,obstacleWaves,[new(new(3000,3000),500,2000)]),"obstacle on path rejected");

// M06.02 indirect-fire candidate: actual paid shots, not just target-selection
// seam. It can bypass terrain for attacks, never for placement or air targeting.
var mortarDef=BattleTowerCatalog.MortarPreview;
Equal(mortarDef,BattleTowerCatalog.Find(mortarDef.Id)!,"mortar catalog identity");
Equal(new TowerCombatStats(10,12,4800),TowerCombat.Stats(default,towerTypeId:mortarDef.Id),"mortar candidate stats");
Equal((int)TowerPlacementResult.NotInLoadout,(int)new ExpeditionRun(obstaclePlan).CheckPlacement(mortarDef.Id,new(3000,6300)),"mortar absent from starter loadout");
var mortarRun=new ExpeditionRun(obstaclePlan,selectedLoadout:new[]{mortarDef.Id},previewRewards:true);
Equal((int)TowerPlacementResult.PathOrObstacle,(int)mortarRun.CheckPlacement(mortarDef.Id,new(3000,4800)),"mortar cannot build on obstacle");
Equal((int)TowerPlacementResult.Allowed,(int)mortarRun.TryPlaceTower(mortarDef.Id,new(3000,6300)),"mortar paid placement");
Equal(120-mortarDef.Cost,mortarRun.Coins,"mortar exact payment");
Equal((int)TowerUpgradeResult.NotUnlocked,(int)mortarRun.CheckTowerUpgrade(mortarRun.Towers[0].Id,0),"mortar no implicit upgrade");
Equal(true,mortarRun.StartWave(),"mortar actual wave start");
Equal(1L,mortarRun.AdvanceHost(TimeSpan.FromMilliseconds(100)),"mortar first shot tick");
Equal(10L,mortarRun.Towers[0].DamageDealt,"mortar hits through obstacle");
Equal(2,mortarRun.ActiveEnemies[0].Health,"mortar exact remaining health");
Equal(12,mortarRun.Towers[0].CooldownTicks,"mortar slower cadence");
Equal(0L,mortarRun.Towers[0].Kills,"mortar no premature kill");
Equal(120-mortarDef.Cost,mortarRun.Coins,"mortar no premature income");
Equal(11L,mortarRun.AdvanceHost(TimeSpan.FromMilliseconds(1100)),"mortar cooldown advances");
Equal(10L,mortarRun.Towers[0].DamageDealt,"mortar cannot shoot before cooldown");
Equal(1L,mortarRun.AdvanceHost(TimeSpan.FromMilliseconds(100)),"mortar second shot tick");
Equal(12L,mortarRun.Towers[0].DamageDealt,"mortar exact attributed damage");
Equal(1L,mortarRun.Towers[0].Kills,"mortar real kill");
Equal(2L,mortarRun.Towers[0].CoinsEarned,"mortar earned coins once");
Equal(120-mortarDef.Cost+2,mortarRun.Coins,"mortar coin conservation");
Equal((int)ExpeditionPhase.Preparation,(int)mortarRun.Phase,"mortar wave completed");
Equal(true,TowerCombat.SelectTarget(obstaclePlan.Route,new(3000,6300),4800,TargetPriority.First,[behindEnemy],obstaclePlan,BattleTowerCatalog.Starter)==null,"direct blocked at same nominal range");
var mortarAirRun=new ExpeditionRun(airPlan,selectedLoadout:new[]{mortarDef.Id});
Equal((int)TowerPlacementResult.Allowed,(int)mortarAirRun.TryPlaceTower(mortarDef.Id,new(2000,4500)),"mortar air fixture placement");
Equal(true,mortarAirRun.StartWave(),"mortar air fixture start");
mortarAirRun.AdvanceHost(TimeSpan.FromMilliseconds(100));
Equal(0L,mortarAirRun.Towers[0].DamageDealt,"mortar cannot target either flying category");
Console.WriteLine("TOWER_M06_MORTAR_INDIRECT_OK");


// Bounded status effects and real tick application.
var statusBase=default(EnemyEffects).Apply(StatusKind.Burn,1,2,30);
Equal(30,statusBase.Burn.RemainingTicks,"burn duration");
Equal(10,statusBase.Burn.PulseTicks,"burn pulse cadence");
var statusTicked=statusBase.Tick();
Equal(statusTicked,statusTicked.Apply(StatusKind.Burn,2,1,100),"weaker burn cannot refresh");
var statusRefreshed=statusTicked.Apply(StatusKind.Burn,2,2,30);
Equal(1L,statusRefreshed.Burn.SourceId,"equal refresh retains attribution");
Equal(9,statusRefreshed.Burn.PulseTicks,"equal refresh preserves cadence");
Equal(30,statusRefreshed.Burn.RemainingTicks,"equal refresh duration");
var statusStrong=statusRefreshed.Apply(StatusKind.Burn,2,3,30);
Equal(2L,statusStrong.Burn.SourceId,"stronger effect replaces source");
Equal(3,statusStrong.Burn.Magnitude,"stronger burn replaces magnitude");
var statusMixed=statusStrong.Apply(StatusKind.Poison,3,2,30).Apply(StatusKind.Slow,4,30,30);
Equal(true,statusMixed.Burn.Active&&statusMixed.Poison.Active&&statusMixed.Slow.Active,"separate types coexist");
Equal(70,statusMixed.Movement(100),"slow movement");
Equal(1,statusMixed.Movement(1),"never immobilized");
Throws<ArgumentOutOfRangeException>(()=>statusMixed.Apply(StatusKind.Slow,1,51,30),"slow cap");
for(int i=0;i<30;i++) statusMixed=statusMixed.Tick();
Equal(default(EnemyEffects),statusMixed,"all effects expire exactly");
Equal(100,statusMixed.Movement(100),"speed restored");
var effectWaves=Enumerable.Range(0,10).Select(_=>new ExpeditionEncounter(false,[new(0,"effect-unit")]))
    .Append(new ExpeditionEncounter(true,[new(0,"effect-unit"),new(1,"effect-boss")]));
var effectPlan=new ExpeditionPlan(BattlefieldRoute.Starter,[new("effect-unit",12,100,2),new("effect-boss",4,100,1,true,0)],effectWaves);
var burnId=BattleTowerCatalog.BurnPreview.Id;
var statusRun=new ExpeditionRun(effectPlan,selectedLoadout:[burnId]);
Equal((int)TowerPlacementResult.Allowed,(int)statusRun.TryPlaceTower(burnId,new(2000,4500)),"burn tower fixture placed");
statusRun.StartWave(); statusRun.AdvanceHost(TimeSpan.FromMilliseconds(100));
Equal(8,statusRun.ActiveEnemies[0].Health,"burn direct hit");
Equal(true,statusRun.ActiveEnemies[0].Effects.Burn.Active,"actual burn applied");
statusRun.SetSpeed(0);
var frozenStatus=statusRun.ActiveEnemies[0];
statusRun.AdvanceHost(TimeSpan.FromSeconds(5));
Equal(frozenStatus,statusRun.ActiveEnemies[0],"paused status duration");
statusRun.SetSpeed(1); statusRun.AdvanceHost(TimeSpan.FromSeconds(1));
Equal(2,statusRun.ActiveEnemies[0].Health,"burn pulse and second attack");
Equal(10L,statusRun.Towers[0].DamageDealt,"pulse attributed to source");
statusRun.AdvanceHost(TimeSpan.FromMilliseconds(600));
Equal(1L,statusRun.Towers[0].Kills,"actual status tower kill");
Equal(92,statusRun.Coins,"one kill reward only");
var slowId=BattleTowerCatalog.SlowPreview.Id;
var slowRun=new ExpeditionRun(effectPlan,selectedLoadout:[slowId]);
Equal((int)TowerPlacementResult.Allowed,(int)slowRun.TryPlaceTower(slowId,new(2000,4500)),"slow fixture placed");
slowRun.StartWave(); slowRun.AdvanceHost(TimeSpan.FromMilliseconds(100));
slowRun.AdvanceHost(TimeSpan.FromMilliseconds(100));
Equal(170,slowRun.ActiveEnemies[0].Distance,"actual slow on following movement");
var poisonId=BattleTowerCatalog.PoisonPreview.Id;
var poisonRun=new ExpeditionRun(effectPlan,selectedLoadout:[poisonId]);
Equal((int)TowerPlacementResult.Allowed,(int)poisonRun.TryPlaceTower(poisonId,new(2000,4500)),"poison fixture placed");
poisonRun.StartWave(); poisonRun.AdvanceHost(TimeSpan.FromMilliseconds(100));
Equal(true,poisonRun.ActiveEnemies[0].Effects.Poison.Active,"actual poison applied");
Equal(false,poisonRun.ActiveEnemies[0].Effects.Burn.Active,"poison separate from burn");

// M03.03 consolidated combat QC. Keep fixtures isolated from permanent content.
ExpeditionPlan QcEffectPlan(int health, int armor, int shield, int reward)
{
    var waves=Enumerable.Range(0,10).Select(_=>new ExpeditionEncounter(false,[new(0,"qc-unit")]))
        .Append(new ExpeditionEncounter(true,[new(0,"qc-unit"),new(1,"qc-boss")]));
    return new ExpeditionPlan(BattlefieldRoute.Starter,
        [new("qc-unit",health,100,2,KillCoins:reward,Armor:armor,Shield:shield),
         new("qc-boss",4,100,1,true,0)],waves);
}
int qcSafeReward=(int.MaxValue-BattleTowerCatalog.PreviewStartingCoins)/11;
Equal(11,QcEffectPlan(3,0,0,qcSafeReward).Encounters.Count,"QC bounded authored coin budget accepted");
Throws<ArgumentException>(()=>QcEffectPlan(3,0,0,qcSafeReward+1),"QC overflowing authored coin budget rejected");
var qcLive=new ExpeditionRun(QcEffectPlan(3,3,0,7),selectedLoadout:[burnId]);
Equal((int)TowerPlacementResult.Allowed,(int)qcLive.TryPlaceTower(burnId,new(2000,4500)),"QC live burn placement");
qcLive.StartWave();
qcLive.AdvanceHost(TimeSpan.FromMilliseconds(1000));
Equal(1,qcLive.ActiveEnemies.Single().Health,"QC live target survives two armored shots");
Equal(2L,qcLive.Towers.Single().DamageDealt,"QC pre-pulse actual damage");
qcLive.AdvanceHost(TimeSpan.FromMilliseconds(100));
Equal(0,qcLive.ActiveEnemies.Count,"QC pulse alone defeats target");
Equal(0,qcLive.RecentShots.Count,"QC no direct attack on pulse kill tick");
Equal(3L,qcLive.Towers.Single().DamageDealt,"QC pulse credits actual remaining health only");
Equal(1L,qcLive.Towers.Single().Kills,"QC pulse kill attributed");
Equal(7L,qcLive.Towers.Single().CoinsEarned,"QC pulse reward attributed");
Equal(97,qcLive.Coins,"QC live pulse coin conservation");

var qcSold=new ExpeditionRun(QcEffectPlan(3,3,2,7),selectedLoadout:[burnId]);
Equal((int)TowerPlacementResult.Allowed,(int)qcSold.TryPlaceTower(burnId,new(2000,4500)),"QC sold burn placement");
qcSold.StartWave(); qcSold.AdvanceHost(TimeSpan.FromMilliseconds(100));
Equal(1,qcSold.ActiveEnemies.Single().Shield,"QC direct armored hit shield");
Equal(true,qcSold.TrySellTower(qcSold.Towers.Single().Id),"QC sell active effect source");
Equal(105,qcSold.Coins,"QC sale floor refund");
qcSold.AdvanceHost(TimeSpan.FromSeconds(1));
Equal(2,qcSold.ActiveEnemies.Single().Health,"QC sold pulse bypasses armor after shield");
Equal(0,qcSold.ActiveEnemies.Single().Shield,"QC sold pulse shield absorbed");
Equal(105,qcSold.Coins,"QC surviving target grants no coins");
qcSold.AdvanceHost(TimeSpan.FromSeconds(1));
Equal(0,qcSold.ActiveEnemies.Count,"QC sold source pulse kills");
Equal(112,qcSold.Coins,"QC sold source grants exactly one reward");
Equal(0,qcSold.Towers.Count,"QC no resurrection of sold source");
qcSold.AdvanceHost(TimeSpan.FromSeconds(10));
Equal(112,qcSold.Coins,"QC no duplicate reward in preparation");

var qcMixed=new ExpeditionRun(QcEffectPlan(6,3,0,7),selectedLoadout:[burnId,poisonId]);
Equal((int)TowerPlacementResult.Allowed,(int)qcMixed.TryPlaceTower(burnId,new(2000,4500)),"QC mixed burn placement");
Equal((int)TowerPlacementResult.Allowed,(int)qcMixed.TryPlaceTower(poisonId,new(3200,4500)),"QC mixed poison placement");
qcMixed.StartWave(); qcMixed.AdvanceHost(TimeSpan.FromSeconds(1));
Equal(2,qcMixed.ActiveEnemies.Single().Health,"QC simultaneous effects before pulse");
Equal(true,qcMixed.ActiveEnemies.Single().Effects.Burn.Active && qcMixed.ActiveEnemies.Single().Effects.Poison.Active,"QC both effects active");
qcMixed.AdvanceHost(TimeSpan.FromMilliseconds(100));
Equal(0,qcMixed.ActiveEnemies.Count,"QC simultaneous pulses resolve target once");
Equal(1L,qcMixed.Towers[0].Kills,"QC burn resolves before poison");
Equal(0L,qcMixed.Towers[1].Kills,"QC poison cannot kill removed enemy");
Equal(4L,qcMixed.Towers[0].DamageDealt,"QC burn exact damage");
Equal(2L,qcMixed.Towers[1].DamageDealt,"QC poison no overkill credit");
Equal(67,qcMixed.Coins,"QC no double simultaneous reward");

var qcReplayWaves=Enumerable.Range(0,10).Select(_=>new ExpeditionEncounter(false,[new(0,"qc-replay"),new(9,"qc-replay")]))
    .Append(new ExpeditionEncounter(true,[new(0,"qc-replay"),new(9,"qc-replay-boss")]));
var qcReplayPlan=new ExpeditionPlan(BattlefieldRoute.Starter,
    [new("qc-replay",18,80,2,KillCoins:3,Armor:1,Shield:2,RegenerationPerSecond:1),
     new("qc-replay-boss",32,60,10,true,0,Armor:1,Shield:4,RegenerationPerSecond:1)],qcReplayWaves);
ExpeditionRun QcReplayRun()
{
    var run=new ExpeditionRun(qcReplayPlan,selectedLoadout:[burnId,poisonId,slowId],
        permanentTierSnapshot:new Dictionary<string,TowerTiers>{{burnId,new(2,0,0)}});
    Equal((int)TowerPlacementResult.Allowed,(int)run.TryPlaceTower(burnId,new(2000,4500)),"QC replay burn placement");
    Equal((int)TowerPlacementResult.Allowed,(int)run.TryPlaceTower(poisonId,new(3200,4500)),"QC replay poison placement");
    Equal((int)TowerPlacementResult.Allowed,(int)run.TryPlaceTower(slowId,new(4400,4500)),"QC replay slow placement");
    Equal((int)TowerUpgradeResult.Allowed,(int)run.TryUpgradeTower(1,0),"QC replay damage upgrade");
    Equal(true,run.TrySetTargetPriority(2,TargetPriority.Weakest),"QC replay priority");
    run.SetAuto(true); run.StartWave();
    return run;
}
void QcEqualRun(ExpeditionRun a, ExpeditionRun b)
{
    Equal((int)a.Phase,(int)b.Phase,"QC replay phase");
    Equal(a.EncounterIndex,b.EncounterIndex,"QC replay encounter");
    Equal(a.EncounterTick,b.EncounterTick,"QC replay encounter tick");
    Equal(a.Spawned,b.Spawned,"QC replay spawn count");
    Equal(a.CompletedEncounters,b.CompletedEncounters,"QC replay completed encounters");
    Equal(a.Health,b.Health,"QC replay HQ");
    Equal(a.Coins,b.Coins,"QC replay coins");
    Equal(true,a.ActiveEnemies.SequenceEqual(b.ActiveEnemies),"QC replay enemy state including shields/effects");
    Equal(true,a.Towers.SequenceEqual(b.Towers),"QC replay tower state including cooldown/attribution");
}
var qcCoarse=QcReplayRun();
var qcFine=QcReplayRun();
var qcFast=QcReplayRun();
qcFast.SetSpeed(4);
// One simulated second partitioned into 1000ms, 37+...+1ms, or 250ms at 4x.
for(int i=0;i<180;i++)
{
    qcCoarse.AdvanceHost(TimeSpan.FromSeconds(1));
    for(int j=0;j<27;j++) qcFine.AdvanceHost(TimeSpan.FromMilliseconds(37));
    qcFine.AdvanceHost(TimeSpan.FromMilliseconds(1));
    qcFast.AdvanceHost(TimeSpan.FromMilliseconds(250));
    QcEqualRun(qcCoarse,qcFine); QcEqualRun(qcCoarse,qcFast);
    Equal(120-qcCoarse.Towers.Sum(t=>t.InvestedCoins)+qcCoarse.Towers.Sum(t=>(int)t.CoinsEarned),
        qcCoarse.Coins,"QC replay spend and earned coin conservation");
    if(qcCoarse.Phase is ExpeditionPhase.Completed or ExpeditionPhase.Failed) break;
}
Equal((int)ExpeditionPhase.Completed,(int)qcCoarse.Phase,"QC mixed replay completes all encounters");
Equal(11,qcCoarse.CompletedEncounters,"QC replay all eleven encounters");
Equal(100,qcCoarse.Health,"QC replay no breaches");
Equal(22L,qcCoarse.Towers.Sum(t=>t.Kills),"QC replay one kill per enemy");
Equal(63L,qcCoarse.Towers.Sum(t=>t.CoinsEarned),"QC replay ordinary kills only; zero boss coins");
Equal(88,qcCoarse.Coins,"QC replay final run-local balance");
Equal((int)TowerPlacementResult.RunEnded,(int)qcCoarse.TryPlaceTower(burnId,new(6000,4500)),"QC completed run rejects spend");
Equal(false,qcCoarse.TrySellTower(1),"QC completed run rejects refund");
Equal((int)TowerUpgradeResult.RunEnded,(int)qcCoarse.TryUpgradeTower(1,0),"QC completed run rejects upgrade");
Equal(88,qcCoarse.Coins,"QC terminal commands preserve balance");

// M03.04 HQ captured attributes and active-wave-only regeneration.
var hqBase=HeadquartersCombatSnapshot.Capture(1);
Equal(100,hqBase.MaximumHealth,"HQ initial preview health");
Equal(1,hqBase.RegenerationPerSecond,"HQ initial preview regeneration");
var hqAdvanced=HeadquartersCombatSnapshot.Capture(11);
Equal(150,hqAdvanced.MaximumHealth,"HQ level automatically increases health");
Equal(11,hqAdvanced.RegenerationPerSecond,"HQ level automatically increases regeneration");
Equal(0,hqAdvanced.DamageBonusPercent,"HQ level alone grants no global damage");
Equal(0,hqAdvanced.EnemyCoinBonusPercent,"HQ level alone grants no coin bonus");
Equal(50,hqAdvanced.SellRefundPercent,"HQ level alone grants no refund bonus");
var hqTiers=new HeadquartersCombatTiers(1,1,1,1,1,1,1);
var hqBoosted=HeadquartersCombatSnapshot.Capture(1,hqTiers);
Equal(110,hqBoosted.MaximumHealth,"HQ purchased HP");
Equal(2,hqBoosted.RegenerationPerSecond,"HQ purchased regeneration");
Equal(5,hqBoosted.ResourceYieldBonusPercent,"HQ resource bonus captured only");
Equal(55,hqBoosted.SellRefundPercent,"HQ refund tier");
Equal(125,HeadquartersCombatSnapshot.ApplyAdditivePercent(100,10,15),"HQ additive rather than compound");
Equal(5,TowerCombat.Stats(default,hqBoosted).Damage,"HQ actual damage modifier");
Equal(7,TowerCombat.Stats(default,hqBoosted).IntervalTicks,"HQ attack interval rounded up");
Equal(5,hqBoosted.KillCoins(4),"HQ coin bonus");
Equal(0,hqBoosted.KillCoins(0),"HQ never adds coins to zero-reward boss");
Throws<ArgumentOutOfRangeException>(()=>HeadquartersCombatSnapshot.Capture(10,new(2,0,0,0,0,0,0)),"HQ tier two locked before level eleven");
Equal(2,HeadquartersCombatSnapshot.Capture(11,new(2,0,0,0,0,0,0)).Tiers.MaximumHealth,"HQ tier two eligible at level eleven");
Throws<ArgumentOutOfRangeException>(()=>HeadquartersCombatSnapshot.Capture(1,new(0,0,-1,0,0,0,0)),"HQ negative tiers rejected");
Throws<ArgumentException>(()=>new ExpeditionRun(QcEffectPlan(3,0,0,qcSafeReward),headquarters:hqBoosted),"HQ modified coin capacity rejected before play");
var hqSettlement=new SettlementSession();
var hqCaptured=hqSettlement.CaptureCombatHeadquarters();
Equal(1,hqCaptured.HeadquartersLevel,"HQ real settlement capture");
Equal(default(HeadquartersCombatTiers),hqCaptured.Tiers,"HQ no free tiers");
var hqRoute=new BattlefieldRoute([new(0,3000),new(1000,3000)]);
var hqWaves=Enumerable.Range(0,10).Select(_=>new ExpeditionEncounter(false,[new(0,"hq-breach"),new(60,"hq-wait")]))
    .Append(new ExpeditionEncounter(true,[new(0,"hq-breach"),new(1,"hq-boss")]));
var hqPlan=new ExpeditionPlan(hqRoute,[new("hq-breach",1,1000,10),new("hq-wait",1,1000,1),new("hq-boss",1,1000,1,true,0)],hqWaves);
var hqRun=new ExpeditionRun(hqPlan,headquarters:hqBoosted);
Equal(110,hqRun.Health,"HQ begins full");
hqRun.StartWave(); hqRun.AdvanceHost(TimeSpan.FromMilliseconds(100));
Equal(100,hqRun.Health,"HQ breach damages run only");
Equal(0,hqRun.DamageFreeTicks,"HQ breach resets delay");
hqRun.AdvanceHost(TimeSpan.FromSeconds(2));
Equal(100,hqRun.Health,"HQ delay does not heal");
Equal(20,hqRun.DamageFreeTicks,"HQ delay counts active ticks");
hqRun.SetSpeed(0); hqRun.AdvanceHost(TimeSpan.FromHours(1));
Equal(100,hqRun.Health,"HQ paused no regeneration");
hqRun.SetSpeed(4); hqRun.AdvanceHost(TimeSpan.FromMilliseconds(250));
Equal(102,hqRun.Health,"HQ accelerated one second heals one pulse");
hqRun.SetSpeed(1); hqRun.AdvanceHost(TimeSpan.FromSeconds(3));
Equal((int)ExpeditionPhase.Preparation,(int)hqRun.Phase,"HQ wave ends after second breach");
Equal(105,hqRun.Health,"HQ damaging tick suppresses regeneration");
Equal(0,hqRun.DamageFreeTicks,"HQ second breach resets delay");
hqRun.AdvanceHost(TimeSpan.FromHours(1));
Equal(105,hqRun.Health,"HQ preparation does not heal");
Equal(100,hqSettlement.CaptureCombatHeadquarters().MaximumHealth,"HQ combat never damages settlement");
var hqEconomy=new ExpeditionRun(QcEffectPlan(5,0,0,4),headquarters:hqBoosted);
Equal((int)TowerPlacementResult.Allowed,(int)hqEconomy.TryPlaceTower(starterTower,new(2000,4500)),"HQ modifier fixture placement");
hqEconomy.StartWave();hqEconomy.AdvanceHost(TimeSpan.FromMilliseconds(100));
Equal(95,hqEconomy.Coins,"HQ actual boosted kill income");
Equal(5L,hqEconomy.Towers.Single().CoinsEarned,"HQ actual boosted attribution");
Equal(true,hqEconomy.TrySellTower(1),"HQ modifier sale");
Equal(111,hqEconomy.Coins,"HQ floor boosted refund");
var hqLethal=new ExpeditionRun(new ExpeditionPlan(hqRoute,
    [new("hq-breach",1,1000,200),new("hq-wait",1,1000,1),new("hq-boss",1,1000,1,true,0)],hqWaves),headquarters:hqBoosted);
hqLethal.StartWave();hqLethal.AdvanceHost(TimeSpan.FromSeconds(10));
Equal(0,hqLethal.Health,"HQ lethal breach cannot regenerate");
Equal((int)ExpeditionPhase.Failed,(int)hqLethal.Phase,"HQ zero health terminal");

// M03.04 settlement HQ purchase paths: stock and tiers commit atomically.
var paidHq=new SettlementSession();
var paidInitial=paidHq.Fingerprint();
Equal((int)UpgradeResult.StartingAccess,(int)paidHq.TryUpgradeCombat(HeadquartersAttribute.MaximumHealth),"HQ cannot spend protected starter access");
Equal(paidInitial,paidHq.Fingerprint(),"HQ reserve rejection atomic");
Equal((int)UpgradeResult.UnknownAttribute,(int)paidHq.TryUpgradeCombat((HeadquartersAttribute)999),"HQ unknown attribute rejected");
Equal(paidInitial,paidHq.Fingerprint(),"HQ unknown rejection atomic");
Equal((int)BuildResult.Allowed,(int)paidHq.TryBuild("lumber",new(4,3)),"HQ test builds wood production");
Equal((int)BuildResult.Allowed,(int)paidHq.TryBuild("quarry",new(13,3)),"HQ test builds stone production");
Equal((int)UpgradeResult.InsufficientMaterials,(int)paidHq.CheckCombatUpgrade(HeadquartersAttribute.MaximumHealth),"HQ cannot buy with inadequate materials");
for(int i=0;i<30;i++) paidHq.AdvanceOneSecond();
var oldHqSnapshot=paidHq.CaptureCombatHeadquarters();
long paidWood=paidHq.Inventory.Get("wood").Quantity,paidStone=paidHq.Inventory.Get("stone").Quantity;
Equal((int)UpgradeResult.Allowed,(int)paidHq.TryUpgradeCombat(HeadquartersAttribute.MaximumHealth),"HQ paid health tier");
Equal(paidWood-3,paidHq.Inventory.Get("wood").Quantity,"HQ exact wood debit");
Equal(paidStone-2,paidHq.Inventory.Get("stone").Quantity,"HQ exact stone debit");
Equal(1,paidHq.CombatTiers.MaximumHealth,"HQ paid independent tier");
Equal(0,paidHq.CombatTiers.Regeneration,"HQ no unrelated tier");
Equal(100,oldHqSnapshot.MaximumHealth,"HQ old captured snapshot immutable");
Equal(110,paidHq.CaptureCombatHeadquarters().MaximumHealth,"HQ next run captures paid health");
var afterPaidHq=paidHq.Fingerprint();
Equal((int)UpgradeResult.HeadquartersTier,(int)paidHq.TryUpgradeCombat(HeadquartersAttribute.MaximumHealth),"HQ repeated purchase obeys HQ band");
Equal(afterPaidHq,paidHq.Fingerprint(),"HQ tier rejection atomic");
Equal((int)UpgradeResult.Allowed,(int)paidHq.TryUpgradeCombat(HeadquartersAttribute.EnemyCoins),"HQ second independent purchase at same price");
Equal(1,paidHq.CombatTiers.EnemyCoins,"HQ independent coin tier");
Equal(paidWood-6,paidHq.Inventory.Get("wood").Quantity,"HQ independent cost curve");
Equal(25,paidHq.CaptureCombatHeadquarters().EnemyCoinBonusPercent,"HQ paid coin boost");
Equal(4,HeadquartersCombatProgression.Cost(HeadquartersAttribute.MaximumHealth,2)!.Count,"HQ higher recipe includes crafted and mined materials");
Equal((int)UpgradeResult.Allowed,(int)HeadquartersCombatProgression.CheckTier(new(1,0,0,0,0,0,0),11,HeadquartersAttribute.MaximumHealth),"HQ level eleven permits next paid tier");
Equal((int)UpgradeResult.RecipeUnavailable,(int)HeadquartersCombatProgression.CheckTier(new(2,0,0,0,0,0,0),21,HeadquartersAttribute.MaximumHealth),"HQ unauthored recipe not an automatic grant");

// Consolidated HQ QC: exercise all independent paid tiers via actual mined stock.
foreach(var attribute in Enum.GetValues<HeadquartersAttribute>())
{
    if(paidHq.CombatTiers.At(attribute)==1) continue;
    for(int second=0;second<30;second++) paidHq.AdvanceOneSecond();
    var beforeTiers=paidHq.CombatTiers;
    long wood=paidHq.Inventory.Get("wood").Quantity,stone=paidHq.Inventory.Get("stone").Quantity;
    Equal((int)UpgradeResult.Allowed,(int)paidHq.TryUpgradeCombat(attribute),"HQ every attribute is purchasable");
    Equal(wood-3,paidHq.Inventory.Get("wood").Quantity,"HQ all attributes exact wood");
    Equal(stone-2,paidHq.Inventory.Get("stone").Quantity,"HQ all attributes exact stone");
    Equal(beforeTiers.With(attribute,1),paidHq.CombatTiers,"HQ only requested attribute changes");
}
Equal(hqTiers,paidHq.CombatTiers,"HQ all seven T1 attributes bought independently");
Equal(2,paidHq.CaptureCombatHeadquarters().RegenerationPerSecond,"HQ paid regen captured");
Equal(55,paidHq.CaptureCombatHeadquarters().SellRefundPercent,"HQ paid refund captured");
Equal(100,HeadquartersCombatSnapshot.Capture(101,new(0,0,0,0,0,0,11)).SellRefundPercent,"HQ refund cannot mint coins");
Equal(30,HeadquartersCombatSnapshot.Capture(101,new(0,0,0,0,0,0,11)).Refund(30),"HQ full refund upper bound");
Equal(1,HeadquartersCombatSnapshot.Capture(101,new(0,0,0,11,0,0,0)).AttackInterval(1),"HQ attack interval minimum one tick");
var hqQcA=new ExpeditionRun(hqPlan,headquarters:hqBoosted);
var hqQcB=new ExpeditionRun(hqPlan,headquarters:hqBoosted);
hqQcA.SetAuto(true); hqQcB.SetAuto(true);
hqQcA.StartWave(); hqQcB.StartWave();
hqQcA.AdvanceHost(TimeSpan.FromSeconds(25));
for(int i=0;i<100;i++) hqQcB.AdvanceHost(TimeSpan.FromMilliseconds(250));
Equal(hqQcA.Health,hqQcB.Health,"HQ healing replay health");
Equal(hqQcA.DamageFreeTicks,hqQcB.DamageFreeTicks,"HQ healing replay delay");
Equal(hqQcA.EncounterIndex,hqQcB.EncounterIndex,"HQ healing replay encounter");
Equal(hqQcA.EncounterTick,hqQcB.EncounterTick,"HQ healing replay tick");
Equal((int)hqQcA.Phase,(int)hqQcB.Phase,"HQ healing replay phase");
Equal(hqQcA.Coins,hqQcB.Coins,"HQ healing replay coins");

// M03.05 two-set authoring, real boss kill attribution and preview banking.
var bossDefs=new ExpeditionEnemyDefinition[]{
    new("bank-unit",1,100,1,KillCoins:2),
    new("bank-mini",1,100,2,KillCoins:4,MiniBoss:true),
    new("bank-final",1,100,2,true,0)
};
var bossWaves=Enumerable.Range(0,22).Select(i=>i==10?
    new ExpeditionEncounter(false,[new(0,"bank-mini"),new(20,"bank-unit")],miniBoss:true,completionCoins:5):
    i==21?new ExpeditionEncounter(true,[new(0,"bank-final"),new(20,"bank-unit")]):
    new ExpeditionEncounter(false,[new(0,"bank-unit")],completionCoins:5)).ToArray();
var bossPlan=new ExpeditionPlan(BattlefieldRoute.Starter,bossDefs,bossWaves);
Equal(20,bossPlan.OrdinaryWaveCount,"two ten-wave boss sets");
Throws<ArgumentException>(()=>new ExpeditionPlan(BattlefieldRoute.Starter,bossDefs,bossWaves.Take(21)),"incomplete boss set rejected");
var badBossWaves=bossWaves.ToArray();
badBossWaves[10]=new ExpeditionEncounter(false,[new(0,"bank-unit")],miniBoss:true);
Throws<ArgumentException>(()=>new ExpeditionPlan(BattlefieldRoute.Starter,bossDefs,badBossWaves),"intermediate boss required");
badBossWaves=bossWaves.ToArray();
badBossWaves[10]=new ExpeditionEncounter(false,[new(0,"bank-mini")],miniBoss:true);
Throws<ArgumentException>(()=>new ExpeditionPlan(BattlefieldRoute.Starter,bossDefs,badBossWaves),"boss requires ordinary accompaniment");
var bossBank=new ExpeditionRun(bossPlan,headquarters:hqBoosted,previewRewards:true);
Equal((int)TowerPlacementResult.Allowed,(int)bossBank.TryPlaceTower(starterTower,new(2000,4500)),"boss bank tower placed");
for(int i=0;i<10;i++){bossBank.StartWave();bossBank.AdvanceHost(TimeSpan.FromSeconds(2));}
Equal(new PreviewRewards(210,50,0,0),bossBank.BankedRewards,"ordinary completed waves bank only resources and XP");
Equal(160,bossBank.Coins,"ordinary enemy coins and completed-wave bonus");
Equal(50,bossBank.WaveCoinsEarned,"ten wave coin bonuses");
Equal(10,bossBank.WaveReceipts.Count,"one receipt per completed ordinary wave");
bossBank.StartWave();bossBank.AdvanceHost(TimeSpan.FromSeconds(1));
Equal(new PreviewRewards(42,5,1,1),bossBank.AtRiskRewards,"mini-boss rewards at risk until accompanying units resolved");
Equal(new PreviewRewards(210,50,0,0),bossBank.BankedRewards,"mini-boss not banked early");
bossBank.AdvanceHost(TimeSpan.FromSeconds(3));
Equal(new PreviewRewards(252,55,1,1),bossBank.BankedRewards,"mini-boss encounter banks once");
for(int i=0;i<10;i++){bossBank.StartWave();bossBank.AdvanceHost(TimeSpan.FromSeconds(2));}
int coinsBeforeFinal=bossBank.Coins;
bossBank.StartWave();bossBank.AdvanceHost(TimeSpan.FromSeconds(1));
Equal(coinsBeforeFinal,bossBank.Coins,"final boss kill awards no coins");
Equal(default(PreviewRewards),bossBank.CompletionRewards,"final boss loot waits for full victory");
Equal(new PreviewRewards(42,20,1,3),bossBank.PendingVictoryRewards,"defeated final boss payout visible at risk");
bossBank.AdvanceHost(TimeSpan.FromSeconds(3));
Equal((int)ExpeditionPhase.Completed,(int)bossBank.Phase,"final boss and ordinary resolved");
Equal(new PreviewRewards(42,20,1,3),bossBank.CompletionRewards,"completion preview once");
Equal(new PreviewRewards(462,105,1,1),bossBank.BankedRewards,"prior wave bank intact");
Equal(false,bossBank.Withdraw(),"completed run cannot withdraw twice");
bossBank.AdvanceHost(TimeSpan.FromHours(1));
Equal(new PreviewRewards(42,20,1,3),bossBank.CompletionRewards,"terminal payout idempotent");
var bossWithdraw=new ExpeditionRun(bossPlan,previewRewards:true);
bossWithdraw.TryPlaceTower(starterTower,new(2000,4500));
for(int i=0;i<10;i++){bossWithdraw.StartWave();bossWithdraw.AdvanceHost(TimeSpan.FromSeconds(2));}
bossWithdraw.StartWave();bossWithdraw.AdvanceHost(TimeSpan.FromSeconds(1));
Equal(new PreviewRewards(40,5,1,1),bossWithdraw.AtRiskRewards,"withdraw fixture pending boss loot");
Equal(true,bossWithdraw.Withdraw(),"withdraw active encounter");
Equal(default(PreviewRewards),bossWithdraw.AtRiskRewards,"unfinished rewards forfeited");
Equal(new PreviewRewards(200,50,0,0),bossWithdraw.BankedRewards,"withdraw preserves previous bank");
Equal(false,bossWithdraw.StartWave(),"withdraw terminal cannot restart");
Equal((int)TowerPlacementResult.RunEnded,(int)bossWithdraw.TryPlaceTower(starterTower,new(5000,4500)),"withdraw blocks building");
// Fast authored breach fixture proves intermediate survival vs final breach failure.
var breachBossPlan=new ExpeditionPlan(hqRoute,bossDefs.Select(d=>d with {MovementPerTick=1000}),bossWaves);
var breachBossRun=new ExpeditionRun(breachBossPlan,previewRewards:true);
for(int i=0;i<11;i++){breachBossRun.StartWave();breachBossRun.AdvanceHost(TimeSpan.FromSeconds(4));}
Equal((int)ExpeditionPhase.Preparation,(int)breachBossRun.Phase,"mini-boss breach can survive");
Equal(new PreviewRewards(220,55,0,0),breachBossRun.BankedRewards,"breached mini-boss grants no loot");
for(int i=0;i<11;i++){breachBossRun.StartWave();breachBossRun.AdvanceHost(TimeSpan.FromSeconds(4));}
Equal((int)ExpeditionPhase.Failed,(int)breachBossRun.Phase,"final breach fails even with HQ health");
Equal(true,breachBossRun.Health>0,"final breach survivor still fails");
Equal(default(PreviewRewards),breachBossRun.CompletionRewards,"failed run no victory");
Equal(new PreviewRewards(420,105,0,0),breachBossRun.BankedRewards,"failure preserves prior bank");

// M03.05 wave coin receipts and reward-enabled test seam isolation.
Equal(105,bossBank.WaveCoinsEarned,"all non-final encounters pay exactly once");
Equal(21,bossBank.WaveReceipts.Count,"no duplicated final wave receipt");
Equal(true,bossBank.WaveReceipts.Select(r=>r.EncounterIndex).SequenceEqual(Enumerable.Range(0,21)),"receipt order stable");
Equal(bossBank.BankedRewards,bossBank.WaveReceipts.Aggregate(default(PreviewRewards),(sum,r)=>sum+r.Rewards),"bank equals receipt sum");
Equal(bossBank.WaveCoinsEarned,bossBank.WaveReceipts.Sum(r=>r.CompletionCoins),"wave coin sum exact");
Equal(default(PreviewRewards),bossBank.PendingVictoryRewards,"victory clears at-risk bonus");
Equal(50,bossWithdraw.WaveCoinsEarned,"withdraw unfinished mini-boss no wave coins");
Equal(10,bossWithdraw.WaveReceipts.Count,"withdraw no unfinished receipt");
Equal(105,breachBossRun.WaveCoinsEarned,"surviving encounters earn wave coins; final failure no bonus");
var rewardSeam=new ExpeditionRun(bossPlan,previewRewards:true);
rewardSeam.StartWave();rewardSeam.AdvanceHost(TimeSpan.FromMilliseconds(100));
Equal(false,rewardSeam.ApplyDamage(rewardSeam.ActiveEnemies.Single().Id,int.MaxValue),"reward mode blocks test damage");
Equal(1,rewardSeam.ActiveEnemies.Single().Health,"test damage leaves enemy untouched");
Equal(0,rewardSeam.WaveReceipts.Count,"unfinished wave no receipt");
Equal(120,rewardSeam.Coins,"no premature wave coin");
rewardSeam.SetSpeed(0);rewardSeam.AdvanceHost(TimeSpan.FromHours(1));
Equal(120,rewardSeam.Coins,"paused no wave coin generation");
Equal(true,rewardSeam.Withdraw(),"paused withdrawal");
Equal(default(PreviewRewards),rewardSeam.AtRiskRewards,"paused withdrawal clears pending reward");
Throws<ArgumentOutOfRangeException>(()=>new ExpeditionEncounter(false,[new(0,"bank-unit")],completionCoins:-1),"negative wave bonus rejected");
Throws<ArgumentOutOfRangeException>(()=>new ExpeditionEncounter(true,[new(0,"bank-final")],completionCoins:1),"final encounter cannot award completion coins");
var hugeBonusWaves=bossWaves.ToArray();
hugeBonusWaves[0]=new(false,[new(0,"bank-unit")],completionCoins:int.MaxValue);
Throws<ArgumentException>(()=>new ExpeditionPlan(BattlefieldRoute.Starter,bossDefs,hugeBonusWaves),"wave coins counted in authored capacity");
var damageWitness=new ExpeditionRun(QcEffectPlan(3,3,0,7),selectedLoadout:[burnId]);
damageWitness.TryPlaceTower(burnId,new(2000,4500));damageWitness.StartWave();
damageWitness.AdvanceHost(TimeSpan.FromMilliseconds(100));
Equal(1,damageWitness.RecentDamage.Count,"direct hit feedback");
Equal(1,damageWitness.RecentDamage[0].Damage,"actual post-armor hit feedback");
Equal(false,damageWitness.RecentDamage[0].StatusPulse,"direct feedback kind");
Equal(true,damageWitness.TrySellTower(1),"damage witness sale");
damageWitness.AdvanceHost(TimeSpan.FromSeconds(1));
Equal(true,damageWitness.RecentDamage.Any(d=>d.StatusPulse && d.Damage==2),"status pulse feedback survives sale");
Equal(true,damageWitness.RecentDamage.Count<=256,"visual feedback bounded");

// Consolidated M03.05 reward accounting: same full run under coarse
// and fragmented automatic ticks, with the earlier manual witness as oracle.
ExpeditionRun RewardReplay()
{
    var replay=new ExpeditionRun(bossPlan,headquarters:hqBoosted,previewRewards:true);
    replay.TryPlaceTower(starterTower,new(2000,4500));
    replay.SetAuto(true);
    replay.StartWave();
    return replay;
}
var rewardCoarse=RewardReplay();
var rewardFine=RewardReplay();
rewardCoarse.AdvanceHost(TimeSpan.FromSeconds(60));
for(int frame=0;frame<240;frame++) rewardFine.AdvanceHost(TimeSpan.FromMilliseconds(250));
Equal((int)ExpeditionPhase.Completed,(int)rewardCoarse.Phase,"reward auto coarse completed");
Equal((int)rewardCoarse.Phase,(int)rewardFine.Phase,"reward replay terminal phase");
Equal(bossBank.BankedRewards,rewardCoarse.BankedRewards,"manual vs auto bank conservation");
Equal(rewardCoarse.BankedRewards,rewardFine.BankedRewards,"reward replay bank");
Equal(rewardCoarse.CompletionRewards,rewardFine.CompletionRewards,"reward replay victory payout");
Equal(rewardCoarse.Coins,rewardFine.Coins,"reward replay coin balance");
Equal(rewardCoarse.Health,rewardFine.Health,"reward replay HQ health");
Equal(true,rewardCoarse.WaveReceipts.SequenceEqual(rewardFine.WaveReceipts),"reward replay exact ordered receipts");
Equal(default(PreviewRewards),rewardCoarse.AtRiskRewards,"completed run no pending wave reward");
Equal(0L,rewardCoarse.AdvanceHost(TimeSpan.FromSeconds(60)),"completed run no future ticks");
// A final boss kill alone is not victory. Withdrawal and a later lethal
// accompanying breach must both discard the pending completion reward.
var finalWithdraw=new ExpeditionRun(bossPlan,previewRewards:true);
finalWithdraw.TryPlaceTower(starterTower,new(2000,4500));
for(int i=0;i<21;i++){finalWithdraw.StartWave();finalWithdraw.AdvanceHost(TimeSpan.FromSeconds(4));}
Equal(21,finalWithdraw.WaveReceipts.Count,"all prior encounters bank before final");
finalWithdraw.StartWave();finalWithdraw.AdvanceHost(TimeSpan.FromSeconds(1));
Equal(new PreviewRewards(40,20,1,3),finalWithdraw.PendingVictoryRewards,"final boss defeated but companion pending");
var finalPriorBank=finalWithdraw.BankedRewards;
int finalPriorCoins=finalWithdraw.WaveCoinsEarned;
Equal(true,finalWithdraw.Withdraw(),"withdraw after final boss kill");
Equal(default(PreviewRewards),finalWithdraw.PendingVictoryRewards,"withdraw clears pending final payout");
Equal(default(PreviewRewards),finalWithdraw.CompletionRewards,"withdraw never grants victory");
Equal(finalPriorBank,finalWithdraw.BankedRewards,"withdraw keeps all prior completed encounters");
Equal(finalPriorCoins,finalWithdraw.WaveCoinsEarned,"withdraw no extra completion coin");
Equal(false,finalWithdraw.TrySellTower(1),"terminal withdrawal rejects sale");
Equal(false,finalWithdraw.TrySetTargetPriority(1,TargetPriority.Strongest),"terminal withdrawal rejects priority changes");
var lateBreachWaves=bossWaves.ToArray();
lateBreachWaves[21]=new(true,[new(0,"bank-final"),new(20,"lethal-companion")]);
var lateBreachPlan=new ExpeditionPlan(BattlefieldRoute.Starter,
    bossDefs.Append(new ExpeditionEnemyDefinition("lethal-companion",1,38000,200)),lateBreachWaves);
var lateBreachRun=new ExpeditionRun(lateBreachPlan,previewRewards:true);
lateBreachRun.TryPlaceTower(starterTower,new(2000,4500));
for(int i=0;i<21;i++){lateBreachRun.StartWave();lateBreachRun.AdvanceHost(TimeSpan.FromSeconds(4));}
lateBreachRun.StartWave();lateBreachRun.AdvanceHost(TimeSpan.FromSeconds(1));
Equal(new PreviewRewards(40,20,1,3),lateBreachRun.PendingVictoryRewards,"lethal fixture earned at-risk final reward");
lateBreachRun.AdvanceHost(TimeSpan.FromSeconds(2));
Equal((int)ExpeditionPhase.Failed,(int)lateBreachRun.Phase,"companion can defeat HQ after boss kill");
Equal(0,lateBreachRun.Health,"late breach lethal");
Equal(default(PreviewRewards),lateBreachRun.PendingVictoryRewards,"failure clears pending final payout");
Equal(default(PreviewRewards),lateBreachRun.CompletionRewards,"late failure no victory payout");
Equal(finalPriorBank,lateBreachRun.BankedRewards,"late failure retains prior wave bank");
Equal(21,lateBreachRun.WaveReceipts.Count,"late failure no extra receipt");

// M04.01 owned in-memory settlement, bank on completed waves, and reinvest.
var linked=new SettlementSession();
Equal(0L,linked.Inventory.Get("gold").Quantity,"no starting gold");
Equal(0L,linked.Experience,"no starting XP");
Equal(0L,linked.Keys,"no starting keys");
Equal(0L,linked.Gems,"no starting gems");
Equal((int)UpgradeResult.InsufficientMaterials,(int)linked.TryResearchStarter(),"research requires expedition gold");
Equal((int)BuildResult.Allowed,(int)linked.TryBuild("lumber",new(4,3)),"linked lumber");
Equal((int)BuildResult.Allowed,(int)linked.TryBuild("quarry",new(13,3)),"linked quarry");
for(int i=0;i<30;i++) linked.AdvanceOneSecond();
Equal(0L,linked.Experience,"passive production no XP");
Throws<InvalidOperationException>(()=>linked.Inventory.TryBatch([], [new("gold",1)]),"ordinary production cannot mint gold");
var linkedRun=linked.BeginStarterExpedition()!;
Equal(default(TowerTiers),linkedRun.UnlockedTiers(starterTower),"no free permanent tier access");
Equal(true,linked.BeginStarterExpedition()==null,"single owned expedition");
Equal(false,linked.FinishExpedition(),"cannot abandon nonterminal run");
Equal((int)UpgradeResult.ExpeditionInProgress,(int)linked.TryResearchStarter(),"research locked during expedition");
Equal((int)BuildResult.ExpeditionInProgress,(int)linked.TryBuild("workshop",new(6,5)),"build locked during expedition");
Equal(false,linked.TryDemolish(1),"demolition locked during expedition");
Equal(false,linked.TryRelocate(new Dictionary<long,SettlementTile>{{1,new(3,4)}}),"relocation locked during expedition");
Equal(false,linked.TryClear(new(1,5)),"clearing locked during expedition");
Equal((int)UpgradeResult.ExpeditionInProgress,(int)linked.TryUpgradeCombat(HeadquartersAttribute.MaximumHealth),"HQ combat locked during expedition");
Equal((int)UpgradeResult.ExpeditionInProgress,(int)linked.TryUpgrade(1),"industry upgrade locked during expedition");
Equal((int)UpgradeResult.ExpeditionInProgress,(int)linked.TryUpgradeHeadquarters(),"HQ building locked during expedition");
Equal(false,linked.TrySetProductionMode(1,ProductionMode.Continuous,0),"management mode locked during expedition");
linkedRun.StartWave();linkedRun.AdvanceHost(TimeSpan.FromSeconds(30));
Equal(true,linked.SyncExpeditionRewards(),"completed wave applied live");
Equal(20L,linked.Inventory.Get("gold").Quantity,"first wave gold");
Equal(5L,linked.Experience,"first wave XP");
Equal(false,linked.SyncExpeditionRewards(),"same receipt cannot recredit");
linkedRun.StartWave();linkedRun.AdvanceHost(TimeSpan.FromSeconds(30));
Equal(true,linked.SyncExpeditionRewards(),"second wave credited");
Equal(40L,linked.Inventory.Get("gold").Quantity,"second wave gold");
Equal(10L,linked.Experience,"second wave XP");
Equal(2,linked.PlayerLevel,"earned level");
Equal(0L,linked.Keys,"ordinary waves no keys");
Equal(0L,linked.Gems,"ordinary waves no gems");
linkedRun.StartWave();linkedRun.AdvanceHost(TimeSpan.FromMilliseconds(100));
linkedRun.Withdraw();
Equal(false,linked.SyncExpeditionRewards(),"unfinished wave no grant");
Equal(true,linked.FinishExpedition(),"terminal run return");
Equal(false,linked.FinishExpedition(),"duplicate return rejected");
Equal(40L,linked.Inventory.Get("gold").Quantity,"bank persists on return");
Equal((int)UpgradeResult.Allowed,(int)linked.TryResearchStarter(),"mined materials plus earned gold unlock");
Equal(30L,linked.Inventory.Get("gold").Quantity,"research gold debit");
Equal(15L,linked.Experience,"one-time meaningful research XP");
var researchedFingerprint=linked.Fingerprint();
Equal((int)UpgradeResult.Complete,(int)linked.TryResearchStarter(),"research cannot be purchased twice");
Equal(researchedFingerprint,linked.Fingerprint(),"duplicate research no XP or material mutation");
Equal((int)UpgradeResult.Allowed,(int)linked.TryUpgradeHeadquarters(),"earned XP unlocks HQ building upgrade");
var linkedNext=linked.BeginStarterExpedition()!;
Equal(new TowerTiers(1,0,0),linkedNext.UnlockedTiers(starterTower),"next expedition captures research");
Equal(105,linkedNext.MaximumHealth,"next expedition captures HQ building level");
Equal(120,linkedNext.Coins,"new expedition resets coins");
Equal((int)TowerPlacementResult.Allowed,(int)linkedNext.TryPlaceTower(starterTower,new(2000,4500)),"researched tower placement");
Equal(default(TowerTiers),linkedNext.Towers.Single().Tiers,"permanent research not free in-run upgrade");
Equal((int)TowerUpgradeResult.Allowed,(int)linkedNext.TryUpgradeTower(1,0),"run coins buy researched tier");
Equal(85,linkedNext.Coins,"research still requires temporary battle coins");
linkedNext.Withdraw();linked.FinishExpedition();

// M04.01 cap categories, background industry and repeated wave settlement.
Equal((int)MaterialCategory.Expedition,(int)linked.Inventory.Get("gold").Category,"gold distinct category");
Equal(true,linked.Inventory.Get("gold").Capacity is null,"gold has no industrial cap");
Equal(true,linked.Inventory.Get("gold").Quantity>12,"gold can exceed raw storage capacity");
var linkedWarehouse=linked.Inventory.AddWarehouseCapacity(MaterialCategory.Raw,12);
Equal(true,linkedWarehouse.Get("gold").Capacity is null,"warehouse does not cap gold");
Equal(linked.Inventory.Get("gold").Quantity,linkedWarehouse.Get("gold").Quantity,"warehouse does not alter earned gold");
Throws<ArgumentException>(()=>linked.Inventory.WithCapacity("gold",12),"gold cannot be given an industrial cap");
var productionLinked=new SettlementSession();
productionLinked.TryBuild("lumber",new(4,3));
productionLinked.TryBuild("quarry",new(13,3));
var productionRun=productionLinked.BeginStarterExpedition()!;
productionRun.StartWave();productionRun.SetSpeed(0);
long beforeProductionWood=productionLinked.Inventory.Get("wood").Quantity;
long beforeProductionStone=productionLinked.Inventory.Get("stone").Quantity;
productionLinked.AdvanceOneSecond();productionLinked.AdvanceOneSecond();
Equal(beforeProductionWood+1,productionLinked.Inventory.Get("wood").Quantity,"wood production while battle paused");
Equal(beforeProductionStone+1,productionLinked.Inventory.Get("stone").Quantity,"stone production while battle paused");
Equal(0L,productionLinked.Experience,"production during expedition grants no XP");
Equal(0L,productionRun.AdvanceHost(TimeSpan.FromHours(1)),"battle pause independent from industry");
Equal(0L,productionLinked.Inventory.Get("gold").Quantity,"paused battle no gold");
productionRun.Withdraw();productionLinked.FinishExpedition();
Equal(false,productionLinked.ManagementLocked,"terminal return restores management");
var autoLinked=new SettlementSession();
var autoLinkedRun=autoLinked.BeginStarterExpedition()!;
autoLinkedRun.SetAuto(true);autoLinkedRun.StartWave();
autoLinkedRun.AdvanceHost(TimeSpan.FromSeconds(30));
Equal(true,autoLinkedRun.WaveReceipts.Count>=2,"auto fixture banks multiple waves before settlement sync");
Equal(true,autoLinked.SyncExpeditionRewards(),"batch outstanding owned receipts");
Equal(autoLinkedRun.BankedRewards.Resources,autoLinked.Inventory.Get("gold").Quantity,"batch gold exactly equals bank");
Equal(autoLinkedRun.BankedRewards.Xp,autoLinked.Experience,"batch XP exactly equals bank");
Equal(false,autoLinked.SyncExpeditionRewards(),"batch settlement idempotent");
autoLinkedRun.Withdraw();
Equal(true,autoLinked.FinishExpedition(),"auto fixture terminal return");
Equal(autoLinkedRun.BankedRewards.Resources,autoLinked.Inventory.Get("gold").Quantity,"return cannot duplicate batch gold");

// M04.01 authored tier access and independently paid starter branch research.
Equal((int)ExpeditionAccess.Allowed,(int)StarterExpeditions.Check(1,1,0,false),"starter T1 unlocked");
Equal((int)ExpeditionAccess.PreviousVictory,(int)StarterExpeditions.Check(2,1,0,false),"T2 needs T1 victory");
Equal((int)ExpeditionAccess.Allowed,(int)StarterExpeditions.Check(2,1,1,false),"T2 after victory");
Equal((int)ExpeditionAccess.Allowed,(int)StarterExpeditions.Check(1,1,2,false),"previous tiers replayable");
Equal((int)ExpeditionAccess.ContentPending,(int)StarterExpeditions.Check(3,1,2,false),"unimplemented tier stays unavailable");
Equal((int)ExpeditionAccess.HeadquartersLevel,(int)StarterExpeditions.Check(1,0,0,false),"HQ access gate");
Equal((int)ExpeditionAccess.ActiveRun,(int)StarterExpeditions.Check(1,1,0,true),"single expedition");
Equal((int)ExpeditionAccess.Unknown,(int)StarterExpeditions.Check(6,1,0,false),"no sixth tier");
Equal(20,ExpeditionPlan.StarterTierTwo.OrdinaryWaveCount,"T2 twenty ordinary waves");
Equal(22,ExpeditionPlan.StarterTierTwo.Encounters.Count,"T2 twenty-two encounters");
Equal(true,ExpeditionPlan.StarterTierTwo.Encounters[10].MiniBoss,"T2 intermediate mini boss");
Equal(true,ExpeditionPlan.StarterTierTwo.Encounters[21].Final,"T2 final boss");
Equal(true,linked.BeginStarterExpedition(2)==null,"withdrawal cannot unlock next tier");
Equal(false,linked.StarterVictory,"no false victory flag");
Equal((int)UpgradeResult.RecipeUnavailable,(int)linked.TryResearchStarter(3),"unknown research branch rejected");
for(int i=0;i<30;i++) linked.AdvanceOneSecond();
long branchXp=linked.Experience, branchGold=linked.Inventory.Get("gold").Quantity;
Equal((int)UpgradeResult.Allowed,(int)linked.TryResearchStarter(1),"speed recipe purchased");
Equal((int)UpgradeResult.Allowed,(int)linked.TryResearchStarter(2),"range recipe purchased");
Equal(new TowerTiers(1,1,1),linked.StarterUnlocks,"all three permanent branches independent");
Equal(branchXp+10,linked.Experience,"only new branch research XP");
Equal(branchGold-20,linked.Inventory.Get("gold").Quantity,"branch gold costs exact");
var branchFingerprint=linked.Fingerprint();
Equal((int)UpgradeResult.Complete,(int)linked.TryResearchStarter(1),"duplicate branch purchase rejected");
Equal(branchFingerprint,linked.Fingerprint(),"duplicate branch no resource or XP mutation");
var branchRun=linked.BeginStarterExpedition()!;
Equal(new TowerTiers(1,1,1),branchRun.UnlockedTiers(starterTower),"all unlocked branches captured");
branchRun.TryPlaceTower(starterTower,new(2000,4500));
Equal((int)TowerUpgradeResult.Allowed,(int)branchRun.TryUpgradeTower(1,0),"damage path purchased");
Equal((int)TowerUpgradeResult.Allowed,(int)branchRun.TryUpgradeTower(1,1),"speed path purchased");
Equal((int)TowerUpgradeResult.CrossPathLimit,(int)branchRun.TryUpgradeTower(1,2),"permanent research does not bypass deployment crosspath");
branchRun.Withdraw();linked.FinishExpedition();

// M04.01 consolidated play witness using only owned authored expeditions,
// legitimately mined stock, paid research and public tower actions. No test
// damage, custom plans, injected resources or pre-granted tiers.
var campaign=new SettlementSession();
Equal((int)BuildResult.Allowed,(int)campaign.TryBuild("lumber",new(4,3)),"campaign lumber");
Equal((int)BuildResult.Allowed,(int)campaign.TryBuild("quarry",new(13,3)),"campaign quarry");
var seedRun=campaign.BeginStarterExpedition()!;
for(int i=0;i<2;i++)
{
    Equal(true,seedRun.StartWave(),"campaign seed wave start");
    seedRun.AdvanceHost(TimeSpan.FromSeconds(30));
    Equal(true,campaign.SyncExpeditionRewards(),"campaign seed wave bank");
}
seedRun.Withdraw();campaign.FinishExpedition();
Equal(40L,campaign.Inventory.Get("gold").Quantity,"campaign starting combat capital");
for(int branch=0;branch<2;branch++)
{
    for(int i=0;i<30;i++) campaign.AdvanceOneSecond();
    Equal((int)UpgradeResult.Allowed,(int)campaign.TryResearchStarter(branch),"campaign paid combat research");
}
for(int i=0;i<30;i++) campaign.AdvanceOneSecond();
Equal((int)UpgradeResult.Allowed,(int)campaign.TryUpgradeHeadquarters(),"campaign earned HQ level");
foreach(var attribute in new[]{HeadquartersAttribute.MaximumHealth,HeadquartersAttribute.Regeneration,
    HeadquartersAttribute.TowerDamage,HeadquartersAttribute.TowerAttackSpeed,HeadquartersAttribute.ResourceYield,HeadquartersAttribute.EnemyCoins})
{
    for(int i=0;i<30;i++) campaign.AdvanceOneSecond();
    Equal((int)UpgradeResult.Allowed,(int)campaign.TryUpgradeCombat(attribute),"campaign paid HQ attribute");
}
var campaignPositions=new BattlefieldPoint[]{
    new(2000,4500),new(4000,1500),new(6000,4500),new(6500,8500),
    new(9500,8500),new(9500,10500),new(12000,10500),new(14500,13500),
    new(16500,10500),new(19500,9500),new(19500,5500),new(22000,5500),
    new(22000,8500),new(10000,13500),new(4500,1500),new(2000,1500),
    new(6000,1500),new(6500,6500)
};
ExpeditionRun PlayCampaign(int tier,int stopBefore=-1,SettlementSession? settlement=null)
{
    var owner=settlement??campaign;
    var run=owner.BeginStarterExpedition(tier)!;
    int nextPosition=0;
    if(tier==2) Equal((int)TowerPlacementResult.Allowed,(int)run.TryPlaceTower(BattleTowerCatalog.AntiAir.Id,new(2000,4500)),"campaign air defense");
    while(!run.IsTerminal && run.EncounterIndex!=stopBefore)
    {
        while(run.Coins>=BattleTowerCatalog.Starter.Cost && nextPosition<campaignPositions.Length)
        {
            // Some authored candidate positions may overlap an earlier tower;
            // skip rejected placement without granting or consuming coins.
            run.TryPlaceTower(starterTower,campaignPositions[nextPosition++]);
        }
        foreach(var tower in run.Towers.ToArray())
            for(int branch=0;branch<2;branch++)
                if(run.CheckTowerUpgrade(tower.Id,branch)==TowerUpgradeResult.Allowed)
                    run.TryUpgradeTower(tower.Id,branch);
        int encounter=run.EncounterIndex;
        int healthBefore=run.Health,coinsBefore=run.Coins;
        long killsBefore=run.Towers.Sum(t=>t.Kills);
        Equal(true,run.StartWave(),"campaign authored wave starts");
        long ticks=run.AdvanceHost(TimeSpan.FromSeconds(100));
        Equal(true,run.Phase!=ExpeditionPhase.Active,"campaign wave resolves within bound");
        owner.SyncExpeditionRewards();
        if(stopBefore<0)
            Console.WriteLine($"TOWER_BALANCE_CAMPAIGN tier={tier} encounter={encounter+1} ticks={ticks} healthBefore={healthBefore} healthAfter={run.Health} coinsBefore={coinsBefore} coinsAfter={run.Coins} towers={run.Towers.Count} kills={run.Towers.Sum(t=>t.Kills)-killsBefore} bankGold={run.BankedRewards.Resources} bankXp={run.BankedRewards.Xp} phase={run.Phase}");
        Equal(false,owner.SyncExpeditionRewards(),"campaign wave settlement idempotent");
    }
    return run;
}
long campaignGold=campaign.Inventory.Get("gold").Quantity,campaignXp=campaign.Experience;
var campaignT1=PlayCampaign(1);
Equal((int)ExpeditionPhase.Completed,(int)campaignT1.Phase,"authored L1T1 victory via actual combat");
Equal(11,campaignT1.CompletedEncounters,"authored T1 complete");
Equal(1,campaign.HighestStarterVictory,"actual owned victory advances tier");
Equal(campaignGold+campaignT1.BankedRewards.Resources+campaignT1.CompletionRewards.Resources,campaign.Inventory.Get("gold").Quantity,"T1 bank plus victory gold exactly once");
Equal(campaignXp+campaignT1.BankedRewards.Xp+campaignT1.CompletionRewards.Xp,campaign.Experience,"T1 bank plus victory XP exactly once");
Equal(1L,campaign.Keys,"victory earned key");
Equal(3L,campaign.Gems,"victory earned gems");
Equal(true,campaign.FinishExpedition(),"return after T1 victory");
Equal((int)ExpeditionAccess.Allowed,(int)campaign.CheckExpeditionAccess(2),"T2 access after actual T1 win");
Equal((int)ExpeditionAccess.Allowed,(int)campaign.CheckExpeditionAccess(1),"T1 replay after win");
campaign.AdvanceOffline(120);
Equal((int)UpgradeResult.Allowed,(int)campaign.TryResearchAntiAir(),"campaign earned anti-air recipe");
Equal((int)UpgradeResult.Complete,(int)campaign.TryResearchAntiAir(),"anti-air one-time research");
long beforeT2Gold=campaign.Inventory.Get("gold").Quantity;
long beforeT2Xp=campaign.Experience;
var campaignT2=PlayCampaign(2);
Equal((int)ExpeditionPhase.Completed,(int)campaignT2.Phase,"authored L1T2 victory via actual combat");
Equal(22,campaignT2.CompletedEncounters,"authored T2 complete");
Equal(true,campaignT2.Towers.Any(t=>t.TypeId==BattleTowerCatalog.AntiAir.Id && t.Kills>0),"campaign anti-air earns real flying kills");
Equal(2,campaign.HighestStarterVictory,"owned T2 victory advances progress");
Equal(beforeT2Gold+campaignT2.BankedRewards.Resources+campaignT2.CompletionRewards.Resources,campaign.Inventory.Get("gold").Quantity,"T2 exact gold settlement");
Equal(beforeT2Xp+campaignT2.BankedRewards.Xp+campaignT2.CompletionRewards.Xp,campaign.Experience,"T2 exact XP settlement");
Equal(3L,campaign.Keys,"T1/T2 victory keys plus mini boss key");
Equal(7L,campaign.Gems,"T1/T2 victory gems plus mini boss gem");
Equal(true,campaign.FinishExpedition(),"return after T2 victory");
Equal((int)ExpeditionAccess.ContentPending,(int)campaign.CheckExpeditionAccess(3),"T3 still content pending");
var replayCampaign=campaign.BeginStarterExpedition(1)!;
replayCampaign.Withdraw();campaign.FinishExpedition();
Equal(2,campaign.HighestStarterVictory,"replay withdrawal cannot erase tier progress");
Equal(3L,campaign.Keys,"replay withdrawal no key");
Equal(7L,campaign.Gems,"replay withdrawal no gem");

// M05.01 durable territory purchases use an independent copy of earned campaign
// progress; no changes to the original campaign fixture or fabricated currency.
string territorySaveDir=Path.Combine(Path.GetTempPath(),"tower-territory-"+Guid.NewGuid().ToString("N"));
try
{
    // Clone legitimately earned L1 progression before exercising new core
    // entry. The main M05 fixture must remain unchanged.
    var m06Base=new SettlementSaveStore(Path.Combine(territorySaveDir,"m06-base.json"));
    Equal(1L,m06Base.Save(campaign,DateTimeOffset.UnixEpoch,0),"M06 earned baseline save");
    var m06Owner=m06Base.Load()!.Session;
    Equal(2,m06Owner.HighestExpeditionVictory(1),"M06 legacy level one progress");
    Equal(0,m06Owner.HighestExpeditionVictory(2),"M06 no inferred level two victory");
    Equal((int)ExpeditionAccess.Allowed,(int)m06Owner.CheckExpeditionAccess(new ExpeditionIdentity(2,1)),"M06 independent L2T1 core access");
    Equal((int)ExpeditionAccess.Allowed,(int)m06Owner.CheckExpeditionAccess(new ExpeditionIdentity(1,3)),"M06 earned L1T3 core access");
    var m06Run=m06Owner.BeginExpedition(new(2,1))!;
    Equal(2,m06Owner.OwnedExpeditionLevel,"M06 owned level identity");
    Equal(1,m06Owner.OwnedExpeditionTier,"M06 owned tier identity");
    Equal(ExpeditionCatalog.LevelTwoVersion,m06Run.Plan.ContentVersion,"M06 exact L2 authored route");
    Equal((int)ExpeditionAccess.ActiveRun,(int)m06Owner.CheckExpeditionAccess(new ExpeditionIdentity(1,3)),"M06 single owned run");
    Equal(true,m06Run.TryPlaceTower(BattleTowerCatalog.Starter.Id,new(2000,9000))==TowerPlacementResult.Allowed,"M06 L2 legal tower");
    Equal(true,m06Run.StartWave(),"M06 L2 actual start");
    m06Run.AdvanceHost(TimeSpan.FromMilliseconds(1375));
    var m06ActivePath=Path.Combine(territorySaveDir,"m06-active.json");
    var m06ActiveStore=new SettlementSaveStore(m06ActivePath);
    Equal(1L,m06ActiveStore.Save(m06Owner,DateTimeOffset.UnixEpoch,0),"M06 owned L2 checkpoint");
    var m06Restored=m06ActiveStore.Load()!.Session;
    Equal(2,m06Restored.OwnedExpeditionLevel,"M06 restored exact level");
    Equal(1,m06Restored.OwnedExpeditionTier,"M06 restored exact tier");
    var m06RestoredRun=m06Restored.OwnedExpedition!;
    Equal(m06Run.Plan.ContentVersion,m06RestoredRun.Plan.ContentVersion,"M06 restored content version");
    Equal(m06Run.EncounterTick,m06RestoredRun.EncounterTick,"M06 exact active tick");
    Equal(true,m06Run.Towers.SequenceEqual(m06RestoredRun.Towers),"M06 exact active towers");
    Equal(true,m06Run.ActiveEnemies.SequenceEqual(m06RestoredRun.ActiveEnemies),"M06 exact active enemies");
    // Compare the entire serialized owned checkpoint, including private
    // reducer fields, receipts and fractional tick carry, via a second save.
    System.Text.Json.Nodes.JsonNode ReadM06OwnedCheckpoint(string path)
    {
        var envelope=System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        var payload=System.Text.Json.Nodes.JsonNode.Parse(Convert.FromBase64String(envelope["Payload"]!.GetValue<string>()))!.AsObject();
        return payload["State"]!["Expedition"]!;
    }
    var m06ResavedPath=Path.Combine(territorySaveDir,"m06-resaved.json");
    Equal(1L,new SettlementSaveStore(m06ResavedPath).Save(m06Restored,DateTimeOffset.UnixEpoch,0),"M06 resave restored active run");
    Equal(true,System.Text.Json.Nodes.JsonNode.DeepEquals(ReadM06OwnedCheckpoint(m06ActivePath),
        ReadM06OwnedCheckpoint(m06ResavedPath)),"M06 exact entire owned combat checkpoint");
    Equal(m06Owner.Fingerprint(),m06Restored.Fingerprint(),"M06 exact settlement restore");
    var m06Forged=new SettlementSaveStore(HistoricalSave(m06ActivePath,Path.Combine(territorySaveDir,"m06-forged26.json"),26,retainFutureFlags:true));
    Throws<InvalidDataException>(()=>m06Forged.Load(),"M06 legacy schema cannot claim L2");
    m06Restored.OwnedExpedition!.Withdraw();
    Equal(true,m06Restored.FinishExpedition(),"M06 L2 withdrawal");
    Equal(0,m06Restored.OwnedExpeditionLevel,"M06 cleared owned level");
    Equal(2,m06Restored.HighestExpeditionVictory(1),"M06 L2 withdrawal retains L1");
    Equal(0,m06Restored.HighestExpeditionVictory(2),"M06 withdrawal no L2 victory");
    Equal(7L,m06Restored.Gems,"M06 incomplete wave grants no gems");
    var m06Legacy=new SettlementSaveStore(HistoricalSave(Path.Combine(territorySaveDir,"m06-base.json"),Path.Combine(territorySaveDir,"m06-legacy26.json"),26)).Load()!.Session;
    Equal(campaign.Fingerprint(),m06Legacy.Fingerprint(),"M06 schema26 exact migration");
    Equal(2,m06Legacy.HighestExpeditionVictory(1),"M06 migrated L1 progress");
    Equal(0,m06Legacy.HighestExpeditionVictory(2),"M06 migrated no higher progress");
    Console.WriteLine("TOWER_M06_LEVEL_TIER_PERSISTENCE_OK");
    // An independent HQ2 settlement earns combat upgrades without winning
    // any L1 expedition. L2T1 must be attainable without an L1 tier victory.
    var m06Independent=new SettlementSession();
    Equal((int)BuildResult.Allowed,(int)m06Independent.TryBuild("lumber",new(4,3)),"M06 independent lumber");
    Equal((int)BuildResult.Allowed,(int)m06Independent.TryBuild("quarry",new(13,3)),"M06 independent quarry");
    var m06Seed=m06Independent.BeginStarterExpedition()!;
    for(int i=0;i<2;i++)
    {
        Equal(true,m06Seed.StartWave(),"M06 independent seed wave");
        m06Seed.AdvanceHost(TimeSpan.FromSeconds(30));
        Equal(true,m06Independent.SyncExpeditionRewards(),"M06 independent seed bank");
    }
    m06Seed.Withdraw();
    Equal(true,m06Independent.FinishExpedition(),"M06 independent seed return");
    for(int branch=0;branch<2;branch++)
    {
        m06Independent.AdvanceOffline(30);
        Equal((int)UpgradeResult.Allowed,(int)m06Independent.TryResearchStarter(branch),"M06 paid independent starter research");
    }
    m06Independent.AdvanceOffline(30);
    Equal((int)UpgradeResult.Allowed,(int)m06Independent.TryUpgradeHeadquarters(),"M06 paid independent HQ2");
    foreach(var attribute in new[]{HeadquartersAttribute.MaximumHealth,HeadquartersAttribute.Regeneration,
        HeadquartersAttribute.TowerDamage,HeadquartersAttribute.TowerAttackSpeed,HeadquartersAttribute.ResourceYield,HeadquartersAttribute.EnemyCoins})
    {
        m06Independent.AdvanceOffline(30);
        Equal((int)UpgradeResult.Allowed,(int)m06Independent.TryUpgradeCombat(attribute),"M06 paid independent HQ attribute");
    }
    Equal(0,m06Independent.HighestStarterVictory,"M06 no preceding level victory");
    Equal((int)ExpeditionAccess.Allowed,(int)m06Independent.CheckExpeditionAccess(new ExpeditionIdentity(2,1)),"M06 independent earned HQ gate");
    var m06L2Positions=new BattlefieldPoint[]{
        new(2000,9000),new(4000,9000),new(4500,6500),new(7500,5500),
        new(8000,2500),new(10000,2500),new(12000,5500),new(14500,5500),
        new(17500,5500),new(17500,8500),new(19500,8500),new(22000,8500),
        new(22000,11500),new(19500,11500),new(10000,5500),new(4500,12500),
        new(2000,12500),new(7500,9000),new(14500,8500),new(17500,11500)
    };
    // All placement, coin spending and damage use the normal owned reducer.
    // The route-specific position lists are test strategy, not gameplay AI.
    ExpeditionRun WinM06(SettlementSession owner,ExpeditionIdentity identity,BattlefieldPoint[] positions,BattlefieldPoint[]? routeAirPositions=null)
    {
        long gold=owner.Inventory.Get("gold").Quantity,xp=owner.Experience,keys=owner.Keys,gems=owner.Gems;
        int previous=owner.HighestExpeditionVictory(identity.Level);
        var run=owner.BeginExpedition(identity)??throw new InvalidOperationException("M06 candidate entry refused.");
        var commanderPosition=identity.Level==2?new BattlefieldPoint(4500,9000):new BattlefieldPoint(4000,1500);
        Equal((int)TowerPlacementResult.Allowed,(int)run.TryPlaceTower(StarterCommander.Id,commanderPosition),"M06 free commander actual placement");
        var airPositions=routeAirPositions??new BattlefieldPoint[]{new(2000,4500),new(10000,4500),new(19000,5500)};
        int airIndex=0,next=0;
        long campaignTicks=0;
        int lowestBoundaryHealth=run.Health;
        bool air=run.Plan.Enemies.Values.Any(e=>e.Movement!=EnemyMovement.Ground);
        if(air && identity.Level==1)
        {
            Equal((int)TowerPlacementResult.Allowed,(int)run.TryPlaceTower(BattleTowerCatalog.AntiAir.Id,airPositions[airIndex++]),"M06 first actual air defense");
        }
        while(!run.IsTerminal)
        {
            int encounter=run.EncounterIndex;
            // Uplands open with ten ground-only waves: invest in ground
            // defense first, then use earned battle coins for anti-air.
            // Keep the already verified L1 strategy unchanged.
            if(air && encounter>=(identity.Level==2?8:6))
                while(airIndex<airPositions.Length && run.Coins>=BattleTowerCatalog.AntiAir.Cost)
                    Equal((int)TowerPlacementResult.Allowed,(int)run.TryPlaceTower(BattleTowerCatalog.AntiAir.Id,airPositions[airIndex++]),"M06 additional paid air defense");
            while(run.Coins>=BattleTowerCatalog.Starter.Cost && next<positions.Length)
                run.TryPlaceTower(BattleTowerCatalog.Starter.Id,positions[next++]);
            foreach(var tower in run.Towers.ToArray())
                for(int branch=0;branch<2;branch++)
                    if(run.CheckTowerUpgrade(tower.Id,branch)==TowerUpgradeResult.Allowed)
                        run.TryUpgradeTower(tower.Id,branch);
            Equal(true,run.StartWave(),"M06 candidate actual encounter start");
            long ticks=run.AdvanceHost(TimeSpan.FromSeconds(100));
            Equal(true,run.Phase!=ExpeditionPhase.Active,"M06 candidate encounter bounded");
            campaignTicks+=ticks;
            lowestBoundaryHealth=Math.Min(lowestBoundaryHealth,run.Health);
            // This strategy never sells. All kill income remains attributable
            // to live towers; every invested coin must reconcile exactly.
            Equal((long)BattleTowerCatalog.PreviewStartingCoins+run.WaveCoinsEarned+run.Towers.Sum(t=>t.CoinsEarned),
                (long)run.Coins+run.Towers.Sum(t=>(long)t.InvestedCoins),"M06 earned campaign coin conservation");
            owner.SyncExpeditionRewards();
            Equal(false,owner.SyncExpeditionRewards(),"M06 candidate receipt idempotent");
            Console.WriteLine($"TOWER_M06_CAMPAIGN level={identity.Level} tier={identity.Tier} encounter={encounter+1} ticks={ticks} hp={run.Health} coins={run.Coins} towers={run.Towers.Count} phase={run.Phase}");
            if(!run.IsTerminal)Equal(previous,owner.HighestExpeditionVictory(identity.Level),"M06 no premature tier victory");
        }
        Equal((int)ExpeditionPhase.Completed,(int)run.Phase,"M06 candidate actual victory");
        Equal(11*identity.Tier,run.CompletedEncounters,"M06 candidate exact encounter completion");
        Equal(true,run.Health>0,"M06 final HQ survives");
        Equal(identity.Tier,owner.HighestExpeditionVictory(identity.Level),"M06 correct independent earned tier");
        Equal(gold+run.BankedRewards.Resources+run.CompletionRewards.Resources,owner.Inventory.Get("gold").Quantity,"M06 exact earned gold");
        Equal(xp+run.BankedRewards.Xp+run.CompletionRewards.Xp,owner.Experience,"M06 exact earned XP");
        Equal(keys+identity.Tier,owner.Keys,"M06 exact earned keys");
        Equal(gems+identity.Tier+2,owner.Gems,"M06 exact earned gems");
        Console.WriteLine($"TOWER_M06_EARNED_ECONOMY level={identity.Level} tier={identity.Tier} hq={run.Headquarters.HeadquartersLevel} ticks={campaignTicks} minBoundaryHp={lowestBoundaryHealth} maxHp={run.MaximumHealth} coins={run.Coins} invested={run.Towers.Sum(t=>(long)t.InvestedCoins)} killCoins={run.Towers.Sum(t=>t.CoinsEarned)} waveCoins={run.WaveCoinsEarned} gold={run.BankedRewards.Resources+run.CompletionRewards.Resources} xp={run.BankedRewards.Xp+run.CompletionRewards.Xp}");
        return run;
    }
    var m06L2Victory=WinM06(m06Independent,new(2,1),m06L2Positions);
    Equal(0,m06Independent.HighestStarterVictory,"M06 L2 win does not grant L1");
    Equal(1,m06Independent.HighestExpeditionVictory(2),"M06 L2 independent victory");
    // Save before returning, so restored completed checkpoint must already
    // contain the credited rewards and level-specific normal victory.
    var m06L2WonPath=Path.Combine(territorySaveDir,"m06-l2-won.json");
    var m06L2WonStore=new SettlementSaveStore(m06L2WonPath);
    Equal(1L,m06L2WonStore.Save(m06Independent,DateTimeOffset.UnixEpoch,0),"M06 save terminal L2");
    var m06L2Won=m06L2WonStore.Load()!.Session;
    Equal(2,m06L2Won.OwnedExpeditionLevel,"M06 terminal level restored");
    Equal((int)ExpeditionPhase.Completed,(int)m06L2Won.OwnedExpedition!.Phase,"M06 terminal phase restored");
    Equal(false,m06L2Won.SyncExpeditionRewards(),"M06 restored L2 victory cannot duplicate");
    Equal(true,m06L2Won.FinishExpedition(),"M06 terminal restored return");
    Equal(0,m06L2Won.HighestStarterVictory,"M06 terminal restore no L1 progress");
    Equal(1,m06L2Won.HighestExpeditionVictory(2),"M06 terminal restore L2 progress");
    Equal((int)ExpeditionAccess.PreviousVictory,(int)m06L2Won.CheckExpeditionAccess(new ExpeditionIdentity(1,2)),"M06 L2 victory cannot unlock L1T2");
    var m06PostWinStore=new SettlementSaveStore(Path.Combine(territorySaveDir,"m06-l2-return.json"));
    Equal(1L,m06PostWinStore.Save(m06L2Won,DateTimeOffset.UnixEpoch,0),"M06 returned higher progress save");
    Equal(m06L2Won.Fingerprint(),m06PostWinStore.Load()!.Session.Fingerprint(),"M06 returned higher progress exact disk restore");
    var m06L2Next=m06PostWinStore.Load()!.Session;
    Equal((int)ExpeditionAccess.Allowed,(int)m06L2Next.CheckExpeditionAccess(new ExpeditionIdentity(2,2)),"M06 earned L2T1 unlocks L2T2");
    Equal((int)ExpeditionAccess.PreviousVictory,(int)m06L2Next.CheckExpeditionAccess(new ExpeditionIdentity(2,3)),"M06 L2T3 cannot skip T2");
    Equal(false,m06L2Next.AntiAirUnlocked,"M06 uplands air research not granted");
    m06L2Next.AdvanceOffline(120);
    long airGold=m06L2Next.Inventory.Get("gold").Quantity,airXp=m06L2Next.Experience;
    Equal((int)UpgradeResult.Allowed,(int)m06L2Next.TryResearchAntiAir(),"M06 uplands paid anti-air research");
    Equal(airGold-20,m06L2Next.Inventory.Get("gold").Quantity,"M06 uplands exact air research gold");
    Equal(airXp+SettlementSession.StarterResearchXp,m06L2Next.Experience,"M06 uplands exact air research XP");
    // Reserve aerial sites along both the bent ground route and direct flight
    // line. Keep the proven opening ground positions and extend the defense
    // only with additional legal placements as coins permit.
    var uplandsAirPositions=new BattlefieldPoint[]{
        new(3000,13000),new(10000,8000),new(14000,8000),new(21000,14000),
        new(8000,7000),new(17000,12000),new(23000,8000)
    };
    var uplandsGroundPositions=m06L2Positions.Concat(new BattlefieldPoint[]{
        new(3000,9500),new(8000,10000),new(8500,5500),new(11000,2500),
        new(13000,2500),new(14000,5500),new(18000,8000),new(20000,8000),
        new(23000,12000),new(12000,5500),new(1000,9500),new(19000,12500)
    }).Where(p=>uplandsAirPositions.All(q=>
    {
        var a=BattleTowerCatalog.Snap(p);
        var b=BattleTowerCatalog.Snap(q);
        return Math.Abs(a.X-b.X)>=1100 || Math.Abs(a.Z-b.Z)>=1100;
    })).ToArray();
    // A first-set active save is byte-compatible with the old rule, since
    // income has not diverged yet. Rewrap only its content version to emulate
    // the old disk snapshot; both versions must reopen with the intended rules.
    var economyFixtureStore=new SettlementSaveStore(Path.Combine(territorySaveDir,"economy-fixture-base.json"));
    economyFixtureStore.Save(m06L2Next,DateTimeOffset.UnixEpoch,0);
    var economyOwner=economyFixtureStore.Load()!.Session;
    var economyRun=economyOwner.BeginExpedition(new ExpeditionIdentity(2,2))!;
    Equal(60,economyRun.Plan.LaterSetKillCoinPercent,"M06 new run selects reduced income");
    Equal((int)TowerPlacementResult.Allowed,(int)economyRun.TryPlaceTower(StarterCommander.Id,new(4500,9000)),"M06 version witness commander");
    Equal(true,economyRun.StartWave(),"M06 version witness starts");
    economyRun.AdvanceHost(TimeSpan.FromMilliseconds(175));
    string economyNewPath=Path.Combine(territorySaveDir,"economy-new.json"),economyOldPath=Path.Combine(territorySaveDir,"economy-old.json");
    new SettlementSaveStore(economyNewPath).Save(economyOwner,DateTimeOffset.UnixEpoch,0);
    var economyEnvelope=System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(economyNewPath))!.AsObject();
    var economyPayload=System.Text.Json.Nodes.JsonNode.Parse(Convert.FromBase64String(economyEnvelope["Payload"]!.GetValue<string>()))!.AsObject();
    economyPayload["State"]!["Expedition"]!["Run"]!["ContentVersion"]=ExpeditionCatalog.LevelTwoTierTwoVersion;
    byte[] economyBytes=System.Text.Encoding.UTF8.GetBytes(economyPayload.ToJsonString());
    economyEnvelope["Payload"]=Convert.ToBase64String(economyBytes);
    economyEnvelope["Sha256"]=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(economyBytes));
    File.WriteAllText(economyOldPath,economyEnvelope.ToJsonString());
    var economyOldOwner=new SettlementSaveStore(economyOldPath).Load()!.Session;
    var economyNewOwner=new SettlementSaveStore(economyNewPath).Load()!.Session;
    Equal(100,economyOldOwner.OwnedExpedition!.Plan.LaterSetKillCoinPercent,"M06 old disk version retains original income");
    Equal(60,economyNewOwner.OwnedExpedition!.Plan.LaterSetKillCoinPercent,"M06 new disk version retains reduced income");
    Equal(economyOldOwner.OwnedExpedition.EncounterTick,economyNewOwner.OwnedExpedition.EncounterTick,"M06 same first-set cursor");
    Equal(true,economyOldOwner.OwnedExpedition.ActiveEnemies.SequenceEqual(economyNewOwner.OwnedExpedition.ActiveEnemies),"M06 same first-set active enemies");
    Equal(economyOldOwner.OwnedExpedition.AdvanceHost(TimeSpan.FromMilliseconds(25)),economyNewOwner.OwnedExpedition.AdvanceHost(TimeSpan.FromMilliseconds(25)),"M06 same restored fraction");
    var uplandsOwner=m06L2Next;
    for(int tier=2;tier<=5;tier++)
    {
        Equal((int)ExpeditionAccess.Allowed,(int)uplandsOwner.CheckExpeditionAccess(new ExpeditionIdentity(2,tier)),"M06 earned uplands next tier");
        if(tier<5)
            Equal((int)ExpeditionAccess.PreviousVictory,(int)uplandsOwner.CheckExpeditionAccess(new ExpeditionIdentity(2,tier+1)),"M06 uplands no skipped tier");
        var won=WinM06(uplandsOwner,new(2,tier),uplandsGroundPositions,uplandsAirPositions);
        Equal(ExpeditionCatalog.Find(new(2,tier))!.Plan!.ContentVersion,won.Plan.ContentVersion,"M06 owned uplands exact plan");
        Equal(true,won.Towers.Any(t=>t.TypeId==BattleTowerCatalog.AntiAir.Id && t.Kills>0),"M06 uplands actual flying kills");
        Equal(0,uplandsOwner.HighestStarterVictory,"M06 uplands cannot grant L1 victory");
        var wonStore=new SettlementSaveStore(Path.Combine(territorySaveDir,$"m06-l2t{tier}-won.json"));
        Equal(1L,wonStore.Save(uplandsOwner,DateTimeOffset.UnixEpoch,0),"M06 save terminal uplands tier");
        var uplandsRestored=wonStore.Load()!.Session;
        Equal(2,uplandsRestored.OwnedExpeditionLevel,"M06 restored uplands level");
        Equal(tier,uplandsRestored.OwnedExpeditionTier,"M06 restored uplands tier");
        Equal((int)ExpeditionPhase.Completed,(int)uplandsRestored.OwnedExpedition!.Phase,"M06 restored uplands completion");
        Equal(uplandsOwner.Fingerprint(),uplandsRestored.Fingerprint(),"M06 uplands terminal exact ledger restore");
        Equal(false,uplandsRestored.SyncExpeditionRewards(),"M06 uplands restored rewards cannot duplicate");
        Equal(true,uplandsRestored.FinishExpedition(),"M06 uplands restored return");
        Equal(tier,uplandsRestored.HighestExpeditionVictory(2),"M06 durable uplands earned victory");
        Equal(0,uplandsRestored.HighestStarterVictory,"M06 durable independent uplands progress");
        uplandsOwner=uplandsRestored;
    }
    Equal((int)ExpeditionAccess.PreviousVictory,(int)uplandsOwner.CheckExpeditionAccess(new ExpeditionIdentity(1,2)),"M06 full L2 cannot unlock L1T2");
    for(int tier=1;tier<=5;tier++)
        Equal((int)ExpeditionAccess.Allowed,(int)uplandsOwner.CheckExpeditionAccess(new ExpeditionIdentity(2,tier)),"M06 completed uplands replay availability");
    var uplandsCompleteStore=new SettlementSaveStore(Path.Combine(territorySaveDir,"m06-l2-complete.json"));
    Equal(1L,uplandsCompleteStore.Save(uplandsOwner,DateTimeOffset.UnixEpoch,0),"M06 save returned full uplands campaign");
    Equal(uplandsOwner.Fingerprint(),uplandsCompleteStore.Load()!.Session.Fingerprint(),"M06 full uplands returned ledger exact disk restore");
    Console.WriteLine("TOWER_M06_L2_FULL_CAMPAIGN_OK");

    // The independently cloned earned L1T2 settlement can now attempt L1T3.
    // Keep additional air positions reserved from the ordinary placement list.
    var m06L1Owner=m06Base.Load()!.Session;
    // Explicitly reserve all three air footprints and the commander.
    var reservedM06=new BattlefieldPoint[]{new(2000,4500),new(10000,4500),new(19000,5500),new(4000,1500)};
    var m06L1Positions=campaignPositions.Where(p=>reservedM06.All(q=>Math.Abs(p.X-q.X)>=1100 ||
        Math.Abs(p.Z-q.Z)>=1100)).Concat(new BattlefieldPoint[]{new(15000,10500),new(16000,13500),
            new(20000,8500),new(23000,5500),new(13000,13500)}).ToArray();
    var m06L1Victory=WinM06(m06L1Owner,new(1,3),m06L1Positions);
    Equal(true,m06L1Victory.Towers.Any(t=>t.TypeId==BattleTowerCatalog.AntiAir.Id && t.Kills>0),"M06 L1T3 actual flying kills");
    Equal(3,m06L1Owner.HighestStarterVictory,"M06 L1T3 advances legacy L1 projection");
    Equal(0,m06L1Owner.HighestExpeditionVictory(2),"M06 L1T3 does not grant L2");
    Equal(true,m06L1Owner.FinishExpedition(),"M06 L1T3 return");
    var m06L1WonStore=new SettlementSaveStore(Path.Combine(territorySaveDir,"m06-l1t3-won.json"));
    Equal(1L,m06L1WonStore.Save(m06L1Owner,DateTimeOffset.UnixEpoch,0),"M06 L1T3 save");
    Equal(3,m06L1WonStore.Load()!.Session.HighestStarterVictory,"M06 L1T3 durable victory");
    var m06T4Owner=m06L1WonStore.Load()!.Session;
    Equal((int)ExpeditionAccess.Allowed,(int)m06T4Owner.CheckExpeditionAccess(new ExpeditionIdentity(1,4)),"M06 earned T3 unlocks authored T4");
    Equal((int)ExpeditionAccess.PreviousVictory,(int)m06T4Owner.CheckExpeditionAccess(new ExpeditionIdentity(1,5)),"M06 T5 cannot skip T4");
    // Progression must be earned through ordinary owned combat, then carried
    // through actual saves. Neither a synthetic victory nor an injected ledger
    // is permitted to grant access to the last two tiers.
    var m06T4Victory=WinM06(m06T4Owner,new(1,4),m06L1Positions);
    Equal(ExpeditionCatalog.TierFourVersion+ExpeditionCatalog.EconomyRevisionSuffix,m06T4Victory.Plan.ContentVersion,"M06 T4 owned exact plan");
    Equal(true,m06T4Victory.Towers.Any(t=>t.TypeId==BattleTowerCatalog.AntiAir.Id && t.Kills>0),"M06 T4 actual flying kills");
    var m06T4Store=new SettlementSaveStore(Path.Combine(territorySaveDir,"m06-l1t4-won.json"));
    Equal(1L,m06T4Store.Save(m06T4Owner,DateTimeOffset.UnixEpoch,0),"M06 save terminal T4");
    var m06T4Won=m06T4Store.Load()!.Session;
    Equal(4,m06T4Won.OwnedExpeditionTier,"M06 T4 terminal identity restored");
    Equal((int)ExpeditionPhase.Completed,(int)m06T4Won.OwnedExpedition!.Phase,"M06 T4 terminal phase restored");
    Equal(false,m06T4Won.SyncExpeditionRewards(),"M06 T4 reopened receipts cannot duplicate");
    Equal(true,m06T4Won.FinishExpedition(),"M06 T4 restored return");
    Equal(4,m06T4Won.HighestStarterVictory,"M06 T4 durable earned victory");
    Equal((int)ExpeditionAccess.Allowed,(int)m06T4Won.CheckExpeditionAccess(new ExpeditionIdentity(1,5)),"M06 earned T4 unlocks T5");
    var m06T5Victory=WinM06(m06T4Won,new(1,5),m06L1Positions);
    Equal(ExpeditionCatalog.TierFiveVersion+ExpeditionCatalog.EconomyRevisionSuffix,m06T5Victory.Plan.ContentVersion,"M06 T5 owned exact plan");
    Equal(true,m06T5Victory.Towers.Any(t=>t.TypeId==BattleTowerCatalog.AntiAir.Id && t.Kills>0),"M06 T5 actual flying kills");
    Equal(0,m06T4Won.HighestExpeditionVictory(2),"M06 L1 campaign never grants L2");
    var m06T5Store=new SettlementSaveStore(Path.Combine(territorySaveDir,"m06-l1t5-won.json"));
    Equal(1L,m06T5Store.Save(m06T4Won,DateTimeOffset.UnixEpoch,0),"M06 save terminal T5");
    var m06T5Won=m06T5Store.Load()!.Session;
    Equal(5,m06T5Won.OwnedExpeditionTier,"M06 T5 terminal identity restored");
    Equal((int)ExpeditionPhase.Completed,(int)m06T5Won.OwnedExpedition!.Phase,"M06 T5 terminal phase restored");
    Equal(m06T4Won.Fingerprint(),m06T5Won.Fingerprint(),"M06 T5 terminal ledger exact disk restore");
    Equal(false,m06T5Won.SyncExpeditionRewards(),"M06 T5 reopened receipts cannot duplicate");
    Equal(true,m06T5Won.FinishExpedition(),"M06 T5 restored return");
    Equal(5,m06T5Won.HighestStarterVictory,"M06 T5 highest L1 victory durable");
    Equal(0,m06T5Won.HighestExpeditionVictory(2),"M06 complete L1 never grants L2");
    Equal((int)ExpeditionAccess.Unknown,(int)m06T5Won.CheckExpeditionAccess(new ExpeditionIdentity(1,6)),"M06 no sixth tier");
    for(int tier=1;tier<=5;tier++)
        Equal((int)ExpeditionAccess.Allowed,(int)m06T5Won.CheckExpeditionAccess(new ExpeditionIdentity(1,tier)),"M06 completed tier replay available");
    var m06L1CompleteStore=new SettlementSaveStore(Path.Combine(territorySaveDir,"m06-l1-complete.json"));
    Equal(1L,m06L1CompleteStore.Save(m06T5Won,DateTimeOffset.UnixEpoch,0),"M06 save returned full L1 campaign");
    Equal(m06T5Won.Fingerprint(),m06L1CompleteStore.Load()!.Session.Fingerprint(),"M06 full L1 returned ledger exact disk restore");
    Console.WriteLine("TOWER_M06_L1_FULL_CAMPAIGN_OK");
    Console.WriteLine("TOWER_M06_EARNED_LEVEL_VICTORIES_OK");

    // Compare candidate content against the same actual campaign strategy,
    // using captured earned HQ/research values without owning or issuing rewards.
    foreach(var candidateEntry in ExpeditionCatalog.Entries.Where(e=>
        e.Identity.Level==1?e.Identity.Tier>=3:e.Identity.Tier>=2))
    {
        var identity=candidateEntry.Identity;
        var currentPlan=candidateEntry.Plan!;
        var source=ExpeditionCatalog.RestorePlan(identity,currentPlan.ContentVersion[..^ExpeditionCatalog.EconomyRevisionSuffix.Length]);
        Equal(60,currentPlan.LaterSetKillCoinPercent,"M06 live later economy");
        Equal(100,source.LaterSetKillCoinPercent,"M06 preserved original economy");
        var witness=identity.Level==1?m06L1Victory:m06L2Victory;
        var positions=identity.Level==1?m06L1Positions:uplandsGroundPositions;
        var airSites=identity.Level==1?new BattlefieldPoint[]{new(2000,4500),new(10000,4500),new(19000,5500)}:uplandsAirPositions;
        var profiles=new[]{"baseline","lower-coins","stronger-bosses","combined",
            "live-control","dense-waves","armored-waves","combined-pressure","mortar-mix"};
        foreach(string profile in profiles)
        {
            bool mortarMix=profile=="mortar-mix";
            bool pressure=mortarMix || profile is "live-control" or "dense-waves" or "armored-waves" or "combined-pressure";
            var plan=mortarMix?currentPlan:pressure?CombatBalanceCandidates.BuildPressure(currentPlan,profile):CombatBalanceCandidates.Build(source,profile);
            Equal(source.OrdinaryWaveCount,plan.OrdinaryWaveCount,"M06 candidate ordinary count");
            Equal(source.Encounters.Count,plan.Encounters.Count,"M06 candidate encounter count");
            Equal(true,source.Route.Points.SequenceEqual(plan.Route.Points),"M06 candidate route preserved");
            Equal(true,source.Obstacles.SequenceEqual(plan.Obstacles),"M06 candidate obstacles preserved");
            if(profile is not ("baseline" or "live-control" or "mortar-mix"))
                Throws<FormatException>(()=>ExpeditionCatalog.RestorePlan(identity,plan.ContentVersion),"M06 candidate cannot restore as live content");
            if(pressure)Equal(currentPlan.LaterSetKillCoinPercent,plan.LaterSetKillCoinPercent,"M06 pressure current coin policy");
            long maxKillCoins=0,sourceKillCoins=0;
            for(int index=0;index<source.Encounters.Count;index++)
            {
                var original=source.Encounters[index];var variant=plan.Encounters[index];
                Equal(original.Final,variant.Final,"M06 candidate final flag");
                Equal(original.MiniBoss,variant.MiniBoss,"M06 candidate mini flag");
                Equal(original.CompletionCoins,variant.CompletionCoins,"M06 candidate wave income preserved");
                Equal(original.Spawns.Count,variant.Spawns.Count,"M06 candidate spawn count");
                for(int n=0;n<original.Spawns.Count;n++)
                {
                    var a=original.Spawns[n];var b=variant.Spawns[n];
                    var old=source.Enemies[a.EnemyId];var changed=plan.Enemies[b.EnemyId];
                    bool laterOrdinary=index>=11 && !original.Final && !original.MiniBoss;
                    bool dense=pressure && laterOrdinary && (profile is "dense-waves" or "combined-pressure");
                    Equal(dense?a.Tick*55/100:a.Tick,b.Tick,"M06 candidate schedule");
                    Equal(old.MovementPerTick,changed.MovementPerTick,"M06 candidate movement speed");
                    Equal((int)old.Movement,(int)changed.Movement,"M06 candidate movement category");
                    Equal(old.FinalBoss,changed.FinalBoss,"M06 candidate final identity");
                    Equal(old.MiniBoss,changed.MiniBoss,"M06 candidate mini identity");
                    if(pressure)
                    {
                        if(!laterOrdinary || profile is "live-control" or "dense-waves" or "mortar-mix")
                            Equal(old,changed,"M06 pressure unchanged enemy");
                        else
                        {
                            Equal((old.Health*150+99)/100,changed.Health,"M06 pressure ordinary health");
                            Equal((old.Shield*125+99)/100,changed.Shield,"M06 pressure ordinary shield");
                            Equal(old.Armor>0?old.Armor+1:0,changed.Armor,"M06 pressure armor");
                            Equal(old.KillCoins,changed.KillCoins,"M06 pressure base coins unchanged");
                            Equal(old.RegenerationPerSecond,changed.RegenerationPerSecond,"M06 pressure regeneration unchanged");
                            Equal(old.MaximumBreachDamage,changed.MaximumBreachDamage,"M06 pressure breach unchanged");
                        }
                        Equal(currentPlan.BaseKillCoinsAt(index,a.EnemyId),plan.BaseKillCoinsAt(index,b.EnemyId),"M06 pressure exact income");
                    }
                    else if(index<11)Equal(old,changed,"M06 candidate opening unchanged");
                    else
                    {
                        bool cut=profile is "lower-coins" or "combined";
                        bool stronger=old.IsBoss && (profile is "stronger-bosses" or "combined");
                        Equal(cut && old.KillCoins>0?Math.Max(1,old.KillCoins*60/100):old.KillCoins,changed.KillCoins,"M06 candidate coin curve");
                        Equal(stronger?(old.Health*150+99)/100:old.Health,changed.Health,"M06 candidate boss health");
                        Equal(stronger?(old.Shield*125+99)/100:old.Shield,changed.Shield,"M06 candidate boss shield");
                    }
                    Equal(a.EnemyId,currentPlan.Encounters[index].Spawns[n].EnemyId,"M06 live enemy identity unchanged");
                    Equal(old,currentPlan.Enemies[a.EnemyId],"M06 live enemy stats unchanged");
                    Equal(index<11 || old.KillCoins==0?old.KillCoins:Math.Max(1,old.KillCoins*60/100),
                        currentPlan.BaseKillCoinsAt(index,a.EnemyId),"M06 live per-encounter income matches candidate");
                    sourceKillCoins+=witness.Headquarters.KillCoins(pressure?currentPlan.BaseKillCoinsAt(index,a.EnemyId):old.KillCoins);
                    maxKillCoins+=witness.Headquarters.KillCoins(plan.BaseKillCoinsAt(index,b.EnemyId));
                }
            }
            if(profile is "lower-coins" or "combined")Equal(true,maxKillCoins<sourceKillCoins,"M06 candidate coin bound reduced");
            else Equal(sourceKillCoins,maxKillCoins,"M06 candidate boss-only coin bound unchanged");
            var loadout=mortarMix?new[]{BattleTowerCatalog.Starter.Id,BattleTowerCatalog.AntiAir.Id,BattleTowerCatalog.MortarPreview.Id}
                :new[]{BattleTowerCatalog.Starter.Id,BattleTowerCatalog.AntiAir.Id};
            var simulated=new ExpeditionRun(plan,selectedLoadout:loadout,
                permanentTierSnapshot:new Dictionary<string,TowerTiers>{{BattleTowerCatalog.Starter.Id,witness.UnlockedTiers(BattleTowerCatalog.Starter.Id)}},
                headquarters:witness.Headquarters,previewRewards:true,starterCommander:true);
            var commander=identity.Level==2?new BattlefieldPoint(4500,9000):new BattlefieldPoint(4000,1500);
            Equal((int)TowerPlacementResult.Allowed,(int)simulated.TryPlaceTower(StarterCommander.Id,commander),"M06 candidate commander");
            int ai=0,ground=0,minHp=simulated.Health,minSampledHp=simulated.Health,peakActive=0;
            long elapsedTicks=0;
            if(identity.Level==1)
                Equal((int)TowerPlacementResult.Allowed,(int)simulated.TryPlaceTower(BattleTowerCatalog.AntiAir.Id,airSites[ai++]),"M06 candidate initial air defense");
            while(!simulated.IsTerminal)
            {
                if(simulated.EncounterIndex>=(identity.Level==2?8:6))
                    while(ai<airSites.Length && simulated.Coins>=BattleTowerCatalog.AntiAir.Cost)
                        Equal((int)TowerPlacementResult.Allowed,(int)simulated.TryPlaceTower(BattleTowerCatalog.AntiAir.Id,airSites[ai++]),"M06 candidate paid air defense");
                while(ground<positions.Length)
                {
                    // Hold route sites and anti-air strategy constant, but
                    // every third ground position after the opening three
                    // uses the more expensive indirect-fire candidate.
                    var type=mortarMix && ground>=3 && ground%3==0?BattleTowerCatalog.MortarPreview:BattleTowerCatalog.Starter;
                    if(simulated.Coins<type.Cost)break;
                    simulated.TryPlaceTower(type.Id,positions[ground++]);
                }
                foreach(var tower in simulated.Towers.ToArray())
                    for(int branch=0;branch<2;branch++)
                        if(simulated.CheckTowerUpgrade(tower.Id,branch)==TowerUpgradeResult.Allowed)
                            Equal((int)TowerUpgradeResult.Allowed,(int)simulated.TryUpgradeTower(tower.Id,branch),"M06 candidate paid upgrade");
                Equal(true,simulated.StartWave(),"M06 candidate start encounter");
                long ticks=0;
                if(pressure)
                {
                    // Boundary HP can hide leaks followed by regeneration.
                    // Sample at each simulation tick for exact observed minimum.
                    for(int sample=0;sample<1000 && simulated.Phase==ExpeditionPhase.Active;sample++)
                    {
                        ticks+=simulated.AdvanceHost(TimeSpan.FromMilliseconds(100));
                        minSampledHp=Math.Min(minSampledHp,simulated.Health);
                        peakActive=Math.Max(peakActive,simulated.ActiveEnemies.Count);
                    }
                }
                else ticks=simulated.AdvanceHost(TimeSpan.FromSeconds(100));
                Equal(true,ticks>0 && simulated.Phase!=ExpeditionPhase.Active,"M06 candidate bounded encounter");
                elapsedTicks+=ticks;minHp=Math.Min(minHp,simulated.Health);
                long killCoins=simulated.Towers.Sum(t=>t.CoinsEarned);
                Equal(true,killCoins<=maxKillCoins,"M06 candidate income bound");
                Equal((long)BattleTowerCatalog.PreviewStartingCoins+killCoins+simulated.WaveCoinsEarned,
                    (long)simulated.Coins+simulated.Towers.Sum(t=>(long)t.InvestedCoins),"M06 candidate coin conservation");
            }
            if(profile is "baseline" or "lower-coins" or "live-control")
                Equal((int)ExpeditionPhase.Completed,(int)simulated.Phase,"M06 candidate verified victory");
            if(profile is "lower-coins" or "live-control")
            {
                if(identity.Level==1 && identity.Tier is 3 or 5)
                {
                    var earned=identity.Tier==3?m06L1Victory:m06T5Victory;
                    Equal(earned.Coins,simulated.Coins,"M06 reduced candidate matches live earned coins");
                    Equal(earned.Health,simulated.Health,"M06 reduced candidate matches live earned health");
                }
            }
            if(mortarMix)
            {
                var mortars=simulated.Towers.Where(t=>t.TypeId==BattleTowerCatalog.MortarPreview.Id).ToArray();
                Console.WriteLine($"TOWER_M06_MORTAR_MATRIX level={identity.Level} tier={identity.Tier} phase={simulated.Phase} completed={simulated.CompletedEncounters} ticks={elapsedTicks} hp={simulated.Health} minTickHp={minSampledHp} coins={simulated.Coins} mortars={mortars.Length} mortarKills={mortars.Sum(t=>t.Kills)} mortarDamage={mortars.Sum(t=>t.DamageDealt)} mortarInvestment={mortars.Sum(t=>(long)t.InvestedCoins)}");
            }
            if(pressure)
                Console.WriteLine($"TOWER_M06_PRESSURE level={identity.Level} tier={identity.Tier} profile={profile} completed={simulated.CompletedEncounters} phase={simulated.Phase} ticks={elapsedTicks} hp={simulated.Health} minTickHp={minSampledHp} peakActive={peakActive} coins={simulated.Coins} invested={simulated.Towers.Sum(t=>(long)t.InvestedCoins)} kills={simulated.Towers.Sum(t=>t.Kills)} airKills={simulated.Towers.Where(t=>t.TypeId==BattleTowerCatalog.AntiAir.Id).Sum(t=>t.Kills)}");
            Console.WriteLine($"TOWER_M06_CANDIDATE level={identity.Level} tier={identity.Tier} profile={profile} completed={simulated.CompletedEncounters} phase={simulated.Phase} ticks={elapsedTicks} hp={simulated.Health} minBoundaryHp={minHp} coins={simulated.Coins} invested={simulated.Towers.Sum(t=>(long)t.InvestedCoins)} killCoins={simulated.Towers.Sum(t=>t.CoinsEarned)} maxKillCoins={maxKillCoins} waveCoins={simulated.WaveCoinsEarned} towers={simulated.Towers.Count}");
        }
    }
    Console.WriteLine("TOWER_M06_CANDIDATE_MATRIX_OK");


    var territoryStore=new SettlementSaveStore(Path.Combine(territorySaveDir,"civilization.json"));
    Equal(1L,territoryStore.Save(campaign,DateTimeOffset.UnixEpoch,0),"territory earned campaign base");
    var buyer=territoryStore.Load()!.Session;
    Equal(1,buyer.Territories.OwnedPlots.Count,"territory new schema home only");
    var eastDeposit=buyer.Territories.Plots.Single(p=>p.Plot==eastPlot).Deposit;
    var eastNeighbors=new[]{new SettlementTile(eastDeposit.Tile.X+1,eastDeposit.Tile.Z),
        new SettlementTile(eastDeposit.Tile.X-1,eastDeposit.Tile.Z),
        new SettlementTile(eastDeposit.Tile.X,eastDeposit.Tile.Z+1),
        new SettlementTile(eastDeposit.Tile.X,eastDeposit.Tile.Z-1)};
    var eastBuild=eastNeighbors.First(p=>buyer.Region.TerrainAt(p)==SettlementTerrain.Grass);
    var eastClear=Enumerable.Range(16,16).SelectMany(px=>Enumerable.Range(0,16).Select(pz=>new SettlementTile(px,pz)))
        .First(p=>buyer.Region.TerrainAt(p)==SettlementTerrain.Vegetation);
    string eastType=eastDeposit.ResourceId switch {"wood"=>"lumber","stone"=>"quarry","copper"=>"copper-mine","iron"=>"iron-mine",_=>throw new InvalidOperationException("Unexpected preview deposit")};
    Equal((int)PlacementResult.Unowned,(int)buyer.CheckPlacement(eastBuild,1,1,false),"territory pre-purchase build locked");
    Equal(false,buyer.TryClear(eastClear),"territory unowned clearing rejected");
    Equal(6,buyer.ExtractionLimit,"territory starting extractor limit");
    string buyerBefore=buyer.Fingerprint();
    Equal((int)TerritoryPurchaseStatus.OfflineWarningRequired,(int)buyer.TryPurchaseTerritory(eastPlot),"territory live warning");
    Equal(buyerBefore,buyer.Fingerprint(),"territory live warning no mutation");
    var lockedBuyerRun=buyer.BeginStarterExpedition()??throw new InvalidOperationException("territory buyer expedition refused");
    Equal((int)TerritoryPurchaseStatus.ManagementLocked,(int)buyer.TryPurchaseTerritory(eastPlot,true),"territory live management locked");
    lockedBuyerRun.Withdraw();buyer.FinishExpedition();
    long buyerXp=buyer.Experience,buyerKeys=buyer.Keys,buyerGold=buyer.Inventory.Get("gold").Quantity;
    Equal((int)TerritoryPurchaseStatus.Allowed,(int)buyer.TryPurchaseTerritory(eastPlot,true),"territory live paid purchase");
    Equal(6L,buyer.Gems,"territory real gem debit");
    Equal(true,buyer.Region.OwnsTile(eastBuild),"territory owned placement available");
    Equal(7,buyer.ExtractionLimit,"territory extractor allowance expands by one");
    Equal((int)PlacementResult.ProtectedDeposit,(int)buyer.CheckPlacement(eastDeposit.Tile,1,1,false),"territory new deposit protected");
    Equal((int)PlacementResult.Allowed,(int)buyer.CheckPlacement(eastBuild,1,1,false),"territory grass buildable");
    Equal(true,buyer.TryClear(eastClear),"territory purchased vegetation clearing");
    Equal((int)SettlementTerrain.Grass,(int)buyer.Region.TerrainAt(eastClear),"territory cleared terrain");
    buyer.AdvanceOffline(120);
    Equal((int)BuildResult.Allowed,(int)buyer.TryBuild(eastType,eastBuild),"territory paid expansion extractor");
    var eastBuilding=buyer.BuildingAt(eastBuild)!;
    Equal(eastDeposit.Id,eastBuilding.DepositId,"territory owned deposit binding");
    buyer.AdvanceOffline(60);
    // Wood/stone can already be at capacity; assert real extraction when
    // opening stock allows, otherwise retain the unchanged capped stock.
    Equal(true,buyer.Inventory.Get(eastDeposit.ResourceId).Quantity>0,"territory resource available after extraction");
    Equal((int)TerritoryPurchaseStatus.Allowed,(int)buyer.TryPurchaseTerritory(specialPlot,true),"territory live special victory purchase");
    Equal(4L,buyer.Gems,"territory special gem debit");
    // The fixed prototype southeast deposit is iron at 126% for the legacy seed.
    var richDeposit=buyer.Territories.Plots.Single(p=>p.Plot==specialPlot).Deposit;
    Equal("iron",richDeposit.ResourceId,"richness witness iron deposit");
    Equal(126,buyer.DepositRichnessPercent(richDeposit.Id),"richness deterministic percent");
    var richTile=new[]{new SettlementTile(richDeposit.Tile.X+1,richDeposit.Tile.Z),
        new SettlementTile(richDeposit.Tile.X-1,richDeposit.Tile.Z),new SettlementTile(richDeposit.Tile.X,richDeposit.Tile.Z+1),
        new SettlementTile(richDeposit.Tile.X,richDeposit.Tile.Z-1)}.First(p=>buyer.Region.TerrainAt(p)==SettlementTerrain.Grass);
    buyer.AdvanceOffline(120);
    Equal((int)BuildResult.Allowed,(int)buyer.TryBuild("iron-mine",richTile),"richness paid extractor");
    long richId=buyer.BuildingAt(richTile)!.Id;
    long richOpening=buyer.Inventory.Get("iron").Quantity;
    for(int i=0;i<4;i++)buyer.AdvanceOneSecond();
    Equal(richOpening+1,buyer.Inventory.Get("iron").Quantity,"richness first cycle whole output");
    Equal(26,buyer.BuildingAt(richTile)!.RichnessCarry,"richness fraction carried");
    var richStore=new SettlementSaveStore(Path.Combine(territorySaveDir,"richness.json"));
    Equal(1L,richStore.Save(buyer,DateTimeOffset.UnixEpoch,0),"richness fractional checkpoint");
    var richOffline=richStore.Load()!.Session;
    Equal(buyer.Fingerprint(),richOffline.Fingerprint(),"richness fraction durable");
    for(int i=0;i<12;i++)buyer.AdvanceOneSecond();
    richOffline.AdvanceOffline(12);
    Equal(richOpening+5,buyer.Inventory.Get("iron").Quantity,"richness four cycles yield five");
    Equal(4,buyer.BuildingAt(richTile)!.RichnessCarry,"richness exact fractional remainder");
    Equal(buyer.Fingerprint(),richOffline.Fingerprint(),"richness active offline parity");
    for(int i=0;i<120;i++)buyer.AdvanceOneSecond();
    richOffline.AdvanceOffline(120);
    Equal(buyer.Fingerprint(),richOffline.Fingerprint(),"richness capacity and offline skip parity");
    Equal(buyer.Inventory.Get("iron").Capacity!.Value,buyer.Inventory.Get("iron").Quantity,"richness capped output");
    int cappedCarry=buyer.BuildingAt(richTile)!.RichnessCarry;
    long cappedLifetime=buyer.BuildingAt(richTile)!.LifetimeOutput;
    var cappedReport=buyer.AdvanceOffline(3600);
    Equal(3600L,cappedReport.SimulatedSeconds+cappedReport.SkippedIdleSeconds,"richness capped elapsed accounting");
    Equal(cappedCarry,buyer.BuildingAt(richTile)!.RichnessCarry,"richness full storage does not accrue");
    Equal(cappedLifetime,buyer.BuildingAt(richTile)!.LifetimeOutput,"richness full storage no output");
    var legacyRich=new SettlementSaveStore(HistoricalSave(Path.Combine(territorySaveDir,"richness.json"),
        Path.Combine(territorySaveDir,"legacy15.json"),15)).Load()!.Session;
    Equal(0,legacyRich.BuildingAt(richTile)!.RichnessCarry,"richness legacy migration no retroactive carry");
    Equal(richOpening+1,legacyRich.Inventory.Get("iron").Quantity,"richness legacy preserves credited stock");
    var forgedRich=new SettlementSaveStore(HistoricalSave(Path.Combine(territorySaveDir,"richness.json"),
        Path.Combine(territorySaveDir,"forged15.json"),15,retainFutureFlags:true));
    Throws<InvalidDataException>(()=>forgedRich.Load(),"richness legacy future carry rejected");
    // Consolidated earned expansion + richness + event + persistence witness.
    // Use an independent campaign copy, not the already capped rich extractor.
    var combined=territoryStore.Load()!.Session;
    Equal((int)TerritoryPurchaseStatus.Allowed,(int)combined.TryPurchaseTerritory(eastPlot,true),"M05 QC ordinary expansion");
    Equal((int)TerritoryPurchaseStatus.Allowed,(int)combined.TryPurchaseTerritory(specialPlot,true),"M05 QC special expansion");
    // Base iron storage is only six units. Pay for a warehouse so this
    // witness can verify the full uncapped 7.56-unit expectation.
    Equal((int)BuildResult.Allowed,(int)combined.TryBuild("raw-warehouse",new(6,5)),"M05 QC paid storage expansion");
    Equal(18L,combined.Inventory.Get("iron").Capacity!.Value,"M05 QC expanded iron capacity");
    long toEvent=SettlementEvents.IntervalSeconds-combined.EventElapsedSeconds%SettlementEvents.IntervalSeconds;
    combined.AdvanceOffline(toEvent);
    Equal(true,combined.EventWindow.Active,"M05 QC event starts on owned expansion");
    Equal((int)BuildResult.Allowed,(int)combined.TryBuild("iron-mine",richTile),"M05 QC paid rich extractor during event");
    long combinedId=combined.BuildingAt(richTile)!.Id;
    long combinedOpening=combined.Inventory.Get("iron").Quantity;
    Equal(true,combined.Inventory.Get("iron").Capacity!.Value-combinedOpening>=8,"M05 QC uncapped test headroom");
    for(int i=0;i<10;i++)combined.AdvanceOneSecond();
    Equal(combinedOpening+3,combined.Inventory.Get("iron").Quantity,"M05 QC twelve work seconds at 126 percent");
    Equal(78,combined.BuildingAt(richTile)!.RichnessCarry,"M05 QC event and richness fraction");
    var combinedPath=Path.Combine(territorySaveDir,"combined-event.json");
    var combinedStore=new SettlementSaveStore(combinedPath);
    Equal(1L,combinedStore.Save(combined,DateTimeOffset.UnixEpoch,0),"M05 QC combined checkpoint");
    var combinedOffline=combinedStore.Load()!.Session;
    Equal(combined.Fingerprint(),combinedOffline.Fingerprint(),"M05 QC exact checkpoint all reducers");
    // Relocation within one deposit preserves the fraction, without charging
    // or generating materials; permit clearing if required using normal rules.
    var alternate=new[]{new SettlementTile(richDeposit.Tile.X+1,richDeposit.Tile.Z),
        new SettlementTile(richDeposit.Tile.X-1,richDeposit.Tile.Z),
        new SettlementTile(richDeposit.Tile.X,richDeposit.Tile.Z+1),
        new SettlementTile(richDeposit.Tile.X,richDeposit.Tile.Z-1)}
        .First(p=>p!=richTile && combined.Region.TerrainAt(p) is SettlementTerrain.Grass or SettlementTerrain.Vegetation);
    if(combined.Region.TerrainAt(alternate)==SettlementTerrain.Vegetation)
    {
        Equal(true,combined.TryClear(alternate),"M05 QC alternate tile clear");
        Equal(true,combinedOffline.TryClear(alternate),"M05 QC restored alternate tile clear");
    }
    var move=new Dictionary<long,SettlementTile>{{combinedId,alternate}};
    Equal(true,combined.TryRelocate(move),"M05 QC same deposit move");
    Equal(true,combinedOffline.TryRelocate(move),"M05 QC restored same deposit move");
    Equal(78,combined.BuildingAt(alternate)!.RichnessCarry,"M05 QC same deposit carry preserved");
    for(int i=0;i<10;i++)combined.AdvanceOneSecond();
    combinedOffline.AdvanceOffline(10);
    Equal(combinedOpening+7,combined.Inventory.Get("iron").Quantity,"M05 QC combined twenty second yield");
    Equal(56,combined.BuildingAt(alternate)!.RichnessCarry,"M05 QC combined exact remainder");
    Equal(combined.Fingerprint(),combinedOffline.Fingerprint(),"M05 QC resumed event parity");
    var homeMove=new Dictionary<long,SettlementTile>{{combinedId,new(13,12)}};
    Equal(true,combined.TryRelocate(homeMove),"M05 QC relocate to central deposit");
    Equal(true,combinedOffline.TryRelocate(homeMove),"M05 QC restored relocate to central deposit");
    Equal(0,combined.BuildingAt(new(13,12))!.RichnessCarry,"M05 QC different deposit clears carry");
    Equal(100,combined.DepositRichnessPercent(combined.BuildingAt(new(13,12))!.DepositId),"M05 QC starting rate unchanged");
    for(int i=0;i<120;i++)combined.AdvanceOneSecond();
    var combinedReport=combinedOffline.AdvanceOffline(120);
    Equal(120L,combinedReport.SimulatedSeconds+combinedReport.SkippedIdleSeconds,"M05 QC exact elapsed accounting");
    Equal(false,combined.EventWindow.Active,"M05 QC bonus naturally expires");
    Equal(combined.Inventory.Get("iron").Capacity!.Value,combined.Inventory.Get("iron").Quantity,"M05 QC later production capped normally");
    Equal(combined.Fingerprint(),combinedOffline.Fingerprint(),"M05 QC relocation cap expiration parity");
    Equal(4L,combined.Gems,"M05 QC no event gem grant");
    Equal(buyerXp,combined.Experience,"M05 QC no passive XP");
    Equal(buyerKeys,combined.Keys,"M05 QC no event keys");
    Equal(buyerGold,combined.Inventory.Get("gold").Quantity,"M05 QC no event gold");
    Equal(2L,combinedStore.Save(combinedOffline,DateTimeOffset.UnixEpoch.AddSeconds(130),1),"M05 QC final save");
    Equal(combined.Fingerprint(),combinedStore.Load()!.Session.Fingerprint(),"M05 QC final combined restore");
    Console.WriteLine("TOWER_M05_TERRITORY_EVENT_QC_OK");

    // A separate fresh v2 civilization earns its own victory and buys both
    // territories. Never mutate an old checkpoint to grant the new policy.
    var climateBuyer=new SettlementSession(stagedIndustrialUnlocks:true,biomeRichness:true);
    Equal((int)BuildResult.Allowed,(int)climateBuyer.TryBuild("lumber",new(4,3)),"v2 earned lumber");
    Equal((int)BuildResult.Allowed,(int)climateBuyer.TryBuild("quarry",new(13,3)),"v2 earned quarry");
    var climateSeedRun=climateBuyer.BeginStarterExpedition()!;
    for(int wave=0;wave<2;wave++)
    {
        Equal(true,climateSeedRun.StartWave(),"v2 seed wave");
        climateSeedRun.AdvanceHost(TimeSpan.FromSeconds(30));
        Equal(true,climateBuyer.SyncExpeditionRewards(),"v2 earned wave receipt");
    }
    climateSeedRun.Withdraw();
    Equal(true,climateBuyer.FinishExpedition(),"v2 seed return");
    for(int branch=0;branch<2;branch++)
    {
        climateBuyer.AdvanceOffline(30);
        Equal((int)UpgradeResult.Allowed,(int)climateBuyer.TryResearchStarter(branch),"v2 paid tower research");
    }
    climateBuyer.AdvanceOffline(30);
    Equal((int)UpgradeResult.Allowed,(int)climateBuyer.TryUpgradeHeadquarters(),"v2 paid HQ2");
    foreach(var attribute in new[]{HeadquartersAttribute.MaximumHealth,HeadquartersAttribute.Regeneration,
        HeadquartersAttribute.TowerDamage,HeadquartersAttribute.TowerAttackSpeed,
        HeadquartersAttribute.ResourceYield,HeadquartersAttribute.EnemyCoins})
    {
        climateBuyer.AdvanceOffline(30);
        Equal((int)UpgradeResult.Allowed,(int)climateBuyer.TryUpgradeCombat(attribute),"v2 paid combat attribute");
    }
    var climateBattle=climateBuyer.BeginStarterExpedition()!;
    int climatePosition=0;
    for(int wave=0;wave<11 && !climateBattle.IsTerminal;wave++)
    {
        while(climateBattle.Coins>=BattleTowerCatalog.Starter.Cost && climatePosition<campaignPositions.Length)
            climateBattle.TryPlaceTower(BattleTowerCatalog.Starter.Id,campaignPositions[climatePosition++]);
        foreach(var tower in climateBattle.Towers.ToArray())
            for(int branch=0;branch<2;branch++)
                if(climateBattle.CheckTowerUpgrade(tower.Id,branch)==TowerUpgradeResult.Allowed)
                    climateBattle.TryUpgradeTower(tower.Id,branch);
        Equal(true,climateBattle.StartWave(),"v2 victory wave");
        climateBattle.AdvanceHost(TimeSpan.FromSeconds(100));
        Equal(true,climateBuyer.SyncExpeditionRewards(),"v2 victory receipt");
    }
    Equal((int)ExpeditionPhase.Completed,(int)climateBattle.Phase,"v2 actual authored victory");
    Equal(true,climateBuyer.FinishExpedition(),"v2 victory return");
    Equal(3L,climateBuyer.Gems,"v2 earned gems");
    var climateXp=climateBuyer.Experience;
    var climateKeys=climateBuyer.Keys;
    var climateGold=climateBuyer.Inventory.Get("gold").Quantity;
    Equal(true,climateBuyer.Territories.Reveal(specialPlot)==null,"v2 hides richness before purchase");
    Equal((int)TerritoryPurchaseStatus.Allowed,(int)climateBuyer.TryPurchaseTerritory(eastPlot,true),"v2 paid approach");
    Equal((int)TerritoryPurchaseStatus.Allowed,(int)climateBuyer.TryPurchaseTerritory(specialPlot,true),"v2 paid rocky territory");
    Equal(0L,climateBuyer.Gems,"v2 exact paid gem cost");
    var climateReveal=climateBuyer.Territories.Reveal(specialPlot)??throw new InvalidOperationException("v2 purchased reveal missing");
    int climateRate=climateReveal.RichnessPercent;
    Equal(true,climateRate>=110 && climateRate<=150,"v2 actual rocky richness range");
    Equal(climateRate,climateBuyer.DepositRichnessPercent(richDeposit.Id),"v2 live extraction uses revealed rate");
    climateBuyer.AdvanceOffline(30);
    Equal((int)BuildResult.Allowed,(int)climateBuyer.TryBuild("iron-mine",richTile),"v2 paid rich iron extractor");
    long climateOpening=climateBuyer.Inventory.Get("iron").Quantity;
    Equal(true,climateBuyer.Inventory.Get("iron").Capacity!.Value-climateOpening>=6,"v2 uncapped witness headroom");
    Equal(false,climateBuyer.EventWindow.Active,"v2 witness outside event");
    for(int sec=0;sec<4;sec++)climateBuyer.AdvanceOneSecond();
    Equal(climateOpening+climateRate/100,climateBuyer.Inventory.Get("iron").Quantity,"v2 first exact output");
    Equal(climateRate%100,climateBuyer.BuildingAt(richTile)!.RichnessCarry,"v2 first exact carry");
    var climateStore=new SettlementSaveStore(Path.Combine(territorySaveDir,"biome-v2.json"));
    Equal(1L,climateStore.Save(climateBuyer,DateTimeOffset.UnixEpoch,0),"v2 saved fractional production");
    var climateRestored=climateStore.Load()!.Session;
    Equal(TerritoryLedger.BiomeRichnessVersion,climateRestored.Territories.PolicyVersion,"v2 policy survives restore");
    Equal(climateReveal,climateRestored.Territories.Reveal(specialPlot)!,"v2 exact reveal restored");
    Equal(climateBuyer.Fingerprint(),climateRestored.Fingerprint(),"v2 full checkpoint restored");
    for(int sec=0;sec<12;sec++)climateBuyer.AdvanceOneSecond();
    climateRestored.AdvanceOffline(5);
    Equal(2L,climateStore.Save(climateRestored,DateTimeOffset.UnixEpoch.AddSeconds(5),1),"v2 split offline saved");
    climateRestored=climateStore.Load()!.Session;
    climateRestored.AdvanceOffline(7);
    Equal(climateOpening+4L*climateRate/100,climateBuyer.Inventory.Get("iron").Quantity,"v2 four exact cycle output");
    Equal(4*climateRate%100,climateBuyer.BuildingAt(richTile)!.RichnessCarry,"v2 four exact cycle carry");
    Equal(climateBuyer.Fingerprint(),climateRestored.Fingerprint(),"v2 active versus split offline restart parity");
    Equal(climateXp,climateRestored.Experience,"v2 no passive XP");
    Equal(climateKeys,climateRestored.Keys,"v2 no passive keys");
    Equal(climateGold,climateRestored.Inventory.Get("gold").Quantity,"v2 no passive gold");
    Equal(0L,climateRestored.Gems,"v2 no passive gems");
    Console.WriteLine("TOWER_M05_BIOME_RICHNESS_LIVE_OK");

    // A genuinely new v3 civilization earns both authored victories and
    // enough gems for all three western purchases without checkpoint editing.
    var cornerBuyer=new SettlementSession(stagedIndustrialUnlocks:true,specializedResources:true);
    Equal((int)BuildResult.Allowed,(int)cornerBuyer.TryBuild("lumber",new(4,3)),"v3 earned lumber");
    Equal((int)BuildResult.Allowed,(int)cornerBuyer.TryBuild("quarry",new(13,3)),"v3 earned quarry");
    var cornerSeedRun=cornerBuyer.BeginStarterExpedition()!;
    for(int wave=0;wave<2;wave++)
    {
        Equal(true,cornerSeedRun.StartWave(),"v3 seed wave");
        cornerSeedRun.AdvanceHost(TimeSpan.FromSeconds(30));
        Equal(true,cornerBuyer.SyncExpeditionRewards(),"v3 earned wave receipt");
    }
    cornerSeedRun.Withdraw();
    Equal(true,cornerBuyer.FinishExpedition(),"v3 seed return");
    for(int branch=0;branch<2;branch++)
    {
        cornerBuyer.AdvanceOffline(30);
        Equal((int)UpgradeResult.Allowed,(int)cornerBuyer.TryResearchStarter(branch),"v3 paid tower research");
    }
    cornerBuyer.AdvanceOffline(30);
    Equal((int)UpgradeResult.Allowed,(int)cornerBuyer.TryUpgradeHeadquarters(),"v3 paid HQ2");
    foreach(var attribute in new[]{HeadquartersAttribute.MaximumHealth,HeadquartersAttribute.Regeneration,
        HeadquartersAttribute.TowerDamage,HeadquartersAttribute.TowerAttackSpeed,
        HeadquartersAttribute.ResourceYield,HeadquartersAttribute.EnemyCoins})
    {
        cornerBuyer.AdvanceOffline(30);
        Equal((int)UpgradeResult.Allowed,(int)cornerBuyer.TryUpgradeCombat(attribute),"v3 paid combat attribute");
    }
    var cornerBattle=cornerBuyer.BeginStarterExpedition()!;
    int cornerPosition=0;
    for(int wave=0;wave<11 && !cornerBattle.IsTerminal;wave++)
    {
        while(cornerBattle.Coins>=BattleTowerCatalog.Starter.Cost && cornerPosition<campaignPositions.Length)
            cornerBattle.TryPlaceTower(BattleTowerCatalog.Starter.Id,campaignPositions[cornerPosition++]);
        foreach(var tower in cornerBattle.Towers.ToArray())
            for(int branch=0;branch<2;branch++)
                if(cornerBattle.CheckTowerUpgrade(tower.Id,branch)==TowerUpgradeResult.Allowed)
                    cornerBattle.TryUpgradeTower(tower.Id,branch);
        Equal(true,cornerBattle.StartWave(),"v3 victory wave");
        cornerBattle.AdvanceHost(TimeSpan.FromSeconds(100));
        Equal(true,cornerBuyer.SyncExpeditionRewards(),"v3 victory receipt");
    }
    Equal((int)ExpeditionPhase.Completed,(int)cornerBattle.Phase,"v3 actual authored victory");
    Equal(true,cornerBuyer.FinishExpedition(),"v3 victory return");
    Equal(3L,cornerBuyer.Gems,"v3 earned gems");
    cornerBuyer.AdvanceOffline(120);
    Equal((int)UpgradeResult.Allowed,(int)cornerBuyer.TryResearchAntiAir(),"v3 paid anti-air");
    var cornerT2=PlayCampaign(2,settlement:cornerBuyer);
    Equal((int)ExpeditionPhase.Completed,(int)cornerT2.Phase,"v3 earned T2 victory");
    Equal(true,cornerBuyer.FinishExpedition(),"v3 T2 return");
    Equal(7L,cornerBuyer.Gems,"v3 earned seven gems");
    Equal(3L,cornerBuyer.Keys,"v3 earned three keys");
    Equal(true,cornerBuyer.PlayerLevel>=5,"v3 earned corner level");
    long cornerXp=cornerBuyer.Experience,cornerKeys=cornerBuyer.Keys,cornerGold=cornerBuyer.Inventory.Get("gold").Quantity;
    Equal(true,cornerBuyer.Territories.Reveal(frozenPlotV3)==null && cornerBuyer.Territories.Reveal(aridPlotV3)==null,"v3 hidden corner richness");
    Equal((int)TerritoryPurchaseStatus.NotAdjacent,(int)cornerBuyer.TryPurchaseTerritory(frozenPlotV3,true),"v3 live diagonal purchase rejected");
    Equal((int)TerritoryPurchaseStatus.Allowed,(int)cornerBuyer.TryPurchaseTerritory(new(-1,0),true),"v3 paid west approach");
    Equal(6L,cornerBuyer.Gems,"v3 approach exact debit");
    Equal((int)TerritoryPurchaseStatus.OfflineWarningRequired,(int)cornerBuyer.TryPurchaseTerritory(frozenPlotV3),"v3 offline acknowledgement required");
    Equal(6L,cornerBuyer.Gems,"v3 declined purchase no debit");
    Equal((int)TerritoryPurchaseStatus.Allowed,(int)cornerBuyer.TryPurchaseTerritory(frozenPlotV3,true),"v3 paid frozen");
    Equal(4L,cornerBuyer.Gems,"v3 frozen exact debit");
    Equal((int)TerritoryPurchaseStatus.Allowed,(int)cornerBuyer.TryPurchaseTerritory(aridPlotV3,true),"v3 paid arid");
    Equal(1L,cornerBuyer.Gems,"v3 arid exact debit");
    Equal(4,cornerBuyer.Territories.OwnedPlots.Count,"v3 exact owned plots");
    var coalDepositV3=cornerBuyer.Territories.Plots.Single(p=>p.Plot==frozenPlotV3).Deposit;
    var oilDepositV3=cornerBuyer.Territories.Plots.Single(p=>p.Plot==aridPlotV3).Deposit;
    Equal("coal",coalDepositV3.ResourceId,"v3 owned coal");
    Equal("oil",oilDepositV3.ResourceId,"v3 owned oil");
    SettlementTile CornerSite(SettlementDeposit deposit)
    {
        var site=new[]{new SettlementTile(deposit.Tile.X+1,deposit.Tile.Z),new SettlementTile(deposit.Tile.X-1,deposit.Tile.Z),
            new SettlementTile(deposit.Tile.X,deposit.Tile.Z+1),new SettlementTile(deposit.Tile.X,deposit.Tile.Z-1)}
            .First(t=>cornerBuyer.Region.OwnsTile(t) && cornerBuyer.Region.TerrainAt(t)==SettlementTerrain.Grass);
        return site;
    }
    var coalSiteV3=CornerSite(coalDepositV3);
    var oilSiteV3=CornerSite(oilDepositV3);
    Equal((int)BuildResult.HeadquartersUnlock,(int)cornerBuyer.CheckBuild("oil-pump",oilSiteV3),"v3 oil gated at HQ2");
    cornerBuyer.AdvanceOffline(30);
    Equal((int)BuildResult.Allowed,(int)cornerBuyer.TryBuild("raw-warehouse",new(6,5)),"v3 paid warehouse");
    cornerBuyer.AdvanceOffline(60);
    Equal((int)UpgradeResult.Allowed,(int)cornerBuyer.TryUpgradeHeadquarters(),"v3 paid HQ3");
    cornerBuyer.AdvanceOffline(30);
    Equal((int)BuildResult.Allowed,(int)cornerBuyer.TryBuild("stone-processing-plant",new(6,6)),"v3 paid oil prerequisite");
    cornerBuyer.AdvanceOffline(60);
    Equal((int)BuildResult.Allowed,(int)cornerBuyer.TryBuild("liquid-storage-tank",new(5,5)),"v3 paid liquid storage");
    cornerBuyer.AdvanceOffline(30);
    Equal((int)BuildResult.Allowed,(int)cornerBuyer.TryBuild("oil-pump",oilSiteV3),"v3 paid specialized oil pump");
    Equal((int)BuildResult.Allowed,(int)cornerBuyer.TryBuild("coal-mine",coalSiteV3),"v3 paid specialized coal mine");
    Equal(coalDepositV3.Id,cornerBuyer.BuildingAt(coalSiteV3)!.DepositId,"v3 exact coal binding");
    Equal(oilDepositV3.Id,cornerBuyer.BuildingAt(oilSiteV3)!.DepositId,"v3 exact oil binding");
    int coalRateV3=cornerBuyer.DepositRichnessPercent(coalDepositV3.Id),oilRateV3=cornerBuyer.DepositRichnessPercent(oilDepositV3.Id);
    Equal(true,coalRateV3 is >=120 and <=150 && oilRateV3 is >=120 and <=150,"v3 corner richness range");
    Equal(0L,cornerBuyer.Inventory.Get("coal").Quantity,"v3 no coal grant");
    Equal(0L,cornerBuyer.Inventory.Get("oil").Quantity,"v3 no oil grant");
    Equal(false,cornerBuyer.EventWindow.Active,"v3 production outside event");
    var cornerStore=new SettlementSaveStore(Path.Combine(territorySaveDir,"biome-v3-live.json"));
    void CheckCornerOutput(int seconds)
    {
        foreach(var sample in new[]{(Site:coalSiteV3,Resource:"coal",Rate:coalRateV3,Interval:5),(Site:oilSiteV3,Resource:"oil",Rate:oilRateV3,Interval:6)})
        {
            int scaled=seconds/sample.Interval*sample.Rate;
            Equal((long)(scaled/100),cornerBuyer.Inventory.Get(sample.Resource).Quantity,"v3 exact "+sample.Resource+" output");
            Equal(scaled%100,cornerBuyer.BuildingAt(sample.Site)!.RichnessCarry,"v3 exact "+sample.Resource+" carry");
        }
    }
    for(int sec=0;sec<12;sec++)cornerBuyer.AdvanceOneSecond();
    CheckCornerOutput(12);
    Equal(1L,cornerStore.Save(cornerBuyer,DateTimeOffset.UnixEpoch,0),"v3 fractional production save");
    var cornerReloaded=cornerStore.Load()!.Session;
    Equal(cornerBuyer.Fingerprint(),cornerReloaded.Fingerprint(),"v3 live checkpoint exact");
    Equal(TerritoryLedger.SpecializedBiomeVersion,cornerReloaded.Territories.PolicyVersion,"v3 live policy restored");
    Equal(cornerBuyer.Territories.Reveal(frozenPlotV3)!,cornerReloaded.Territories.Reveal(frozenPlotV3)!,"v3 frozen reveal restored");
    Equal(cornerBuyer.Territories.Reveal(aridPlotV3)!,cornerReloaded.Territories.Reveal(aridPlotV3)!,"v3 arid reveal restored");
    for(int sec=0;sec<18;sec++)cornerBuyer.AdvanceOneSecond();
    cornerReloaded.AdvanceOffline(7);
    Equal(2L,cornerStore.Save(cornerReloaded,DateTimeOffset.UnixEpoch.AddSeconds(7),1),"v3 split offline save");
    cornerReloaded=cornerStore.Load()!.Session;
    cornerReloaded.AdvanceOffline(11);
    CheckCornerOutput(30);
    Equal(cornerBuyer.Fingerprint(),cornerReloaded.Fingerprint(),"v3 active versus split offline restart parity");
    Equal(cornerXp,cornerReloaded.Experience,"v3 no passive XP");
    Equal(cornerKeys,cornerReloaded.Keys,"v3 no passive keys");
    Equal(cornerGold,cornerReloaded.Inventory.Get("gold").Quantity,"v3 no passive gold");
    Equal(1L,cornerReloaded.Gems,"v3 no passive gems");
    Console.WriteLine("TOWER_M05_SPECIALIZED_BIOME_LIVE_OK");

    // Fresh v4 earns its own legitimate combat progress. No edited save
    // or pre-owned outer land is used for this live ownership witness.
    SettlementSession EarnFrontierAccess(bool riverBends)
    {
        var expansionBuyer=new SettlementSession(stagedIndustrialUnlocks:true,expandedWorld:true,worldSeed:123,riverFrontier:true,riverBends:riverBends);
        Equal((int)BuildResult.Allowed,(int)expansionBuyer.TryBuild("lumber",new(4,3)),"v4 earned lumber");
        Equal((int)BuildResult.Allowed,(int)expansionBuyer.TryBuild("quarry",new(13,3)),"v4 earned quarry");
        var expansionSeedRun=expansionBuyer.BeginStarterExpedition()!;
        for(int wave=0;wave<2;wave++)
        {
            Equal(true,expansionSeedRun.StartWave(),"v4 seed wave");
            expansionSeedRun.AdvanceHost(TimeSpan.FromSeconds(30));
            Equal(true,expansionBuyer.SyncExpeditionRewards(),"v4 earned wave receipt");
        }
        expansionSeedRun.Withdraw();
        Equal(true,expansionBuyer.FinishExpedition(),"v4 seed return");
        for(int branch=0;branch<2;branch++)
        {
            expansionBuyer.AdvanceOffline(30);
            Equal((int)UpgradeResult.Allowed,(int)expansionBuyer.TryResearchStarter(branch),"v4 paid tower research");
        }
        expansionBuyer.AdvanceOffline(30);
        Equal((int)UpgradeResult.Allowed,(int)expansionBuyer.TryUpgradeHeadquarters(),"v4 paid HQ2");
        foreach(var attribute in new[]{HeadquartersAttribute.MaximumHealth,HeadquartersAttribute.Regeneration,
            HeadquartersAttribute.TowerDamage,HeadquartersAttribute.TowerAttackSpeed,
            HeadquartersAttribute.ResourceYield,HeadquartersAttribute.EnemyCoins})
        {
            expansionBuyer.AdvanceOffline(30);
            Equal((int)UpgradeResult.Allowed,(int)expansionBuyer.TryUpgradeCombat(attribute),"v4 paid combat attribute");
        }
        var expansionBattle=expansionBuyer.BeginStarterExpedition()!;
        int expansionPosition=0;
        for(int wave=0;wave<11 && !expansionBattle.IsTerminal;wave++)
        {
            while(expansionBattle.Coins>=BattleTowerCatalog.Starter.Cost && expansionPosition<campaignPositions.Length)
                expansionBattle.TryPlaceTower(BattleTowerCatalog.Starter.Id,campaignPositions[expansionPosition++]);
            foreach(var tower in expansionBattle.Towers.ToArray())
                for(int branch=0;branch<2;branch++)
                    if(expansionBattle.CheckTowerUpgrade(tower.Id,branch)==TowerUpgradeResult.Allowed)
                        expansionBattle.TryUpgradeTower(tower.Id,branch);
            Equal(true,expansionBattle.StartWave(),"v4 victory wave");
            expansionBattle.AdvanceHost(TimeSpan.FromSeconds(100));
            Equal(true,expansionBuyer.SyncExpeditionRewards(),"v4 victory receipt");
        }
        Equal((int)ExpeditionPhase.Completed,(int)expansionBattle.Phase,"v4 actual authored victory");
        Equal(true,expansionBuyer.FinishExpedition(),"v4 victory return");
        Equal(3L,expansionBuyer.Gems,"v4 earned gems");
        expansionBuyer.AdvanceOffline(120);
        Equal((int)UpgradeResult.Allowed,(int)expansionBuyer.TryResearchAntiAir(),"v4 paid anti-air");
        var expansionT2=PlayCampaign(2,settlement:expansionBuyer);
        Equal((int)ExpeditionPhase.Completed,(int)expansionT2.Phase,"v4 earned T2 victory");
        Equal(true,expansionBuyer.FinishExpedition(),"v4 T2 return");
        Equal(7L,expansionBuyer.Gems,"v4 earned seven gems");
        Equal(3L,expansionBuyer.Keys,"v4 earned three keys");
        Equal(true,expansionBuyer.PlayerLevel>=5,"v4 earned expansion level");
        return expansionBuyer;
    }
    var expansionBuyer=EarnFrontierAccess(riverBends:false);
    var bentBuyer=EarnFrontierAccess(riverBends:true);
    Equal((int)TerritoryPurchaseStatus.Allowed,(int)bentBuyer.TryPurchaseTerritory(new(0,-1),true),"v2 earns south bank");
    Equal((int)TerritoryPurchaseStatus.Allowed,(int)bentBuyer.TryPurchaseTerritory(new(0,-2),true),"v2 earns north bank");
    var bentColumns=Enumerable.Range(0,StartingRegion.PlotSize).Select(x=>
    {
        if(!bentBuyer.Region.TryGetRiverCrossSection(x,out int n,out int s))
            throw new InvalidOperationException("Owned river column missing");
        return (X:x,North:n,South:s);
    }).ToArray();
    var bend=bentColumns.First(c=>!bentBuyer.Region.IsStraightRiverStation(c.X) &&
        bentBuyer.Region.CheckPlacement(new(c.X,c.North-1),1,1)==PlacementResult.Allowed &&
        bentBuyer.Region.CheckPlacement(new(c.X,c.South),1,1)==PlacementResult.Allowed);
    var beforeBend=bentBuyer.Fingerprint();
    Equal((int)BuildResult.InvalidTerrain,(int)bentBuyer.TryBuildBridge(new(bend.X,bend.North+1)),
        "v2 bend rejects crossing despite owned dry approaches");
    Equal(beforeBend,bentBuyer.Fingerprint(),"rejected v2 bridge spends nothing");
    var shifted=bentColumns.First(c=>c.North!=riverNorth && bentBuyer.Region.IsStraightRiverStation(c.X) &&
        bentBuyer.Region.CheckPlacement(new(c.X,c.North-1),1,1)==PlacementResult.Allowed &&
        bentBuyer.Region.CheckPlacement(new(c.X,c.South),1,1)==PlacementResult.Allowed);
    bentBuyer.AdvanceOffline(90);
    Equal((int)BuildResult.Allowed,(int)bentBuyer.TryBuildBridge(new(shifted.X,shifted.North+1)),
        "v2 bridge paid placement at a straight shifted station");
    var shiftedAnchor=new SettlementTile(shifted.X,shifted.North);
    Equal(shiftedAnchor,bentBuyer.Bridges.Single(),"v2 stores actual shifted north row");
    var exposedVegetation=bentColumns.Where(c=>c.North>riverNorth)
        .Select(c=>new SettlementTile(c.X,riverNorth))
        .First(t=>bentBuyer.Region.OwnsTile(t) && bentBuyer.Region.TerrainAt(t)==SettlementTerrain.Vegetation);
    Equal((int)SettlementTerrain.Water,(int)expansionBuyer.Region.TerrainAt(exposedVegetation),
        "original straight river covers the newly exposed v2 vegetation");
    Equal(true,bentBuyer.TryClear(exposedVegetation),"v2 newly exposed vegetation can be cleared");
    var bentStore=new SettlementSaveStore(Path.Combine(territorySaveDir,"bent-bridge-evidence.json"));
    bentStore.Save(bentBuyer,DateTimeOffset.UnixEpoch,0);
    var reopenedBend=bentStore.Load()!.Session;
    Equal((int)SettlementTerrain.Grass,(int)reopenedBend.Region.TerrainAt(exposedVegetation),
        "v2 preserves clearing on its exposed river bank");
    Equal(bentBuyer.Fingerprint(),reopenedBend.Fingerprint(),"v2 restores purchased land and its paid bridge");
    Equal(6,SettlementSession.BridgeFootprint(shiftedAnchor).Count(reopenedBend.HasBridge),
        "v2 restores bridge in its six actual cells");
    Console.WriteLine("TOWER_BENT_BRIDGE_SAVE_OK");
    var bridgeStore=new SettlementSaveStore(Path.Combine(territorySaveDir,"bridge-evidence.json"));
    bridgeStore.Save(expansionBuyer,DateTimeOffset.UnixEpoch,0);
    var bridgeBuyer=bridgeStore.Load()!.Session;
    Equal(false,oldTerrain.HasBridge(new(0,-18)),"legacy settlement has no bridge");
    Equal((int)TerritoryPurchaseStatus.Allowed,(int)bridgeBuyer.TryPurchaseTerritory(new(0,-1),true),"bridge approach bought with earned gems");
    string beforeUnownedBridge=bridgeBuyer.Fingerprint();
    Equal((int)BuildResult.InvalidTerrain,(int)bridgeBuyer.TryBuildBridge(new(0,-18)),"bridge rejected with north bank unowned");
    Equal(beforeUnownedBridge,bridgeBuyer.Fingerprint(),"invalid bridge leaves state unchanged");
    Equal((int)TerritoryPurchaseStatus.Allowed,(int)bridgeBuyer.TryPurchaseTerritory(new(0,-2),true),"opposite bank bought with earned gems");

    var pathCandidates=new List<(SettlementTile Water,SettlementTile[] SouthRoads)>();
    for(int x=0;x<16;x++)
    {
        var water=new SettlementTile(x,-17);
        var drySouth=new SettlementTile(x,-14);
        var dryNorth=new SettlementTile(x,-19);
        if(bridgeBuyer.Region.CheckPlacement(drySouth,1,1)!=PlacementResult.Allowed ||
            bridgeBuyer.Region.CheckPlacement(dryNorth,1,1)!=PlacementResult.Allowed ||
            bridgeBuyer.Region.CheckPlacement(new(x,-20),1,1)!=PlacementResult.Allowed)continue;
        var start=new SettlementTile(x,-13);
        var queue=new Queue<SettlementTile>();
        var from=new Dictionary<SettlementTile,SettlementTile?>{{start,null}};
        queue.Enqueue(start);
        while(queue.Count>0)
        {
            var at=queue.Dequeue();
            if(bridgeBuyer.Region.CheckPlacement(at,1,1)!=PlacementResult.Allowed ||
                bridgeBuyer.BuildingAt(at)!=null)continue;
            var adj=new[]{new SettlementTile(at.X+1,at.Z),new SettlementTile(at.X-1,at.Z),
                new SettlementTile(at.X,at.Z+1),new SettlementTile(at.X,at.Z-1)};
            if(adj.Any(t=>bridgeBuyer.Region.ManagementBuildingAt(t)=="hq"))
            {
                var route=new List<SettlementTile>();SettlementTile? here=at;
                while(here is SettlementTile cell){route.Add(cell);here=from[cell];}
                pathCandidates.Add((water,route.ToArray()));break;
            }
            foreach(var next in adj)
                if(next.X is >=0 and <16 && next.Z is >=-13 and <=8 && from.TryAdd(next,at))queue.Enqueue(next);
        }
    }
    var bridgePlan=pathCandidates.OrderBy(r=>r.SouthRoads.Length).First();
    foreach(var dry in bridgePlan.SouthRoads.Append(new SettlementTile(bridgePlan.Water.X,-20)))
    {
        bridgeBuyer.AdvanceOffline(15);
        Equal((int)BuildResult.Allowed,(int)bridgeBuyer.TryBuildRoad(dry),"earned approach road");
    }
    var farRoad=new SettlementTile(bridgePlan.Water.X,-20);
    Equal(true,bridgeBuyer.TryGetBridgeCandidate(bridgePlan.Water,out var spanAnchor),"clicked deck resolves saved north anchor");
    var completeSpan=SettlementSession.BridgeFootprint(spanAnchor).ToArray();
    Equal(false,bridgeBuyer.InspectTransport().HeadquartersConnectedRoads.Contains(farRoad),"water blocks far bank before bridge");
    bridgeBuyer.AdvanceOffline(15);
    long woodBefore=bridgeBuyer.Inventory.Get("wood").Quantity,stoneBefore=bridgeBuyer.Inventory.Get("stone").Quantity;
    Equal((int)BuildResult.Allowed,(int)bridgeBuyer.TryBuildBridge(bridgePlan.Water),"paid bridge spans four wet cells and two landings");
    Equal(woodBefore-4,bridgeBuyer.Inventory.Get("wood").Quantity,"bridge charges wood once");
    Equal(stoneBefore-2,bridgeBuyer.Inventory.Get("stone").Quantity,"bridge charges stone once");
    Equal(6,completeSpan.Count(bridgeBuyer.HasBridge),"bridge occupies the whole footprint");
    Equal((int)BuildResult.Occupied,(int)bridgeBuyer.TryBuildBridge(bridgePlan.Water),"duplicate attempt rejected");
    Equal(true,bridgeBuyer.InspectTransport().HeadquartersConnectedRoads.Contains(farRoad),"bridge genuinely connects remote roads");
    Equal(false,OptionalTransport.CanTraverse(bridgeBuyer.Region,bridgePlan.Water,new(bridgePlan.Water.X+1,bridgePlan.Water.Z)),"no sideways water shortcut");
    Equal((int)BuildResult.Occupied,(int)bridgeBuyer.CheckRoad(completeSpan[0]),"bridge owns dry landing");
    bridgeStore.Save(bridgeBuyer,DateTimeOffset.UnixEpoch,1);
    var reopenedBridge=bridgeStore.Load()!.Session;
    Equal(bridgeBuyer.Fingerprint(),reopenedBridge.Fingerprint(),"bridge and connected layout round-trip exactly");
    Equal(6,completeSpan.Count(reopenedBridge.HasBridge),"all bridge tiles restored");
    Equal(1,reopenedBridge.PreviewRoadRemoval(bridgePlan.Water)!.DisconnectedRoads,"removal warns of the now-disconnected far road");
    Equal(true,reopenedBridge.TryRemoveRoad(bridgePlan.Water),"remove bridge from any of its tiles");
    Equal(0,completeSpan.Count(reopenedBridge.HasBridge),"removal clears whole bridge");
    Equal(false,reopenedBridge.InspectTransport().HeadquartersConnectedRoads.Contains(farRoad),"far road disconnected after removal");
    Console.WriteLine("TOWER_BRIDGE_TRANSPORT_OK");

    var outerLivePlot=new SettlementTile(2,0);
    var outerLiveDeposit=expansionBuyer.Territories.Plots.Single(p=>p.Plot==outerLivePlot).Deposit;
    var outerLiveSite=new SettlementTile(outerLiveDeposit.Tile.X+1,outerLiveDeposit.Tile.Z);
    string outerLiveType=outerLiveDeposit.ResourceId=="wood"?"lumber":"quarry";
    Equal((int)BuildResult.InvalidTerrain,(int)expansionBuyer.CheckBuild(outerLiveType,outerLiveSite),"v4 unowned extraction rejected");
    Equal((int)TerritoryPurchaseStatus.Allowed,(int)expansionBuyer.TryPurchaseTerritory(new(1,0),true),"v4 live paid approach");
    Equal((int)TerritoryPurchaseStatus.Allowed,(int)expansionBuyer.TryPurchaseTerritory(outerLivePlot,true),"v4 live paid outer");
    Equal(3L,expansionBuyer.Gems,"v4 exact earned gem remainder");
    Equal(true,expansionBuyer.Region.OwnsTile(outerLiveSite),"v4 outer land usable");
    expansionBuyer.AdvanceOffline(30);
    Equal((int)BuildResult.Allowed,(int)expansionBuyer.TryBuild("raw-warehouse",new(6,5)),"v4 paid storage");
    Equal((int)BuildResult.Allowed,(int)expansionBuyer.TryBuild(outerLiveType,outerLiveSite),"v4 paid outer extraction");
    Equal(outerLiveDeposit.Id,expansionBuyer.BuildingAt(outerLiveSite)!.DepositId,"v4 outer deposit binding");
    var outerClear=OuterWorldGeneration.Generate(123,outerLivePlot).Features.First(x=>x.Value==SettlementTerrain.Vegetation).Key;
    Equal(true,expansionBuyer.TryClear(outerClear),"v4 actual outer vegetation clearing");
    for(int sec=0;sec<4;sec++)expansionBuyer.AdvanceOneSecond();
    Equal(true,expansionBuyer.BuildingAt(outerLiveSite)!.LifetimeOutput>0,"v4 actual outer production");
    var expansionStore=new SettlementSaveStore(Path.Combine(territorySaveDir,"expanded-v4.json"));
    Equal(1L,expansionStore.Save(expansionBuyer,DateTimeOffset.UnixEpoch,0),"v4 actual save");
    var expansionRestored=expansionStore.Load()!.Session;
    Equal(expansionBuyer.Fingerprint(),expansionRestored.Fingerprint(),"v4 full world restoration");
    Equal(123UL,expansionRestored.Territories.Seed,"v4 nondefault seed durable");
    Equal((int)SettlementTerrain.Grass,(int)expansionRestored.Region.TerrainAt(outerClear),"v4 outer clearing restored");
    Equal(outerLiveDeposit.Id,expansionRestored.BuildingAt(outerLiveSite)!.DepositId,"v4 outer extractor restored");
    for(int sec=0;sec<9;sec++)expansionBuyer.AdvanceOneSecond();
    expansionRestored.AdvanceOffline(9);
    Equal(expansionBuyer.Fingerprint(),expansionRestored.Fingerprint(),"v4 active offline parity");
    Console.WriteLine("TOWER_M05_EXPANDED_WORLD_LIVE_OK");
    Equal((int)TerritoryPurchaseStatus.Allowed,(int)expansionRestored.TryPurchaseTerritory(new(0,-1),true),"river bank purchased with earned gems");
    var ownedWet=new SettlementTile(3,-16);
    Equal(true,expansionRestored.Region.OwnsTile(ownedWet),"wet cell owned after real purchase");
    Equal((int)PlacementResult.Unsuitable,(int)expansionRestored.Region.CheckPlacement(ownedWet,1,1),"owned wet cell rejects land construction");
    Equal((int)BuildResult.InvalidTerrain,(int)expansionRestored.CheckRoad(ownedWet),"ordinary paid road rejects owned water");
    Equal((int)PlacementResult.Unsuitable,(int)expansionRestored.Region.CheckPlacement(ownedWet,2,4),"whole footprint checks owned water");


    Equal(buyerXp,buyer.Experience,"territory no provisional XP grant");
    Equal(buyerKeys,buyer.Keys,"territory no restricted key grant");
    Equal(buyerGold,buyer.Inventory.Get("gold").Quantity,"territory no unearned gold");
    Equal(2L,territoryStore.Save(buyer,DateTimeOffset.UnixEpoch.AddSeconds(1),1),"territory expanded save");
    var loadedBuyer=territoryStore.Load()!.Session;
    Equal(buyer.Fingerprint(),loadedBuyer.Fingerprint(),"territory exact persisted ownership and currency");
    Equal(8,loadedBuyer.ExtractionLimit,"territory restored expanded extractor limit");
    Equal((int)SettlementTerrain.Grass,(int)loadedBuyer.Region.TerrainAt(eastClear),"territory expanded clearing durable");
    Equal(eastBuilding.Id,loadedBuyer.BuildingAt(eastBuild)!.Id,"territory expanded extractor durable");
    Equal(eastDeposit.Id,loadedBuyer.BuildingAt(eastBuild)!.DepositId,"territory expanded deposit binding durable");
    Equal((int)PlacementResult.Unowned,(int)loadedBuyer.CheckPlacement(new(-1,5),1,1,false),"territory other plot remains locked");
    Equal(buyer.Territories.Reveal(eastPlot)!,loadedBuyer.Territories.Reveal(eastPlot)!,"territory persisted reveal");
    Equal((int)TerritoryPurchaseStatus.AlreadyOwned,(int)loadedBuyer.TryPurchaseTerritory(eastPlot,true),"territory reload no duplicate purchase");
    Equal(4L,loadedBuyer.Gems,"territory duplicate no new debit");
    var checkpoint=buyer.Territories.Capture();
    Throws<FormatException>(()=>TerritoryLedger.Restore(checkpoint with {OwnedPlots=[TerritoryLedger.Home,TerritoryLedger.Home]},buyer.PlayerLevel,buyer.HighestStarterVictory),"territory duplicate checkpoint rejected");
    Throws<FormatException>(()=>TerritoryLedger.Restore(checkpoint with {OwnedPlots=[TerritoryLedger.Home,specialPlot]},buyer.PlayerLevel,buyer.HighestStarterVictory),"territory disconnected checkpoint rejected");
    Throws<FormatException>(()=>TerritoryLedger.Restore(checkpoint with {OwnedPlots=[eastPlot]},buyer.PlayerLevel,buyer.HighestStarterVictory),"territory missing home rejected");
    Throws<FormatException>(()=>TerritoryLedger.Restore(checkpoint,buyer.PlayerLevel,0),"territory saved special requires victory");
    var basePath=Path.Combine(territorySaveDir,"legacy-base.json");
    new SettlementSaveStore(basePath).Save(campaign,DateTimeOffset.UnixEpoch,0);
    var migrated=new SettlementSaveStore(HistoricalSave(basePath,Path.Combine(territorySaveDir,"legacy14.json"),14)).Load()!.Session;
    Equal(campaign.Fingerprint(false),migrated.Fingerprint(false),"territory schema14 migration exact home-only state");
    Equal(0L,migrated.EventElapsedSeconds,"territory schema14 migration exact home-only state: new event clock starts at zero");
    var forged=new SettlementSaveStore(HistoricalSave(Path.Combine(territorySaveDir,"civilization.json"),Path.Combine(territorySaveDir,"forged14.json"),14,retainFutureFlags:true));
    Throws<InvalidDataException>(()=>forged.Load(),"territory legacy schema cannot claim expansion");
}
finally{if(Directory.Exists(territorySaveDir))Directory.Delete(territorySaveDir,true);}


// M04.02 fixed commander, mutually exclusive roles and one free initial deployment.
var commanderSession=new SettlementSession();
Equal(0,StarterCommander.ModSlots,"starter zero modification slots");
Equal((int)StarterCommanderRole.Available,(int)commanderSession.CommanderRole,"one fixed starter available at creation");
commanderSession.TryBuild("lumber",new(4,3));
commanderSession.TryBuild("quarry",new(13,3));
Equal(true,commanderSession.TryAssignStarterMining(true),"assign starter to mining HQ");
Equal((int)StarterCommanderRole.Mining,(int)commanderSession.CommanderRole,"mining role selected");
Equal((int)ExpeditionAccess.CommanderAssigned,(int)commanderSession.CheckExpeditionAccess(1),"mining commander cannot deploy simultaneously");
Equal(true,commanderSession.BeginStarterExpedition()==null,"mining assignment blocks entry");
for(int i=0;i<5;i++) commanderSession.AdvanceOneSecond();
Equal(3L,commanderSession.Inventory.Get("wood").Quantity,"five seconds plus one extraction work");
Equal(3L,commanderSession.Inventory.Get("stone").Quantity,"mining bonus independent resources");
Equal(0L,commanderSession.Experience,"commander passive work no XP");
Equal(true,commanderSession.TryAssignStarterMining(false),"release starter for combat");
var commanderRun=commanderSession.BeginStarterExpedition()!;
Equal((int)StarterCommanderRole.Expedition,(int)commanderSession.CommanderRole,"exclusive expedition role");
Equal(false,commanderSession.TryAssignStarterMining(true),"no role changes during expedition");
Equal(true,commanderRun.HasStarterCommander,"owned run captures fixed entitlement");
Equal((int)TowerPlacementResult.PathOrObstacle,(int)commanderRun.TryPlaceTower(StarterCommander.Id,new(2000,3000)),"invalid placement does not consume entitlement");
Equal((int)TowerPlacementResult.Allowed,(int)commanderRun.TryPlaceTower(StarterCommander.Id,new(2000,4500)),"commander free initial placement");
Equal(120,commanderRun.Coins,"commander consumes no battle coins");
Equal((int)TowerPlacementResult.CommanderAlreadyPlaced,(int)commanderRun.TryPlaceTower(StarterCommander.Id,new(4000,4500)),"only one commander per run");
Equal(false,commanderRun.TrySellTower(1),"bound commander cannot be sold");
Equal((int)TowerUpgradeResult.NotUnlocked,(int)commanderRun.TryUpgradeTower(1,0),"no invented commander upgrade entitlement");
commanderRun.StartWave();commanderRun.AdvanceHost(TimeSpan.FromMilliseconds(100));
Equal(6L,commanderRun.Towers.Single().DamageDealt,"commander combat damage applies");
commanderRun.Withdraw();commanderSession.FinishExpedition();
Equal((int)StarterCommanderRole.Available,(int)commanderSession.CommanderRole,"return releases expedition role");
var nextCommanderRun=commanderSession.BeginStarterExpedition()!;
nextCommanderRun.StartWave();
Equal((int)TowerPlacementResult.CommanderPlacementClosed,(int)nextCommanderRun.TryPlaceTower(StarterCommander.Id,new(2000,4500)),"free commander only initial preparation");
nextCommanderRun.Withdraw();commanderSession.FinishExpedition();
Throws<ArgumentException>(()=>new ExpeditionRun(ExpeditionPlan.Starter,selectedLoadout:[StarterCommander.Id]),"commander cannot bypass ordinary loadout");
Equal((int)TowerPlacementResult.NotInLoadout,(int)new ExpeditionRun(ExpeditionPlan.Starter).TryPlaceTower(StarterCommander.Id,new(2000,4500)),"unowned preview no commander");

// M04.02 exact offline industry vs online, long idle skip, clock rollback,
// and independence from combat, rewards and XP.
SettlementSession OfflineFixture(bool assigned)
{
    var s=new SettlementSession();
    Equal((int)BuildResult.Allowed,(int)s.TryBuild("lumber",new(4,3)),"offline fixture lumber");
    Equal((int)BuildResult.Allowed,(int)s.TryBuild("quarry",new(13,3)),"offline fixture quarry");
    for(int i=0;i<4;i++) s.AdvanceOneSecond();
    Equal((int)BuildResult.Allowed,(int)s.TryBuild("workshop",new(6,5)),"offline fixture workshop");
    s.TryAssignStarterMining(assigned);
    return s;
}
foreach(bool assigned in new[]{false,true})
{
    var onlineIndustry=OfflineFixture(assigned);
    var offlineIndustry=OfflineFixture(assigned);
    var report=offlineIndustry.AdvanceOffline(12345);
    for(int i=0;i<12345;i++) onlineIndustry.AdvanceOneSecond();
    Equal(onlineIndustry.Fingerprint(),offlineIndustry.Fingerprint(),"offline exactly matches normal reducer including phase");
    Equal(12345L,report.ElapsedSeconds,"offline elapsed seconds");
    Equal(report.ElapsedSeconds,report.SimulatedSeconds+report.SkippedIdleSeconds,"offline work accounting");
    Equal(true,report.SkippedIdleSeconds>12000,"offline stable idle skip");
    Equal(true,report.MaterialChanges.All(x=>x.MaterialId!="gold"),"offline report excludes expedition materials");
    Equal(0L,offlineIndustry.Inventory.Get("gold").Quantity,"offline cannot mint gold");
    Equal(0L,offlineIndustry.Experience,"offline cannot mint XP");
    Equal(0L,offlineIndustry.Keys,"offline cannot mint keys");
    Equal(0L,offlineIndustry.Gems,"offline cannot mint gems");
    Equal(true,report.FullMaterials.Contains("plank"),"offline full workshop output reported");
    Equal(true,report.Workshops.Any(w=>w.Status==ManufacturingStatus.OutputFull),"offline workshop blockage reported");
    var longer=OfflineFixture(assigned);
    var longerReport=longer.AdvanceOffline(1_000_000_000);
    Equal(true,longerReport.SkippedIdleSeconds>999_999_000,"no artificial offline duration cap");
    Equal(12L,longer.Inventory.Get("wood").Quantity,"long absence stops at storage");
    Equal(4L,longer.Inventory.Get("plank").Quantity,"long absence manufacturing stops at storage");
}
var offlineClockSession=OfflineFixture(false);
var offlineAnchor=new DateTimeOffset(2026,1,1,0,0,0,TimeSpan.Zero);
var offlineClock=new OfflineProductionClock(offlineAnchor);
Equal(2L,offlineClock.CatchUp(offlineClockSession,offlineAnchor.AddMilliseconds(2500)).ElapsedSeconds,"whole seconds credited");
Equal(offlineAnchor.AddSeconds(2),offlineClock.AnchorUtc,"fraction retained");
var clockBefore=offlineClockSession.Fingerprint();
Equal(0L,offlineClock.CatchUp(offlineClockSession,offlineAnchor.AddSeconds(-5)).ElapsedSeconds,"rollback no offline production");
Equal(clockBefore,offlineClockSession.Fingerprint(),"rollback no state mutation");
Equal(offlineAnchor.AddSeconds(2),offlineClock.AnchorUtc,"rollback cannot rewind anchor");
Equal(0L,offlineClock.CatchUp(offlineClockSession,offlineAnchor.AddMilliseconds(2500)).ElapsedSeconds,"repeated observation no accrual");
Equal(1L,offlineClock.CatchUp(offlineClockSession,offlineAnchor.AddSeconds(3)).ElapsedSeconds,"fraction eventually credited");
Throws<ArgumentOutOfRangeException>(()=>offlineClockSession.AdvanceOffline(-1),"negative offline duration rejected");
var offlineBattle=OfflineFixture(false);
var frozenBattle=offlineBattle.BeginStarterExpedition()!;
frozenBattle.StartWave();frozenBattle.AdvanceHost(TimeSpan.FromMilliseconds(100));
int frozenTick=frozenBattle.EncounterTick;
int frozenCoins=frozenBattle.Coins;
offlineBattle.AdvanceOffline(86400);
Equal(frozenTick,frozenBattle.EncounterTick,"offline industry never advances battle");
Equal(frozenCoins,frozenBattle.Coins,"offline industry never generates battle coins");
Equal(true,offlineBattle.ManagementLocked,"offline cannot release owned run");
Equal(0L,offlineBattle.Experience,"offline battle grants no XP");
frozenBattle.Withdraw();offlineBattle.FinishExpedition();

// M04.02 local settlement save roundtrip, revision/clock conflicts,
// corrupt primary recovery and atomic offline anchor persistence.
string saveDir=Path.Combine(Path.GetTempPath(),"tower-save-check-"+Guid.NewGuid().ToString("N"));
try
{
    var savePath=Path.Combine(saveDir,"civilization.json");
    var store=new SettlementSaveStore(savePath);
    Equal(true,store.Load()==null,"missing save no fabricated progress");
    var saved=OfflineFixture(true);
    saved.TryClear(new(1,5));
    saved.AdvanceOneSecond();
    long revision=store.Save(saved,offlineAnchor,0);
    Equal(1L,revision,"first save revision");
    var loaded=store.Load()!;
    Equal(saved.Fingerprint(),loaded.Session.Fingerprint(),"settlement exact durable roundtrip");
    Equal(offlineAnchor,loaded.AnchorUtc,"offline anchor persisted with inventory");
    Equal(false,loaded.RecoveredFromBackup,"normal primary load");
    var restoreClock=new OfflineProductionClock(loaded.AnchorUtc);
    restoreClock.CatchUp(loaded.Session,offlineAnchor.AddSeconds(9));
    revision=store.Save(loaded.Session,restoreClock.AnchorUtc,revision);
    Equal(2L,revision,"offline accrual committed as next revision");
    var afterCatchup=store.Load()!;
    Equal(loaded.Session.Fingerprint(),afterCatchup.Session.Fingerprint(),"offline result persisted");
    Equal(0L,new OfflineProductionClock(afterCatchup.AnchorUtc).CatchUp(afterCatchup.Session,offlineAnchor.AddSeconds(9)).ElapsedSeconds,"reopening same timestamp cannot duplicate production");
    Throws<InvalidOperationException>(()=>store.Save(saved,offlineAnchor,1),"stale save rejected");
    Throws<InvalidOperationException>(()=>store.Save(saved,offlineAnchor,2),"clock rollback save rejected");
    Equal(2L,store.Load()!.Revision,"rejected save preserves primary");
    File.WriteAllText(savePath,"corrupt");
    var recovered=store.Load()!;
    Equal(true,recovered.RecoveredFromBackup,"corrupt primary recovers previous valid revision");
    Equal(1L,recovered.Revision,"backup revision");
    Equal(saved.Fingerprint(),recovered.Session.Fingerprint(),"backup exact state");
    Equal(2L,store.Save(recovered.Session,offlineAnchor.AddSeconds(10),recovered.Revision),"recovered state can save new generation");
    Equal(false,store.Load()!.RecoveredFromBackup,"primary repaired");
    File.WriteAllText(savePath,"broken");
    File.WriteAllText(savePath+".bak","broken");
    Throws<InvalidDataException>(()=>store.Load(),"both corrupt fail closed");
    Throws<InvalidDataException>(()=>store.Save(saved,offlineAnchor,0),"cannot overwrite corrupt civilization");
    var progressStore=new SettlementSaveStore(Path.Combine(saveDir,"progress.json"));
    Equal(1L,progressStore.Save(campaign,offlineAnchor,0),"save earned campaign");
    Equal(campaign.Fingerprint(),progressStore.Load()!.Session.Fingerprint(),"earned research HQ currencies and victories restore");
    // Combined checkpoint: completed bank, active wave and fractional time.
    var battleStore=new SettlementSaveStore(Path.Combine(saveDir,"checkpointBattle.json"));
    var live=OfflineFixture(false);
    var checkpointBattle=live.BeginStarterExpedition()!;
    Equal((int)TowerPlacementResult.Allowed,(int)checkpointBattle.TryPlaceTower(StarterCommander.Id,new(2000,4500)),"checkpoint free commander");
    Equal((int)TowerPlacementResult.Allowed,(int)checkpointBattle.TryPlaceTower(starterTower,new(4000,1500)),"checkpoint ordinary tower");
    checkpointBattle.StartWave();checkpointBattle.AdvanceHost(TimeSpan.FromSeconds(30));
    Equal(1,checkpointBattle.WaveReceipts.Count,"checkpoint first wave complete");
    checkpointBattle.StartWave();checkpointBattle.AdvanceHost(TimeSpan.FromMilliseconds(1375));
    Equal((int)ExpeditionPhase.Active,(int)checkpointBattle.Phase,"checkpoint mid-wave active");
    Equal(1L,battleStore.Save(live,offlineAnchor,0),"combined save revision");
    Equal(20L,live.Inventory.Get("gold").Quantity,"save synchronizes unbanked completed receipt");
    var savedBattle=battleStore.Load()!;
    var restoredBattle=savedBattle.Session.OwnedExpedition!;
    Equal(true,savedBattle.Session.ManagementLocked,"restored expedition locks management");
    Equal((int)StarterCommanderRole.Expedition,(int)savedBattle.Session.CommanderRole,"restored commander role");
    Equal(false,savedBattle.Session.SyncExpeditionRewards(),"restored receipt cannot double credit");
    Equal(checkpointBattle.EncounterTick,restoredBattle.EncounterTick,"checkpoint active tick");
    Equal(checkpointBattle.Spawned,restoredBattle.Spawned,"checkpoint spawn cursor");
    Equal(checkpointBattle.Coins,restoredBattle.Coins,"checkpoint coins");
    Equal(checkpointBattle.Health,restoredBattle.Health,"checkpoint HQ health");
    Equal(true,checkpointBattle.Towers.SequenceEqual(restoredBattle.Towers),"checkpoint exact towers");
    Equal(true,checkpointBattle.ActiveEnemies.SequenceEqual(restoredBattle.ActiveEnemies),"checkpoint exact enemies");
    Equal((int)TowerPlacementResult.CommanderAlreadyPlaced,(int)restoredBattle.TryPlaceTower(StarterCommander.Id,new(6000,4500)),"restored commander cannot deploy twice");
    int resumeTick=restoredBattle.EncounterTick;
    var resumeClock=new OfflineProductionClock(savedBattle.AnchorUtc);
    resumeClock.CatchUp(savedBattle.Session,offlineAnchor.AddHours(8));
    Equal(resumeTick,restoredBattle.EncounterTick,"offline restored checkpointBattle remains frozen");
    foreach(int ms in new[]{25,100,975,30000})
    {
        Equal(checkpointBattle.AdvanceHost(TimeSpan.FromMilliseconds(ms)),restoredBattle.AdvanceHost(TimeSpan.FromMilliseconds(ms)),"resume same tick budget");
        Equal(checkpointBattle.EncounterTick,restoredBattle.EncounterTick,"resume deterministic encounter tick");
        Equal(checkpointBattle.Coins,restoredBattle.Coins,"resume deterministic coins");
        Equal(checkpointBattle.Health,restoredBattle.Health,"resume deterministic health");
        Equal(true,checkpointBattle.Towers.SequenceEqual(restoredBattle.Towers),"resume deterministic tower state");
        Equal(true,checkpointBattle.ActiveEnemies.SequenceEqual(restoredBattle.ActiveEnemies),"resume deterministic enemies");
    }
    live.SyncExpeditionRewards();savedBattle.Session.SyncExpeditionRewards();
    Equal(live.Inventory.Get("gold").Quantity,savedBattle.Session.Inventory.Get("gold").Quantity,"resumed bank exact");
    Equal(live.Experience,savedBattle.Session.Experience,"resumed XP exact");
    restoredBattle.Withdraw();
    Equal(2L,battleStore.Save(savedBattle.Session,resumeClock.AnchorUtc,1),"terminal unreturned save");
    var terminal=battleStore.Load()!;
    Equal((int)ExpeditionPhase.Withdrawn,(int)terminal.Session.OwnedExpedition!.Phase,"terminal state restores");
    Equal(false,terminal.Session.SyncExpeditionRewards(),"terminal cannot double settle");
    Equal(true,terminal.Session.FinishExpedition(),"terminal return restores management");
    Equal(3L,battleStore.Save(terminal.Session,resumeClock.AnchorUtc,2),"settlement-only revision after return");
    Equal(false,battleStore.Load()!.Session.ManagementLocked,"returned expedition stays detached");

}
finally { if(Directory.Exists(saveDir)) Directory.Delete(saveDir,true); }

// M04.02 exact automatic transition checkpoint, even on coarse host updates.
var checkpointSession=new SettlementSession();
var boundaryRun=checkpointSession.BeginStarterExpedition()!;
boundaryRun.SetAuto(true);
boundaryRun.StartWave();
int observedBoundaries=0;
boundaryRun.AdvanceHost(TimeSpan.FromSeconds(30),()=>{
    observedBoundaries++;
    Equal(0,boundaryRun.EncounterTick,"automatic checkpoint before next wave tick");
    Equal(observedBoundaries,boundaryRun.CompletedEncounters,"ordered automatic boundary");
    Equal(true,checkpointSession.SyncExpeditionRewards(),"boundary banks once");
    return true;
});
Equal(true,observedBoundaries>=2,"coarse host update crosses multiple checkpoints");
Equal((long)observedBoundaries*20,checkpointSession.Inventory.Get("gold").Quantity,"exact boundary gold");
var failedWriteSession=new SettlementSession();
var failedWriteRun=failedWriteSession.BeginStarterExpedition()!;
failedWriteRun.SetAuto(true);failedWriteRun.StartWave();
int failedBoundaries=0;
failedWriteRun.AdvanceHost(TimeSpan.FromSeconds(30),()=>{failedBoundaries++;return false;});
Equal(1,failedBoundaries,"failed checkpoint interrupts automatic wave progression");
Equal(0,failedWriteRun.EncounterTick,"failed checkpoint does not advance next wave");
Equal(0,failedWriteRun.Speed,"failed checkpoint pauses combat");
Equal(1,failedWriteRun.CompletedEncounters,"failed checkpoint preserves earned wave");
Equal(0L,failedWriteRun.AdvanceHost(TimeSpan.FromSeconds(30)),"paused failed checkpoint remains frozen");


// Recreate historical JSON shapes from a valid earned snapshot. Recompute the
// envelope checksum so migration checks exercise the payload rather than corruption.
string HistoricalSave(string source,string destination,int schema,bool legacyT2=false,bool retainFutureFlags=false)
{
    var envelope=System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(source))!.AsObject();
    var payload=System.Text.Json.Nodes.JsonNode.Parse(Convert.FromBase64String(envelope["Payload"]!.GetValue<string>()))!.AsObject();
    payload["Schema"]=schema;
    var state=payload["State"]!.AsObject();
    if(!retainFutureFlags)
    {
        if(schema<3) state.Remove("BallistaUnlocked");
        if(schema<4) state.Remove("SlowingUnlocked");
        if(schema<5) state.Remove("AntiAirUnlocked");
        if(schema<6) state.Remove("ManufacturingCredits");
    }
    if(schema<27)
    {
        state["Rules"]="settlement-industry-v30";
        if(!retainFutureFlags)
        {
            state.Remove("HigherExpeditionVictories");
            if(state["Expedition"] is System.Text.Json.Nodes.JsonObject owned)owned.Remove("Level");
        }
    }
    if(schema<26)
    {
        state["Rules"]="settlement-industry-v29";
        if(!retainFutureFlags)
            foreach(var row in state["Buildings"]!.AsArray())row!.AsObject().Remove("ExtractionBonusSubCarry");
    }
    if(schema<25)
    {
        state["Rules"]="settlement-industry-v28";
        if(!retainFutureFlags)state.Remove("RegionalCenters");
    }
    if(schema<24)
    {
        state["Rules"]="settlement-industry-v27";
        if(!retainFutureFlags)state.Remove("StagedIndustrialUnlocks");
    }
    if(schema<23)
    {
        state["Rules"]="settlement-industry-v26";
        if(!retainFutureFlags)
            foreach(var row in state["Buildings"]!.AsArray())row!.AsObject().Remove("ManufacturingTransportCarry");
    }
    if(schema<22)
    {
        state["Rules"]="settlement-industry-v25";
        if(!retainFutureFlags)
            foreach(var row in state["Buildings"]!.AsArray())row!.AsObject().Remove("TransportCarry");
    }
    if(schema<21)
    {
        state["Rules"]="settlement-industry-v24";
        if(!retainFutureFlags)state.Remove("Roads");
    }
    if(schema<20)
    {
        state["Rules"]="settlement-industry-v23";
        if(!retainFutureFlags)
            foreach(var row in state["Buildings"]!.AsArray())row!.AsObject().Remove("FuelEfficiencyNodes");
    }
    if(schema<19)
    {
        state["Rules"]="settlement-industry-v22";
        if(!retainFutureFlags)
            foreach(var row in state["Buildings"]!.AsArray())
            {
                row!.AsObject().Remove("MaterialEfficiencyNodes");
                row.AsObject().Remove("MaterialEpochBatches");
            }
    }
    if(schema<18)
    {
        state["Rules"]="settlement-industry-v21";
        if(!retainFutureFlags)
            foreach(var row in state["Buildings"]!.AsArray())row!.AsObject().Remove("PowerEfficiencyNodes");
    }
    if(schema<17)
    {
        state["Rules"]="settlement-industry-v20";
        if(!retainFutureFlags)state.Remove("EventElapsedSeconds");
    }
    if(schema<16)
    {
        state["Rules"]="settlement-industry-v19";
        if(!retainFutureFlags)foreach(var row in state["Buildings"]!.AsArray())row!.AsObject().Remove("RichnessCarry");
    }
    if(schema<15 && !retainFutureFlags)state.Remove("Territory");
    if(schema<14)state["Rules"]="settlement-industry-v18";
    if(schema<13)
    {
        state["Rules"]="settlement-industry-v17";
        state["InventoryVersion"]="settlement-materials-v8";
        state["Quantities"]!.AsObject().Remove("gears");
        state.Remove("PowerCarry");state.Remove("PoweredCursor");
    }
    if(schema<12)
    {
        state["Rules"]="settlement-industry-v16";
        state["InventoryVersion"]="settlement-materials-v7";
        state["Quantities"]!.AsObject().Remove("copper-wire");
        state["Quantities"]!.AsObject().Remove("iron-plate");
    }
    if(schema<11)
    {
        state["Rules"]="settlement-industry-v15";
        state["InventoryVersion"]="settlement-materials-v6";
        state["Quantities"]!.AsObject().Remove("refined-fuel");
    }
    if(schema<10)
    {
        state["Rules"]="settlement-industry-v14";
        state["InventoryVersion"]="settlement-materials-v5";
        state["Quantities"]!.AsObject().Remove("copper-ingot");
        state["Quantities"]!.AsObject().Remove("iron-ingot");
        if(!retainFutureFlags)
            foreach(var row in state["Buildings"]!.AsArray())row!.AsObject().Remove("RecipeId");
    }
    if(schema<9)
    {
        state["Rules"]="settlement-industry-v13";
        state["RegionVersion"]="settlement-region-v4";
        state["InventoryVersion"]="settlement-materials-v4";
        state["Quantities"]!.AsObject().Remove("oil");
    }
    if(schema<8)
    {
        state["Rules"]="settlement-industry-v12";
        state["RegionVersion"]="settlement-region-v3";
        state["InventoryVersion"]="settlement-materials-v3";
        state["Quantities"]!.AsObject().Remove("coal");
    }
    if(schema<7)
    {
        state["Rules"]="settlement-industry-v11";
        state["InventoryVersion"]="settlement-materials-v2";
        state["Quantities"]!.AsObject().Remove("processed-stone");
    }
    if(legacyT2) state["Expedition"]!["Run"]!["ContentVersion"]=ExpeditionPlan.Version;
    byte[] bytes=System.Text.Encoding.UTF8.GetBytes(payload.ToJsonString());
    envelope["Payload"]=Convert.ToBase64String(bytes);
    envelope["Sha256"]=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
    File.WriteAllText(destination,envelope.ToJsonString());
    return destination;
}

// P1 first live facility: actual mining, paid construction, simultaneous
// workshop production, shared crafted storage and exact save/load.
var stoneLive=OfflineFixture(false);
stoneLive.AdvanceOffline(120);
Equal((int)BuildResult.Allowed,(int)stoneLive.TryBuild(SettlementManufacturing.StonePlantId,new(6,6)),"P1 stone plant paid build");
long stonePlant=stoneLive.BuildingAt(new(6,6))!.Id;
Equal(0L,stoneLive.Inventory.Get("processed-stone").Quantity,"no free processed stone");
Equal(true,stoneLive.TrySetProductionMode(stonePlant,ProductionMode.Quantity,2),"stone plant finite order");
stoneLive.AdvanceOffline(40);
Equal(2L,stoneLive.Inventory.Get("processed-stone").Quantity,"exact processed stone order");
Equal(2L,stoneLive.BuildingAt(new(6,6))!.LifetimeOutput,"stone plant actual lifetime output");
Equal((int)ManufacturingStatus.OrderComplete,(int)stoneLive.CheckManufacturing(stonePlant),"stone plant finite order complete");
Equal(4L,stoneLive.Inventory.Get("plank").Quantity,"old workshop unaffected");
Equal((int)BuildResult.Allowed,(int)stoneLive.TryBuild("crafted-warehouse",new(5,5)),"stone plant shared crafted warehouse");
Equal(12L,stoneLive.Inventory.Get("processed-stone").Capacity!.Value,"processed stone warehouse capacity");
Equal(true,stoneLive.TrySetProductionMode(stonePlant,ProductionMode.TargetInventory,5),"stone target order");
stoneLive.AdvanceOffline(120);
Equal(5L,stoneLive.Inventory.Get("processed-stone").Quantity,"stone target exact");
string stoneDir=Path.Combine(Path.GetTempPath(),"tower-stone-"+Guid.NewGuid().ToString("N"));
try
{
    var storeStone=new SettlementSaveStore(Path.Combine(stoneDir,"civilization.json"));
    Equal(1L,storeStone.Save(stoneLive,offlineAnchor,0),"P1 plant saved");
    Equal(stoneLive.Fingerprint(),storeStone.Load()!.Session.Fingerprint(),"P1 plant save exact");
}
finally{if(Directory.Exists(stoneDir))Directory.Delete(stoneDir,true);}

// Coal rollout: retain historical legal construction sites, original
// extraction identities, and zero new stock after a v7 migration.
var coalLive=OfflineFixture(false);
coalLive.AdvanceOffline(120);
Equal((int)BuildResult.Allowed,(int)coalLive.TryBuild("raw-warehouse",new(15,1)),"existing building next to new oil deposit");
coalLive.AdvanceOffline(120);
string coalDir=Path.Combine(Path.GetTempPath(),"tower-coal-"+Guid.NewGuid().ToString("N"));
try
{
    string coalPath=Path.Combine(coalDir,"civilization.json");
    var coalStore=new SettlementSaveStore(coalPath);
    Equal(1L,coalStore.Save(coalLive,offlineAnchor,0),"pre-coal construction snapshot");
    var oldCoalStore=new SettlementSaveStore(HistoricalSave(coalPath,Path.Combine(coalDir,"v7.json"),7));
    var migratedCoal=oldCoalStore.Load()!.Session;
    Equal(coalLive.Fingerprint(false),migratedCoal.Fingerprint(false),"v7 migration preserves existing settlement");
    Equal(0L,migratedCoal.EventElapsedSeconds,"v7 migration preserves existing settlement: new event clock starts at zero");
    Equal("raw-warehouse",migratedCoal.BuildingAt(new(15,1))!.TypeId,"no displacement of saved neighbor");
    Equal(0L,migratedCoal.Inventory.Get("coal").Quantity,"migration no coal grant");
    Equal(18L,migratedCoal.Inventory.Get("coal").Capacity!.Value,"existing raw warehouse contributes coal capacity");
    Equal((int)BuildResult.InvalidTerrain,(int)migratedCoal.TryBuild("coal-mine",new(0,14)),"deposit protected");
    Equal((int)BuildResult.NoEligibleDeposit,(int)migratedCoal.TryBuild("coal-mine",new(6,6)),"matching adjacency required");
    Equal((int)BuildResult.Allowed,(int)migratedCoal.TryBuild("coal-mine",new(1,14)),"paid coal extraction");
    migratedCoal.AdvanceOffline(120);
    Equal(18L,migratedCoal.Inventory.Get("coal").Quantity,"coal production respects storage");
    Equal("deposit.coal-1",migratedCoal.BuildingAt(new(1,14))!.DepositId,"coal deposit binding");
    Equal(2L,oldCoalStore.Save(migratedCoal,offlineAnchor.AddSeconds(120),1),"v8 coal save");
    Equal(migratedCoal.Fingerprint(),oldCoalStore.Load()!.Session.Fingerprint(),"coal roundtrip exact");
    var forgedCoal=new SettlementSaveStore(HistoricalSave(Path.Combine(coalDir,"v7.json"),Path.Combine(coalDir,"invalid-v7.json"),7));
    Throws<InvalidDataException>(()=>forgedCoal.Load(),"old schema cannot include coal mine");
}
finally{if(Directory.Exists(coalDir))Directory.Delete(coalDir,true);}

// P1 oil: actual processed-stone requirement, separate tank capacity,
// overcapacity retention, schema migration and offline/online parity.
var oilLive=OfflineFixture(false);
oilLive.AdvanceOffline(120);
Equal((int)BuildResult.InsufficientMaterials,(int)oilLive.CheckBuild("oil-pump",new(15,1)),"processed stone required");
Equal((int)BuildResult.Allowed,(int)oilLive.TryBuild("stone-processing-plant",new(6,6)),"oil prerequisite plant");
oilLive.AdvanceOffline(120);
string oilDir=Path.Combine(Path.GetTempPath(),"tower-oil-"+Guid.NewGuid().ToString("N"));
try
{
    string oilPath=Path.Combine(oilDir,"civilization.json");
    var oilStore=new SettlementSaveStore(oilPath);
    Equal(1L,oilStore.Save(oilLive,offlineAnchor,0),"pre-oil snapshot");
    var migratedOilStore=new SettlementSaveStore(HistoricalSave(oilPath,Path.Combine(oilDir,"v8.json"),8));
    var migratedOil=migratedOilStore.Load()!.Session;
    Equal(oilLive.Fingerprint(false),migratedOil.Fingerprint(false),"v8 migration preserves state");
    Equal(0L,migratedOil.EventElapsedSeconds,"v8 migration preserves state: new event clock starts at zero");
    Equal((int)BuildResult.Allowed,(int)migratedOil.TryBuild("oil-pump",new(15,1)),"paid oil pump");
    migratedOil.AdvanceOffline(60);
    Equal(0L,migratedOil.Inventory.Get("oil").Quantity,"no extraction without tank");
    Equal((int)BuildResult.Allowed,(int)migratedOil.TryBuild("liquid-storage-tank",new(5,5)),"paid liquid tank");
    long tank=migratedOil.BuildingAt(new(5,5))!.Id;
    migratedOil.AdvanceOffline(120);
    Equal(8L,migratedOil.Inventory.Get("oil").Quantity,"oil fills liquid tank");
    Equal((int)UpgradeResult.Allowed,(int)migratedOil.TryUpgrade(tank),"liquid tank upgrade");
    migratedOil.AdvanceOffline(120);
    Equal(12L,migratedOil.Inventory.Get("oil").Quantity,"upgraded liquid storage");
    Equal(true,migratedOil.TryDemolish(tank),"liquid tank demolition");
    Equal(0L,migratedOil.Inventory.Get("oil").Capacity!.Value,"removed tank capacity");
    Equal(12L,migratedOil.Inventory.Get("oil").Quantity,"demolition preserves overcapacity stock");
    Equal(2L,migratedOilStore.Save(migratedOil,offlineAnchor.AddSeconds(300),1),"v9 oil save");
    var oilReloaded=migratedOilStore.Load()!.Session;
    Equal(migratedOil.Fingerprint(),oilReloaded.Fingerprint(),"overcapacity oil roundtrip");
    for(int sec=0;sec<600;sec++)migratedOil.AdvanceOneSecond();
    oilReloaded.AdvanceOffline(600);
    Equal(migratedOil.Fingerprint(),oilReloaded.Fingerprint(),"oil online offline parity");
    var oldOil=new SettlementSaveStore(HistoricalSave(Path.Combine(oilDir,"v8.json"),Path.Combine(oilDir,"invalid-v8.json"),8));
    Throws<InvalidDataException>(()=>oldOil.Load(),"older schema cannot claim oil pump");
}
finally{if(Directory.Exists(oilDir))Directory.Delete(oilDir,true);}

// Smelter selection: real extraction, paid construction, switching without
// charging unpaid work, recipe-specific quantity targets and durable state.
var smeltLive=OfflineFixture(false);
smeltLive.AdvanceOffline(120);
Equal((int)BuildResult.Allowed,(int)smeltLive.TryBuild("stone-processing-plant",new(6,6)),"smelter prerequisite");
smeltLive.AdvanceOffline(120);
foreach(var build in new[]{("copper-mine",new SettlementTile(4,12)),("iron-mine",new SettlementTile(13,12)),("coal-mine",new SettlementTile(1,14))})
{
    Equal((int)BuildResult.Allowed,(int)smeltLive.TryBuild(build.Item1,build.Item2),"smelter input extractor");
    smeltLive.AdvanceOffline(120);
}
Equal((int)BuildResult.Allowed,(int)smeltLive.TryBuild("smelter",new(6,4)),"paid smelter");
long smeltId=smeltLive.BuildingAt(new(6,4))!.Id;
Equal(true,smeltLive.TrySetManufacturingOrder(smeltId,"smelt-copper",ProductionMode.Quantity,1),"copper order");
smeltLive.AdvanceOffline(20);
Equal(1L,smeltLive.Inventory.Get("copper-ingot").Quantity,"copper output exact");
Equal(0L,smeltLive.Inventory.Get("iron-ingot").Quantity,"no iron grant");
Equal(true,smeltLive.TrySetManufacturingOrder(smeltId,"smelt-copper",ProductionMode.Continuous,0),"start new copper work");
smeltLive.AdvanceOneSecond();
var beforeSwitch=smeltLive.Inventory;
Equal(1,smeltLive.BuildingAt(new(6,4))!.ElapsedSeconds,"unpaid work accumulated");
Equal(false,smeltLive.TrySetManufacturingOrder(smeltId,"make-plank",ProductionMode.Continuous,0),"cross-facility recipe refused");
Equal(true,smeltLive.TrySetManufacturingOrder(smeltId,"smelt-iron",ProductionMode.TargetInventory,2),"switch recipe and order atomically");
Equal(0,smeltLive.BuildingAt(new(6,4))!.ElapsedSeconds,"switch resets unpaid work");
Equal(true,ReferenceEquals(beforeSwitch,smeltLive.Inventory),"switch does not debit stock");
smeltLive.AdvanceOneSecond();
string beforeRepeat=smeltLive.Fingerprint();
Equal(true,smeltLive.TrySetManufacturingOrder(smeltId,"smelt-iron",ProductionMode.TargetInventory,2),"identical order allowed");
Equal(beforeRepeat,smeltLive.Fingerprint(),"identical order preserves work");
string smeltDir=Path.Combine(Path.GetTempPath(),"tower-smelt-"+Guid.NewGuid().ToString("N"));
try
{
    string smeltPath=Path.Combine(smeltDir,"civilization.json");
    var smeltStore=new SettlementSaveStore(smeltPath);
    Equal(1L,smeltStore.Save(smeltLive,offlineAnchor,0),"selected smelter saved");
    var smeltReloaded=smeltStore.Load()!.Session;
    Equal(smeltLive.Fingerprint(),smeltReloaded.Fingerprint(),"active recipe and partial work restore");
    Equal("smelt-iron",smeltReloaded.BuildingAt(new(6,4))!.RecipeId,"chosen recipe restored");
    smeltReloaded.AdvanceOffline(120);
    for(int sec=0;sec<120;sec++)smeltLive.AdvanceOneSecond();
    Equal(smeltLive.Fingerprint(),smeltReloaded.Fingerprint(),"smelting online/offline parity");
    Equal(2L,smeltReloaded.Inventory.Get("iron-ingot").Quantity,"iron target exact");
    Equal(1L,smeltReloaded.Inventory.Get("copper-ingot").Quantity,"completed copper preserved");
    var forgedSmelt=new SettlementSaveStore(HistoricalSave(smeltPath,Path.Combine(smeltDir,"invalid-v9.json"),9));
    Throws<InvalidDataException>(()=>forgedSmelt.Load(),"old schema cannot claim smelter");
    var oldStock=OfflineFixture(false);
    string oldStockPath=Path.Combine(smeltDir,"old-stock.json");
    new SettlementSaveStore(oldStockPath).Save(oldStock,offlineAnchor,0);
    var migratedStock=new SettlementSaveStore(HistoricalSave(oldStockPath,Path.Combine(smeltDir,"v9.json"),9)).Load()!.Session;
    Equal(oldStock.Fingerprint(false),migratedStock.Fingerprint(false),"v9 migration retains old production and empty ingots");
    Equal(0L,migratedStock.EventElapsedSeconds,"v9 migration retains old production and empty ingots: new event clock starts at zero");
}
finally{if(Directory.Exists(smeltDir))Directory.Delete(smeltDir,true);}

// Refinery: use the earned smelter output and real oil stock. Remove the
// extractor to observe exact input debit independently of extraction.
var fuelLive=smeltLive;
Equal((int)BuildResult.Allowed,(int)fuelLive.TryBuild("oil-pump",new(15,1)),"refinery oil pump");
fuelLive.AdvanceOffline(120);
Equal((int)BuildResult.Allowed,(int)fuelLive.TryBuild("liquid-storage-tank",new(5,5)),"refinery tank");
long fuelTank=fuelLive.BuildingAt(new(5,5))!.Id;
fuelLive.AdvanceOffline(120);
Equal(8L,fuelLive.Inventory.Get("oil").Quantity,"refinery input stock");
Equal(true,fuelLive.TryDemolish(fuelLive.BuildingAt(new(15,1))!.Id),"stop oil extraction for exact debit");
string fuelDir=Path.Combine(Path.GetTempPath(),"tower-fuel-"+Guid.NewGuid().ToString("N"));
try
{
    string fuelPath=Path.Combine(fuelDir,"civilization.json");
    var fuelStore=new SettlementSaveStore(fuelPath);
    Equal(1L,fuelStore.Save(fuelLive,offlineAnchor,0),"pre-refinery save");
    var migratedFuel=new SettlementSaveStore(HistoricalSave(fuelPath,Path.Combine(fuelDir,"v10.json"),10)).Load()!.Session;
    Equal(fuelLive.Fingerprint(false),migratedFuel.Fingerprint(false),"v10 preserves ingots, selected recipe and oil");
    Equal(0L,migratedFuel.EventElapsedSeconds,"v10 preserves ingots, selected recipe and oil: new event clock starts at zero");
    Equal((int)BuildResult.Allowed,(int)migratedFuel.TryBuild("oil-refinery",new(7,5)),"paid refinery construction");
    long refinery=migratedFuel.BuildingAt(new(7,5))!.Id;
    Equal(true,migratedFuel.TrySetProductionMode(refinery,ProductionMode.Quantity,2),"finite fuel order");
    migratedFuel.AdvanceOffline(25);
    Equal(2L,migratedFuel.Inventory.Get("refined-fuel").Quantity,"exact fuel output");
    Equal(4L,migratedFuel.Inventory.Get("oil").Quantity,"exact oil debit");
    Equal((int)ManufacturingStatus.OrderComplete,(int)migratedFuel.CheckManufacturing(refinery),"fuel order complete");
    Equal(true,migratedFuel.TryDemolish(fuelTank),"remove liquid tank");
    Equal(0L,migratedFuel.Inventory.Get("refined-fuel").Capacity!.Value,"fuel capacity removed");
    Equal(2L,migratedFuel.Inventory.Get("refined-fuel").Quantity,"fuel overcapacity retained");
    Equal(true,migratedFuel.TrySetProductionMode(refinery,ProductionMode.Continuous,0),"continuous refinery");
    Equal((int)ManufacturingStatus.OutputFull,(int)migratedFuel.CheckManufacturing(refinery),"fuel blocked without tank");
    migratedFuel.AdvanceOffline(30);
    Equal(4L,migratedFuel.Inventory.Get("oil").Quantity,"blocked fuel consumes no oil");
    Equal((int)BuildResult.Allowed,(int)migratedFuel.TryBuild("liquid-storage-tank",new(5,5)),"restore liquid storage");
    migratedFuel.AdvanceOneSecond();
    Equal(2L,fuelStore.Save(migratedFuel,offlineAnchor.AddSeconds(300),1),"partial fuel save");
    var reloadedFuel=fuelStore.Load()!.Session;
    Equal(migratedFuel.Fingerprint(),reloadedFuel.Fingerprint(),"fuel partial work roundtrip");
    for(int sec=0;sec<120;sec++)migratedFuel.AdvanceOneSecond();
    reloadedFuel.AdvanceOffline(120);
    Equal(migratedFuel.Fingerprint(),reloadedFuel.Fingerprint(),"fuel online/offline parity");
    Equal(4L,reloadedFuel.Inventory.Get("refined-fuel").Quantity,"remaining oil converted");
    Equal(0L,reloadedFuel.Inventory.Get("oil").Quantity,"oil exhausted");
    var forgedFuel=new SettlementSaveStore(HistoricalSave(fuelPath,Path.Combine(fuelDir,"invalid-v10.json"),10));
    Throws<InvalidDataException>(()=>forgedFuel.Load(),"old schema cannot claim refinery");

    // Manufacturing Plant consumes actual earlier outputs, with an independent
    // order and recipe identity. Keep the smelter paused to observe exact debit.
    Equal(true,reloadedFuel.TrySetProductionMode(smeltId,ProductionMode.Paused,0),"isolate ingot supply");
    string componentPath=Path.Combine(fuelDir,"components.json");
    var componentStore=new SettlementSaveStore(componentPath);
    Equal(1L,componentStore.Save(reloadedFuel,offlineAnchor,0),"pre-factory save");
    var componentLive=new SettlementSaveStore(HistoricalSave(componentPath,Path.Combine(fuelDir,"v11.json"),11)).Load()!.Session;
    Equal(reloadedFuel.Fingerprint(false),componentLive.Fingerprint(false),"v11 migration preserves refinery, fuel and selected smelter");
    Equal(0L,componentLive.EventElapsedSeconds,"v11 migration preserves refinery, fuel and selected smelter: new event clock starts at zero");
    Equal((int)BuildResult.Allowed,(int)componentLive.TryBuild("manufacturing-plant",new(7,4)),"paid factory");
    long factory=componentLive.BuildingAt(new(7,4))!.Id;
    long copperBefore=componentLive.Inventory.Get("copper-ingot").Quantity;
    long ironBefore=componentLive.Inventory.Get("iron-ingot").Quantity;
    Equal(true,copperBefore>=1 && ironBefore>=1,"earned component inputs");
    Equal(true,componentLive.TrySetManufacturingOrder(factory,"make-copper-wire",ProductionMode.Quantity,1),"wire order");
    componentLive.AdvanceOffline(12);
    Equal(1L,componentLive.Inventory.Get("copper-wire").Quantity,"exact wire output");
    Equal(copperBefore-1,componentLive.Inventory.Get("copper-ingot").Quantity,"exact copper debit");
    Equal(ironBefore,componentLive.Inventory.Get("iron-ingot").Quantity,"wire does not use iron");
    Equal(false,componentLive.TrySetManufacturingOrder(factory,"smelt-iron",ProductionMode.Continuous,0),"cross-facility recipe refused");
    Equal(true,componentLive.TrySetManufacturingOrder(factory,"make-iron-plate",ProductionMode.TargetInventory,1),"plate target");
    componentLive.AdvanceOneSecond();
    Equal(1,componentLive.BuildingAt(new(7,4))!.ElapsedSeconds,"plate partial work");
    Equal(2L,componentStore.Save(componentLive,offlineAnchor.AddSeconds(60),1),"factory checkpoint");
    var componentReloaded=componentStore.Load()!.Session;
    Equal(componentLive.Fingerprint(),componentReloaded.Fingerprint(),"factory recipe and work restored");
    for(int sec=0;sec<60;sec++)componentLive.AdvanceOneSecond();
    componentReloaded.AdvanceOffline(60);
    Equal(componentLive.Fingerprint(),componentReloaded.Fingerprint(),"component online/offline parity");
    Equal(1L,componentReloaded.Inventory.Get("iron-plate").Quantity,"plate target exact");
    Equal(ironBefore-1,componentReloaded.Inventory.Get("iron-ingot").Quantity,"exact iron debit");
    Equal(1L,componentReloaded.Inventory.Get("copper-wire").Quantity,"earlier output retained");
    Equal((int)ManufacturingStatus.TargetReached,(int)componentReloaded.CheckManufacturing(factory),"plate target reached");
    var forgedFactory=new SettlementSaveStore(HistoricalSave(componentPath,Path.Combine(fuelDir,"invalid-v11.json"),11));
    Throws<InvalidDataException>(()=>forgedFactory.Load(),"old schema cannot claim factory");

    // Exercise the complete live chain concurrently, from actual extraction
    // and previously earned stock. No direct inventory mutations or grants.
    Equal((int)BuildResult.Allowed,(int)componentReloaded.TryBuild("oil-pump",new(15,1)),"mixed chain restart pump");
    Equal(true,componentReloaded.TrySetManufacturingOrder(smeltId,"smelt-copper",ProductionMode.Continuous,0),"mixed chain smelting");
    Equal(true,componentReloaded.TrySetManufacturingOrder(factory,"make-copper-wire",ProductionMode.TargetInventory,4),"mixed chain wire target");
    Equal(true,componentReloaded.TrySetProductionMode(refinery,ProductionMode.TargetInventory,8),"mixed chain fuel target");
    string mixedPath=Path.Combine(fuelDir,"mixed-chain.json");
    var mixedStore=new SettlementSaveStore(mixedPath);
    Equal(1L,mixedStore.Save(componentReloaded,offlineAnchor,0),"mixed chain checkpoint");
    var mixedOnline=mixedStore.Load()!.Session;
    var mixedOffline=mixedStore.Load()!.Session;
    for(int sec=0;sec<600;sec++)mixedOnline.AdvanceOneSecond();
    var mixedReport=mixedOffline.AdvanceOffline(600);
    Equal(mixedOnline.Fingerprint(),mixedOffline.Fingerprint(),"all live chains online/offline parity");
    Equal(600L,mixedReport.SimulatedSeconds+mixedReport.SkippedIdleSeconds,"mixed chain elapsed accounting");
    Equal(4L,mixedOffline.Inventory.Get("copper-wire").Quantity,"mixed wire exact target");
    Equal(8L,mixedOffline.Inventory.Get("refined-fuel").Quantity,"mixed fuel exact target");
    Equal(1L,mixedOffline.Inventory.Get("iron-plate").Quantity,"prior component unchanged");
    Equal(true,mixedReport.FullMaterials.Contains("copper-wire") && mixedReport.FullMaterials.Contains("refined-fuel"),"both storage bottlenecks reported");
    Equal(true,mixedOffline.Inventory.Materials.Values.All(x=>x.Quantity>=0 &&
        (x.Capacity is not long cap || x.Quantity<=cap)),"combined chain stock conserved within capacity");
    Equal((int)ManufacturingStatus.TargetReached,(int)mixedOffline.CheckManufacturing(factory),"mixed component target status");
    Equal((int)ManufacturingStatus.TargetReached,(int)mixedOffline.CheckManufacturing(refinery),"mixed fuel target status");
    Equal(true,mixedReport.SkippedIdleSeconds>0,"fully stalled mixed chain skips idle time");
    Equal(2L,mixedStore.Save(mixedOffline,offlineAnchor.AddSeconds(600),1),"mixed settled checkpoint");
    Equal(mixedOffline.Fingerprint(),mixedStore.Load()!.Session.Fingerprint(),"mixed chain durable recovery");
    var migratedPower=new SettlementSaveStore(HistoricalSave(mixedPath,Path.Combine(fuelDir,"v12.json"),12)).Load()!.Session;
    Equal(mixedOffline.Fingerprint(false),migratedPower.Fingerprint(false),"schema12 migration preserves old industry");
    Equal(0L,migratedPower.EventElapsedSeconds,"schema12 migration preserves old industry: new event clock starts at zero");
    Equal(true,migratedPower.TrySetProductionMode(smeltId,ProductionMode.Paused,0),"isolate generator coal");
    Equal(true,migratedPower.TrySetManufacturingOrder(factory,"make-gears",ProductionMode.Quantity,1),"powered gear order");
    migratedPower.AdvanceOneSecond();
    Equal(0,migratedPower.Buildings.Single(x=>x.Id==factory).ElapsedSeconds,"blackout no new work");
    Equal(0L,migratedPower.Inventory.Get("gears").Quantity,"blackout no gears");
    Equal((int)BuildResult.Allowed,(int)migratedPower.TryBuild("basic-generator",new(8,4)),"paid basic generator");
    long generator=migratedPower.BuildingAt(new(8,4))!.Id;
    Equal(500000,migratedPower.PowerPreview().Efficiency,"initial half power");
    migratedPower.AdvanceOneSecond();
    Equal(500000,migratedPower.PowerCarry.Work.Single().Remainder,"live powered fraction");
    Equal(100L,migratedPower.PowerCarry.Fuel.Single().Credit,"live paid fuel remainder");
    string powerPath=Path.Combine(fuelDir,"power.json");
    var powerStore=new SettlementSaveStore(powerPath);
    Equal(1L,powerStore.Save(migratedPower,offlineAnchor,0),"live power checkpoint");
    var powerRestored=powerStore.Load()!.Session;
    Equal(migratedPower.Fingerprint(),powerRestored.Fingerprint(),"live power checkpoint exact");
    for(int sec=0;sec<60;sec++)migratedPower.AdvanceOneSecond();
    powerRestored.AdvanceOffline(60);
    Equal(migratedPower.Fingerprint(),powerRestored.Fingerprint(),"live power online offline parity");
    Equal(1L,powerRestored.Inventory.Get("gears").Quantity,"powered gear output");
    Equal(0L,powerRestored.Inventory.Get("iron-plate").Quantity,"powered recipe exact debit");
    Equal(0,powerRestored.PowerCarry.Work.Length,"finished order no carry");
    Equal(0L,powerRestored.PowerPreview().Demand,"completed order no power");
    Equal(true,powerRestored.TryDemolish(generator),"remove paid generator");
    Equal(0,powerRestored.PowerCarry.Fuel.Length,"demolition clears fuel carry");
    var forgedPower=new SettlementSaveStore(HistoricalSave(powerPath,Path.Combine(fuelDir,"invalid-v12.json"),12));
    Throws<InvalidDataException>(()=>forgedPower.Load(),"old schema cannot claim generator");
    var legacyCoal=new SettlementSaveStore(HistoricalSave(powerPath,Path.Combine(fuelDir,"v13.json"),13)).Load()!.Session;
    Equal(powerStore.Load()!.Session.Fingerprint(false),legacyCoal.Fingerprint(false),"schema13 preserves coal and fractional work");
    Equal(0L,legacyCoal.EventElapsedSeconds,"schema13 preserves coal and fractional work: new event clock starts at zero");
    Equal((int)BuildResult.Allowed,(int)legacyCoal.TryBuild("solar-panel-station",new(9,4)),"paid solar station");
    Equal(20L,legacyCoal.PowerPreview().RenewableUsed,"solar serves demand first");
    Equal(20L,legacyCoal.PowerPreview().FuelRequested,"coal serves residual load");
    Equal(1000000,legacyCoal.PowerPreview().Efficiency,"solar plus coal full efficiency");
    legacyCoal.AdvanceOneSecond();
    Equal(80L,legacyCoal.PowerCarry.Fuel.Single().Credit,"solar reduces prepaid fuel consumption");
    Equal(true,legacyCoal.TryDemolish(generator),"remove coal before oil test");
    legacyCoal.AdvanceOffline(40);
    // Use the original pre-completion snapshot for a separate oil + solar test.
    var oilPower=powerStore.Load()!.Session;
    Equal(true,oilPower.TryDemolish(generator),"remove coal generator");
    // Replenish through normal unpowered extraction/processing while the
    // gear order is in blackout. Both plants must be affordable from the
    // earned opening stock, without running the oil plant early.
    string orderBeforeRefill=oilPower.Buildings.Single(x=>x.Id==factory).RecipeId;
    var progressBeforeRefill=oilPower.Buildings.Single(x=>x.Id==factory).ElapsedSeconds;
    var fractionBeforeRefill=oilPower.PowerCarry.Work.Single().Remainder;
    oilPower.AdvanceOffline(120);
    Equal(orderBeforeRefill,oilPower.Buildings.Single(x=>x.Id==factory).RecipeId,"refill preserves powered order");
    Equal(progressBeforeRefill,oilPower.Buildings.Single(x=>x.Id==factory).ElapsedSeconds,"blackout refill preserves whole work");
    Equal(fractionBeforeRefill,oilPower.PowerCarry.Work.Single().Remainder,"blackout refill preserves fractional work");
    var combinedPlantCosts=SettlementSession.Definition("oil-power-plant").Costs
        .Concat(SettlementSession.Definition("solar-panel-station").Costs)
        .GroupBy(x=>x.ResourceId,StringComparer.Ordinal)
        .Select(g=>new MaterialAmount(g.Key,g.Sum(x=>x.Quantity))).ToArray();
    Equal(true,combinedPlantCosts.All(x=>oilPower.Inventory.Get(x.ResourceId).Quantity>=x.Quantity),"earned stock funds both power plants");
    Equal((int)BuildResult.Allowed,(int)oilPower.TryBuild("oil-power-plant",new(10,4)),"paid oil power plant");
    long oilGenerator=oilPower.BuildingAt(new(10,4))!.Id;
    // A deliberately constructed local-save boundary fixture, derived from
    // the paid buildings and earned stock. Remove existing refined fuel and
    // put the refinery one work unit before completion; no resource grants.
    // This isolates the exact empty-tank handoff without a long drain loop.
    string boundaryPath=Path.Combine(fuelDir,"fuel-boundary.json");
    var boundaryStore=new SettlementSaveStore(boundaryPath);
    Equal(1L,boundaryStore.Save(oilPower,offlineAnchor,0),"fuel boundary base save");
    var boundaryEnvelope=System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(boundaryPath))!.AsObject();
    var boundaryPayload=System.Text.Json.Nodes.JsonNode.Parse(Convert.FromBase64String(
        boundaryEnvelope["Payload"]!.GetValue<string>()))!.AsObject();
    var boundaryState=boundaryPayload["State"]!.AsObject();
    boundaryState["Quantities"]!["refined-fuel"]=0;
    var boundaryRefinery=boundaryState["Buildings"]!.AsArray().Single(x=>x!["Id"]!.GetValue<long>()==refinery)!.AsObject();
    boundaryRefinery["Mode"]=(int)ProductionMode.Quantity;
    boundaryRefinery["OrderUnits"]=1;
    boundaryRefinery["ElapsedSeconds"]=SettlementManufacturing.FuelRecipe.Work-1;
    byte[] boundaryBytes=System.Text.Encoding.UTF8.GetBytes(boundaryPayload.ToJsonString());
    boundaryEnvelope["Payload"]=Convert.ToBase64String(boundaryBytes);
    boundaryEnvelope["Sha256"]=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(boundaryBytes));
    File.WriteAllText(boundaryPath,boundaryEnvelope.ToJsonString());
    var boundary=boundaryStore.Load()!.Session;
    Equal(0L,boundary.PowerPreview().Served,"empty refined fuel tank cannot supply power");
    Equal(true,boundary.LastPowerTick==null,"restored settlement has no stale telemetry");
    int boundaryWork=boundary.Buildings.Single(x=>x.Id==factory).ElapsedSeconds;
    int boundaryFraction=boundary.PowerCarry.Work.Single().Remainder;
    boundary.AdvanceOneSecond();
    Equal(1L,boundary.Inventory.Get("refined-fuel").Quantity,"new refinery output retained until next second");
    Equal(0L,boundary.LastPowerTick!.Delivery.Served,"actual blackout sample");
    Equal(40L,boundary.LastPowerTick.Delivery.Demand,"actual unmet demand recorded");
    Equal(40L,boundary.LastPowerTick.InstalledCapacity,"installed oil capacity");
    Equal(0,boundary.LastPowerTick.FuelDebits.Count,"blackout records zero fuel debit");
    string previewWitness=boundary.Fingerprint();
    Equal(40L,boundary.PowerPreview().Served,"current preview sees newly available fuel");
    Equal(previewWitness,boundary.Fingerprint(),"power preview read only");
    Equal(0L,boundary.LastPowerTick.Delivery.Served,"preview does not overwrite actual sample");
    Equal(boundaryWork,boundary.Buildings.Single(x=>x.Id==factory).ElapsedSeconds,"no same-tick powered work");
    Equal(boundaryFraction,boundary.PowerCarry.Work.Single().Remainder,"no same-tick fractional work");
    Equal(0,boundary.PowerCarry.Fuel.Length,"no same-tick fuel debit");
    boundary.AdvanceOneSecond();
    Equal(0L,boundary.Inventory.Get("refined-fuel").Quantity,"next-second fuel debit");
    Equal(boundaryWork+1,boundary.Buildings.Single(x=>x.Id==factory).ElapsedSeconds,"next-second power recovery");
    Equal(200L,boundary.PowerCarry.Fuel.Single().Credit,"next-second paid fuel carry");
    Equal(40L,boundary.LastPowerTick!.Delivery.Served,"actual recovery sample");
    Equal(1L,boundary.LastPowerTick.FuelDebits.Single().Quantity,"actual fuel unit debited");
    Equal(40L,boundary.LastPowerTick.Generators.Single().Generated,"actual generator output");
    Equal(200L,boundary.LastPowerTick.Generators.Single().NextCredit,"actual fuel carry sample");
    // The empty tank cannot be skipped while the unpowered refinery can
    // recover it. Exact offline shortage time includes the first second.
    var offlineBoundary=boundaryStore.Load()!.Session;
    var boundaryReport=offlineBoundary.AdvanceOffline(2);
    Equal(2L,boundaryReport.SimulatedSeconds,"fuel recovery cannot be skipped");
    Equal(1L,boundaryReport.PowerShortageSeconds,"exact refinery handoff shortage time");
    Equal(boundary.Fingerprint(),offlineBoundary.Fingerprint(),"fuel handoff online offline parity");

    // Freeze all ordinary orders in a paid empty-fuel fixture. Fill existing
    // extractors normally, then compare skipped blackout with real ticks.
    var blackoutLive=boundaryStore.Load()!.Session;
    foreach(var b in blackoutLive.Buildings.Where(b=>SettlementSession.Definition(b.TypeId).IsManufacturing && b.Id!=factory).ToArray())
        Equal(true,blackoutLive.TrySetProductionMode(b.Id,ProductionMode.Paused,0),"blackout isolate ordinary facility");
    blackoutLive.AdvanceOffline(120);
    Equal(40L,blackoutLive.PowerPreview().Demand,"stalled powered demand remains eligible");
    Equal(0L,blackoutLive.PowerPreview().Served,"installed but empty oil generation");
    Equal(true,blackoutLive.TryAssignStarterMining(true),"blackout phase commander assigned");
    string blackoutPath=Path.Combine(fuelDir,"offline-blackout.json");
    var blackoutStore=new SettlementSaveStore(blackoutPath);
    Equal(1L,blackoutStore.Save(blackoutLive,offlineAnchor,0),"blackout checkpoint");
    var blackoutOffline=blackoutStore.Load()!.Session;
    for(int sec=0;sec<600;sec++)blackoutLive.AdvanceOneSecond();
    var blackoutReport=blackoutOffline.AdvanceOffline(600);
    Equal(0L,blackoutReport.SimulatedSeconds,"stable blackout skips all simulated ticks");
    Equal(600L,blackoutReport.SkippedIdleSeconds,"stable blackout skipped duration");
    Equal(600L,blackoutReport.PowerShortageSeconds,"stable blackout shortage duration");
    Equal(blackoutLive.Fingerprint(),blackoutOffline.Fingerprint(),"blackout skip preserves all state and commander/extraction phases");
    Equal(true,blackoutOffline.LastPowerTick==null,"skip does not fabricate telemetry");
    var longBlackout=blackoutStore.Load()!.Session;
    var longBlackoutReport=longBlackout.AdvanceOffline(86400);
    Equal(0L,longBlackoutReport.SimulatedSeconds,"24-hour stable blackout requires no per-second ticks");
    Equal(86400L,longBlackoutReport.PowerShortageSeconds,"24-hour blackout duration exact");
    Equal(blackoutOffline.PowerCarry.Work.Single().Remainder,longBlackout.PowerCarry.Work.Single().Remainder,"long blackout retains fractional work");
    // Prepaid fuel is usable even when inventory is empty; do not skip it.
    var prepaidReport=boundary.AdvanceOffline(1);
    Equal(1L,prepaidReport.SimulatedSeconds,"prepaid fuel requires simulation");
    Equal(0L,prepaidReport.PowerShortageSeconds,"prepaid fuel supplies full demand");
    Equal(160L,boundary.PowerCarry.Fuel.Single().Credit,"prepaid fuel decreases on actual work");
    Equal(40L,oilPower.PowerPreview().FuelRequested,"oil supplies full load");
    long beforeFuel=oilPower.Inventory.Get("refined-fuel").Quantity;
    oilPower.AdvanceOneSecond();
    Equal(beforeFuel-1,oilPower.Inventory.Get("refined-fuel").Quantity,"oil generator debits refined fuel");
    Equal(200L,oilPower.PowerCarry.Fuel.Single().Credit,"oil generator exact fuel carry");
    Equal("refined-fuel",oilPower.PowerCarry.Fuel.Single().FuelId,"oil carry bound to fuel identity");
    Equal((int)BuildResult.Allowed,(int)oilPower.TryBuild("solar-panel-station",new(9,4)),"paid solar alongside oil");
    Equal(20L,oilPower.PowerPreview().RenewableUsed,"solar priority over oil");
    Equal(20L,oilPower.PowerPreview().FuelRequested,"oil reduced by solar");
    string newPowerPath=Path.Combine(fuelDir,"mixed-power.json");
    var newPowerStore=new SettlementSaveStore(newPowerPath);
    Equal(1L,newPowerStore.Save(oilPower,offlineAnchor,0),"mixed power save");
    var newPowerReload=newPowerStore.Load()!.Session;
    Equal(oilPower.Fingerprint(),newPowerReload.Fingerprint(),"mixed power persistence");
    Equal(true,newPowerReload.LastPowerTick==null,"telemetry deliberately not persisted");
    Equal(60L,newPowerReload.InstalledPowerCapacity,"installed capacity reconstructed from buildings");
    // Observational performance on real paid prototype fixtures, not a timing gate.
    // Include actual per-second work, stable offline skipping and exact state parity.
    if(args.Contains("--benchmark",StringComparer.Ordinal))
    {
        foreach(var scenario in new[]{(Name:"mixed-generation",Store:newPowerStore,Seconds:3600),
            (Name:"stable-blackout",Store:blackoutStore,Seconds:3600)})
        {
            var warm=scenario.Store.Load()!.Session;
            warm.AdvanceOneSecond();warm.AdvanceOffline(1);
            var measuredLive=scenario.Store.Load()!.Session;
            var measuredOffline=scenario.Store.Load()!.Session;
            long demandSeconds=0,shortageSeconds=0;
            long liveAllocatedBefore=GC.GetAllocatedBytesForCurrentThread();
            var timer=System.Diagnostics.Stopwatch.StartNew();
            for(int sec=0;sec<scenario.Seconds;sec++)
            {
                measuredLive.AdvanceOneSecond();
                if(measuredLive.LastPowerTick?.Delivery.Demand>0)demandSeconds++;
                if(measuredLive.LastPowerTick?.Delivery.Shortage==true)shortageSeconds++;
            }
            timer.Stop();
            double liveMs=timer.Elapsed.TotalMilliseconds;
            long liveAllocated=GC.GetAllocatedBytesForCurrentThread()-liveAllocatedBefore;
            long offlineAllocatedBefore=GC.GetAllocatedBytesForCurrentThread();
            timer.Restart();
            var measuredReport=measuredOffline.AdvanceOffline(scenario.Seconds);
            timer.Stop();
            double offlineMs=timer.Elapsed.TotalMilliseconds;
            long offlineAllocated=GC.GetAllocatedBytesForCurrentThread()-offlineAllocatedBefore;
            Equal(measuredLive.Fingerprint(),measuredOffline.Fingerprint(),"industry benchmark exact parity "+scenario.Name);
            Equal((long)scenario.Seconds,measuredReport.SimulatedSeconds+measuredReport.SkippedIdleSeconds,"industry benchmark time accounting "+scenario.Name);
            Equal(shortageSeconds,measuredReport.PowerShortageSeconds,"industry benchmark shortage parity "+scenario.Name);
            Console.WriteLine(FormattableString.Invariant(
                $"TOWER_INDUSTRY_BENCHMARK scenario={scenario.Name} buildings={measuredLive.Buildings.Count} seconds={scenario.Seconds} demand_seconds={demandSeconds} shortage_seconds={shortageSeconds} simulated={measuredReport.SimulatedSeconds} skipped={measuredReport.SkippedIdleSeconds} live_ms={liveMs:F3} offline_ms={offlineMs:F3} live_alloc_bytes={liveAllocated} offline_alloc_bytes={offlineAllocated} fingerprint={measuredLive.Fingerprint()}"));
        }
    }
    // Consolidated live electricity witness: use already paid mixed
    // generation, pause ordinary production to isolate fuel conservation,
    // and compare individual ticks with split offline intervals and reload.
    var powerQcOnline=newPowerStore.Load()!.Session;
    foreach(var b in powerQcOnline.Buildings.Where(b=>SettlementSession.Definition(b.TypeId).IsManufacturing && b.Id!=factory).ToArray())
        Equal(true,powerQcOnline.TrySetProductionMode(b.Id,ProductionMode.Paused,0),"QC isolate ordinary fuel production");
    string unchangedOrder=powerQcOnline.Fingerprint();
    Equal(true,powerQcOnline.TrySetManufacturingOrder(factory,"make-gears",ProductionMode.Quantity,1),"QC reapply same powered order");
    Equal(unchangedOrder,powerQcOnline.Fingerprint(),"QC idempotent powered order preserves carry");
    var carryBeforeMove=System.Text.Json.JsonSerializer.Serialize(powerQcOnline.PowerCarry);
    var stockBeforeMove=powerQcOnline.Inventory;
    Equal(true,powerQcOnline.TryRelocate(new Dictionary<long,SettlementTile>{{oilGenerator,new(11,4)}}),"QC move paid oil generator");
    Equal(oilGenerator,powerQcOnline.BuildingAt(new(11,4))!.Id,"QC generator identity retained");
    Equal(carryBeforeMove,System.Text.Json.JsonSerializer.Serialize(powerQcOnline.PowerCarry),"QC moving preserves fuel and work carry");
    Equal(true,ReferenceEquals(stockBeforeMove,powerQcOnline.Inventory),"QC relocation costs no fuel or materials");
    string powerQcPath=Path.Combine(fuelDir,"power-qc.json");
    var powerQcStore=new SettlementSaveStore(powerQcPath);
    Equal(1L,powerQcStore.Save(powerQcOnline,offlineAnchor,0),"QC initial mixed generation checkpoint");
    var powerQcSplit=powerQcStore.Load()!.Session;
    // Integrated M04 witness: paid mixed generation and finite powered work
    // coexist with an owned battle, one banked wave and a frozen active wave.
    var integratedIndustry=powerQcStore.Load()!.Session;
    var integratedBattle=integratedIndustry.BeginStarterExpedition()
        ?? throw new InvalidOperationException("integrated paid industry expedition entry refused");
    Equal(true,integratedBattle.StartWave(),"integrated paid industry first wave starts");
    integratedBattle.AdvanceHost(TimeSpan.FromSeconds(30));
    Equal(1,integratedBattle.WaveReceipts.Count,"integrated first wave completed");
    Equal(true,integratedIndustry.SyncExpeditionRewards(),"integrated first wave banked");
    Equal(true,integratedBattle.StartWave(),"integrated second wave starts");
    integratedBattle.AdvanceHost(TimeSpan.FromMilliseconds(1375));
    Equal((int)ExpeditionPhase.Active,(int)integratedBattle.Phase,"integrated active second wave");
    int integratedTick=integratedBattle.EncounterTick;
    long integratedGold=integratedIndustry.Inventory.Get("gold").Quantity;
    long integratedXp=integratedIndustry.Experience;
    long integratedKeys=integratedIndustry.Keys,integratedGems=integratedIndustry.Gems;
    var integratedStore=new SettlementSaveStore(Path.Combine(fuelDir,"industry-battle-qc.json"));
    Equal(1L,integratedStore.Save(integratedIndustry,offlineAnchor,0),"integrated combined checkpoint");
    var integratedRestored=integratedStore.Load()!.Session;
    Equal(integratedIndustry.Fingerprint(),integratedRestored.Fingerprint(),"integrated combined checkpoint exact");
    Equal(true,integratedRestored.ManagementLocked,"integrated restored management lock");
    Equal(false,integratedRestored.TrySetProductionMode(factory,ProductionMode.Paused,0),"integrated cannot alter factory during battle");
    Equal(false,integratedRestored.TryDemolish(oilGenerator),"integrated cannot remove generator during battle");
    Equal(false,integratedRestored.SyncExpeditionRewards(),"integrated bank cannot be duplicated");
    for(int second=0;second<120;second++)integratedIndustry.AdvanceOneSecond();
    integratedRestored.AdvanceOffline(120);
    Equal(integratedIndustry.Fingerprint(),integratedRestored.Fingerprint(),"integrated online offline industry parity with battle");
    Equal(1L,integratedRestored.Inventory.Get("gears").Quantity,"integrated powered order completes during frozen battle");
    Equal(integratedTick,integratedRestored.OwnedExpedition!.EncounterTick,"integrated offline battle remains frozen");
    Equal(integratedGold,integratedRestored.Inventory.Get("gold").Quantity,"integrated no offline battle gold");
    Equal(integratedXp,integratedRestored.Experience,"integrated no passive XP");
    Equal(integratedKeys,integratedRestored.Keys,"integrated no passive keys");
    Equal(integratedGems,integratedRestored.Gems,"integrated no passive gems");
    Equal(2L,integratedStore.Save(integratedRestored,offlineAnchor.AddSeconds(120),1),"integrated post-catchup checkpoint");
    integratedRestored=integratedStore.Load()!.Session;
    Equal(integratedIndustry.Fingerprint(),integratedRestored.Fingerprint(),"integrated second reload exact");
    integratedBattle.Withdraw();
    integratedRestored.OwnedExpedition!.Withdraw();
    Equal(false,integratedRestored.SyncExpeditionRewards(),"integrated unfinished wave not paid");
    Equal(true,integratedIndustry.FinishExpedition(),"integrated online return");
    Equal(true,integratedRestored.FinishExpedition(),"integrated recovered return");
    Equal(false,integratedRestored.ManagementLocked,"integrated management released");
    Equal(integratedIndustry.Fingerprint(),integratedRestored.Fingerprint(),"integrated terminal return parity");
    Equal(integratedGold,integratedRestored.Inventory.Get("gold").Quantity,"integrated withdrawal retains only banked gold");
    var resetPowerOrder=powerQcStore.Load()!.Session;
    var priorFuelCarry=resetPowerOrder.PowerCarry.Fuel.Single();
    long priorFuelStock=resetPowerOrder.Inventory.Get("refined-fuel").Quantity;
    Equal(true,resetPowerOrder.TrySetProductionMode(factory,ProductionMode.Paused,0),"QC pause clears unpaid work");
    Equal(0,resetPowerOrder.PowerCarry.Work.Length,"QC order replacement discards fractional work");
    Equal(0,resetPowerOrder.Buildings.Single(x=>x.Id==factory).ElapsedSeconds,"QC order replacement clears whole work");
    Equal(priorFuelCarry,resetPowerOrder.PowerCarry.Fuel.Single(),"QC order replacement retains generator carry");
    resetPowerOrder.AdvanceOneSecond();
    Equal(priorFuelStock,resetPowerOrder.Inventory.Get("refined-fuel").Quantity,"QC paused factory burns no fuel");
    Equal(priorFuelCarry,resetPowerOrder.PowerCarry.Fuel.Single(),"QC idle generator retains paid fuel");
    long qcFuelOpening=powerQcOnline.Inventory.Get("refined-fuel").Quantity;
    long qcCreditOpening=powerQcOnline.PowerCarry.Fuel.Single().Credit;
    long qcFuelDebited=0,qcFuelGenerated=0,qcSolarGenerated=0,qcShortage=0;
    for(int sec=0;sec<120;sec++)
    {
        long creditBefore=powerQcOnline.PowerCarry.Fuel.SingleOrDefault(x=>x.FacilityId==oilGenerator)?.Credit??0;
        powerQcOnline.AdvanceOneSecond();
        var sample=powerQcOnline.LastPowerTick!;
        var row=sample.Generators.Single(x=>x.FacilityId==oilGenerator);
        Equal(creditBefore+row.FuelDebited*240,row.Generated+row.NextCredit,"QC exact oil energy conservation per tick");
        Equal(row.Generated,sample.Delivery.FuelRequested,"QC actual oil dispatch agrees with grid");
        Equal(sample.Delivery.Demand,sample.Delivery.Served+sample.Delivery.Unserved,"QC demand conservation");
        Equal(Math.Min(sample.Delivery.Demand,20L),sample.Delivery.RenewableUsed,"QC solar always first");
        Equal(row.FuelDebited,sample.FuelDebits.Where(x=>x.ResourceId=="refined-fuel").Sum(x=>x.Quantity),"QC actual inventory debit agrees with generator");
        qcFuelDebited+=row.FuelDebited;qcFuelGenerated+=row.Generated;qcSolarGenerated+=sample.Delivery.RenewableUsed;
        if(sample.Delivery.Shortage)qcShortage++;
    }
    long qcCreditClosing=powerQcOnline.PowerCarry.Fuel.SingleOrDefault(x=>x.FacilityId==oilGenerator)?.Credit??0;
    Equal(qcCreditOpening+240*qcFuelDebited,qcFuelGenerated+qcCreditClosing,"QC cumulative oil conservation");
    Equal(qcFuelOpening-qcFuelDebited,powerQcOnline.Inventory.Get("refined-fuel").Quantity,"QC cumulative inventory debit");
    Equal(true,qcFuelGenerated>0 && qcSolarGenerated>0,"QC both supply types actually dispatched");
    Equal(1L,powerQcOnline.Inventory.Get("gears").Quantity,"QC finite gear output exactly one");
    var qcPart1=powerQcSplit.AdvanceOffline(7);
    Equal(2L,powerQcStore.Save(powerQcSplit,offlineAnchor.AddSeconds(7),1),"QC mid-order checkpoint");
    powerQcSplit=powerQcStore.Load()!.Session;
    var qcPart2=powerQcSplit.AdvanceOffline(113);
    Equal(120L,qcPart1.ElapsedSeconds+qcPart2.ElapsedSeconds,"QC split offline elapsed conservation");
    Equal(qcShortage,qcPart1.PowerShortageSeconds+qcPart2.PowerShortageSeconds,"QC split offline shortage parity");
    Equal(powerQcOnline.Fingerprint(),powerQcSplit.Fingerprint(),"QC 120 second online split offline restart parity");

    for(int sec=0;sec<60;sec++)oilPower.AdvanceOneSecond();
    newPowerReload.AdvanceOffline(60);
    Equal(oilPower.Fingerprint(),newPowerReload.Fingerprint(),"mixed generation online offline parity");
    Equal(1L,newPowerReload.Inventory.Get("gears").Quantity,"mixed generation completes gears");
    Equal(0L,newPowerReload.PowerPreview().FuelRequested,"completed order no generation");
    newPowerReload.AdvanceOneSecond();
    Equal(0L,newPowerReload.LastPowerTick!.Delivery.Served,"idle plant delivers no power");
    Equal(0,newPowerReload.LastPowerTick.FuelDebits.Count,"idle plant spends no fuel");
    Equal(60L,newPowerReload.LastPowerTick.InstalledCapacity,"idle installed capacity retained");
    Equal(true,newPowerReload.TryDemolish(oilGenerator),"oil removal");
    Equal(0,newPowerReload.PowerCarry.Fuel.Length,"oil removal discards carry");
    var forgedV13=new SettlementSaveStore(HistoricalSave(newPowerPath,Path.Combine(fuelDir,"invalid-v13.json"),13));
    Throws<InvalidDataException>(()=>forgedV13.Load(),"old schema cannot claim solar or oil");
}
finally{if(Directory.Exists(fuelDir))Directory.Delete(fuelDir,true);}

// Live shared allocation and schema-6 credit persistence with two actual
// workshops. Earn HQ2 through ordinary completed waves, no debug grants.
var allocationLive=OfflineFixture(false);
var allocationBattle=allocationLive.BeginStarterExpedition()!;
for(int wave=0;wave<2;wave++)
{
    Equal(true,allocationBattle.StartWave(),"allocation fixture wave");
    allocationBattle.AdvanceHost(TimeSpan.FromSeconds(100));
    allocationLive.SyncExpeditionRewards();
}
allocationBattle.Withdraw();allocationLive.FinishExpedition();
allocationLive.AdvanceOffline(120);
Equal((int)UpgradeResult.Allowed,(int)allocationLive.TryUpgradeHeadquarters(),"allocation fixture HQ2");
long firstWorkshop=allocationLive.BuildingAt(new(6,5))!.Id;
// Fill to capacity, then consume no stock directly: use a crafted
// warehouse to open more room and run simultaneous target orders.
Equal((int)BuildResult.Allowed,(int)allocationLive.TryBuild("workshop",new(6,6)),"second workshop constructed");
long secondWorkshop=allocationLive.BuildingAt(new(6,6))!.Id;
Equal(true,allocationLive.TrySetProductionMode(firstWorkshop,ProductionMode.Paused,0),"pause first workshop");
Equal(true,allocationLive.TrySetProductionMode(secondWorkshop,ProductionMode.Paused,0),"pause second workshop");
allocationLive.AdvanceOffline(120);
Equal(4L,allocationLive.Inventory.Get("plank").Quantity,"fixture full output");
Equal((int)BuildResult.Allowed,(int)allocationLive.TryBuild("crafted-warehouse",new(5,5)),"additional output space");
allocationLive.AdvanceOffline(120);
Equal(true,allocationLive.TrySetProductionMode(firstWorkshop,ProductionMode.Quantity,1),"one batch to make odd output");
allocationLive.AdvanceOffline(60);
Equal(5L,allocationLive.Inventory.Get("plank").Quantity,"odd output stock");
Equal(true,allocationLive.TrySetProductionMode(firstWorkshop,ProductionMode.Continuous,0),"first simultaneous demand");
Equal(true,allocationLive.TrySetProductionMode(secondWorkshop,ProductionMode.Continuous,0),"second simultaneous demand");
// Two synchronized workshops, one remaining slot after three paired
// batches. Inspect the due fourth batch before advancing the real reducer.
for(int i=0;i<23;i++)allocationLive.AdvanceOneSecond();
Equal(11L,allocationLive.Inventory.Get("plank").Quantity,"one shared output slot remaining");
string allocationInspectBefore=allocationLive.Fingerprint();
var allocationInspect=allocationLive.InspectIndustry();
Equal(1,allocationInspect.Facilities.Count(x=>x.Condition==IndustrialFacilityCondition.SharedMaterialConstraint),
    "due ordinary batch deferred by shared capacity");
Equal(true,IndustrialRecommendations.Inspect(allocationInspect).Any(x=>x.Kind==IndustrialRecommendationKind.ReviewSharedOrders),
    "shared allocation advice");
Equal(allocationInspectBefore,allocationLive.Fingerprint(),"allocation inspection does not advance cursor or fairness");
allocationLive.AdvanceOffline(97);
Equal(12L,allocationLive.Inventory.Get("plank").Quantity,"shared output capacity honored");
Equal(2,allocationLive.ManufacturingFairnessCredits.Count,"live contention leaves two fractional credits");
Equal(true,allocationLive.ManufacturingFairnessCredits.Values.Contains(500000),"loser retains fractional entitlement");
Equal(true,allocationLive.ManufacturingFairnessCredits.Values.Contains(-500000),"winner debits fractional entitlement");
string fairnessDir=Path.Combine(Path.GetTempPath(),"tower-fairness-"+Guid.NewGuid().ToString("N"));
try
{
    string fairnessPath=Path.Combine(fairnessDir,"civilization.json");
    var fairnessStore=new SettlementSaveStore(fairnessPath);
    Equal(1L,fairnessStore.Save(allocationLive,offlineAnchor,0),"fairness ledger saved atomically");
    var fairnessReloaded=fairnessStore.Load()!.Session;
    Equal(allocationLive.Fingerprint(),fairnessReloaded.Fingerprint(),"nonzero live credit roundtrip");
    Equal(true,allocationLive.ManufacturingFairnessCredits.All(x=>fairnessReloaded.ManufacturingFairnessCredits[x.Key]==x.Value),"exact saved credits");
    for(int sec=0;sec<500;sec++)allocationLive.AdvanceOneSecond();
    fairnessReloaded.AdvanceOffline(500);
    Equal(allocationLive.Fingerprint(),fairnessReloaded.Fingerprint(),"blocked online/offline fairness parity");
    Equal(true,fairnessReloaded.TrySetProductionMode(firstWorkshop,ProductionMode.Paused,0),"replace order resets credit");
    Equal(false,fairnessReloaded.ManufacturingFairnessCredits.ContainsKey(firstWorkshop),"pause removes owed credit");
    Equal(true,fairnessReloaded.TryDemolish(secondWorkshop),"demolish workshop");
    Equal(0,fairnessReloaded.ManufacturingFairnessCredits.Count,"demolition removes remaining credit");
    // A legacy shape has no persisted entitlement. Reopen with empty credit
    // and identical material/building state, then save as schema 6.
    var legacyFair=new SettlementSaveStore(HistoricalSave(fairnessPath,Path.Combine(fairnessDir,"v5.json"),5));
    var legacyFairLoaded=legacyFair.Load()!.Session;
    Equal(0,legacyFairLoaded.ManufacturingFairnessCredits.Count,"schema 5 starts without fairness credit");
    Equal(12L,legacyFairLoaded.Inventory.Get("plank").Quantity,"legacy material stock unchanged");
    Equal(2L,legacyFair.Save(legacyFairLoaded,offlineAnchor,1),"schema 5 migrates");
    var invalidFair=new SettlementSaveStore(HistoricalSave(fairnessPath,Path.Combine(fairnessDir,"invalid-v5.json"),5,retainFutureFlags:true));
    Throws<InvalidDataException>(()=>invalidFair.Load(),"legacy schema cannot carry future ledger");
}
finally{if(Directory.Exists(fairnessDir))Directory.Delete(fairnessDir,true);}

// M04.03 distinct paid base tower, independent from starter branch tiers,
// with exact owned checkpoint restoration and prior schema compatibility.
var ballistaSettlement=OfflineFixture(false);
Equal((int)UpgradeResult.InsufficientMaterials,(int)ballistaSettlement.CheckBallistaResearch(),"ballista requires earned recipe");
var lockedBallistaRun=ballistaSettlement.BeginStarterExpedition()!;
Equal((int)TowerPlacementResult.NotInLoadout,(int)lockedBallistaRun.TryPlaceTower(BattleTowerCatalog.Ballista.Id,new(2000,4500)),"locked ballista cannot deploy");
Equal((int)UpgradeResult.ExpeditionInProgress,(int)ballistaSettlement.TryResearchBallista(),"research locked during battle");
lockedBallistaRun.StartWave();lockedBallistaRun.AdvanceHost(TimeSpan.FromSeconds(30));
lockedBallistaRun.Withdraw();ballistaSettlement.FinishExpedition();
ballistaSettlement.AdvanceOffline(120);
long ballistaGold=ballistaSettlement.Inventory.Get("gold").Quantity;
long ballistaWood=ballistaSettlement.Inventory.Get("wood").Quantity;
long ballistaPlank=ballistaSettlement.Inventory.Get("plank").Quantity;
long ballistaXp=ballistaSettlement.Experience;
Equal((int)UpgradeResult.Allowed,(int)ballistaSettlement.TryResearchBallista(),"paid ballista base research");
Equal(ballistaGold-20,ballistaSettlement.Inventory.Get("gold").Quantity,"ballista gold cost");
Equal(ballistaWood-4,ballistaSettlement.Inventory.Get("wood").Quantity,"ballista wood cost");
Equal(ballistaPlank-1,ballistaSettlement.Inventory.Get("plank").Quantity,"ballista crafted cost");
Equal(ballistaXp+5,ballistaSettlement.Experience,"ballista one-time research XP");
Equal((int)UpgradeResult.Complete,(int)ballistaSettlement.TryResearchBallista(),"no repeat unlock");
Equal(default(TowerTiers),ballistaSettlement.StarterUnlocks,"ballista base does not unlock starter tiers");
var ballistaRun=ballistaSettlement.BeginStarterExpedition()!;
Equal(true,ballistaRun.HasTowerInLoadout(BattleTowerCatalog.Ballista.Id),"earned loadout includes ballista");
Equal((int)TowerPlacementResult.Allowed,(int)ballistaRun.TryPlaceTower(BattleTowerCatalog.Ballista.Id,new(2000,4500)),"ballista deploy");
Equal(60,ballistaRun.Coins,"ballista temporary coin cost");
Equal((int)TowerUpgradeResult.NotUnlocked,(int)ballistaRun.CheckTowerUpgrade(1,0),"ballista upgrade thresholds not granted");
Equal(8,TowerCombat.Stats(default,null,BattleTowerCatalog.Ballista.Id).Damage,"ballista distinct damage");
Equal(4800,TowerCombat.Stats(default,null,BattleTowerCatalog.Ballista.Id).Range,"ballista distinct range");
ballistaRun.StartWave();ballistaRun.AdvanceHost(TimeSpan.FromMilliseconds(100));
Equal(8L,ballistaRun.Towers[0].DamageDealt,"ballista actual combat damage");
string ballistaSaveDir=Path.Combine(Path.GetTempPath(),"tower-ballista-"+Guid.NewGuid().ToString("N"));
try
{
    var ballistaSave=new SettlementSaveStore(Path.Combine(ballistaSaveDir,"civilization.json"));
    ballistaSave.Save(ballistaSettlement,offlineAnchor,0);
    var restoredBallista=ballistaSave.Load()!.Session;
    Equal(true,restoredBallista.BallistaUnlocked,"ballista entitlement persisted");
    Equal(true,ballistaRun.Towers.SequenceEqual(restoredBallista.OwnedExpedition!.Towers),"ballista tower checkpoint");
    Equal(false,restoredBallista.SyncExpeditionRewards(),"ballista checkpoint cannot double grant");
    string current=Path.Combine(ballistaSaveDir,"civilization.json");
    var v3Store=new SettlementSaveStore(HistoricalSave(current,Path.Combine(ballistaSaveDir,"v3.json"),3));
    var v3=v3Store.Load()!;
    Equal(true,v3.Session.BallistaUnlocked,"schema 3 retains earned ballista");
    Equal(false,v3.Session.SlowingUnlocked||v3.Session.AntiAirUnlocked,"schema 3 missing flags default false");
    Equal(true,ballistaRun.Towers.SequenceEqual(v3.Session.OwnedExpedition!.Towers),"schema 3 retains active towers");
    Equal(2L,v3Store.Save(v3.Session,offlineAnchor,1),"schema 3 resaves as current");
    Equal(v3.Session.Fingerprint(),v3Store.Load()!.Session.Fingerprint(),"schema 3 migrated state exact");
    var rejectedV2=new SettlementSaveStore(HistoricalSave(current,Path.Combine(ballistaSaveDir,"invalid-v2.json"),2,retainFutureFlags:true));
    Throws<InvalidDataException>(()=>rejectedV2.Load(),"schema 2 cannot claim ballista");
}
finally {if(Directory.Exists(ballistaSaveDir)) Directory.Delete(ballistaSaveDir,true);}


// M04.03 crowd-control unlock, live slowing, saved attribution and expiry.
var slowSettlement=OfflineFixture(false);
var slowSeed=slowSettlement.BeginStarterExpedition()!;
Equal((int)TowerPlacementResult.NotInLoadout,(int)slowSeed.TryPlaceTower(BattleTowerCatalog.Slowing.Id,new(2000,4500)),"locked slowing tower");
slowSeed.StartWave();slowSeed.AdvanceHost(TimeSpan.FromSeconds(30));
slowSeed.Withdraw();slowSettlement.FinishExpedition();slowSettlement.AdvanceOffline(120);
Equal((int)UpgradeResult.Allowed,(int)slowSettlement.TryResearchSlowing(),"earned slowing research");
Equal((int)UpgradeResult.Complete,(int)slowSettlement.TryResearchSlowing(),"no duplicate slowing research");
Equal(false,slowSettlement.BallistaUnlocked,"slow independent of ballista");
var slowOwned=slowSettlement.BeginStarterExpedition()!;
Equal((int)TowerPlacementResult.Allowed,(int)slowOwned.TryPlaceTower(BattleTowerCatalog.Slowing.Id,new(2000,4500)),"slowing deploy");
Equal(75,slowOwned.Coins,"slowing coin cost");
slowOwned.StartWave();slowOwned.AdvanceHost(TimeSpan.FromMilliseconds(100));
var slowEnemy=slowOwned.ActiveEnemies[0];
Equal(true,slowEnemy.Effects.Slow.Active,"slowing applied by actual attack");
Equal(30,slowEnemy.Effects.Slow.Magnitude,"owned slowing strength");
Equal(true,slowOwned.TrySellTower(slowOwned.Towers[0].Id),"sell slowing source");
string slowSaveDir=Path.Combine(Path.GetTempPath(),"tower-slow-"+Guid.NewGuid().ToString("N"));
try
{
    var slowSave=new SettlementSaveStore(Path.Combine(slowSaveDir,"civilization.json"));
    slowSave.Save(slowSettlement,offlineAnchor,0);
    var slowRestored=slowSave.Load()!.Session;
    Equal(true,slowRestored.SlowingUnlocked,"slowing entitlement restored");
    var slowReloaded=slowRestored.OwnedExpedition!;
    Equal(true,slowOwned.ActiveEnemies.SequenceEqual(slowReloaded.ActiveEnemies),"sold slowing attribution persisted");
    slowOwned.AdvanceHost(TimeSpan.FromSeconds(1));slowReloaded.AdvanceHost(TimeSpan.FromSeconds(1));
    Equal(true,slowOwned.ActiveEnemies.SequenceEqual(slowReloaded.ActiveEnemies),"slowing movement after restore deterministic");
    Equal(3150,slowReloaded.ActiveEnemies[0].Distance-slowEnemy.Distance,"slowing reduces movement");
    slowOwned.AdvanceHost(TimeSpan.FromSeconds(2));slowReloaded.AdvanceHost(TimeSpan.FromSeconds(2));
    Equal(true,slowOwned.ActiveEnemies.SequenceEqual(slowReloaded.ActiveEnemies),"slowing expiry deterministic");
    Equal(false,slowReloaded.ActiveEnemies[0].Effects.Slow.Active,"slowing expires without source");
    var v4Store=new SettlementSaveStore(HistoricalSave(Path.Combine(slowSaveDir,"civilization.json"),Path.Combine(slowSaveDir,"v4.json"),4));
    var v4=v4Store.Load()!;
    Equal(true,v4.Session.SlowingUnlocked,"schema 4 retains slowing entitlement");
    Equal(false,v4.Session.AntiAirUnlocked,"schema 4 missing anti-air defaults false");
    Equal(true,v4.Session.OwnedExpedition!.ActiveEnemies.Single().Effects.Slow.Active,"schema 4 retains sold-source slow");
    Equal(2L,v4Store.Save(v4.Session,offlineAnchor,1),"schema 4 resaves as current");
    Equal(v4.Session.Fingerprint(),v4Store.Load()!.Session.Fingerprint(),"schema 4 migrated state exact");
}
finally {if(Directory.Exists(slowSaveDir)) Directory.Delete(slowSaveDir,true);}


// M04.03 authored flying mix and compatibility with the former T2 schedule.
Equal(ExpeditionPlan.Version,StarterExpeditions.RestorePlan(2,ExpeditionPlan.Version).ContentVersion,"legacy T2 content retained");
Equal(true,ExpeditionPlan.LegacyStarterTierTwo.Enemies.Values.All(e=>e.Movement==EnemyMovement.Ground),"legacy T2 unchanged");
Equal(ExpeditionPlan.AirVersion,StarterExpeditions.Plan(2).ContentVersion,"new T2 content version");

 // M06 candidate catalog, separate from the existing owned-run entry.
 var catalogEntries=ExpeditionCatalog.Entries;
 Equal(10,catalogEntries.Count,"M06 two five-tier levels");
 Equal(10,catalogEntries.Select(e=>e.Identity).Distinct().Count(),"M06 stable unique level-tier identity");
 foreach(var levelGroup in catalogEntries.GroupBy(e=>e.Identity.Level))
 {
     Equal(true,levelGroup.Select(e=>e.Identity.Tier).SequenceEqual(Enumerable.Range(1,5)),"M06 exactly five ordered tiers");
     Equal(1,levelGroup.Select(e=>e.RequiredHeadquartersLevel).Distinct().Count(),"M06 HQ gate per level");
 }
 foreach(var entry in catalogEntries)
 {
     Equal(10*entry.Identity.Tier,entry.OrdinaryWaves,"M06 ordinary wave metadata");
     Equal(entry.Identity.Tier-1,entry.MiniBossEncounters,"M06 mini-boss metadata");
     Equal(11*entry.Identity.Tier,entry.TotalEncounters,"M06 encounter metadata");
     if(entry.Plan is not ExpeditionPlan plan)continue;
     Equal(entry.OrdinaryWaves,plan.OrdinaryWaveCount,"M06 authored ordinary count");
     Equal(entry.TotalEncounters,plan.Encounters.Count,"M06 authored encounter count");
     Equal(entry.MiniBossEncounters,plan.Encounters.Count(e=>e.MiniBoss),"M06 authored miniboss count");
     Equal(1,plan.Encounters.Count(e=>e.Final),"M06 one final boss encounter");
     Equal(true,plan.Encounters.Where(e=>e.Final||e.MiniBoss).All(e=>e.Spawns.Any(s=>!plan.Enemies[s.EnemyId].IsBoss)),"M06 boss accompaniments");
 }
 Equal(true,ReferenceEquals(ExpeditionPlan.Starter,ExpeditionCatalog.Find(new(1,1))!.Plan),"M06 original T1 plan unchanged");
 Equal(true,ReferenceEquals(ExpeditionPlan.StarterTierTwo,ExpeditionCatalog.Find(new(1,2))!.Plan),"M06 original T2 plan unchanged");
 var candidateThree=ExpeditionCatalog.Find(new(1,3))!.Plan!;
 var candidateFour=ExpeditionCatalog.Find(new(1,4))!.Plan!;
 var candidateFive=ExpeditionCatalog.Find(new(1,5))!.Plan!;
 var candidateTwoOne=ExpeditionCatalog.Find(new(2,1))!.Plan!;
 Equal(10,catalogEntries.Count(e=>e.ContentReady),"M06 authored catalog count");
 Equal(ExpeditionCatalog.TierFourVersion+ExpeditionCatalog.EconomyRevisionSuffix,candidateFour.ContentVersion,"M06 L1T4 version");
 Equal(ExpeditionCatalog.TierFiveVersion+ExpeditionCatalog.EconomyRevisionSuffix,candidateFive.ContentVersion,"M06 L1T5 version");
 foreach(var pair in new[]{(Previous:candidateThree,Current:candidateFour),(Previous:candidateFour,Current:candidateFive)})
 {
     Equal(true,pair.Previous.Encounters.Take(pair.Previous.Encounters.Count-1).SequenceEqual(
         pair.Current.Encounters.Take(pair.Previous.Encounters.Count-1)),"M06 previous nonterminal encounters retained");
     Equal(true,pair.Current.Encounters[pair.Previous.Encounters.Count-1].MiniBoss,"M06 extension replaces earlier final with mini-boss");
     Equal(true,pair.Current.Encounters.TakeLast(11).Take(10).All(e=>e.Spawns.GroupBy(s=>s.Tick).Any(g=>g.Count()>1)),"M06 authored overlapping later arrivals");
     Equal(true,pair.Current.Encounters.TakeLast(11).All(e=>e.Spawns.Any(s=>s.EnemyId=="winged-scout") &&
         e.Spawns.Any(s=>s.EnemyId=="swift-flier")),"M06 later ground and air mixes");
     Equal(true,pair.Current.Encounters.TakeLast(11).All(e=>e.Spawns.Any(s=>pair.Current.Enemies[s.EnemyId].Movement==EnemyMovement.Ground)),"M06 later ground support");
 }
 Equal(true,ReferenceEquals(candidateFour,ExpeditionCatalog.RestorePlan(new(1,4),ExpeditionCatalog.TierFourVersion+ExpeditionCatalog.EconomyRevisionSuffix)),"M06 exact T4 restore");
 Equal(true,ReferenceEquals(candidateFive,ExpeditionCatalog.RestorePlan(new(1,5),ExpeditionCatalog.TierFiveVersion+ExpeditionCatalog.EconomyRevisionSuffix)),"M06 exact T5 restore");
 Throws<FormatException>(()=>ExpeditionCatalog.RestorePlan(new(1,5),ExpeditionCatalog.TierFourVersion+ExpeditionCatalog.EconomyRevisionSuffix),"M06 cross-tier version rejected");
 Equal(ExpeditionCatalog.TierThreeVersion+ExpeditionCatalog.EconomyRevisionSuffix,candidateThree.ContentVersion,"M06 L1T3 version");
 Equal(ExpeditionCatalog.LevelTwoVersion,candidateTwoOne.ContentVersion,"M06 L2T1 version");
 Equal(true,candidateThree.Encounters[10].MiniBoss && candidateThree.Encounters[21].MiniBoss && candidateThree.Encounters[32].Final,"M06 L1T3 exact boss positions");
 Equal(false,candidateTwoOne.Route.Points.SequenceEqual(candidateThree.Route.Points),"M06 fixed regional route differs");
 Equal(true,candidateTwoOne.Enemies["guard"].Health>candidateThree.Enemies["guard"].Health &&
     candidateTwoOne.Enemies["guard"].MovementPerTick<candidateThree.Enemies["guard"].MovementPerTick &&
     candidateTwoOne.OrdinaryWaveCount<candidateThree.OrdinaryWaveCount,"M06 shorter stronger slower higher-level encounter");
 var noCatalogVictories=new Dictionary<int,int>();
 var catalogVictories=new Dictionary<int,int>{{1,2}};
 Equal((int)ExpeditionAccess.HeadquartersLevel,(int)ExpeditionCatalog.Check(new(2,1),1,noCatalogVictories),"M06 higher level HQ gate");
 Equal((int)ExpeditionAccess.Allowed,(int)ExpeditionCatalog.Check(new(2,1),2,noCatalogVictories),"M06 independent higher level T1");
 Equal((int)ExpeditionAccess.PreviousVictory,(int)ExpeditionCatalog.Check(new(1,3),2,noCatalogVictories),"M06 no skipped tier");
 Equal((int)ExpeditionAccess.Allowed,(int)ExpeditionCatalog.Check(new(1,3),2,catalogVictories),"M06 T3 after T2");
 Equal((int)ExpeditionAccess.PreviousVictory,(int)ExpeditionCatalog.Check(new(1,4),2,catalogVictories),"M06 T4 requires T3 victory");
 Equal((int)ExpeditionAccess.Allowed,(int)ExpeditionCatalog.Check(new(1,4),1,new Dictionary<int,int>{{1,3}}),"M06 T4 unlock");
 Equal((int)ExpeditionAccess.PreviousVictory,(int)ExpeditionCatalog.Check(new(1,5),2,new Dictionary<int,int>{{1,3}}),"M06 T5 requires T4 victory");
 Equal((int)ExpeditionAccess.Allowed,(int)ExpeditionCatalog.Check(new(1,5),1,new Dictionary<int,int>{{1,4}}),"M06 T5 unlock");
 var uplandsVersions=new[]{ExpeditionCatalog.LevelTwoVersion,ExpeditionCatalog.LevelTwoTierTwoVersion+ExpeditionCatalog.EconomyRevisionSuffix,
     ExpeditionCatalog.LevelTwoTierThreeVersion+ExpeditionCatalog.EconomyRevisionSuffix,ExpeditionCatalog.LevelTwoTierFourVersion+ExpeditionCatalog.EconomyRevisionSuffix,ExpeditionCatalog.LevelTwoTierFiveVersion+ExpeditionCatalog.EconomyRevisionSuffix};
 Equal(true,candidateTwoOne.Enemies.Values.All(e=>e.Movement==EnemyMovement.Ground),"M06 original L2T1 stays ground only");
 for(int tier=2;tier<=5;tier++)
 {
     var previous=ExpeditionCatalog.Find(new(2,tier-1))!.Plan!;
     var current=ExpeditionCatalog.Find(new(2,tier))!.Plan!;
     Equal(uplandsVersions[tier-1],current.ContentVersion,"M06 exact uplands version");
     Equal(true,ReferenceEquals(current,ExpeditionCatalog.RestorePlan(new(2,tier),uplandsVersions[tier-1])),"M06 exact uplands restore");
     Throws<FormatException>(()=>ExpeditionCatalog.RestorePlan(new(2,tier),uplandsVersions[tier-2]),"M06 incorrect uplands version rejected");
     Equal(true,previous.Encounters.Take(previous.Encounters.Count-1).SequenceEqual(
         current.Encounters.Take(previous.Encounters.Count-1)),"M06 uplands nonterminal prefix retained");
     Equal(true,previous.Enemies.All(e=>current.Enemies[e.Key]==e.Value),"M06 existing uplands enemy stats preserved");
     Equal(true,current.Route.Points.SequenceEqual(candidateTwoOne.Route.Points),"M06 uplands route retained");
     Equal(true,current.Encounters[previous.Encounters.Count-1].MiniBoss,"M06 uplands boundary mini boss");
     Equal(true,current.Encounters.TakeLast(11).All(e=>e.Spawns.Any(s=>s.EnemyId=="winged-scout") &&
         e.Spawns.Any(s=>s.EnemyId=="swift-flier") && e.Spawns.Any(s=>current.Enemies[s.EnemyId].Movement==EnemyMovement.Ground)),"M06 uplands mixed air and ground");
     Equal(true,current.Encounters.TakeLast(11).Take(10).All(e=>e.Spawns.GroupBy(s=>s.Tick).Any(g=>g.Count()>1)),"M06 uplands grouped arrivals");
     Equal((int)ExpeditionAccess.PreviousVictory,(int)ExpeditionCatalog.Check(new(2,tier),2,new Dictionary<int,int>{{1,5},{2,tier-2}}),"M06 L1 cannot substitute uplands victory");
     Equal((int)ExpeditionAccess.Allowed,(int)ExpeditionCatalog.Check(new(2,tier),2,new Dictionary<int,int>{{2,tier-1}}),"M06 independent uplands unlock");
     Equal((int)ExpeditionAccess.HeadquartersLevel,(int)ExpeditionCatalog.Check(new(2,tier),1,new Dictionary<int,int>{{2,tier-1}}),"M06 uplands HQ gate");
 }
 Equal((int)ExpeditionAccess.Allowed,(int)ExpeditionCatalog.Check(new(1,1),2,catalogVictories),"M06 replay earlier tier");
 Equal((int)ExpeditionAccess.ActiveRun,(int)ExpeditionCatalog.Check(new(2,1),2,noCatalogVictories,true),"M06 active run lock");
 Equal((int)ExpeditionAccess.CommanderAssigned,(int)ExpeditionCatalog.Check(new(2,1),2,noCatalogVictories,commanderAssigned:true),"M06 assigned commander lock");
 Equal((int)ExpeditionAccess.Unknown,(int)ExpeditionCatalog.Check(new(1,6),2,noCatalogVictories),"M06 sixth tier rejected");
 Throws<ArgumentException>(()=>ExpeditionCatalog.Check(new(1,1),2,new Dictionary<int,int>{{1,6}}),"M06 invalid level progress");
 Equal(0,noCatalogVictories.Count,"M06 pure eligibility never grants progress");
 Equal((int)ExpeditionAccess.ContentPending,(int)StarterExpeditions.Check(3,2,2,false),"M06 candidate does not activate owned T3");
 Console.WriteLine("TOWER_M06_EXPEDITION_CATALOG_OK entries=10 authored=10");

Equal(10,ExpeditionPlan.StarterTierTwo.Encounters.SelectMany(e=>e.Spawns).Count(s=>s.EnemyId=="winged-scout"),"ten ordinary flight spawns");
Equal(3,ExpeditionPlan.StarterTierTwo.Encounters.SelectMany(e=>e.Spawns).Count(s=>s.EnemyId=="swift-flier"),"three direct flight spawns");
var aerialFixture=new SettlementSession();
var aerialLocked=aerialFixture.BeginStarterExpedition()!;
Equal((int)TowerPlacementResult.NotInLoadout,(int)aerialLocked.TryPlaceTower(BattleTowerCatalog.AntiAir.Id,new(2000,4500)),"anti-air locked until paid");
Equal((int)UpgradeResult.ExpeditionInProgress,(int)aerialFixture.TryResearchAntiAir(),"anti-air research locked during run");
var aerialPlan=ExpeditionPlan.StarterTierTwo;
var aerialTargets=new[]{new ExpeditionEnemy(1,"scout",12,1000),new ExpeditionEnemy(2,"winged-scout",12,1000),new ExpeditionEnemy(3,"swift-flier",10,1000)};
Equal(1L,TowerCombat.SelectTarget(aerialPlan.Route,new(2000,4500),4800,TargetPriority.First,aerialTargets,aerialPlan,BattleTowerCatalog.Ballista)!.Id,"ground tower ignores flying");
Equal(true,TowerCombat.SelectTarget(aerialPlan.Route,new(2000,4500),4800,TargetPriority.First,aerialTargets,aerialPlan,BattleTowerCatalog.AntiAir)!.Id!=1,"anti-air ignores ground");
var aerialSavedRun=campaign.BeginStarterExpedition(2)!;
Equal((int)TowerPlacementResult.Allowed,(int)aerialSavedRun.TryPlaceTower(BattleTowerCatalog.AntiAir.Id,new(2000,4500)),"owned air defense checkpoint");
string aerialDir=Path.Combine(Path.GetTempPath(),"tower-air-"+Guid.NewGuid().ToString("N"));
try
{
    var aerialStore=new SettlementSaveStore(Path.Combine(aerialDir,"civilization.json"));
    aerialStore.Save(campaign,offlineAnchor,0);
    var loadedAir=aerialStore.Load()!.Session;
    Equal(true,loadedAir.AntiAirUnlocked,"anti-air permanent save");
    Equal(ExpeditionPlan.AirVersion,loadedAir.OwnedExpedition!.Plan.ContentVersion,"authored air content checkpoint");
    Equal(true,aerialSavedRun.Towers.SequenceEqual(loadedAir.OwnedExpedition.Towers),"air tower restores exactly");
}
finally {if(Directory.Exists(aerialDir)) Directory.Delete(aerialDir,true);}
aerialSavedRun.Withdraw();campaign.FinishExpedition();

// Historical schema 2, legacy T2 plan pinning and an actual mixed-flight
// wave roundtrip after eleven legitimately completed encounters.
string migrationDir=Path.Combine(Path.GetTempPath(),"tower-migration-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(migrationDir);
try
{
    string cleanPath=Path.Combine(migrationDir,"clean.json");
    var cleanStore=new SettlementSaveStore(cleanPath);
    var clean=OfflineFixture(false);
    clean.AdvanceOffline(17);
    cleanStore.Save(clean,offlineAnchor,0);
    var v2Store=new SettlementSaveStore(HistoricalSave(cleanPath,Path.Combine(migrationDir,"v2.json"),2));
    var v2=v2Store.Load()!;
    Equal(clean.Fingerprint(false),v2.Session.Fingerprint(false),"schema 2 missing flags preserve settlement");
    Equal(0L,v2.Session.EventElapsedSeconds,"schema 2 missing flags preserve settlement: new event clock starts at zero");
    Equal(false,v2.Session.BallistaUnlocked||v2.Session.SlowingUnlocked||v2.Session.AntiAirUnlocked,"schema 2 grants no new tower");
    Equal(2L,v2Store.Save(v2.Session,offlineAnchor,1),"schema 2 resaves as current");
    Equal(clean.Fingerprint(false),v2Store.Load()!.Session.Fingerprint(false),"schema 2 migrated state exact");
    Equal(0L,v2Store.Load()!.Session.EventElapsedSeconds,"schema 2 migrated state exact: new event clock starts at zero");

    var legacySeed=campaign.BeginStarterExpedition(2)!;
    Equal((int)TowerPlacementResult.Allowed,(int)legacySeed.TryPlaceTower(starterTower,new(2000,4500)),"legacy fixture ground tower");
    legacySeed.StartWave();legacySeed.AdvanceHost(TimeSpan.FromMilliseconds(1375));
    string legacySource=Path.Combine(migrationDir,"legacy-source.json");
    new SettlementSaveStore(legacySource).Save(campaign,offlineAnchor,0);
    var legacyStore=new SettlementSaveStore(HistoricalSave(legacySource,Path.Combine(migrationDir,"legacy-v4.json"),4,legacyT2:true));
    var legacy=legacyStore.Load()!;
    var legacyRun=legacy.Session.OwnedExpedition!;
    Equal(ExpeditionPlan.Version,legacyRun.Plan.ContentVersion,"legacy T2 checkpoint stays pinned");
    Equal(false,legacy.Session.AntiAirUnlocked,"legacy T2 does not gain new entitlement");
    Equal(true,legacySeed.ActiveEnemies.SequenceEqual(legacyRun.ActiveEnemies),"legacy T2 exact active enemies");
    Equal(legacySeed.Coins,legacyRun.Coins,"legacy T2 exact coins");
    Equal(2L,legacyStore.Save(legacy.Session,offlineAnchor,1),"legacy T2 current envelope");
    Equal(ExpeditionPlan.Version,legacyStore.Load()!.Session.OwnedExpedition!.Plan.ContentVersion,"resave preserves legacy plan");
    var invalidAir=new SettlementSaveStore(HistoricalSave(legacySource,Path.Combine(migrationDir,"invalid-air-v4.json"),4));
    Throws<InvalidDataException>(()=>invalidAir.Load(),"schema 4 cannot claim new flight plan");
    legacySeed.Withdraw();campaign.FinishExpedition();

    var mixedRun=PlayCampaign(2,11);
    Equal(11,mixedRun.CompletedEncounters,"mixed fixture earns first eleven encounters");
    foreach(var tower in mixedRun.Towers.ToArray())
        Equal(true,mixedRun.TrySellTower(tower.Id),"remove tower to observe flight and ground simultaneously");
    Equal(true,mixedRun.StartWave(),"start first mixed-flight wave");
    mixedRun.AdvanceHost(TimeSpan.FromMilliseconds(1375));
    Equal(true,mixedRun.ActiveEnemies.Any(e=>mixedRun.Plan.Enemies[e.TypeId].Movement==EnemyMovement.Flying),"live flying enemy");
    Equal(true,mixedRun.ActiveEnemies.Any(e=>mixedRun.Plan.Enemies[e.TypeId].Movement==EnemyMovement.Ground),"live ground enemy");
    string mixedPath=Path.Combine(migrationDir,"mixed.json");
    var mixedStore=new SettlementSaveStore(mixedPath);
    mixedStore.Save(campaign,offlineAnchor,0);
    var mixedSession=mixedStore.Load()!.Session;
    var mixedRestored=mixedSession.OwnedExpedition!;
    Equal(ExpeditionPlan.AirVersion,mixedRestored.Plan.ContentVersion,"mixed checkpoint plan");
    Equal(true,mixedRun.ActiveEnemies.SequenceEqual(mixedRestored.ActiveEnemies),"mixed active enemies restore exactly");
    Equal(mixedRun.BankedRewards,mixedRestored.BankedRewards,"mixed prior rewards restore");
    Equal(mixedRun.AtRiskRewards,mixedRestored.AtRiskRewards,"mixed at-risk rewards restore");
    Equal(false,mixedSession.SyncExpeditionRewards(),"mixed checkpoint no duplicate bank");
    foreach(int ms in new[]{25,75,300,1250})
    {
        Equal(mixedRun.AdvanceHost(TimeSpan.FromMilliseconds(ms)),mixedRestored.AdvanceHost(TimeSpan.FromMilliseconds(ms)),"mixed deterministic tick budget");
        Equal(true,mixedRun.ActiveEnemies.SequenceEqual(mixedRestored.ActiveEnemies),"mixed deterministic movement");
        Equal(mixedRun.Health,mixedRestored.Health,"mixed deterministic health");
        Equal(mixedRun.Coins,mixedRestored.Coins,"mixed deterministic coins");
    }
    mixedRun.Withdraw();mixedRestored.Withdraw();
    campaign.FinishExpedition();mixedSession.FinishExpedition();
    Equal(campaign.Fingerprint(),mixedSession.Fingerprint(),"mixed withdrawal restores same earned settlement");
}
finally {if(Directory.Exists(migrationDir)) Directory.Delete(migrationDir,true);}

// M06.02 controlled balance matrix. These are disposable reducer runs,
// not owned settlements: no grants, unlocks, save writes or issuance.
// Use one common unupgraded HQ2 snapshot to isolate content differences
// across tiers and levels, and deliberately hold the starting defense fixed.
// Outcomes are observations, not assertions of a finalized difficulty curve.
foreach(var entry in ExpeditionCatalog.Entries)
{
    var plan=entry.Plan??throw new InvalidOperationException("M06 balance plan missing");
    var id=entry.Identity;
    var hq=HeadquartersCombatSnapshot.Capture(2);
    var allSpawns=plan.Encounters.SelectMany(w=>w.Spawns).Select(s=>plan.Enemies[s.EnemyId]).ToArray();
    long maxKillCoins=plan.Encounters.Select((wave,index)=>wave.Spawns.Sum(s=>(long)hq.KillCoins(plan.BaseKillCoinsAt(index,s.EnemyId)))).Sum();
    int maxWaveSpawns=plan.Encounters.Max(w=>w.Spawns.Count);
    Console.WriteLine($"TOWER_M06_PLAN_PRESSURE level={id.Level} tier={id.Tier} version={plan.ContentVersion} encounters={plan.Encounters.Count} enemies={allSpawns.Length} air={allSpawns.Count(e=>e.Movement!=EnemyMovement.Ground)} health={allSpawns.Sum(e=>(long)e.Health)} shields={allSpawns.Sum(e=>(long)e.Shield)} maxWaveSpawns={maxWaveSpawns} maxKillCoins={maxKillCoins} maxWaveCoins={plan.Encounters.Where(w=>!w.Final).Sum(w=>w.CompletionCoins)}");
    var commander=id.Level==1?new BattlefieldPoint(4000,1500):new BattlefieldPoint(4500,9000);
    var sites=id.Level==1
        ?new BattlefieldPoint[]{new(2000,4500),new(6000,4500),new(6000,1500)}
        :new BattlefieldPoint[]{new(2000,9000),new(4500,6500),new(7500,5500)};
    foreach(string strategy in new[]{"undefended","commander-only","fixed-ground","fixed-mixed"})
    {
        var run=new ExpeditionRun(plan,selectedLoadout:new[]{BattleTowerCatalog.Starter.Id,BattleTowerCatalog.AntiAir.Id},
            headquarters:hq,previewRewards:true,starterCommander:true);
        if(strategy!="undefended")
            Equal((int)TowerPlacementResult.Allowed,(int)run.TryPlaceTower(StarterCommander.Id,commander),"M06 balance commander");
        if(strategy is "fixed-ground" or "fixed-mixed")
            for(int i=0;i<sites.Length;i++)
            {
                string type=strategy=="fixed-mixed" && i==0?BattleTowerCatalog.AntiAir.Id:BattleTowerCatalog.Starter.Id;
                Equal((int)TowerPlacementResult.Allowed,(int)run.TryPlaceTower(type,sites[i]),"M06 balance fixed defense");
            }
        long invested=run.Towers.Sum(t=>(long)t.InvestedCoins),totalTicks=0;
        int minBoundaryHp=run.Health;
        Equal((long)BattleTowerCatalog.PreviewStartingCoins,(long)run.Coins+invested,"M06 balance initial coin conservation");
        while(!run.IsTerminal)
        {
            int before=run.CompletedEncounters;
            Equal(true,run.StartWave(),"M06 balance start wave");
            long ticks=run.AdvanceHost(TimeSpan.FromSeconds(100));
            totalTicks+=ticks;
            Equal(true,ticks>0 && run.Phase!=ExpeditionPhase.Active,"M06 balance bounded encounter");
            Equal(before+(run.Phase==ExpeditionPhase.Failed?0:1),run.CompletedEncounters,"M06 balance encounter progression");
            minBoundaryHp=Math.Min(minBoundaryHp,run.Health);
            long killCoins=run.Towers.Sum(t=>t.CoinsEarned);
            Equal((long)BattleTowerCatalog.PreviewStartingCoins+killCoins+run.WaveCoinsEarned,
                (long)run.Coins+invested,"M06 balance fixed defense coin conservation");
            Equal(true,killCoins<=maxKillCoins,"M06 balance kill income within authored bound");
            Equal(invested,run.Towers.Sum(t=>(long)t.InvestedCoins),"M06 balance no hidden spending");
        }
        long earnedGold=run.BankedRewards.Resources+run.CompletionRewards.Resources;
        Console.WriteLine($"TOWER_M06_BALANCE_MATRIX level={id.Level} tier={id.Tier} strategy={strategy} completed={run.CompletedEncounters} phase={run.Phase} ticks={totalTicks} hp={run.Health} minBoundaryHp={minBoundaryHp} maxHp={run.MaximumHealth} invested={invested} coins={run.Coins} killCoins={run.Towers.Sum(t=>t.CoinsEarned)} waveCoins={run.WaveCoinsEarned} kills={run.Towers.Sum(t=>t.Kills)} airKills={run.Towers.Where(t=>t.TypeId==BattleTowerCatalog.AntiAir.Id).Sum(t=>t.Kills)} gold={earnedGold} xp={run.BankedRewards.Xp+run.CompletionRewards.Xp}");
    }
}

// M04.03 balance observations: controlled fresh civilizations, no free
// permanent grants, test damage or artificial material credits. These are
// reproducible comparison strategies, not recommendations or balance gates.
foreach(string strategy in new[]{"undefended","commander-only","basic-defense"})
{
    var observation=new SettlementSession();
    var run=observation.BeginStarterExpedition()!;
    if(strategy!="undefended")
        Equal((int)TowerPlacementResult.Allowed,(int)run.TryPlaceTower(StarterCommander.Id,new(2000,4500)),"balance free commander");
    if(strategy=="basic-defense")
    {
        Equal((int)TowerPlacementResult.Allowed,(int)run.TryPlaceTower(starterTower,new(4000,1500)),"balance basic tower one");
        Equal((int)TowerPlacementResult.Allowed,(int)run.TryPlaceTower(starterTower,new(6000,4500)),"balance basic tower two");
    }
    long totalTicks=0;
    while(!run.IsTerminal && run.CompletedEncounters<10)
    {
        int index=run.EncounterIndex;
        int beforeHealth=run.Health;
        long beforeGold=observation.Inventory.Get("gold").Quantity;
        long beforeXp=observation.Experience;
        Equal(true,run.StartWave(),"balance observation wave start");
        long ticks=run.AdvanceHost(TimeSpan.FromSeconds(100));
        totalTicks+=ticks;
        Equal(true,ticks>0 && run.Phase!=ExpeditionPhase.Active,"balance observation bounded wave");
        observation.SyncExpeditionRewards();
        Equal(false,observation.SyncExpeditionRewards(),"balance observation no duplicate bank");
        if(run.Phase==ExpeditionPhase.Failed)
        {
            Equal(beforeGold,observation.Inventory.Get("gold").Quantity,"failed observation wave no gold");
            Equal(beforeXp,observation.Experience,"failed observation wave no XP");
        }
        else if(strategy=="undefended")
        {
            // Owner decision A: survival, not kill participation, qualifies.
            var full=ExpeditionRewardPreview.Wave(run.Headquarters);
            Equal(beforeGold+full.Resources,observation.Inventory.Get("gold").Quantity,"undefended survived wave earns full gold");
            Equal(beforeXp+full.Xp,observation.Experience,"undefended survived wave earns full XP");
            Equal(0,run.Towers.Count,"undefended wave no deployments");
        }
        Console.WriteLine($"TOWER_BALANCE_BASELINE strategy={strategy} encounter={index+1} ticks={ticks} healthBefore={beforeHealth} healthAfter={run.Health} coins={run.Coins} kills={run.Towers.Sum(t=>t.Kills)} gold={observation.Inventory.Get("gold").Quantity} xp={observation.Experience} phase={run.Phase}");
    }
    var phase=run.Phase;
    if(!run.IsTerminal) run.Withdraw();
    Equal(true,observation.FinishExpedition(),"balance observation returns to settlement");
    Equal(0L,observation.Keys,"ordinary balance observation grants no keys");
    Equal(0L,observation.Gems,"ordinary balance observation grants no gems");
    Console.WriteLine($"TOWER_BALANCE_SUMMARY strategy={strategy} completed={run.CompletedEncounters} ticks={totalTicks} health={run.Health} coins={run.Coins} kills={run.Towers.Sum(t=>t.Kills)} gold={observation.Inventory.Get("gold").Quantity} xp={observation.Experience} phaseBeforeReturn={phase}");
}

// Explicit consent, gameplay-only report schema and no mutation of live state.
var reportSession=new SettlementSession();
reportSession.TryBuild("lumber",new(4,3));
var reportRun=reportSession.BeginStarterExpedition()!;
reportRun.TryPlaceTower(StarterCommander.Id,new(2000,4500));
reportRun.StartWave();reportRun.AdvanceHost(TimeSpan.FromMilliseconds(100));
string beforeReport=reportSession.Fingerprint();
Throws<InvalidOperationException>(()=>PlaytestDiagnostics.Create(false,reportSession),"playtest diagnostic consent required");
string playtestJson=PlaytestDiagnostics.Create(true,reportSession,framesPerSecond:60);
using(var report=System.Text.Json.JsonDocument.Parse(playtestJson))
{
    var root=report.RootElement;
    var fields=new[]{"schemaVersion","gameVersion","rulesVersion","scenario","settlement","expedition","performance"};
    Equal(true,root.EnumerateObject().Select(x=>x.Name).OrderBy(x=>x,StringComparer.Ordinal)
        .SequenceEqual(fields.OrderBy(x=>x,StringComparer.Ordinal)),"playtest diagnostic root allowlist");
    Equal(2,root.GetProperty("schemaVersion").GetInt32(),"playtest report schema");
    Equal(1,root.GetProperty("settlement").GetProperty("buildings").GetArrayLength(),"report actual constructed facility");
    Equal(1,root.GetProperty("expedition").GetProperty("encounterTick").GetInt32(),"report actual combat tick");
    Equal(1,root.GetProperty("expedition").GetProperty("towers").GetArrayLength(),"report actual deployment");
    Equal(60d,root.GetProperty("performance").GetProperty("instantaneousFps").GetDouble(),"report explicitly supplied FPS");
}
Equal(beforeReport,reportSession.Fingerprint(),"playtest diagnostics do not mutate state");
reportRun.Withdraw();reportSession.FinishExpedition();
using(var report=System.Text.Json.JsonDocument.Parse(PlaytestDiagnostics.Create(true,reportSession,reportRun,1)))
    Equal("last-this-session",report.RootElement.GetProperty("expedition").GetProperty("scope").GetString()!,"last run report scope");
string playtestDir=Path.Combine(Path.GetTempPath(),"tower-playtest-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(playtestDir);
try
{
    Throws<InvalidOperationException>(()=>DiagnosticReportWriter.WritePlaytest(playtestDir,false,reportSession),"playtest no consent no file");
    Equal(0,Directory.GetFiles(playtestDir).Length,"no implicit report");
    DiagnosticReportWriter.WritePlaytest(playtestDir,true,reportSession,reportRun,1,60);
    Equal(1,Directory.GetFiles(playtestDir).Length,"one local report no temp residue");
    Equal(PlaytestDiagnostics.Create(true,reportSession,reportRun,1,60),File.ReadAllText(Path.Combine(playtestDir,DiagnosticReportWriter.FileName)),"playtest report local contents");
}
finally {Directory.Delete(playtestDir,true);}

// Isolated electricity foundation: no live generator, fuel debit or
// settlement mutation. Exact capacity ledger; common fixed-point efficiency.
var powerDemands=new PowerDemand[]{new(8,30),new(2,70)};
var powerEmpty=SettlementPower.Balance(Array.Empty<PowerDemand>(),50,100);
Equal(0L,powerEmpty.Served,"idle draws no generation");
Equal(0L,powerEmpty.FuelRequested,"idle demands no fuel generation");
Equal(SettlementPower.FullEfficiency,powerEmpty.Efficiency,"idle no shortage");
Equal(false,powerEmpty.Shortage,"idle not shortage");
var powerRenewable=SettlementPower.Balance(powerDemands,120,100);
Equal(100L,powerRenewable.RenewableUsed,"renewables serve full demand");
Equal(20L,powerRenewable.RenewableUnused,"renewable surplus discarded");
Equal(0L,powerRenewable.FuelRequested,"renewable priority");
Equal(100L,powerRenewable.FuelUnused,"unused fuel generation capacity");
var powerMixed=SettlementPower.Balance(powerDemands,40,100);
Equal(40L,powerMixed.RenewableUsed,"mixed renewable first");
Equal(60L,powerMixed.FuelRequested,"only remaining demand dispatched");
Equal(100L,powerMixed.Served,"mixed full supply");
Equal(SettlementPower.FullEfficiency,powerMixed.Efficiency,"mixed full efficiency");
var powerShort=SettlementPower.Balance(powerDemands,20,30);
Equal(50L,powerShort.Served,"shortage actual available supply");
Equal(50L,powerShort.Unserved,"shortage unserved demand");
Equal(500000,powerShort.Efficiency,"common half efficiency");
Equal(true,powerShort.Shortage,"shortage flagged");
Equal(powerShort,SettlementPower.Balance(powerDemands.Reverse(),20,30),"demand input ordering independent");
var powerOutage=SettlementPower.Balance(powerDemands,0,0);
Equal(0,powerOutage.Efficiency,"complete outage");
Equal(100L,powerOutage.Unserved,"outage demand");
Equal(new PoweredWork(0,123),SettlementPower.ScaleWork(9,0,123),"outage retains fractional work");
Equal(new PoweredWork(4,500000),SettlementPower.ScaleWork(9,powerShort.Efficiency),"half speed");
Equal(new PoweredWork(5,0),SettlementPower.ScaleWork(9,powerShort.Efficiency,500000),"half work carries without loss");
Equal(new PoweredWork(2,500000),SettlementPower.ScaleWork(2,SettlementPower.FullEfficiency,500000),"full speed retains old fraction");
var powerThird=SettlementPower.Balance(new[]{new PowerDemand(1,3)},1,0);
Equal(333333,powerThird.Efficiency,"conservative nonintegral efficiency");
long powerWork=0;int powerRemainder=0;
for(int n=0;n<1000;n++)
{
    var step=SettlementPower.ScaleWork(7,powerThird.Efficiency,powerRemainder);
    powerWork+=step.Completed;powerRemainder=step.Remainder;
}
Equal(SettlementPower.ScaleWork(7000,powerThird.Efficiency),new PoweredWork(powerWork,powerRemainder),"fixed efficiency partition parity");
var powerHuge=SettlementPower.Balance(new[]{new PowerDemand(1,long.MaxValue)},long.MaxValue-1,long.MaxValue);
Equal(long.MaxValue,powerHuge.Served,"large supply avoids sum overflow");
Equal(1L,powerHuge.FuelRequested,"large demand residual");
Equal(new PoweredWork(long.MaxValue,999999),SettlementPower.ScaleWork(long.MaxValue,SettlementPower.FullEfficiency,999999),"large work avoids multiplication overflow");
Throws<ArgumentException>(()=>SettlementPower.Balance(new[]{new PowerDemand(1,1),new PowerDemand(1,2)},0,0),"duplicate demand rejected");
Throws<ArgumentException>(()=>SettlementPower.Balance(new[]{new PowerDemand(0,1)},0,0),"invalid demand ID rejected");
Throws<ArgumentException>(()=>SettlementPower.Balance(new[]{new PowerDemand(1,0)},0,0),"zero active demand rejected");
Throws<ArgumentOutOfRangeException>(()=>SettlementPower.Balance(powerDemands,-1,0),"negative capacity rejected");
Throws<OverflowException>(()=>SettlementPower.Balance(new[]{new PowerDemand(1,long.MaxValue),new PowerDemand(2,1)},0,0),"total demand overflow rejected");
Throws<ArgumentOutOfRangeException>(()=>SettlementPower.ScaleWork(1,1000001),"invalid efficiency rejected");
Throws<ArgumentOutOfRangeException>(()=>SettlementPower.ScaleWork(1,1,1000000),"invalid work remainder rejected");
Throws<ArgumentOutOfRangeException>(()=>SettlementPower.ScaleWork(-1,1),"negative work rejected");
// Isolated fuel dispatch fixtures. Inventory credits below are test inputs,
// not live grants. Actual gameplay will supply earned stock and authored rates.
var dispatchStock=SettlementInventory.CreateNew().TryBatch([], [new("coal",3)])!;
var coalGenerators=new FuelGenerator[]{new(9,"coal",60,40),new(3,"coal",60,40)};
var dispatchIdle=PowerFuelDispatch.Plan(dispatchStock,Array.Empty<PowerDemand>(),0,coalGenerators);
Equal(0L,dispatchIdle.Delivery.Served,"idle generation zero");
Equal(0,dispatchIdle.Debits.Count,"idle fuel debit zero");
Equal(true,ReferenceEquals(dispatchStock,dispatchIdle.ProjectedInventory),"idle inventory unchanged");
var dispatchRenew=PowerFuelDispatch.Plan(dispatchStock,powerDemands,110,coalGenerators);
Equal(0,dispatchRenew.Debits.Count,"renewables avoid fuel debit");
Equal(100L,dispatchRenew.Delivery.RenewableUsed,"renewables cover load");
var dispatchMixed=PowerFuelDispatch.Plan(dispatchStock,powerDemands,50,coalGenerators);
Equal(50L,dispatchMixed.Delivery.FuelRequested,"dispatch residual load only");
Equal(3L,dispatchMixed.Generators[0].FacilityId,"stable ID dispatch order");
Equal(50L,dispatchMixed.Generators[0].Generated,"first generator partial load");
Equal(2L,dispatchMixed.Generators[0].FuelDebited,"whole fuel debit covers generated load");
Equal(30L,dispatchMixed.Generators[0].NextCredit,"unconsumed fuel equivalent retained");
Equal(0L,dispatchMixed.Generators[1].Generated,"no surplus fuel generation");
Equal(1L,dispatchMixed.ProjectedInventory.Get("coal").Quantity,"exact shared fuel debit");
Equal(3L,dispatchStock.Get("coal").Quantity,"planner never mutates input");
var dispatchReverse=PowerFuelDispatch.Plan(dispatchStock,powerDemands.Reverse(),50,coalGenerators.Reverse());
Equal(dispatchMixed.Delivery,dispatchReverse.Delivery,"dispatch input order independent");
Equal(true,dispatchMixed.Generators.SequenceEqual(dispatchReverse.Generators),"generator order independent");
var dispatchNext=PowerFuelDispatch.Plan(dispatchMixed.ProjectedInventory,new[]{new PowerDemand(1,30)},0,
    new[]{coalGenerators[1] with {Credit=dispatchMixed.Generators[0].NextCredit},coalGenerators[0]});
Equal(30L,dispatchNext.Delivery.Served,"prepaid fuel supplies next load");
Equal(0,dispatchNext.Debits.Count,"partial fuel not double charged");
Equal(0L,dispatchNext.Generators[0].NextCredit,"prepaid fuel exhausted");
var dispatchReserve=PowerFuelDispatch.Plan(dispatchStock,powerDemands,0,coalGenerators,
    new Dictionary<string,long>{{"coal",2}});
Equal(40L,dispatchReserve.Delivery.Served,"reserved stock not burned");
Equal(400000,dispatchReserve.Delivery.Efficiency,"fuel shortage common efficiency");
Equal(2L,dispatchReserve.ProjectedInventory.Get("coal").Quantity,"protected fuel stock");
Equal(0L,dispatchReserve.Generators[1].AffordableAtTurn,"no shared fuel double spend");
var dispatchCreditOnly=PowerFuelDispatch.Plan(SettlementInventory.CreateNew(),powerDemands,0,
    new[]{new FuelGenerator(1,"coal",60,40,19)});
Equal(19L,dispatchCreditOnly.Delivery.Served,"only prepaid fuel after depletion");
Equal(0,dispatchCreditOnly.Debits.Count,"no stock means no debit");
var dispatchCreditIdle=PowerFuelDispatch.Plan(SettlementInventory.CreateNew(),Array.Empty<PowerDemand>(),0,
    new[]{new FuelGenerator(1,"coal",60,40,19)});
Equal(19L,dispatchCreditIdle.Generators[0].NextCredit,"idle preserves unconsumed fuel");
var dispatchOtherStock=dispatchStock.AddWarehouseCapacity(MaterialCategory.Liquid,8).TryBatch([], [new("refined-fuel",2)])!;
var dispatchOther=PowerFuelDispatch.Plan(dispatchOtherStock,powerDemands,0,
    new[]{new FuelGenerator(1,"coal",40,40),new FuelGenerator(2,"refined-fuel",80,60)});
Equal(100L,dispatchOther.Delivery.Served,"mixed fuels cover load");
Equal(2L,dispatchOther.ProjectedInventory.Get("coal").Quantity,"coal debit separate");
Equal(1L,dispatchOther.ProjectedInventory.Get("refined-fuel").Quantity,"liquid fuel debit separate");
var dispatchLargeStock=SettlementInventory.CreateNew().WithCapacity("coal",long.MaxValue).TryBatch([], [new("coal",long.MaxValue)])!;
var dispatchLarge=PowerFuelDispatch.Plan(dispatchLargeStock,new[]{new PowerDemand(1,long.MaxValue)},0,
    new[]{new FuelGenerator(1,"coal",long.MaxValue,long.MaxValue)});
Equal(long.MaxValue,dispatchLarge.Delivery.Served,"dispatch large arithmetic safe");
Equal(1L,dispatchLarge.Debits.Single().Quantity,"large fuel ratio exact");
long dispatchTotal=0,dispatchPaid=0,dispatchCarry=0;
var dispatchSeriesStock=dispatchStock;
for(int n=0;n<12;n++)
{
    var tick=PowerFuelDispatch.Plan(dispatchSeriesStock,new[]{new PowerDemand(1,7)},0,
        new[]{new FuelGenerator(1,"coal",60,40,dispatchCarry)});
    dispatchSeriesStock=tick.ProjectedInventory;
    dispatchTotal+=tick.Delivery.Served;
    dispatchPaid+=tick.Generators[0].FuelDebited;
    dispatchCarry=tick.Generators[0].NextCredit;
    Equal(dispatchPaid*40,dispatchTotal+dispatchCarry,"cumulative fuel conservation");
}
Equal(84L,dispatchTotal,"repeated partial output");
Equal(3L,dispatchPaid,"fractional demand cumulative debit");
Equal(36L,dispatchCarry,"fractional fuel remaining");
Throws<ArgumentException>(()=>PowerFuelDispatch.Plan(dispatchStock,powerDemands,0,
    new[]{coalGenerators[0],coalGenerators[0]}),"duplicate generator rejected");
Throws<ArgumentException>(()=>PowerFuelDispatch.Plan(dispatchStock,powerDemands,0,
    new[]{new FuelGenerator(1,"gold",10,10)}),"expedition currency not fuel");
Throws<ArgumentException>(()=>PowerFuelDispatch.Plan(dispatchStock,powerDemands,0,
    new[]{new FuelGenerator(1,"coal",10,10,10)}),"invalid prepaid credit rejected");
Throws<ArgumentException>(()=>PowerFuelDispatch.Plan(dispatchStock,powerDemands,0,coalGenerators,
    new Dictionary<string,long>{{"coal",-1}}),"negative reserve rejected");
// Conservative shared-stock admission: actual authored recipe descriptors,
// synthetic isolated stock and power demands. No live settlement mutations.
var admissionStock=SettlementInventory.CreateNew().TryBatch([], [new("copper",4),new("iron",2),new("coal",3)])!;
var copperCandidate=new IndustrialPowerCandidate(new ManufacturingBatchDemand(11,
    SettlementManufacturing.CopperRecipe,ProductionMode.Continuous,0),40);
var ironCandidate=new IndustrialPowerCandidate(new ManufacturingBatchDemand(12,
    SettlementManufacturing.IronRecipe,ProductionMode.Continuous,0),40);
var admissionGenerator=new FuelGenerator(20,"coal",100,40);
var sharedPower=IndustrialPowerAdmission.Plan(admissionStock,new[]{copperCandidate,ironCandidate},
    0,new[]{admissionGenerator});
Equal("11,12",string.Join(",",sharedPower.AdmittedIds),"both feasible batches admitted");
Equal(2L,sharedPower.ProtectedInputs["coal"],"both recipe fuel inputs protected");
Equal(4L,sharedPower.ProtectedInputs["copper"]+sharedPower.ProtectedInputs["iron"],"all recipe ore protected");
Equal(80L,sharedPower.Fuel.Delivery.Demand,"eligible powered demand");
Equal(40L,sharedPower.Fuel.Delivery.Served,"only unreserved coal dispatched");
Equal(500000,sharedPower.Fuel.Delivery.Efficiency,"shared fuel shortage proportion");
Equal(2L,sharedPower.Fuel.ProjectedInventory.Get("coal").Quantity,"ingredients remain after fuel debit");
Equal(4L,sharedPower.Fuel.ProjectedInventory.Get("copper").Quantity,"admission does not consume recipe inputs");
Equal(0L,sharedPower.Fuel.ProjectedInventory.Get("copper-ingot").Quantity,"admission does not grant hypothetical output");
Equal(3L,admissionStock.Get("coal").Quantity,"opening stock immutable");
var sharedPowerReverse=IndustrialPowerAdmission.Plan(admissionStock,new[]{ironCandidate,copperCandidate},
    0,new[]{admissionGenerator});
Equal(true,sharedPower.AdmittedIds.SequenceEqual(sharedPowerReverse.AdmittedIds),"admission ordering deterministic");
Equal(sharedPower.Fuel.Delivery,sharedPowerReverse.Fuel.Delivery,"power ordering deterministic");
var sharedRenew=IndustrialPowerAdmission.Plan(admissionStock,new[]{copperCandidate,ironCandidate},
    80,new[]{admissionGenerator});
Equal(0,sharedRenew.Fuel.Debits.Count,"renewables avoid shared fuel consumption");
Equal(1000000,sharedRenew.Fuel.Delivery.Efficiency,"renewables restore full power");
var sharedReserved=IndustrialPowerAdmission.Plan(admissionStock,new[]{copperCandidate,ironCandidate},
    0,new[]{admissionGenerator},inputReserves:new Dictionary<string,long>{{"coal",1}});
Equal(3L,sharedReserved.ProtectedInputs["coal"],"external reserve plus recipe inputs");
Equal(0L,sharedReserved.Fuel.Delivery.Served,"no burn into protected stock");
Equal(3L,sharedReserved.Fuel.ProjectedInventory.Get("coal").Quantity,"protected fuel remains");
var sharedBlocked=IndustrialPowerAdmission.Plan(admissionStock.WithCapacity("copper-ingot",0),
    new[]{copperCandidate,ironCandidate with {RequiredPower=0}},0,new[]{admissionGenerator});
Equal("12",string.Join(",",sharedBlocked.AdmittedIds),"full-output candidate excluded");
Equal("11",string.Join(",",sharedBlocked.DeferredIds),"blocked candidate deferred");
Equal(0L,sharedBlocked.Fuel.Delivery.Demand,"ordinary admission requests no power");
Equal(0,sharedBlocked.Fuel.Debits.Count,"blocked and ordinary work consume no generator fuel");
Equal(1L,sharedBlocked.ProtectedInputs["coal"],"only feasible batch protected");
var pausedCopper=copperCandidate with {Batch=copperCandidate.Batch with {Mode=ProductionMode.Paused}};
var missingPower=IndustrialPowerAdmission.Plan(SettlementInventory.CreateNew(),
    new[]{pausedCopper,ironCandidate},0,new[]{admissionGenerator});
Equal(0,missingPower.AdmittedIds.Count,"paused and missing-input candidates excluded");
Equal(0L,missingPower.Fuel.Delivery.Demand,"no power for ineligible operations");
Equal(0,missingPower.ProtectedInputs.Count,"no ingredients reserved for blocked operations");
var scarceCoal=admissionStock.TryBatch([new("coal",2)],[])!;
var scarcePower=IndustrialPowerAdmission.Plan(scarceCoal,new[]{copperCandidate,ironCandidate},
    0,new[]{admissionGenerator},cursor:11);
Equal("12",string.Join(",",scarcePower.AdmittedIds),"scarce manufacturing inputs use existing rotating allocation");
Equal(0L,scarcePower.Fuel.Delivery.Served,"cannot burn the admitted batch's last ingredient");
Equal(1L,scarcePower.Fuel.ProjectedInventory.Get("coal").Quantity,"blackout retains recovery input");
var circularStock=SettlementInventory.CreateNew().AddWarehouseCapacity(MaterialCategory.Liquid,8)
    .TryBatch([], [new("oil",2)])!;
var poweredRefinery=new IndustrialPowerCandidate(new ManufacturingBatchDemand(31,
    SettlementManufacturing.FuelRecipe,ProductionMode.Continuous,0),40);
var circularPower=IndustrialPowerAdmission.Plan(circularStock,new[]{poweredRefinery},
    0,new[]{new FuelGenerator(32,"refined-fuel",40,40)});
Equal(40L,circularPower.Fuel.Delivery.Demand,"powered refinery eligible for demand");
Equal(0L,circularPower.Fuel.Delivery.Served,"hypothetical fuel cannot power its own manufacture");
Equal(0L,circularPower.Fuel.ProjectedInventory.Get("refined-fuel").Quantity,"no circular stock grant");
var ordinaryRefinery=IndustrialPowerAdmission.Plan(circularStock,
    new[]{poweredRefinery with {RequiredPower=0}},0,new[]{new FuelGenerator(32,"refined-fuel",40,40)});
Equal("31",string.Join(",",ordinaryRefinery.AdmittedIds),"unpowered recovery chain can be admitted");
Equal(0L,ordinaryRefinery.Fuel.Delivery.Demand,"recovery chain not electricity dependent");
Throws<ArgumentException>(()=>IndustrialPowerAdmission.Plan(admissionStock,
    new[]{copperCandidate with {RequiredPower=-1}},0,new[]{admissionGenerator}),"negative demand rejected");
Throws<ArgumentException>(()=>IndustrialPowerAdmission.Plan(admissionStock,
    new[]{copperCandidate,copperCandidate},0,new[]{admissionGenerator}),"duplicate manufacturing candidate rejected");
Throws<ArgumentException>(()=>IndustrialPowerAdmission.Plan(admissionStock,
    new[]{copperCandidate},0,new[]{admissionGenerator with {FacilityId=11}}),"overlapping generator and operation ID rejected");
// Atomic isolated tick: paid fuel, fractional work and actual recipe
// completion in one immutable projection. Real authored recipes, test stock.
var poweredCopper=new PoweredOperation(copperCandidate,1,9);
var poweredIron=new PoweredOperation(ironCandidate,1,11);
var halfTick=IndustrialPoweredTick.Plan(admissionStock,new[]{poweredCopper,poweredIron},
    0,new[]{admissionGenerator});
Equal(500000,halfTick.Admission.Fuel.Delivery.Efficiency,"powered tick common half efficiency");
Equal(9,halfTick.Operations[0].Progress,"half work not a completed integer");
Equal(500000,halfTick.Operations[0].Remainder,"half work retained");
Equal(11,halfTick.Operations[1].Progress,"second operation same efficiency");
Equal(false,halfTick.Operations.Any(x=>x.Completed),"no premature batch completion");
Equal(2L,halfTick.ProjectedInventory.Get("coal").Quantity,"fuel debit only before completion");
Equal(4L,halfTick.ProjectedInventory.Get("copper").Quantity,"unpaid recipe ingredients unchanged");
Equal(0L,halfTick.ProjectedInventory.Get("copper-ingot").Quantity,"no premature output");
Equal(0L,halfTick.NextCursor,"hypothetical winners do not rotate cursor");
var roadPowered=poweredCopper with {Progress=0,RoadBonusPercent=10};
var roadHalf=IndustrialPoweredTick.Plan(admissionStock,new[]{roadPowered},20,Array.Empty<FuelGenerator>());
Equal(550000,roadHalf.Operations[0].Remainder,"road bonus scales delivered half power");
Equal(0,roadHalf.Operations[0].Progress,"fractional road powered work");
var roadBlackout=IndustrialPoweredTick.Plan(admissionStock,new[]{roadPowered with {Remainder=550000}},0,Array.Empty<FuelGenerator>());
Equal(550000,roadBlackout.Operations[0].Remainder,"road cannot create work in blackout");
var roadFull=IndustrialPoweredTick.Plan(admissionStock,new[]{roadPowered with {Remainder=550000}},40,Array.Empty<FuelGenerator>());
Equal(1,roadFull.Operations[0].Progress,"powered road whole work");
Equal(650000,roadFull.Operations[0].Remainder,"powered road preserves fractional work");
// With both bonuses the largest admitted increment is four whole work.
// Completion is atomic, so overflow belongs to the next batch rather
// than widening the valid range of stored pre-completion progress.
var combinedPowered=roadPowered with {RegionalBonusPercent=10,NominalWork=3,Progress=9,Remainder=900000};
var combinedFull=IndustrialPoweredTick.Plan(admissionStock,new[]{combinedPowered},40,Array.Empty<FuelGenerator>());
Equal(true,combinedFull.Operations[0].Completed,"combined regional and road powered completion");
Equal(3,combinedFull.Operations[0].Progress,"combined excess work retained in next batch");
Equal(500000,combinedFull.Operations[0].Remainder,"combined excess fractional work exact");
Equal(1L,combinedFull.ProjectedInventory.Get("copper-ingot").Quantity,"combined bonus credits one batch");
var combinedBlackout=IndustrialPoweredTick.Plan(admissionStock,new[]{combinedPowered},0,Array.Empty<FuelGenerator>());
Equal(false,combinedBlackout.Operations[0].Completed,"regional bonus cannot bypass blackout");
Equal(9,combinedBlackout.Operations[0].Progress,"combined blackout freezes progress");
Equal(900000,combinedBlackout.Operations[0].Remainder,"combined blackout preserves carry");
Throws<ArgumentException>(()=>IndustrialPoweredTick.Plan(admissionStock,
    new[]{combinedPowered with {Progress=13,Remainder=0}},40,Array.Empty<FuelGenerator>()),"combined bonuses cannot legalize invalid stored work");
var resumedCopper=poweredCopper with {Progress=halfTick.Operations[0].Progress,Remainder=halfTick.Operations[0].Remainder};
var resumedIron=poweredIron with {Progress=halfTick.Operations[1].Progress,Remainder=halfTick.Operations[1].Remainder};
var blackoutTick=IndustrialPoweredTick.Plan(halfTick.ProjectedInventory,new[]{resumedCopper,resumedIron},0,
    new[]{admissionGenerator});
Equal(0,blackoutTick.Admission.Fuel.Delivery.Efficiency,"protected ingredients prevent further fuel debit");
Equal(500000,blackoutTick.Operations[0].Remainder,"blackout retains fractional work");
Equal(false,blackoutTick.Operations.Any(x=>x.Completed),"blackout completes no unfinished batch");
var renewedTick=IndustrialPoweredTick.Plan(blackoutTick.ProjectedInventory,new[]{resumedIron,resumedCopper},
    80,new[]{admissionGenerator});
Equal(true,renewedTick.Operations.All(x=>x.Completed),"restored power completes both batches");
Equal(1L,renewedTick.ProjectedInventory.Get("copper-ingot").Quantity,"actual copper output");
Equal(1L,renewedTick.ProjectedInventory.Get("iron-ingot").Quantity,"actual iron output");
Equal(0L,renewedTick.ProjectedInventory.Get("coal").Quantity,"exact fuel plus recipe debits");
Equal(2L,renewedTick.ProjectedInventory.Get("copper").Quantity,"exact copper ingredient debit");
Equal(0L,renewedTick.ProjectedInventory.Get("iron").Quantity,"exact iron ingredient debit");
Equal(500000,renewedTick.Operations[0].Remainder,"continuous fractional excess retained");
Equal(0L,renewedTick.NextCursor,"uncontested completion leaves scarcity cursor unchanged");
Equal(3L,admissionStock.Get("coal").Quantity,"atomic projection never mutates opening stock");
var finiteCopper=poweredCopper with {Candidate=copperCandidate with {Batch=copperCandidate.Batch with
    {Mode=ProductionMode.Quantity,Units=1}},NominalWork=3,Remainder=123};
var finiteTick=IndustrialPoweredTick.Plan(admissionStock,new[]{finiteCopper},40,new[]{admissionGenerator});
Equal(true,finiteTick.Operations[0].Completed,"finite powered order completes");
Equal(0L,finiteTick.Operations[0].OrderUnits,"finite order decremented");
Equal(0,finiteTick.Operations[0].Progress,"completed finite order clears excess work");
Equal(0,finiteTick.Operations[0].Remainder,"completed finite order clears fractional excess");
var pausedTick=IndustrialPoweredTick.Plan(admissionStock,new[]{poweredCopper with {Candidate=pausedCopper}},0,
    new[]{admissionGenerator});
Equal(false,pausedTick.Operations[0].Admitted,"paused candidate excluded");
Equal(9,pausedTick.Operations[0].Progress,"paused progress frozen");
Equal(0,pausedTick.Admission.Fuel.Debits.Count,"paused operation burns no fuel");
var fullTick=IndustrialPoweredTick.Plan(admissionStock.WithCapacity("copper-ingot",0),
    new[]{poweredCopper},0,new[]{admissionGenerator});
Equal(false,fullTick.Operations[0].Admitted,"full output prevents powered work");
Equal(0,fullTick.Admission.Fuel.Debits.Count,"full output burns no fuel");
var recoveryTick=IndustrialPoweredTick.Plan(circularStock,
    new[]{new PoweredOperation(poweredRefinery with {RequiredPower=0},1,9)},0,
    new[]{new FuelGenerator(32,"refined-fuel",40,40)});
Equal(1L,recoveryTick.ProjectedInventory.Get("refined-fuel").Quantity,"ordinary recovery batch completes without power");
Equal(0L,recoveryTick.Admission.Fuel.Delivery.Served,"new fuel not dispatched in same second");
var nextPoweredFactory=new IndustrialPowerCandidate(new ManufacturingBatchDemand(33,
    SettlementManufacturing.WireRecipe,ProductionMode.Continuous,0),40);
var recoveryStock=recoveryTick.ProjectedInventory.TryBatch([], [new("copper-ingot",1)])!;
var recoveredTick=IndustrialPoweredTick.Plan(recoveryStock,
    new[]{new PoweredOperation(nextPoweredFactory,1,7)},0,
    new[]{new FuelGenerator(32,"refined-fuel",40,40)});
Equal(40L,recoveredTick.Admission.Fuel.Delivery.Served,"previous tick fuel restores generation");
Equal(1L,recoveredTick.ProjectedInventory.Get("copper-wire").Quantity,"powered downstream output");
Equal(0L,recoveredTick.ProjectedInventory.Get("refined-fuel").Quantity,"recovery fuel debit exact");
var poweredTarget=poweredCopper with {Candidate=copperCandidate with {Batch=copperCandidate.Batch with
    {Mode=ProductionMode.TargetInventory,Units=1}}};
var reachedStock=admissionStock.TryBatch([], [new("copper-ingot",1)])!;
var reachedTick=IndustrialPoweredTick.Plan(reachedStock,new[]{poweredTarget},0,new[]{admissionGenerator});
Equal(false,reachedTick.Operations[0].Admitted,"met target prevents demand");
Equal(0, reachedTick.Admission.Fuel.Debits.Count,"met target consumes no fuel");
Throws<ArgumentException>(()=>IndustrialPoweredTick.Plan(admissionStock,
    new[]{poweredCopper with {Progress=13}},0,new[]{admissionGenerator}),"out-of-range work rejected");
Throws<ArgumentException>(()=>IndustrialPoweredTick.Plan(admissionStock,
    new[]{poweredCopper with {Remainder=1000000}},0,new[]{admissionGenerator}),"out-of-range fraction rejected");
Throws<ArgumentException>(()=>IndustrialPoweredTick.Plan(admissionStock,
    new[]{poweredCopper with {NominalWork=4}},0,new[]{admissionGenerator}),"invalid work rate rejected");
// Serializable carry checkpoint: independent from the live schema. The
// enclosing snapshot still owns stock, whole progress, orders and cursor.
var carryStock=admissionStock;
var carryOps=new[]{poweredCopper,poweredIron};
var carryPlants=new[]{admissionGenerator with {OutputPerFuelUnit=60}};
var carryFirst=PowerCarryState.Advance(carryStock,carryOps,0,carryPlants,PowerCarryState.Empty());
Equal(750000,carryFirst.Checkpoint.Work[0].Remainder,"checkpoint fractional work");
Equal(750000,carryFirst.Checkpoint.Work[1].Remainder,"second fraction checkpointed");
Equal(0,carryFirst.Checkpoint.Fuel.Length,"exact debit leaves no fuel carry");
var carryPartial=PowerCarryState.Advance(carryStock,new[]{poweredCopper},10,carryPlants,PowerCarryState.Empty());
Equal(1,carryPartial.Checkpoint.Fuel.Length,"partial fuel persisted");
Equal(30L,carryPartial.Checkpoint.Fuel[0].Credit,"remaining prepaid fuel exact");
Equal(0,carryPartial.Checkpoint.Work.Length,"full work needs no fractional row");
// Build a single snapshot containing both nonzero carry kinds, with a
// deliberately small generator capacity and one unit of affordable coal.
var carryBothPlants=new[]{admissionGenerator with {Capacity=30,OutputPerFuelUnit=60}};
var carryBoth=PowerCarryState.Advance(carryStock,carryOps,0,carryBothPlants,PowerCarryState.Empty());
Equal(375000,carryBoth.Checkpoint.Work[0].Remainder,"both-carry fractional progress");
Equal(30L,carryBoth.Checkpoint.Fuel.Single().Credit,"both-carry unused fuel");
string carryJson=System.Text.Json.JsonSerializer.Serialize(carryBoth.Checkpoint);
var carryRestored=System.Text.Json.JsonSerializer.Deserialize<PowerCarryCheckpoint>(carryJson)!;
Equal(carryJson,System.Text.Json.JsonSerializer.Serialize(carryRestored),"canonical carry serialization");
var carryResumeOps=carryOps.Select(x=>x with {Progress=carryBoth.Tick.Operations.Single(y=>y.FacilityId==x.Candidate.Batch.FacilityId).Progress}).ToArray();
var carryUninterrupted=PowerCarryState.Advance(carryBoth.Tick.ProjectedInventory,carryResumeOps,0,carryBothPlants,carryBoth.Checkpoint);
var carryResumed=PowerCarryState.Advance(carryBoth.Tick.ProjectedInventory,carryResumeOps.Reverse(),0,carryBothPlants,carryRestored);
Equal(carryUninterrupted.Tick.Admission.Fuel.Delivery,carryResumed.Tick.Admission.Fuel.Delivery,"restored delivery parity");
Equal(true,carryUninterrupted.Tick.Operations.SequenceEqual(carryResumed.Tick.Operations),"restored work parity");
Equal(true,carryUninterrupted.Tick.ProjectedInventory.Materials.SequenceEqual(carryResumed.Tick.ProjectedInventory.Materials),"restored stock parity");
Equal(System.Text.Json.JsonSerializer.Serialize(carryUninterrupted.Checkpoint),
    System.Text.Json.JsonSerializer.Serialize(carryResumed.Checkpoint),"restored carry parity");
Equal(750000,carryResumed.Checkpoint.Work[0].Remainder,"fraction accumulates after resume");
Equal(0,carryResumed.Checkpoint.Fuel.Length,"prepaid fuel exhausted after resume");
Equal(2L,carryResumed.Tick.ProjectedInventory.Get("coal").Quantity,"resume does not double debit");
var carryRemoved=PowerCarryState.WithoutFacility(carryRestored,11);
Equal(1,carryRemoved.Work.Length,"order replacement clears only its carry");
Equal(1,carryRestored.Work.Count(x=>x.FacilityId==11),"original checkpoint immutable by removal");
Equal(0,PowerCarryState.WithoutFacility(carryRestored,20).Fuel.Length,"generator removal discards unused fuel");
Throws<ArgumentException>(()=>PowerCarryState.Advance(carryStock,carryOps,0,carryBothPlants,
    carryRestored with {Work=[carryRestored.Work[0],carryRestored.Work[0]]}),"duplicate work carry rejected");
Throws<ArgumentException>(()=>PowerCarryState.Advance(carryStock,carryOps,0,carryBothPlants,
    carryRestored with {Work=[carryRestored.Work[0] with {Remainder=1000000}]}),"out-of-range carry rejected");
Throws<ArgumentException>(()=>PowerCarryState.Advance(carryStock,carryOps,0,carryBothPlants,
    carryRestored with {Work=[carryRestored.Work[0] with {RecipeId="smelt-iron"}]}),"changed recipe carry rejected");
Throws<ArgumentException>(()=>PowerCarryState.Advance(carryStock,carryOps,0,carryBothPlants,
    carryRestored with {Work=[carryRestored.Work[0] with {FacilityId=99}]}),"orphan work carry rejected");
Throws<ArgumentException>(()=>PowerCarryState.Advance(carryStock,carryOps,0,
    new[]{carryBothPlants[0] with {OutputPerFuelUnit=61}},carryRestored),"changed fuel yield carry rejected");
Throws<ArgumentException>(()=>PowerCarryState.Advance(carryStock,carryOps,0,carryBothPlants,
    carryRestored with {Fuel=[carryRestored.Fuel[0] with {Credit=60}]}),"out-of-range prepaid fuel rejected");
Throws<ArgumentException>(()=>PowerCarryState.Advance(carryStock,new[]{poweredCopper with {Remainder=1}},0,
    carryBothPlants,PowerCarryState.Empty()),"unbound incoming carry rejected");
// Scarce input rotates on actual completion, not on hypothetical admission.
var carryScarce=admissionStock.TryBatch([new("coal",2)],[])!;
var carryContest=PowerCarryState.Advance(carryScarce,carryOps,80,carryPlants,PowerCarryState.Empty(),cursor:11);
Equal(true,carryContest.Tick.Operations.Single(x=>x.FacilityId==12).Completed,"rotating scarce batch completes");
Equal(false,carryContest.Tick.Operations.Single(x=>x.FacilityId==11).Completed,"loser consumes nothing");
Equal(12L,carryContest.Tick.NextCursor,"completion updates cursor");
Equal(0L,carryContest.Tick.ProjectedInventory.Get("coal").Quantity,"scarce input consumed once");
// Compatibility and fairness QC. Legacy due progress is already earned,
// even if the current electricity supply is zero. Complete only if a real
// batch fits opening materials and capacity; keep overflow work exactly.
var legacyDue=poweredCopper with {Progress=12};
var legacyDueTick=IndustrialPoweredTick.Plan(admissionStock,new[]{legacyDue},0,new[]{admissionGenerator});
Equal(0L,legacyDueTick.Admission.Fuel.Delivery.Demand,"previously earned work needs no additional power");
Equal(0,legacyDueTick.Admission.Fuel.Debits.Count,"legacy due completion never reburns fuel");
Equal(true,legacyDueTick.Operations[0].Completed,"legacy due completes during outage");
Equal(2,legacyDueTick.Operations[0].Progress,"legacy excess work preserved");
Equal(1L,legacyDueTick.ProjectedInventory.Get("copper-ingot").Quantity,"legacy due credits exactly one batch");
Equal(2L,legacyDueTick.ProjectedInventory.Get("coal").Quantity,"legacy due pays recipe coal only");
var legacyBlocked=IndustrialPoweredTick.Plan(admissionStock.WithCapacity("copper-ingot",0),
    new[]{legacyDue},0,new[]{admissionGenerator});
Equal(false,legacyBlocked.Operations[0].Completed,"legacy due cannot bypass storage capacity");
Equal(12,legacyBlocked.Operations[0].Progress,"blocked due work retained");
Equal(0,legacyBlocked.Admission.Fuel.Debits.Count,"blocked due burns no fuel");
Throws<ArgumentException>(()=>IndustrialPoweredTick.Plan(admissionStock,
    new[]{legacyDue with {Remainder=1}},0,new[]{admissionGenerator}),"legacy due cannot claim extra fractional work");
var legacyFinite=legacyDue with {Candidate=copperCandidate with {Batch=copperCandidate.Batch with
    {Mode=ProductionMode.Quantity,Units=1}}};
var legacyFiniteTick=IndustrialPoweredTick.Plan(admissionStock,new[]{legacyFinite},0,new[]{admissionGenerator});
Equal(0,legacyFiniteTick.Operations[0].Progress,"finite legacy due clears excess work");
Equal(0L,legacyFiniteTick.Operations[0].OrderUnits,"finite legacy due exhausts order");
// Replenished independent test rounds: two smelters contest one coal
// while an unrelated workshop completes every round. Rotate only the
// actual contested winner, not the independent workshop.
var contentionStock=admissionStock.TryBatch([new("coal",2)],[])!;
var independentOperation=new PoweredOperation(new IndustrialPowerCandidate(
    new ManufacturingBatchDemand(1,SettlementManufacturing.WorkshopRecipe,ProductionMode.Continuous,0),0),1,5);
long contentionCursor=0;
var contentionCounts=new Dictionary<long,int>{{11,0},{12,0}};
for(int round=0;round<20;round++)
{
    // Identical stock each round models replenishment and consumption
    // between rounds; the cursor is retained from actual completion.
    var result=IndustrialPoweredTick.Plan(contentionStock,new[]{independentOperation,poweredCopper,poweredIron},
        80,new[]{admissionGenerator},cursor:contentionCursor);
    Equal(true,result.Operations.Single(x=>x.FacilityId==1).Completed,"independent output unaffected");
    Equal("11,12",string.Join(",",result.Admission.ContestedIds),"exact scarce group");
    long winner=result.Operations.Single(x=>x.FacilityId!=1 && x.Completed).FacilityId;
    contentionCounts[winner]++;
    Equal(winner,result.NextCursor,"only contested winner rotates");
    Equal(0L,result.ProjectedInventory.Get("coal").Quantity,"contested input used once");
    contentionCursor=result.NextCursor;
}
Equal(10,contentionCounts[11],"copper receives equal rounds");
Equal(10,contentionCounts[12],"iron receives equal rounds");
checks += IndustrialReachabilityChecks.Run();
checks += IndustrialEfficiencyChecks.Run();
checks += IndustrialMaterialAccountingChecks.Run();
Console.WriteLine($"TOWER_CORE_CHECKS_OK ({checks} assertions)");
if (args.Contains("--benchmark", StringComparer.Ordinal)) FoundationBenchmark.Run();
}
