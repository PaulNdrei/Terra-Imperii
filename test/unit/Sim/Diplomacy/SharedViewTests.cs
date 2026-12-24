using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Sight;
using Terra.Sim.Tests.Cities;
using Xunit;

namespace Terra.Sim.Tests.Diplomacy;

// A deal between friends: each city sees what the other one sees.
public sealed class SharedViewTests
{
    private const int Ours = Ownership.FirstCity;
    private const int Day = Calendar.TicksPerDay;
    private static readonly (Good, int)[] Full = [(Good.Wood, 60), (Good.Bread, 60), (Good.Grain, 30)];

    private static (SmallTown Town, int City, Entity OurStore, Entity Theirs) Friends(int trust = 38, Vision? vision = null)
    {
        var (town, city, ours, theirs) = Neighbors.Two(Full, [(Good.Bread, 60)]);
        town.Meet(city, new RelationReason(RelationPart.Trust, RelationCause.Helped, trust * 10));
        Sights.Begin(town.World, vision ?? new(IsMapKnown: true, HasFog: true));
        return (town, city, ours, theirs);
    }

    private static (View Ours, View Theirs) Views(SmallTown town, int city, Entity ourStore, Entity theirStore) =>
        (Sights.Of(town.World, Ours, theirStore), Sights.Of(town.World, city, ourStore));

    private static bool IsShared(SmallTown town) => town.World.All<SharedView>().Count > 0;

    [Fact]
    public void A_friend_offers_the_view_for_goods_and_it_ends_after_its_time_for_both_cities()
    {
        var (town, city, ours, theirs) = Friends();
        town.Answer(Purpose.OfferView, Choice.Pay, 3 * Day);
        Assert.True(IsShared(town));
        town.Run(2 * SightSystem.Round);
        Assert.Equal((View.Seen, View.Seen), Views(town, city, ours, theirs));
        Assert.Contains(town.World.All<Notice>(), item => item.Component.Kind == NoticeKind.ViewShared);
        var deal = town.World.All<SharedView>().Single();
        Assert.InRange(deal.Component.Until - town.World.Now, SharedViews.Lasts - 100, SharedViews.Lasts);
        town.World.Set(deal.Entity, deal.Component with { Until = town.World.Now + 50 });
        town.Run(50 + (3 * SightSystem.Round));
        Assert.False(IsShared(town));
        Assert.Equal((View.Remembered, View.Remembered), Views(town, city, ours, theirs));
        Assert.Contains(town.World.All<Notice>(), item => item.Component.Kind == NoticeKind.ViewEnded);
    }

    [Theory]
    [InlineData(20, true)]
    [InlineData(38, false)]
    public void Nobody_offers_the_view_without_trust_or_without_fog(int trust, bool hasFog)
    {
        var (town, _, _, _) = Friends(trust, new(IsMapKnown: true, hasFog));
        for (var i = 0; i < 2 * Day; i += 100)
        {
            town.Run(100);
            Assert.DoesNotContain(town.World.All<Journey>(), item => item.Component.Purpose == Purpose.OfferView);
        }
    }

    [Theory]
    [InlineData("order")]
    [InlineData("doors")]
    [InlineData("empty")]
    public void The_view_ends_with_an_order_with_closed_doors_or_when_nobody_lives_there(string reason)
    {
        var (town, city, ours, theirs) = Friends();
        SharedViews.Begin(town.World, city, Ours);
        town.Run(2 * SightSystem.Round);
        Assert.Equal((View.Seen, View.Seen), Views(town, city, ours, theirs));
        var trust = town.Feels(city).Trust;
        switch (reason)
        {
            case "order":
                town.Order(new EndAgreement(town.World.All<SharedView>().Single().Entity.Id));
                town.Run(1);
                Assert.True(town.Feels(city).Trust < trust);
                break;
            case "doors":
                Outcomes.Close(town.World, city, Ours);
                break;
            default:
                foreach (var (person, _) in Ownership.All<Citizen>(town.World, city))
                {
                    town.World.Destroy(person);
                }
                break;
        }
        town.Run(3 * SightSystem.Round);
        Assert.False(IsShared(town));
        Assert.Equal((View.Remembered, View.Remembered), Views(town, city, ours, theirs));
    }

    [Fact]
    public void Each_city_learns_at_the_start_what_the_other_one_knew_and_who_told_it()
    {
        var (town, city, ours, theirs) = Friends();
        SharedViews.Begin(town.World, city, Ours);
        town.Run(2 * SightSystem.Round);
        Assert.Equal(Teller.Friend, Sights.Buildings(town.World, city).Single(item => item.Id == ours.Id).Told);
        Assert.DoesNotContain(Sights.Buildings(town.World, city), item => item.City == city);
        Assert.Equal(60, Outlook.Stores(town.World, city, Ours)!.Held[Good.Wood]);
        Assert.Equal(Teller.Friend, Sights.Buildings(town.World, Ours).Single(item => item.Id == theirs.Id).Told);
    }

    [Fact]
    public void A_loaded_game_keeps_the_shared_view_and_the_news_of_the_travellers()
    {
        var (town, city, _, _) = Friends();
        SharedViews.Begin(town.World, city, Ours);
        town.Until(() => town.World.All<StoreNews>().Count > 0, 2 * Day);
        var loaded = SaveFile.Read(SaveFile.Write(town.World, new SaveHeader(), []), GameRules.Systems());
        for (var i = 0; i < Day; i++)
        {
            town.World.Tick();
            loaded.Tick();
        }
        Assert.Equal(town.World.StateHash(), loaded.StateHash());
    }
}
