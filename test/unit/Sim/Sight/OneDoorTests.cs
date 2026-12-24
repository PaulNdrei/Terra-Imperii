using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Xunit;

namespace Terra.Sim.Tests.Sight;

// The mind of a computer city must ask Outlook about another city. In the files of the mind, the own city is always
// `city`, so each other name in a question to the world is a look through the fog.
public sealed partial class OneDoorTests
{
    // What the computer cities decide.
    private static readonly string[] Mind =
        ["Cities/MayorSystem.cs", "Diplomacy/DiplomacySystem.cs", "Diplomacy/LandWatch.cs", "Diplomacy/Market.cs", "Diplomacy/Messages.cs", "Diplomacy/Scouts.cs", "Diplomacy/Topics.cs"];

    // They know all cities, but they decide nothing for one of them.
    private static readonly string[] Others = ["Cities/City.cs", "Cities/HardTimesSystem.cs", "Diplomacy/RelationDiary.cs", "Knowledge/KnowledgeSystem.cs"];

    [GeneratedRegex(
        @"\bworld\.All<(Building|Citizen|Needs|Stock|Pile|Household|Hands|Site|Demolition|Owner|Field|Flock|SightMap)>"
        + @"|\b(Ownership\.(All<\w+>|HasPeople|Middle)|JourneySteps\.(InStores|Store|Center)|Supply\.\w+)\(world, (?!city\b)"
        + @"|\bPantry\.\w+\(world(, 0)?(\)|, (?!city\b|0\b))"
        + @"|\bStoreNews\.Look\(world, \w+, (?!city\b)"
        + @"|\bnew Territory\b|\bPlacement\.Check\((?!.*asKnown)")]
    private static partial Regex Peek();

    [GeneratedRegex(@"\bAll<City>\(\)")]
    private static partial Regex EachCity();

    [GeneratedRegex(@"//.*$")]
    private static partial Regex Comment();

    private static string SimFolder([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "../../../../src/Sim"));

    [Theory]
    [InlineData("var all = Ownership.All<Building>(world, other);")]
    [InlineData("foreach (var (entity, building) in world.All<Building>())")]
    [InlineData("return Pantry.FoodDays(world, 0, partner) < 300;")]
    [InlineData("return Pantry.FuelDays(world, other) < 300;")]
    [InlineData("var held = JourneySteps.InStores(world, payer, good);")]
    [InlineData("private readonly Territory _territory = new Territory();")]
    [InlineData("return Placement.Check(world, place, city) == Refusal.None;")]
    public void The_check_sees_a_look_through_the_fog(string line) => Assert.Matches(Peek(), line);

    [Theory]
    [InlineData("var own = Ownership.All<Needs>(world, city).Count;")]
    [InlineData("return Pantry.FoodDays(world, 0, city) < 300;")]
    [InlineData("var news = Outlook.Stores(world, city, other);")]
    public void The_check_accepts_the_own_city_and_the_one_door(string line) => Assert.DoesNotMatch(Peek(), line);

    [Fact]
    public void The_mind_of_a_computer_city_reads_another_city_only_through_the_one_door()
    {
        var bad = Mind.SelectMany(file => File.ReadLines(Path.Combine(SimFolder(), file)).Select((line, index) => (file, index, line)))
            // The messenger stands in the store and looks at it.
            .Where(item => Peek().IsMatch(Comment().Replace(item.line, "")) && !item.line.Contains("StoreNews.Look(world, city, journey.Host)", StringComparison.Ordinal))
            .Select(item => $"{item.file}:{item.index + 1}: {item.line.Trim()}");
        Assert.Empty(bad);
    }

    [Fact]
    public void Each_file_that_goes_through_all_cities_is_known_here()
    {
        var files = Directory.EnumerateFiles(SimFolder(), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && EachCity().IsMatch(File.ReadAllText(file)))
            .Select(file => Path.GetRelativePath(SimFolder(), file).Replace('\\', '/'));
        Assert.Empty(files.Except(Mind).Except(Others));
    }
}
