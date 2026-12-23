using Terra.Sim.Core;
using Xunit;

namespace Terra.Sim.Tests;

public sealed class WorldTests
{
    private sealed record Carried(int Logs);

    private sealed class Drift : ISystem
    {
        public void Tick(World world)
        {
            foreach (var (entity, position) in world.All<Position>())
            {
                world.Set(entity, position with { X = position.X + world.Random.Next(1000) });
            }
        }
    }

    private static World Drifting(ulong seed)
    {
        var world = new World(seed, [new Drift()]);
        for (var i = 0; i < 20; i++)
        {
            world.Set(world.Create(), new Position(i * 1000, 0));
        }
        return world;
    }

    private static ulong HashAfter(ulong seed, int ticks)
    {
        var world = Drifting(seed);
        for (var i = 0; i < ticks; i++)
        {
            world.Tick();
        }
        return world.StateHash();
    }

    [Fact]
    public void The_same_seed_gives_the_same_world() => Assert.Equal(HashAfter(7, 50), HashAfter(7, 50));

    [Fact]
    public void Another_seed_gives_another_world() => Assert.NotEqual(HashAfter(7, 50), HashAfter(8, 50));

    [Fact]
    public void The_hash_has_a_fixed_value_on_every_system() => Assert.Equal(8541099586369341456UL, HashAfter(7, 50));

    [Fact]
    public void The_world_of_the_screen_becomes_each_copy_of_the_world_of_the_rules()
    {
        var (rules, screen) = (Drifting(7), new World(1, []));
        rules.Tick();
        screen.Become(rules.Copy([]));
        var shown = screen.All<Position>();
        Assert.Equal(rules.StateHash(), screen.StateHash());
        Assert.Equal(rules.Revision<Position>(), screen.Revision<Position>());
        rules.Tick();
        Assert.Same(shown, screen.All<Position>());
        Assert.NotEqual(rules.StateHash(), screen.StateHash());
    }

    [Fact]
    public void A_copy_and_its_source_change_apart()
    {
        var world = new World(1, []);
        var (first, second) = (world.Create(), world.Create());
        world.Set(first, new Position(1, 1));
        world.Set(second, new Position(2, 2));
        var copy = world.Copy([]);
        var other = world.Copy([]);
        world.Set(first, new Position(9, 9));
        copy.Destroy(first);
        copy.Set(copy.Create(), new Position(3, 3));
        Assert.Equal([new(9, 9), new(2, 2)], world.All<Position>().Select(item => item.Component));
        Assert.Equal([new(2, 2), new(3, 3)], copy.All<Position>().Select(item => item.Component));
        Assert.Equal([new(1, 1), new(2, 2)], other.All<Position>().Select(item => item.Component));
    }

    [Fact]
    public void Two_worlds_with_many_entities_change_apart_at_each_end_of_the_list()
    {
        const int many = 10_000;
        var world = new World(1, []);
        for (var i = 1; i <= many; i++)
        {
            world.Set(world.Create(), new Carried(i));
        }
        var before = world.StateHash();
        var copy = world.Copy([]);
        // The middle becomes empty, and one entity far away comes back.
        for (var i = 101; i <= many - 100; i++)
        {
            copy.Remove<Carried>(new(i));
        }
        copy.Set(new(5_000), new Carried(-1));
        world.Set(new(1), world.Get<Carried>(new(1)) with { });
        Assert.Equal(before, world.StateHash());
        Assert.Equal(many, world.All<Carried>().Count);
        Assert.Equal([.. Enumerable.Range(1, 100), 5_000, .. Enumerable.Range(many - 99, 100)], copy.All<Carried>().Select(item => item.Entity.Id));
        Assert.Equal(-1, copy.Get<Carried>(new(5_000)).Logs);
        Assert.False(copy.Has<Carried>(new(-1)) || copy.Has<Carried>(new(int.MaxValue)));
    }

    [Fact]
    public void Worlds_that_copy_each_other_hold_the_same_as_simple_lists()
    {
        // Few numbers near the edges of the parts of a store, so that the parts often become empty.
        int[] ids = [1, 2, 63, 64, 127, 128, 4_095, 4_096, 4_097, 8_191, 8_192, 300_000];
        var random = new SimRandom(5);
        var worlds = new List<(World World, SortedDictionary<int, int> List)> { (new(1, []), []) };
        for (var i = 0; i < 20_000; i++)
        {
            var (world, list) = worlds[random.Next(worlds.Count)];
            var id = ids[random.Next(ids.Length)];
            switch (random.Next(5))
            {
                case 0:
                    if (worlds.Count == 5)
                    {
                        worlds.RemoveAt(random.Next(5));
                    }
                    worlds.Add((world.Copy([]), new(list)));
                    break;
                case 1 or 2:
                    world.Remove<Carried>(new(id));
                    list.Remove(id);
                    break;
                default:
                    world.Set(new(id), new Carried(i));
                    list[id] = i;
                    break;
            }
            Assert.Equal(list.TryGetValue(id, out var logs) ? logs : null, world.TryGet<Carried>(new(id), out var carried) ? carried.Logs : (int?)null);
            Assert.Equal(list.Select(item => (item.Key, item.Value)), world.All<Carried>().Select(item => (item.Entity.Id, item.Component.Logs)));
        }
    }

