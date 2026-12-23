using Godot;

namespace Terra.Game.Land;

/// <summary>
/// The shapes of the trees, from code. Detail 0 is for trees next to the camera, and 3 is for far away.
/// The balls of leaves stay at the same places, so a tree keeps its shape when its detail changes.
/// </summary>
internal static class TreeMeshes
{
    public const int Details = 4;

    private static readonly Color Bark = new("6b4a34", 0);
    private static readonly Color BarkLight = new("94704f", 0);
    private static readonly Color PineBark = new("84523a", 0);

    public static ArrayMesh Make(TreeShape shape, int detail)
    {
        var sculpt = new Sculpt();
        switch (shape)
        {
            case TreeShape.Oak:
                Trunk(sculpt, detail, 3.4f, 0.42f, Bark, [new(1.5f, 4.6f, 0.5f), new(-1.3f, 4.8f, -0.6f), new(0.1f, 5.0f, -1.4f)]);
                Crown(sculpt, detail, 11, new("37561f"), new("7aa045"), 0.16f,
                    [(new(0, 5.6f, 0), 2.3f), (new(1.7f, 4.9f, 0.6f), 1.7f), (new(-1.6f, 5.1f, 0.7f), 1.75f), (new(0.3f, 5.0f, -1.8f), 1.65f), (new(-0.3f, 4.7f, 1.9f), 1.45f), (new(0.5f, 7.0f, 0.2f), 1.6f)]);
                break;
            case TreeShape.Ash:
                Trunk(sculpt, detail, 3.2f, 0.32f, BarkLight, [new(0.7f, 5.0f, 0.4f), new(-0.6f, 5.6f, -0.3f)]);
                Crown(sculpt, detail, 23, new("456a2a"), new("93b552"), 0.15f,
                    [(new(0, 4.6f, 0), 1.75f), (new(0.7f, 5.9f, 0.3f), 1.6f), (new(-0.7f, 6.4f, -0.2f), 1.5f), (new(0.1f, 7.7f, 0.1f), 1.3f), (new(-0.4f, 5.0f, 1.0f), 1.25f)]);
                break;
            case TreeShape.Olive:
                Trunk(sculpt, detail, 1.9f, 0.40f, BarkLight, [new(1.1f, 2.9f, 0.4f), new(-1.0f, 3.0f, -0.4f), new(0.1f, 3.0f, 0.9f)]);
                Crown(sculpt, detail, 37, new("4d6440"), new("a9b880"), 0.2f,
                    [(new(0.2f, 3.9f, 0), 1.5f), (new(1.4f, 3.3f, 0.5f), 1.2f), (new(-1.3f, 3.5f, -0.4f), 1.3f), (new(0.1f, 3.3f, 1.3f), 1.1f), (new(0.2f, 3.4f, -1.3f), 1.05f)]);
                break;
            case TreeShape.Fir:
                Fir(sculpt, detail);
                break;
            case TreeShape.StonePine:
                Trunk(sculpt, detail, 6.4f, 0.36f, PineBark, [new(1.7f, 7.3f, 0.6f), new(-1.6f, 7.4f, 0.3f), new(0.1f, 7.3f, -1.6f)]);
                Crown(sculpt, detail, 53, new("2f5230"), new("6f9a45"), 0.14f,
                    [(new(0, 8.2f, 0), 2.1f), (new(1.9f, 7.8f, 0.7f), 1.7f), (new(-1.8f, 7.9f, 0.5f), 1.75f), (new(0.2f, 7.8f, -1.9f), 1.65f), (new(-0.1f, 7.7f, 1.9f), 1.5f)], 0.62f);
                break;
            default:
                Cypress(sculpt, detail);
                break;
        }
        return sculpt.Build();
    }

    private static void Trunk(Sculpt sculpt, int detail, float height, float radius, Color color, Vector3[] branches)
    {
        var dark = color.Darkened(0.25f);
        var sides = detail == 0 ? 8 : detail == 1 ? 6 : detail == 2 ? 4 : 3;
        var bend = new Vector3(radius * 0.5f, height * 0.5f, radius * 0.4f);
        if (detail == 3)
        {
            sculpt.Tube(new(0, -0.4f, 0), new(0, height + 0.8f, 0), radius, radius * 0.6f, sides, dark, dark);
            return;
        }
        sculpt.Tube(new(0, -0.5f, 0), new(bend.X * 0.4f, 0.55f, bend.Z * 0.4f), radius * 1.9f, radius, sides, dark, color);
        sculpt.Tube(new(bend.X * 0.36f, 0.3f, bend.Z * 0.36f), bend + new Vector3(0, 0.05f, 0), radius * 1.03f, radius * 0.8f, sides, color, color);
        sculpt.Tube(bend - new Vector3(0, 0.3f, 0), new(0, height, 0), radius * 0.84f, radius * 0.65f, sides, color, dark, 0.1f);
        foreach (var end in detail <= 1 ? branches : [])
        {
            sculpt.Tube(new(0, height - 0.5f, 0), end, radius * 0.5f, radius * 0.2f, 5, color, dark, 0.2f);
        }
    }

