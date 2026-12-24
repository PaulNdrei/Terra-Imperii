using Godot;
using Terra.Sim.Terrain;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Land;

/// <summary>
/// The large rocks of the rules, each with smaller ones at its foot. The rules let people build over them. The builders
/// take away each rock that touches the new place, else it goes through a wall.
/// </summary>
internal sealed partial class Outcrops : Node3D
{
    // The sides of a rock are cut, so it is a little smaller than its size.
    private const float Side = 0.8f;

    // From here, a rock is less than 30 pixels high, and a quarter of the triangles shows the same cuts.
    private const float FarFrom = 150;

    private readonly List<(DetailCopies Many, int Number, int Entity, Copy Copy, float Radius)> _rocks = [];
    private readonly HashSet<int> _gone = [];

    public Outcrops(SimWorld world, Relief relief, DetailWatch watch, Material stone)
    {
        var rocks = new List<(int Entity, Copy Copy)>[3];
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
                rocks[(entity.Id + i) % rocks.Length].Add((i == 0 ? entity.Id : 0, new(
                    new(atX, relief.HeightAt(atX, atZ) + (scale * 0.18f), atZ),
                    Mathf.DegToRad(outcrop.Turn) + (i * 1.3f),
                    shape,
                    new(tint, tint * 0.985f, tint * 0.96f))));
            }
        }
        for (var i = 0; i < rocks.Length; i++)
        {
            if (rocks[i].Count == 0)
            {
                continue;
            }
            DetailShape[] Shape(int detail) => [new(SmallMeshes.Rock(21 + i, detail, 9), stone, Shadow: GeometryInstance3D.ShadowCastingSetting.On)];
            var details = new[] { Shape(2), Shape(1) };
            var drawn = new DetailCopies(watch, [.. rocks[i].Select(rock => rock.Copy)], details, [FarFrom], details[0][0].Mesh);
            AddChild(drawn);
            _rocks.AddRange(rocks[i].Select((rock, number) => (
                drawn, number, rock.Entity, rock.Copy, Mathf.Max(rock.Copy.Size.X, rock.Copy.Size.Z) * Side)));
        }
    }

    /// <summary>The place and the radius of each rock that is there.</summary>
    public IEnumerable<(Vector2, float)> Rocks => _rocks.Select(rock => (new Vector2(rock.Copy.Place.X, rock.Copy.Place.Z), rock.Radius));

    /// <summary>The builders took the large rock of this entity away.</summary>
    public bool IsGone(int entity) => _gone.Contains(entity);

    /// <summary>Takes each rock away that touches an outline, in metres.</summary>
    public void Clear(Vector2[] outline)
    {
        for (var i = _rocks.Count - 1; i >= 0; i--)
        {
            var (many, number, entity, copy, radius) = _rocks[i];
            var place = new Vector2(copy.Place.X, copy.Place.Z);
            if (Touches(outline, place, radius))
            {
                many.Change(number, new(new(place.X, 0, place.Y), 0, Vector3.Zero, Colors.White));
                _gone.Add(entity);
                _rocks.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// The rocks around a place, each as a round shape: from a ball with the radius 1 to its place on the land.
    /// </summary>
    public IEnumerable<Transform3D> Near(Vector2 place, float reach)
    {
        foreach (var (_, _, _, copy, radius) in _rocks)
        {
            if (new Vector2(copy.Place.X, copy.Place.Z).DistanceTo(place) < reach + radius)
            {
                yield return new(new Basis(Vector3.Up, copy.Turn) * Basis.FromScale(copy.Size * Side), copy.Place);
            }
        }
    }

    /// <summary>A circle and a shape without hollows have ground in common.</summary>
    internal static bool Touches(Vector2[] outline, Vector2 place, float radius)
    {
        var (left, right) = (0, 0);
        for (var i = 0; i < outline.Length; i++)
        {
            var (from, to) = (outline[i], outline[(i + 1) % outline.Length]);
            if (Nearest(from, to, place).DistanceTo(place) < radius)
            {
                return true;
            }
            _ = (to - from).Cross(place - from) > 0 ? left++ : right++;
        }
        return left == 0 || right == 0;
    }

    private static Vector2 Nearest(Vector2 from, Vector2 to, Vector2 place)
    {
        var way = to - from;
        return from + (way * Mathf.Clamp((place - from).Dot(way) / way.LengthSquared(), 0, 1));
    }
}
