using System.Globalization;
using Godot;
using Terra.Game.Interface;
using Terra.Game.Saves;
using Terra.Game.Shell;
using Terra.Play.Benchmark;
using Terra.Play.Pictures;

namespace Terra.Game.Benchmark;

/// <summary>The end of the trip: a plain word, two numbers, and the slowest moment with its picture.</summary>
internal sealed partial class ResultPage(TripResult result, byte[] picture) : MenuLayer
{
    private bool _isLeaving;

    public ResultPage()
        : this(null!, [])
    {
    }

    public override void _Ready()
    {
        base._Ready();
        Go(ShowFirst);
    }

    public override void _Input(InputEvent @event)
    {
        // A button does its own work.
        var isOnButton = (@event is InputEventMouse ? GetViewport().GuiGetHoveredControl() : GetViewport().GuiGetFocusOwner()) is StoneButton
            && @event is not InputEventKey { Keycode: Key.Escape };
        if (!isOnButton && TripRun.IsEnd(@event))
        {
            GetViewport().SetInputAsHandled();
            End();
        }
    }

    private void End() => LeaveOnce(Session.TakeWaiting);

    private void Again(Quality quality)
    {
        Picture.Change(Picture.Choice with { Quality = quality, IsChosen = true });
        LeaveOnce(Session.ForTrip);
    }

    // A second click must not begin a second change of the scene.
    private void LeaveOnce(Func<Start?> next)
    {
        if (!_isLeaving)
        {
            _isLeaving = true;
            Leave(next);
        }
    }

    protected override Start? Current() => null;

    protected override void ShowFirst()
    {
        static string Round(double value) => value.ToString("F0", CultureInfo.InvariantCulture);
        static Label Line(string text, int size, Color color)
        {
            var label = Style.Paragraph(text, PageWidth + 60, size, color);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            return label;
        }
        List<Control> parts =
        [
            Line(Texts["trip.quality", Texts[$"quality.{result.Quality}"]], 16, Style.SoftInk),
            Line(Texts["trip.fps", Round(result.Fps)], 20, Style.Ink),
            Line(Texts["trip.scale"], 16, Style.TerracottaDark),
            Line(Texts["trip.slowest1", Round(result.Slowest1)], 16, Style.SoftInk),
        ];
        var shown = SaveRow.Picture(picture, new(336, 189));
        shown.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        parts.Add(shown);
        parts.Add(Line(Texts["trip.moment", Texts[$"trip.{result.Moment.Part}"], Round(result.Moment.Fps)], 16, Style.Ink));
        if (result.DisturbedBy.Count > 0)
        {
            parts.Add(Line(Texts["trip.disturbed", string.Join(", ", result.DisturbedBy.Select(program => program.Name).Distinct().Take(3))], 14, Style.Bad));
        }
        var lower = FrameLog.LowerFor(result.Fps, result.Quality);
        if (lower is { } quality)
        {
            parts.Add(new StoneButton("trip.try", Texts["trip.try", Texts[$"quality.{quality}"]], () => Again(quality), 22, true));
        }
        parts.Add(Choice("menu.back", End, 22, lower is null));
        parts.Add(Line(Texts[lower is null ? "trip.any-key" : "trip.esc"], 13, Style.SoftInk));
        Page(Texts[$"pace.{result.Pace}"], [.. parts]);
    }
}
