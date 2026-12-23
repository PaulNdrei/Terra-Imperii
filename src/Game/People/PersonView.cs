using Godot;

namespace Terra.Game.People;

/// <summary>What a person does. The crowd chooses the arms for a load or a long tool by itself.</summary>
public enum Move : byte
{
    Idle,
    IdleFold,
    Walk,
    Run,
    Talk,
    Cheer,
    Sit,
    Eat,

    /// <summary>On the back. The place is the middle of the body, and the feet are to its front.</summary>
    Sleep,
    Chop,
    DigStone,
    Hammer,
    Hoe,
    Sow,
    Harvest,
    DrawWater,
    Knead,

    /// <summary>Lifts a load from the ground in front. Give the load from the start.</summary>
    Take,

    /// <summary>Puts a load on the ground in front. Give the load until the end.</summary>
    Put,

    /// <summary>Falls dead, and stays on the ground.</summary>
    Die,

    /// <summary>Pushes the beam of a mill, at the height of the chest.</summary>
    Grind,
}

/// <summary>What the right hand holds.</summary>
public enum Tool : byte
{
    None,
    Axe,
    Pick,
    Hammer,
    Hoe,
    Sickle,
    Bucket,
    Bread,

    /// <summary>The rope of a well. A person who draws water gets it with no other tool.</summary>
    Rope,
}

/// <summary>What the arms or the right shoulder carry.</summary>
public enum Load : byte
{
    None,
    Log,
    Sack,
    Amphora,
    Block,
    Basket,
    BreadBasket,
}

/// <summary>One person at one tick of the rules.</summary>
/// <param name="Id">The same number for the same person in each tick.</param>
/// <param name="Place">Where the feet are, in metres.</param>
/// <param name="Turn">The direction in radians, around the up axis. 0 looks to +Z.</param>
/// <param name="Look">The body, the clothes and the colors.</param>
/// <param name="Move">What the person does.</param>
/// <param name="Progress">
/// How far the move is. For take, put and die: from 0 to 1. For the others: the number of strokes, so that a hit can
/// be at the same moment as in the rules: the tool hits at each whole number. Without it, the crowd uses its own clock.
/// </param>
/// <param name="Tool">In the right hand.</param>
/// <param name="Load">In the arms or on the shoulder.</param>
public readonly record struct PersonView(
    int Id,
    Vector3 Place,
    float Turn,
    Look Look,
    Move Move,
    float? Progress = null,
    Tool Tool = Tool.None,
    Load Load = Load.None)
{
    /// <summary>The hands work at one place before the body.</summary>
    public bool IsAtWork => Move is Move.Chop or Move.DigStone or Move.Hammer or Move.Hoe or Move.Sow
        or Move.Harvest or Move.DrawWater or Move.Knead or Move.Grind;
}
