using Godot;

namespace Terra.Game.Audio;

/// <summary>Separate channels, so a player can make the music soft and keep the horns loud.</summary>
public static class AudioBuses
{
    public const string Music = "Music";
    public const string Sounds = "Sounds";
    public const string Nature = "Nature";

    public static void Prepare()
    {
        foreach (var (name, volume) in ((string, float)[])[(Music, -4f), (Sounds, 0f), (Nature, -3f)])
        {
            if (AudioServer.GetBusIndex(name) >= 0)
            {
                continue;
            }
            var index = AudioServer.BusCount;
            AudioServer.AddBus();
            AudioServer.SetBusName(index, name);
            AudioServer.SetBusSend(index, "Master");
            AudioServer.SetBusVolumeDb(index, volume);
        }
    }
}
