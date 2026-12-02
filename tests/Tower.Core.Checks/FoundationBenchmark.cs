using System.Diagnostics;
using Tower.Core;

// Internal, opt-in synthetic measurement. Timing is observational, never a pass threshold.
internal static class FoundationBenchmark
{
    internal static void Run()
    {
        const int iterations = 100_000;
        // Warm up identical workloads before measuring.
        _ = Draws(1000);
        var clock = Stopwatch.StartNew();
        ulong checksum = Draws(iterations);
        clock.Stop();
        double elapsed = clock.Elapsed.TotalMilliseconds;
        clock.Restart();
        ulong repeat = Draws(iterations);
        clock.Stop();
        if (repeat != checksum) throw new InvalidOperationException("Benchmark reproducibility failed.");
        Console.WriteLine(FormattableString.Invariant(
            $"TOWER_FOUNDATION_BENCHMARK scenario=rng-v1 seed=123 iterations={iterations} checksum={checksum:x16} elapsed_ms={elapsed:F3} repeat_ms={clock.Elapsed.TotalMilliseconds:F3}"));
    }

    private static ulong Draws(int count)
    {
        var rng = new DeterministicRandom(123);
        ulong checksum = 0;
        for (int i = 0; i < count; ++i) checksum ^= rng.NextUInt64();
        return checksum;
    }
}
