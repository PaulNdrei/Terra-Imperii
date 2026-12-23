using Terra.Game.Audio;
using Terra.Game.People;
using Terra.Game.Play;
using Terra.Play.Hearing;
using Terra.Sim.Actions;
using Terra.Sim.Goods;
using Xunit;

namespace Terra.Game.Tests;

public sealed class WorkSoundTests
{
    public static TheoryData<Deed> AllDeeds => [.. Enum.GetValues<Deed>()];

    /// <summary>A new work without a sound fails here. Give it a sound, or write in the list that it is silent.</summary>
    [Theory]
    [MemberData(nameof(AllDeeds))]
    public void Each_deed_has_a_sound_or_is_silent_on_purpose(Deed deed) =>
        Assert.NotEqual(WorkSounds.Silent.Contains(deed), WorkSounds.Of(deed).Count > 0);

    [Fact]
    public void Each_good_and_each_ground_has_its_own_sound()
    {
        Assert.All(GoodKinds.All, good => Assert.NotNull(WorkSounds.Of(good)));
        var grounds = Enum.GetValues<Footing>();
        Assert.Equal(grounds.Length, grounds.Select(WorkSounds.Of).Distinct().Count());
    }

    // The crowd must show the same moment as the ear, so each of these motions runs on the clock of the sounds.
    [Theory]
    [InlineData(Deed.Chop, Move.Chop)]
    [InlineData(Deed.Dig, Move.DigStone)]
    [InlineData(Deed.Build, Move.Hammer)]
    [InlineData(Deed.Harvest, Move.Harvest)]
    [InlineData(Deed.Sow, Move.Sow)]
    [InlineData(Deed.Bake, Move.Knead)]
    [InlineData(Deed.DrawWater, Move.DrawWater)]
    public void The_motion_of_a_stroke_has_a_length(Deed deed, Move motion)
    {
        Assert.NotEmpty(WorkSounds.Strokes(deed));
        Assert.True(Swing.Cycle(motion) > 0);
    }
}
