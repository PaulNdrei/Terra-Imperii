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

    private static SoundChoice _choice = new();
    private static float _covered;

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
        _choice = choice;
        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(Master), SoundChoice.Decibels(choice.All));
        foreach (var (name, volume) in Mix)
        {
            var part = name switch { Music => choice.Music, Nature => choice.Nature, _ => choice.Sounds };
            AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(name), volume + SoundChoice.Decibels(part) + (name == Music ? 0 : Mathf.LinearToDb(Mathf.Max(1 - _covered, 0.001f))));
        }
    }

    /// <summary>The curtain covers a share of the city, from 0 to 1. The city becomes silent with it, and the music goes on.</summary>
    public static void Cover(float share)
    {
        if (share != _covered)
        {
            _covered = share;
            SetLoudness(_choice);
        }
    }
}