    private static void Crown(
        Sculpt sculpt, int detail, int seed, Color shade, Color light, float bumps, (Vector3 Center, float Radius)[] balls, float flat = 1)
    {
        shade.A = light.A = 1;
        var low = balls.Min(ball => ball.Center.Y - (ball.Radius * flat));
        var high = balls.Max(ball => ball.Center.Y + (ball.Radius * flat));
        var middle = balls.Aggregate(Vector3.Zero, (sum, ball) => sum + ball.Center) / balls.Length;
        middle.Y = Mathf.Lerp(low, high, 0.3f);
        var used = detail == 3 ? Few(balls, flat) : balls;
        for (var i = 0; i < used.Length; i++)
        {
            var own = i;
            (Color, Vector3, float) Paint(Vector3 point, Vector3 normal)
            {
                // The top is light and the lower and inner parts are dark, as if the leaves hide the sky.
                var rise = (point.Y - low) / (high - low);
                var glow = Mathf.Clamp((rise * 0.62f) + (normal.Y * 0.30f) + 0.12f, 0, 1);
                var round = (normal * 0.55f) + ((point - middle).Normalized() * 0.6f);
                return (shade.Lerp(light, glow), round, 0.25f + (rise * 0.75f));
            }
            bool Hidden(Vector3 point)
            {
                for (var j = 0; j < used.Length; j++)
                {
                    if (j != own && ((point - used[j].Center) / new Vector3(1, flat, 1)).Length() < used[j].Radius * 0.86f)
                    {
                        return true;
                    }
                }
                return false;
            }
            var radius = used[i].Radius * (detail <= 1 ? 1 : 1.07f);
            sculpt.Lump(used[i].Center, new(radius, radius * flat, radius), detail <= 1 ? 1 : 0, bumps, seed + i, Paint, Hidden);
        }
        if (detail <= 1)
        {
            Leaves(sculpt, seed, shade, light, balls, flat, middle, detail);
        }
    }

    // Far away, one ball keeps the outline.
    private static (Vector3 Center, float Radius)[] Few((Vector3 Center, float Radius)[] balls, float flat)
    {
        var low = balls.Min(ball => ball.Center.Y - (ball.Radius * flat));
        var high = balls.Max(ball => ball.Center.Y + (ball.Radius * flat));
        var wide = balls.Max(ball => new Vector2(ball.Center.X, ball.Center.Z).Length() + ball.Radius);
        return [(new(0, (low + high) / 2, 0), Mathf.Min(wide, (high - low) * 0.56f / flat))];
    }

    // Small groups of leaves stick out of the crown, so its outline is not a set of balls.
    private static void Leaves(Sculpt sculpt, int seed, Color shade, Color light, (Vector3 Center, float Radius)[] balls, float flat, Vector3 middle, int detail)
    {
        var (count, size) = detail == 0 ? (150, 0.2f) : (46, 0.32f);
        for (var i = 0; i < balls.Length * count; i++)
        {
            var (center, radius) = balls[i % balls.Length];
            var turn = SoftNoise.Hash(i, seed, 110) * Mathf.Tau;
            var up = (SoftNoise.Hash(i, seed, 111) * 1.75f) - 0.75f;
            var side = Mathf.Sqrt(Mathf.Max(0, 1 - (up * up)));
            var way = new Vector3(Mathf.Cos(turn) * side, up, Mathf.Sin(turn) * side);
            var root = center + (way * new Vector3(1, flat, 1) * radius * (0.85f + (SoftNoise.Hash(i, seed, 114) * 0.11f)));
            if (balls.Any(ball => ball.Center != center && ((root - ball.Center) / new Vector3(1, flat, 1)).Length() < ball.Radius * 0.95f))
            {
                continue;
            }
            var across = way.Cross(new Vector3(0.3f, 1, 0.2f)).Normalized().Rotated(way, SoftNoise.Hash(i, seed, 112) * 3);
            var length = size * (1 + (SoftNoise.Hash(i, seed, 113) * 0.8f));
            var normal = (way * 0.5f) + ((root - middle).Normalized() * 0.6f);
            var color = shade.Lerp(light, Mathf.Clamp(0.5f + (up * 0.5f), 0.1f, 1)).Lightened(0.06f);
            var left = sculpt.Add(root - (across * length * 0.5f), normal, color, 0.8f);
            var right = sculpt.Add(root + (across * length * 0.5f), normal, color, 0.8f);
            var tip = sculpt.Add(root + (way * length * 0.6f) + (across.Cross(way) * length * 0.5f), normal, color.Lightened(0.08f), 1);
            sculpt.Face(left, right, tip);
        }
    }

