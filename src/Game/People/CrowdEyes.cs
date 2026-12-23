using System.Numerics;
using Terra.Play.Work;
using Spin = System.Numerics.Quaternion;

namespace Terra.Game.People;

/// <summary>The own arms of the player, when the camera is at the eyes of a person.</summary>
public sealed partial class Crowd
{
    private const float EyeHeight = 1.58f; // of the model
    private const float AimSpeed = 4; // from the look of the player to the work, in parts of a second

    // The arms before the eyes are this much higher and farther than in life, in metres.
    private static readonly Vector3 Arms = new(0, 0.26f, 0.26f);
    private static readonly Vector3 LoadedArms = new(0, 0.23f, 0.42f);
    private float _aim;
    private (Vector3 Place, Spin Turn) _own;

    // The arms get their own row after the people, because the shadow of the same person keeps the true arms.
    private void ShowOwnArms(int floats)
    {
        var number = _people.FindIndex(person => person.View.Id == AtEyes);
        if (number < 0 || _people[number].Level.Now < 0)
        {
            return;
        }
        var person = _people[number];
        _own = BeforeEyes(person);
        var row = _rows.AsSpan(_people.Count * floats, floats);
        _rows.AsSpan(number * floats, floats).CopyTo(row);
        var camera = GetViewport().GetCamera3D().GlobalTransform;
        foreach (var isLeft in (bool[])[true, false])
        {
            var beside = OwnArm.Shoulder(isLeft);
            var shoulder = camera * new Godot.Vector3(beside.X, beside.Y, beside.Z);
            var own = Vector3.Transform(new Vector3(shoulder.X, shoulder.Y, shoulder.Z) - _own.Place, Spin.Conjugate(_own.Turn)) / person.Scale;
            _models.Rig.Reach(isLeft ? Bones.LeftArm : Bones.RightArm, own, person.Joints, row);
        }
    }

    // The arms hang from the camera, a little higher and farther than in life. Else the player would never see them.
    private (Vector3 Place, Spin Turn) BeforeEyes(Person person)
    {
        var camera = GetViewport().GetCamera3D().GlobalTransform;
        var way = -camera.Basis.Z;
        var look = Spin.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(way.X, way.Z))
            * Spin.CreateFromAxisAngle(Vector3.UnitX, -MathF.Asin(Math.Clamp(way.Y, -1, 1)));

        // The hands stay at the work before the body, also when the player looks to the side.
        var isWorking = person.View.IsAtWork;
        _aim = Math.Clamp(_aim + ((isWorking ? 1 : -1) * (float)_step * AimSpeed), 0, 1);
        var turn = Spin.Slerp(look, Spin.CreateFromAxisAngle(Vector3.UnitY, person.Turn), _aim * _aim * (3 - (2 * _aim)));
        var hang = Vector3.Lerp(person.View.Load == Load.None ? Arms : LoadedArms, Gear.ArmsBeforeEyes(person), person.Fights);
        var eye = new Vector3(camera.Origin.X, camera.Origin.Y, camera.Origin.Z);
        return (eye + Vector3.Transform((hang - new Vector3(0, EyeHeight, 0)) * person.Scale, turn), turn);
    }
}
