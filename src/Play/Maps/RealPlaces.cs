using Terra.Play.Civilizations;
using Terra.Play.Maps.Drawing;
using Terra.Sim.Civilizations;
using Terra.Sim.Terrain;

namespace Terra.Play.Maps;

/// <summary>The real places where a player can begin. `bun run maps` makes their pictures from the maps.</summary>
public static class RealPlaces
{
    private const string Home = "latium";

    /// <summary>The names of the maps, with the home of Rome first. A new map comes here by itself.</summary>
    public static IReadOnlyList<string> Names { get; } = [.. NewGame.Maps.OrderByDescending(name => name == Home)];

    /// <summary>The styles with ready pictures: those of the peoples.</summary>
    public static IReadOnlyList<MapStyle> Styles { get; } = [.. Enum.GetValues<Civilization>().Select(civilization => CivilizationKinds.Filled(civilization).Map!.Value).Distinct()];

    /// <summary>The name of the picture files of a place, with no ending.</summary>
    public static string FileOf(string name, MapStyle style) => $"{name}-{$"{style}".ToLowerInvariant()}";

    /// <summary>The large map of a place, as a WebP. It is empty when nobody made it.</summary>
    public static byte[] MapOf(string name, MapStyle style) => Read($"{FileOf(name, style)}.webp");

    /// <summary>The small picture of a place for a card, as a WebP. It is empty when nobody made it.</summary>
    public static byte[] PictureOf(string name, MapStyle style) => Read($"{FileOf(name, style)}-small.webp");

    private static byte[] Read(string resource)
    {
        using var file = typeof(RealPlaces).Assembly.GetManifestResourceStream(resource);
        if (file is null)
        {
            return [];
        }
        var bytes = new byte[file.Length];
        file.ReadExactly(bytes);
        return bytes;
    }
}
