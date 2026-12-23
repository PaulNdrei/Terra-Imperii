using Godot;
using Terra.Sim.Terrain;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Land;

/// <summary>
/// Bushes, flowers, reeds, high grass and stones. They are only for the eye: the rules do not know them. Their places
/// come from the ground, so they do not move when the player opens the same land again.
/// </summary>
internal static class Undergrowth
{
    private const float Slot = 3;
    private const int TileSlots = 21;
    private const float SmallEnd = 130;
    private const float BushEnd = 280;

    private static readonly Color[] Petals =
        [new("f4ead2"), new("e8574a"), new("f2c94c"), new("b48ad6"), new("f0a6b8"), new("7f9be0")];

    private enum Kind
    {
        Bush,
        LowBush,
        Flowers,
        Reeds,
        TallGrass,
        Stone,
        Pebble,
    }

    public static void Build(Node3D parent, Relief relief, LandTextures textures, Material plants, Material stone)
    {
        var meshes = new Dictionary<Kind, Mesh>
        {
            [Kind.Bush] = SmallMeshes.Bush(3),
            [Kind.LowBush] = SmallMeshes.Bush(14),
            [Kind.Flowers] = SmallMeshes.Flowers(),
            [Kind.Reeds] = SmallMeshes.Reeds(),
            [Kind.TallGrass] = SmallMeshes.TallGrass(),
            [Kind.Stone] = SmallMeshes.Rock(5, 1, 7),
            [Kind.Pebble] = SmallMeshes.Rock(8, 0, 4),
        };
        var slots = Mathf.CeilToInt(relief.MapSize / Slot);
        var margin = TileSlots * 3;
        for (var row = -margin; row < slots + margin; row += TileSlots)
        {
            for (var column = -margin; column < slots + margin; column += TileSlots)
            {
                List<(Kind Kind, Copy Copy)> found = [];
                for (var i = 0; i < TileSlots * TileSlots; i++)
                {
                    Look(relief, textures.Forest, column + (i % TileSlots), row + (i / TileSlots), found);
                }
                foreach (var group in found.GroupBy(item => item.Kind))
                {
                    var isStone = group.Key is Kind.Stone or Kind.Pebble;
                    var end = group.Key is Kind.Bush or Kind.LowBush or Kind.Stone ? BushEnd : SmallEnd;
                    parent.AddChild(Scatter.Make(
                        meshes[group.Key], isStone ? stone : plants, [.. group.Select(item => item.Copy)], 0, end, end == BushEnd));
                }
            }
        }
    }

    /// <summary>The large rocks of the rules, each with smaller ones at its foot.</summary>
    public static void BuildOutcrops(Node3D parent, SimWorld world, Relief relief, Material stone)
    {
        var rocks = new List<Copy>[3];
        for (var i = 0; i < rocks.Length; i++)
        {
            rocks[i] = [];
        }
        foreach (var (entity, outcrop) in world.All<StoneOutcrop>())
        {
            var place = world.Get<Terra.Sim.Core.Position>(entity);
            var (x, z, size) = (place.X / 1000f, place.Z / 1000f, outcrop.SizePermille / 1000f);
            for (var i = 0; i < 6; i++)
            {
                float Any(int layer) => SoftNoise.Hash(entity.Id, i, layer);
                var (away, turn) = (i == 0 ? 0 : (2.2f + (Any(190) * 2.6f)) * size, Any(191) * Mathf.Tau);
                var (atX, atZ) = (x + (Mathf.Cos(turn) * away), z + (Mathf.Sin(turn) * away));
                var scale = size * (i == 0 ? 3.3f : 0.45f + (Any(192) * Any(192) * 1.9f));
                var shape = new Vector3(scale * (0.9f + (Any(193) * 0.4f)), scale * (0.75f + (Any(194) * 0.5f)), scale);
                var tint = 0.9f + (Any(195) * 0.16f);
                rocks[(entity.Id + i) % rocks.Length].Add(new(
                    new(atX, relief.HeightAt(atX, atZ) + (scale * 0.18f), atZ),
                    Mathf.DegToRad(outcrop.Turn) + (i * 1.3f),
                    shape,
                    new(tint, tint * 0.985f, tint * 0.96f)));
            }
        }
        for (var i = 0; i < rocks.Length; i++)
        {
            parent.AddChild(Scatter.Make(SmallMeshes.Rock(21 + i, 2, 9), stone, rocks[i], 0, 0, true));
        }
    }

