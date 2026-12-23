using Godot;

namespace Terra.Game.Land;

/// <summary>Random numbers from a place, for the look only. The same place always gives the same number.</summary>
internal static class SoftNoise
{
    /// <summary>From 0 to 1.</summary>
    public static float Hash(int x, int z, int layer)
    {
        unchecked
        {
            var mix = ((uint)x * 0x8DA6B343u) ^ ((uint)z * 0xD8163841u) ^ ((uint)layer * 0xCB1AB31Fu);
            mix = (mix ^ (mix >> 15)) * 0x2C1B3C6Du;
            mix = (mix ^ (mix >> 12)) * 0x297A2D39u;
            return ((mix ^ (mix >> 15)) & 0xFFFFFF) / 16777216f;
        }
    }

    /// <summary>Smooth hills from 0 to 1. One unit is the distance between two hills.</summary>
    public static float Smooth(float x, float z, int layer)
    {
        var (left, top) = (Mathf.FloorToInt(x), Mathf.FloorToInt(z));
        var (across, down) = (Fade(x - left), Fade(z - top));
        return Mathf.Lerp(
            Mathf.Lerp(Hash(left, top, layer), Hash(left + 1, top, layer), across),
            Mathf.Lerp(Hash(left, top + 1, layer), Hash(left + 1, top + 1, layer), across),
            down);
    }

    /// <summary>Three sizes of <see cref="Smooth"/> together, from 0 to 1.</summary>
    public static float Rough(float x, float z, int layer) =>
        (Smooth(x, z, layer) * 0.57f)
        + (Smooth((x * 2.03f) + 17, (z * 2.03f) + 5, layer + 1) * 0.29f)
        + (Smooth((x * 4.1f) + 3, (z * 4.1f) + 11, layer + 2) * 0.14f);

    private static float Fade(float part) => part * part * (3 - (2 * part));
}
