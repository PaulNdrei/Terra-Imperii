using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Saves;

public sealed partial class SaveTests
{
    private static readonly SaveHeader Header = new() { City = 77, Version = "1.2.3", SavedAt = 1_800_000_000, Played = 754, People = 14 };

    // What the systems remember between two ticks. All of it is a cache: a loaded game starts without it and goes on in
    // the same way. Something that the rules need after a load must be a component, not a new line here.
    private static readonly string[] Caches =
    [
        "ActionSystem._territory", "ActionSystem.ways", "Blocks.*", "CostMap.*", "DiplomacySystem._territory", "FlowField.*",
        "HomeSystem._springs", "MapSystem.ways", "MayorSystem._territory", "MayorSystem._woods", "MigrationSystem.ways",
        "NoticeSystem._territory", "NoticeSystem._woods", "PlanSystem._springs", "PlanSystem._territory", "PlanSystem._trees", "PlanSystem.ways",
        "Springs._banks", "Springs._nearest", "Springs._seen", "Springs._wells", "Springs._world", "Springs.ways",
        "Territory.*",
        "TreeMap._seen", "TreeMap._trees", "TreeMap._world", "WaySystem.ways",
        "Ways._blocks", "Ways._changes", "Ways._cleanedAt", "Ways._fields", "Ways._fresh", "Ways._map", "Ways._pages", "Ways._seen", "Ways._spare", "Ways._told", "Ways._world",
        "Woods._trees", "Woods.ways",
    ];

    [GeneratedRegex(@"\b(?:All|Get|TryGet|Has|Remove|Set|Revision)<([\w.]+)>\(")]
    private static partial Regex Use();

    private static Assembly Rules => typeof(World).Assembly;

    // The records of the save itself are not a part of a world.
    private static Type[] Records =>
        [.. Rules.GetTypes().Where(type => type.GetMethod("<Clone>$") != null && !type.IsAbstract && type.Namespace != typeof(SaveFile).Namespace)];

    public static TheoryData<string> RecordNames => [.. Records.Select(type => type.FullName!)];

    private static byte[] Written(World world) => SaveFile.Write(world, Header, [1, 2, 3]);

    private static World Again(World world) => SaveFile.Read(Written(world), GameRules.Systems());

