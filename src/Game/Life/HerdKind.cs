using Godot;
using Terra.Game.Audio;

namespace Terra.Game.Life;

/// <summary>
/// What makes a deer different from a rabbit. Lengths are metres and speeds are metres in a second. `Reach` is from the
/// middle to the nose. `Models` has the model of each animal, and without it all have the `Shape`.
/// </summary>
internal sealed record HerdKind(int Count, float Fear, float Walk, float Run, float Steps, float Apart, float Lowest, float Reach, float Small, float Large, string[]? Models = null, Mesh? Shape = null, Vector3 Neck = default, Sound? Flight = null)
{
    public static HerdKind Deer => new(6, 20, 0.95f, 9.5f, 4.6f, 4.5f, 1, 1.15f, 0.94f, 1.06f, ["Stag", "Doe", "Doe", "Fawn", "Doe", "Fawn"], Flight: Sound.Hooves);

    public static HerdKind Rabbits => new(6, 11, 1.1f, 7, 9, 2.2f, 0.4f, 0.32f, 1, 1.3f, Shape: CreatureMeshes.Rabbit(), Neck: new(0, 0.2f, -0.1f));
}
