using Godot;
using Terra.Play.Civilizations;
using Terra.Play.Words;

namespace Terra.Game.Interface;

/// <summary>The colors, the letters and the boxes of the panels. The colors come from the civilization of the city.</summary>
internal static class Style
{
    public static readonly Color Good = new("5d7a2c");
    public static readonly Color Care = new("c07f16");
    public static readonly Color Bad = new("b03a24");

    /// <summary>The color of another city, as on its flags.</summary>
    public static readonly Color Neighbor = new("2f6fb0");

    /// <summary>
    /// The lines of the charts. A script proved that people who do not see red and green can tell each pair apart on
    /// marble. Each line also has its own dashes and dots.
    /// </summary>
    public static readonly IReadOnlyList<Color> Lines = [new("1f56b0"), new("d0700a"), new("0f9a80"), new("a8287a")];

    private static Font? _title;

    // The names are the Roman ones. Another civilization has other colors in the same places.
    public static Color Marble { get; private set; }

    public static Color MarbleShade { get; private set; }

    public static Color Bronze { get; private set; }

    public static Color BronzeLight { get; private set; }

    public static Color BronzeDark { get; private set; }

    public static Color Terracotta { get; private set; }

    public static Color TerracottaLight { get; private set; }

    public static Color TerracottaDark { get; private set; }

    public static Color Ink { get; private set; }

    public static Color SoftInk { get; private set; }

    public static Color Stone { get; private set; }

    public static Color StoneLight { get; private set; }

    public static Color StoneActive { get; private set; }

    public static Color StoneDown { get; private set; }

    public static Color Paper { get; private set; }

    public static Color Hollow { get; private set; }

    public static Color HollowDark { get; private set; }

    public static Color Niche { get; private set; }

    /// <summary>The colors of the civilization. A panel keeps them, so this comes before the first panel.</summary>
    public static void Take(Palette colors)
    {
        Marble = new(colors.Ground);
        MarbleShade = new(colors.GroundShade);
        Bronze = new(colors.Border);
        BronzeLight = new(colors.BorderLight);
        BronzeDark = new(colors.BorderDark);
        Terracotta = new(colors.Band);
        TerracottaLight = new(colors.BandLight);
        TerracottaDark = new(colors.BandDark);
        Ink = new(colors.Ink);
        SoftInk = new(colors.SoftInk);
        Stone = new(colors.Button);
        StoneLight = new(colors.ButtonLight);
        StoneActive = new(colors.ButtonActive);
        StoneDown = new(colors.ButtonDown);
        Paper = new(colors.Field);
        Hollow = new(colors.Hollow);
        HollowDark = new(colors.HollowDark);
        Niche = new(colors.Niche);
    }

    /// <summary>Letters with small feet, as on a Roman stone. Each system has one of them.</summary>
    public static Font Title => _title ??= new SystemFont
    {
        FontNames = ["Palatino Linotype", "Book Antiqua", "Palatino", "URW Palladio L", "P052", "Georgia", "serif"],
        FontWeight = 600,
        MultichannelSignedDistanceField = false,
        SubpixelPositioning = TextServer.SubpixelPositioning.Auto,
    };

    public static Label Text(string text, int size = 15, Color? color = null, bool isTitle = false)
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color ?? Ink);
        if (isTitle)
        {
            label.AddThemeFontOverride("font", Title);
        }
        return label;
    }

    /// <summary>Green, amber or red.</summary>
    public static Color Of(Level level) => level switch { Level.Bad => Bad, Level.Low => Care, _ => Good };

    /// <summary>A face for a mood.</summary>
    public static Sign FaceOf(Level level) => level switch { Level.Bad => Sign.Sad, Level.Low => Sign.Calm, _ => Sign.Happy };

    /// <summary>A text that breaks into lines at a width.</summary>
    public static Label Paragraph(string text, float width, int size = 15, Color? color = null, bool isTitle = false)
    {
        var label = Text(text, size, color, isTitle);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new(width, 0);
        return label;
    }

    public static StyleBoxFlat Box(Color fill, Color border, float radius = 5, int width = 1)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border, AntiAliasing = true, CornerDetail = 6 };
        box.SetCornerRadiusAll((int)radius);
        box.SetBorderWidthAll(width);
        return box;
    }

    /// <summary>Keeps a plate inside the screen. On a very small screen, the top left corner wins.</summary>
    public static Vector2 Inside(Vector2 place, Vector2 plate, Vector2 screen, float top = 8) =>
        new(Mathf.Max(8, Mathf.Min(place.X, screen.X - plate.X - 8)), Mathf.Max(top, Mathf.Min(place.Y, screen.Y - plate.Y - 8)));

    public static T Quiet<T>(T control)
        where T : Control
    {
        control.MouseFilter = Control.MouseFilterEnum.Ignore;
        control.FocusMode = Control.FocusModeEnum.None;
        return control;
    }

    /// <summary>A thin bronze line between two parts of a plate.</summary>
    public static T Line<T>(T line)
        where T : Separator
    {
        line.AddThemeStyleboxOverride("separator", new StyleBoxLine { Color = new Color(Bronze, 0.5f), Thickness = 1, Vertical = line is VSeparator });
        return Quiet(line);
    }

    public static HBoxContainer Row(int gap = 6, params Control[] parts) => Fill(new HBoxContainer(), gap, parts);

    public static VBoxContainer Column(int gap = 4, params Control[] parts) => Fill(new VBoxContainer(), gap, parts);

    public static void Clear(Node parent)
    {
        foreach (var child in parent.GetChildren())
        {
            parent.RemoveChild(child);
            child.QueueFree();
        }
    }

    private static T Fill<T>(T box, int gap, Control[] parts)
        where T : BoxContainer
    {
        box.AddThemeConstantOverride("separation", gap);
        foreach (var part in parts)
        {
            box.AddChild(part);
        }
        return Quiet(box);
    }
}
