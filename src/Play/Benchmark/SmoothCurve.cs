namespace Terra.Play.Benchmark;

/// <summary>
/// A soft curve through some points (monotone cubic interpolation). Its speed never jumps, and it never swings beyond a
/// point, so a camera on it cannot fall into the ground between two good places.
/// </summary>
public sealed class SmoothCurve
{
    private readonly double[] _at;
    private readonly double[] _values;
    private readonly double[] _speeds;

    public SmoothCurve(IReadOnlyList<double> at, IReadOnlyList<double> values)
    {
        (_at, _values) = ([.. at], [.. values]);
        _speeds = new double[_at.Length];
        for (var i = 1; i < _at.Length - 1; i++)
        {
            var (before, after) = (Slope(i - 1), Slope(i));
            if (before * after > 0)
            {
                // The slower side counts more. The ends keep the speed 0.
                var (left, right) = (_at[i] - _at[i - 1], _at[i + 1] - _at[i]);
                var (a, b) = ((2 * right) + left, right + (2 * left));
                _speeds[i] = (a + b) / ((a / before) + (b / after));
            }
        }
    }

    public double At(double time)
    {
        var next = Array.FindIndex(_at, at => at > time);
        if (next <= 0)
        {
            return next == 0 ? _values[0] : _values[^1];
        }
        var i = next - 1;
        var length = _at[next] - _at[i];
        var part = (time - _at[i]) / length;
        var (square, cube) = (part * part, part * part * part);
        return (_values[i] * ((2 * cube) - (3 * square) + 1)) + (_values[next] * ((3 * square) - (2 * cube)))
            + (length * ((_speeds[i] * (cube - (2 * square) + part)) + (_speeds[next] * (cube - square))));
    }

    private double Slope(int i) => (_values[i + 1] - _values[i]) / (_at[i + 1] - _at[i]);
}
