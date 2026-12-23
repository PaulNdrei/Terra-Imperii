namespace Terra.Game.Audio;

/// <summary>
/// The pieces of each civilization, in the order of play. The end of a piece prepares the first note of
/// the next one, so keep the order. The theme comes first, because the game has no menu yet.
/// </summary>
public static class MusicLibrary
{
    private static readonly Dictionary<string, string[]> Pieces = new()
    {
        ["roman"] = ["theme", "morning", "work", "evening"],
        ["egyptian"] = ["theme", "morning", "work", "evening"],
        ["greek"] = ["theme", "morning", "work", "evening"],
        ["carthaginian"] = ["theme", "morning", "work", "evening"],
    };

    public static IReadOnlyList<string> PiecesOf(string civilization) =>
        [.. Pieces[civilization].Select(piece => $"res://Audio/Music/{civilization}/{piece}.ogg")];
}
