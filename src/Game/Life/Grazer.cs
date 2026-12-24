using Godot;
using Terra.Play.Life;

namespace Terra.Game.Life;

/// <summary>One animal of a herd: see <see cref="Grazers"/>.</summary>
internal sealed class Grazer(Habit habit)
{
    public Habit Habit => habit;
    public Vector2 At { get; set; }
    public Vector2 Goal { get; set; }
    public float Heading { get; set; }
    public float Speed { get; set; }
    public float Size { get; set; } = 1;
    public float Beat { get; set; }
    public float Down { get; set; }
    public float Wait { get; set; }
    public Flight Flight { get; } = new();

    /// <summary>The direction away from the danger, and the seconds until it looks for a free way again.</summary>
    public Vector2 Away { get; set; }

    /// <summary>Where it was when it looked for a way.</summary>
    public Vector2 Mark { get; set; }

    /// <summary>No way is free.</summary>
    public bool IsStuck { get; set; }
    public float Turns { get; set; }
    public Patience Patience { get; } = new();

    /// <summary>Between 4 and 0, the animal looks at the `Danger`. Above 4, it did not hear it yet.</summary>
    public float Alarm { get; set; } = -15;
    public Vector2 Danger { get; set; }

    /// <summary>How far the head turns to the left, in radians.</summary>
    public float Look { get; set; }
    public (float Left, float Right) Ears { get; set; }
    public (float Left, float Right) EarGoals { get; set; }
    public float EarWait { get; set; }
}
