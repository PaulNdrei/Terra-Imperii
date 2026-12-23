using System.Globalization;
using Godot;

namespace Terra.Game.Shell;

/// <summary>
/// Prints how many seconds each part of the start takes, so the log of a slow start shows the slow part at once:
/// `START engine=0.51 rules=0.12 ...`. `scripts/lib/capture-log.ts` reads it.
/// </summary>
internal sealed class StartTimes
{
    // Another city is a new scene, but not a new start.
    private static bool _isPrinted;
    private readonly List<string> _parts = [];
    private ulong _from;

    /// <summary>Ends a part that began at the end of the one before. The first part begins with the program.</summary>
    public void End(string part)
    {
        var now = Time.GetTicksMsec();
        _parts.Add(string.Create(CultureInfo.InvariantCulture, $"{part}={(now - _from) / 1000.0:F2}"));
        _from = now;
    }

    /// <summary>Waits for the first picture, which makes the shaders ready, and then prints all parts.</summary>
    public async void PrintAfterFirstPicture(SceneTree tree)
    {
        // The signal comes before the frame is drawn, so the second one is after the first picture.
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        if (_isPrinted)
        {
            return;
        }
        _isPrinted = true;
        End("first-picture");
        GD.Print($"START {string.Join(' ', _parts)}");
    }
}
