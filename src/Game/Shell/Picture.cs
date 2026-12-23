using Godot;

namespace Terra.Game.Shell;

/// <summary>
/// Keeps the picture fast on a large screen. The world has a limit of pixels, and FSR makes it as large as the screen.
/// The text and the buttons always use every pixel.
/// </summary>
public sealed partial class Picture : Node
{
    private const float MostPixels = 3_000_000;

    public override void _Ready()
    {
        GetViewport().SizeChanged += Fit;
        Fit();
    }

    public override void _ExitTree() => GetViewport().SizeChanged -= Fit;

    private void Fit()
    {
        var size = DisplayServer.WindowGetSize();
        var scale = Mathf.Clamp(Mathf.Sqrt(MostPixels / Mathf.Max(1, size.X * size.Y)), 0.5f, 1);
        var view = GetViewport();
        view.Scaling3DMode = scale < 0.99f ? Viewport.Scaling3DModeEnum.Fsr : Viewport.Scaling3DModeEnum.Bilinear;
        view.Scaling3DScale = scale;
    }
}
