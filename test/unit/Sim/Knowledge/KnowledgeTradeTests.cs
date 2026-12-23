using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Tests.Cities;
using Xunit;

namespace Terra.Sim.Tests.Knowledge;

public sealed class KnowledgeTradeTests
{
    private const int Day = Calendar.TicksPerDay;

    // Two cities with stores that a test can fill again, and an agreement between them.
    private static (SmallTown Town, int City) Partners()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Stone, 80), (Good.Bread, 80)], [(Good.Wood, 80), (Good.Bread, 80)], true);
        town.Meet(city);
        town.World.Set(town.World.Create(), new Agreement(city, 0, new(Good.Wood, 1), new(Good.Stone, 1), 1, true, 0, 0, 0));
        return (town, city);
    }

    [Fact]
    public void Real_carriers_bring_the_first_step_of_the_market()
    {
        var (town, city) = Partners();
        town.Until(() => KnowledgeRules.Of(town.World)?.Find(Piece.Weights) != null, 2 * Day);
        Assert.Equal(Discovery.Share(PieceKinds.Of(Piece.Weights).TradeDays), KnowledgeRules.Of(town.World)!.Find(Piece.Weights)!.Progress);
        Assert.True(KnowledgeRules.Knows(town.World, Piece.Weights, city));
        Assert.Equal(Refusal.None, KnowledgeRules.Check(town.World, BuildingType.Market, city));
    }

    [Fact]
    public void Some_days_of_trade_open_the_market_and_many_carriers_of_one_day_count_once()
    {
        var (town, city) = Partners();
        town.Run(1);
        for (var day = 1; day <= PieceKinds.Of(Piece.Weights).TradeDays; day++)
        {
            Assert.Equal(Refusal.NotKnown, KnowledgeRules.Check(town.World, BuildingType.Market, Ownership.FirstCity));
            KnowledgeRules.Change(town.World, Ownership.FirstCity, known => known with { TradeAt = town.World.Now - Day });
            for (var carrier = 0; carrier < 7; carrier++)
            {
                Discovery.Trade(town.World, Ownership.FirstCity, city);
            }
        }
        var weights = KnowledgeRules.Of(town.World)!.Find(Piece.Weights)!;
        Assert.Equal((Way.Trade, true), (weights.By, weights.IsKnown));
        Assert.NotNull(weights.Finder);
        Assert.Equal(Refusal.None, KnowledgeRules.Check(town.World, BuildingType.Market, Ownership.FirstCity));
    }

    [Fact]
    public void A_neighbor_teaches_only_what_it_knows()
    {
        var (town, city) = Partners();
        town.Run(1);
        KnowledgeRules.Change(town.World, city, known => known with { Pieces = Learnings.None });
        Discovery.Trade(town.World, Ownership.FirstCity, city);
        Assert.Empty(KnowledgeRules.Of(town.World)!.Pieces.Items);
    }
}
