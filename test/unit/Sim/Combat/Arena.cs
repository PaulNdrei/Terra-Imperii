using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Combat;

// Two cities on a flat land, with a war between them if the test wants one.
internal sealed class Arena
{
    public Arena(bool isWar = true, int size = 64, Func<int, int, Ground>? ground = null)
    {
        Town = new SmallTown(size, ground);
        var city = World.Create();
        World.Set(city, new City("Vicus", SmallTown.At(size - 8, size - 8)));
        Them = city.Id;
        if (isWar)
        {
            Wars.Begin(World, 0, Them);
        }
    }

    public SmallTown Town { get; }

    public World World => Town.World;

    public int Them { get; }

    public static CellList Point(int c, int r) => new([new Cell(c, r)]);

    /// <summary>A person with needs, 25 years old, who has these things in the hands. A place is in millimetres.</summary>
    public Entity Person(int x, int z, int city = 0, Good weapon = Good.None, Good aside = Good.None, int practice = 0, int age = 25)
    {
        var person = Town.Person(1, 1, age);
        World.Set(person, new Position(x, z));
        World.Set(person, Needs.Fresh with { Food = 900, Water = 1000, Sleep = 1000 });
        World.Set(person, new Hands(weapon, weapon == Good.None ? 0 : 1, aside));
        World.Set(person, Skills.None.After(Skill.Fighting, practice));
        Ownership.Give(World, person, city);
        return person;
    }

    /// <summary>The same, but only the test leads this body.</summary>
    public Entity Puppet(int x, int z, int city = 0, Good weapon = Good.None, Good aside = Good.None, int practice = 0)
    {
        var person = Person(x, z, city, weapon, aside, practice);
        World.Set(person, new Controlled());
        return person;
    }

    public int Health(Entity person) => World.TryGet<Needs>(person, out var needs) ? needs.Health : 0;

    public Refusal Start(Entity person, Act act) => ActionRules.Start(World, person, act);

    /// <summary>One blow toward the other person, up to its end. The answer is the health that it took.</summary>
    public int Hit(Entity from, Entity to, Attack attack = Attack.CutRight)
    {
        var before = Health(to);
        Assert.Equal(Refusal.None, Start(from, Act.Strike(attack, World.Get<Position>(to))));
        Town.Run(AttackTimes.Of(attack).Total / 100 + 1);
        return before - Health(to);
    }

    public void Duty(Entity person, DutyKind kind, int target, CellList route, int city = 0)
    {
        OrderSystem.Give(World, new StartDuty(person.Id, kind, target, route), city: city);
        World.Tick();
        Assert.True(World.Has<Duty>(person));
    }

    /// <summary>Two rows of soldiers who go against each other.</summary>
    public (Entity[] Ours, Entity[] Theirs) Rows(int people, int apart = 16, int practice = 3_000)
    {
        Entity[] Row(int city, int row, int goal)
        {
            var all = Enumerable.Range(0, people).Select(i =>
            {
                var weapon = (i % 5) switch { 0 or 1 => Good.Spear, 4 => Good.Sling, _ => Good.Sword };
                var place = new Position(64_000 + (((i % 10) - (Math.Min(people, 10) / 2)) * 2_200), (row * 2_000) + (i / 10 * (row < goal ? -2_000 : 2_000)));
                return Person(place.X, place.Z, city, weapon, i % 2 == 0 ? Good.Shield : Good.None, practice);
            }).ToArray();
            foreach (var person in all)
            {
                OrderSystem.Give(World, new StartDuty(person.Id, DutyKind.Advance, 0, Point(32, goal)), city: city);
            }
            return all;
        }
        return (Row(0, 32 - (apart / 2), 32), Row(Them, 32 + (apart / 2), 32));
    }

    public bool Stands(Entity person) => World.Has<Duty>(person);

    public int Alive(IEnumerable<Entity> people) => people.Count(World.Has<Citizen>);

    public Entity Ground(params (Good, int)[] arms) => Town.Building(BuildingType.TrainingGround, 10, 10, 0, arms);
}
