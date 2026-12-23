using Terra.Game.Audio;
using Terra.Game.Play;
using Terra.Play.Hearing;
using Terra.Sim.Actions;
using Terra.Sim.Goods;
using Xunit;

namespace Terra.Game.Tests;

public sealed class WorkSoundTests
{
    public static TheoryData<Deed> AllDeeds => [.. Enum.GetValues<Deed>()];

    // Each way in which the game plays a sound for a deed. The game reads the same lists.
    private static IEnumerable<Sound> SoundsOf(Deed deed) =>
    [
        .. WorkSounds.Strokes(deed).Concat(WorkSounds.Batch(deed)).Select(cue => cue.Sound),
        .. GoodKinds.All.Select(good => WorkSounds.Touch(deed, good)).OfType<Sound>(),
        .. TownEar.Of(deed) is { } place ? [WorkSounds.Places[place]] : Array.Empty<Sound>(),
        .. deed is Deed.Walk or Deed.Enter or Deed.Stride ? Enum.GetValues<Footing>().Select(WorkSounds.Of) : [],
    ];

    /// <summary>A new work without a sound fails here. Give it a sound, or write in the list that it is silent.</summary>
    [Theory]
    [MemberData(nameof(AllDeeds))]
    public void Each_deed_has_a_sound_or_is_silent_on_purpose(Deed deed) =>
        Assert.NotEqual(WorkSounds.Silent.Contains(deed), SoundsOf(deed).Any());

    [Theory]
    [MemberData(nameof(AllDeeds))]
    public void Each_sound_of_a_stroke_falls_in_each_motion(Deed deed)
    {
        foreach (var cue in WorkSounds.Strokes(deed))
        {
            // The crowd must show the same moment as the ear, so the motion runs on the clock of the sounds.
            var length = Swing.Cycle(PeopleView.MotionOf(deed));
            Assert.True(length > 0);
            var falls = Enumerable.Range(0, 1000).Count(i => cue.Beat.Falls(0.4 + (i / 100.0), 0.41 + (i / 100.0), length));
            Assert.Equal(10 * cue.Beat.Times, falls);
        }
        Assert.All(WorkSounds.Batch(deed), cue => Assert.True(cue.Beat.Falls(0, 0.99)));
    }

    [Fact]
    public void Each_good_each_ground_and_each_place_has_its_sound()
    {
        Assert.All(GoodKinds.All, good => Assert.NotNull(WorkSounds.Touch(Deed.Put, good)));
        var grounds = Enum.GetValues<Footing>();
        Assert.Equal(grounds.Length, grounds.Select(WorkSounds.Of).Distinct().Count());

        // A baby calls now and then, so it is no lasting voice.
        Assert.Equal(Enum.GetValues<TownSound>().Where(place => place != TownSound.Baby), WorkSounds.Places.Keys.Order());
    }
}
