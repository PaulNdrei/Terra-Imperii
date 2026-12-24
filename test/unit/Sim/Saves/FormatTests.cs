using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Saves;
using Xunit;

namespace Terra.Sim.Tests.Saves;

// The files of each format in this folder. Two of them are saves: a small town, and one thing of each kind of record. They
// open for ever, and nobody writes them again. The third one is the list of the names. It grows with each new name while
// its format is the newest one.
public sealed class FormatTests
{
    // Before this one, each new name had its own format. So the save with one thing of each kind has all names.
    private const int FirstWithNames = 16;

    // The rows of tables, and what a system works with inside one tick. No city has them, so they can change with no step.
    // Add a new record here only when it never comes into a world. The old files have some of these names, so none goes away.
    private static readonly string[] NeverSaved =
    [
        "Terra.Sim.Buildings.BuildingKind", "Terra.Sim.Buildings.Recipe", "Terra.Sim.Citizens.Skill", "Terra.Sim.Combat.Attack",
        "Terra.Sim.Combat.FightSystem+Body", "Terra.Sim.Combat.Weapon", "Terra.Sim.Core.Entity", "Terra.Sim.Diplomacy.Forecast",
        "Terra.Sim.Goods.GoodKind", "Terra.Sim.Homes.HomeKind",
    ];

    private static bool IsLocal => Environment.GetEnvironmentVariable("CI") is null;

    private static NameList[] Rules => NameList.Of(SavedWorld.Of(SaveFile.Payload(OneOfEach())));

    // All names of a format, as a save that the steps can change.
    private static SavedWorld Names(int format)
    {
        if (format >= FirstWithNames)
        {
            return NameList.ToSave(NameList.Read(File.ReadAllLines(Place($"format-{format}-names.txt"))));
        }
        return Kinds(format);
    }

    // One thing of each kind, as the format wrote it.
    private static SavedWorld Kinds(int format)
    {
        using var stream = new MemoryStream(Save($"format-{format}-kinds", format, OneOfEach));
        SaveFile.ReadHeader(stream);
        var saved = SavedWorld.Of(SaveFile.Part(stream, (int)stream.Length));
        saved.Stores.RemoveAll(store => NeverSaved.Contains(store.Things[0].Kind.Name));
        saved.Kinds.RemoveAll(kind => NeverSaved.Contains(kind.Name));
        return saved;
    }

    // A step sees all names of the format before it. So it finds there each name that it wants, or the name is wrong.
    [Fact]
    public void Each_step_leads_from_the_names_of_an_old_format_to_the_ones_of_the_rules()
    {
        var rules = Rules;
        for (var format = 1; format < SaveSteps.Newest; format++)
        {
            var saved = Names(format);
            SaveSteps.All[format - 1](saved);
            Assert.True(saved.Unknown.Count == 0, $"The step to format {format + 1} wants a name that format {format} does not have: {string.Join(", ", saved.Unknown)}");
            foreach (var step in SaveSteps.All.Skip(format))
            {
                step(saved);
            }
            Assert.Equal([], NameList.Problems(NameList.Of(saved), rules));
            Opens(saved);
        }
    }

    // The save with one thing of each kind is older than some names. The list is not, so its sample shows a wrong value of
    // a step, and a form that changed.
    [Fact]
    public void A_sample_of_the_list_opens_only_with_the_right_forms_and_values()
    {
        const string Kind = "Terra.Sim.Core.WorkDone";
        var all = NameList.WithForms(Rules);
        Assert.Equal(all.Count(kind => !kind.IsEnum && !DataShape.Find(kind.Kind).IsValueType), Opens(NameList.ToSave(all)));

        Assert.ThrowsAny<Exception>(() => Opens(NameList.ToSave([new(Kind, false, ["Amount Text"])])));
        var saved = NameList.ToSave([new(Kind, false, [])]);
        saved.AddField(Kind, "Amount", _ => 5L);
        Assert.Equal(1, Opens(saved));
        saved = NameList.ToSave([new(Kind, false, [])]);
        saved.AddField(Kind, "Amount", _ => "five");
        Assert.ThrowsAny<Exception>(() => Opens(saved));
    }