    [Fact]
    public void The_place_of_a_destroyed_entity_goes_away()
    {
        var world = new World(1, []);
        world.Set(new(1), new Carried(1));
        var far = new Entity(5_000);
        long Bytes()
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            world.Set(far, new Carried(2));
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }
        Bytes();
        // The first change after a copy makes own parts, and they must know how many things they hold.
        world.Copy([]);
        Bytes();
        world.Remove<Carried>(far);
        // Both parts on the way to it are new, so the old ones are gone.
        Assert.InRange(Bytes(), 1_000, 2_000);
        Assert.InRange(Bytes(), 0, 100);
    }

    [Fact]
    public void A_change_after_a_copy_does_not_pay_for_the_entities_that_stay()
    {
        var world = new World(1, []);
        for (var i = 0; i < 20_000; i++)
        {
            world.Set(world.Create(), new Position(i, 0));
        }
        var screen = world.Copy([]);
        var moved = new Position(1, 1);
        var before = GC.GetAllocatedBytesForCurrentThread();
        world.Set(new(10_000), moved);
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 10_000);
        Assert.NotEqual(moved, screen.Get<Position>(new(10_000)));
    }

    [Fact]
    public void An_entity_has_only_the_components_that_it_was_given()
    {
        var world = new World(1, []);
        var entity = world.Create();
        world.Set(entity, new Position(1, 2));
        Assert.Equal(new Position(1, 2), world.Get<Position>(entity));
        Assert.False(world.TryGet<Carried>(entity, out _));
    }

    [Fact]
    public void A_destroyed_entity_loses_its_components_and_its_number_is_not_used_again()
    {
        var world = new World(1, []);
        var first = world.Create();
        world.Set(first, new Position(1, 2));
        world.Destroy(first);
        Assert.Empty(world.All<Position>());
        Assert.NotEqual(first, world.Create());
    }

    [Fact]
    public void A_system_can_destroy_an_entity_while_it_reads_the_list()
    {
        var world = Drifting(1);
        foreach (var (entity, _) in world.All<Position>())
        {
            world.Destroy(entity);
        }
        Assert.Empty(world.All<Position>());
    }

    [Fact]
    public void The_revision_of_a_component_rises_when_one_is_set_or_destroyed_and_is_not_part_of_the_hash()
    {
        var world = new World(1, []);
        var entity = world.Create();
        var before = world.Revision<Position>();
        world.Set(entity, new Position(1, 2));
        var set = world.Revision<Position>();
        Assert.True(set > before);
        var hash = world.StateHash();
        world.Set(entity, new Position(1, 2));
        Assert.Equal(hash, world.StateHash());
        var again = world.Revision<Position>();
        Assert.True(again > set);
        world.Destroy(entity);
        Assert.True(world.Revision<Position>() > again);
        Assert.Equal(0, world.Revision<Carried>());
    }

    [Fact]
    public void A_removed_component_is_gone_and_the_other_components_stay()
    {
        var world = new World(1, []);
        var entity = world.Create();
        world.Set(entity, new Position(1, 2));
        world.Set(entity, new Carried(3));
        world.Remove<Carried>(entity);
        Assert.False(world.Has<Carried>(entity));
        Assert.True(world.Has<Position>(entity));
    }

    [Fact]
    public void A_list_keeps_the_number_order_when_an_old_entity_gets_a_component_late()
    {
        var world = new World(1, []);
        var entities = Enumerable.Range(0, 30).Select(_ => world.Create()).ToArray();
        foreach (var entity in entities.Reverse())
        {
            world.Set(entity, new Carried(entity.Id));
        }
        Assert.Equal(entities.Select(entity => (entity, new Carried(entity.Id))), world.All<Carried>());
    }

    [Fact]
    public void A_copy_goes_on_in_the_same_way_and_does_not_change_the_first_world()
    {
        var world = Drifting(3);
        world.Tick();
        var copy = world.Copy([new Drift()]);
        var before = world.StateHash();
        Assert.Equal(before, copy.StateHash());
        copy.Tick();
        Assert.Equal(before, world.StateHash());
        world.Tick();
        Assert.Equal(world.StateHash(), copy.StateHash());
    }
}
