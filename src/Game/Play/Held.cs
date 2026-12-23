using Terra.Game.People;
using Terra.Play.Civilizations;
using Terra.Play.Fights;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>What the rules say about the hands of a person, as the movements and the things of the screen.</summary>
internal static class Held
{
    public static Tool ToolOf(SimWorld world, Entity person, Hands hands, Move motion)
    {
        if (motion == Move.Hammer)
        {
            return Tool.Hammer;
        }
        if (world.TryGet<Doing>(person, out var doing) && doing.Act.Deed == Deed.Train)
        {
            return Tool.TrainingSword;
        }
        if (hands.Weapon is Good.Sword or Good.Spear)
        {
            return hands.Weapon == Good.Sword ? Tool.Gladius : Tool.Spear;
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

    public static LeftHand LeftOf(SimWorld world, Entity person, Hands hands) =>
        !hands.HasShield ? LeftHand.None
        : CivilizationKinds.Filled(Culture.OfThing(world, person)).Clothes == Clothes.Roman ? LeftHand.LargeShield
        : LeftHand.SmallShield;

    /// <summary>The movements of a fight have the same names in both lists. A test compares them.</summary>
    public static Move MotionOf(FightMove move) => move <= FightMove.StepRight
        ? move switch { FightMove.Ready => Move.Ready, FightMove.Run => Move.Run, _ => Move.StepFront + (move - FightMove.StepFront) }
        : Move.CutRight + (move - FightMove.CutRight);

    public static Move MotionOf(Deed deed) => deed switch
    {
        Deed.Chop => Move.Chop,
        Deed.Build or Deed.Demolish => Move.Hammer,
        Deed.Sow => Move.Sow,
        Deed.Harvest => Move.Harvest,
        Deed.Dig => Move.DigStone,
        Deed.Grind => Move.Grind,
        Deed.Bake => Move.Knead,
        Deed.DrawWater => Move.DrawWater,
        Deed.Teach => Move.Talk,
        Deed.Learn => Move.Sit,
        Deed.Take or Deed.Drink => Move.Take,
        Deed.Put or Deed.Kindle => Move.Put,
        Deed.Sleep => Move.Sleep,
        Deed.Train => Move.Ready,
        _ => Move.Idle,
    };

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
