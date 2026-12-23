using System.Globalization;

namespace Terra.Updates;

/// <summary>
/// The versions on this computer. Each one has its own folder in `versions`. The launcher starts the
/// newest. A version that fails to start twice gives way to an older one, so a bad release repairs itself.
/// </summary>
public sealed class InstalledVersions(string root)
{
    public const string StartedFile = ".started";
    private const string TriesFile = ".tries";
    private const int MaxTries = 2;

    private string Folder => Path.Combine(root, "versions");

    public string FolderOf(string version) => Path.Combine(Folder, version);

    private List<string> NewestFirst() =>
        Directory.Exists(Folder)
            ? [.. Directory.GetDirectories(Folder)
                .Select(path => Path.GetFileName(path))
                .Where(name => GameVersion.TryParse(name, out _))
                .OrderByDescending(GameVersion.Parse)]
            : [];

    /// <summary>The version to start now, or null when none is installed. It counts the try.</summary>
    public string? PickForStart()
    {
        var versions = NewestFirst();
        var picked = versions.FirstOrDefault(CanStart) ?? versions.FirstOrDefault();
        if (picked is not null && !File.Exists(Path.Combine(FolderOf(picked), StartedFile)))
        {
            File.WriteAllText(
                Path.Combine(FolderOf(picked), TriesFile), (Tries(picked) + 1).ToString(CultureInfo.InvariantCulture));
        }
        return picked;
    }

    /// <summary>The game calls this when its first screen is ready.</summary>
    public void MarkStarted(string version) => File.WriteAllText(Path.Combine(FolderOf(version), StartedFile), "");

    public bool Has(string version) => Directory.Exists(FolderOf(version));

    /// <summary>Keeps the running version, each newer version and one older version.</summary>
    public void RemoveOld(string running)
    {
        foreach (var version in NewestFirst().Where(name => GameVersion.Parse(name) < GameVersion.Parse(running)).Skip(1))
        {
            Directory.Delete(FolderOf(version), recursive: true);
        }
    }

    private bool CanStart(string version) =>
        File.Exists(Path.Combine(FolderOf(version), StartedFile)) || Tries(version) < MaxTries;

    private int Tries(string version)
    {
        var file = Path.Combine(FolderOf(version), TriesFile);
        return File.Exists(file) && int.TryParse(File.ReadAllText(file), out var tries) ? tries : 0;
    }
}
