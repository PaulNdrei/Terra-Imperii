using Godot;
using Terra.Game.Audio;
using Terra.Game.Land;
using Terra.Play.Life;
using Plain = System.Numerics.Vector2;

namespace Terra.Game.Life;

/// <summary>
/// Flocks of small birds. They sit in a tree, or hop and pick in the grass. When somebody comes near, or when their tree
/// falls, they fly up one after another and land at another place.
/// </summary>
internal sealed partial class SmallBirds : Node3D
{
    private const int Flocks = 6;
    private const int Birds = 9;
    private const float Farthest = 280;
    private const float Speed = 10.5f;
    private const float GrowSeconds = 0.8f;

    // They fly up when the camera or a person is nearer than this. In the grass, the player can look at them from near.
    private const float FearInTree = 17;
    private const float FearOfEye = 4.5f;
    private const float FearOfPerson = 8;

    // Half of the ground that one bird needs, from the beak to the tail.
    private const float Room = 0.2f;

    // How far they go from the middle of their place in the grass.
    private const float Wide = 2.2f;

    // The speed of the wings, in radians in a second.
    private const float Beats = 26;

    private static readonly BirdKind Kind = BirdKind.Thrush;

    private readonly Surroundings _around;
    private readonly Creatures _birds;
    private readonly Flock[] _flocks = new Flock[Flocks];
    private readonly List<Round> _taken = [];
    private IReadOnlyList<PlantedTree> _trees = [];

    public SmallBirds(Surroundings around)
    {
        _around = around;
        _birds = new Creatures(Paint(around.Land, Kind), BirdShape.Build(Kind), Flocks * Birds);
        AddChild(_birds);
        for (var i = 0; i < Flocks; i++)
        {
            _flocks[i] = new Flock(() => around.Any(0, 1)) { Wait = around.Wait(20 + (i * 15), 80 + (i * 20)) };
        }
    }

    /// <summary>The places of the flocks that hop in the grass now.</summary>
    public IEnumerable<Vector2> InGrass => _flocks.Where(flock => flock is { IsThere: true, Tree: null, Flies: false }).Select(flock => Surroundings.Flat(flock.Middle));

    public static ShaderMaterial Paint(LandView land, BirdKind kind)
    {
        var paint = land.Paint("res://Life/bird.gdshader");
        paint.SetShaderParameter("shoulder", kind.Shoulder);
        paint.SetShaderParameter("wrist", BirdShape.Wrist * kind.Wing);
        paint.SetShaderParameter("hip", kind.Hip);
        return paint;
    }

