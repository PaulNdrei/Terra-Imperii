using Godot;
using Terra.Game.Audio;
using Terra.Game.Shell;

namespace Terra.Game.Moments;

/// <summary>
/// How strong an important moment is. `Shake` goes from 0 to 1, `Reach` is the size of the ring of light in metres, and
/// `IsForAll` plays the sound for the whole screen and not from the place. `IsOften` is for a moment that can come many times
/// in a large city: see `RingPace`.
/// </summary>
public sealed record Moment(float Shake, float Reach, float Seconds, Color Color, Sound? Sound = null, bool IsForAll = false, bool IsOften = false)
{
    private static readonly Color Gold = new("ffd27a");

    public static readonly Moment BuildingPlaced = new(0.15f, 9, 0.9f, Gold); // The click of the player already gives the sound.
    public static readonly Moment BuildingReady = new(0.3f, 20, 1.8f, Gold, Sound.BuildingReady, IsOften: true);
    public static readonly Moment TreeFalls = new(0, 0, 0, Gold, Sound.FallingTree); // The sound has the cracks, the fall and the ground.
    public static readonly Moment TreeLands = new(0.2f, 0, 0.8f, Gold);
    public static readonly Moment RoadReady = new(0, 14, 1.4f, Gold, Sound.BuildingReady, IsOften: true);
    public static readonly Moment Achievement = new(0.4f, 60, 2.8f, Gold, Sound.Achievement, IsForAll: true);
    public static Moment GoodNews => new(0, 30, 2, Gold, CityLook.GoodNews, IsForAll: true);
    public static Moment Warning => new(0.45f, 34, 1.6f, new("ff6a4a"), CityLook.Warning, IsForAll: true);
}
