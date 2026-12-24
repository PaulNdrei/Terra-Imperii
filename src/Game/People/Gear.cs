using Godot;
using Spin = System.Numerics.Quaternion;
using Vector3 = System.Numerics.Vector3;

namespace Terra.Game.People;

/// <summary>Draws what a fighter has: the armor over the clothes, and the shield or the bow in the left hand.</summary>
internal sealed class Gear
{
    // From far, the clothes grow more than a thing with its own color (people.gdshaderinc). The armor must stay over them.
    private const float ArmorGrows = 1.9f;

    // The numbers of `art/people/bodies/weapons.py`: where the string meets the bow, its way from the hand, and how the
    // bow bends. A test compares them.
    private const float BowTip = 0.60f;
    private const float Brace = 0.155f;
    private const float FullPull = 0.5f;
    private const float Deeper = 0.9f;
    private const float Lower = 0.16f;

    // From the wrist to the middle of the closed hand, and how a thing sits there (`Pose.left_frame` in `art/people`).
    private static readonly Vector3 Palm = new(0.082f, -0.036f, 0.004f);
    private static readonly Spin Sits = new(0.5f, 0.5f, 0.5f, 0.5f);

    private readonly Batch?[,] _armor = new Batch?[Enum.GetValues<Figure>().Length, PeopleModels.Levels];
    private readonly Batch?[,] _changing = new Batch?[Enum.GetValues<Figure>().Length, PeopleModels.Levels];
    private readonly Things?[] _left = new Things?[Enum.GetValues<LeftHand>().Length];
    private readonly Things _string;

    public Gear(Node parent, PeopleModels models, Material skin, Material changing, Material thing, Material fadingThing)
    {
        foreach (var figure in models.Armored)
        {
            for (var level = 0; level < PeopleModels.Levels; level++)
            {
                _armor[(int)figure, level] = new Batch(parent, models.Armor(figure, level), skin, GeometryInstance3D.ShadowCastingSetting.Off);
                _changing[(int)figure, level] = new Batch(parent, models.Armor(figure, level), changing, GeometryInstance3D.ShadowCastingSetting.Off);
            }
        }
        foreach (var left in Enum.GetValues<LeftHand>().Skip(1))
        {
            _left[(int)left] = new Things(parent, models.Thing(left.ToString()), thing, fadingThing);
        }
        _string = new Things(parent, models.Thing("String"), thing, fadingThing, GeometryInstance3D.ShadowCastingSetting.Off);
        All = [.. _armor.Cast<Batch?>(), .. _changing.Cast<Batch?>(), .. _left.OfType<Things>().Append(_string).SelectMany(things => things.All)];
    }

    public Batch?[] All { get; }

    /// <summary>
    /// Where the arms of a fighter are before the eyes. The weapon must show, and a shield must not hide the other
    /// fighter. The camera goes on at an even speed in a dodge, so the arms do not follow the hips.
    /// </summary>
    public static Vector3 ArmsBeforeEyes(Person person)
    {
        var raised = Math.Clamp((person.Grip - 45) / 30, 0, 1);
        var hips = person.Pose.Places[0];

        // In an attack the shield goes aside. Then the arms can come higher, so that the player sees the blade.
        var aside = Math.Clamp((person.Joints[Bones.LeftHand].Place.X - hips.X - 0.16f) / 0.12f, 0, 1);
        return new Vector3(-hips.X, 0.11f - (0.17f * raised) + (0.24f * aside), 0.30f - (hips.Z + 0.045f));
    }

    /// <summary>`row` is the row of the person in the picture of the bones.</summary>
    public void AddArmor(Person person, Vector3 place, Spin turn, Vector3 size, int row, float wider)
    {
        var figure = (int)person.View.Look.Figure;
        wider *= ArmorGrows;
        if (person.Shown < 1)
        {
            _changing[figure, person.Level.Now]?.Add(place, turn, size, row, person.ArmorBits, wider, Things.MarkOf(person));
            return;
        }
        if (person.Level.Before < 0)
        {
            _armor[figure, person.Level.Now]?.Add(place, turn, size, row, person.ArmorBits, wider);
            return;
        }
        var part = person.Level.Part * 0.2f;
        _changing[figure, person.Level.Now]?.Add(place, turn, size, row, person.ArmorBits, wider, 0.02f + part);
        _changing[figure, person.Level.Before]?.Add(place, turn, size, row, person.ArmorBits, wider, 0.26f + part);
    }

    public void AddLeft(Person person, Vector3 place, Spin turn, float size)
    {
        if (_left[(int)person.View.Left] is not { } things)
        {
            return;
        }
        var hand = person.Joints[Bones.LeftHand];
        var way = hand.Turn * Sits * Spin.CreateFromAxisAngle(Vector3.UnitY, float.DegreesToRadians(-person.Grip));
        var at = hand.Place + Vector3.Transform(Palm, hand.Turn);
        if (person.View.Left != LeftHand.Bow)
        {
            things.Add(person, place + Vector3.Transform(at * person.Scale, turn), turn * way, new Vector3(size));
            return;
        }

        // The string goes to the fingers, and the bow bends with it.
        var middle = person.HasString ? Vector3.Transform(person.Joints[Bones.Tool].Place - at, Spin.Conjugate(way)) : new Vector3(0, 0, -Brace);
        var pull = Math.Clamp((middle.Length() - Brace) / FullPull, 0, 1);
        var bend = new Vector3(1, 1 - (Lower * pull), 1 + (Deeper * pull));
        things.Add(person, place + Vector3.Transform(at * person.Scale, turn), turn * way, bend * size);
        foreach (var sign in (ReadOnlySpan<float>)[1, -1])
        {
            // Each half goes up, because a turn from straight up to straight down has no clear axis.
            var tip = new Vector3(0, BowTip * sign, 0.004f - Brace) * bend;
            var (low, high) = sign > 0 ? (middle, tip) : (tip, middle);
            var line = high - low;
            var along = Vector3.Normalize(line);
            var lean = Spin.Normalize(new Spin(Vector3.Cross(Vector3.UnitY, along), 1 + along.Y));
            var from = at + Vector3.Transform(low, way);
            _string.Add(person, place + Vector3.Transform(from * person.Scale, turn), turn * way * lean, new Vector3(size, line.Length() * size, size));
        }
    }
}
