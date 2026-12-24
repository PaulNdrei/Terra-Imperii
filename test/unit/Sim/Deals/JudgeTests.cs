using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Sight;
using Terra.Sim.Tests.Cities;
using Xunit;

namespace Terra.Sim.Tests.Deals;

// What a neighbor answers to a deal, what it proposes on its own, and its last demand.
public sealed class JudgeTests
{
    private const int Day = DealTown.Day;
    private static readonly DealParts None = DealParts.None;

    private static DealParts Parts(params DealPart[] parts) => new(parts);

    [Fact]
    public void Our_messenger_walks_there_and_brings_the_answer_home()
    {
        var town = new DealTown();
        Outcomes.Close(town.World, town.City, 0);
        Wrong(town, GrievanceCause.Trees, 24);
        town.Town.Order(new ProposeDeal(town.City, Parts(DealPart.Goods(Good.Wood, 6)), Parts(DealPart.Peace)));
        town.Run(2);
        var person = town.World.All<Journey>().Single(item => item.Component.Purpose == Purpose.Propose).Entity;
        Assert.Equal(0, Ownership.Of(town.World, person));
        Assert.Null(DealTalks.LastReply(town.World, town.City, 0));
        town.Until(() => town.World.Get<Journey>(person).Answer != Choice.None, Day);
        // They agreed, but we do not know it yet.
        Assert.Equal(Choice.Accept, town.World.Get<Journey>(person).Answer);
        Assert.Equal(DealState.Offered, Assert.Single(town.World.All<Deal>()).Component.State);
        Assert.Null(DealTalks.LastReply(town.World, town.City, 0));
        town.Until(() => !town.World.Has<Journey>(person), Day);
        Assert.Equal(DealState.Agreed, Assert.Single(town.World.All<Deal>()).Component.State);
        Assert.Equal(Stance.Open, town.Feels.Stance);
        Assert.True(town.IsNews(NoticeKind.DealAgreed));
        Assert.Equal(Objection.None, DealTalks.LastReply(town.World, town.City, 0)!.Why);
    }

    [Fact]
    public void A_low_offer_gets_a_price_and_that_price_is_enough()
    {
        var town = new DealTown();
        Outcomes.Close(town.World, town.City, 0);
        Wrong(town, GrievanceCause.Trees, 30);
        Propose(town, Parts(DealPart.Goods(Good.Wood, 1)), Parts(DealPart.Peace));
        Assert.Empty(town.World.All<Deal>());
        Assert.Equal(Stance.Closed, town.Feels.Stance);
        Assert.True(town.IsNews(NoticeKind.DealRefused));
        var reply = DealTalks.LastReply(town.World, town.City, 0)!;
        Assert.Equal((Objection.TooLittle, true), (reply.Why, reply.IsCounter));
        Assert.True(reply.Gives.Items.Sum(part => part.Loads) > 1);
        Assert.Equal(DealKind.Peace, reply.Gets.Items.Single().Kind);
        Propose(town, reply.Gives, reply.Gets);
        Assert.Equal(DealState.Agreed, Assert.Single(town.World.All<Deal>()).Component.State);
    }

    [Fact]
    public void Land_that_comes_back_is_a_part_of_the_price()
    {
        var town = new DealTown();
        var house = town.Guest(true);
        Outcomes.Close(town.World, town.City, 0);
        var peace = Parts(DealPart.Peace);
        Assert.Equal(Objection.None, DealJudge.Of(town.World, town.City, 0, peace, Parts(DealPart.Land(house.Id))).Why);
        Assert.Equal(Objection.TooLittle, DealJudge.Of(town.World, town.City, 0, peace, None).Why);
        // To keep the place costs goods.
        var keep = DealJudge.Of(town.World, town.City, 0, Parts(DealPart.Land(house.Id)), None);
        Assert.Equal(Objection.TooLittle, keep.Why);
        Assert.True(keep.Wants!.Items.Sum(part => part.Loads) >= 3);
    }

    [Fact]
    public void A_neighbor_gives_nothing_for_nothing_and_a_friend_pays_less()
    {
        var town = new DealTown();
        var family = Parts(DealPart.Goods(Good.Wood, 6));
        Assert.Equal(Objection.TooLittle, DealJudge.Of(town.World, town.City, 0, Parts(DealPart.Goods(Good.Wood, 2)), None).Why);
        var price = DealJudge.Of(town.World, town.City, 0, family, None).Wants!.Items.Sum(part => part.Loads);
        Relations.Remember(town.World, town.City, 0, RelationPart.Trust, RelationCause.Welcome, 40);
        Assert.True(DealJudge.Of(town.World, town.City, 0, family, None).Wants!.Items.Sum(part => part.Loads) < price);
    }

