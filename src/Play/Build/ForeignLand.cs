using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Play.Build;

/// <summary>Tells before the click that a building would stand on the land of another city.</summary>
public sealed class ForeignLand
{
    private readonly Territory _territory = new();

    /// <summary>The city that would complain, or null. A road disturbs nobody.</summary>
    public int? Host(World world, Draft draft) =>
        !draft.Building.Kind.Open && _territory.At(world, Cell.Of(draft.Building.Middle)) is { } city && city != Ownership.FirstCity
            ? city
            : null;
}
