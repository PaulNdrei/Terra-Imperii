namespace Terra.Sim.Goods;

/// <summary>The goods inside a building, or beside a construction site.</summary>
public sealed record Stock(Amounts Held)
{
    public static Stock Empty { get; } = new(Amounts.Empty);
}