    [Fact]
    public void It_says_why_it_cannot_agree()
    {
        var town = new DealTown(theirs: [(Good.Bread, 90)], hasKnowledge: true);
        town.Run(1);
        Objection Why(DealParts gives, DealParts gets) => DealJudge.Of(town.World, town.City, 0, gives, gets).Why;
        Assert.Equal(Objection.WeCannot, Why(Parts(DealPart.Goods(Good.Stone, 1)), Parts(DealPart.Peace)));
        Assert.Equal(Objection.YouCannot, Why(None, Parts(DealPart.Goods(Good.Grain, 12))));
        Assert.Equal(Objection.NoHome, Why(None, Parts(DealPart.Family)));
        Assert.Equal(Objection.Useless, Why(None, Parts(DealPart.Teach(Piece.Weights))));
        Assert.Equal(Objection.WeCannot, Why(Parts(DealPart.View), Parts(DealPart.Peace)));
        var piece = DealRules.Lessons(town.World, town.City, 0).First();
        Assert.Equal(Objection.TooLittle, Why(Parts(DealPart.Teach(piece)), Parts(DealPart.Peace)));
        Relations.Remember(town.World, town.City, 0, RelationPart.Trust, RelationCause.Attacked, -10);
        Assert.Equal(Objection.Distrust, Why(Parts(DealPart.Teach(piece)), Parts(DealPart.Peace)));
    }

    [Fact]
    public void Only_one_messenger_and_two_deals_at_a_time()
    {
        var town = new DealTown();
        var offer = new ProposeDeal(town.City, Parts(DealPart.Goods(Good.Wood, 1)), Parts(DealPart.Peace));
        town.Town.Order(offer);
        town.Town.Order(offer);
        town.Run(2);
        Assert.Equal(Refusal.MessengerOnTheWay, Assert.Single(town.World.All<RefusedOrder>()).Component.Reason);
        town.Until(() => town.World.All<Journey>().All(item => item.Component.Purpose != Purpose.Propose), Day);
        foreach (var (entity, _) in town.World.All<Deal>())
        {
            DealRules.Drop(town.World, entity);
        }
        town.Agree(0, [DealPart.Peace]);
        town.Agree(0, [DealPart.Goods(Good.Wood, 1)]);
        town.Town.Order(offer);
        town.Run(2);
        Assert.Contains(town.World.All<RefusedOrder>(), item => item.Component.Reason == Refusal.EnoughDeals);
    }

