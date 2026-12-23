using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>Says in words who a person is and what they do now.</summary>
public static class PersonWords
{
    private static readonly string[] Women =
        ["Livia", "Julia", "Claudia", "Aurelia", "Octavia", "Marcia", "Cornelia", "Flavia", "Antonia", "Valeria", "Lucia", "Tullia", "Sabina", "Drusilla", "Fabia", "Servilia"];

    private static readonly string[] Men =
        ["Marcus", "Lucius", "Gaius", "Titus", "Quintus", "Publius", "Aulus", "Decimus", "Servius", "Tiberius", "Gnaeus", "Manius", "Sextus", "Appius", "Cassius", "Varro"];

    private static readonly string[] Families =
        ["Fabricia", "Sergia", "Horatia", "Cloelia", "Curtia", "Aemilia", "Tarquitia", "Naevia", "Caelia", "Vibia", "Otacilia"];

    /// <summary>The name is only for the screen. The rules know a person by the number.</summary>
    public static string Name(World world, int person)
    {
        var isWoman = world.Get<Citizen>(new(person)).Sex == Sex.Female;
        var names = isWoman ? Women : Men;

        // A child has the name of the father, and a Roman wife keeps the name of her own family.
        var father = Family.Of(world, new(person)).Father;
        var family = Families[(father == 0 ? person : father) % Families.Length];
        return $"{names[person * 7 % names.Length]} {(isWoman ? family : family[..^1] + "us")}";
    }

    /// <summary>A first name for a player who did not choose one yet.</summary>
    public static string AnyName(int number) => number % 2 == 0 ? Women[number / 2 % Women.Length] : Men[number / 2 % Men.Length];

    public static string Job(World world, Texts texts, int person)
    {
        var entity = new Entity(person);
        var citizen = world.Get<Citizen>(entity);
        if (world.CityName(person) is { Length: > 0 } city)
        {
            return texts["job.foreign", city];
        }
        if (!Body.IsAdult(citizen, world.Now))
        {
            return texts[$"job.child.{citizen.Sex}"];
        }
        return world.TryGet<Job>(entity, out var job) && world.TryGet<Building>(new(job.Workplace), out var workplace)
            ? texts[$"job.{workplace.Type}"]
            : texts["job.free"];
    }

    public static string Hands(World world, Texts texts, int person)
    {
        var hands = world.Get<Hands>(new(person));
        var load = hands.Load == Good.None ? "" : texts[$"units.{hands.Load}", hands.Amount];
        var tool = hands.HasTool ? texts[$"tool.{ToolOf(world, person)?.ToString() ?? "any"}"] : "";
        return (load, tool) switch
        {
            ("", "") => texts["hands.empty"],
            (_, "") => load,
            ("", _) => tool,
            _ => texts["hands.both", load, tool],
        };
    }

    /// <summary>The skill with the most practice, or null for a person with no practice.</summary>
    public static (Skill Skill, int Level)? BestSkill(World world, int person)
    {
        var skills = world.Get<Skills>(new(person));
        var best = Enum.GetValues<Skill>().Where(skill => skill != Skill.None).MaxBy(skills.Practice);
        return skills.Practice(best) == 0 ? null : (best, skills.Level(best));
    }

    /// <summary>The action of this moment, such as "Goes to cut a tree" or "Bakes bread".</summary>
    public static string Doing(World world, Texts texts, int person)
    {
        var entity = new Entity(person);
        if (world.Has<Leaving>(entity))
        {
            return texts["doing.leaves"];
        }
        if (world.TryGet<Journey>(entity, out var journey))
        {
            return MessengerWords.Doing(texts, journey);
        }
        if (world.TryGet<Stay>(entity, out var stay))
        {
            return texts[stay.Until == 0 ? "doing.sent" : "doing.stay"];
        }
        if (!world.TryGet<Doing>(entity, out var doing))
        {
            return texts["doing.idle"];
        }
        var act = doing.Act;
        var isOnTheWay = act.Deed is Deed.Walk or Deed.Enter;
        if (!world.TryGet<Errand>(entity, out var errand))
        {
            return texts[act.Deed switch
            {
                Deed.Walk => "doing.walk",
                Deed.Put => "doing.put",
                _ => "doing.idle",
            }];
        }
        if (errand.Kind == ErrandKind.Haul)
        {
            return Haul(world, texts, person, errand);
        }
        if (errand.Kind >= ErrandKind.Eat)
        {
            return texts[isOnTheWay || act.Deed == Deed.Take ? $"goes.{errand.Kind}" : $"does.{errand.Kind}"];
        }
        if (act.Deed == Deed.Take || (isOnTheWay && act.Target != errand.To))
        {
            return texts["doing.fetch-tool"];
        }
        var work = errand.Kind switch
        {
            ErrandKind.Build when world.TryGet<Building>(new(errand.To), out var site) => $"Build.{site.Type}",
            ErrandKind.Craft when world.TryGet<Building>(new(errand.To), out var workshop) => $"Craft.{workshop.Type}",
            _ => $"{errand.Kind}",
        };
        return texts[isOnTheWay ? $"goes.{work}" : $"does.{work}"];
    }

    // A tool belongs to the workplace that gave it. Else it is the one of the job. A tool from a store is
    // for no special work.
    public static BuildingType? ToolOf(World world, int person) =>
        world.TryGet<Building>(new(world.Get<Hands>(new(person)).ToolHome is var home and not 0 ? home
            : world.TryGet<Job>(new(person), out var job) ? job.Workplace : 0), out var building)
            && building.Kind.NeedsTool
                ? building.Type
                : null;

    private static string Haul(World world, Texts texts, int person, Errand errand)
    {
        var held = world.Get<Hands>(new(person)).Holds(errand.Good);
        if (held == 0)
        {
            return texts["doing.fetch", texts[$"good.{errand.Good}"]];
        }
        var load = texts[$"units.{errand.Good}", held];
        return errand.To != 0 && world.TryGet<Building>(new(errand.To), out var into)
            ? texts[world.Has<Site>(new(errand.To)) ? "doing.bring-site" : "doing.bring", load, texts[$"to.{into.Type}"]]
            : texts["doing.put"];
    }
}
