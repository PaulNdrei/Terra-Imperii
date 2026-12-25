using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;

namespace Terra.Sim.Work;

/// <summary>How much of a kind of work the player wants.</summary>
public enum Effort : byte
{
    Less,
    Normal,
    More,
}

/// <summary>The choice of a city for all its workplaces of one type. It is its own entity. Without one, the choice is normal.</summary>
public sealed record WorkChoice(BuildingType Type, Effort Effort);

/// <summary>Reads and changes the choices.</summary>
public static class Efforts
{
    public static Effort Of(World world, int city, BuildingType type) =>
        Ownership.All<WorkChoice>(world, city).FirstOrDefault(item => item.Component.Type == type).Component?.Effort ?? Effort.Normal;

    internal static void Choose(World world, int city, BuildingType type, Effort effort)
    {
        foreach (var (entity, choice) in Ownership.All<WorkChoice>(world, city))
        {
            if (choice.Type == type)
            {
                world.Destroy(entity);
            }
        }
        if (effort != Effort.Normal)
        {
            var entity = world.Create();
            world.Set(entity, new WorkChoice(type, effort));
            Ownership.Give(world, entity, city);
        }
    }
}
