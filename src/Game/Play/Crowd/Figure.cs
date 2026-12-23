using Godot;
using Terra.Sim.Goods;

namespace Terra.Game.Play.Crowd;

/// <summary>What the body does. A crowd picks its animation with it.</summary>
public enum Motion : byte
{
    Stand,
    Walk,
    Chop,
    Dig,
    Hammer,
    Sow,
    Reap,
    Lift,
    Grind,
    Bake,
    DrawWater,
}

public enum HeldTool : byte
{
    None,
    Axe,
    Pick,
    Sickle,
    Hammer,
}

/// <summary>How a person looks. It never changes, so the crowd can keep it.</summary>
public readonly record struct Look(bool IsWoman, bool IsChild, int Seed, float Height);

/// <summary>One person of this picture.</summary>
/// <param name="Id">The number of the entity.</param>
/// <param name="Place">The place of the feet, in metres.</param>
/// <param name="Direction">The turn around the vertical axis. With 0 the person looks to +Z.</param>
/// <param name="Look">The look.</param>
/// <param name="Motion">The animation.</param>
/// <param name="Progress">For a walk: the metres that the feet went. For work: the seconds since it began.</param>
/// <param name="Speed">The speed over the ground, in metres in a second of the game.</param>
/// <param name="Tool">The tool in the right hand.</param>
/// <param name="Load">The good in the arms, or None.</param>
/// <param name="Amount">The units of the load.</param>
public readonly record struct Figure(
    int Id, Vector3 Place, float Direction, Look Look, Motion Motion, float Progress, float Speed, HeldTool Tool, Good Load, int Amount);

/// <summary>Draws the people. The first one is <see cref="SimpleCrowd"/>. Another one can take its place.</summary>
public interface ICrowd
{
    void Show(IReadOnlyList<Figure> people);
}