    private static void Look(Relief relief, float[] forest, int column, int row, List<(Kind, Copy)> found)
    {
        float Any(int layer) => SoftNoise.Hash(column, row, layer);
        var (x, z) = ((column + Any(200)) * Slot, (row + Any(201)) * Slot);
        var (c, r) = (Mathf.RoundToInt(x / Relief.Cell), Mathf.RoundToInt(z / Relief.Cell));
        var depth = relief.DepthAt(x, z);
        var height = relief.HeightAt(x, z);
        var chance = Any(202);
        var size = 0.75f + (Any(203) * 0.6f);
        void Put(Kind kind, float scale, Color tint) =>
            found.Add((kind, new(new(x, height, z), Any(204) * Mathf.Tau, Vector3.One * scale, tint)));
        Color Green()
        {
            var value = 0.85f + (Any(205) * 0.28f);
            return new(value * (0.94f + (Any(206) * 0.2f)), value, value * 0.94f, 0.5f + (Any(207) * 0.5f));
        }
        if (depth > -0.9f)
        {
            // Reeds stand in groups along the river, not in the salt water.
            var still = SoftNoise.Smooth(x / 19, z / 19, 210) > 0.42f && height + depth > 0.12f;
            if (still && depth < 0.45f && chance < 0.75f)
            {
                Put(Kind.Reeds, size, Green());
            }
            else if (chance > 0.93f && depth < 0.3f)
            {
                Put(Kind.Pebble, 0.25f + (Any(208) * 0.4f), Colors.White);
            }
            return;
        }
        var ground = relief.Land.GroundAt(Mathf.RoundToInt(x * 1000), Mathf.RoundToInt(z * 1000));
        if (ground == Ground.Stone)
        {
            if (chance < 0.2f)
            {
                Put(chance < 0.07f ? Kind.Stone : Kind.Pebble, 0.35f + (Any(208) * 0.8f), Colors.White);
            }
            return;
        }
        if (ground is Ground.Sand or Ground.Sea || height < 1.6f)
        {
            if (chance < 0.03f)
            {
                Put(chance < 0.01f ? Kind.Stone : Kind.Pebble, 0.2f + (Any(208) * 0.5f), Colors.White);
            }
            else if (chance < 0.1f && height > 1)
            {
                Put(Kind.TallGrass, size, Green());
            }
            return;
        }
        var (steep, wood) = (1 - relief.Normal(c, r).Y, WoodAt(relief, forest, c, r));
        var flowers = Mathf.SmoothStep(0.60f, 0.76f, SoftNoise.Rough(x / 46, z / 46, 211)) * (1 - (wood * 0.8f));
        var shrubs = 0.012f + (0.16f * Mathf.SmoothStep(0.05f, 0.35f, wood) * (1 - (0.5f * Mathf.SmoothStep(0.5f, 0.9f, wood)))) + (steep * 0.4f);
        if (chance < shrubs)
        {
            Put(Any(209) < 0.5f ? Kind.Bush : Kind.LowBush, size, Green());
        }
        else if (chance < shrubs + (flowers * 0.55f))
        {
            var tone = SoftNoise.Smooth(x / 30, z / 30, 212) + ((Any(210) - 0.5f) * 0.35f);
            Put(Kind.Flowers, size * 1.15f, Petals[Math.Clamp((int)(tone * Petals.Length), 0, Petals.Length - 1)]);
        }
        else if (chance > 0.74f - (0.16f * SoftNoise.Smooth(x / 22, z / 22, 213)) - (0.1f * steep))
        {
            // Half of the tufts are fresh and green, and the others are dry.
            var fresh = SoftNoise.Hash(column, row, 214) < 0.55f;
            Put(Kind.TallGrass, size, fresh ? Green() * new Color(0.62f, 0.84f, 0.55f) : Green());
        }
        else if (chance > 0.565f - (steep * 0.9f) && chance < 0.578f)
        {
            Put(Any(209) < 0.3f + (steep * 4) ? Kind.Stone : Kind.Pebble, 0.22f + (Any(208) * (0.5f + (steep * 7))), Colors.White);
        }
    }

    private static float WoodAt(Relief relief, float[] forest, int column, int row)
    {
        var (c, r) = (Math.Clamp(column + Relief.Border, 0, relief.Size - 1), Math.Clamp(row + Relief.Border, 0, relief.Size - 1));
        return Mathf.Min(forest[(r * relief.Size) + c], 1);
    }
}
