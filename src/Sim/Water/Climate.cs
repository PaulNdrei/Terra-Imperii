using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Terra.Sim.Terrain.Generation;

namespace Terra.Sim.Water;

/// <summary>
/// The rain of a land. It is a component of the land. All rain is in percent of the water that grain needs, so a field
/// with 100 grows as fast as its soil allows.
/// </summary>
/// <param name="Spring">The rain of a usual spring.</param>
/// <param name="Summer">The rain of a usual summer.</param>
/// <param name="Autumn">The rain of a usual autumn.</param>
/// <param name="Winter">The rain of a usual winter. Nothing grows then, but the ground looks green.</param>
/// <param name="DryYears">A dry year comes about once in this many years, or never with 0.</param>
/// <param name="Seed">Decides which years are dry.</param>
public sealed record Climate(int Spring, int Summer, int Autumn, int Winter, int DryYears, ulong Seed)
{
    /// <summary>What a field needs, and the most that it can use.</summary>
    public const int Enough = 100;

    /// <summary>With less than this, the player should lead water to the field.</summary>
    public const int Poor = 70;

    /// <summary>With this, nobody sees a difference to a field that has enough.</summary>
    public const int Good = 90;

    /// <summary>The rain of a dry year, in percent of a usual one.</summary>
    private const int DryRain = 60;

    /// <summary>A new player first learns the rest of the game.</summary>
    private const int CalmYears = 2;

    /// <summary>For a save from before the rain, and for a test: a wet land, where no field ever needs help.</summary>
    public static Climate Wet { get; } = new(Enough, Enough, Enough, Enough, 0, 0);

    public static Climate Of(World world) =>
        world.All<Climate>() is { Count: > 0 } all ? all[0].Component : Wet;

    /// <summary>The usual rain on one of the maps of real places, or on a numbered map when the name is null.</summary>
    internal static Climate For(string? map, ulong seed) => map switch
    {
        // Attica: thin rain, and none in summer.
        "athens" => new(75, 45, 80, 100, 5, seed),
        "carthage" => new(80, 40, 80, 100, 5, seed),

        // Only the Nile feeds this land. A dry year makes no difference without rain.
        "alexandria" => new(20, 10, 15, 30, 0, seed),
        _ => new(130, 105, 130, 130, 6, seed),
    };

    /// <summary>The year from 0. It is dry never in the first years, and never two times in a row.</summary>
    public bool IsDry(long year) => IsThin(year) && !IsThin(year - 1);

    /// <summary>The rain at this tick.</summary>
    public int Rain(long now) => Rain(now / Calendar.TicksPerYear, Clock.SeasonOf(now));

    public int Rain(long year, Season season)
    {
        var usual = season switch
        {
            Season.Spring => Spring,
            Season.Summer => Summer,
            Season.Autumn => Autumn,
            _ => Winter,
        };
        return IsDry(year) ? usual * DryRain / 100 : usual;
    }

    /// <summary>The water of a place with the rain of the season, from 0 to <see cref="Enough"/>.</summary>
    /// <param name="water">The water that comes from the water places near it.</param>
    /// <param name="year">The year from 0.</param>
    /// <param name="season">The season.</param>
    public int Supply(int water, long year, Season season) => Math.Min(Enough, water + Rain(year, season));

    /// <summary>The mean supply of the three seasons in which plants grow.</summary>
    public int Supply(int water, long year) =>
        (Supply(water, year, Season.Spring) + Supply(water, year, Season.Summer) + Supply(water, year, Season.Autumn)) / 3;

    /// <summary>The same for a usual year. The first year is never a dry one.</summary>
    public int UsualSupply(int water) => Supply(water, 0);

    private bool IsThin(long year) =>
        DryYears > 0 && year >= CalmYears && new FixedNoise(Seed).Below(DryYears, 90, (int)year, 0) == 0;
}
