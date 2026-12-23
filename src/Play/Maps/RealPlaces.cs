using Terra.Sim.Terrain;

namespace Terra.Play.Maps;

/// <summary>The real places where a player can begin. `bun run maps` makes their pictures from the maps.</summary>
public static class RealPlaces
{
    /// <summary>The side of a picture in pixels. A card is smaller, so it stays sharp on a large screen.</summary>
    public const int PictureSide = 320;

    private const string Home = "latium";

    /// <summary>The names of the maps, with the home of Rome first. A new map comes here by itself.</summary>
    public static IReadOnlyList<string> Names { get; } = [.. NewGame.Maps.OrderByDescending(name => name == Home)];

    /// <summary>The whole land from above, as a JPG. It is empty when nobody made it.</summary>
    public static byte[] PictureOf(string name)
    {
        using var file = typeof(RealPlaces).Assembly.GetManifestResourceStream($"{name}.jpg");
        if (file is null)
        {
            return [];
        }
        var bytes = new byte[file.Length];
        file.ReadExactly(bytes);
        return bytes;
    }
}
