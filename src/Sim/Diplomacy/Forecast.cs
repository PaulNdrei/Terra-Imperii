using Terra.Sim.Citizens;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Sim.Diplomacy;

/// <summary>
/// What an answer or a gift changes, before the player decides. It runs the real rules on a copy of the world, so it is
/// never different from them.
/// </summary>
/// <param name="Trust">The change of the trust.</param>
/// <param name="Fear">The change of the fear.</param>
/// <param name="Grievances">The change of all grievances.</param>
/// <param name="ClosesDoors">The city ends all trade and help.</param>
/// <param name="OpensDoors">The city trades and helps again.</param>
public sealed record Forecast(int Trust, int Fear, int Grievances, bool ClosesDoors, bool OpensDoors)
{
    /// <summary>The answer to a messenger who waits.</summary>
    public static Forecast Of(World world, Entity messenger, Choice choice)
    {
        var journey = world.Get<Journey>(messenger);
        var city = Ownership.Of(world, messenger);
        return After(world, city, journey.Host, copy =>
        {
            if (Journey.TakesGoods(choice))
            {
                copy.Set(messenger, Hands.Empty with { Load = journey.Gets.Good, Amount = journey.Gets.Amount });
            }
            Outcomes.Home(copy, city, messenger, journey with { Answer = choice });
        });
    }

    /// <summary>A gift of the first city that arrives.</summary>
    public static Forecast OfGift(World world, int city, Load gift) =>
        After(world, city, Ownership.FirstCity, copy => Outcomes.Delivered(
            copy, Ownership.FirstCity, new(city, Purpose.BringGift, 0, Stage.Deliver, world.Now, gift, Load.None)));

    /// <summary>What one person of the first city can carry as a gift, or null when the stores have none of it.</summary>
    public static Load? GiftOf(World world, Good good) =>
        Math.Min(Market.Most(good), JourneySteps.InStores(world, Ownership.FirstCity, good)) is > 0 and var amount ? new(good, amount) : null;

    private static Forecast After(World world, int city, int host, Action<World> happens)
    {
        var copy = world.Copy([]);
        happens(copy);
        var (before, after) = (Relations.Of(world, city, host), Relations.Of(copy, city, host));
        return new(
            after.Trust - before.Trust,
            after.Fear - before.Fear,
            Diplomacy.Grievances.Total(copy, city, host) - Diplomacy.Grievances.Total(world, city, host),
            before.Stance == Stance.Open && after.Stance == Stance.Closed,
            before.Stance == Stance.Closed && after.Stance == Stance.Open);
    }
}
