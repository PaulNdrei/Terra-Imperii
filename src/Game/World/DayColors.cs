using Godot;

namespace Terra.Game.World;

/// <summary>
/// All the colors of the sky and the light at one hour. The colors are in linear light, except `Sun` and `Shade`,
/// because Godot changes those two itself. The alpha of a color is its strength.
/// </summary>
internal readonly record struct DayColors(
    Color Top, Color Middle, Color Low, Color Glow, Color Halo, Color CloudBright, Color CloudDark, Color Sun, Color Shade, float Haze, float Mist, float Saturation)
{
    private static readonly (float Hour, DayColors Colors)[] Day =
    [
        (0.0f, Of("0b1840", "16295a", "2b426f", "2b426f", 0, "ffffff", 0, "33466f", "101c40", "9db8f0", 0, "6a86e4", 0.50f, 0.85f, 0, 0.95f)),
        (4.2f, Of("0f1f4c", "1e3466", "3c5480", "5a6488", 0.3f, "ffffff", 0, "40527c", "18254c", "9db8f0", 0, "768fe0", 0.62f, 0.85f, 0.35f, 0.95f)),
        (5.1f, Of("24407c", "5a74a8", "a9a6bc", "e8a898", 0.8f, "ffb49a", 0.3f, "d9a3a6", "55648f", "ffb49a", 0.55f, "a8aee4", 0.86f, 0.75f, 0.85f, 0.9f)),
        (6.0f, Of("3f6cae", "86a8cf", "e2c9b8", "ffc08a", 0.95f, "ffc48c", 0.8f, "ffd5b0", "8492b4", "ffb27c", 0.85f, "b0b8dc", 0.72f, 0.85f, 1.0f, 1.0f)),
        (7.2f, Of("3f79bf", "8bb8dc", "e6dcc6", "ffd9a4", 0.85f, "ffdca8", 0.6f, "fff0d6", "a3b2cc", "ffce96", 1.6f, "aab9de", 0.70f, 0.70f, 0.25f, 1.04f)),
        (9.5f, Of("3277c4", "7fb8e4", "d6e6ea", "f6e6c8", 0.5f, "fff0d0", 0.35f, "fffaf0", "bccadc", "ffe8c4", 1.75f, "a4b8e2", 0.68f, 0.45f, 0, 1.0f)),
        (12.5f, Of("2a6fc0", "74b4e6", "cfe4ee", "e8eee4", 0.3f, "fff6e0", 0.3f, "ffffff", "c4d2e2", "ffefd2", 1.78f, "a2b8e6", 0.70f, 0.40f, 0, 0.99f)),
        (15.5f, Of("2c70bd", "7ab4df", "dce3dc", "ffe0ae", 0.6f, "ffe8c0", 0.4f, "fff8ea", "b9c4d6", "ffe0b0", 1.9f, "a4b4de", 0.68f, 0.5f, 0, 1.06f)),
        (17.4f, Of("336fb2", "86aece", "efd2a4", "ffc070", 0.9f, "ffca80", 0.8f, "ffe6bc", "a39fb0", "ffc27a", 2.25f, "a3a8d4", 0.66f, 0.7f, 0, 1.08f)),
        (18.6f, Of("3a62a2", "98a0b4", "f6b276", "ff9440", 1.0f, "ffa450", 1.0f, "ffc488", "867a94", "ffa85a", 2.45f, "9c97c8", 0.66f, 0.85f, 0.1f, 1.05f)),
        (19.3f, Of("34508f", "9486a4", "f08c5e", "ff6e2c", 1.0f, "ff8238", 1.1f, "ff9868", "6d5c80", "ff9c60", 1.75f, "9a97c8", 0.74f, 0.9f, 0.15f, 0.95f)),
        (19.9f, Of("283f7e", "72699a", "d27a74", "f8683c", 0.95f, "ff6a3c", 0.7f, "e87870", "4e4872", "ffa078", 0.75f, "a39fd0", 0.90f, 0.9f, 0.12f, 0.88f)),
        (20.25f, Of("213672", "585c94", "a67088", "dd6a58", 0.85f, "ff6a44", 0.35f, "b0707e", "3a3c66", "ffa078", 0, "868cf0", 0.95f, 0.88f, 0.1f, 0.88f)),
        (20.6f, Of("1a2f68", "3f4f8c", "7a6c98", "b4707e", 0.7f, "ff7a5a", 0.15f, "77658e", "2c3560", "ff8a66", 0, "6f88f0", 0.80f, 0.85f, 0.1f, 0.95f)),
        (21.6f, Of("0e1e4c", "1d3368", "3a5182", "46527c", 0.3f, "ffffff", 0, "41527e", "17244c", "9db8f0", 0, "6a86e4", 0.52f, 0.85f, 0, 0.95f)),
        (24.0f, Of("0b1840", "16295a", "2b426f", "2b426f", 0, "ffffff", 0, "33466f", "101c40", "9db8f0", 0, "6a86e4", 0.50f, 0.85f, 0, 0.95f)),
    ];

    public static DayColors At(float hour)
    {
        var next = 1;
        while (next < Day.Length - 1 && Day[next].Hour <= hour)
        {
            next++;
        }
        var ((from, a), (to, b)) = (Day[next - 1], Day[next]);
        var part = Mathf.Clamp((hour - from) / (to - from), 0, 1);
        return new(
            a.Top.Lerp(b.Top, part),
            a.Middle.Lerp(b.Middle, part),
            a.Low.Lerp(b.Low, part),
            a.Glow.Lerp(b.Glow, part),
            a.Halo.Lerp(b.Halo, part),
            a.CloudBright.Lerp(b.CloudBright, part),
            a.CloudDark.Lerp(b.CloudDark, part),
            a.Sun.Lerp(b.Sun, part),
            a.Shade.Lerp(b.Shade, part),
            Mathf.Lerp(a.Haze, b.Haze, part),
            Mathf.Lerp(a.Mist, b.Mist, part),
            Mathf.Lerp(a.Saturation, b.Saturation, part));
    }

    private static DayColors Of(
        string top, string middle, string low, string glow, float glowing, string halo, float shining, string cloud, string cloudShade,
        string sun, float sunlight, string shade, float shadelight, float haze, float mist, float saturation)
    {
        static Color Linear(string code, float strength = 1)
        {
            var color = new Color(code).SrgbToLinear();
            color.A = strength;
            return color;
        }
        return new(
            Linear(top), Linear(middle), Linear(low), Linear(glow, glowing), Linear(halo, shining), Linear(cloud), Linear(cloudShade),
            new Color(new Color(sun), sunlight), new Color(new Color(shade), shadelight), haze, mist, saturation);
    }
}
