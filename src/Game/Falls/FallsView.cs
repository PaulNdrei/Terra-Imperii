using Godot;
using Terra.Game.Audio;
using Terra.Game.Land;
using Terra.Game.Life;
using Terra.Game.Moments;
using Terra.Game.World;
using Terra.Play.Falls;
using Terra.Play.Time;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using SimTree = Terra.Sim.Terrain.Tree;

namespace Terra.Game.Falls;

/// <summary>
/// Shows each tree that falls. The rules say when and to which side, so the picture follows the clock of the game: it stops
/// in a pause, and it is the same on each computer.
/// </summary>
internal sealed partial class FallsView(GameClock clock, LandView land, WildLife life) : Node3D
{
    private const int Most = 24;

    // Nobody sees a leaf from farther away.
    private const float Near = 90;
    private const float Middle = 48;
    private const float Far = 105;
    private const int LeavesOfTree = 90;

    private readonly Dictionary<int, Shown> _shown = [];
    private readonly Dictionary<TreeShape, (Mesh Butt, CrownForm Crown)> _forms = [];
    private readonly RandomNumberGenerator _random = new();
    private FallDebris _debris = null!;

    public FallsView()
        : this(null!, null!, null!)
    {
    }

    public override void _Ready()
    {
        AddChild(_debris = new FallDebris());
        foreach (var shape in Enum.GetValues<TreeShape>())
        {
            _forms[shape] = (StumpMeshes.Butt(shape), CrownForm.Of(shape));
        }
        var paint = land.Paint("res://Falls/falling_tree.gdshader");
        AddChild(new WarmUp(Scatter.Make(_forms[TreeShape.Oak].Butt, paint, [new(Vector3.Zero, 0, Vector3.One, Colors.White)], GeometryInstance3D.ShadowCastingSetting.On)));
    }

    public override void _Process(double delta)
    {
        var world = clock.Shown;
        foreach (var (entity, falling) in world.All<Falling>())
        {
            if (!_shown.ContainsKey(entity.Id) && _shown.Count < Most)
            {
                Begin(entity, world.Get<Stump>(entity), falling);
            }
        }
        var ticks = clock.Before.Now + ((world.Now - clock.Before.Now) * (double)clock.Blend);
        foreach (var (id, shown) in _shown.ToList())
        {
            var now = (float)((ticks - shown.Since) / Terra.Sim.Core.World.TicksPerSecond);
            if (now >= TreeFall.Ends)
            {
                shown.Tree.QueueFree();
                _shown.Remove(id);
                continue;
            }
            shown.Tree.Show(now, land.Winter());
            Follow(shown, now);
        }
        _debris.Move(clock.IsPaused ? 0 : (float)delta * Math.Min(clock.Speed, 3));
    }

    private void Begin(Entity entity, Stump stump, Falling falling)
    {
        var tree = PlantedTrees.Of(clock.Shown, entity, new SimTree(stump.Kind, stump.SizePermille, stump.Turn));
        var place = new Vector3(tree.X, land.HeightAt(tree.X, tree.Z), tree.Z);
        var far = GetViewport().GetCamera3D()?.GlobalPosition.DistanceTo(place) ?? 0;
        var (butt, crown) = _forms[tree.Shape];
        var node = new FallingTree(tree, new(falling.AlongX, falling.AlongZ), land, far < Middle ? 0 : far < Far ? 1 : 2, butt, crown);
        AddChild(node);
        _shown[entity.Id] = new(node, stump.Since) { IsNear = far < Near };
        if (clock.Shown.Now - stump.Since < Terra.Sim.Core.World.TicksPerSecond)
        {
            Moments.Moments.Show(Moment.TreeFalls, place);
        }
    }

    private void Follow(Shown shown, float now)
    {
        var tree = shown.Tree;
        if (!shown.IsBroken && now >= TreeFall.Breaks)
        {
            shown.IsBroken = true;
            life.Frighten(tree.Position);
        }
        if (shown.IsNear && now is > 0.4f and < TreeFall.Lands)
        {
            // The crown shakes while the wood cracks, and the air takes more leaves in the fall.
            shown.Loose += (now < TreeFall.Breaks ? 5 * now / TreeFall.Breaks : 26) * (now - shown.Last);
            for (; shown.Loose >= 1; shown.Loose--)
            {
                Leaf(tree, Vector3.Zero, 0.4f);
            }
        }
        if (!shown.IsDown && now >= TreeFall.Lands)
        {
            shown.IsDown = true;

            // A loaded game can begin when the tree already lies.
            if (now < TreeFall.Lands + 1)
            {
                Moments.Moments.Show(Moment.TreeLands, tree.At((tree.Low + tree.High) / 2, Vector3.Zero));
                if (shown.IsNear)
                {
                    Land(tree);
                }
            }
        }
        if (shown.IsNear && shown.Last < TreeFall.TrunkGoes && now >= TreeFall.TrunkGoes)
        {
            Stack(tree);
        }
        shown.Last = now;
    }

