using Terra.Sim.Actions;
using Terra.Sim.Homes;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>Two people never use one bed place or one stool. The lower number of a person comes first.</summary>
internal sealed class HomeShares
{
    private readonly Dictionary<int, (int Bed, int Seat)> _places = [];
    private long _at = -1;

    public (int Bed, int Seat) this[int person] => _places[person];

    public void Follow(SimWorld world)
    {
        if (_at == world.Now)
        {
            return;
        }
        _at = world.Now;
        _places.Clear();
        var used = new Dictionary<int, (int Bed, int Seat)>();
        foreach (var (person, resident) in world.All<Resident>())
        {
            var (bed, seat) = used.GetValueOrDefault(resident.Home);
            _places[person.Id] = (bed, seat);
            var sits = world.TryGet<Doing>(person, out var doing) && doing.Act.Deed is Deed.Eat or Deed.Wait;
            used[resident.Home] = (bed + 1, sits ? seat + 1 : seat);
        }
    }
}
