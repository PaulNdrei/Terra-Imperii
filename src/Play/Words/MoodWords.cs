using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Moods;

namespace Terra.Play.Words;

/// <summary>Says in words how a person feels, and why.</summary>
public static class MoodWords
{
    private const int VeryGood = 30;
    private const int Good = 10;

    /// <summary>Such as "good". Very bad is the mood that makes a person go away.</summary>
    public static string Name(Texts texts, int mood) => texts[mood switch
    {
        >= VeryGood => "mood.is.very-good",
        >= Good => "mood.is.good",
        >= Mood.Bearable => "mood.is.normal",
        >= Mood.VeryLow => "mood.is.bad",
        _ => "mood.is.very-bad",
    }];

    public static Level LevelOf(int mood) => mood >= 0 ? Level.Good : mood >= Mood.Bearable ? Level.Low : Level.Bad;

    /// <summary>All reasons of the mood, the strongest first. Of two equal ones, the bad one comes first.</summary>
    public static IReadOnlyList<MoodReason> Reasons(World world, int person) =>
        [.. Mood.Of(world, new(person)).Reasons.Items.OrderByDescending(reason => Math.Abs(reason.Value)).ThenBy(reason => reason.Value)];

    /// <summary>True when the person goes away if nothing changes. A person who already goes does not think of it any more.</summary>
    public static bool ThinksOfLeaving(World world, int person) =>
        Mood.Of(world, new(person)).ThinksOfLeaving && !world.Has<Leaving>(new(person));
}
