using Godot;
using Terra.Game.Audio;
using Terra.Game.Buildings;
using Terra.Game.Camera;
using Terra.Game.Farms;
using Terra.Game.Goods;
using Terra.Game.Land;
using Terra.Game.Play.Crowd;
using Terra.Play.Time;
using Terra.Sim;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>
/// The living city: it runs the rules beside the picture, and draws the buildings, the fields, the goods and the
/// people. Add it after the land and the camera.
/// </summary>
public sealed partial class GameView(SimWorld world, LandView land, StrategyCamera camera) : Node3D
{
    // A video has a fixed time for each picture, so the rules must wait for the pictures.
    private readonly GameClock _clock = new(world, GameRules.Systems(), Engine.GetWriteMoviePath().Length == 0);

    private CityView _city = null!;
    private FarmsView _farms = null!;
    private RoadView _roads = null!;
    private GoodsView _goods = null!;
    private PeopleView _people = null!;

    public override void _Ready()
    {
        var paints = new Paints(land);
        AddChild(_city = new CityView(world, land, paints));
        AddChild(_farms = new FarmsView(world, land, paints));
        AddChild(_roads = new RoadView(world, land, paints));
        AddChild(_goods = new GoodsView(world, land, _city, paints));

        // Another class can draw the people: it only has to be an ICrowd.
        var crowd = new SimpleCrowd(paints);
        AddChild(crowd);
        _people = new PeopleView(_clock, land, _city, crowd);
        _people.Struck += (motion, place) => Sounds.PlayAt(motion switch
        {
            Motion.Chop => Sound.Axe,
            Motion.Dig => Sound.Pick,
            _ => Sound.Hammer,
        }, place);
        _ = camera;
        Follow();
    }

    public override void _Process(double delta)
    {
        if (_clock.Update(delta))
        {
            Follow();
        }
        _people.Show(delta);
    }

    public override void _ExitTree() => _clock.Dispose();

    private void Follow()
    {
        _city.Follow();
        _farms.Follow();
        _roads.Follow();
        _goods.Follow();
    }
}
