using System.Numerics;
using System.Text.Json;
using Godot;
using Terra.Game.People;
using Terra.Play.Civilizations;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>Each people has its own clothes, and nobody wears a thing that the models do not have.</summary>
public sealed class LookTests
{
    private const Wear Hats = Wear.Hat | Wear.Cap | Wear.Veil;
    private const Wear Hair = Wear.Cropped | Wear.Curly | Wear.Bald | Wear.Bun | Wear.HighBun | Wear.Braid | Wear.Pigtails | Wear.Bob | Wear.Wig | Wear.LongWig | Wear.SideLock | Wear.HairCloth;

    public static TheoryData<Clothes> All => [.. Enum.GetValues<Clothes>()];

    [Theory]
    [MemberData(nameof(All))]
    public void Each_person_wears_only_what_the_models_of_the_people_have(Clothes clothes)
    {
        var options = OptionsOf(clothes);
        foreach (var look in Crowd(clothes))
        {
            Assert.Equal(clothes, look.Clothes);
            Assert.Equal(Wear.None, look.Wear & ~options[look.Figure]);
        }
    }

    [Theory]
    [MemberData(nameof(All))]
    public void Some_person_wears_each_part_of_the_models(Clothes clothes)
    {
        // The game adds the hat and the apron of some works by itself, and the Romans have them only there.
        const Wear forWork = Wear.Hat | Wear.Apron;
        foreach (var (figure, has) in OptionsOf(clothes))
        {
            var worn = Crowd(clothes).Where(look => look.Figure == figure).Aggregate(Wear.None, (all, look) => all | look.Wear);
            Assert.Equal(Wear.None, has & ~worn & ~forWork);
        }
    }

    [Theory]
    [MemberData(nameof(All))]
    public void Nobody_has_two_kinds_of_hair_or_two_hats(Clothes clothes)
    {
        foreach (var look in Crowd(clothes))
        {
            Assert.InRange(BitOperations.PopCount((uint)(look.Wear & Hair)), 0, 1);
            Assert.InRange(BitOperations.PopCount((uint)(look.Wear & Hats)), 0, 1);
        }
    }

    [Theory]
    [MemberData(nameof(All))]
    public void The_skin_and_the_hair_differ_inside_a_people(Clothes clothes)
    {
        var adults = Crowd(clothes).Where(look => look.Figure is Figure.Man or Figure.Woman).ToList();
        var light = adults.Select(look => look.Skin.Luminance).ToList();
        Assert.True(light.Max() - light.Min() > 0.25f);
        Assert.True(adults.Select(look => look.Hair).Distinct().Count() >= 3);
    }

    [Theory]
    [MemberData(nameof(All))]
    public void The_same_person_always_looks_the_same_and_a_neighbor_wears_blue_or_green(Clothes clothes)
    {
        for (var id = 0; id < 200; id++)
        {
            var own = Looks.Of(clothes, id, id % 2 == 0, 30);
            var neighbor = Looks.Of(clothes, id, id % 2 == 0, 30, isForeign: true);
            Assert.Equal(own, Looks.Of(clothes, id, id % 2 == 0, 30));
            Assert.True(neighbor.Cloth.B > neighbor.Cloth.R, $"{id}: {neighbor.Cloth}");
            Assert.Equal((own.Figure, own.Wear, own.Skin), (neighbor.Figure, neighbor.Wear, neighbor.Skin));
        }
    }

    // The numbers come from the game before the other peoples. A Roman must not change.
    [Fact]
    public void The_Romans_look_as_before()
    {
        var text = string.Concat(Crowd(Clothes.Roman).Concat(Enumerable.Range(0, 200).Select(id => Looks.Of(Clothes.Roman, id, id % 2 == 0, 30, true))).Select(look =>
            $"{look.Figure} {(int)look.Wear} {look.Skin.ToHtml()} {look.Hair.ToHtml()} {look.Cloth.ToHtml()} {look.Trim.ToHtml()} {look.Height * 1000:F0} {look.Width * 1000:F0};"));
        Assert.Equal("B15F0FCABCD51E45", Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text)))[..16]);
    }

    private static IEnumerable<Look> Crowd(Clothes clothes) =>
        Enumerable.Range(0, 1200).Select(id => Looks.Of(clothes, id, id % 2 == 0, 4 + (id / 2 % 75)));

    private static Dictionary<Figure, Wear> OptionsOf(Clothes clothes)
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!Directory.Exists(Path.Combine(folder.FullName, "src", "Game", "People", "Models")))
        {
            folder = folder.Parent ?? throw new DirectoryNotFoundException("The models are not above the test.");
        }
        var bytes = File.ReadAllBytes(Path.Combine(folder.FullName, "src", "Game", "People", "Models", $"{Looks.FileOf(clothes)}.glb"));
        using var file = JsonDocument.Parse(bytes.AsMemory(20, BitConverter.ToInt32(bytes, 12)));
        var facts = file.RootElement.GetProperty("nodes").EnumerateArray().First(node => node.TryGetProperty("extras", out var extras) && extras.TryGetProperty("options", out _));
        var options = JsonSerializer.Deserialize<Dictionary<string, string[]>>(facts.GetProperty("extras").GetProperty("options").GetString()!)!;
        return options.ToDictionary(item => Enum.Parse<Figure>(item.Key), item => item.Value.Select(Enum.Parse<Wear>).Aggregate(Wear.None, (all, one) => all | one));
    }
}
