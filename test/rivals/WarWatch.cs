using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;

namespace Terra.Rivals;

/// <summary>Who began each war, why, and how it ended.</summary>
internal sealed class WarWatch(World world, IReadOnlyList<int> cities)
{
    private readonly Dictionary<int, (War War, string Why)> _open = [];
    private readonly List<WarNote> _all = [];

    public void Look()
    {
        foreach (var (entity, war) in world.All<War>())
        {
            if (!_open.ContainsKey(entity.Id))
            {
                _open[entity.Id] = (war, Why(war));
            }
        }
        foreach (var id in _open.Keys.Where(id => !world.Has<War>(new(id))).ToArray())
        {
            Close(id, "peace");
        }
    }

    public WarNote[] Tell()
    {
        foreach (var id in _open.Keys.ToArray())
        {
            Close(id, "it goes on");
        }
        return [.. _all];
    }

    private void Close(int id, string end)
    {
        var (war, why) = _open[id];
        _open.Remove(id);
        var dead = cities.FirstOrDefault(city => (city == war.First || city == war.Second) && !Ownership.HasPeople(world, city), -1);
        _all.Add(new(
            IndexOf(war.First), (int)(war.Since / Calendar.TicksPerDay) + 1, why, (int)((world.Now - war.Since) / Calendar.TicksPerDay),
            dead < 0 ? end : $"nobody lives in city {IndexOf(dead) + 1}"));
    }

    private int IndexOf(int city) => cities.ToList().IndexOf(city);

    private string Why(War war)
    {
        var wrong = Grievances.Of(world, war.First, war.Second).OrderByDescending(item => item.Grievance.Points).FirstOrDefault().Grievance;
        var worst = Relations.Of(world, war.First, war.Second).Reasons.Items.Where(reason => reason.Points < 0).MinBy(reason => reason.Points);
        return wrong != null ? $"{wrong.Cause} ({wrong.Points} points)" : worst != null ? worst.Cause.ToString() : "no reason";
    }
}
