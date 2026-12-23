using Terra.Play.Cities;
using Terra.Play.Civilizations;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.People;

/// <summary>Chooses how a person looks. Each set of clothes has its own chooser.</summary>
internal static class Looks
{
    /// <summary>A person wears the clothes of the own city, and a neighbor wears them in other colors.</summary>
    public static Look Of(SimWorld world, int id, bool male, int age) =>
        Of(CivilizationKinds.Filled(Culture.OfThing(world, new Entity(id))).Clothes!.Value, id, male, age, world.IsOfNeighbor(id));

    public static Look Of(Clothes clothes, int id, bool male, int age, bool isForeign = false) => clothes switch
    {
        Clothes.Roman => RomanLooks.Of(id, male, age, isForeign),
        Clothes.Egyptian => Wardrobes.Egypt.Of(id, male, age, isForeign),
        Clothes.Greek => Wardrobes.Greece.Of(id, male, age, isForeign),
        Clothes.Punic => Wardrobes.Carthage.Of(id, male, age, isForeign),
        _ => throw new NotSupportedException($"{clothes} has no chooser."),
    };

    /// <summary>The model file with the bodies. The Romans are in the file with the skeleton and the animations.</summary>
    public static string FileOf(Clothes clothes) => clothes switch
    {
        Clothes.Roman => "people",
        Clothes.Egyptian => "egypt",
        Clothes.Greek => "greece",
        Clothes.Punic => "carthage",
        _ => throw new NotSupportedException($"{clothes} has no models."),
    };

    /// <summary>The clothes of a picture: `--looks=egypt`, or those of the city.</summary>
    public static Clothes OfPicture(string? name, Clothes city) =>
        name is null ? city : Enum.GetValues<Clothes>().Cast<Clothes?>().FirstOrDefault(clothes => FileOf(clothes!.Value) == name) ?? throw new ArgumentException($"--looks={name}: no such people.");
}
