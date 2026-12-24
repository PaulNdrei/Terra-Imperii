using Godot;

namespace Terra.Game.Land;

/// <summary>
/// The small waves around things that stand in the water: the legs of people and large stones. Each one is a flat square
/// on the surface, and `water_rings.gdshader` draws the line of foam and the waves in it.
/// </summary>
internal sealed partial class WaterRings : MultiMeshInstance3D
{
    /// <summary>The square is this much wider than the thing in its middle.</summary>
    private const float Room = 4.2f;
    private const float Lift = 0.012f;
    private const int Values = 16;

    private float[] _values;

    public WaterRings(int room)
    {
        _values = new float[room * Values];
        Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true,
            Mesh = new PlaneMesh { Size = new(2, 2) },
            InstanceCount = room,
            VisibleInstanceCount = 0,
        };

        // After the water, or the water would cover it.
        MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://Land/water_rings.gdshader"), RenderPriority = 1 };
        CastShadow = ShadowCastingSetting.Off;
        CustomAabb = new Aabb(Vector3.One * -3000, Vector3.One * 6000);
    }

    /// <summary>The number of things that have a place now.</summary>
    public int Count => _values.Length / Values;

    /// <param name="number">The place in the list.</param>
    /// <param name="middle">The place on the surface.</param>
    /// <param name="behind">The waves go to this side. It is 1 long.</param>
    /// <param name="radius">The size of the thing where it cuts the water.</param>
    /// <param name="strength">0 shows nothing.</param>
    /// <param name="pace">How much the thing moves through the water, or the water around it, from 0 to 1. Below 0, the
    /// thing stands and the river goes past it.</param>
    /// <param name="who">Always the same number for the same thing, so that its waves go on when the list changes.</param>
    public void Put(int number, Vector3 middle, Vector2 behind, float radius, float strength, float pace, int who)
    {
        if ((number + 1) * Values > _values.Length)
        {
            Array.Resize(ref _values, _values.Length * 2);
        }
        var size = radius * Room;
        ReadOnlySpan<float> one =
        [
            behind.Y * size, 0, behind.X * size, middle.X,
            0, size, 0, middle.Y + Lift,
            -behind.X * size, 0, behind.Y * size, middle.Z,
            1 / Room, strength, pace, SoftNoise.Hash(who, 3, 251),
        ];
        one.CopyTo(_values.AsSpan(number * Values));
    }

    /// <summary>Shows the first things of the list.</summary>
    public void Send(int count)
    {
        if (Multimesh.InstanceCount != Count)
        {
            Multimesh.InstanceCount = Count;
        }
        if (count > 0)
        {
            Multimesh.Buffer = _values;
        }
        Multimesh.VisibleInstanceCount = count;
    }
}
