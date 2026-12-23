using Godot;
using Spin = System.Numerics.Quaternion;
using Vector3 = System.Numerics.Vector3;

namespace Terra.Game.People;

/// <summary>Draws one kind of thing in the hands of people. Near the camera, a thing fades together with its person.</summary>
internal sealed class Things(Node parent, Mesh mesh, Material whole, Material fading, GeometryInstance3D.ShadowCastingSetting shadow = GeometryInstance3D.ShadowCastingSetting.On)
{
    private readonly Batch _whole = new(parent, mesh, whole, shadow);
    private readonly Batch _fading = new(parent, mesh, fading, shadow);

    public IEnumerable<Batch> All => [_whole, _fading];

    /// <summary>The number for a shader that leaves points out, for a person who goes away near the camera.</summary>
    public static float MarkOf(Person person) => 0.26f + ((1 - person.Shown) * 0.2f);

    public void Add(Person person, Vector3 place, Spin turn, Vector3 size)
    {
        if (person.Shown < 1)
        {
            _fading.Add(place, turn, size, fourth: MarkOf(person));
        }
        else
        {
            _whole.Add(place, turn, size);
        }
    }
}
