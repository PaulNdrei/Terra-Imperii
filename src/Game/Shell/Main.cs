using System.Globalization;
using Godot;
using Terra.Game.Camera;
using Terra.Game.Land;
using Terra.Game.People;
using Terra.Game.Updates;
using Terra.Game.World;
using Terra.Sim.Terrain;
using SimLand = Terra.Sim.Terrain.Land;
using Tree = Terra.Sim.Terrain.Tree;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Shell;

/// <summary>
/// The first scene. It builds the world, the camera and the screen parts. `--seed=2` chooses another land, and
/// `--view=x,z,zoom,turn,tilt` another first view. `--people=1000` adds people with no rules.
/// </summary>
public sealed partial class Main : Node3D
{
    private const ulong FirstSeed = 12;

    private readonly SimWorld _world = NewGame.Create(
        Arguments.Value("seed") is { } seed ? ulong.Parse(seed, CultureInfo.InvariantCulture) : FirstSeed, []);

    public override void _Ready()
    {
        AddChild(new Picture());
        AddChild(new DayLight());
        var land = new LandView(_world);
        AddChild(land);
        var start = _world.All<SimLand>()[0].Component.Start;
        AddChild(new StrategyCamera(land, Arguments.Value("view") is { } view ? CameraView.Parse(view) : FirstView.Of(land, start.X / 1000f, start.Z / 1000f)));
        AddChild(new Hud());
        if (Arguments.Value("people") is { } people)
        {
            var center = new Vector2(start.X / 1000f, start.Z / 1000f);
            AddChild(new PeopleDemo(land, center, int.Parse(people, CultureInfo.InvariantCulture), Arguments.Value("parade") is not null));
        }
        if (Arguments.Value("remove-trees") is { } count)
        {
            _ = RemoveTrees(int.Parse(count, CultureInfo.InvariantCulture));
        }
        if (Arguments.Value("capture") is { } file)
        {
            AddChild(new Capture(file));
            return;
        }
        if (Arguments.Value("measure") is { } seconds)
        {
            AddChild(new Measure(double.Parse(seconds, CultureInfo.InvariantCulture)));
            return;
        }
        AddChild(new UpdateChecker());
    }

    // `--remove-trees=200` cuts the nearest trees after the first frame, to test that the screen follows the rules.
    private async Task RemoveTrees(int count)
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var start = _world.All<SimLand>()[0].Component.Start;
        long Distance(Terra.Sim.Core.Entity entity)
        {
            var place = _world.Get<Terra.Sim.Core.Position>(entity);
            long east = place.X - start.X;
            long south = place.Z - start.Z;
            return (east * east) + (south * south);
        }
        foreach (var (entity, _) in _world.All<Tree>().OrderBy(tree => Distance(tree.Entity)).Take(count).ToList())
        {
            _world.Destroy(entity);
        }
    }
}
