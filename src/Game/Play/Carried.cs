using Terra.Game.People;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>What a person of the picture holds: the tool of the work, and the load.</summary>
internal static class Carried
{
    public static Tool ToolOf(SimWorld world, Entity person, Hands hands, Move motion)
    {
        if (motion == Move.Hammer)
        {
            return Tool.Hammer;
        }
        var home = hands.HasTool ? PersonWords.ToolOf(world, person.Id) : null;
        if (home is null && (!hands.HasTool || motion is Move.Chop or Move.DigStone or Move.Harvest))
        {
            // A tool from a store is what the work needs.
            return motion switch { Move.Chop => Tool.Axe, Move.DigStone => Tool.Pick, Move.Harvest => Tool.Sickle, _ => Tool.None };
        }
        return home switch
        {
            BuildingType.Quarry => Tool.Pick,
            BuildingType.Farm => motion == Move.Harvest ? Tool.Sickle : motion == Move.Sow ? Tool.None : Tool.Hoe,
            BuildingType.WoodCamp => Tool.Axe,
            _ => Tool.Hammer,
        };
    }

    public static Load LoadOf(Good good) => good switch
    {
        Good.Wood => Load.Log,
        Good.Stone => Load.Block,
        Good.Grain or Good.Flour => Load.Sack,
        Good.Water => Load.Amphora,
        Good.Bread => Load.BreadBasket,
        _ => Load.None,
    };
}
