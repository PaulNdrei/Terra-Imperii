using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Sim.Diplomacy;

/// <summary>Why a person walks to another city.</summary>
public enum Purpose : byte
{
    // With words. The person waits for an answer.
    Greet,
    Complain,

    /// <summary>The last words before the city closes.</summary>
    Warn,
    OfferTrade,
    AskForFood,
    OfferPeace,

    // With goods only.
    Trade,
    BringGift,
}

/// <summary>What the other city can answer. Each purpose allows two or three of them.</summary>
public enum Choice : byte
{
    /// <summary>No answer yet, or none at all.</summary>
    None,
    Welcome,
    GiveGift,
    SendAway,
    Apologize,
    TakeAway,
    Pay,
    Accept,
    Refuse,
}

public enum Stage : byte
{
    /// <summary>Takes the goods at home.</summary>
    Load,
    Go,

    /// <summary>Stands at the store of the other city and waits for the answer.</summary>
    Wait,
    Deliver,
    Collect,
    Return,
}

/// <summary>Units of one good.</summary>
public sealed record Load(Good Good, int Amount)
{
    public static Load None { get; } = new(Good.None, 0);
}

/// <summary>A person on the way for the own city. It is a component of that person, who does nothing else.</summary>
/// <param name="Host">The city that the person visits.</param>
/// <param name="Purpose">Why.</param>
/// <param name="Subject">The building of a complaint or the agreement of a trade, or 0.</param>
/// <param name="Stage">How far the person is.</param>
/// <param name="Since">The tick when the stage began.</param>
/// <param name="Gives">The goods for the other city.</param>
/// <param name="Gets">The goods that the person takes home, if the other city agrees.</param>
/// <param name="Answer">The person knows it. The own city hears it when the person is home.</param>
public sealed record Journey(
    int Host, Purpose Purpose, int Subject, Stage Stage, long Since, Load Gives, Load Gets, Choice Answer = Choice.None)
{
    /// <summary>The key of the words that the person says, such as <c>message.Complain</c>.</summary>
    public string Key => $"message.{Purpose}";

    /// <summary>The answers that the player can choose from. The best manners come first.</summary>
    public IReadOnlyList<Choice> Choices => ChoicesOf(Purpose);

    public static IReadOnlyList<Choice> ChoicesOf(Purpose purpose) => purpose switch
    {
        Purpose.Greet => [Choice.Welcome, Choice.GiveGift, Choice.SendAway],
        Purpose.Complain => [Choice.TakeAway, Choice.Apologize, Choice.Refuse],
        Purpose.Warn => [Choice.TakeAway, Choice.Pay, Choice.Refuse],
        Purpose.OfferTrade or Purpose.OfferPeace => [Choice.Accept, Choice.Refuse],
        Purpose.AskForFood => [Choice.GiveGift, Choice.Refuse],
        _ => [],
    };

    /// <summary>With this answer, the person takes the goods home.</summary>
    internal static bool TakesGoods(Choice answer) => answer is Choice.GiveGift or Choice.Pay;
}

/// <summary>
/// An agreement of trade. Each morning, carriers of the first city bring goods and take others home. It goes on until
/// one side ends it. It is the component of its own entity.
/// </summary>
/// <param name="Carrier">The city that sends the carriers.</param>
/// <param name="Partner">The other city.</param>
/// <param name="Brings">What one carrier brings.</param>
/// <param name="Takes">What one carrier takes home.</param>
/// <param name="Carriers">The people on each trip.</param>
/// <param name="IsAgreed">The partner said yes. Until then, it is only an offer.</param>
/// <param name="Next">No trip starts before this tick.</param>
/// <param name="Done">The number of good exchanges.</param>
/// <param name="Missed">The visits in a row for which the partner had no goods or no room.</param>
public sealed record Agreement(
    int Carrier, int Partner, Load Brings, Load Takes, int Carriers, bool IsAgreed, long Next, int Done, int Missed);
