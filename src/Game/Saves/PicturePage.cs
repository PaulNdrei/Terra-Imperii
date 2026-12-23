using Godot;
using Terra.Game.Interface;
using Terra.Game.Shell;
using Terra.Play.Pictures;

namespace Terra.Game.Saves;

/// <summary>The page of the picture settings. Each choice shows at once in the city behind it.</summary>
internal abstract partial class MenuLayer
{
    private const float ChoiceWidth = 440;

    protected void ShowPicture()
    {
        var now = Picture.Choice;
        Page(
            Texts["menu.picture"],
            Group("picture.quality", $"quality.{now.Quality}.help", [.. Enum.GetValues<Quality>().Select(quality => Pick($"quality.{quality}", now with { Quality = quality, IsChosen = true }, now.Quality == quality))]),
            Group("picture.screen", "picture.screen.help", Pick("screen.window", now with { IsFullScreen = false }, !now.IsFullScreen), Pick("screen.full", now with { IsFullScreen = true }, now.IsFullScreen)),
            Group("picture.limit", "picture.limit.help", [.. PictureChoice.Limits.Select(limit => Pick($"limit.{limit}", now with { Limit = limit }, now.Limit == limit))]),
            Choice("menu.benchmark", () => Leave(Session.ForTrip)),
            Style.Paragraph(Texts["menu.benchmark.help"], ChoiceWidth, 14, Style.SoftInk),
            Choice("menu.back", () => Go(ShowOptions)));
    }

    // The clay button is the choice of this moment.
    private StoneButton Pick(string key, PictureChoice choice, bool isNow) => Choice(key, () => Take(key, choice), 19, isNow);

    private void Take(string key, PictureChoice choice)
    {
        Picture.Change(choice);
        Go(ShowPicture);

        // The page is new, and the keyboard must stay where it was.
        _middle.FindChildren("*", owned: false).OfType<StoneButton>().LastOrDefault(button => button.Key == key)?.CallDeferred(Control.MethodName.GrabFocus);
    }

    private static VBoxContainer Group(string title, string help, params StoneButton[] choices)
    {
        var row = Style.Row(8);
        foreach (var choice in choices)
        {
            choice.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            choice.SizeFlagsStretchRatio = 1;
            row.AddChild(choice);
        }
        return Style.Column(4, Style.Text(Texts[title], 17), row, Style.Paragraph(Texts[help], ChoiceWidth, 14, Style.SoftInk));
    }
}
