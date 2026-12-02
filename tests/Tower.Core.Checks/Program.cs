using Tower.Core;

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

Console.WriteLine($"TOWER_CORE_CHECKS_OK ({checks} assertions)");
