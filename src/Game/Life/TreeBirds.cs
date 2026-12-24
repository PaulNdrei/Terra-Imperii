using Godot;
using Terra.Game.Audio;
using Terra.Game.Land;
using Terra.Play.Life;

namespace Terra.Game.Life;

/// <summary>
/// Small birds that sit in the trees. When the camera comes near, or when their tree falls, they fly away together and
/// land in another tree.
/// </summary>
internal sealed partial class TreeBirds : Node3D
{
    private const int Flocks = 6;
    private const int Birds = 9;
    private const float Fear = 17;
    private const float Farthest = 280;
    private const float Speed = 10.5f;
    private const float GrowSeconds = 0.8f;

    // Half of the ground that one bird needs, from the beak to the tail.
    private const float Room = 0.2f;

    private readonly Surroundings _around;
    private readonly Creatures _birds;
    private readonly Flock[] _flocks = new Flock[Flocks];
    private IReadOnlyList<PlantedTree> _trees = [];

    public TreeBirds(Surroundings around)
    {
        _around = around;
        _birds = new Creatures(around.Land, CreatureMeshes.Bird(0.85f, new("4a3b38"), new("d8a878"), new("2c2528"), new("e8a33c")), Flocks * Birds);
        AddChild(_birds);
        for (var i = 0; i < Flocks; i++)
        {
            _flocks[i] = new Flock { Wait = around.Wait(20 + (i * 15), 80 + (i * 20)) };
        }
    }

    /// <summary>Something loud happened, such as a tree that falls. The birds near it fly away.</summary>
    public void Frighten(Vector3 place, float reach)
    {
        foreach (var flock in _flocks)
        {
            if (flock.Tree is not null && !flock.Flies && flock.From.DistanceTo(place) < reach)
            {
                Leave(flock);
            }
        }
    }

    public override void _Process(double delta)
    {
        var step = (float)delta;
        if (!ReferenceEquals(_trees, _around.Land.Trees))
        {
            _trees = _around.Land.Trees;
            var known = _trees.Select(tree => tree.Id).ToHashSet();
            foreach (var flock in _flocks.Where(flock => flock.Tree is { } tree && !flock.Flies && !known.Contains(tree.Id)))
            {
                Leave(flock);
            }
        }
        for (var i = 0; i < Flocks; i++)
        {
            Move(_flocks[i], i * Birds, step);
        }
    }

    private void Move(Flock flock, int first, float step)
    {
        if (flock.Tree is null || (!flock.Flies && Surroundings.Flat(flock.From).DistanceTo(_around.Focus) > Farthest))
        {
            // Too far to see: they are in another tree, near the player.
            if (Tree(_around.Focus, _around.Hurry ? 5 : 40, _around.Hurry ? 45 : 200) is not { } home)
            {
                return;
            }
            flock.Tree = home;
            flock.From = Perch(home);
            Sit(home, flock.Seats);
            for (var i = 0; i < Birds; i++)
            {
                flock.Late[i] = _around.Any(0, 0.7f);
            }
            flock.Shown = _around.Hurry ? 1 : 0;
        }
        flock.Shown = Mathf.Min(flock.Shown + (step / GrowSeconds), 1);
        flock.Time += step;
        flock.Wait -= step;
        var isNear = flock.From.DistanceTo(_around.Eye) < Fear;
        if (!flock.Flies && (isNear || (flock.Wait < 0 && _around.Day.Night < 0.3f)))
        {
            Leave(flock);
        }
        if (flock.Flies && flock.Time > flock.Length + 1.2f)
        {
            (flock.Flies, flock.From, flock.Time) = (false, flock.To, 0);
            flock.Next.CopyTo(flock.Seats, 0);
            flock.Wait = _around.Wait(45, 160);
        }
        for (var i = 0; i < Birds; i++)
        {
            Show(flock, i, first + i);
        }
    }

