using Godot;
using Terra.Game.Animals;
using Terra.Game.Audio;
using Terra.Game.Land;
using Terra.Game.People;
using Terra.Play.Life;
using Plain = System.Numerics.Vector2;

namespace Terra.Game.Life;

/// <summary>
/// Deer or rabbits at the edge of a wood. They eat, listen, walk and rest, each one in its own time. When the camera or a
/// person comes near, they lift their heads and look at it. When it comes nearer, they run away until
/// nobody sees them.
/// </summary>
internal sealed partial class Grazers : Node3D
{
    private const float Farthest = 210;
    private const float ComeSeconds = 1.2f;

    // The trunks and rocks around the herd, and how far the herd goes before it asks for new ones.
    private const float Range = 65;
    private const float Moved = 20;

    // Only things this near can be in the way of a step.
    private const float Near = 9;

    // An animal looks at a person this much farther than the place where it runs away.
    private const float Notice = 1.7f;

    private readonly Surroundings _around;
    private readonly Creatures? _shapes;
    private readonly HerdView? _bodies;
    private readonly Grazer[] _animals;
    private readonly Kind _kind;
    private readonly List<Round> _others = [];
    private Vector2? _home;
    private float _search;
    private float _shown;
    private float _look;
    private Round[] _solid = [];
    private Vector2 _solidFor;
    private IReadOnlyList<PlantedTree>? _trees;

    public Grazers(Surroundings around, Kind kind)
    {
        (_around, _kind) = (around, kind);
        if (kind.Models is { } models)
        {
            var bodies = _bodies = new HerdView(around.Land, models);
            _animals = [.. models.Select((_, i) => new Grazer(new(Chance, bodies.ModelOf(i).TurnOf)))];
            AddChild(_bodies);
        }
        else
        {
            _shapes = new Creatures(around.Land, kind.Shape!, kind.Count, true, kind.Neck);
            _animals = [.. Enumerable.Range(0, kind.Count).Select(_ => new Grazer(new(Chance, act => TurnOf(kind, act))))];
            AddChild(_shapes);
        }
        around.Herds.Add(this);
    }

    /// <summary>
    /// What makes a deer different from a rabbit. Lengths are metres and speeds are metres in a second. `Reach` is from the
    /// middle to the nose. `Models` has the model of each animal, and without it all have the `Shape`.
    /// </summary>
    internal sealed record Kind(int Count, float Fear, float Walk, float Run, float Steps, float Apart, float Lowest, float Reach, float Small, float Large, string[]? Models = null, Mesh? Shape = null, Vector3 Neck = default, Sound? Flight = null);

    public static Kind Deer => new(6, 20, 0.95f, 9.5f, 4.6f, 4.5f, 1, 1.15f, 0.94f, 1.06f, ["Stag", "Doe", "Doe", "Fawn", "Doe", "Fawn"], Flight: Sound.Hooves);

    public static Kind Rabbits => new(6, 11, 1.1f, 7, 9, 2.2f, 0.4f, 0.32f, 1, 1.3f, Shape: CreatureMeshes.Rabbit(), Neck: new(0, 0.2f, -0.1f));

    /// <summary>The place where the deer eat now. It is null for rabbits.</summary>
    public Vector2? DeerHome => _kind.Models is not null ? _home : null;

    private bool IsCalm => _animals.All(animal => !animal.Flight.Runs);

    /// <summary>Something loud happened. The animals near it run away.</summary>
    public void Frighten(Vector3 place, float reach)
    {
        if (_home is { } home && home.DistanceTo(Surroundings.Flat(place)) < reach)
        {
            Run(Surroundings.Flat(place));
        }
    }

