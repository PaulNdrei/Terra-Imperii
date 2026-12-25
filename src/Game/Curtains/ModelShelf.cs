using Terra.Game.Animals;
using Terra.Game.Audio;
using Terra.Game.Buildings;
using Terra.Game.Goods;
using Terra.Game.Life;
using Terra.Game.People;
using Terra.Game.Shell;
using Terra.Play.Civilizations;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Curtains;

/// <summary>
/// Reads the models and the sounds that a city needs, on other threads. Each kind keeps its models for the whole program, so only the first
/// city waits for them. Nobody else may ask for a model before the task ends.
/// </summary>
internal static class ModelShelf
{
    public static Task Load(SimWorld world)
    {
        (BuildingType, Civilization)[] buildings = [.. world.All<Building>().Select(item => item.Component).Where(building => !building.Kind.Open && building.Kind.Deck == null).Select(building => (building.Type, building.Builders)).Distinct()];
        Clothes[] clothes = [.. world.All<Culture>().Select(item => CivilizationKinds.Filled(item.Component.Civilization).Clothes!.Value).Append(CityLook.Kind.Clothes!.Value).Distinct()];
        return Task.WhenAll(
            Task.Run(() => Sounds.Read([.. WorkSounds.Places.Values, Sound.River, Sound.Sea, Sound.WindInTrees, Sound.Crickets, Sound.WinterWind])),
            Task.Run(() =>
            {
                foreach (var name in HerdKind.Deer.Models.Concat(HerdKind.Rabbits.Models).Concat(FlockView.Kinds).Distinct())
                {
                    _ = AnimalModel.Of(name);
                }
            }),
            Task.Run(() =>
            {
                foreach (var good in GoodKinds.All)
                {
                    foreach (var people in Enum.GetValues<Civilization>())
                    {
                        _ = GoodLooks.Of(good, people).Mesh;
                    }
                }
                foreach (var (type, builders) in buildings)
                {
                    _ = BuildingModel.Of(type, builders);
                }
            }),
            Task.Run(async () =>
            {
                var models = await PeopleModels.Load().ConfigureAwait(false);
                foreach (var kind in clothes)
                {
                    _ = models.Of(kind);
                }
            }));
    }
}
