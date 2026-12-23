using System.Globalization;

namespace Terra.Play.Hearing;

/// <summary>How loud the player wants the sound, from 0 to 100. 100 is the mix of the game.</summary>
/// <param name="All">Everything together.</param>
/// <param name="Music">The pieces of the civilization.</param>
/// <param name="Sounds">The work, the people and the horns.</param>
/// <param name="Nature">The birds, the wind and the water.</param>
public sealed record SoundChoice(int All = SoundChoice.Most, int Music = SoundChoice.Most, int Sounds = SoundChoice.Most, int Nature = SoundChoice.Most)
{
    public const int Most = 100;
    private const float Silent = -80;

    /// <summary>A value that is missing or broken gives the full loudness.</summary>
    public static SoundChoice Read(Func<string, string> value)
    {
        int Of(string name) => int.TryParse(value(name), NumberStyles.None, CultureInfo.InvariantCulture, out var loud) && loud <= Most ? loud : Most;
        return new(Of("all"), Of("music"), Of("sounds"), Of("nature"));
    }

    public void Write(Action<string, string> set)
    {
        void Give(string name, int loud) => set(name, loud.ToString(CultureInfo.InvariantCulture));
        Give("all", All);
        Give("music", Music);
        Give("sounds", Sounds);
        Give("nature", Nature);
    }

    /// <summary>The ear hears 10 decibels less as half as loud, so the middle of a slider is about that.</summary>
    public static float Decibels(int loud) => loud <= 0 ? Silent : MathF.Max(Silent, 33 * MathF.Log10(loud / (float)Most));
}
