using System.Buffers.Binary;
using System.Collections.ObjectModel;
using System.Security.Cryptography;
using System.Text;

namespace Tower.Core;

/// <summary>
/// Immutable, named RNG streams for local deterministic simulation.
/// Stream IDs and derivation format are provisional. Not cryptographic reward issuance.
/// </summary>
public sealed class RandomStreams
{
    public const string DerivationId = "sha256-le64-splitmix64-v1";
    public ulong RootSeed { get; }
    public IReadOnlyDictionary<string, ulong> States { get; }

    public RandomStreams(ulong rootSeed)
        : this(rootSeed, new SortedDictionary<string, ulong>(StringComparer.Ordinal)) { }

    private RandomStreams(ulong rootSeed, SortedDictionary<string, ulong> states)
    {
        RootSeed = rootSeed;
        States = new ReadOnlyDictionary<string, ulong>(states);
    }

    public ulong InitialState(string streamId)
    {
        StableId.Require(streamId, nameof(streamId));
        byte[] id = Encoding.ASCII.GetBytes(streamId);
        byte[] domain = Encoding.ASCII.GetBytes("tower.local-rng.v1\0");
        byte[] input = new byte[domain.Length + sizeof(ulong) + id.Length];
        domain.CopyTo(input, 0);
        BinaryPrimitives.WriteUInt64LittleEndian(input.AsSpan(domain.Length, sizeof(ulong)), RootSeed);
        id.CopyTo(input, domain.Length + sizeof(ulong));
        return BinaryPrimitives.ReadUInt64LittleEndian(SHA256.HashData(input));
    }

    /// <summary>Returns the draw and a new stream bank; the original never changes.</summary>
    public (ulong Value, RandomStreams Streams) DrawBelow(string streamId, ulong upperBound)
    {
        StableId.Require(streamId, nameof(streamId));
        if (upperBound == 0) throw new ArgumentOutOfRangeException(nameof(upperBound));
        ulong state = States.TryGetValue(streamId, out ulong existing) ? existing : InitialState(streamId);
        var generator = new DeterministicRandom(state);
        ulong value = generator.NextBelow(upperBound);
        var next = new SortedDictionary<string, ulong>(StringComparer.Ordinal);
        foreach (var pair in States) next.Add(pair.Key, pair.Value);
        next[streamId] = generator.State;
        return (value, new RandomStreams(RootSeed, next));
    }
}
