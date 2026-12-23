using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;

namespace Terra.Sim.Knowledge;

/// <summary>Gives each city its first knowledge, and keeps what the people know. The work itself teaches in <see cref="Discovery"/>.</summary>
public sealed class KnowledgeSystem : ISystem
{
    private const int Interval = 600;

    public void Tick(World world)
    {
        if (world.All<CityKnowledge>().Count <= world.All<City>().Count)
        {
            foreach (var city in Ownership.Cities(world).Where(city => KnowledgeRules.Of(world, city) == null))
            {
                Begin(world, city);
            }
        }
        if (world.Now % Interval != 0)
        {
            return;
        }
        foreach (var (_, known) in world.All<CityKnowledge>())
        {
            if (!Ownership.HasPeople(world, known.City))
            {
                Memory.Wait(world, known);
                continue;
            }
            if (world.Now % Calendar.TicksPerDay == 0)
            {
                Memory.PassOn(world, known.City);
            }
            // Nobody reads the warnings of a neighbor, so it never forgets.
            if (known.City == Ownership.FirstCity)
            {
                Memory.Keep(world, known.City);
            }
            Discovery.Think(world, KnowledgeRules.Of(world, known.City)!);
        }
    }

    // A new city of the player knows only the open buildings. One from an old save also knows all that it built. A neighbor
    // knows what it can tell others, and what its mayor builds.
    private static void Begin(World world, int city)
    {
        var built = Ownership.All<Building>(world, city).SelectMany(item => (BuildingType[])[item.Component.Type,
            .. world.TryGet<Demolition>(item.Entity, out var demolition) && demolition.Next is { } next ? [next.Type] : Array.Empty<BuildingType>()]).ToArray();
        List<Piece> known = [];
        foreach (var kind in PieceKinds.Book(Culture.Of(world, city)))
        {
            if ((kind.Opens is { } type && built.Contains(type)) || (city != Ownership.FirstCity && (kind.TradeDays > 0 || kind.Opens != null)))
            {
                Learn(kind);
            }
        }
        var holders = new Holders(Discovery.Youngest(world, city).Order());
        world.Set(world.Create(), new CityKnowledge(city, new([.. known.Order().Select(piece =>
            new Learning(piece, Learning.Full, Way.Old, world.Now, null, holders))])));

        void Learn(PieceKind kind)
        {
            if (known.Contains(kind.Piece))
            {
                return;
            }
            known.Add(kind.Piece);
            foreach (var need in kind.Needs)
            {
                Learn(PieceKinds.Of(need));
            }
        }
    }
}
