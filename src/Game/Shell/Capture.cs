using System.Globalization;
using Godot;

namespace Terra.Game.Shell;

/// <summary>
/// Saves one picture and closes the game: `--capture=file.png`. `--size=1280x720` gives another
/// size, and `--after=4` waits some seconds first. It also prints how much the scene
/// costs to draw, so a check can limit it on a computer with no graphics card.
/// </summary>
public sealed partial class Capture(string file) : Node
{
    // The shadows and the light need some frames to settle.
    private const int FramesToWait = 12;
    private readonly double _seconds = double.Parse(Arguments.Value("after") ?? "0", CultureInfo.InvariantCulture);
    private double _passed;
    private int _frames;

    public Capture()
        : this("capture.png")
    {
    }

    public override void _Ready()
    {
        // Every capture has the same size, on each screen.
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        var size = (Arguments.Value("size") ?? "1600x900").Split('x').Select(int.Parse).ToArray();
        DisplayServer.WindowSetSize(new Vector2I(size[0], size[1]));
    }

    public override void _Process(double delta)
    {
        _passed += delta;
        if (++_frames < FramesToWait || _passed < _seconds)
        {
            return;
        }
        SetProcess(false);
        var error = GetViewport().GetTexture().GetImage().SavePng(file);
        var triangles = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame);
        var calls = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"CAPTURE triangles={triangles} drawCalls={calls}"));
        GetTree().Quit(error == Error.Ok ? 0 : 1);
    }
}
