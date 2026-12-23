using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Sim.Work;

/// <summary>
/// Who promised what. Each tick builds it again from the errands, so a promise can never stay behind when a person
/// dies, gets an order or goes under direct control.
/// </summary>
internal sealed class Ledger
{
    private readonly World _world;
    private readonly Dictionary<(int, Good), int> _coming = [];
    private readonly Dictionary<(int, Good), int> _leaving = [];
    private readonly Dictionary<int, int> _claims = [];
    private readonly Dictionary<int, int> _toolsOut = [];

    public Ledger(World world)
    {
        _world = world;
        foreach (var (person, errand) in world.All<Errand>())
        {
            Add(errand, world.Get<Hands>(person));
        }
        foreach (var (person, hands) in world.All<Hands>())
        {
            // A person who brings the tool back is already in the list of coming goods.
            if (hands.HasTool && hands.ToolHome != 0
                && !(world.TryGet<Errand>(person, out var errand) && errand is { Kind: ErrandKind.Haul, Good: Good.Tool }))
            {
                _toolsOut[hands.ToolHome] = _toolsOut.GetValueOrDefault(hands.ToolHome) + 1;
            }
        }
    }

    public void Add(Errand errand, Hands hands)
    {
        if (errand.Kind is not (ErrandKind.Haul or ErrandKind.Eat or ErrandKind.Dress))
        {
            _claims[errand.To] = Claims(errand.To) + 1;
            return;
        }
        var carried = hands.Holds(errand.Good);
        var coming = (errand.To, errand.Good);
        _coming[coming] = _coming.GetValueOrDefault(coming) + (carried > 0 ? carried : errand.Amount);
        if (carried == 0 && errand.From != 0)
        {
            var leaving = (errand.From, errand.Good);
            _leaving[leaving] = _leaving.GetValueOrDefault(leaving) + errand.Amount;
        }
    }

    /// <summary>The number of people who go to work on this thing, or already do.</summary>
    public int Claims(int entity) => _claims.GetValueOrDefault(entity);

    /// <summary>The units on the way to this place.</summary>
    public int Coming(Entity into, Good good) => _coming.GetValueOrDefault((into.Id, good));

    /// <summary>The units that nobody else takes.</summary>
    public int Available(Entity from, Good good)
    {
        var there = _world.TryGet<Pile>(from, out var pile)
            ? (pile.Good == good ? pile.Amount : 0)
            : _world.TryGet<Stock>(from, out var stock) ? stock.Held[good] : 0;
        return there - _leaving.GetValueOrDefault((from.Id, good));
    }

    /// <summary>The room that nobody else fills. The tools of the workers at work keep their place.</summary>
    public int Room(Entity into, Good good) =>
        Storage.Room(_world, into, good)
        - _coming.GetValueOrDefault((into.Id, good))
        - (good == Good.Tool ? _toolsOut.GetValueOrDefault(into.Id) : 0);
}
