using Godot;
using Terra.Play.Maps;

namespace Terra.Game.Land;

/// <summary>
/// Large stones that stand in the river along both sides of each ford, with small waves around them. They show the way
/// over the river from far. They are only for the eye, so each one stands where the rules let nobody walk.
/// </summary>
internal sealed partial class FordStones : Node3D
{
    private const float Between = 1.5f;
    private const float FromFord = 4.5f;

    // A stone shows this much over the water, and it stands on the bed.
    private const float Shown = 0.12f;
    private const float MostDepth = 0.95f;

    // The parts of the size of the shape: from its middle to its top, to its foot and to its side.
    private const float Top = 0.60f;
    private const float Foot = 0.50f;
    private const float Side = 0.78f;

    public FordStones(Relief relief, Material material)
    {
        var stones = Find(relief);
        if (stones.Count == 0)
        {
            return;
        }
        for (var shape = 0; shape < 2; shape++)
        {
            var copies = stones.Where((_, i) => i % 2 == shape).ToList();
            if (copies.Count > 0)
            {
                AddChild(Scatter.Make(SmallMeshes.Rock(21 + shape, 2, 9), material, copies, GeometryInstance3D.ShadowCastingSetting.On));
            }
        }
        var rings = new WaterRings(stones.Count);
        AddChild(rings);
        for (var i = 0; i < stones.Count; i++)
        {
            var (at, size) = (stones[i].Place, stones[i].Size.X);
            var surface = relief.HeightAt(at.X, at.Z) + relief.WaterAt(at.X, at.Z);
            rings.Put(i, new(at.X, surface, at.Z), Down(relief, at), size * 0.66f, 0.75f, -0.8f, i);
        }
        rings.Send(stones.Count);
    }

    /// <summary>The same land always has the same stones.</summary>
    internal static List<Copy> Find(Relief relief)
    {
        List<Copy> stones = [];
        for (var number = 0; number < relief.Fords.Count; number++)
        {
            var ford = relief.Fords[number];
            foreach (var side in (ReadOnlySpan<int>)[-1, 1])
            {
                var i = 0;
                for (var across = -ford.Reach + 0.8f; across < ford.Reach - 0.4f; across += Between)
                {
                    float Any(int layer) => SoftNoise.Hash((number * 40) + (side * 20) + i, (int)ford.Middle.X, layer);
                    i++;

                    // A row with holes and with stones of each size looks like the work of the river, and not like a wall.
                    if (Any(244) > 0.24f && Stand(relief, ford, across + ((Any(240) - 0.5f) * 0.9f), side, Any(241), Any(242)) is { } stone)
                    {
                        stones.Add(stone);
                    }
                }
            }
        }
        return stones;
    }

    // The first place beside the ford where nobody walks and where the bed is not too deep.
    private static Copy? Stand(Relief relief, Ford ford, float across, int side, float any, float turn)
    {
        for (var along = ford.Along - 1; along < ford.Along + FromFord; along += 0.25f)
        {
            var at = ford.At(across, side * (along + (any * 2.2f)));
            var depth = relief.WaterAt(at.X, at.Y);
            if (depth is < 0.05f or > MostDepth)
            {
                continue;
            }
            var tall = (depth + Shown + (turn * turn * 0.4f)) / (Top + Foot);
            var size = new Vector3(Mathf.Max(tall, 0.55f) * (1.05f + (any * 0.35f)), tall, Mathf.Max(tall, 0.55f));
            if (IsFree(relief, at, size.X * Side))
            {
                var tint = 0.92f + (turn * 0.14f);
                return new(new(at.X, relief.HeightAt(at.X, at.Y) + (tall * Foot), at.Y), turn * Mathf.Tau, size, new(tint, tint * 0.985f, tint * 0.95f));
            }
        }
        return null;
    }

    /// <summary>No person can walk through a circle.</summary>
    private static bool IsFree(Relief relief, System.Numerics.Vector2 at, float radius)
    {
        for (var i = 0; i < 17; i++)
        {
            var side = i == 0 ? Vector2.Zero : Vector2.Right.Rotated(i * Mathf.Tau / 16) * radius;
            if (relief.Land.StepCost(Mathf.FloorToInt((at.X + side.X) / Relief.Cell), Mathf.FloorToInt((at.Y + side.Y) / Relief.Cell)) > 0)
            {
                return false;
            }
        }
        return true;
    }

    // The way of the water: to the lower side of the river.
    private static Vector2 Down(Relief relief, Vector3 at)
    {
        var ford = relief.Fords.MinBy(ford => (ford.Middle - new System.Numerics.Vector2(at.X, at.Z)).LengthSquared());
        float Level(float along) => ford.At(0, along) is var place ? relief.HeightAt(place.X, place.Y) + relief.WaterAt(place.X, place.Y) : 0;
        return new Vector2(ford.River.X, ford.River.Y) * (Level(9) <= Level(-9) ? 1 : -1);
    }
}
