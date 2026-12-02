using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Tower.Core;

/// <summary>
/// Provisional local-only envelope for opaque ordinary state. Never represents trusted
/// ownership, receipts or verified progression. SHA-256 detects accidental corruption,
/// not malicious modification. This format is not the final civilization save schema.
/// </summary>
public sealed class LocalSnapshot
{
    public const int FormatVersion = 1;
    public const int MaxPayloadBytes = 16 * 1024 * 1024; // Prototype technical bound.
    internal const int HeaderBytes = 72;
    internal const int DigestBytes = 32;
    internal const int MaxEncodedBytes = HeaderBytes + MaxPayloadBytes + DigestBytes;
    private static ReadOnlySpan<byte> Magic => "TWRLOC01"u8;
    private readonly byte[] _encoded;

    public Guid ScopeId { get; }
    public long Revision { get; }
    public string ParentFingerprint { get; }
    public string Fingerprint { get; }

    private LocalSnapshot(byte[] encoded, Guid scope, long revision)
    {
        _encoded = encoded;
        ScopeId = scope;
        Revision = revision;
        ParentFingerprint = Convert.ToHexString(encoded.AsSpan(36, DigestBytes)).ToLowerInvariant();
        Fingerprint = Convert.ToHexString(encoded.AsSpan(encoded.Length - DigestBytes)).ToLowerInvariant();
    }

    public byte[] CopyPayload() => _encoded.AsSpan(HeaderBytes, _encoded.Length - HeaderBytes - DigestBytes).ToArray();
    internal byte[] CopyEncoded() => (byte[])_encoded.Clone();

    internal static LocalSnapshot Initial(Guid scope, ReadOnlySpan<byte> payload)
        => Create(scope, 1, new byte[DigestBytes], payload);

    internal LocalSnapshot Next(ReadOnlySpan<byte> payload)
        => Create(ScopeId, checked(Revision + 1), Convert.FromHexString(Fingerprint), payload);

    private static LocalSnapshot Create(Guid scope, long revision, ReadOnlySpan<byte> parent, ReadOnlySpan<byte> payload)
    {
        if (scope == Guid.Empty) throw new ArgumentException("Empty snapshot scope.", nameof(scope));
        if (payload.Length > MaxPayloadBytes) throw new ArgumentOutOfRangeException(nameof(payload));
        byte[] data = new byte[HeaderBytes + payload.Length + DigestBytes];
        Magic.CopyTo(data);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(8, 4), FormatVersion);
        if (!scope.TryWriteBytes(data.AsSpan(12, 16))) throw new InvalidOperationException("Scope encoding failed.");
        BinaryPrimitives.WriteInt64LittleEndian(data.AsSpan(28, 8), revision);
        parent.CopyTo(data.AsSpan(36, DigestBytes));
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(68, 4), payload.Length);
        payload.CopyTo(data.AsSpan(HeaderBytes));
        SHA256.HashData(data.AsSpan(0, data.Length - DigestBytes)).CopyTo(data.AsSpan(data.Length - DigestBytes));
        return Decode(data, scope);
    }

    public static LocalSnapshot Decode(ReadOnlySpan<byte> bytes, Guid expectedScope)
    {
        if (expectedScope == Guid.Empty) throw new ArgumentException("Empty snapshot scope.", nameof(expectedScope));
        if (bytes.Length < 12 || !bytes[..8].SequenceEqual(Magic))
            throw new FormatException("Invalid snapshot header.");
        // Fail closed on unfamiliar format; never silently fall back to an older backup.
        if (BinaryPrimitives.ReadInt32LittleEndian(bytes.Slice(8, 4)) != FormatVersion)
            throw new NotSupportedException("Unsupported local snapshot format.");
        if (bytes.Length < HeaderBytes + DigestBytes || bytes.Length > MaxEncodedBytes)
            throw new FormatException("Invalid snapshot length.");
        int length = BinaryPrimitives.ReadInt32LittleEndian(bytes.Slice(68, 4));
        if (length < 0 || length > MaxPayloadBytes || bytes.Length != HeaderBytes + length + DigestBytes)
            throw new FormatException("Invalid payload length.");
        byte[] digest = SHA256.HashData(bytes[..^DigestBytes]);
        if (!CryptographicOperations.FixedTimeEquals(digest, bytes[^DigestBytes..]))
            throw new FormatException("Snapshot checksum mismatch.");
        Guid scope = new(bytes.Slice(12, 16));
        if (scope != expectedScope) throw new InvalidOperationException("Snapshot belongs to a different scope.");
        long revision = BinaryPrimitives.ReadInt64LittleEndian(bytes.Slice(28, 8));
        bool root = bytes.Slice(36, DigestBytes).SequenceEqual(new byte[DigestBytes]);
        if (revision < 1 || root != (revision == 1))
            throw new FormatException("Invalid revision ancestry.");
        return new LocalSnapshot(bytes.ToArray(), scope, revision);
    }
}