    public override void _Process(double delta)
    {
        var step = (float)delta;
        var isFar = _home is null || (_home.Value.DistanceTo(_around.Focus) > Farthest && IsCalm);

        // No animal appears in one picture: it comes softly. A capture has no time for it.
        _shown = _around.Hurry && !isFar ? 1 : Mathf.MoveToward(_shown, isFar ? 0 : 1, step / ComeSeconds);
        if (_home is null || (isFar && _shown <= 0))
        {
            if (_home is not null)
            {
                // The last picture of the herd shows nothing of it.
                for (var i = 0; i < _animals.Length; i++)
                {
                    Show(i, _animals[i]);
                }
                _home = null;
            }
            _search -= step;
            if (_search < 0)
            {
                _search = 0.5f;
                Settle();
            }
            return;
        }
        var eye = Surroundings.Flat(_around.Eye);
        if (_around.Eye.Y - _around.Land.HeightAt(eye.X, eye.Y) < _kind.Fear && IsCalm && _animals.Any(animal => !animal.Flight.IsOver && animal.At.DistanceTo(eye) < _kind.Fear))
        {
            Run(eye);
        }
        else if (IsCalm && _around.Eye.DistanceTo(_around.OnGround(_home.Value)) < _kind.Fear * Notice)
        {
            Alarm(eye);
        }
        _look -= step;
        if (_look < 0)
        {
            _look = 0.4f;
            if (IsCalm && _animals.Where(animal => !animal.Flight.IsOver).Select(animal => _around.Town.PersonNear(animal.At, _kind.Fear * 0.8f)).FirstOrDefault(person => person is not null) is { } person)
            {
                Run(person);
            }
            else if (_around.Town.PersonNear(_home.Value, _kind.Fear * Notice) is { } far)
            {
                Alarm(far);
            }
        }
        var there = _animals.Where(animal => !animal.Flight.IsOver).ToList();
        FindSolid(there.Count == 0 ? _home.Value : there.Aggregate(Vector2.Zero, (sum, animal) => sum + animal.At) / there.Count);
        var sight = there.Any(animal => animal.Flight.Runs) && GetViewport().GetCamera3D() is { } camera ? new Sight(camera, GetViewport()) : null;
        for (var i = 0; i < _animals.Length; i++)
        {
            Flee(_animals[i], step, sight);
            Live(_animals[i], step);
            Show(i, _animals[i]);
        }
        if (_animals.All(animal => animal.Flight.IsOver))
        {
            (_home, _search, _shown) = (null, 25, 0);
        }
    }

    // The edge of a wood: trees are near, but no tree is too near, and the ground is dry and flat.
    private void Settle()
    {
        var trees = _around.Land.Trees.Select(tree => new Vector2(tree.X, tree.Z)).Where(tree => tree.DistanceTo(_around.Focus) < 160).ToList();
        bool IsGood(Vector2 at) =>
            _around.Land.DepthAt(at.X, at.Y) < -1.5f
            && _around.Town.IsFree(at, _kind.Fear * 1.5f)
            && Mathf.Abs(_around.Land.HeightAt(at.X + 4, at.Y) - _around.Land.HeightAt(at.X - 4, at.Y)) < 2
            && trees.All(tree => tree.DistanceTo(at) > _kind.Apart)
            && trees.Count(tree => tree.DistanceTo(at) < 18) >= 5;
        _home = _around.Find(_around.Focus, _around.Hurry ? 0 : 35, _around.Hurry ? 14 : 130, 14, IsGood);
        if (_home is not { } home)
        {
            return;
        }
        if (_around.Hurry)
        {
            GD.Print($"LIFE {_animals.Length} animals at {home}, the player looks at {_around.Focus}");
        }
        FindSolid(home);
        foreach (var animal in _animals)
        {
            // Until it has a place, it takes none from the others.
            animal.Size = 0;
        }
        foreach (var animal in _animals)
        {
            var size = _around.Any(_kind.Small, _kind.Large);
            var others = Others(animal, home, Range);
            Plain? Any(float far) => OwnGround.Find(() => ToPlain(_around.Around(home, 0.5f, _kind.Apart * far)), _kind.Reach * size, others);

            // In a thick wood, it stands farther from the others.
            if ((Any(1.4f) ?? Any(3)) is { } place)
            {
                (animal.At, animal.Goal, animal.Size) = (ToGodot(place), ToGodot(place), size);
            }
            animal.Heading = _around.Any(0, Mathf.Tau);
            (animal.Speed, animal.Wait, animal.Down) = (0, _around.Any(0, 6), 0);
            animal.Flight.Reset(isOver: animal.Size <= 0);
            animal.Habit.Begin();
        }
    }

    // The trunks and the rocks around the herd. People cut trees, and then the list of the trees is a new one.
    private void FindSolid(Vector2 home)
    {
        if (ReferenceEquals(_trees, _around.Land.Trees) && _solidFor.DistanceTo(home) < Moved)
        {
            return;
        }
        (_trees, _solidFor) = (_around.Land.Trees, home);
        _solid = [.. _around.Land.SolidNear(home, Range).Select(thing => new Round(ToPlain(thing.Place), thing.Radius))];
    }

    // All that this animal cannot walk through, near a place: what stands on the ground, and the animals of each herd.
    // Each animal asks in each picture, so all of them use one list.
    private List<Round> Others(Grazer own, Vector2 near, float reach)
    {
        var middle = ToPlain(near);
        _others.Clear();
        foreach (var thing in _solid)
        {
            if (Plain.DistanceSquared(thing.Middle, middle) < reach * reach)
            {
                _others.Add(thing);
            }
        }
        foreach (var herd in _around.Herds)
        {
            if (herd._home is null)
            {
                continue;
            }
            foreach (var animal in herd._animals)
            {
                if (animal != own && animal.Size > 0.01f && animal.At.DistanceSquaredTo(near) < reach * reach)
                {
                    _others.Add(new(ToPlain(animal.At), herd._kind.Reach * animal.Size));
                }
            }
        }
        return _others;
    }

