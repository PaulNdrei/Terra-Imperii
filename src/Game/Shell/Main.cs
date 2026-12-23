using Godot;
using Terra.Game.Audio;
using Terra.Game.Camera;
using Terra.Game.Updates;
using Terra.Game.World;

namespace Terra.Game.Shell;

/// <summary>The first scene. It builds the world, the camera and the screen parts.</summary>
public sealed partial class Main : Node3D
{
    public override void _Ready()
    {
        var capture = Arguments.Value("capture");
        var hud = new Hud();
        AddChild(hud);
        if (capture is null)
        {
            // Before the world, because a thing of the world can sound from its first moment.
            AddChild(new GameAudio("roman", hud.Say));
        }
        AddChild(new DayLight());
        AddChild(new Landscape());
        AddChild(new StrategyCamera());
        if (capture is { } file)
        {
            AddChild(new Capture(file));
            return;
        }
        AddChild(new UpdateChecker());
    }
}
