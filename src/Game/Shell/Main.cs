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
        AddChild(new DayLight());
        AddChild(new Landscape());
        AddChild(new StrategyCamera());
        AddChild(new Hud());
        if (Arguments.Value("capture") is { } file)
        {
            AddChild(new Capture(file));
            return;
        }
        AddChild(new GameAudio("roman"));
        AddChild(new UpdateChecker());
    }
}
