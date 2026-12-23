using System.Globalization;
using Terra.Sim.Core;
using Terra.Sim.Saves;

namespace Terra.Play.Saves;

public enum SaveKind
{
    /// <summary>The game wrote it by itself. Each city has a few of these files, and the newest replaces the oldest.</summary>
    Auto,

    /// <summary>The player asked for it. The game never deletes it.</summary>
    Own,
}

/// <summary>One file of the list. A bad file has a problem, and maybe no header.</summary>
public sealed record SavedGame(string Path, SaveKind Kind, SaveHeader? Header, IReadOnlyList<byte> Picture, SaveProblem? Problem);

/// <summary>The files of the saves on this computer.</summary>
public sealed class SaveFolder(string path)
{
    public const string Extension = ".terra";
    public const string Unfinished = ".part";
    public const int Turning = 4;

    public string Path => path;

    /// <summary>The save for the button "Continue".</summary>
    public SavedGame? Newest => List().FirstOrDefault(save => save.Problem is null);

    /// <summary>Each save, the newest first. Bad files are at the end.</summary>
    public IReadOnlyList<SavedGame> List() => !Directory.Exists(path) ? [] :
    [
        .. Directory.EnumerateFiles(path, $"*{Extension}").Select(Look)
            .OrderByDescending(save => save.Problem is null).ThenByDescending(save => save.Header?.SavedAt).ThenBy(save => save.Path, StringComparer.Ordinal),
    ];

    public SavedGame Write(SaveKind kind, World world, SaveHeader header, byte[] picture)
    {
        Directory.CreateDirectory(path);
        var target = kind == SaveKind.Auto ? Turn(header.City) : Free(header.SavedAt);
        Put(target, SaveFile.Write(world, header, picture));
        return new(target, kind, header, picture, null);
    }

    /// <summary>The world of a file. A bad file throws a <see cref="SaveException"/>.</summary>
    public static (SaveHeader Header, World World) Open(string file, IReadOnlyList<ISystem> systems)
    {
        var bytes = ReadAll(file);
        var world = SaveFile.Read(bytes, systems);
        using var stream = new MemoryStream(bytes);
        return (SaveFile.ReadHeader(stream).Header, world);
    }

    public static void Export(string save, string target) => Put(target, File.ReadAllBytes(save));

    /// <summary>Takes a file from another place. It must open first, so a bad file never enters the list.</summary>
    public SavedGame Import(string file)
    {
        var (header, _) = Open(file, []);
        Directory.CreateDirectory(path);
        var target = Free(header.SavedAt);
        Put(target, File.ReadAllBytes(file));
        return Look(target);
    }

    // A crash or a power cut can stop the writing at any moment. Only a whole file gets the real name.
    internal static void Put(string target, byte[] bytes)
    {
        var part = target + Unfinished;
        using (var stream = File.Create(part))
        {
            stream.Write(bytes);
            stream.Flush(true);
        }
        File.Move(part, target, true);
    }

    private static byte[] ReadAll(string file)
    {
        try
        {
            return File.ReadAllBytes(file);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new SaveException(SaveProblem.Damaged, error);
        }
    }

    private static SavedGame Look(string file)
    {
        var kind = System.IO.Path.GetFileName(file).StartsWith("auto-", StringComparison.Ordinal) ? SaveKind.Auto : SaveKind.Own;
        try
        {
            using var stream = File.OpenRead(file);
            var (header, picture) = SaveFile.ReadHeader(stream);
            return new(file, kind, header, picture, SaveFile.IsNewer(header) ? SaveProblem.Newer : null);
        }
        catch (Exception error) when (error is SaveException or IOException or UnauthorizedAccessException)
        {
            return new(file, kind, null, [], SaveProblem.Damaged);
        }
    }

    // The first free file of the city, or its oldest one. A damaged file goes first.
    private string Turn(long city) => Enumerable.Range(1, Turning)
        .Select(number => System.IO.Path.Combine(path, string.Create(CultureInfo.InvariantCulture, $"auto-{city:x}-{number}{Extension}")))
        .MinBy(file => File.Exists(file) ? Look(file).Header?.SavedAt ?? 0 : -1)!;

    private string Free(long time)
    {
        var name = DateTimeOffset.FromUnixTimeSeconds(Math.Clamp(time, 0, int.MaxValue)).ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        return Enumerable.Range(1, int.MaxValue).Select(number => System.IO.Path.Combine(path, $"own-{name}{(number == 1 ? "" : $"-{number}")}{Extension}"))
            .First(file => !File.Exists(file));
    }
}
