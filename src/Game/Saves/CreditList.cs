using Godot;
using Terra.Game.Interface;
using Terra.Play.Words;

namespace Terra.Game.Saves;

/// <summary>The person who makes the game, and then each source: on the left what it is for, on the right whose it is.</summary>
internal sealed partial class CreditList : VBoxContainer
{
    private const float UseWidth = 310;
    private const float SourceWidth = 370;
    private const int Gap = 18;
    private readonly Texts _texts;

    public CreditList()
        : this(Texts.Load("en"))
    {
    }

    public CreditList(Texts texts)
    {
        _texts = texts;
        AddThemeConstantOverride("separation", 7);
        var author = Credits.Author;
        AddChild(Middle(Style.Text(texts[$"credits.for.{author.Id}"], 15, Style.SoftInk)));
        AddChild(Middle(new WebLink($"credits.{author.Id}", author.Names[0], 30, true)));
        foreach (var group in Credits.Groups)
        {
            AddChild(Title(texts[$"credits.{group.Id}"]));
            foreach (var credit in group.Credits)
            {
                AddChild(Row(credit));
            }
            if (group.HasNote)
            {
                var note = Style.Paragraph(texts[$"credits.{group.Id}.note"], UseWidth + Gap + SourceWidth, 13, Style.SoftInk);
                note.HorizontalAlignment = HorizontalAlignment.Center;
                AddChild(note);
            }
        }

        // A file and not a web page, because the notices must be there with no network too.
        var licenses = OS.GetExecutablePath().GetBaseDir().PathJoin(Credits.LicensesFile);
        AddChild(Middle(new WebLink("credits.licenses", new(texts["credits.licenses"], licenses))));
    }

    private HBoxContainer Row(Credit credit)
    {
        var use = Style.Paragraph(_texts[$"credits.for.{credit.Id}"], UseWidth);
        use.HorizontalAlignment = HorizontalAlignment.Right;
        var names = Style.Row(8, [.. credit.Names.Select((link, at) => new WebLink(at == 0 ? $"credits.{credit.Id}" : $"credits.{credit.Id}.{at + 1}", link))]);
        if (credit.License is { } license)
        {
            names.AddChild(Style.Text("·", 14, Style.SoftInk));
            names.AddChild(new WebLink($"credits.{credit.Id}.license", license, 13));
        }
        var source = Style.Column(0, names);
        source.CustomMinimumSize = new(SourceWidth, 0);
        if (credit.By is { } by)
        {
            source.AddChild(Style.Text(_texts["credits.by", by], 13, Style.SoftInk));
        }
        use.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        return Style.Row(Gap, use, source);
    }

    // A thin line on both sides, so the eye finds each group.
    private static HBoxContainer Title(string text)
    {
        var title = Style.Row(12, Line(), Style.Text(text, 19, Style.TerracottaDark, true), Line());
        title.CustomMinimumSize = new(0, 40);
        return title;
    }

    private static ColorRect Line() => Style.Quiet(new ColorRect
    {
        Color = new Color(Style.Bronze, 0.6f),
        CustomMinimumSize = new(0, 1),
        SizeFlagsHorizontal = SizeFlags.ExpandFill,
        SizeFlagsVertical = SizeFlags.ShrinkCenter,
    });

    private static Control Middle(Control control)
    {
        control.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        return control;
    }
}
