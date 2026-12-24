using Terra.Sim.Buildings;

namespace Terra.Sim.Cities.Planning;

/// <summary>
/// What a city saves its goods for. It is a component of the city, and of the land for the first city, because a loaded
/// game must go on in the same way.
/// </summary>
/// <param name="Goal">The next building.</param>
/// <param name="Since">The tick when the city chose it, or -1 when it saves for nothing.</param>
/// <param name="NoPlace">One bit for each type that found no place. The city does not search again for some time.</param>
/// <param name="NoPlaceUntil">At this tick, it searches again.</param>
public sealed record CityPlan(BuildingType Goal, long Since, long NoPlace, long NoPlaceUntil)
{
    public static CityPlan None { get; } = new(default, -1, 0, 0);

    public bool IsSaving => Since >= 0;
}
