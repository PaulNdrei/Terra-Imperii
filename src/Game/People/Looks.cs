using Terra.Game.Shell;
using Terra.Play.Civilizations;

namespace Terra.Game.People;

/// <summary>Chooses how a person of the city looks. Each set of clothes has its own chooser.</summary>
internal static class Looks
{
    public static Look Of(int id, bool male, int age) => CityLook.Kind.Clothes switch
    {
        Clothes.Roman => RomanLooks.Of(id, male, age),
        _ => throw new NotSupportedException($"{CityLook.Kind.Clothes} has no chooser."),
    };
}
