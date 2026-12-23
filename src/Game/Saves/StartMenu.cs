using Godot;
using Terra.Game.Camera;
using Terra.Game.Interface;
using Terra.Game.Net;
using Terra.Game.Shell;
using Terra.Play.Saves;
using Terra.Play.Words;

namespace Terra.Game.Saves;

/// <summary>The first screen. The last city lives behind it, and the camera goes slowly around.</summary>
internal sealed partial class StartMenu(StrategyCamera camera) : MenuLayer
{
    private const float TurnInSecond = 0.012f;
    private const float TitleHeight = 130;
    private static readonly string[] CreditLines = ["heights", "plants", "changed", "people", "engine"];
    private CameraView _view;
    private Label _title = null!;

    public StartMenu()
        : this(null!)
    {
    }

    public override void _Ready()
    {
        base._Ready();
        var view = camera.View;
        _view = view with { Zoom = Mathf.Clamp(view.Zoom, 45, 110), Tilt = Mathf.Clamp(view.Tilt, 0.28f, 0.6f) };
        var title = _title = Style.Text("Terra Imperii", 74, Style.Marble, true);
        title.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        title.OffsetTop = 46;
        title.HorizontalAlignment = HorizontalAlignment.Center;
        title.AddThemeColorOverride("font_outline_color", new Color(Style.Ink, 0.75f));
        title.AddThemeConstantOverride("outline_size", 14);
        Root.AddChild(title);
        Go(ShowFirst);
        Say(Together.TakeLastWords());
    }

    public override void _Process(double delta)
    {
        // It also holds the camera when somebody presses an arrow.
        _view = _view with { Turn = _view.Turn + (TurnInSecond * (float)delta) };
        camera.Show(_view);
    }

    protected override Start? Current() => null;

    protected override void ShowFirst()
    {
        _title.Visible = true;
        LeaveTop(TitleHeight);
        List<Control> parts = [];
        if (Session.Folder.Newest is { Header: { } header } save)
        {
            parts.Add(Choice("menu.continue", () => Open(save.Path), 38, true));
            var about = Style.Text($"{SaveWords.When(header)} · {SaveWords.About(Texts, header)}", 15, Style.SoftInk);
            about.HorizontalAlignment = HorizontalAlignment.Center;
            parts.Add(about);
            if (Session.Folder.HidesNewer)
            {
                // The player remembers a later moment, so the screen must say why it is not here.
                parts.Add(Style.Paragraph(Texts["saves.skipped"], PageWidth, 15, Style.Bad));
            }
            parts.Add(Choice("menu.new", () => Go(ShowNew), 22));
        }
        else
        {
            parts.Add(Choice("menu.new", () => Go(ShowNew), 38, true));
            if (Session.Folder.HidesNewer)
            {
                parts.Add(Style.Paragraph(Texts["saves.none-good"], PageWidth, 15, Style.Bad));
            }
        }
        parts.Add(Choice("menu.together", () => Lend(new TogetherMenu()), 22));
        parts.Add(Choice("menu.load", () => Go(ShowLoad), 22));
        parts.Add(Choice("menu.achievements", () => Go(() =>
        {
            // The page needs the whole height of a small screen.
            _title.Visible = false;
            LeaveTop(0);
            ShowAchievements(null);
        }), 22));
        parts.Add(Choice("menu.options", () => Go(ShowOptions), 22));

        // Side by side, so that a small screen also has room for a message and for the key of the music.
        Control[] last = [Choice("menu.credits", () => Go(ShowCredits), 22), Choice("menu.quit", () => Closing.Quit(GetTree()), 22)];
        foreach (var button in last)
        {
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        }
        parts.Add(Style.Row(10, last));
        Page("", [.. parts]);
    }

    // The licenses of the maps ask for this. docs/credits.md says the same.
    private void ShowCredits() =>
        Page(
            Texts["menu.credits"],
            [
                .. CreditLines.Select(line => Style.Paragraph(Texts[$"credits.{line}"], PageWidth, 15)),
                Choice("menu.back", () => Go(ShowFirst)),
            ]);
}
