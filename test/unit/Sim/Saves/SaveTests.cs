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
        "ActionSystem.ways", "CostMap.*", "FlowField.*", "PlanSystem._trees", "PlanSystem.ways", "TreeMap._seen", "TreeMap._trees", "TreeMap._world",
        "Ways._changes", "Ways._cleanedAt", "Ways._fields", "Ways._map", "Ways._seen", "Ways._world",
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

    // Each format has two files here, and they open for ever: a small town, and one thing of each kind of record. When
    // this test fails after a change of a component, add a step to SaveSteps. The next run then writes the files of the new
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
