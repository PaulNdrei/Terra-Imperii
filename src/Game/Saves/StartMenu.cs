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
        var title = _title = Style.Text("Terra Imperii", Style.Great, Style.Marble, true);
        title.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        title.OffsetTop = 46;
        title.HorizontalAlignment = HorizontalAlignment.Center;
        title.AddThemeColorOverride("font_outline_color", new Color(Style.Ink, 0.75f));
        title.AddThemeConstantOverride("outline_size", 14);
        Root.AddChild(title);
        var version = new WordStrip(Style.Small) { Text = Hud.NameWithVersion };
        Root.AddChild(version);
        version.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight, Control.LayoutPresetMode.Minsize, 14);
        Root.MoveChild(version, 0);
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

    public override void ShowTitle(bool isShown)
    {
        _title.Visible = isShown;
        IsShaded = !isShown;
        LeaveTop(isShown ? TitleHeight : 0);
    }

    protected override void ShowFirst()
    {
        ShowTitle(true);
        List<Control> parts = [];
        if (Session.Folder.Newest is { Header: { } header } save)
        {
            parts.Add(Choice("menu.continue", () => Open(save.Path), Style.Start, true));
            var about = Style.Text($"{SaveWords.When(header)} · {SaveWords.About(Texts, header)}", Style.Body, Style.SoftInk);
            about.HorizontalAlignment = HorizontalAlignment.Center;
            parts.Add(about);
            if (Session.Folder.HidesNewer)
            {
                // The player remembers a later moment, so the screen must say why it is not here.
                parts.Add(Style.Paragraph(Texts["saves.skipped"], PageWidth, Style.Body, Style.Bad));
            }
            parts.Add(Choice("menu.new", () => Go(ShowNew), Style.Part));
        }
        else
        {
            parts.Add(Choice("menu.new", () => Go(ShowNew), Style.Start, true));
            if (Session.Folder.HidesNewer)
            {
                parts.Add(Style.Paragraph(Texts["saves.none-good"], PageWidth, Style.Body, Style.Bad));
            }
        }
        parts.Add(Choice("menu.together", () => Lend(new TogetherMenu()), Style.Part));
        parts.Add(Choice("menu.load", () => Go(ShowLoad), Style.Part));
        parts.Add(Choice("menu.achievements", () => Go(() =>
        {
            ShowTitle(false);
            ShowAchievements(null);
        }), Style.Part));
        parts.Add(Choice("menu.options", () => Go(ShowOptions), Style.Part));

        // Side by side, so that a small screen also has room for a message and for the key of the music.
        Control[] last = [Choice("menu.credits", () => Go(ShowCredits), Style.Part), Choice("menu.quit", () => Closing.Quit(GetTree()), Style.Part)];
        foreach (var button in last)
        {
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        }
        parts.Add(Style.Row(10, last));
        Page("", [.. parts]);
    }

    private void ShowCredits() =>
        Page(Texts["menu.credits"], new CreditList(Texts), Choice("menu.back", () => Go(ShowFirst)));
}
