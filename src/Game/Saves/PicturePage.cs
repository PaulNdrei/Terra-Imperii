using Godot;
using Terra.Game.Interface;
using Terra.Game.Net;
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
            Group("picture.quality", Helps(now.Shown), [.. Enum.GetValues<Quality>().Select(quality => Pick($"quality.{quality}", now.Choose(quality), now.Shown == quality))]),
            Group("picture.screen", Help("picture.screen.help"), Pick("screen.window", now with { IsFullScreen = false }, !now.IsFullScreen), Pick("screen.full", now with { IsFullScreen = true }, now.IsFullScreen)),
            Group("picture.limit", Help("picture.limit.help"), [.. PictureChoice.Limits.Select(limit => Pick($"limit.{limit}", now with { Limit = limit }, now.Limit == limit))]),
            Choice("menu.benchmark", TestSpeed),
            Help("menu.benchmark.help"),
            Choice("menu.back", () => Go(ShowOptions)));
    }

    private void TestSpeed()
    {
        if (Together.IsOn)
        {
            // The test needs another city, and that would close this one for the other players.
            Say(Texts["together.no-trip"]);
            return;
        }
        Leave(Session.ForTrip);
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

    private static Label Help(string key) => Style.Paragraph(Texts[key], ChoiceWidth, 14, Style.SoftInk);

    // All helps are in the same place and only one is visible, so the page never changes its height under the mouse.
    private static MarginContainer Helps(Quality shown)
    {
        var place = Style.Quiet(new MarginContainer());
        foreach (var quality in Enum.GetValues<Quality>())
        {
            var help = Help($"quality.{quality}.help");
            help.SelfModulate = quality == shown ? Colors.White : Colors.Transparent;
            help.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
            place.AddChild(help);
        }
        return place;
    }

    private static VBoxContainer Group(string title, Control help, params StoneButton[] choices)
    {
        var row = Style.Row(8);
        foreach (var choice in choices)
        {
            choice.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            choice.SizeFlagsStretchRatio = 1;
            row.AddChild(choice);
        }
        return Style.Column(4, Style.Text(Texts[title], 17), row, help);
    }
}
