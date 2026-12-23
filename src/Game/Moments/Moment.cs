using Godot;
using Terra.Game.Audio;

namespace Terra.Game.Moments;

/// <summary>
/// How strong an important moment is. `Shake` goes from 0 to 1, `Reach` is the size of the ring of light in metres, and
/// `IsForAll` plays the sound for the whole screen and not from the place.
/// </summary>
public sealed record Moment(float Shake, float Reach, float Seconds, Color Color, Sound? Sound = null, bool IsForAll = false)
{
    private static readonly Color Gold = new("ffd27a");

    public static readonly Moment BuildingPlaced = new(0.25f, 9, 0.9f, Gold, Sound.BuildingPlaced);
    public static readonly Moment BuildingReady = new(0.3f, 20, 1.8f, Gold, Sound.BuildingReady);
    public static readonly Moment TreeFalls = new(0.35f, 0, 0.8f, Gold);
    public static readonly Moment Achievement = new(0.4f, 60, 2.8f, Gold, Sound.Achievement, IsForAll: true);
    public static readonly Moment GoodNews = new(0, 30, 2, Gold, Sound.HornGoodNews, IsForAll: true);
    public static readonly Moment Warning = new(0.45f, 34, 1.6f, new("ff6a4a"), Sound.HornWarning, IsForAll: true);
}
