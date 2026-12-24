namespace Terra.Play.Maps.Drawing;

/// <summary>Soft random values for the shake of the hand and for the paper. The same place always gives the same value.</summary>
internal static class SoftNoise
{
    /// <summary>A value from 0 to 1 for a whole place.</summary>
    public static float Dot(int x, int y, int kind) => (Mix(x, y, kind) & 0xFFFFFF) / 16777216f;

    /// <summary>A value from -1 to 1 with no steps.</summary>
    public static float At(float x, float y, int kind)
    {
        var (column, row) = ((int)MathF.Floor(x), (int)MathF.Floor(y));
        var (across, down) = (Ease(x - column), Ease(y - row));
        var top = float.Lerp(Dot(column, row, kind), Dot(column + 1, row, kind), across);
        var bottom = float.Lerp(Dot(column, row + 1, kind), Dot(column + 1, row + 1, kind), across);
        return (float.Lerp(top, bottom, down) * 2) - 1;
    }

    /// <summary>The same with small details in it.</summary>
    public static float Rich(float x, float y, int kind) =>
        (At(x, y, kind) * 0.55f) + (At(x * 2.1f, y * 2.1f, kind + 1) * 0.28f) + (At(x * 4.3f, y * 4.3f, kind + 2) * 0.17f);

    private static float Ease(float share) => share * share * (3 - (2 * share));

    private static uint Mix(int x, int y, int kind)
    {
        unchecked
        {
            var hash = (uint)(x * 374761393) + (uint)(y * 668265263) + (uint)(kind * 1274126177);
            hash = (hash ^ (hash >> 13)) * 1274126177u;
            hash = (hash ^ (hash >> 16)) * 2246822519u;
            return hash ^ (hash >> 13);
        }
    }
}

/// <summary>The small choices of the hand. It begins the same for each map, so a land always gives the same drawing.</summary>
internal sealed class HandDice
{
    private uint _state = 1_640_531_527;

    public float Next()
    {
        _state ^= _state << 13;
        _state ^= _state >> 17;
        _state ^= _state << 5;
        return (_state & 0xFFFFFF) / 16777216f;
    }

    public float Between(float low, float high) => low + ((high - low) * Next());
}
