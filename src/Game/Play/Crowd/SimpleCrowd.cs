using Godot;
using Terra.Game.Buildings;
using Terra.Game.Goods;
using Terra.Sim.Goods;

namespace Terra.Game.Play.Crowd;

/// <summary>
/// A first crowd of small figures. One draw call for all women, one for all men, and one for each tool and each good
/// in the hands. The shader moves the arms and the legs.
/// </summary>
internal sealed partial class SimpleCrowd : Node3D, ICrowd
{
    private const int Values = 16;

    private readonly Many[] _people;
    private readonly Dictionary<HeldTool, Many> _tools = [];
    private readonly Dictionary<Good, Many> _loads = [];

    public SimpleCrowd(Paints paints)
    {
        var body = paints.Make("res://Play/Crowd/simple_person.gdshader");
        Many Add(Mesh mesh, Material material)
        {
            var many = new Many(mesh);
            AddChild(new MultiMeshInstance3D { Multimesh = many.Mesh, MaterialOverride = material });
            return many;
        }
        _people = [Add(PersonMeshes.Person(false), body), Add(PersonMeshes.Person(true), body)];
        foreach (var tool in Enum.GetValues<HeldTool>().Where(tool => tool != HeldTool.None))
        {
            _tools[tool] = Add(PersonMeshes.Tool(tool), body);
        }
        foreach (var good in GoodKinds.All)
        {
            _loads[good] = Add(GoodMeshes.Of(good), paints.Solid);
        }
    }

    public void Show(IReadOnlyList<Figure> people)
    {
        foreach (var figure in people)
        {
            var at = new Transform3D(new Basis(Vector3.Up, figure.Direction).Scaled(Vector3.One * figure.Look.Height), figure.Place);
            var holds = figure.Load != Good.None && figure.Motion is Motion.Walk or Motion.Stand or Motion.Lift && figure.Load != Good.None;
            var custom = new Color(figure.Progress % 5_000, (int)figure.Motion, figure.Look.Seed * 0.6180339f % 1, holds ? 1 : 0);
            _people[figure.Look.IsWoman ? 1 : 0].Add(at, custom);
            if (figure.Tool != HeldTool.None && !holds)
            {
                _tools[figure.Tool].Add(at, custom);
            }
            if (holds)
            {
                Carry(figure, at);
            }
        }
        foreach (var many in _people.Concat(_tools.Values).Concat(_loads.Values))
        {
            many.Send();
        }
    }

    private void Carry(Figure figure, Transform3D at)
    {
        var bob = figure.Motion == Motion.Walk ? Mathf.Abs(Mathf.Cos(figure.Progress * 4.3f)) * 0.045f : 0;
        var arms = new Vector3(0, 1.12f + bob, 0.34f);
        for (var i = 0; i < Math.Min(figure.Amount, figure.Load == Good.Bread ? 1 : 3); i++)
        {
            var unit = figure.Load switch
            {
                // A log lies on the shoulder.
                Good.Wood => new Transform3D(new Basis(Vector3.Up, Mathf.Pi / 2), new(0.2f - (i * 0.3f), 1.36f + bob, 0.1f)),
                Good.Stone => new(Basis.FromScale(Vector3.One * 0.8f), arms + new Vector3(0, -0.12f, 0.04f)),
                Good.Bread => new(Basis.FromScale(Vector3.One * 0.8f), arms + new Vector3(0, -0.1f, 0)),
                Good.Water => new(Basis.FromScale(Vector3.One * 0.75f), arms + new Vector3((i * 0.36f) - 0.1f, -0.2f, 0)),
                _ => new(Basis.FromScale(Vector3.One * 0.85f), arms + new Vector3(0, -0.12f + (i * 0.3f), 0)),
            };
            _loads[figure.Load].Add(at * unit, default);
        }
    }

    /// <summary>A list of copies that goes to the graphics card once in each picture.</summary>
    private sealed class Many(Mesh mesh)
    {
        private float[] _values = new float[Values * 32];
        private int _count;

        public MultiMesh Mesh { get; } = new()
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true,
            Mesh = mesh,
            CustomAabb = new Aabb(new(-500, -200, -500), new(2500, 900, 2500)),
        };

        public void Add(Transform3D at, Color custom)
        {
            if ((_count + 1) * Values > _values.Length)
            {
                Array.Resize(ref _values, _values.Length * 2);
            }
            var (basis, origin) = (at.Basis, at.Origin);
            ReadOnlySpan<float> one =
            [
                basis.X.X, basis.Y.X, basis.Z.X, origin.X,
                basis.X.Y, basis.Y.Y, basis.Z.Y, origin.Y,
                basis.X.Z, basis.Y.Z, basis.Z.Z, origin.Z,
                custom.R, custom.G, custom.B, custom.A,
            ];
            one.CopyTo(_values.AsSpan(_count++ * Values));
        }

        public void Send()
        {
            // The room grows in large steps, because each new size costs time.
            if (Mesh.InstanceCount * Values != _values.Length)
            {
                Mesh.InstanceCount = _values.Length / Values;
            }
            Mesh.VisibleInstanceCount = _count;
            if (_count > 0)
            {
                Mesh.Buffer = _values;
            }
            _count = 0;
        }
    }
}
