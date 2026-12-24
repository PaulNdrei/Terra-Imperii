using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Orders;

namespace Terra.Sim.Cities;

/// <summary>A mayor answers each messenger who waits, with the order of a player.</summary>
internal static class MayorAnswers
{
    public static void Give(World world, int city)
    {
        foreach (var (messenger, journey) in world.All<Journey>())
        {
            if (journey.Host == city && journey is { Stage: Stage.Wait, Answer: Choice.None } && journey.Choices.Count > 0)
            {
                OrderSystem.Give(world, new AnswerMessenger(messenger.Id, Choose(world, city, journey)), 0, city);
            }
        }
    }

    // The best manners come first in the list. The city gives goods only when as much stays for its own people, and it
    // keeps the last open building of a kind. The last answer never costs anything.
    private static Choice Choose(World world, int city, Journey journey) => Deal(world, city, journey) ?? journey.Choices.FirstOrDefault(
        choice => choice == Choice.TakeAway ? !IsTheLast(world, city, journey)
            : !Journey.TakesGoods(choice) || JourneySteps.InStores(world, city, journey.Gets.Good) >= 2 * journey.Price.Amount,
        journey.Choices[^1]);

    // A deal needs a count of both sides, as for each neighbor.
    private static Choice? Deal(World world, int city, Journey journey) =>
        journey.Purpose != Purpose.Propose || !world.TryGet<Deal>(new(journey.Subject), out var deal) ? null
        : DealJudge.Of(world, city, deal.From, deal.Gets, deal.Gives, deal.IsUltimatum).Why == Objection.None ? Choice.Accept : Choice.Refuse;

    private static bool IsTheLast(World world, int city, Journey journey) =>
        world.TryGet<Grievance>(new(journey.Subject), out var wrong) && Grievances.BuildingOf(world, wrong) is { } building
        && !Ownership.All<Building>(world, city).Any(item => item.Entity != building
            && item.Component.Type == world.Get<Building>(building).Type && Storage.IsReady(world, item.Entity));
}
