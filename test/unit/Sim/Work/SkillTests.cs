using System.Runtime.CompilerServices;
using Terra.Sim.Citizens;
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
        Assert.EndsWith("Fighting = 0, Weaving = 7 }", $"{once.After(Skill.Weaving, 7)}");
    }

    // Until format 15, each trade had its own field.
    [Theory]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    [InlineData(15)]
    public void A_person_of_an_old_save_keeps_the_practice(int format)
    {
        var people = SaveFile.Read(File.ReadAllBytes(Path.Combine(Here(), $"../Saves/format-{format}-town.terra")), []).All<Skills>();
        Assert.Equal(9, people.Count);
        Assert.Contains(people, item => item.Component.Practice(Skill.Farming) > 0);
        Assert.All(people, item => Assert.Equal(0, item.Component.Practice(Skill.Fighting)));
    }

    private static string Here([CallerFilePath] string here = "") => Path.GetDirectoryName(here)!;
}
