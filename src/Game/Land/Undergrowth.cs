using Godot;
using Terra.Sim.Terrain;

namespace Terra.Game.Land;

internal enum PlantKind
{
    Bush,
    LowBush,
    Flowers,
    Reeds,
    ThickReeds,
    TallGrass,
    Stone,
    Pebble,
    RiverStone,
}

/// <summary>The shapes of the plants, from near to far.</summary>
/// <param name="Kinds">What the eye sees of each kind.</param>
/// <param name="BushShadows">The shapes that make the shadow of a bush.</param>
internal sealed record PlantShapes(IReadOnlyDictionary<PlantKind, DetailShape[][]> Kinds, DetailShape[][] BushShadows);

/// <summary>
/// Bushes, flowers, reeds, high grass and stones. They are only for the eye: the rules do not know them. Their places
/// come from the ground, so they do not move when the player opens the same land again.
/// </summary>
internal static class Undergrowth
{
    private const float Slot = 3;
    private const int TileSlots = 21;
    private const int TilesOutside = 3;

    /// <summary>The longest distance between two places of a tile.</summary>
    public const float TileReach = Slot * TileSlots * 1.42f;

    private const float SmallEnd = 130;

    // Metres of free ground around a ford.
    private const float FordRoom = 2;
    private const float FlowersChange = 62;
    private const float BushEnd = 280;

    // From here, a simple ball makes the shadow of a bush.
    private const float BushShadowChange = 40;

    // The group of the scene with the plants that the low quality leaves out.
    private const string Rich = "rich_plants";

    private static readonly Color[] Petals =
        [new("f4ead2"), new("e8574a"), new("f2c94c"), new("b48ad6"), new("f0a6b8"), new("7f9be0")];

    /// <summary>The number of tiles on each side, with the ones outside the map.</summary>
    public static int Tiles(Relief relief) => Mathf.CeilToInt(relief.MapSize / Slot / TileSlots) + (2 * TilesOutside);

    /// <summary>The area of a tile in metres.</summary>
    public static Rect2 Area(int across, int down) => new(
        new Vector2(across - TilesOutside, down - TilesOutside) * TileSlots * Slot, Vector2.One * TileSlots * Slot);

    /// <summary>A tile covers this place. The land goes on much farther, but nothing small stands there.</summary>
    public static bool Covers(Relief relief, float x, float z) =>
        Mathf.Min(x, z) >= -TilesOutside * TileSlots * Slot && Mathf.Max(x, z) < (Tiles(relief) - TilesOutside) * TileSlots * Slot;

    /// <summary>Finds the plants of a tile. It makes no Godot object, so a thread can call it.</summary>
    public static List<(PlantKind Kind, Copy Copy)> Find(Relief relief, float[] forest, float[] cleared, int across, int down)
    {
        List<(PlantKind Kind, Copy Copy)> found = [];
        for (var i = 0; i < TileSlots * TileSlots; i++)
        {
            Look(relief, forest, ((across - TilesOutside) * TileSlots) + (i % TileSlots), ((down - TilesOutside) * TileSlots) + (i / TileSlots), found);
        }
        found.RemoveAll(item => IsCleared(relief, cleared, item.Kind, item.Copy));
        // Nobody walks through reeds, a bush or a stone on the way over the river.
        found.RemoveAll(item => relief.IsInFord(item.Copy.Place.X, item.Copy.Place.Z, FordRoom));

        var area = Area(across, down);
        found.AddRange(StonesLeft(relief, cleared).Where(stone => area.HasPoint(new(stone.Place.X, stone.Place.Z)))
            .Select(stone => (PlantKind.RiverStone, CopyOf(stone))));
        return found;
    }

    /// <summary>The stones of the river that no building and no road has cleared. Their foam asks for the same ones.</summary>
    public static IEnumerable<RiverStone> StonesLeft(Relief relief, float[] cleared) =>
        relief.Stones.Where(stone => !IsCleared(relief, cleared, PlantKind.RiverStone, CopyOf(stone)));

    /// <summary>The low quality leaves these out, so that the living bank costs nothing there.</summary>
    public static bool IsRich(PlantKind kind) => kind is PlantKind.RiverStone or PlantKind.ThickReeds;

    /// <summary>Shows or hides the rich plants of a tile that <see cref="Plant"/> made.</summary>
    public static void ShowRich(Node3D tile, bool isShown)
    {
        foreach (var plants in tile.GetChildren().OfType<Node3D>().Where(child => child.IsInGroup(Rich)))
        {
            plants.Visible = isShown;
        }
    }