    /// <summary>Something loud happened, such as a tree that falls. The birds near it fly away.</summary>
    public void Frighten(Vector3 place, float reach)
    {
        foreach (var flock in _flocks)
        {
            if (flock is { IsThere: true, Flies: false } && flock.Middle.DistanceTo(place) < reach)
            {
                Leave(flock, place);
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
            foreach (var flock in _flocks.Where(flock => flock is { Tree: { } tree, Flies: false } && !known.Contains(tree.Id)))
            {
                Leave(flock, flock.Middle);
            }
        }
        for (var i = 0; i < Flocks; i++)
        {
            Move(_flocks[i], step);
            for (var j = 0; j < Birds; j++)
            {
                Live(_flocks[i], _flocks[i].Birds[j], step, (i * Birds) + j);
            }
        }
    }

    private void Move(Flock flock, float step)
    {
        if (!flock.IsThere || (!flock.Flies && Surroundings.Flat(flock.Middle).DistanceTo(_around.Focus) > Farthest))
        {
            // Too far to see: they are at another place, near the player.
            flock.IsThere = Settle(flock, _around.Focus, _around.Hurry ? 5 : 30, _around.Hurry ? 45 : 200);
            foreach (var bird in flock.Birds)
            {
                bird.Seat = bird.Next;
                bird.Hopper.Land(new(bird.Seat.X, bird.Seat.Z), _around.Any(0, Mathf.Tau));
            }
            (flock.Shown, flock.Wait) = (_around.Hurry ? 1 : 0, Rest());
            return;
        }
        flock.Shown = Mathf.Min(flock.Shown + (step / GrowSeconds), 1);
        flock.Time += step;
        if (flock.Flies)
        {
            return;
        }
        flock.Wait -= step;
        var isDark = _around.Day.Night > 0.3f;
        if (flock.Middle.DistanceTo(_around.Eye) < (flock.Tree is null ? FearOfEye : FearInTree))
        {
            Leave(flock, _around.Eye);
        }
        else if (flock.Tree is null && _around.Town.PersonNear(Surroundings.Flat(flock.Middle), FearOfPerson) is { } person)
        {
            Leave(flock, _around.OnGround(person));
        }
        else if (isDark ? flock.Tree is null : flock.Wait < 0)
        {
            Leave(flock, flock.Middle);
        }
    }

    // For pictures, they come soon but stay some seconds.
    private float Rest() => _around.Hurry ? _around.Any(14, 22) : _around.Any(45, 160);

    private void Live(Flock flock, Bird bird, float step, int index)
    {
        if (!flock.IsThere)
        {
            _birds.Hide(index);
            return;
        }
        var time = flock.Time - bird.Late;
        if (bird.Flight is { } flight && time > flight.Seconds + BirdFlight.FoldSeconds)
        {
            var way = flight.Pose(time).Way;
            (bird.Flight, bird.Seat) = (null, bird.Next);
            bird.Hopper.Land(new(bird.Seat.X, bird.Seat.Z), Mathf.Atan2(way.Z, way.X));
        }
        if (bird.Flight is null || time < 0)
        {
            Stand(flock, bird, step, index);
            return;
        }
        var pose = bird.Flight.Pose(time);
        var place = ToGodot(pose.Place) + new Vector3(0, Kind.Stands, 0);

        // It turns to its way in the first moment.
        var heading = Mathf.LerpAngle(bird.Hopper.Heading, Mathf.Atan2(pose.Way.Z, pose.Way.X), Mathf.SmoothStep(0, 0.25f, time));

        // No bird flies through the camera.
        var past = place - _around.Eye;
        place += past.Normalized() * Mathf.Max(3 - past.Length(), 0) * (1 - pose.Fold);
        var beat = (time * Beats) + (index * 1.9f);
        _birds.Set(index, place, Way(heading, pose.Pitch), flock.Shown, new(beat, pose.Beat, pose.Fold, pose.Flare), -pose.Roll);
    }

    private void Stand(Flock flock, Bird bird, float step, int index)
    {
        var hopper = bird.Hopper;

        // Until its flight begins, it waits at the old place.
        if (bird.Flight is null)
        {
            var isInGrass = flock.Tree is null;
            _taken.Clear();
            if (isInGrass)
            {
                _taken.AddRange(flock.Solid);
                _taken.AddRange(flock.Birds.Where(other => other != bird).Select(other => new Round(other.Flight is null ? other.Hopper.At : ToPlain(other.Next), Room)));
            }
            hopper.Live(step, ToPlain(flock.Middle), isInGrass ? Wide : 0, Room, _taken);
            bird.Seat = isInGrass ? new(hopper.At.X, _around.Land.FloorAt(hopper.At.X, hopper.At.Y), hopper.At.Y) : bird.Seat;
        }
        var place = bird.Seat + new Vector3(0, Kind.Stands + (hopper.Lift * 0.07f), 0);
        _birds.Set(index, place, Way(hopper.Heading, hopper.Lift * 0.15f), flock.Shown, new(0, 0, 1, -hopper.Peck));
    }

    private static Vector3 Way(float heading, float pitch) =>
        new(Mathf.Cos(heading) * Mathf.Cos(pitch), Mathf.Sin(pitch), Mathf.Sin(heading) * Mathf.Cos(pitch));

    // The nearest to the danger goes first, and the others follow at once.
    private void Leave(Flock flock, Vector3 danger)
    {
        var from = flock.Middle;
        if (!Settle(flock, Surroundings.Flat(from), 40, 150))
        {
            flock.Wait = 5;
            return;
        }
        var side = _around.Any(2) == 0 ? 1 : -1;
        var nearest = flock.Birds.Min(bird => bird.Seat.DistanceTo(danger));
        foreach (var bird in flock.Birds)
        {
            bird.Late = ((bird.Seat.DistanceTo(danger) - nearest) * 0.09f) + _around.Any(0, 0.35f);
            bird.Flight = new(ToNumerics(bird.Seat), ToNumerics(bird.Next), side * _around.Any(7, 15), _around.Any(6.5f, 9), Speed * _around.Any(0.92f, 1.08f), _around.Any(0, Mathf.Tau));
        }
        (flock.Time, flock.Wait) = (0, Rest());
        Surroundings.PlayAt(Sound.Wings, from);
    }

    // Finds a new place and a seat there for each bird. It is false when there is none.
    private bool Settle(Flock flock, Vector2 middle, float near, float far)
    {
        var isDark = _around.Day.Night > 0.3f;
        if (!isDark && _around.Any(0, 1) < (flock.Tree is null && flock.IsThere ? 0.25f : 0.6f) && _around.Find(middle, near, far, 12, IsMeadow) is { } meadow)
        {
            (flock.Tree, flock.Middle) = (null, _around.OnGround(meadow));
            flock.Solid = [.. _around.Land.SolidNear(meadow, Wide + 2).Select(thing => new Round(new(thing.Place.X, thing.Place.Y), thing.Radius))];
            Sit(flock, Wide * 0.8f, away => _around.Land.FloorAt(meadow.X + away.X, meadow.Y + away.Y) - flock.Middle.Y);
            return true;
        }
        if (Tree(middle, near, far) is not { } tree)
        {
            return false;
        }
        (flock.Tree, flock.Solid) = (tree, []);
        flock.Middle = new(tree.X, _around.Land.HeightAt(tree.X, tree.Z) + tree.Top, tree.Z);

        // The top of a fir is steep, so the birds there sit one below the other.
        var isSteep = tree.Shape is TreeShape.Fir or TreeShape.Cypress;
        Sit(flock, isSteep ? 0.9f : 1.5f, away => isSteep ? -away.Length() * 3 : -away.LengthSquared() * 0.28f);
        return true;
    }

    private void Sit(Flock flock, float wide, Func<Plain, float> high)
    {
        List<Round> taken = [.. flock.Solid];
        foreach (var bird in flock.Birds)
        {
            var place = OwnGround.Find(() => ToPlain(flock.Middle) + Any(wide), Room * 1.2f, taken) ?? (ToPlain(flock.Middle) + Any(wide));
            taken.Add(new(place, Room));
            bird.Next = new(place.X, flock.Middle.Y + high(place - ToPlain(flock.Middle)), place.Y);
        }
    }

    private Plain Any(float wide) => _around.Around(Vector2.Zero, 0.1f, wide) is var at ? new(at.X, at.Y) : default;

    // Open grass: dry and flat, with no tree near, and far from the people.
    private bool IsMeadow(Vector2 at) =>
        _around.Land.DepthAt(at.X, at.Y) < -0.6f
        && _around.Town.IsFree(at, FearOfPerson * 1.6f)
        && Mathf.Abs(_around.Land.HeightAt(at.X + 2, at.Y) - _around.Land.HeightAt(at.X - 2, at.Y)) < 0.8f
        && _trees.All(tree => new Vector2(tree.X, tree.Z).DistanceSquaredTo(at) > 25);

    private PlantedTree? Tree(Vector2 middle, float near, float far)
    {
        for (var i = 0; i < 60 && _trees.Count > 0; i++)
        {
            var tree = _trees[_around.Any(_trees.Count)];
            var away = new Vector2(tree.X, tree.Z).DistanceTo(middle);
            if (away > near && away < far)
            {
                return tree;
            }
        }
        return null;
    }

    private static Plain ToPlain(Vector3 at) => new(at.X, at.Z);

    private static Vector3 ToGodot(System.Numerics.Vector3 at) => new(at.X, at.Y, at.Z);

    private static System.Numerics.Vector3 ToNumerics(Vector3 at) => new(at.X, at.Y, at.Z);

    private sealed class Flock(Func<float> chance)
    {
        /// <summary>It has a place in the land.</summary>
        public bool IsThere { get; set; }

        /// <summary>The tree where it sits or to which it flies. Without one, that is the grass.</summary>
        public PlantedTree? Tree { get; set; }
        public Vector3 Middle { get; set; }
        public Round[] Solid { get; set; } = [];

        /// <summary>The seconds since the flock left.</summary>
        public float Time { get; set; }
        public float Shown { get; set; }
        public float Wait { get; set; }
        public Bird[] Birds { get; } = [.. Enumerable.Range(0, SmallBirds.Birds).Select(_ => new Bird(new(chance)))];

        public bool Flies => Birds.Any(bird => bird.Flight is not null);
    }

    private sealed class Bird(Hopper hopper)
    {
        public Hopper Hopper => hopper;

        /// <summary>Where its feet are, and where they land.</summary>
        public Vector3 Seat { get; set; }
        public Vector3 Next { get; set; }

        /// <summary>It starts so many seconds after the first one.</summary>
        public float Late { get; set; }
        public BirdFlight? Flight { get; set; }
    }
}
