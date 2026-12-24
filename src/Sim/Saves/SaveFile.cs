using System.Buffers.Binary;
using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Saves;

/// <summary>
/// One save: a mark, the header as JSON, a small picture, the compressed world, and a checksum of all. Each part has its
/// length before it. The order of these parts can never change, because an old game must still read the header of a new
/// save.
/// </summary>
public static class SaveFile
{
    /// <summary>The bytes of the checksum at the end of a file.</summary>
    public const int CheckSize = 32;

    private const int LongestHeader = 100_000;
    private const int LargestPicture = 500_000;
    private static readonly byte[] Mark = "TERRASAV"u8.ToArray();

    public static byte[] Write(World world, SaveHeader header, byte[] picture) =>
        Pack(Named(header with { Format = SaveSteps.Newest }, GameChoices.Of(world)), picture, Payload(world));

    private static SaveHeader Named(SaveHeader header, GameChoices? choices) => choices is null ? header : header with
    {
        Land = choices.Place.Length > 0 ? choices.Place : choices.Number.ToString(CultureInfo.InvariantCulture),
        Civilization = choices.People.ToString(),
    };

    /// <summary>The header and the picture, without the world. So a long list opens fast.</summary>
    public static (SaveHeader Header, byte[] Picture) ReadHeader(Stream file) => Try(() =>
    {
        if (!Take(file, Mark.Length).AsSpan().SequenceEqual(Mark))
        {
            throw new SaveException(SaveProblem.Damaged);
        }
        var header = JsonSerializer.Deserialize<SaveHeader>(Part(file, LongestHeader)) ?? throw new InvalidDataException("No header.");
        return (header.Checked(), Part(file, LargestPicture));
    });

    /// <summary>The world of the save, from this format or an older one.</summary>
    public static World Read(byte[] file, IReadOnlyList<ISystem> systems) => Try(() =>
    {
        Check(file);
        using var stream = new MemoryStream(file);
        var (header, _) = ReadHeader(stream);
        if (IsNewer(header))
        {
            throw new SaveException(SaveProblem.Newer);
        }
        try
        {
            var world = SavedWorld.Of(Part(stream, file.Length));
            foreach (var step in SaveSteps.All.Skip(header.Format - 1))
            {
                step(world);
            }
            return world.Build(systems);
        }
        catch (UnknownNameException error) when (header.Format == SaveSteps.Newest)
        {
            // The checksum is good, so nothing broke the name. A newer game wrote it.
            throw new SaveException(SaveProblem.Newer, error);
        }
    });

    /// <summary>The same city and picture with another header.</summary>
    public static byte[] WithHeader(byte[] file, Func<SaveHeader, SaveHeader> change) => Try(() =>
    {
        Check(file);
        using var stream = new MemoryStream(file);
        var (header, picture) = ReadHeader(stream);
        return Pack(change(header), picture, Part(stream, file.Length));
    });

    /// <summary>
    /// Only a newer version of the game can open it. The header does not say it for a save with only new names: then
    /// <see cref="Read"/> finds it.
    /// </summary>
    public static bool IsNewer(SaveHeader header) => header.Format > SaveSteps.Newest;

    internal static byte[] Payload(World world)
    {
        using var packed = new MemoryStream();
        using (var stream = new BrotliStream(packed, CompressionLevel.Fastest))
        using (var buffer = new BufferedStream(stream, 1 << 16))
        {
            new WorldWriter(buffer).Write(world);
        }
        return packed.ToArray();
    }

    internal static byte[] Pack(SaveHeader header, byte[] picture, byte[] world)
    {
        using var file = new MemoryStream();
        file.Write(Mark);
        foreach (var part in (byte[][])[JsonSerializer.SerializeToUtf8Bytes(header), picture, world])
        {
            var length = new byte[4];
            BinaryPrimitives.WriteInt32LittleEndian(length, part.Length);
            file.Write(length);
            file.Write(part);
        }
        file.Write(SHA256.HashData(file.ToArray()));
        return file.ToArray();
    }

    private static void Check(byte[] file)
    {
        if (file.Length < CheckSize || !SHA256.HashData(file.AsSpan(..^CheckSize)).AsSpan().SequenceEqual(file.AsSpan(^CheckSize..)))
        {
            throw new SaveException(SaveProblem.Damaged);
        }
    }

    internal static byte[] Part(Stream file, int most)
    {
        var length = BinaryPrimitives.ReadInt32LittleEndian(Take(file, 4));
        return length >= 0 && length <= most ? Take(file, length) : throw new SaveException(SaveProblem.Damaged);
    }

    private static byte[] Take(Stream file, int length)
    {
        var bytes = new byte[length];
        file.ReadExactly(bytes);
        return bytes;
    }

    // Any error while a file opens means that the file is bad. The game must never stop because of it.
    private static T Try<T>(Func<T> read)
    {
        try
        {
            return read();
        }
        catch (Exception error) when (error is not SaveException and not OutOfMemoryException)
        {
            throw new SaveException(SaveProblem.Damaged, error);
        }
    }
}
