using Terra.Game.Audio;

namespace Terra.Game.Life;

/// <summary>What makes a deer different from a rabbit. Lengths are metres and speeds are metres in a second.</summary>
/// <param name="Name">For the robot and for a hunt.</param>
/// <param name="Models">The model of each animal of the herd.</param>
/// <param name="Fear">They look at a person before this distance, and run away at 80 % of it.</param>
/// <param name="Shy">They run away when the camera is nearer. A small animal is hard to see, so it lets the player come near.</param>
/// <param name="Walk">The speed of a calm animal.</param>
/// <param name="Run">The speed of a flight.</param>
/// <param name="Apart">The room between two animals.</param>
/// <param name="Reach">From the middle to the nose.</param>
/// <param name="Flight">The sound of the flight.</param>
internal sealed record HerdKind(string Name, string[] Models, float Fear, float Shy, float Walk, float Run, float Apart, float Reach, Sound? Flight = null)
{
    public static HerdKind Deer => new("deer", ["Stag", "Doe", "Doe", "Fawn", "Doe", "Fawn"], 20, 20, 0.95f, 9.5f, 4.5f, 1.15f, Sound.Hooves);

    public static HerdKind Rabbits => new("rabbits", ["Rabbit", "Rabbit", "Kit", "Rabbit", "Kit", "Rabbit"], 11, 4.5f, 0.8f, 6.5f, 1.7f, 0.32f);
}
