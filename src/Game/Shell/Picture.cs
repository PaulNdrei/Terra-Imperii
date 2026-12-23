using Godot;
using Terra.Play.Pictures;

namespace Terra.Game.Shell;

/// <summary>
/// The picture settings of the player, and the details that they give. It also keeps the picture fast on a large screen:
/// the world has a limit of pixels, and FSR makes it as large as the screen. The text and the buttons always use every
/// pixel. `--quality=low` chooses for a picture, a test or a measure.
/// </summary>
public sealed partial class Picture : Node
{
    private const string Section = "picture";
    private static Picture? _current;

    public static PictureChoice Choice { get; private set; } = Start();

    /// <summary>What the quality means now. The parts of the world read it in each frame, so a change shows at once.</summary>
    public static PictureDetails Details { get; private set; } = PictureDetails.Of(Choice.Quality);

    /// <summary>Shows the choice at once, and keeps it for the next start.</summary>
    public static void Change(PictureChoice choice)
    {
        var isOtherScreen = choice.IsFullScreen != Choice.IsFullScreen;
        (Choice, Details) = (choice, PictureDetails.Of(choice.Quality));
        choice.Write((key, value) => Settings.Set(Section, key, value));
        _current?.Apply();
        if (isOtherScreen)
        {
            ShowScreen();
        }
    }

    /// <summary>A measure needs all pictures that the computer can make.</summary>
    public static void HoldLimit(bool isHeld) => Engine.MaxFps = isHeld ? 0 : Choice.Limit;

    public override void _Ready()
    {
        _current = this;
        GetViewport().SizeChanged += Fit;
        Apply();
        if (Choice.IsFullScreen)
        {
            ShowScreen();
        }
    }

    public override void _ExitTree()
    {
        GetViewport().SizeChanged -= Fit;
        _current = _current == this ? null : _current;
    }

    private static PictureChoice Start()
    {
        var choice = PictureChoice.Read(key => Settings.Text(Section, key));
        return PictureChoice.QualityOf(Arguments.Value("quality")) is { } quality ? choice with { Quality = quality } : choice;
    }

    private static void ShowScreen()
    {
        // A robot and a picture have a window of a fixed size.
        var mode = Choice.IsFullScreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Maximized;
        if (Settings.IsOfPlayer && DisplayServer.WindowGetMode() != mode)
        {
            DisplayServer.WindowSetMode(mode);
        }
    }

    private void Apply()
    {
        HoldLimit(false);
        Fit();
    }

    private void Fit()
    {
        var size = DisplayServer.WindowGetSize();
        var scale = Mathf.Clamp(Mathf.Sqrt((float)Details.Pixels / Mathf.Max(1, size.X * size.Y)), 0.5f, 1);
        var view = GetViewport();
        view.Scaling3DMode = scale < 0.99f ? Viewport.Scaling3DModeEnum.Fsr : Viewport.Scaling3DModeEnum.Bilinear;
        view.Scaling3DScale = scale;
    }
}
