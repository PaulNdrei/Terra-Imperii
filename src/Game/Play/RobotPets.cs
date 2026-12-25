using System.Globalization;
using Godot;
using Terra.Game.Pets;
using Terra.Play.Pets;

namespace Terra.Game.Play;

/// <summary>The dogs and the cats that the robot sees.</summary>
internal sealed partial class Robot
{
    // `pet`, `pet:Cat`, `pet:high` for one on a wall, `pet:friend` for a dog with its person, `pet:open` for one that is not
    // in its home, or `pet:Wash` for what it does. Several words after each other must all be true.
    private LivingPet? PetOf(string[] parts) => play.Pets.All.FirstOrDefault(pet => parts.Skip(1).All(word => word switch
    {
        "high" => pet.Mind.IsHigh,
        "friend" => (pet.Mind as DogMind)?.Friend > 0,
        "goes" => pet.Body.Goes,
        "open" => !pet.Mind.IsInside,
        _ => $"{pet.Pet.Kind}" == word || $"{pet.Body.Habit.Act}" == word,
    }));

    private Vector2 PlaceOfPet(string[] parts)
    {
        var place = (PetOf(parts) ?? throw new InvalidOperationException($"No pet is \"{string.Join(':', parts)}\".")).Place;
        _floor = place.Y;
        return new(place.X, place.Z);
    }

    private void TellPets()
    {
        foreach (var pet in play.Pets.All)
        {
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"ROBOT   {pet.Pet.Kind} {pet.Pet.Name} at {pet.Place}, {pet.Body.Habit.Act}, friend {(pet.Mind as DogMind)?.Friend ?? 0}, high {pet.Mind.IsHigh}, inside {pet.Mind.IsInside}, shown {pet.Shown:F1}, slot {pet.Slot}"));
        }
    }
}
