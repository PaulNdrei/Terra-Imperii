using System.Numerics;
using Terra.Game.People;

namespace Terra.Game.Animals;

/// <summary>The bones of one leg. The toe is the last one, and it stands on the ground.</summary>
internal readonly record struct Leg(int Upper, int Lower, int Cannon, int Toe)
{
    /// <summary>Bends the leg at the knee or the elbow, so that the toe comes to another place. The toe keeps its turn.</summary>
    public void Reach(Span<Joint> joints, Vector3 to)
    {
        var (top, knee, toe) = (joints[Upper].Place, joints[Lower].Place, joints[Toe].Place);
        var (thigh, shin) = (top - knee, toe - knee);
        var (a, b) = (thigh.Length(), shin.Length());
        var far = Math.Clamp(Vector3.Distance(top, to), MathF.Abs(a - b) * 1.02f, (a + b) * 0.998f);
        var axis = Vector3.Cross(thigh, shin);
        axis = axis.LengthSquared() > 1e-9f ? Vector3.Normalize(axis) : Vector3.UnitX;
        var now = MathF.Acos(Math.Clamp(Vector3.Dot(thigh, shin) / (a * b), -1, 1));
        var wanted = MathF.Acos(Math.Clamp(((a * a) + (b * b) - (far * far)) / (2 * a * b), -1, 1));
        var bend = Quaternion.CreateFromAxisAngle(axis, wanted - now);
        var aim = Between(knee + Vector3.Transform(shin, bend) - top, to - top);
        var whole = aim * bend;
        var newKnee = top + Vector3.Transform(knee - top, aim);
        joints[Upper] = new(top, aim * joints[Upper].Turn);
        joints[Lower] = new(newKnee, whole * joints[Lower].Turn);
        joints[Cannon] = new(newKnee + Vector3.Transform(joints[Cannon].Place - knee, whole), whole * joints[Cannon].Turn);
        joints[Toe] = joints[Toe] with { Place = newKnee + Vector3.Transform(shin, whole) };
    }

    private static Quaternion Between(Vector3 from, Vector3 to)
    {
        (from, to) = (Vector3.Normalize(from), Vector3.Normalize(to));
        var turn = new Quaternion(Vector3.Cross(from, to), 1 + Vector3.Dot(from, to));
        return turn.LengthSquared() < 1e-8f ? Quaternion.Identity : Quaternion.Normalize(turn);
    }
}
