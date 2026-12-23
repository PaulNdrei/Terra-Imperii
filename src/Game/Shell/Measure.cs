using System.Globalization;
using Godot;

namespace Terra.Game.Shell;

/// <summary>
/// Measures the speed of the current view and closes the game: `--measure=8`, in seconds. The window has the pixels of
/// the screen of the target laptop.
/// </summary>
public sealed partial class Measure(double seconds) : Node
{
    // The first frames load the shaders, so they do not count.
    private const double SecondsToWait = 4;
    private readonly List<double> _frames = [];
    private double _passed;
    private ulong _last;

    public Measure()
        : this(8)
    {
    }

    public override void _Ready()
    {
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, true);
        DisplayServer.WindowSetSize(new Vector2I(2560, 1600));
        DisplayServer.WindowSetPosition(Vector2I.Zero);
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
    }

    public override void _Process(double delta)
    {
        var now = Time.GetTicksUsec();
        var frame = (now - _last) / 1e6;
        _last = now;
        _passed += delta;
        if (_passed < SecondsToWait)
        {
            return;
        }
        _frames.Add(frame);
        if (_passed < SecondsToWait + seconds)
        {
            return;
        }
        SetProcess(false);
        _frames.Sort();
        var slow = _frames.TakeLast(Math.Max(1, _frames.Count / 100)).Average();
        var size = DisplayServer.WindowGetSize();
        var triangles = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame);
        var calls = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
        GD.Print(string.Create(
            CultureInfo.InvariantCulture,
            $"MEASURE fps={1 / _frames.Average():F1} slowest1%={1 / slow:F1} size={size.X}x{size.Y} scale={GetViewport().Scaling3DScale:F2} triangles={triangles} drawCalls={calls}"));
        GetTree().Quit();
    }
}