    // A new record, building or good needs no step, but the list must have it. Else nobody finds a later change of it.
    [Fact]
    public void The_newest_list_has_the_names_of_the_rules()
    {
        var rules = NameList.WithForms(Rules);
        Assert.Equal([], rules.Select(kind => kind.Kind).Intersect(NeverSaved));
        var lines = NameList.Write(rules);
        var file = Kept($"format-{SaveSteps.Newest}-names.txt", SaveSteps.Newest, path => File.WriteAllLines(path, lines));
        var old = File.ReadAllLines(file);
        var problems = NameList.Problems(NameList.Read(old), rules);
        Assert.True(problems.Length == 0, $"""
            Some saves do not open any more. Add a step to SaveSteps, and run the tests again.
            When a name was only in your branch, it needs no step. Take the list of main, and run the tests again.
            When a record is only a row of a table, add it to {nameof(NeverSaved)}.
            {string.Join("\n", problems)}
            """);
        if (!old.SequenceEqual(lines))
        {
            Assert.True(IsLocal, $"{file} does not have all names. Run the tests on your computer, and commit the file.");
            File.WriteAllLines(file, lines);
        }
    }

    [Fact]
    public void The_saves_of_all_formats_still_open()
    {
        for (var format = 1; format <= SaveSteps.Newest; format++)
        {
            var kinds = Kinds(format);
            foreach (var step in SaveSteps.All.Skip(format - 1))
            {
                step(kinds);
            }
            Assert.True(kinds.Build([]).Stores.Count() > 20);
            var world = SaveFile.Read(Save($"format-{format}-town", format, () =>
            {
                var town = SaveTests.Town();
                town.Run(300);
                return town.World;
            }), GameRules.Systems());
            Assert.Equal(9, world.All<Citizens.Citizen>().Count);
            for (var i = 0; i < 2_000; i++)
            {
                world.Tick();
            }
            Assert.Contains(world.All<Building>(), item => item.Component.Type == BuildingType.WoodCamp && !world.Has<Site>(item.Entity));
        }
    }

    // The list of an older game, and what the rules cannot open in it.
    [Theory]
    [InlineData("enum Good/  Bread/  Wood/record Stock/  Held Amounts Good/  Size Number")]
    [InlineData("enum Good/  Bread")] // A new good and a new record.
    [InlineData("record Stock/  Held Amounts Good/  Lost Text/  Size Number")]
    [InlineData("enum Good/  Bread/  Timber", "Good has no Timber.")]
    [InlineData("record Pile/  Size Number", "The rules have no Pile.")]
    [InlineData("record Good/  Bread", "The rules have no Good.")]
    [InlineData("record Stock/  Held Amounts Good", "Stock has the new field Size Number.")]
    [InlineData("record Stock/  Held Amounts Good/  Size Text", "Stock has the new field Size Number.")]
    public void Only_a_new_field_or_another_name_or_form_is_a_problem(string old, params string[] problems)
    {
        string[] rules = ["enum Good", "  Bread", "  Wood", "record Stock", "  Held Amounts Good", "  Size Number"];
        Assert.Equal(rules, NameList.Write(NameList.Read(rules)));
        Assert.Equal(problems, NameList.Problems(NameList.Read(old.Split('/')), NameList.Read(rules)));
    }

    // It gives the number of the kinds that the world has. A struct is always a part of a record.
    private static int Opens(SavedWorld saved)
    {
        saved.Stores.RemoveAll(store => DataShape.Find(store.Things[0].Kind.Name).IsValueType);
        return saved.Build([]).Stores.Count();
    }

    private static byte[] Save(string name, int format, Func<World> make) =>
        File.ReadAllBytes(Kept($"{name}.terra", format, path => File.WriteAllBytes(path, SaveTests.Written(make()))));

    private static string Kept(string name, int format, Action<string> make)
    {
        var file = Place(name);
        if (!File.Exists(file))
        {
            Assert.True(format == SaveSteps.Newest && IsLocal, $"{file} is missing.");
            make(file);
        }
        return file;
    }

    private static string Place(string name) => Path.Combine(SaveTests.Here(), name);

    private static World OneOfEach()
    {
        var (world, number) = (new World(1, []), 0);
        foreach (var type in SaveTests.Records.Where(type => type.IsClass && !NeverSaved.Contains(type.FullName)))
        {
            SaveTests.Put(world, Samples.Of(type, ref number));
        }
        return world;
    }
}
