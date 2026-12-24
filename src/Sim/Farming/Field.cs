using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;

namespace Terra.Sim.Farming;

/// <summary>The land of a farm. It is a component of the building of the farm.</summary>
/// <param name="Cells">The cells, in any connected shape.</param>
/// <param name="FirstPlot">The number of the entity of the first cell. The other cells follow in order.</param>
public sealed record Field(CellList Cells, int FirstPlot)
{
    public Entity Plot(int index) => new(FirstPlot + index);

    internal void Clear(World world)
    {
        for (var i = 0; i < Cells.Count; i++)
        {
            world.Destroy(Plot(i));
        }
    }
}

public enum PlotStage : byte
{
    Bare,
    Sown,
    Sprouts,
    Tall,
    Ripe,
}

/// <summary>One cell of a field. The entity also has a <see cref="Position"/>.</summary>
/// <param name="Farm">The number of the entity of the farm.</param>
/// <param name="Fertility">From 1 to 100. Good land grows faster.</param>
/// <param name="SownAt">The tick of the last seeds, or -1 for bare ground.</param>
public sealed record Plot(int Farm, int Fertility, long SownAt)
{
    /// <summary>A crop on the best land is ripe after this time.</summary>
    private const int BestGrowth = Calendar.TicksPerDay * 3 / 4;

    /// <summary>What a harvest here gives.</summary>
    public Good Crop(World world) => world.Get<Building>(new(Farm)).Kind.Gathers;

    public bool IsBare => SownAt < 0;

    /// <summary>From 0 to 1000. Nothing grows in winter. It is a rule of the clock, so a growing field costs nothing.</summary>
    public int Growth(long now) =>
        IsBare ? 0 : (int)Math.Min(1000, (Clock.WarmTicks(now) - Clock.WarmTicks(SownAt)) * 10 * Fertility / BestGrowth);

    public PlotStage Stage(long now) => IsBare ? PlotStage.Bare : Growth(now) switch
    {
        < 150 => PlotStage.Sown,
        < 500 => PlotStage.Sprouts,
        < 1000 => PlotStage.Tall,
        _ => PlotStage.Ripe,
    };
}
