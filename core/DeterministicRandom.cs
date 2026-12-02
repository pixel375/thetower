namespace Tower.Core;

/// <summary>
/// Explicit SplitMix64 state for reproducible, non-cryptographic prototype simulation.
/// Never use this generator to prove legitimate play or issue trusted collectibles.
/// Algorithm/version and gameplay stream assignments must be recorded before use in saves.
/// </summary>
public sealed class DeterministicRandom
{
    public const string AlgorithmId = "splitmix64-v1";
    public ulong State { get; private set; }

    public DeterministicRandom(ulong state) => State = state;

    public ulong NextUInt64()
    {
        unchecked
        {
            State += 0x9E3779B97F4A7C15UL;
            ulong z = State;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }

    /// <summary>Uniform integer in [0, exclusiveUpperBound), without modulo bias.</summary>
    public ulong NextBelow(ulong exclusiveUpperBound)
    {
        if (exclusiveUpperBound == 0)
            throw new ArgumentOutOfRangeException(nameof(exclusiveUpperBound));

        ulong threshold = unchecked(0UL - exclusiveUpperBound) % exclusiveUpperBound;
        ulong sample;
        do { sample = NextUInt64(); } while (sample < threshold);
        return sample % exclusiveUpperBound;
    }
}
