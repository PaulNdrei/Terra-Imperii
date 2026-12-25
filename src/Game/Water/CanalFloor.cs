using Godot;
using Terra.Game.Land;
using Terra.Play.Water;
using Terra.Sim.Terrain;

namespace Terra.Game.Water;

/// <summary>The ground below feet and wheels where canals are: the bed of a ditch, or the bridge over it.</summary>
internal sealed record CanalFloor(ChannelShape Shape, HashSet<Cell> Bridges)
{
    /// <summary>The clock of the canals. A new cell sinks, and its water comes later.</summary>
    public Func<float> Now { get; init; } = () => float.MaxValue;

    /// <summary>The height below a foot.</summary>
    public float At(float x, float z, float ground) => IsBridge(x, z) ? ground : (float)(Shape.FloorAt(x, z, ground, Now()) ?? ground);

    /// <summary>The height of the water that the player sees around a foot, or null outside a canal. A dry one has it far below.</summary>
    public float? WaterAt(float x, float z) => IsBridge(x, z) || Shape.At(x, z) is not { Side: < ChannelShape.Edge } ? null
        : (float?)Shape.WaterAt(x, z, Now()) ?? float.MinValue;

    /// <summary>
    /// The heights below a cart. It rolls only on the land and on bridges, and both are as high as the ground. But a wheel
    /// can hang a little over the edge, and then the bed of the ditch beside it must not count.
    /// </summary>
    /// <param name="middle">The middle between the wheels.</param>
    /// <param name="ground">The height of the land at a place.</param>
    public Func<float, float, float> BelowWheels(Vector2 middle, Func<float, float, float> ground) =>
        Shape.Has(CellAt(middle.X, middle.Y)) && !IsBridge(middle.X, middle.Y) ? (x, z) => At(x, z, ground(x, z)) : ground;

    public bool IsBridge(float x, float z) => Bridges.Contains(CellAt(x, z));

    private static Cell CellAt(float x, float z) => new(Mathf.FloorToInt(x / Relief.Cell), Mathf.FloorToInt(z / Relief.Cell));
}
