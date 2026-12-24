using Godot;
using static Godot.GeometryInstance3D;
using Spin = System.Numerics.Quaternion;
using Vector3 = System.Numerics.Vector3;

namespace Terra.Game.People;

/// <summary>Draws the bodies of one people. A people with nobody in the picture costs no drawing.</summary>
internal sealed class BodyBatches
{
    private static readonly int Figures = Enum.GetValues<Figure>().Length;
    private readonly Batch[,] _bodies = new Batch[Figures, PeopleModels.Levels];
    private readonly Batch[,] _changing = new Batch[Figures, PeopleModels.Levels];

    // The sun draws each shadow up to four times, so a simple mesh makes it. Only a near person has a better one.
    private readonly Batch[] _nearShadows = new Batch[Figures];
    private readonly Batch[] _shadows = new Batch[Figures];

    public BodyBatches(Node parent, Bodies models, Material skin, Material changing)
    {
        foreach (var figure in Enum.GetValues<Figure>())
        {
            for (var level = 0; level < PeopleModels.Levels; level++)
            {
                _bodies[(int)figure, level] = new Batch(parent, models.Figure(figure, level), skin, ShadowCastingSetting.Off);
                _changing[(int)figure, level] = new Batch(parent, models.Figure(figure, level), changing, ShadowCastingSetting.Off);
            }
            _nearShadows[(int)figure] = new Batch(parent, models.Figure(figure, 2), skin, ShadowCastingSetting.ShadowsOnly);
            _shadows[(int)figure] = new Batch(parent, models.Figure(figure, PeopleModels.Shadow), skin, ShadowCastingSetting.ShadowsOnly);
        }
        All = [.. _bodies.Cast<Batch>(), .. _changing.Cast<Batch>(), .. _nearShadows, .. _shadows];
    }

    public Batch[] All { get; }

    /// <summary>The arms before the eyes of the player. `row` is their own row in the picture of the bones.</summary>
    public void AddOwnArms(Person person, Vector3 place, Spin turn, int row) =>
        _bodies[(int)person.View.Look.Figure, 0].Add(place, turn, new(person.Scale), row, person.Bits, 0, 2); // the width of the tool, or the hand would not be at the handle

    public void Add(Person person, Vector3 place, Spin turn, Vector3 size, int row, float wider)
    {
        var figure = (int)person.View.Look.Figure;
        var kind = person.HasClosedEyes ? 1 : 0;
        if (person.View.Shown < 1)
        {
            // The mark of a detail that goes away, also for a person who comes.
            _changing[figure, person.Level.Now].Add(place, turn, size, row, person.Bits, wider, kind + 0.26f + ((1 - person.View.Shown) * 0.2f));
            return;
        }
        if (person.Level.Before < 0)
        {
            _bodies[figure, person.Level.Now].Add(place, turn, size, row, person.Bits, wider, kind);
            return;
        }

        // The shader reads which one comes and which one goes from the part after the point.
        var part = person.Level.Part * 0.2f;
        _changing[figure, person.Level.Now].Add(place, turn, size, row, person.Bits, wider, kind + 0.02f + part);
        _changing[figure, person.Level.Before].Add(place, turn, size, row, person.Bits, wider, kind + 0.26f + part);
    }

    public void AddShadow(Person person, Spin turn, Vector3 size, int row)
    {
        var figure = (int)person.View.Look.Figure;
        if (person.Level.Now == 0)
        {
            _nearShadows[figure].Add(person.Place, turn, size, row, person.Bits, -0.012f);
        }
        else
        {
            _shadows[figure].Add(person.Place, turn, size, row, person.Bits);
        }
    }
}
