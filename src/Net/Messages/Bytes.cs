using System.Buffers.Binary;
using System.Text;

namespace Terra.Net.Messages;

/// <summary>The other side sent bytes that make no sense.</summary>
public sealed class DamagedException(string message) : Exception(message);

/// <summary>Writes the parts of a message. A small number needs one byte.</summary>
internal sealed class ByteWriter
{
    private readonly List<byte> _bytes = [];

    public void Byte(int value) => _bytes.Add(checked((byte)value));

    /// <summary>A number that is mostly small, also below zero.</summary>
    public void Number(long value)
    {
        var rest = (ulong)((value << 1) ^ (value >> 63));
        for (; rest >= 0x80; rest >>= 7)
        {
            _bytes.Add((byte)(rest | 0x80));
        }
        _bytes.Add((byte)rest);
    }

    public void Whole(ulong value)
    {
        Span<byte> bytes = stackalloc byte[8];
        BinaryPrimitives.WriteUInt64LittleEndian(bytes, value);
        _bytes.AddRange(bytes);
    }

    public void Text(string text) => Block(Encoding.UTF8.GetBytes(text));

    public void Block(ReadOnlySpan<byte> bytes)
    {
        Number(bytes.Length);
        _bytes.AddRange(bytes);
    }

    public void Raw(ReadOnlySpan<byte> bytes) => _bytes.AddRange(bytes);

    public void List<T>(IReadOnlyCollection<T> items, Action<T> write)
    {
        Number(items.Count);
        foreach (var item in items)
        {
            write(item);
        }
    }

    public int Count => _bytes.Count;

    public byte[] ToArray() => [.. _bytes];
}

/// <summary>Reads the parts of a message from another computer. Nothing in it is certain.</summary>
internal sealed class ByteReader(ReadOnlyMemory<byte> bytes)
{
    private static readonly UTF8Encoding Strict = new(false, true);
    private int _at;

    public byte Byte() => Raw(1)[0];

    public long Number()
    {
        var value = 0UL;
        for (var shift = 0; shift < 64; shift += 7)
        {
            var part = Byte();
            value |= (ulong)(part & 0x7F) << shift;
            if (part < 0x80)
            {
                return (long)(value >> 1) ^ -(long)(value & 1);
            }
        }
        throw new DamagedException("A number has too many bytes.");
    }

    public int Int() => Number() is var value and >= int.MinValue and <= int.MaxValue ? (int)value : throw new DamagedException("A number is too large.");

    /// <summary>A number from 0 to the limit.</summary>
    public int Count(int most) => Number() is var value && value >= 0 && value <= most ? (int)value : throw new DamagedException($"{value} is not from 0 to {most}.");

    public long Tick() => Number() is var value and >= 0 ? value : throw new DamagedException("A tick is below zero.");

    public ulong Whole() => BinaryPrimitives.ReadUInt64LittleEndian(Raw(8));

    public bool Flag() => Byte() switch { 0 => false, 1 => true, _ => throw new DamagedException("A flag is not 0 or 1.") };

    public string Text(int mostBytes)
    {
        try
        {
            return Strict.GetString(Block(mostBytes));
        }
        catch (DecoderFallbackException)
        {
            throw new DamagedException("A text has wrong letters.");
        }
    }

    public ReadOnlySpan<byte> Block(int most) => Raw(Count(most));

    public IReadOnlyList<T> List<T>(int most, Func<T> read)
    {
        // The list grows with the bytes that are really here, not with the promise of a stranger.
        List<T> items = [];
        for (var left = Count(most); left > 0; left--)
        {
            items.Add(read());
        }
        return items;
    }

    public void End()
    {
        if (_at != bytes.Length)
        {
            throw new DamagedException("A message is too long.");
        }
    }

    private ReadOnlySpan<byte> Raw(int count)
    {
        if (count > bytes.Length - _at)
        {
            throw new DamagedException("A message is too short.");
        }
        _at += count;
        return bytes.Span.Slice(_at - count, count);
    }
}
