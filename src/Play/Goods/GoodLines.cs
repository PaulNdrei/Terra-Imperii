using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.Buildings;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;

namespace Terra.Play.Goods;

/// <summary>Says with pictures and numbers what a thing costs, makes and holds.</summary>
public static class GoodLines
{
    public static GoodLine Costs(Texts texts, Amounts cost, Amounts missing) => throw new NotImplementedException();

    public static GoodLine? Recipe(World world, Texts texts, BuildingKind kind) => throw new NotImplementedException();

    public static IReadOnlyList<GoodLine> Inside(World world, Texts texts, Entity building) => throw new NotImplementedException();

    public static (GoodLine Food, GoodLine Wood) Home(World world, Texts texts, Entity home) => throw new NotImplementedException();

    public static GoodLine Cart(World world, Texts texts, Entity cart) => throw new NotImplementedException();

    public static IReadOnlyList<GoodLine> Trade(Texts texts, Load brings, Load takes) => throw new NotImplementedException();
}
