using Terra.Sim.Buildings;

namespace Terra.Play.Civilizations;

/// <summary>The band on a large panel. The code of the panels draws each one.</summary>
public enum Frame : byte
{
    Meander,
}

/// <summary>The clothes, the hair and the skin. The code of the people chooses them for each person.</summary>
public enum Clothes : byte
{
    Roman,
}

/// <summary>The horn that tells good news and danger. Each one has its own sounds.</summary>
public enum Horn : byte
{
    Cornu,
}

/// <summary>The colors of the panels, as hex codes. Green, amber and red are the same for all.</summary>
/// <param name="Ground">The plate of a panel.</param>
/// <param name="GroundShade">Its darker part.</param>
/// <param name="Border">The lines around it.</param>
/// <param name="BorderLight">The light on a border.</param>
/// <param name="BorderDark">The outer line of a border.</param>
/// <param name="Band">The band of a large panel, and a pressed button.</param>
/// <param name="BandDark">The titles.</param>
/// <param name="Ink">The letters.</param>
/// <param name="SoftInk">Less important letters.</param>
public sealed record Palette(
    string Ground, string GroundShade, string Border, string BorderLight, string BorderDark, string Band, string BandDark, string Ink, string SoftInk);

/// <summary>
/// All that makes a civilization look, sound and speak in its own way. It is data: a new civilization is one more of
/// these, a value in <see cref="Sim.Civilizations.Civilization"/>, and its art and texts. An empty part is a gap, and
/// <see cref="CivilizationKinds.Gaps"/> names it. <c>docs/civilizations/README.md</c> has the checklist.
/// </summary>
/// <param name="Models">The model file of each building.</param>
/// <param name="Names">The names of the people.</param>
/// <param name="Music">The name of its pieces in the music library.</param>
public sealed record CivilizationKind(IReadOnlyDictionary<BuildingType, string> Models, NameBook Names, string? Music)
{
    public Clothes? Clothes { get; init; }

    public Palette? Palette { get; init; }

    public Frame? Frame { get; init; }

    public Horn? Horn { get; init; }

    /// <summary>The goods that make it special, by their names in <see cref="Sim.Goods.Good"/>. The rules can lack them.</summary>
    public IReadOnlyList<string> SpecialGoods { get; init; } = [];

    /// <summary>What it knows and others do not. The rules have no knowledge yet, so each one is a gap.</summary>
    public IReadOnlyList<string> SpecialKnowledge { get; init; } = [];
}
