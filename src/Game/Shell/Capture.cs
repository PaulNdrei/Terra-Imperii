using System.Globalization;
using Godot;

namespace Terra.Game.Shell;

/// <summary>
/// Saves one picture and closes the game: `--capture=file.png`. It also prints how much the scene
/// costs to draw, so a check can limit it on a computer with no graphics card.
/// </summary>
public sealed partial class Capture(string file) : Node
{
    // The shadows and the light need some frames to settle.
    private const int FramesToWait = 12;
    private int _frames;

    public Capture()
        : this("capture.png")
    {
    }

    public override void _Ready()
    {
        // Every capture has the same size, on each screen.
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1600, 900));
    }

    public override void _Process(double delta)
    {
        if (++_frames < FramesToWait)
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
