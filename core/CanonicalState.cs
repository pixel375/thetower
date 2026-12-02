using System.Security.Cryptography;
using System.Text;

namespace Tower.Core;

/// <summary>
/// Explicit little-endian, length-prefixed diagnostic encoding. Only ordinal
/// stable identifiers and integer primitives are supported here. Field ordering
/// and collection ordering must be specified by the versioned caller.
/// Not a save file, signature, or proof of legitimate play.
/// </summary>
public sealed class CanonicalState
{
    private readonly BinaryWriter _writer;

    private CanonicalState(BinaryWriter writer) => _writer = writer;

    public void Int64(long value) => _writer.Write(value);
    public void UInt64(ulong value) => _writer.Write(value);
    public void Count(int count)
    {
        if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
        _writer.Write(count);
    }

    public void Id(string value)
    {
        StableId.Require(value, nameof(value));
        byte[] bytes = Encoding.ASCII.GetBytes(value);
        Count(bytes.Length);
        _writer.Write(bytes);
    }

    public static string Digest(Action<CanonicalState> encode)
    {
        ArgumentNullException.ThrowIfNull(encode);
        using var buffer = new MemoryStream();
        using (var writer = new BinaryWriter(buffer, Encoding.UTF8, leaveOpen: true))
            encode(new CanonicalState(writer));
        return Convert.ToHexString(SHA256.HashData(buffer.ToArray())).ToLowerInvariant();
    }
}
