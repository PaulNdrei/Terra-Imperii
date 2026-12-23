using System.Globalization;
using Terra.Play.Saves;

namespace Terra.Play.Achievements;

/// <summary>
/// The profile on the disk. Two copies of the game can run at the same time, so each change reads the file again, joins
/// both and writes the result, while a second file keeps the other copy away.
/// </summary>
public sealed class ProfileFile(string path)
{
    public const string Name = "profile.json";
    public const string Extension = ".json";
    private const int Tries = 40;
    private const int Pause = 50;

    /// <summary>What the disk has now. A damaged file counts as empty here, and stays where it is.</summary>
    public Profile Look()
    {
        try
        {
            return File.Exists(path) ? Profile.Read(ReadSome(path)) : Profile.Empty;
        }
        catch (Exception error) when (error is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            return Profile.Empty;
        }
    }

    /// <summary>
    /// Adds a profile to the one on the disk, and gives both together. A damaged file goes aside, and a new one begins. A
    /// disk that is full or a file that is busy for long throws an <see cref="IOException"/>, and then nothing changes.
    /// </summary>
    public Profile Add(Profile more)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var turn = Wait();
        var before = File.Exists(path) ? ReadOrKeepAside() : null;
        var after = (before ?? Profile.Empty).With(more);
        var bytes = after.Write();
        if (before is null || !bytes.AsSpan().SequenceEqual(before.Write()))
        {
            // Two good files can be too much together. The game must never write what it cannot read.
            _ = Profile.Read(bytes);
            SaveFolder.Put(path, bytes);
        }
        return after;
    }

    /// <summary>Joins a file from another computer. A bad one throws an <see cref="InvalidDataException"/> and changes nothing.</summary>
    public Profile Import(string file) => Add(Profile.Read(ReadSome(file)));

    private static byte[] ReadSome(string file) =>
        new FileInfo(file).Length <= Profile.LargestFile ? File.ReadAllBytes(file) : throw new InvalidDataException("The file is too large.");

    private Profile? ReadOrKeepAside()
    {
        try
        {
            return Profile.Read(ReadSome(path));
        }
        catch (InvalidDataException)
        {
            var aside = Enumerable.Range(1, int.MaxValue).Select(number => string.Create(CultureInfo.InvariantCulture, $"{path}.damaged-{number}")).First(file => !File.Exists(file));
            File.Move(path, aside);
            return null;
        }
    }

    // Only one program can hold this file. The system lets it go also when that program crashes.
    private FileStream Wait()
    {
        for (var i = 1; ; i++)
        {
            try
            {
                return new($"{path}.lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException && i < Tries)
            {
                Thread.Sleep(Pause);
            }
        }
    }
}
