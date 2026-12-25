using Terra.Play.Words;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Play.Setup;

/// <summary>How large a land is, before anybody makes it.</summary>
/// <param name="Metres">The length of one side.</param>
public readonly record struct LandSize(int Metres)
{
    // A new land is under it, and the real places are over it.
    private const int Large = 1_000;
    private const int Grown = 30;

    private static readonly Dictionary<string, LandSize> Known = [];

    /// <summary>The time of a normal adult with free hands, on flat ground and at normal speed.</summary>
    public int MinutesToCross => (int)Math.Round(Metres * 1000.0 / (Pace * World.TicksPerSecond * 60));

    private static int Pace => Body.Pace(new(Sex.Female, Body.BornFor(Grown, 0), 50, 50, 50), Hands.Empty, 0);

    /// <param name="place">An option of <see cref="GameSetup.Place"/>.</param>
    public static LandSize Of(string place)
    {
        if (!Known.TryGetValue(place, out var size))
        {
            // The map of a real place is a file, and the page asks after each click.
            Known[place] = size = new(NewGame.SideOf(place == GameSetup.NewLand ? "" : place) / 1000);
        }
        return size;
    }

    public string Say(Texts texts) => texts[Metres < Large ? "land.Size.small" : "land.Size.large", MinutesToCross];
}
