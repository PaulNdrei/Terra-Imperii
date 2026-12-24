using Godot;
using Terra.Game.Buildings;
using Terra.Play.Time;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Lamps;

/// <summary>
/// Gives the lamps of the real city to the light: the windows and the lamp at the door of each building whose people are
/// awake. A window goes dark slowly, as an oil lamp does.
/// </summary>
internal sealed class CityLamps(SimWorld world, CityView city, LampLight light)
{
    // A new list of lamps paints a new picture of the land, so a change goes in some steps and not in each tick.
    private const int TicksOfStep = 6;
    private const float Step = 0.1f;

    private readonly Dictionary<int, float> _shown = [];
    private long _lookedAt = -TicksOfStep;
    private bool _isFirst = true;

    /// <summary>Reads the world again after a tick.</summary>
    public void Follow()
    {
        if (world.Now - _lookedAt < TicksOfStep)
        {
            return;
        }
        _lookedAt = world.Now;
        var lit = HouseLights.Lit(world);
        var hasChanged = false;
        foreach (var id in lit.Concat(_shown.Keys).Distinct().ToArray())
        {
            var before = _shown.GetValueOrDefault(id);
            var goal = lit.Contains(id) && city.Views.ContainsKey(id) ? 1 : 0;
            var now = _isFirst || !city.Views.ContainsKey(id) ? goal : Mathf.MoveToward(before, goal, Step);
            hasChanged |= now != before;
            if (now > 0)
            {
                _shown[id] = now;
            }
            else
            {
                _shown.Remove(id);
            }
        }
        _isFirst = false;
        if (hasChanged)
        {
            light.Show(_shown.OrderBy(item => item.Key).SelectMany(item =>
                Lamp.OfBuilding(city.Views[item.Key].Model.Places.All, city.Views[item.Key].Transform)
                    .Select(lamp => lamp with { Strength = lamp.Strength * item.Value })));
        }
    }
}
