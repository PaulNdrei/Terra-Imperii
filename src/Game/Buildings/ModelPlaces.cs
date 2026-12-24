using System.Diagnostics.CodeAnalysis;
using Godot;

namespace Terra.Game.Buildings;

/// <summary>
/// The markers of a model on its site: where people work, sleep and sit, and where the goods lie. The script of the
/// model writes them beside the furniture, so no code needs a list of the models. `art/buildings/AGENTS.md` names them.
/// </summary>
/// <param name="markers">The markers in the space of the model.</param>
/// <param name="fit">From the model to its site.</param>
internal sealed class ModelPlaces(IReadOnlyDictionary<string, Transform3D> markers, Transform3D fit)
{
    /// <summary>All places with their names.</summary>
    public IEnumerable<KeyValuePair<string, Transform3D>> All => markers.Select(item => KeyValuePair.Create(item.Key, fit * item.Value));

    /// <summary>A place such as "Door". It is the middle when the model has no such place.</summary>
    public Transform3D this[string name] => TryGet(name, out var place) ? place.Value : Transform3D.Identity;

    public bool TryGet(string name, [NotNullWhen(true)] out Transform3D? place)
    {
        place = markers.TryGetValue(name, out var marker) ? fit * marker : null;
        return place is not null;
    }

    /// <summary>The number of places with this name, such as "Bed" for "Bed1" and "Bed2".</summary>
    public int Count(string name)
    {
        var count = 0;
        while (markers.ContainsKey($"{name}{count + 1}"))
        {
            count++;
        }
        return count;
    }
}
