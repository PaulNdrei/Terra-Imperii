using Godot;
using Terra.Game.Land;
using Terra.Play.Life;

namespace Terra.Game.Animals;

/// <summary>
/// A scene to look at the movements of the animals: `--animals=1` shows all, and `--animals=Walk,Eat` only some. Each
/// movement has one line with each kind. Those that go walk or run in a circle. Add `--people=20` for people beside them.
/// </summary>
public sealed partial class AnimalDemo(LandView land, Vector2 center, string acts) : Node3D
{
    private const float Apart = 2.6f;
    private static readonly string[] Kinds = ["Stag", "Doe", "Fawn"];
    private readonly Act[] _acts = acts == "1" ? Enum.GetValues<Act>() : [.. acts.Split(',').Select(Enum.Parse<Act>)];
    private HerdView? _herd;
    private double _time;

    public AnimalDemo()
        : this(null!, default, "1")
    {
    }

    public override void _Ready()
    {
        _herd = new HerdView(land, [.. _acts.SelectMany(_ => Kinds)]);
        AddChild(_herd);
        _Process(0);
    }

    public override void _Process(double delta)
    {
        _time += delta;
        for (var i = 0; i < _acts.Length * Kinds.Length; i++)
        {
            var (row, kind) = (i / Kinds.Length, i % Kinds.Length);
            var turn = _herd!.ModelOf(i).TurnOf(_acts[row]);
            var turns = (float)(_time / turn.Seconds) + (kind * 0.31f);
            var (at, heading) = (center + new Vector2((kind - 1) * Apart, row * Apart), Mathf.Pi / 2);
            if (turn.Stride > 0)
            {
                // All go around one circle, so the feet show if they slide.
                var wide = _acts[row] == Act.Walk ? 4f : 11;
                var angle = (turns * turn.Stride / wide) + (kind * 0.75f);
                at = center + (new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * wide);
                heading = angle + (Mathf.Pi / 2);
            }
            _herd.Set(i, new(new(at.X, land.HeightAt(at.X, at.Y), at.Y), heading, 1, 1, _acts[row], Mathf.PosMod(turns, 1), 0, 0, 0));
        }
    }
}
