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
Console.WriteLine($"TOWER_CORE_CHECKS_OK ({checks} assertions)");