    // The crown throws its leaves up, and the dust goes away to both sides of the trunk.
    private void Land(FallingTree tree)
    {
        for (var i = 0; i < LeavesOfTree; i++)
        {
            Leaf(tree, Vector3.Up * _random.RandfRange(0.8f, 3.6f), 2.2f);
        }
        const int clouds = 18;
        var side = new Vector3(-tree.Along.Y, 0, tree.Along.X);
        for (var i = 0; i < clouds; i++)
        {
            var share = (i + _random.Randf()) / clouds;
            var at = tree.At(Mathf.Lerp(1.5f, tree.High, share), Vector3.Zero);
            var way = side * (i % 2 == 0 ? 1 : -1) * _random.RandfRange(0.9f, 2.4f);
            var isCrown = share * tree.High > tree.Low;
            at += way.Normalized() * (isCrown ? tree.Wide * 0.5f : 0.4f);
            at.Y = land.HeightAt(at.X, at.Z) + 0.35f;
            _debris.Puff(at, way + (new Vector3(tree.Along.X, 0, tree.Along.Y) * share), isCrown ? 3.4f : 2, isCrown ? 0.5f : 0.38f);
        }
    }

    // The logs roll beside the trunk, and the ground answers a little.
    private void Stack(FallingTree tree)
    {
        var world = clock.Shown;
        var foot = new Vector3(tree.Tree.X, 0, tree.Tree.Z);
        foreach (var (entity, pile) in world.All<Pile>())
        {
            var at = world.Get<Position>(entity);
            var place = new Vector3(at.X / 1000f, 0, at.Z / 1000f);
            if (pile.Good == Good.Wood && place.DistanceTo(foot) < 2.5f)
            {
                for (var i = 0; i < 6; i++)
                {
                    var way = Vector3.Right.Rotated(Vector3.Up, (i + _random.Randf()) * Mathf.Tau / 6);
                    var edge = place + (way * 0.7f);
                    _debris.Puff(edge with { Y = land.HeightAt(edge.X, edge.Z) + 0.3f }, way * 0.8f, 1.6f, 0.5f);
                }
                Sounds.PlayAt(Sound.LogDown, place with { Y = land.HeightAt(place.X, place.Z) });
                return;
            }
        }
    }

    private void Leaf(FallingTree tree, Vector3 up, float wide)
    {
        var winter = land.Winter();
        var isBare = BareTrees.Is(tree.Tree.Shape);
        if (isBare && _random.Randf() < winter * 1.2f)
        {
            return;
        }
        var turn = _random.RandfRange(0, Mathf.Tau);
        var out1 = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
        var share = _random.Randf();
        var place = tree.At(Mathf.Lerp(tree.Low, tree.High, share), out1 * tree.Wide * _random.RandfRange(0.3f, 0.9f) * (1 - (share * 0.5f)));
        var ground = land.HeightAt(place.X, place.Z);
        place.Y = Mathf.Max(place.Y, ground + 0.2f);
        _debris.Drop(place, up + (out1 * _random.RandfRange(0.1f, wide)), ground, ColorOf(tree.Tree.Shape, isBare ? land.Autumn() : 0));
    }

    private static Color ColorOf(TreeShape shape, float autumn) => shape switch
    {
        TreeShape.Olive => new Color("8b9c68"),
        TreeShape.Fir or TreeShape.Cypress => new Color("3f6236"),
        TreeShape.StonePine => new Color("55803c"),
        TreeShape.Oak => new Color("5f8436"),
        _ => new Color("77993f"),
    } is var green ? green.Lerp(new Color("d9973a"), autumn) : default;

    private sealed class Shown(FallingTree tree, long since)
    {
        public FallingTree Tree { get; } = tree;

        public long Since { get; } = since;

        public bool IsNear { get; init; }

        public bool IsBroken { get; set; }

        public bool IsDown { get; set; }

        public float Last { get; set; }

        public float Loose { get; set; }
    }
}