    private static void Fir(Sculpt sculpt, int detail)
    {
        var (shade, light) = (new Color("23452f"), new Color("5f8b4a"));
        sculpt.Tube(new(0, -0.5f, 0), new(0, 2.4f, 0), 0.34f, 0.22f, detail <= 1 ? 6 : 3, Bark.Darkened(0.2f), Bark);
        var layers = detail == 0 ? 8 : detail == 1 ? 6 : detail == 2 ? 4 : 2;
        var sides = detail == 0 ? 13 : detail == 1 ? 9 : detail == 2 ? 6 : 5;
        for (var layer = 0; layer < layers; layer++)
        {
            var part = (float)layer / layers;
            var bottom = 1.3f + (part * 7.2f);
            var top = Mathf.Min(bottom + (9.6f / layers) + 0.9f, 9.6f);
            Skirt(sculpt, layer, bottom, top, 2.25f * Mathf.Pow(1 - (part * 0.94f), 0.85f), sides, detail == 3 ? 0 : 0.3f, shade, light);
        }
    }

    // One layer of a fir: a cone with long and short points at its lower edge, and a dark side under it.
    private static void Skirt(Sculpt sculpt, int seed, float bottom, float top, float radius, int sides, float points, Color shade, Color light)
    {
        var apex = sculpt.Add(new(0, top, 0), Vector3.Up, light, 0.2f + (top * 0.07f));
        var under = sculpt.Add(new(0, bottom + (radius * 0.25f), 0), Vector3.Down, shade.Darkened(0.45f));
        var count = points > 0 ? sides * 2 : sides;
        var first = 0;
        for (var i = 0; i <= count; i++)
        {
            var turn = (Mathf.Tau * i / count) + (seed * 0.8f);
            var isLong = points == 0 || i % 2 == 0;
            var reach = radius * (isLong ? 1 : 1 - points) * (0.9f + (SoftNoise.Hash(i % count, seed, 120) * 0.2f));
            var way = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
            var place = (way * reach) + new Vector3(0, bottom - (isLong ? radius * 0.16f : 0), 0);
            var color = shade.Lerp(light, (isLong ? 0.5f : 0.12f) + (bottom * 0.045f));
            var rim = sculpt.Add(place, way + new Vector3(0, 0.55f, 0), color, 0.3f + (bottom * 0.07f));
            sculpt.Add(place, new(0, -1, 0), shade.Darkened(0.35f), 0.3f + (bottom * 0.07f));
            first = i == 0 ? rim : first;
        }
        for (var i = first; i < first + (count * 2); i += 2)
        {
            sculpt.Face(apex, i, i + 2);
            sculpt.Face(under, i + 1, i + 3);
        }
    }

    private static void Cypress(Sculpt sculpt, int detail)
    {
        var (shade, light) = (new Color("24422c"), new Color("5d8246"));
        sculpt.Tube(new(0, -0.5f, 0), new(0, 1.2f, 0), 0.24f, 0.2f, detail <= 1 ? 6 : 3, Bark, Bark);
        var (rings, sides) = detail == 0 ? (14, 11) : detail == 1 ? (9, 8) : detail == 2 ? (5, 6) : (3, 4);
        var before = 0;
        for (var ring = 0; ring <= rings; ring++)
        {
            var part = (float)ring / rings;
            var radius = 1.02f * Mathf.Pow(Mathf.Sin(Mathf.Pow(part, 0.62f) * Mathf.Pi * 0.96f), 0.8f) * (1 - (part * 0.25f));
            var first = 0;
            for (var i = 0; i <= sides; i++)
            {
                var turn = (Mathf.Tau * i / sides) + (ring * 0.35f);
                var way = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
                var bump = 0.84f + (SoftNoise.Hash(i % sides, ring, 130) * 0.32f);
                var lit = Mathf.Clamp((part * 0.55f) + ((bump - 0.84f) * 1.6f), 0, 1);
                var point = (way * (ring == rings ? 0.02f : Mathf.Max(radius, 0.12f)) * bump) + new Vector3(0, 0.7f + (part * 9), 0);
                var place = sculpt.Add(point, way + new Vector3(0, (part * 0.7f) - 0.1f, 0), shade.Lerp(light, lit), part * 0.8f);
                first = i == 0 ? place : first;
            }
            for (var i = 0; ring > 0 && i < sides; i++)
            {
                sculpt.Face(before + i, before + i + 1, first + i);
                sculpt.Face(before + i + 1, first + i + 1, first + i);
            }
            before = first;
        }
    }
}
