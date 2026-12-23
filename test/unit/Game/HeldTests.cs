using Terra.Game.People;
using Terra.Game.Play;
using Terra.Play.Fights;
using Xunit;

namespace Terra.Game.Tests;

public sealed class HeldTests
{
    [Fact]
    public void Each_movement_of_a_fight_has_the_animation_of_the_same_name() =>
        Assert.All(Enum.GetValues<FightMove>(), move => Assert.Equal($"{move}", $"{Held.MotionOf(move)}"));
}
