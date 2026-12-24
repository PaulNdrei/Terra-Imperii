using Godot;
using Terra.Sim.Forests;
using Tree = Terra.Sim.Terrain.Tree;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Land;

/// <summary>
/// Draws the stumps, and the young trees that take their places. Both change so slowly that nobody sees a step. A young
/// tree has the shapes of a tree, so nothing changes when it is grown.
/// </summary>
internal sealed partial class Regrowth(SimWorld world, ForestView forest, DetailWatch watch, Material material) : Node3D
{
    private const float StumpLimit = 130;

    // The rules run ten times in a second. A young tree grows less than a millimetre in this time.
    private const int TicksBetweenLooks = 5;

    // The wood is gone in the last part of its time: it goes into the ground.
    private const float Rots = 0.8f;
    private const float Deep = 0.9f;

    private static readonly Color Old = new(0.60f, 0.62f, 0.60f);

    private readonly Dictionary<TreeShape, DetailShape[][]> _stumpShapes = [];
    private readonly Dictionary<TreeShape, Group> _stumps = [];
    private readonly Dictionary<TreeShape, Group> _young = [];
    private (long, long, long) _seen;

    public Regrowth()
        : this(null!, null!, null!, null!)
    {
    }

    public override void _Ready()
    {
        // Now, and not at the last blow, because the work would stop the picture for a moment.
        foreach (var shape in Enum.GetValues<TreeShape>())
        {
            _stumpShapes[shape] = [[new(StumpMeshes.Stump(shape), material, Shadow: GeometryInstance3D.ShadowCastingSetting.On)], []];
        }
    }

    public override void _Process(double delta)
    {
        var now = (world.Revision<Stump>(), world.Revision<Sapling>(), world.Now / TicksBetweenLooks);
        if (now == _seen)
        {
            return;
        }
        _seen = now;
        var time = world.Now;
        Show(
            _stumps,
            world.All<Stump>().Where(item => item.Component.Stands(time)).Select(item =>
                (PlantedTrees.Of(world, item.Entity, new Tree(item.Component.Kind, item.Component.SizePermille, item.Component.Turn)), (time - item.Component.Since) / (float)Stump.Lasts)),
            StumpOf,
            (shape, copies, old) => [MakeStumps(shape, copies, old)]);
        Show(
            _young,
            world.All<Sapling>().Select(item =>
                (PlantedTrees.Of(world, item.Entity, new Tree(item.Component.Kind, item.Component.SizePermille, item.Component.Turn)), item.Component.Grown(time) / 1000f)),
            YoungOf,
            forest.Copies);
    }

    private void Show(
        Dictionary<TreeShape, Group> groups,
        IEnumerable<(PlantedTree Tree, float Age)> things,
        Func<Copy, float, Copy> look,
        Func<TreeShape, IReadOnlyList<Copy>, DetailCopies[]?, DetailCopies[]> make)
    {
        var now = things.ToLookup(thing => thing.Tree.Shape);
        foreach (var shape in groups.Keys.Union(now.Select(group => group.Key)).ToList())
        {
            var some = now[shape].ToArray();
            var known = groups.GetValueOrDefault(shape);
            Copy[] full = [.. some.Select(thing => forest.CopyOf(thing.Tree))];
            if (known is null || !known.Ids.SequenceEqual(some.Select(thing => thing.Tree.Id)))
            {
                foreach (var part in known?.Parts ?? [])
                {
                    part.QueueFree();
                }
                groups.Remove(shape);
                if (some.Length == 0)
                {
                    continue;
                }

                // The full size gives the room that the copies need later.
                groups[shape] = known = new([.. some.Select(thing => thing.Tree.Id)], make(shape, full, known?.Parts));
                Array.ForEach(known.Parts, part => AddChild(part));
            }
            for (var i = 0; i < some.Length; i++)
            {
                var copy = look(full[i], some[i].Age);
                foreach (var part in known.Parts)
                {
                    part.Change(i, copy);
                }
            }
        }
    }

    // The rain makes the fresh wood gray.
    private static Copy StumpOf(Copy tree, float age)
    {
        var gone = Mathf.SmoothStep(Rots, 1, age);
        return tree with
        {
            Place = tree.Place + (Vector3.Down * gone * Deep * tree.Size.Y),
            Tint = new Color(1, 1, 1, tree.Tint.A).Lerp(Old with { A = tree.Tint.A }, Mathf.SmoothStep(0.02f, 0.6f, age)),
        };
    }

    // A young tree grows fast at first, and it is thinner than an old one.
    private static Copy YoungOf(Copy tree, float age)
    {
        var high = Mathf.Pow(age, 0.7f);
        var wide = high * Mathf.Lerp(0.8f, 1, age);
        return tree with { Size = new Vector3(tree.Size.X * wide, tree.Size.Y * high, tree.Size.Z * wide) };
    }

    private DetailCopies MakeStumps(TreeShape shape, IReadOnlyList<Copy> copies, DetailCopies[]? old)
    {
        var details = _stumpShapes[shape];
        var made = new DetailCopies(watch, copies, details, [StumpLimit], details[0][0].Mesh);
        if (old is not null)
        {
            made.Keep(old[0]);
        }
        return made;
    }

    private sealed record Group(int[] Ids, DetailCopies[] Parts);
}
