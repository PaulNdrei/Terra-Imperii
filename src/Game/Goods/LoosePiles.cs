using Godot;
using Terra.Game.Land;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;

namespace Terra.Game.Goods;

/// <summary>
/// Where each unit of a pile on the ground lies. The place of the pile gives all of it, so the logs of a tree that falls can
/// roll to their places before the pile exists.
/// </summary>
internal static class LoosePiles
{
    /// <summary>The place and the turn of a pile, on flat ground.</summary>
    /// <param name="at">The place in the rules.</param>
    /// <param name="laid">The way of the logs, or null for a pile that people threw down.</param>
    public static Transform3D Place(Position at, Laid? laid)
    {
        var turn = laid is null ? SoftNoise.Hash(at.X, at.Z, 340) * Mathf.Tau : Mathf.Atan2(-laid.AlongZ, laid.AlongX);
        return new(new Basis(Vector3.Up, turn), new Vector3(at.X / 1000f, 0, at.Z / 1000f));
    }

    /// <summary>The small differences between the units of this pile.</summary>
    public static int Seed(Position at) => unchecked((at.X * 73) ^ (at.Z * 9_151)) & 0xffff;

    /// <summary>The place of each unit in the world.</summary>
    public static IEnumerable<Transform3D> Units(Good good, int amount, Position at, Laid? laid, Func<float, float, float> height)
    {
        var (place, form, known) = (Place(at, laid), Stacks.Loose(good), new Dictionary<int, Transform3D>());
        var half = Stacks.Half(good, form);
        foreach (var unit in Stacks.Of(good, amount, Seed(at), form))
        {
            if (!known.TryGetValue(unit.Block, out var foot))
            {
                foot = known[unit.Block] = Footing.Under(place, Stacks.Middle(good, form, unit.Block), half, height);
            }
            yield return foot * unit.Place;
        }
    }
}