    private static SmallTown Town()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 28, 28, 0, (Good.Wood, 40), (Good.Stone, 20), (Good.Tool, 8));
        town.Farm(20, 34, 20);
        for (var i = 0; i < 20; i++)
        {
            town.Tree(40 + (i % 5), 40 + (i / 5));
        }
        for (var i = 0; i < 9; i++)
        {
            town.Person(26 + i, 36);
        }
        OrderSystem.Give(town.World, new PlaceBuilding(BuildingType.WoodCamp, 34, 40, 0));
        OrderSystem.Give(town.World, new PlaceRoad(new(Enumerable.Range(32, 6).Select(r => new Cell(31, r)))), 50);
        OrderSystem.Give(town.World, new PlaceBuilding(BuildingType.Hut, 40, 28, 1), 900);
        return town;
    }

    [Fact]
    public void A_loaded_game_is_the_same_and_stays_the_same()
    {
        var town = Town();
        town.Run(700);
        var loaded = Again(town.World);
        Assert.Equal(town.World.StateHash(), loaded.StateHash());
        for (var i = 0; i < 2_000; i++)
        {
            town.World.Tick();
            loaded.Tick();
        }
        Assert.Equal(town.World.StateHash(), loaded.StateHash());
        Assert.Contains(loaded.All<Building>(), item => item.Component.Type == BuildingType.Hut);
    }

    // Hunger, sleep, families, wells and wood camps: each has a cache or a memory that a load can lose.
    [Fact]
    public void A_village_that_lives_goes_on_in_the_same_way_after_each_load()
    {
        var world = NewGame.Create(12, GameRules.Systems());
        var start = Cell.Of(world.All<Land>()[0].Component.Start);
        List<World> loaded = [];
        for (var tick = 0; tick < 6_000; tick++)
        {
            if (tick is 500 or 2_500 or 4_800)
            {
                var order = new PlaceBuilding(tick == 500 ? BuildingType.WoodCamp : BuildingType.Hut, start.C - 14 + (tick / 250), start.R + 9, 0);
                foreach (var each in loaded.Prepend(world))
                {
                    OrderSystem.Give(each, order);
                }
                if (tick > 500)
                {
                    loaded.Add(Again(world));
                }
            }
            world.Tick();
            loaded.ForEach(other => other.Tick());
        }
        Assert.All(loaded, other => Assert.Equal(world.StateHash(), other.StateHash()));
        Assert.True(world.All<Building>().Count > 6);
    }

    [Fact]
    public void A_new_game_with_its_real_land_comes_back()
    {
        var world = NewGame.Create(3, []);
        Assert.Equal(world.StateHash(), Again(world).StateHash());
    }

    [Theory]
    [MemberData(nameof(RecordNames))]
    public void The_save_keeps_each_field_of_each_record(string name)
    {
        // Each number is different, so a lost or exchanged field changes the bytes of the second save.
        var number = 0;
        var sample = Samples.Of(Rules.GetType(name)!, ref number);
        var world = new World(1, []);
        Put(world, sample);
        var loaded = Again(world);
        Assert.Equal(Samples.Text(sample), Samples.Text(loaded.Stores.Single().Items().Single().Component));
        Assert.Equal(Written(world), Written(loaded));
    }

    [Fact]
    public void Each_component_of_the_rules_is_a_record()
    {
        var known = Records.Select(type => type.Name).ToHashSet();
        var used = Directory.EnumerateFiles(Path.Combine(Here(), "../../../../src/Sim"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .SelectMany(file => Use().Matches(File.ReadAllText(file)).Select(match => match.Groups[1].Value.Split('.')[^1]))
            .Where(name => name != "T").Distinct().ToArray();
        Assert.True(used.Length > 10);
        Assert.Equal([], used.Where(name => !known.Contains(name)));
    }

    [Fact]
    public void A_system_keeps_nothing_that_the_save_does_not_have()
    {
        List<string> found = [];
        HashSet<Type> seen = [];
        void Look(Type type)
        {
            if (type.IsArray || type.IsGenericType)
            {
                foreach (var part in type.IsArray ? [type.GetElementType()!] : type.GetGenericArguments())
                {
                    Look(part);
                }
                return;
            }
            if (type.Assembly != Rules || type.IsValueType || type == typeof(World) || Records.Contains(type) || !seen.Add(type))
            {
                return;
            }
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                var name = $"{type.Name}.{field.Name.Trim('<', '>').Split('>')[0]}";
                found.Add(Caches.Contains($"{type.Name}.*") ? $"{type.Name}.*" : name);
                Look(field.FieldType);
            }
        }
        foreach (var system in Rules.GetTypes().Where(type => type.IsClass && typeof(ISystem).IsAssignableFrom(type)))
        {
            Look(system);
        }
        Assert.Equal(Caches.Order(StringComparer.Ordinal), found.Distinct().Order(StringComparer.Ordinal));

        // The world itself, and what is common to all worlds of the program.
        Assert.Equal(
            ["<Now>k__BackingField", "<Random>k__BackingField", "<systems>P", "_nextId", "_stores"],
            typeof(World).GetFields(BindingFlags.Instance | BindingFlags.NonPublic).Select(field => field.Name).Order(StringComparer.Ordinal));
        Assert.Equal(["s_kinds"], Rules.GetTypes()
            .Where(type => type.Namespace?.StartsWith("Terra.", StringComparison.Ordinal) == true && !type.Name.Contains('<')) // The coverage tool adds a class.
            .SelectMany(type => type.GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly))
            .Where(field => !field.IsInitOnly && !field.IsLiteral).Select(field => field.Name));
    }

    [Fact]
    public void The_header_and_the_picture_open_without_the_world()
    {
        using var stream = new MemoryStream(Written(Town().World));
        var (header, picture) = SaveFile.ReadHeader(stream);
        Assert.Equal(Header with { Format = SaveSteps.Newest }, header);
        Assert.Equal([1, 2, 3], picture);
    }

    // The computer clock and the numbers of a header come from outside. None of them may stop the start menu.
    [Theory]
    [InlineData(long.MaxValue, -5)]
    [InlineData(long.MinValue, int.MaxValue)]
    public void A_strange_header_still_gives_numbers_that_the_menu_can_show(long number, int small)
    {
        var strange = Header with { SavedAt = number, Played = number, Number = number, People = small, Speed = small, Version = null!, View = null!, Hints = null! };
        var (header, _) = SaveFile.ReadHeader(new MemoryStream(SaveFile.Pack(strange with { Format = 1 }, [], [])));
        Assert.InRange(header.SavedAt, 0, SaveHeader.Latest);
        Assert.InRange(DateTimeOffset.FromUnixTimeSeconds(header.SavedAt).Year, 1970, 6000);
        Assert.InRange(header.Played, 0, SaveHeader.Latest);
        Assert.InRange(header.Number, 0, SaveHeader.Latest);
        Assert.InRange(header.People, 0, int.MaxValue);
        Assert.InRange(header.Speed, 0, 4);
        Assert.Equal(("", "", ""), (header.Version, header.View, header.Hints));
        Assert.Throws<SaveException>(() => SaveFile.ReadHeader(new MemoryStream(SaveFile.Pack(strange, [], []))));
        Assert.Throws<SaveException>(() => SaveFile.ReadHeader(new MemoryStream(SaveFile.Pack(null!, [], []))));
    }

    [Fact]
    public void Another_header_leaves_the_city_as_it_is()
    {
        var world = new SmallTown(8).World;
        var file = SaveFile.WithHeader(Written(world), header => header with { Number = 12 });
        Assert.Equal(12, SaveFile.ReadHeader(new MemoryStream(file)).Header.Number);
        Assert.Equal(world.StateHash(), SaveFile.Read(file, []).StateHash());
    }

    [Fact]
    public void A_changed_byte_or_a_missing_end_is_damage_and_nothing_else()
    {
        var file = Written(new SmallTown(8).World);
        for (var at = 0; at < file.Length; at += Math.Max(1, file.Length / 97))
        {
            var bad = (byte[])file.Clone();
            bad[at] ^= 0x55;
            Assert.Throws<SaveException>(() => SaveFile.Read(bad, []));
            Assert.Equal(SaveProblem.Damaged, Assert.Throws<SaveException>(() => SaveFile.Read(file[..at], [])).Problem);
        }
        Assert.Equal(SaveProblem.Damaged, Assert.Throws<SaveException>(() => SaveFile.ReadHeader(new MemoryStream([]))).Problem);
    }

    [Fact]
    public void A_file_of_a_newer_game_is_not_damage()
    {
        // The newer game can write a world that this one does not understand. Only the header must stay readable.
        var file = SaveFile.Pack(Header with { Format = SaveSteps.Newest + 1 }, [], [9, 9, 9]);
        Assert.Equal(SaveProblem.Newer, Assert.Throws<SaveException>(() => SaveFile.Read(file, [])).Problem);
    }

    [Fact]
    public void A_step_can_add_a_field_and_give_a_kind_or_a_field_another_name()
    {
        var world = new World(1, []);
        world.Set(world.Create(), new Position(3, 4));
        var saved = SavedWorld.Of(SaveFile.Payload(world));
        saved.RenameField("Terra.Sim.Core.Position", "X", "Old");
        saved.AddField("Terra.Sim.Core.Position", "X", thing => (long)thing["Old"]! * 2);
        Assert.Equal(new Position(6, 4), saved.Build([]).All<Position>().Single().Component);

        saved = SavedWorld.Of(SaveFile.Payload(world));
        saved.RenameField("Terra.Sim.Core.Position", "X", "Amount");
        saved.RenameKind("Terra.Sim.Core.Position", "Terra.Sim.Core.WorkDone");
        Assert.Equal(new WorkDone(3), saved.Build([]).All<WorkDone>().Single().Component);

        saved = SavedWorld.Of(SaveFile.Payload(world));
        saved.Drop("Terra.Sim.Core.Position");
        Assert.Empty(saved.Build([]).All<Position>());
    }

    [Fact]
    public void A_step_can_give_a_value_of_an_enum_another_name()
    {
        var world = new World(1, []);
        world.Set(world.Create(), new Building(BuildingType.Mill, 3, 4, 0));
        world.Set(world.Create(), new Stock(Amounts.Of((Good.Wood, 5), (Good.Stone, 2))));
        var saved = SavedWorld.Of(SaveFile.Payload(world));
        saved.RenameValue(typeof(BuildingType).FullName!, "Mill", "Bakery");
        saved.RenameValue(typeof(Good).FullName!, "Wood", "Tool");
        var built = saved.Build([]);
        Assert.Equal(BuildingType.Bakery, built.All<Building>().Single().Component.Type);
        Assert.Equal(Amounts.Of((Good.Tool, 5), (Good.Stone, 2)), built.All<Stock>().Single().Component.Held);
        Assert.Empty(saved.Unknown);

        // A name that the rules do not have is an error, and never a wrong building.
        saved.RenameValue(typeof(BuildingType).FullName!, "Bakery", "Oven");
        Assert.Throws<InvalidDataException>(() => saved.Build([]));
    }

    [Fact]
    public void A_wrong_name_in_a_step_is_never_silent()
    {
        var world = new World(1, []);
        world.Set(world.Create(), new Building(BuildingType.Mill, 3, 4, 0));
        var saved = SavedWorld.Of(SaveFile.Payload(world));
        Assert.Throws<InvalidDataException>(() => saved.RenameField(typeof(BuildingType).FullName!, "Mill", "Bakery"));
        Assert.Throws<InvalidDataException>(() => saved.RenameValue(typeof(Building).FullName!, "Type", "Kind"));
        Assert.Throws<InvalidDataException>(() => saved.RenameValue(typeof(BuildingType).FullName!, "Mil", "Bakery"));
        saved.RenameKind("Terra.Sim.Nothing", "Other");
        Assert.Equal(["Terra.Sim.Nothing"], saved.Unknown);
    }

    // Each name that a save can have: the records with their fields, and the enums with all their values.
    private static string[] Names(SavedWorld saved, bool hasForms) =>
    [
        .. saved.Kinds.SelectMany(kind => kind.Fields.Select((field, i) => $"{kind.Name}.{field}{(hasForms && !kind.IsEnum ? $" {kind.Forms[i]}" : "")}").Append(kind.Name))
            .Distinct().Order(StringComparer.Ordinal),
    ];

    private static SavedWorld Opened(byte[] file, int format)
    {
        using var stream = new MemoryStream(file);
        SaveFile.ReadHeader(stream);
        var saved = SavedWorld.Of(SaveFile.Part(stream, file.Length));
        foreach (var step in SaveSteps.All.Skip(format - 1))
        {
            step(saved);
        }
        return saved;
    }

    // An old save has any of the names, not only the ones that a test uses. And an old game must see that a new save is
    // newer. So the names of the rules are exactly the ones of the newest format.
    [Fact]
    public void Each_name_of_the_rules_is_in_the_newest_format_and_each_old_name_still_has_a_meaning()
    {
        var now = SavedWorld.Of(SaveFile.Payload(OneOfEach()));
        for (var format = 1; format <= SaveSteps.Newest; format++)
        {
            var saved = Opened(Kept($"format-{format}-kinds", format, OneOfEach), format);
            Assert.Equal([], saved.Unknown);
            var isNewest = format == SaveSteps.Newest;
            var names = Names(now, isNewest);
            Assert.True(!isNewest || Names(saved, true).SequenceEqual(names), $"""
                The rules have other names than format {format}. Add a step to SaveSteps (an empty one for a new component or a new value), and run the tests again.
                Only in the save: {string.Join(", ", Names(saved, isNewest).Except(names))}
                Only in the rules: {string.Join(", ", names.Except(Names(saved, isNewest)))}
                """);

            // A field can go away without a step. A record or a value of an enum cannot.
            Assert.Equal([], saved.Kinds.Select(kind => kind.Name).Except(now.Kinds.Select(kind => kind.Name)));
            Assert.Equal([], saved.Kinds.Where(kind => kind.IsEnum).SelectMany(kind => kind.Fields.Select(value => $"{kind.Name}.{value}")).Except(names));
        }
    }

    // Format 7 had one field for each trade, and format 8 has one list.
    [Fact]
    public void A_person_of_an_old_save_keeps_the_practice()
    {
        var saved = Opened(Kept("format-7-town", 7, OneOfEach), 7);
        var practice = saved.Build([]).All<Citizens.Skills>().Select(item => item.Component).ToArray();
        Assert.Equal(9, practice.Length);
        Assert.Contains(practice, skills => skills.Practice(Citizens.Skill.Farming) > 0);
        Assert.Equal(Citizens.Skills.None.After(Citizens.Skill.Baking, 5), Citizens.Skills.None.After(Citizens.Skill.Baking, 2).After(Citizens.Skill.Baking, 3));
        Assert.NotEqual(Citizens.Skills.None, Citizens.Skills.None.After(Citizens.Skill.Baking, 1));
    }

    // Each format has two files here, and they open for ever: a small town, and one thing of each kind of record. When
    // a test fails after a change of a component, add a step to SaveSteps. The next run then writes the files of the new
    // format, and you commit them. Never write an old file again.
    [Fact]
    public void The_saves_of_all_formats_still_open()
    {
        for (var format = 1; format <= SaveSteps.Newest; format++)
        {
            var kinds = SaveFile.Read(Kept($"format-{format}-kinds", format, OneOfEach), []);
            Assert.True(kinds.Stores.Count() > 20);
            var world = SaveFile.Read(Kept($"format-{format}-town", format, () =>
            {
                var town = Town();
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

    private static byte[] Kept(string name, int format, Func<World> make)
    {
        var file = Path.Combine(Here(), $"{name}.terra");
        if (!File.Exists(file))
        {
            Assert.True(format == SaveSteps.Newest && Environment.GetEnvironmentVariable("CI") is null, $"{file} is missing.");
            File.WriteAllBytes(file, Written(make()));
        }
        return File.ReadAllBytes(file);
    }

    private static World OneOfEach()
    {
        var (world, number) = (new World(1, []), 0);
        foreach (var type in Records.Where(type => type.IsClass))
        {
            Put(world, Samples.Of(type, ref number));
        }
        return world;
    }

    private static void Put(World world, object component) =>
        typeof(World).GetMethod(nameof(World.Set))!.MakeGenericMethod(component.GetType()).Invoke(world, [world.Create(), component]);

    private static string Here([CallerFilePath] string here = "") => Path.GetDirectoryName(here)!;
}
