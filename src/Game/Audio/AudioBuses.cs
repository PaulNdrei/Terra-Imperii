using Godot;
using Terra.Play.Hearing;

namespace Terra.Game.Audio;

/// <summary>Separate channels, so a player can make the music soft and keep the horns loud.</summary>
public static class AudioBuses
{
    public const string Music = "Music";
    public const string Sounds = "Sounds";
    public const string Nature = "Nature";

    private const string Master = "Master";

    // The mix that sounds right together, when the player changes nothing.
    private static readonly (string Name, float Volume)[] Mix = [(Music, -4f), (Sounds, 0f), (Nature, -3f)];

    public static void Prepare()
    {
        foreach (var (name, _) in Mix)
        {
            if (AudioServer.GetBusIndex(name) >= 0)
            {
                continue;
            }
            var index = AudioServer.BusCount;
            AudioServer.AddBus();
            AudioServer.SetBusName(index, name);
            AudioServer.SetBusSend(index, Master);
        }
        SetLoudness(new SoundChoice());
    }

    /// <summary>The choice of the player goes over the mix.</summary>
    public static void SetLoudness(SoundChoice choice)
    {
        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(Master), SoundChoice.Decibels(choice.All));
        foreach (var (name, volume) in Mix)
        {
            var part = name switch { Music => choice.Music, Nature => choice.Nature, _ => choice.Sounds };
            AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(name), volume + SoundChoice.Decibels(part));
        }
    }
}
