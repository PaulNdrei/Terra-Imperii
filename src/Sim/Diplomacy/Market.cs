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
    private const int StoneToSell = 30;

    /// <summary>Below this, a city is in need: nobody takes its food, and more carriers bring some.</summary>
    public const int LittleFood = 300;

    /// <summary>For people in need, a city also goes down to this.</summary>
    private const int FoodToHelp = 300;

    /// <summary>In percent of what the city wants to have. More than the most changes no decision.</summary>
    private const int Enough = 110;
    private const int MostShare = 300;

    /// <summary>With so much, a city can pay two different trades with the same good.</summary>
    private const int Plenty = 200;

    /// <summary>A trade must help both cities together at least so much, to be worth the walk.</summary>
    private const int LeastHelp = 60;
    private const int MostLoads = 12;
    private const int MostHelp = 4;

    private static readonly Good[] Goods = [Good.Wood, Good.Stone, Good.Grain, Good.Bread];

    /// <summary>What one unit is worth. A full load of each good is worth about the same, so both hands are full on both ways.</summary>
    public static int Value(Good good) => good switch
    {
        Good.Wood => 6,
        Good.Stone => 7,
        Good.Grain or Good.Flour => 4,
        Good.Bread => 1,
        Good.Tool => 15,
        _ => 1,
    };

    /// <summary>
    /// The exchange that helps both cities most, or null. The messengers have eyes: they know what the stores of the
    /// other city show.
    /// </summary>
    public static Agreement? Offer(World world, int city, int partner, int trust)
    {
        var open = world.All<Agreement>().Where(item => item.Component.Carrier == city && item.Component.Partner == partner)
            .Select(item => item.Component).ToArray();
        var goods = Goods.Select(good => (Good: good, Own: Share(world, city, good), Other: Share(world, partner, good))).ToArray();
        var best = (Give: Good.None, Want: Good.None, Help: LeastHelp - 1);
        foreach (var give in goods)
        {
            foreach (var want in goods)
            {
                var own = give.Own - want.Own;
                var help = own + want.Other - give.Other + (CanFeed(give.Good) ? MostShare : 0);
                if ((give.Own >= Enough || CanFeed(give.Good)) && want.Other >= Enough && (own >= -LeastHelp || CanFeed(give.Good)) && help > best.Help
                    && JourneySteps.InStores(world, city, give.Good) >= 3 * Most(give.Good)
                    && JourneySteps.InStores(world, partner, want.Good) >= 4 * Most(want.Good)
                    && open.All(deal => deal.Brings.Good != want.Good && deal.Takes.Good != give.Good
                        && (deal.Takes.Good != want.Good || (deal.Brings.Good != give.Good && want.Other >= Plenty))))
                {
                    best = (give.Good, want.Good, help);
                }
            }
        }
        bool CanFeed(Good good) => IsFood(good) && IsHungry(world, partner) && Pantry.FoodDays(world, 0, city) >= FoodToHelp;

        if (best.Give == Good.None)
        {
            return null;
        }
        // A friend gets a better price, and a stranger or the partner of a greedy city a worse one.
        var price = 100 + Math.Clamp(trust / 2, -20, 20) - ((Character.Of(world, city).Greed - 50) * 6 / 10);
        var takes = Most(best.Want);
        var brings = ((takes * Value(best.Want) * price / 100) + (Value(best.Give) / 2)) / Value(best.Give);
        if (brings > Most(best.Give))
        {
            takes = Math.Clamp(((takes * Most(best.Give)) + (brings / 2)) / brings, 1, takes);
            brings = Most(best.Give);
        }
        var offer = new Agreement(city, partner, new(best.Give, Math.Max(1, brings)), new(best.Want, takes), 1, false, world.Now, 0, 0);
        return offer with { Carriers = Math.Max(1, Party(world, offer)) };
    }

    /// <summary>
    /// The carriers who can go today. They take only half of what the other city shows, and nobody takes food from
    /// hungry people. One carrier goes also to an empty store, to ask for the goods of the agreement.
    /// </summary>
    public static int Party(World world, Agreement deal)
    {
        var (city, partner) = (deal.Carrier, deal.Partner);
        var people = Ownership.All<Needs>(world, city).Count;
        var theirs = Math.Max(1, JourneySteps.InStores(world, partner, deal.Takes.Good) / deal.Takes.Amount / 2);
        var usual = Math.Clamp(people / 10, 2, 7);
        if (deal.Owed > 0)
        {
            return Math.Min(Math.Min(deal.Owed, theirs), usual);
        }
        var isHungry = IsHungry(world, partner);
        if (isHungry && IsFood(deal.Takes.Good))
        {
            return 0;
        }
        var isUrgent = isHungry && IsFood(deal.Brings.Good) && Pantry.FoodDays(world, 0, city) >= FoodToHelp;
        if (!isUrgent && Share(world, city, deal.Brings.Good) < 100)
        {
            return 0;
        }
        var own = JourneySteps.InStores(world, city, deal.Brings.Good) / deal.Brings.Amount;
        return Math.Min(Math.Min(own, theirs), isUrgent ? Math.Clamp(people / 4, 3, 16) : usual);
    }

    public static bool IsHungry(World world, int city) => Pantry.FoodDays(world, 0, city) < LittleFood;

    /// <summary>The neighbor sells this, so its mayor makes more of it.</summary>
    public static bool Sells(World world, int city, params Good[] goods) => world.All<Agreement>().Any(item =>
        item.Component.IsAgreed && item.Component.Carrier == city && goods.Contains(item.Component.Brings.Good));

    public static bool IsFood(Good good) => Needs.FoodIn(good) > 0;

    /// <summary>
    /// The payment for a wrong, in full loads of the good that is most useful here, out of those that the other city
    /// has. It follows the grievance and the value of the place, and a greedy city asks for more.
    /// </summary>
    public static (Load Load, int Loads) Price(World world, int city, int payer, Grievance wrong)
    {
        var place = world.TryGet<Building>(new(wrong.Place), out var building) ? Grievances.Weight(building.Type) : 0;
        var loads = Math.Clamp((wrong.Points + place) * (50 + Character.Of(world, city).Greed) / 800, 1, MostLoads);
        var good = Goods.OrderByDescending(item => JourneySteps.InStores(world, payer, item) >= loads * Most(item))
            .ThenBy(item => Share(world, city, item)).ThenBy(item => item).First();
        return (new(good, Most(good)), loads);
    }

    /// <summary>The help that the other city can spare: at most half of what its stores show.</summary>
    public static (Load Load, int Loads) Help(World world, int giver, params Good[] goods)
    {
        var good = goods.OrderByDescending(item => JourneySteps.InStores(world, giver, item) / Most(item)).First();
        return (new(good, Most(good)), Math.Clamp(JourneySteps.InStores(world, giver, good) / Most(good) / 2, 1, MostHelp));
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
    private static int Share(World world, int city, Good good) => Math.Min(MostShare, good switch
    {
        Good.Bread or Good.Grain => Pantry.FoodDays(world, 0, city) * 100 / FoodToSell,
        Good.Wood => Pantry.FuelDays(world, city) * 100 / FuelToSell,
        _ => Pantry.Count(world, city, good) * 100 / StoneToSell,
    });
}
