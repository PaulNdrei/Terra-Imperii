using System.Runtime.CompilerServices;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Saves;
using Xunit;

namespace Terra.Sim.Tests.Work;

public sealed class SkillTests
{
    [Fact]
    public void Practice_is_a_value_and_its_text_names_each_trade()
    {
        var once = Skills.None.After(Skill.Baking, 5);
        Assert.Equal(once, Skills.None.After(Skill.Baking, 2).After(Skill.Baking, 3));
        Assert.NotEqual(Skills.None, once);
        Assert.Same(once, once.After(Skill.None, 9));
        Assert.Equal("Skills { Woodcutting = 0, Quarrying = 0, Farming = 0, Milling = 0, Baking = 5, Building = 0, Fighting = 0 }", $"{once}");
    }

    // The text of a city must stay the same as before the list, also with sheep.
    [Theory]
    [InlineData(Skill.Herding, "Herding = 7, Weaving = 0 }")]
    [InlineData(Skill.Weaving, "Herding = 0, Weaving = 7 }")]
    public void The_text_names_the_two_trades_of_wool_together(Skill skill, string end) =>
        Assert.EndsWith($"Fighting = 0, {end}", $"{Skills.None.After(skill, 7)}");

    // Each field has another number, so no trade can get the practice of another one.
    [Fact]
    public void The_step_puts_each_old_field_in_its_own_trade()
    {
        var world = new World(1, []);
        world.Set(world.Create(), Skills.None);
        var saved = SavedWorld.Of(SaveFile.Payload(world));
        var trades = Enum.GetValues<Skill>().Where(skill => skill is > Skill.None and <= Skill.Weaving).ToArray();
        saved.RenameField(typeof(Skills).FullName!, "_practice", "Gone");
        foreach (var trade in trades)
        {
            saved.AddField(typeof(Skills).FullName!, $"{trade}", _ => 100L + (int)trade);
        }
        SaveSteps.All[16](saved);
        var skills = saved.Build([]).All<Skills>().Single().Component;
        Assert.Equal(9, trades.Length);
        Assert.All(trades, trade => Assert.Equal(100 + (int)trade, skills.Practice(trade)));
    }

    // Until format 17, each trade had its own field.
    [Theory]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    [InlineData(17)]
    public void A_person_of_an_old_save_keeps_the_practice(int format)
    {
        var people = SaveFile.Read(File.ReadAllBytes(Path.Combine(Here(), $"../Saves/format-{format}-town.terra")), []).All<Skills>();
        Assert.Equal(9, people.Count);
        Assert.Contains(people, item => item.Component.Practice(Skill.Farming) > 0);
        Assert.All(people, item => Assert.Equal(0, item.Component.Practice(Skill.Fighting)));
    }

    private static string Here([CallerFilePath] string here = "") => Path.GetDirectoryName(here)!;
}
