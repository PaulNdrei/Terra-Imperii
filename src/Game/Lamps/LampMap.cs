using Godot;

namespace Terra.Game.Lamps;

/// <summary>
/// The light of all lamps on the ground, painted from above into one picture. The shaders of the land read it, so a
/// thousand lamps cost the same as one.
/// </summary>
internal sealed class LampMap
{
    private const int Size = 1024;
    private const float Border = 32;
    private const float Strongest = 2.5f;

    private readonly Vector2 _corner = Vector2.One * -Border;
    private readonly float _length;
    private ImageTexture? _picture;

    // Only one picture is in work at a time. A new list of this size for each one would stop the game for a moment.
    private readonly float[] _light = new float[Size * Size * 5];
    private readonly byte[] _bytes = new byte[Size * Size * 4];

    public LampMap(float mapSize)
    {
        _length = mapSize + (2 * Border);
        RenderingServer.GlobalShaderParameterSet("lamp_area", new Vector4(_corner.X, _corner.Y, _length, 0));
    }

    /// <summary>Makes the picture. A thread can call it.</summary>
    public byte[] Paint(IReadOnlyList<Lamp> lamps)
    {
        var (light, bytes) = (_light, _bytes);
        Array.Clear(light);
        Array.Clear(bytes);
        var step = _length / Size;
        foreach (var lamp in lamps)
        {
            // The roof keeps the light of a room.
            if (lamp.Kind is LampKind.Room or LampKind.Hearth)
            {
                continue;
            }
            // The light of a window falls in front of it.
            var out1 = lamp.Kind == LampKind.Window ? lamp.Place.Basis.Z * lamp.Reach * 0.24f : Vector3.Zero;
            var middle = (new Vector2(lamp.Place.Origin.X + out1.X, lamp.Place.Origin.Z + out1.Z) - _corner) / step;
            var reach = lamp.Reach / step;
            var color = lamp.Color.SrgbToLinear();
            for (var row = Math.Max(0, (int)(middle.Y - reach)); row <= Math.Min(Size - 1, (int)(middle.Y + reach)); row++)
            {
                for (var column = Math.Max(0, (int)(middle.X - reach)); column <= Math.Min(Size - 1, (int)(middle.X + reach)); column++)
                {
                    var away = new Vector2(column + 0.5f, row + 0.5f).DistanceSquaredTo(middle) / (reach * reach);
                    if (away >= 1)
                    {
                        continue;
                    }
                    var part = lamp.Strength * (1 - away) * (1 - away) * (1 - away) / (1 + (3 * away));
                    var place = ((row * Size) + column) * 5;
                    light[place] += color.R * part;
                    light[place + 1] += color.G * part;
                    light[place + 2] += color.B * part;
                    light[place + 3] += lamp.Turn * part;
                    light[place + 4] += part;
                }
            }
        }
        static byte Byte(float value) => (byte)Mathf.Clamp((value * 255) + 0.5f, 0, 255);
        for (var i = 0; i < Size * Size; i++)
        {
            var from = i * 5;
            if (light[from + 4] <= 0)
            {
                continue;
            }
            // The shader squares the color again. A square root gives weak light more steps.
            for (var channel = 0; channel < 3; channel++)
            {
                bytes[(i * 4) + channel] = Byte(Mathf.Sqrt(light[from + channel] / Strongest));
            }
            bytes[(i * 4) + 3] = Byte(light[from + 3] / light[from + 4]);
        }
        return bytes;
    }

    public void Show(byte[] bytes)
    {
        var image = Image.CreateFromData(Size, Size, false, Image.Format.Rgba8, bytes);
        if (_picture is null)
        {
            _picture = ImageTexture.CreateFromImage(image);
            RenderingServer.GlobalShaderParameterSet("lamp_map", _picture);
            return;
        }
        _picture.Update(image);
    }
}