    private float Chance() => _around.Any(0f, 1f);

    // The acts of an animal with no model.
    private static Turn TurnOf(Kind kind, Act act) => act switch
    {
        Act.Walk => new(1, kind.Walk),
        Act.Gallop or Act.Leap => new(0.5f, kind.Run / 2),
        _ => new(1),
    };

    // Each animal hears it at another moment, and then looks for some seconds.
    private void Alarm(Vector2 from)
    {
        foreach (var animal in _animals)
        {
            // After a look it eats again for a while, also when the danger stays there.
            animal.Alarm = animal.Alarm < -14 ? 4 + _around.Any(0f, 1.6f) : animal.Alarm;
            animal.Danger = from;
        }
    }

    private static Plain ToPlain(Vector2 v) => new(v.X, v.Y);

    private static Vector2 ToGodot(Plain v) => new(v.X, v.Y);

    private void Run(Vector2 from)
    {
        // Rabbits are too light to hear. A herd that already runs does not start again.
        if (_kind.Flight is { } flight && _home is { } home && IsCalm)
        {
            Surroundings.PlayAt(flight, _around.OnGround(home));
        }
        foreach (var animal in _animals)
        {
            animal.Flight.Start();
            animal.IsStuck = false;
            animal.Away = (animal.At - from).Normalized().Rotated(_around.Any(-0.22f, 0.22f));
            animal.Turns = 0;
        }
    }

    // It looks for a free way again and again, so that it does not stop at a river or run into a town.
    private void Flee(Grazer animal, float step, Sight? sight)
    {
        if (!animal.Flight.Runs)
        {
            return;
        }
        var place = _around.OnGround(animal.At);
        var plain = new System.Numerics.Vector3(place.X, place.Y, place.Z);
        animal.Flight.Follow(step, sight?.Sees(plain, _kind.Reach) == true ? sight.PixelsOf(plain, _kind.Reach) : 0);
        animal.Size = animal.Flight.IsOver ? 0 : animal.Size;
        animal.Turns -= step;
        if (animal.Turns > 0)
        {
            return;
        }
        animal.Turns = 0.3f;
        if (Flight.Way(ToPlain(animal.At), ToPlain(animal.Away), at => _around.Land.DepthAt(at.X, at.Y) < -0.5f && !_around.Town.Covers(ToGodot(at))) is { } way)
        {
            (animal.Goal, animal.IsStuck) = (animal.At + (ToGodot(way) * 27), false);
        }
        else
        {
            // Water or houses are on all sides. It stands and looks while it fades.
            animal.Flight.Hide();
            (animal.Goal, animal.IsStuck) = (animal.At, true);
        }
    }

