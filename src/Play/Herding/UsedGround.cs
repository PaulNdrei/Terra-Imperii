using System.Numerics;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Terrain;

namespace Terra.Play.Herding;

/// <summary>The ground where no sheep of the picture stands: buildings, fields, trees and water.</summary>
public sealed class UsedGround
{
    private const float CellMetres = Land.CellSize / 1000f;

    /// <summary>Half of the length of a sheep, a little shorter. The head can look over a wall.</summary>
    private const float Half = 0.4f;

    /// <summary>A sheep passes a tree at this distance from the middle of its trunk.</summary>
    private const float Trunk = 0.75f;

    private readonly HashSet<Cell> _used = [];
    private readonly Dictionary<Cell, Vector2> _trees = [];
    private (long, long, long) _seen = (-1, -1, -1);
    private Land? _land;

    /// <summary>Reads the world again when something is new.</summary>
    public void Follow(World world)
    {
        var now = (world.Revision<Building>(), world.Revision<Field>(), world.Revision<Tree>());
        if (now == _seen)
        {
            return;
        }
        _seen = now;
        _land = world.All<Land>()[0].Component;
        _used.Clear();
        foreach (var (_, building) in world.All<Building>())
        {
            if (!building.Kind.Open)
            {
                _used.UnionWith(building.Cells());
            }
        }
        foreach (var (_, field) in world.All<Field>())
        {
            _used.UnionWith(field.Cells);
        }
        _trees.Clear();
        foreach (var (tree, _) in world.All<Tree>())
        {
            var at = world.Get<Position>(tree);
            _trees[Cell.Of(at)] = new Vector2(at.X, at.Z) / 1000;
        }
    }

    /// <summary>
    /// The place itself, or a place beside the tree that stands there. The flock of the rules walks through a wood, so each
    /// sheep must go around the trunks. <paramref name="slide"/> is how far it can go around in this step, in metres.
    /// </summary>
    public Vector2 Beside(Vector2 at, float slide)
    {
        if (!_trees.TryGetValue(CellOf(at), out var tree) || Vector2.Distance(at, tree) >= Trunk)
        {
            return at;
        }
        var away = at - tree;
        away = away.Length() < 0.01f ? Vector2.UnitX : Vector2.Normalize(away);
        return tree + (Vector2.Transform(away, Matrix3x2.CreateRotation(slide / Trunk)) * Trunk);
    }

    /// <summary>A sheep can stand here, with some room around it. Before the first <see cref="Follow"/>, all land is free.</summary>
    public bool IsFree(Vector2 at) => (!_trees.TryGetValue(CellOf(at), out var tree) || Vector2.Distance(at, tree) >= Trunk) &&
        IsOpen(at.X - Half, at.Y - Half) && IsOpen(at.X + Half, at.Y - Half) && IsOpen(at.X - Half, at.Y + Half) && IsOpen(at.X + Half, at.Y + Half);

    /// <summary>The place itself is on free ground, but perhaps something is near.</summary>
    public bool IsOpen(float x, float z)
    {
        var cell = CellOf(new(x, z));
        return _land is not { } land || (cell.C >= 0 && cell.R >= 0 && cell.C < land.Columns && cell.R < land.Rows
            && !_used.Contains(cell) && land.GroundAt(cell.Center.X, cell.Center.Z) is not (Ground.River or Ground.Sea));
    }

    private static Cell CellOf(Vector2 at) => new((int)MathF.Floor(at.X / CellMetres), (int)MathF.Floor(at.Y / CellMetres));
}