    [Fact]
    public void A_proposal_whose_messenger_is_gone_is_forgotten()
    {
        var town = new DealTown();
        town.Town.Order(new ProposeDeal(town.City, Parts(DealPart.Goods(Good.Wood, 1)), Parts(DealPart.Peace)));
        town.Run(2);
        OrderSystem.Stop(town.World, town.World.All<Journey>().Single(item => item.Component.Purpose == Purpose.Propose).Entity);
        town.Run(100);
        Assert.Empty(town.World.All<Deal>());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_ultimatum_with_a_bad_answer_ends_in_a_war_on_its_last_day(bool isOurs)
    {
        var town = new DealTown(theirs: [(Good.Bread, 90)]);
        if (isOurs)
        {
            Propose(town, None, Parts(DealPart.Goods(Good.Stone, 6)), true);
        }
        else
        {
            Outcomes.Close(town.World, town.City, 0);
            Send(town, Parts(DealPart.Peace), Parts(DealPart.Goods(Good.Stone, 6)), true);
            town.Town.Answer(Purpose.Propose, Choice.Refuse);
        }
        var deal = Assert.Single(town.World.All<Deal>()).Component;
        Assert.Equal(DealState.Refused, deal.State);
        Assert.True(town.IsNews(NoticeKind.WarNear));
        Assert.InRange(deal.LastDay - town.World.Now, 2 * Day, 5 * Day);
        town.Until(() => town.World.Now >= deal.LastDay - 200, 5 * Day);
        Assert.False(Wars.IsOn(town.World, 0, town.City));
        town.Run(400);
        Assert.True(Wars.IsOn(town.World, 0, town.City));
        Assert.True(town.IsNews(NoticeKind.WarBegan));
        Assert.Equal(Stance.Closed, town.Feels.Stance);
        Assert.Empty(town.World.All<Deal>());
        // Peace is only a deal away.
        town.Agree(0, [DealPart.Peace]);
        Assert.False(Wars.IsOn(town.World, 0, town.City));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_later_deal_takes_the_ultimatum_away(bool isAnswered)
    {
        var town = new DealTown();
        Send(town, Parts(DealPart.Peace), Parts(DealPart.Goods(Good.Stone, 2)), true);
        town.Town.Answer(Purpose.Propose, isAnswered ? Choice.Accept : Choice.Refuse);
        if (!isAnswered)
        {
            Propose(town, Parts(DealPart.Goods(Good.Stone, 2)), Parts(DealPart.Peace));
        }
        Assert.Equal(DealState.Agreed, Assert.Single(town.World.All<Deal>()).Component.State);
        town.Run(6 * Day);
        Assert.False(Wars.IsOn(town.World, 0, town.City));
    }

    [Fact]
    public void Nobody_can_promise_goods_that_are_not_there()
    {
        var town = new DealTown();
        Send(town, Parts(DealPart.Peace), Parts(DealPart.Goods(Good.Stone, 6)));
        town.Until(() => town.Town.Messenger(Purpose.Propose) != 0, Day);
        town.World.Set(town.Ours, Stock.Empty);
        town.Town.Order(new AnswerMessenger(town.Town.Messenger(Purpose.Propose), Choice.Accept));
        town.Run(2);
        Assert.Equal(Refusal.NothingThere, Assert.Single(town.World.All<RefusedOrder>()).Component.Reason);
    }

    [Fact]
    public void An_attack_that_nobody_pays_for_ends_in_a_last_demand()
    {
        var town = new DealTown();
        Outcomes.Close(town.World, town.City, 0);
        var wrong = new Grievance(town.City, 0, GrievanceCause.Violence, Zone.West, 0, SmallTown.At(70, 58), 40, Talks.Refused, 0, 1);
        Assert.Null(Proposals.LastDemand(town.World, town.City, 0, town.Feels, wrong));
        var journey = Proposals.LastDemand(town.World, town.City, 0, town.Feels, wrong with { Asked = 2 })!;
        var deal = town.World.Get<Deal>(new(journey.Subject));
        Assert.Equal((true, true, DealKind.Peace, DealKind.Goods), (journey.IsClosed, deal.IsUltimatum, deal.Gives.Items[0].Kind, deal.Gets.Items[0].Kind));
        // A city that is afraid of us does not dare it.
        Relations.Remember(town.World, town.City, 0, RelationPart.Fear, RelationCause.Threat, 60, 60);
        Assert.Null(Proposals.LastDemand(town.World, town.City, 0, town.Feels, wrong with { Asked = 2 }));
    }

    [Fact]
    public void A_city_that_is_afraid_offers_a_tribute_for_peace()
    {
        var town = new DealTown();
        Relations.Remember(town.World, town.City, 0, RelationPart.Fear, RelationCause.Threat, 60, 60);
        Relations.Remember(town.World, town.City, 0, RelationPart.Trust, RelationCause.Insult, -5);
        town.Until(() => town.Town.Messenger(Purpose.Propose) != 0, 3 * Day);
        var deal = Assert.Single(town.World.All<Deal>()).Component;
        Assert.Equal((town.City, DealKind.Tribute, DealKind.Peace), (deal.From, deal.Gives.Items[0].Kind, deal.Gets.Items[0].Kind));
        town.Town.Answer(Purpose.Propose, Choice.Refuse);
        // It asks again only after a year, and until then it visits as before.
        town.Until(() => town.Town.Messenger(Purpose.Visit) != 0, 3 * Day);
        Assert.Empty(town.World.All<Deal>());
    }

    [Fact]
    public void A_neighbor_that_trusts_us_offers_to_teach()
    {
        var town = new DealTown(hasKnowledge: true);
        Relations.Remember(town.World, town.City, 0, RelationPart.Trust, RelationCause.Welcome, 20);
        town.Until(() => town.Town.Messenger(Purpose.Propose) != 0, 3 * Day);
        var deal = Assert.Single(town.World.All<Deal>()).Component;
        Assert.Equal(DealKind.Knowledge, deal.Gives.Items.Single().Kind);
        Assert.NotEmpty(deal.Gets.Items);
        town.Town.Answer(Purpose.Propose, Choice.Accept);
        town.Until(() => KnowledgeRules.Knows(town.World, deal.Gives.Items[0].Piece), 2 * Day);
    }

    private static void Wrong(DealTown town, GrievanceCause cause, int points) =>
        town.World.Set(town.World.Create(), new Grievance(town.City, 0, cause, Zone.West, 0, SmallTown.At(70, 58), points, Talks.Refused, 0, 1));

    // Sends our messenger and waits until this person is home.
    private static void Propose(DealTown town, DealParts gives, DealParts gets, bool isUltimatum = false)
    {
        town.Rest();
        Assert.Equal(Refusal.None, DealTalks.Propose(town.World, 0, town.City, gives, gets, isUltimatum));
        town.Until(() => town.World.All<Journey>().All(item => item.Component.Purpose != Purpose.Propose), Day);
    }

    private static void Send(DealTown town, DealParts gives, DealParts gets, bool isUltimatum = false) =>
        Assert.True(Envoys.Send(town.World, town.City, DealTalks.Offer(town.World, town.City, 0, gives, gets, isUltimatum)!));

    // At home, a neighbor counts only with the goods that somebody of it saw. Our messenger says what we have.
    [Fact]
    public void With_fog_a_neighbor_asks_for_goods_only_when_it_heard_of_them()
    {
        var town = new DealTown();
        Sights.Begin(town.World, new Vision(true, true));
        DealParts? Wants(bool isAtHome) => DealJudge.Of(town.World, town.City, 0, new([DealPart.Goods(Good.Stone, 1)]), DealParts.None, isAtHome: isAtHome).Wants;
        Assert.NotNull(Wants(false));
        Assert.Null(Wants(true));
        town.World.Set(town.World.Create(), StoreNews.Look(town.World, town.City, 0));
        Assert.NotNull(Wants(true));
    }
}
