using Godot;
using Terra.Play.Maps;

namespace Terra.Game.Land;

/// <summary>
/// Large stones that stand in the river on both sides of each ford, with small waves around them. They show the way
/// over the river from far. They are only for the eye, so each one stands where the rules let nobody walk.
/// </summary>
internal sealed partial class FordStones : Node3D
{
    private const float FromFord = 9;

    // The deepest place for a stone. It stands on the bed.
    private const float MostDepth = 1.15f;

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
                float Any(int layer) => SoftNoise.Hash((number * 40) + (side * 20) + i, (int)ford.Middle.X, layer);

                // Some stones touch, then comes a wide hole. One is large and its neighbor is small. So it looks like the
                // work of the river, and not like a fence.
                for (var across = (Any(239) * 3) - ford.Reach + 0.8f; across < ford.Reach - 0.4f; across += Any(244) < 0.45f ? 0.9f + Any(240) : 2.6f + (Any(240) * 3.4f))
                {
                    i++;
                    if (Stand(relief, ford, across, side, [Any(241), Any(242), Any(243), Any(245)]) is { } stone && stones.TrueForAll(other => Room(other, stone) > 0))
                    {
                        stones.Add(stone);
                    }
                }
            }
        }
        return stones;
    }

    // Two stones may touch, but one never stands in the other one.
    private static float Room(Copy one, Copy other) =>
        new Vector2(one.Place.X - other.Place.X, one.Place.Z - other.Place.Z).Length() - ((one.Size.X + other.Size.X) * 0.5f);

    // The first place beside the ford where nobody walks and where the bed is not too deep. Then the stone goes on up or
    // down the river, in most cases a little and sometimes far.
    private static Copy? Stand(Relief relief, Ford ford, float across, int side, ReadOnlySpan<float> any)
    {
        Copy? found = null;
        var more = any[0] * any[0] * 5;
        for (var along = ford.Along - 1; along < ford.Along + FromFord && more >= 0; along += 0.25f)
        {
            var at = ford.At(across, side * along);
            var depth = relief.WaterAt(at.X, at.Y);
            if (depth is >= 0.05f and <= MostDepth)
            {
                var tall = (depth + 0.05f + (any[1] * any[1] * 0.6f)) / (Top + Foot);
                var wide = Mathf.Max(tall, 0.35f + (any[1] * 0.35f)) * (0.85f + (any[2] * 0.5f));
                var size = new Vector3(wide * (1 + (any[3] * 0.35f)), tall, wide);
                if (IsFree(relief, at, size.X * Side))
                {
                    var tint = 0.92f + (any[3] * 0.14f);
                    found = new(new(at.X, relief.HeightAt(at.X, at.Y) + (tall * Foot), at.Y), any[3] * Mathf.Tau, size, new(tint, tint * 0.985f, tint * 0.95f));
                }
            }
            more -= found is null ? 0 : 0.25f;
        }
        return found;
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