    private static Copy CopyOf(RiverStone stone) => new(stone.Place, stone.Turn, Vector3.One * stone.Size, Colors.White, default);

    /// <summary>The farthest leaf of a bush from its middle, in metres. A cleared place this near can change a tile.</summary>
    public const float BushReach = 2.6f;

    // A bush is wide. Its middle can be beside a road while its leaves lie on the stones, so its sides count too. The map
    // of the cleared ground has one value for each two metres, so it can miss the last metre of a road.
    private static bool IsCleared(Relief relief, float[] cleared, PlantKind kind, Copy copy)
    {
        var reach = kind switch
        {
            PlantKind.Bush or PlantKind.LowBush => (1.15f * copy.Size.X) + 1,
            PlantKind.Stone or PlantKind.RiverStone => copy.Size.X + 1,
            _ => 0,
        };
        for (var i = 0; i < (reach > 0 ? 9 : 1); i++)
        {
            var side = i == 0 ? Vector2.Zero : Vector2.Right.Rotated(i * Mathf.Tau / 8) * reach;
            if (relief.Sample(cleared, copy.Place.X + side.X, copy.Place.Z + side.Y) > 0.4f)
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsBush(PlantKind kind) => kind is PlantKind.Bush or PlantKind.LowBush;

    /// <summary>Draws the plants of a tile.</summary>
    public static Node3D Plant(List<(PlantKind Kind, Copy Copy)> found, PlantShapes shapes, DetailWatch watch)
    {
        var node = new Node3D();
        foreach (var group in found.GroupBy(item => item.Kind))
        {
            float[] limits = group.Key switch
            {
                PlantKind.Bush or PlantKind.LowBush or PlantKind.Stone or PlantKind.RiverStone => [BushEnd],
                PlantKind.Flowers => [FlowersChange, SmallEnd],
                _ => [SmallEnd],
            };
            var details = shapes.Kinds[group.Key];
            var plants = new DetailCopies(watch, [.. group.Select(item => item.Copy)], details, limits, details[0][0].Mesh);
            if (IsRich(group.Key))
            {
                plants.AddToGroup(Rich);
            }
            node.AddChild(plants);
        }

        // All bushes throw almost the same shadow, so they share the draw calls for it.
        if (found.Where(item => IsBush(item.Kind)).Select(item => item.Copy).ToList() is { Count: > 0 } bushes)
        {
            node.AddChild(new DetailCopies(watch, bushes, shapes.BushShadows, [BushShadowChange, BushEnd], shapes.BushShadows[0][0].Mesh));
        }
        return node;
    }

    /// <summary>The shapes of each kind, from near to far. The last detail is empty: the plant went into the ground.</summary>
    public static PlantShapes Shapes(Material plants, Material changing, Material stone)
    {
        DetailShape[][] Large(Mesh mesh, Material material) => [[new(mesh, material, Shadow: GeometryInstance3D.ShadowCastingSetting.On)], []];
        DetailShape[][] Small(Mesh mesh, Material material) => [[new(mesh, material)], []];
        DetailShape[] Shadow(Mesh mesh) => [new(mesh, plants, Shadow: GeometryInstance3D.ShadowCastingSetting.ShadowsOnly)];
        Dictionary<PlantKind, DetailShape[][]> kinds = new()
        {
            [PlantKind.Bush] = Small(SmallMeshes.Bush(3), plants),
            [PlantKind.LowBush] = Small(SmallMeshes.Bush(14), plants),
            [PlantKind.Flowers] = [[new(SmallMeshes.Flowers(), plants, changing)], [new(SmallMeshes.Flowers(isFar: true), plants, changing)], []],
            [PlantKind.Reeds] = Small(SmallMeshes.Reeds(), plants),
            [PlantKind.ThickReeds] = Small(SmallMeshes.Reeds(), plants),
            [PlantKind.TallGrass] = Small(SmallMeshes.TallGrass(), plants),
            [PlantKind.Stone] = Large(SmallMeshes.Rock(5, 1, 7), stone),
            [PlantKind.RiverStone] = Large(SmallMeshes.Rock(5, 1, 7), stone),
            [PlantKind.Pebble] = Small(SmallMeshes.Rock(8, 0, 4), stone),
        };
        return new(kinds, [Shadow(SmallMeshes.Bush(3)), Shadow(SmallMeshes.BushShadow()), []]);
    }

    private static void Look(Relief relief, float[] forest, int column, int row, List<(PlantKind, Copy)> found)
    {
        float Any(int layer) => SoftNoise.Hash(column, row, layer);
        var (x, z) = ((column + Any(200)) * Slot, (row + Any(201)) * Slot);
        var (c, r) = (Mathf.RoundToInt(x / Relief.Cell), Mathf.RoundToInt(z / Relief.Cell));
        var depth = relief.DepthAt(x, z);
        var height = relief.HeightAt(x, z);
        var chance = Any(202);
        var size = 0.75f + (Any(203) * 0.6f);
        void Put(PlantKind kind, float scale, Color tint, Color petal = default) =>
            found.Add((kind, new(new(x, height, z), Any(204) * Mathf.Tau, Vector3.One * scale, tint, petal)));
        Color Green()
        {
            var value = 0.85f + (Any(205) * 0.28f);
            return new(value * (0.94f + (Any(206) * 0.2f)), value, value * 0.94f, 0.5f + (Any(207) * 0.5f));
        }
        if (depth > -0.9f)
        {
            // Reeds stand in groups along the river, not in the salt water.
            var still = SoftNoise.Smooth(x / 19, z / 19, 210) > 0.42f && height + depth > 0.12f && !relief.IsAtFord(x, z);
            if (still && depth < 0.5f)
            {
                Put(chance < 0.75f && depth < 0.45f ? PlantKind.Reeds : PlantKind.ThickReeds, size, Green());
            }
            else if (chance > 0.93f && depth < 0.3f)
            {
                Put(PlantKind.Pebble, 0.25f + (Any(208) * 0.4f), Colors.White);
            }
            return;
        }
        var ground = relief.Land.GroundAt(Mathf.RoundToInt(x * 1000), Mathf.RoundToInt(z * 1000));
        if (ground == Ground.Stone)
        {
            if (chance < 0.2f)
            {
                Put(chance < 0.07f ? PlantKind.Stone : PlantKind.Pebble, 0.35f + (Any(208) * 0.8f), Colors.White);
            }
            return;
        }
        if (ground is Ground.Sand or Ground.Sea || height < 1.6f)
        {
            if (chance < 0.03f)
            {
                Put(chance < 0.01f ? PlantKind.Stone : PlantKind.Pebble, 0.2f + (Any(208) * 0.5f), Colors.White);
            }
            else if (chance < 0.1f && height > 1)
            {
                Put(PlantKind.TallGrass, size, Green());
            }
            return;
        }
        var (steep, wood) = (1 - relief.Normal(c, r).Y, Mathf.Min(relief.Sample(forest, x, z), 1));
        var flowers = Mathf.SmoothStep(0.60f, 0.76f, SoftNoise.Rough(x / 46, z / 46, 211)) * (1 - (wood * 0.8f));
        var shrubs = 0.012f + (0.16f * Mathf.SmoothStep(0.05f, 0.35f, wood) * (1 - (0.5f * Mathf.SmoothStep(0.5f, 0.9f, wood)))) + (steep * 0.4f);
        if (chance < shrubs)
        {
            Put(Any(209) < 0.5f ? PlantKind.Bush : PlantKind.LowBush, size, Green());
        }
        else if (chance < shrubs + (flowers * 0.55f))
        {
            var tone = SoftNoise.Smooth(x / 30, z / 30, 212) + ((Any(210) - 0.5f) * 0.35f);
            Put(PlantKind.Flowers, size * 1.15f, Green(), Petals[Math.Clamp((int)(tone * Petals.Length), 0, Petals.Length - 1)]);
        }
        else if (chance > 0.74f - (0.16f * SoftNoise.Smooth(x / 22, z / 22, 213)) - (0.1f * steep))
        {
            // Half of the tufts are fresh and green, and the others are dry.
            var fresh = SoftNoise.Hash(column, row, 214) < 0.55f;
            Put(PlantKind.TallGrass, size, fresh ? Green() * new Color(0.62f, 0.84f, 0.55f) : Green());
        }
        else if (chance > 0.565f - (steep * 0.9f) && chance < 0.578f)
        {
            Put(Any(209) < 0.3f + (steep * 4) ? PlantKind.Stone : PlantKind.Pebble, 0.22f + (Any(208) * (0.5f + (steep * 7))), Colors.White);
        }
    }
}