    private void Show(Flock flock, int bird, int index)
    {
        if (!flock.Flies)
        {
            // Now and then a bird turns.
            var turn = (bird * 2.4f) + (Mathf.Floor((flock.Time * 0.13f) + (bird * 0.37f)) * 1.7f);
            _birds.Set(index, flock.From + flock.Seats[bird], new(Mathf.Cos(turn), 0.25f, Mathf.Sin(turn)), flock.Shown, new(0, 0, 1));
            return;
        }
        var part = Mathf.Clamp((flock.Time - flock.Late[bird]) / flock.Length, 0, 1);
        var (place, way) = (Path(flock, bird, part), Path(flock, bird, Mathf.Min(part + 0.01f, 1)) - Path(flock, bird, Mathf.Max(part - 0.01f, 0)));
        var fold = 1 - (Mathf.SmoothStep(0, 0.02f, part) * (1 - Mathf.SmoothStep(0.985f, 1, part)));

        // Some quick beats, then a short glide.
        var beat = (flock.Time * 24) + (bird * 1.9f);
        var glide = Mathf.SmoothStep(0.55f, 0.8f, Mathf.Sin((flock.Time * 2.1f) + (bird * 1.3f))) * Mathf.SmoothStep(0.15f, 0.3f, part);
        // No bird flies through the camera.
        var past = place - _around.Eye;
        place += past.Normalized() * Mathf.Max(9 - past.Length(), 0) * (1 - fold);
        _birds.Set(index, place, way, flock.Shown, new(beat, 1 - (glide * 0.85f), fold));
    }

    // They go up steeply, make a wide curve, and come down into the new tree.
    private static Vector3 Path(Flock flock, int bird, float part)
    {
        var smooth = Mathf.Lerp(part, Mathf.SmoothStep(0, 1, part), 0.6f);
        var (a, d) = (flock.From, flock.To);
        var across = (d - a).Cross(Vector3.Up).Normalized() * flock.Side;
        var b = a + new Vector3(0, 9, 0) + ((d - a) * 0.12f) + (across * 14);
        var c = d + new Vector3(0, 12, 0) - ((d - a) * 0.25f) + (across * 26);
        var one = 1 - smooth;
        var place = (a * one * one * one) + (b * 3 * one * one * smooth) + (c * 3 * one * smooth * smooth) + (d * smooth * smooth * smooth);
        var open = Mathf.Sin(part * Mathf.Pi);
        var turn = (bird * 2.4f) + (part * 5);
        var away = new Vector3(Mathf.Cos(turn), Mathf.Sin((bird * 1.7f) + (part * 9)) * 0.45f, Mathf.Sin(turn)) * (1.4f + (bird * 0.32f)) * open;
        return place + away + flock.Seats[bird].Lerp(flock.Next[bird], part);
    }

    private void Leave(Flock flock)
    {
        var from = Surroundings.Flat(flock.From);
        if (Tree(from, 55, 170) is not { } next)
        {
            flock.Wait = 5;
            return;
        }
        (flock.Tree, flock.To, flock.Flies, flock.Time) = (next, Perch(next), true, 0);
        Sit(next, flock.Next);
        flock.Side = _around.Any(2) == 0 ? 1 : -1;
        flock.Length = (flock.From.DistanceTo(flock.To) + 35) / Speed;
        Surroundings.PlayAt(Sound.Wings, flock.From);
    }

    private PlantedTree? Tree(Vector2 middle, float near, float far)
    {
        for (var i = 0; i < 60 && _trees.Count > 0; i++)
        {
            // A place first, then a tree beside it, so a dense wood does not take all the birds.
            var tree = _trees[_around.Any(_trees.Count)];
            var away = new Vector2(tree.X, tree.Z).DistanceTo(middle);
            if (away > near && away < far)
            {
                return tree;
            }
        }
        return null;
    }

    private Vector3 Perch(PlantedTree tree) => new(tree.X, _around.Land.HeightAt(tree.X, tree.Z) + tree.Top, tree.Z);

    // Each bird has its own place. The top of a fir is steep, so the birds there sit one below the other.
    private void Sit(PlantedTree tree, Vector3[] seats)
    {
        var isSteep = tree.Shape is TreeShape.Fir or TreeShape.Cypress;
        List<Round> taken = [];
        for (var i = 0; i < seats.Length; i++)
        {
            System.Numerics.Vector2 Any() => _around.Around(Vector2.Zero, 0.1f, isSteep ? 0.9f : 1.5f) is var at ? new(at.X, at.Y) : default;
            var place = OwnGround.Find(Any, Room, taken) ?? Any();
            taken.Add(new(place, Room));
            seats[i] = new(place.X, 0.12f - (isSteep ? place.Length() * 3 : place.LengthSquared() * 0.28f), place.Y);
        }
    }

    private sealed class Flock
    {
        public PlantedTree? Tree { get; set; }
        public Vector3 From { get; set; }
        public Vector3 To { get; set; }
        public bool Flies { get; set; }
        public float Time { get; set; }
        public float Shown { get; set; }
        public float Length { get; set; } = 1;
        public float Side { get; set; } = 1;
        public float Wait { get; set; }
        public Vector3[] Seats { get; } = new Vector3[Birds];

        // The places in the tree to which they fly.
        public Vector3[] Next { get; } = new Vector3[Birds];
        public float[] Late { get; } = new float[Birds];
    }
}
