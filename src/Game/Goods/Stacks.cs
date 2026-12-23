using Godot;
using Terra.Game.Land;
using Terra.Sim.Goods;

namespace Terra.Game.Goods;

/// <summary>How people put many units of a good together. The places are around zero, on flat ground.</summary>
internal static class Stacks
{
    /// <summary>The place of each unit. A new unit goes on top, and the units below stay.</summary>
    public static IEnumerable<Transform3D> Of(Good good, int amount, int seed, int wide = 0) => good switch
    {
        Good.Wood => Logs(amount, seed, wide == 0 ? 4 : wide),
        Good.Stone => Rows(amount, seed, wide == 0 ? 3 : wide, 3, new(0.78f, 0.44f, 0.62f), 0.06f),
        Good.Bread => Rows(Mathf.CeilToInt(amount / (float)GoodMeshes.Units(good)), seed, wide == 0 ? 3 : wide, 2, new(0.66f, 0.3f, 0.66f), 0.2f),
        Good.Tool => Rows(amount, seed, wide == 0 ? 5 : wide, 4, new(0.34f, 0.10f, 0.9f), 0.15f),
        Good.Water => Rows(amount, seed, wide == 0 ? 3 : wide, 1, new(0.46f, 0.6f, 0.46f), 0.5f),
        _ => Rows(amount, seed, wide == 0 ? 3 : wide, 2, new(0.5f, 0.46f, 0.44f), 0.35f),
    };

    // Logs lie in the gaps of the row below, so each row has one log less.
    private static IEnumerable<Transform3D> Logs(int amount, int seed, int wide)
    {
        const float thick = GoodMeshes.LogRadius * 2;
        var (row, place) = (0, 0);
        var broad = Math.Max(wide, Mathf.CeilToInt((Mathf.Sqrt((8 * amount) + 1) - 1) / 2) - 1);
        for (var i = 0; i < amount; i++)
        {
            if (place >= broad - row)
            {
                (row, place) = (row + 1, 0);
            }
            var side = (place - ((broad - row - 1) / 2f)) * thick * 1.03f;
            var spin = new Basis(Vector3.Right, SoftNoise.Hash(i, seed, 330) * Mathf.Tau);
            var turn = new Basis(Vector3.Up, (SoftNoise.Hash(i, seed, 331) - 0.5f) * 0.07f);
            var high = row * thick * 0.87f;
            var shift = (SoftNoise.Hash(i, seed, 332) - 0.5f) * 0.18f;

            // The log turns around its own middle, which is one radius over its foot.
            var middle = new Vector3(shift, high + GoodMeshes.LogRadius, side);
            var basis = turn * spin;
            yield return new(basis, middle - (basis * new Vector3(0, GoodMeshes.LogRadius, 0)));
            place++;
        }
    }

    // Blocks of two rows and some layers. A full block gets a neighbor.
    private static IEnumerable<Transform3D> Rows(int amount, int seed, int wide, int layers, Vector3 size, float loose)
    {
        var block = wide * 2 * layers;
        for (var i = 0; i < amount; i++)
        {
            var layer = i % block / (wide * 2);
            var (column, row) = (i % wide, (i / wide % 2) + (i / block * 2));
            float Any(int kind) => SoftNoise.Hash(i, seed, 333 + kind) - 0.5f;
            var place = new Vector3((column - ((wide - 1) / 2f)) * size.X, layer * size.Y, (row - 0.5f) * size.Z);
            place += new Vector3(Any(0), 0, Any(1)) * loose * 0.3f;
            yield return new(new Basis(Vector3.Up, Any(2) * loose * 2), place);
        }
    }
}
