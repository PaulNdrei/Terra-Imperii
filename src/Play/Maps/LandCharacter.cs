using Terra.Sim.Terrain;

namespace Terra.Play.Maps;

/// <summary>
/// The colors of the ground of one place, and how dry and how stony it is. So Alexandria is not Latium. The ground of the
/// game and the cards of the maps both use it.
/// </summary>
/// <param name="Lush">Grass with much water.</param>
/// <param name="Meadow">Usual grass.</param>
/// <param name="Dry">Grass with little water.</param>
/// <param name="Earth">Ground with no plants.</param>
/// <param name="Rock">The stones that lie on the hills.</param>
/// <param name="Thirst">How fast the grass gets dry far from the river. 1 is usual, and 2 is a land with little rain.</param>
/// <param name="Stony">The part of the slopes with stones. 1 is usual.</param>
public sealed record LandCharacter(Tint Lush, Tint Meadow, Tint Dry, Tint Earth, Tint Rock, float Thirst = 1, float Stony = 1)
{
    /// <summary>A land that nobody knows yet: the mild country of the middle of Italy.</summary>
    public static LandCharacter New { get; } = new(new(100, 126, 62), new(142, 150, 84), new(166, 154, 98), new(148, 120, 84), new(172, 160, 140));

    private static readonly Dictionary<string, LandCharacter> Places = new()
    {
        // Wet fields beside the Tiber.
        ["latium"] = New with { Lush = new(94, 126, 62), Meadow = new(136, 150, 82), Thirst = 0.85f },

        // The dark earth of Vesuvius.
        ["naples"] = New with { Lush = new(88, 120, 58), Meadow = new(130, 146, 78), Earth = new(118, 98, 80), Rock = new(134, 126, 118), Thirst = 0.8f },

        // Thin soil over pale marble.
        ["athens"] = New with { Lush = new(112, 128, 72), Meadow = new(154, 152, 98), Dry = new(176, 162, 108), Earth = new(174, 142, 104), Rock = new(196, 186, 168), Thirst = 1.5f, Stony = 1.5f },

        // Wide fields of grain on red earth.
        ["carthage"] = New with { Lush = new(110, 130, 62), Meadow = new(158, 154, 84), Dry = new(184, 160, 96), Earth = new(170, 122, 82), Thirst = 1.3f, Stony = 0.8f },

        // Green beside the Nile, and the desert behind it.
        ["alexandria"] = New with { Lush = new(96, 130, 60), Meadow = new(152, 152, 88), Dry = new(194, 176, 124), Earth = new(192, 164, 116), Rock = new(200, 186, 158), Thirst = 2.2f, Stony = 0.5f },
    };

    /// <summary>The character of a land, from its shape.</summary>
    public static LandCharacter Of(Land land) => NewGame.MapOf(land) is { } name && Places.TryGetValue(name, out var place) ? place : New;

    /// <summary>How well the grass grows, from the fertility (0 to 1) that the rules give to the ground.</summary>
    public float Growth(float fertility) => MathF.Pow(Math.Clamp(fertility, 0, 1), Thirst);
}
