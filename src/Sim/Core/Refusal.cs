namespace Terra.Sim.Core;

/// <summary>Why the rules refuse an order or an action. The screen has one text for each.</summary>
public enum Refusal : byte
{
    None,

    // A place for a building.
    OutsideTheMap,
    Water,
    TooSteep,
    NeedsStone,
    NotFertile,
    SomethingInTheWay,

    /// <summary>No rule uses it now: people cut the trees of a site before they build.</summary>
    TreesInTheWay,
    GoodsInTheWay,
    NoWayIn,
    BlocksAnEntrance,
    FieldInParts,
    TooFarFromTheFarm,
    TooLarge,

    // An action or an order.
    Gone,
    TooFar,
    HandsFull,
    HandsEmpty,
    NothingThere,
    NoRoom,
    WrongPlace,
    NotReady,
    NoJobs,
    TooYoung,

    /// <summary>The order has a missing part or an unknown value. Only another computer can send one.</summary>
    Malformed,

    /// <summary>The player controls this body directly.</summary>
    UnderControl,

    /// <summary>The person is on the way out of the city for ever.</summary>
    LeavesTheCity,

    /// <summary>It belongs to another city.</summary>
    NotOurs,

    /// <summary>No healthy, rested person has free hands.</summary>
    NobodyCanGo,

    /// <summary>Nobody in the city knows how to make this building. See <c>Sim.Knowledge</c>.</summary>
    NotKnown,

    /// <summary>The person has too little breath for this movement of combat.</summary>
    OutOfBreath,

    /// <summary>A canal does not touch the river or another canal.</summary>
    CanalNeedsWater,

    /// <summary>The ground of a canal rises too far above the water that comes to it.</summary>
    WaterCannotClimb,
}
