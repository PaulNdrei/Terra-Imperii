using Terra.Game.Saves;
using Terra.Game.Shell;
using Terra.Play.Achievements;

namespace Terra.Game.Achievements;

/// <summary>
/// The one profile of this program, beside the saves. A robot has its own folder. A game for a picture or a measure has a
/// profile with no file, so it never changes the one of the person.
/// </summary>
internal static class PlayerProfile
{
    private static readonly string[] Tools = ["capture", "measure", "motion"];

    public static ProfileKeeper Keeper { get; } = new(
        Tools.All(tool => Arguments.Value(tool) is null) && (Session.IsForPlayer || Arguments.Value("robot") is not null)
            ? new ProfileFile(Path.Combine(Session.Folder.Path, ProfileFile.Name))
            : null);
}
