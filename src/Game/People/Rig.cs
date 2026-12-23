using System.Numerics;

namespace Terra.Game.People;

/// <summary>A place and a turn, in the space of the body.</summary>
internal readonly record struct Joint(Vector3 Place, Quaternion Turn);

/// <summary>Finds where the bones are, and writes them as the rows that the shader reads.</summary>
internal sealed class Rig
{
    /// <summary>Three texels for each bone that moves skin: a matrix of 3 rows and 4 columns.</summary>
    public const int FloatsForBones = Bones.Skinned * 12;

    private readonly int[] _parents;
    private readonly Vector3[] _rests;
    private readonly Vector3[] _offsets;

    public Rig(int[] parents, Vector3[] rests)
    {
        (_parents, _rests) = (parents, rests);
        _offsets = [.. rests.Select((rest, i) => parents[i] < 0 ? rest : rest - rests[parents[i]])];
    }

    /// <summary>`joints` gets each bone, and `floats` the matrices of the skin.</summary>
    public void Solve(Pose pose, Span<Joint> joints, Span<float> floats)
    {
        joints[0] = new Joint(pose.Places[0], pose.Turns[0]);
        for (var i = 1; i < Bones.Count; i++)
        {
            var parent = joints[_parents[i]];
            var offset = i switch
            {
                Bones.Tool => pose.Places[1],
                Bones.Load => pose.Places[2],
                _ => _offsets[i],
            };
            joints[i] = new Joint(parent.Place + Vector3.Transform(offset, parent.Turn), parent.Turn * pose.Turns[i]);
        }
        for (var i = 0; i < Bones.Skinned; i++)
        {
            var (place, turn) = joints[i];
            var move = place - Vector3.Transform(_rests[i], turn);
            var x = Vector3.Transform(Vector3.UnitX, turn);
            var y = Vector3.Transform(Vector3.UnitY, turn);
            var z = Vector3.Transform(Vector3.UnitZ, turn);
            ReadOnlySpan<float> rows = [x.X, y.X, z.X, move.X, x.Y, y.Y, z.Y, move.Y, x.Z, y.Z, z.Z, move.Z];
            rows.CopyTo(floats[(i * 12)..]);
        }
    }
}
