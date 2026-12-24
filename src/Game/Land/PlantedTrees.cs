using Godot;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Tree = Terra.Sim.Terrain.Tree;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Land;

/// <summary>The look of a tree. The rules know only two kinds, so the shape changes nothing in play.</summary>
internal enum TreeShape
{
    Oak,
    Ash,
    Olive,
    Fir,
    StonePine,
    Cypress,
}

/// <summary>One tree to draw. Lengths are metres and the turn is in radians.</summary>
internal readonly record struct PlantedTree(int Id, float X, float Z, TreeShape Shape, float Size, float Turn)
{
    /// <summary>Some trees are a little taller than others.</summary>
    public float Stretch => 0.9f + (SoftNoise.Hash(Mathf.FloorToInt(X * 5), Mathf.FloorToInt(Z * 5), 141) * 0.22f);

    /// <summary>The height where a bird can sit, over the ground.</summary>
    public float Top => Size * Stretch * Shape switch
    {
        TreeShape.Oak => 8.2f,
        TreeShape.Ash => 8.6f,
        TreeShape.Olive => 5.0f,
        TreeShape.StonePine => 9.2f,
        _ => 9.3f,
    };

    /// <summary>The middle and the radius of the trunk at a height over the ground. A trunk is never quite straight.</summary>
    public (Vector2 Middle, float Radius) TrunkAt(float height)
    {
        var (aside, radius) = TreeMeshes.TrunkAt(Shape, height / (Size * Stretch));
        var way = new Vector3(aside.X, 0, aside.Y).Rotated(Vector3.Up, Turn);
        return (new Vector2(X, Z) + (new Vector2(way.X, way.Z) * Size), radius * Size);
    }
}

/// <summary>The list of the trees to draw: the trees of the rules, and the woods outside the map.</summary>
internal static class PlantedTrees
{
    private const float Slot = 5.5f;
    private const float Outside = 330;

    public static List<PlantedTree> OfWorld(SimWorld world)
    {
        List<PlantedTree> trees = [];
        foreach (var (entity, tree) in world.All<Tree>())
        {
            trees.Add(Of(world, entity, tree));
        }
        return trees;
    }

    /// <summary>The look of a tree at the place of this entity. A stump keeps the look of its tree.</summary>
    public static PlantedTree Of(SimWorld world, Entity entity, Tree tree)
    {
        var place = world.Get<Position>(entity);
        var (x, z) = (place.X / 1000f, place.Z / 1000f);
        return new(entity.Id, x, z, ShapeOf(tree.Kind, x, z), tree.SizePermille / 1000f, Mathf.DegToRad(tree.Turn));
    }

    /// <summary>Woods past the edge of the map. They are only a view, so nobody can cut them.</summary>
    public static List<PlantedTree> OfCountry(Relief relief)
    {
        List<PlantedTree> trees = [];
        var last = Mathf.CeilToInt((relief.MapSize + Outside) / Slot);
        for (var row = Mathf.FloorToInt(-Outside / Slot); row < last; row++)
        {
            for (var column = Mathf.FloorToInt(-Outside / Slot); column < last; column++)
            {
                var x = (column + (SoftNoise.Hash(column, row, 70) * 0.8f)) * Slot;
                var z = (row + (SoftNoise.Hash(column, row, 71) * 0.8f)) * Slot;
                if (x > 0 && z > 0 && x < relief.MapSize && z < relief.MapSize)
                {
                    continue;
                }
                var wood = Mathf.SmoothStep(0.5f, 0.66f, SoftNoise.Rough(x / 105, z / 105, 72));
                if (SoftNoise.Hash(column, row, 73) > (wood * 0.85f) + 0.012f)
                {
                    continue;
                }
                var height = relief.HeightAt(x, z);
                if (height < 2.2f || relief.DepthAt(x, z) > -0.5f)
                {
                    continue;
                }
                var kind = height > 22 ? TreeKind.Pine : TreeKind.Broadleaf;
                var size = 0.8f + (SoftNoise.Hash(column, row, 74) * 0.45f);
                trees.Add(new(-1 - trees.Count, x, z, ShapeOf(kind, x, z), size, SoftNoise.Hash(column, row, 75) * Mathf.Tau));
            }
        }
        return trees;
    }

    // Trees of one shape stand together, as in a real wood, with some others between them.
    private static TreeShape ShapeOf(TreeKind kind, float x, float z)
    {
        var (column, row) = (Mathf.FloorToInt(x * 7), Mathf.FloorToInt(z * 7));
        var group = SoftNoise.Smooth(x / 48, z / 48, 80) + ((SoftNoise.Hash(column, row, 81) - 0.5f) * 0.5f);
        var odd = SoftNoise.Hash(column, row, 82);
        if (kind == TreeKind.Pine)
        {
            return group > 0.62f ? TreeShape.StonePine : odd > 0.93f ? TreeShape.Cypress : TreeShape.Fir;
        }
        return odd > 0.955f ? TreeShape.Cypress : group < 0.36f ? TreeShape.Olive : group < 0.62f ? TreeShape.Oak : TreeShape.Ash;
    }
}
