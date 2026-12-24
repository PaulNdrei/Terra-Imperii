using System.Numerics;

namespace Terra.Play.Herding;

/// <summary>One sheep of the picture.</summary>
public sealed class Sheep
{
    public Vector2 At { get; internal set; }

    /// <summary>The way that it looks.</summary>
    public Vector2 Ahead { get; internal set; } = Vector2.UnitY;

    /// <summary>In metres of a second.</summary>
    public float Speed { get; internal set; }

    /// <summary>The head is down, to eat or to drink.</summary>
    public bool Eats { get; internal set; }

    internal Vector2 Place { get; set; }

    internal float Lag { get; set; }

    internal float Wait { get; set; }

    /// <summary>Where it was at the last look, and the seconds since then. One that does not come forward stops for a while.</summary>
    internal (Vector2 At, float Seconds) Mark { get; set; }

    internal float Stays { get; set; }

    /// <summary>It wants to go to another place.</summary>
    public bool Goes { get; internal set; }

    /// <summary>It lies down in the yard.</summary>
    public bool Rests { get; internal set; }

    /// <summary>The picture says it: an animal that lies or eats does not go before it stands.</summary>
    public bool MayGo { get; set; } = true;

    /// <summary>The number of the point on the way of the flock where it goes, or -1.</summary>
    internal int Point { get; set; } = -1;
}
