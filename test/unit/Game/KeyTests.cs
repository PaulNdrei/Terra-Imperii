using Godot;
using Terra.Play.Keys;
using Xunit;

namespace Terra.Game.Tests;

public sealed class KeyTests
{
    // The table of the keys knows no Godot, so a wrong name there would only fail in the hand of the player.
    [Fact]
    public void Godot_knows_the_name_of_each_key_that_the_player_can_choose() =>
        Assert.Equal([], KeyNames.All.Except([KeyNames.Plus, KeyNames.Minus, KeyNames.Dot]).Where(name => !Enum.TryParse<Key>(name, out var key) || key.ToString() != name));
}