    private void Live(Grazer animal, float step)
    {
        var runs = animal.Flight.Runs;
        var to = animal.Goal - animal.At;
        if (!runs && to.Length() > 0.25f && animal.Patience.Ends(to.Length(), step))
        {
            (animal.Goal, to) = (animal.At, Vector2.Zero);
        }
        var goes = to.Length() > 0.25f;
        var hears = animal.Alarm is > 0 and < 4;

        // The legs go on until the body stands, or the feet would slide.
        var brakes = !runs && animal.Habit.Goes && animal.Speed > 0.05f;
        var wish = runs ? (animal.IsStuck ? Wish.Listen : Wish.Flee) : brakes ? Wish.Go : hears ? Wish.Listen : goes ? Wish.Go : Wish.Calm;
        var speed = animal.Habit switch
        {
            { Runs: true } => _kind.Run,
            { Goes: true } when goes && !hears => _kind.Walk,
            _ => 0,
        };
        if (!runs && !goes)
        {
            animal.Wait -= step;
            if (animal.Wait < 0 && _home is { } home)
            {
                animal.Wait = _around.Any(4, 14);
                if (_around.Any(3) == 0 && animal.Habit.Act != Act.Rest)
                {
                    // Not where another one stands, and not where it goes.
                    var taken = Others(animal, home, _kind.Apart * 3);
                    taken.AddRange(_animals.Where(other => other != animal).Select(other => new Round(ToPlain(other.Goal), _kind.Reach * other.Size)));
                    animal.Goal = OwnGround.Find(() => ToPlain(_around.Around(home, 0.5f, _kind.Apart * 1.8f)), _kind.Reach * animal.Size, taken) is { } place
                        && ToGodot(place) is var goal && _around.Land.DepthAt(goal.X, goal.Y) < -1 && !_around.Town.Covers(goal) ? goal : animal.At;
                    animal.Patience.Forget();
                }
            }
        }
        animal.Speed = Mathf.MoveToward(animal.Speed, speed, step * (runs ? 22 : 1.6f));
        animal.Speed = to.LengthSquared() > 0.01f ? animal.Speed : 0;
        var from = animal.At;
        if (animal.Speed > 0.02f && to.LengthSquared() > 0.01f)
        {
            var (room, others) = (_kind.Reach * animal.Size, Others(animal, animal.At, Near));
            var way = ToGodot(OwnGround.Toward(ToPlain(animal.At), ToPlain(animal.Goal), room, others)) - animal.At;
            var wanted = Mathf.Atan2(-way.X, -way.Y);
            animal.Heading = Mathf.RotateToward(animal.Heading, wanted, step * (runs ? 5 : Mathf.Min(1.5f, animal.Speed * 1.7f)));
            var ahead = animal.At + (new Vector2(-Mathf.Sin(animal.Heading), -Mathf.Cos(animal.Heading)) * animal.Speed * step);
            var next = ToGodot(OwnGround.Step(ToPlain(animal.At), ToPlain(ahead), room, others));
            if (_around.Land.DepthAt(next.X, next.Y) < -0.3f)
            {
                animal.At = next;
            }
        }
        animal.Habit.Live(wish, step, animal.Size > 0.01f ? animal.At.DistanceTo(from) / animal.Size : 0);
        Watch(animal, step);
        animal.Beat += step * _kind.Steps * (0.6f + (animal.Speed * 0.55f));
        animal.Down = Mathf.MoveToward(animal.Down, animal.Habit.Act is Act.Eat or Act.Lower ? _kind.Lowest : 0, step * (runs ? 4 : 0.9f));
    }

    // The head turns to the danger. The ears search the sounds, each one by itself.
    private void Watch(Grazer animal, float step)
    {
        animal.Alarm -= step;
        var danger = animal.Danger - animal.At;
        var side = Mathf.Wrap(Mathf.Atan2(-danger.X, -danger.Y) - animal.Heading, -Mathf.Pi, Mathf.Pi);
        var look = animal.Alarm is > 0 and < 4 && animal.Habit.Act is Act.Listen or Act.Rest ? Mathf.Clamp(side, -1.35f, 1.35f) : 0;
        animal.Look += (look - animal.Look) * (1 - Mathf.Exp(-step * 5));
        animal.EarWait -= step;
        if (animal.EarWait < 0)
        {
            animal.EarWait = _around.Any(0.5f, 3.5f);
            var turn = animal.Habit.Runs ? 0 : _around.Any(-0.35f, 0.75f);
            animal.EarGoals = _around.Any(2) == 0 ? (turn, animal.EarGoals.Right) : (animal.EarGoals.Left, -turn);
        }
        var quick = 1 - Mathf.Exp(-step * 14);
        animal.Ears = (Mathf.Lerp(animal.Ears.Left, animal.EarGoals.Left, quick), Mathf.Lerp(animal.Ears.Right, animal.EarGoals.Right, quick));
    }

    private void Show(int index, Grazer animal)
    {
        if (_bodies is not null)
        {
            var at = _around.OnGround(animal.At);
            _bodies.Set(index, new(new(at.X, at.Y, at.Z), animal.Heading + Mathf.Pi, animal.Size, animal.Flight.Shown * _shown, animal.Habit.Act, animal.Habit.Moment, animal.Look, animal.Ears.Left, animal.Ears.Right));
            return;
        }
        var share = Mathf.Clamp(animal.Speed / _kind.Walk, 0, 1) * (animal.Flight.Runs ? 1.5f : 0.75f);
        var place = _around.OnGround(animal.At);
        var way = new Vector3(-Mathf.Sin(animal.Heading), 0, -Mathf.Cos(animal.Heading));
        way.Y = (_around.Land.HeightAt(animal.At.X + way.X, animal.At.Y + way.Z) - place.Y) * 0.7f;
        place.Y += animal.Flight.Runs ? Mathf.Abs(Mathf.Sin(animal.Beat * 0.5f)) * 0.28f * animal.Size : 0;
        var chew = animal.Down * 0.05f * Mathf.Sin(animal.Beat * 1.3f);
        _shapes!.Set(index, place, way, Mathf.Max(animal.Size * animal.Flight.Shown * Mathf.SmoothStep(0, 1, _shown), 0.001f), new(animal.Beat, share, animal.Down + chew - 0.02f));
    }
}
