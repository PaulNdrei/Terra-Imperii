using Terra.Sim.Actions;
using Terra.Sim.Core;
using Terra.Sim.Homes;

namespace Terra.Play.Time;

/// <summary>
/// The homes with a fire that the player sees and hears. In winter, the fire takes a log. On another evening, some twigs
/// are enough for the family that sits around it, so no rule counts them.
/// </summary>
public static class HomeFires
{
    public static HashSet<int> Lit(World world)
    {
        HashSet<int> homes = [];
        foreach (var (home, _) in world.All<Hearth>())
        {
            if (Hearth.IsLit(world, home))
            {
                homes.Add(home.Id);
            }
        }
        foreach (var (_, doing) in world.All<Doing>())
        {
            if (doing.Act.Deed == Deed.Rest)
            {
                homes.Add(doing.Act.Target);
            }
        }
        return homes;
    }
}
