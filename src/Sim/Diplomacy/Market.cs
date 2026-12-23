using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;

namespace Terra.Sim.Diplomacy;

/// <summary>What a city lacks, what it can give, and what is fair.</summary>
internal static class Market
{
    /// <summary>A city keeps food for this time before it sells any, in hundredths of a day.</summary>
    private const int FoodToSell = 450;
    /// <summary>A winter has one day, and the wood must also build. In hundredths of a day.</summary>
    private const int FuelToSell = 180;
    private const int Carriers = 2;

    /// <summary>In percent of what the city wants to have.</summary>
    private const int Plenty = 130;

    private static readonly Good[] Goods = [Good.Wood, Good.Stone, Good.Grain, Good.Bread];

    /// <summary>What one unit is worth. The numbers follow the work behind it.</summary>
    public static int Value(Good good) => good switch
    {
        Good.Wood => 6,
        Good.Stone => 7,
        Good.Grain or Good.Flour => 6,
        Good.Bread => 2,
        Good.Tool => 15,
        _ => 1,
    };

    /// <summary>
    /// The exchange that helps this city most, or null. The messengers have eyes: they ask only for what the store of the
    /// other city shows.
    /// </summary>
    public static Agreement? Offer(World world, int city, int partner, int trust)
    {
        var open = world.All<Agreement>().Where(item => item.Component.Carrier == city && item.Component.Partner == partner).ToArray();
        var needs = Goods.Select(good => (Good: good, Share: Share(world, city, good))).ToArray();
        var want = needs.Where(item => JourneySteps.InStores(world, partner, item.Good) >= 6 * Most(item.Good)
                && open.All(deal => deal.Component.Takes.Good != item.Good && deal.Component.Brings.Good != item.Good))
            .OrderBy(item => item.Share).ThenBy(item => item.Good).FirstOrDefault();
        var give = needs.Where(item => item.Share >= Plenty && JourneySteps.InStores(world, city, item.Good) >= 2 * Carriers * Most(item.Good)
                && open.All(deal => deal.Component.Takes.Good != item.Good))
            .OrderByDescending(item => item.Share).ThenBy(item => item.Good).FirstOrDefault();
        if (want.Good == Good.None || give.Good == Good.None || give.Good == want.Good || give.Share - want.Share < 50)
        {
            return null;
        }
        // A friend gets a better price, and a stranger a worse one.
        var takes = Most(want.Good);
        var worth = takes * Value(want.Good) * (100 + Math.Clamp(trust / 2, -20, 20)) / 100;
        var brings = (worth + (Value(give.Good) / 2)) / Value(give.Good);
        if (brings > Most(give.Good))
        {
            brings = Most(give.Good);
            takes = Math.Max(1, brings * Value(give.Good) / Value(want.Good));
        }
        return new(city, partner, new(give.Good, Math.Max(1, brings)), new(want.Good, takes), Carriers, false, world.Now, 0, 0);
    }

    /// <summary>The city can send this today and still live well.</summary>
    public static bool CanSend(World world, int city, Load load) =>
        JourneySteps.InStores(world, city, load.Good) >= load.Amount && Share(world, city, load.Good) >= 100;

    /// <summary>
    /// The payment for a building: as much as one person carries of the good that is most useful here, out of those that
    /// the other city has.
    /// </summary>
    public static Load Price(World world, int city, int payer)
    {
        var good = Goods.OrderByDescending(item => JourneySteps.InStores(world, payer, item) >= Most(item))
            .ThenBy(item => Share(world, city, item)).ThenBy(item => item).First();
        return new(good, Most(good));
    }

    /// <summary>The food that the other city can spare most easily.</summary>
    public static Load Meal(World world, int giver)
    {
        var hasBread = JourneySteps.InStores(world, giver, Good.Bread) >= Most(Good.Bread);
        return hasBread || JourneySteps.InStores(world, giver, Good.Grain) < Most(Good.Grain) ? new(Good.Bread, Most(Good.Bread)) : new(Good.Grain, Most(Good.Grain));
    }

    /// <summary>A small present from the fullest shelf.</summary>
    public static Load Present(World world, int giver)
    {
        var good = Goods.OrderByDescending(item => JourneySteps.InStores(world, giver, item) * 10 / Most(item)).ThenBy(item => item).First();
        return new(good, Math.Max(1, Most(good) / 2));
    }

    /// <summary>One load of a normal adult.</summary>
    public static int Most(Good good) => Hands.Empty.Room(good, 45);

    // What the city has, in percent of what it wants to have.
    private static int Share(World world, int city, Good good)
    {
        return good switch
        {
            Good.Bread or Good.Grain => Pantry.FoodDays(world, 0, city) * 100 / FoodToSell,
            Good.Wood => Pantry.FuelDays(world, city) * 100 / FuelToSell,
            _ => Pantry.Count(world, city, good) * 100 / 30,
        };
    }
}
