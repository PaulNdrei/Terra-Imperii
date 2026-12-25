using Godot;
using Terra.Game.Buildings;
using Terra.Game.Goods;
using Terra.Game.Land;
using Terra.Game.Play;
using Terra.Game.World;
using Terra.Play.Details;
using Terra.Play.Time;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Transport;

namespace Terra.Game.Transport;

/// <summary>
/// Draws the carts with their loads. A cart moves in each picture, as the people do. The one of a body that the player
/// leads follows this body and not the rules, which are some steps behind.
/// </summary>
internal sealed partial class CartsView : Node3D
{
    private const float Range = 240;

    private readonly GameClock _clock;
    private readonly LandView _land;
    private readonly PeopleView _people;
    private readonly Paints _paints;
    private readonly ArrayMesh _body = CartMesh.Body();
    private readonly ArrayMesh _wheel = CartMesh.Wheel();
    private readonly Dictionary<int, Cart> _carts = [];
    private readonly Appearance _near = new(Range);
    private readonly StrangerFade _strangers;
    private float _shown = 1;

    public CartsView(GameClock clock, LandView land, PeopleView people, Paints paints)
    {
        (_clock, _land, _people, _paints) = (clock, land, people, paints);
        _strangers = new(clock.Shown);
        AddChild(new WarmUp(
            new MeshInstance3D { Mesh = _wheel, MaterialOverride = paints.Solid }, new MeshInstance3D { Mesh = _wheel, MaterialOverride = paints.Fading }));
    }

    public CartsView()
        : this(null!, null!, null!, null!)
    {
    }

    /// <summary>The carts that the player can choose now, for the pointer and the marks.</summary>
    public IEnumerable<(int Id, Transform3D Place)> Places => _carts.Where(item => item.Value.Shown >= 1).Select(item => (item.Key, item.Value.Place));

    /// <summary>Call it after the people have their places.</summary>
    /// <param name="delta">The time of the picture.</param>
    /// <param name="speed">How fast the time of the game goes, or 0 in a pause.</param>
    public void Show(float delta, int speed)
    {
        var world = _clock.Shown;
        Fade(delta);
        foreach (var (entity, carrier) in world.All<Carrier>())
        {
            if (!_carts.TryGetValue(entity.Id, out var cart))
            {
                _carts[entity.Id] = cart = new Cart(_body, _wheel);
                AddChild(cart.Node);
                Paint(cart);
            }
            var (wheels, poles) = PlaceOf(entity, carrier);
            cart.Move(CartPose.On(wheels, poles, _land.BelowWheels(wheels)));
            var before = cart.Shown;
            cart.Shown = _strangers.Of(world, entity, before, delta * speed);
            if (cart.Load(carrier, entity.Id, Culture.OfThing(world, entity)) || cart.Shown != before)
            {
                Paint(cart);
            }
        }
        _strangers.EndPicture();
        foreach (var gone in _carts.Keys.Where(id => !world.Has<Carrier>(new(id))).ToArray())
        {
            _carts[gone].Node.QueueFree();
            _carts.Remove(gone);
        }
    }

    private (Vector2 Wheels, Vector2 Poles) PlaceOf(Entity entity, Carrier carrier)
    {
        if (_people.Led is { Wheels: { } own } led && led.Person == carrier.Leader)
        {
            return (own, led.Place);
        }
        var (wheels, poles) = (Metres(_clock.Shown.Get<Position>(entity)), Metres(carrier.Poles));
        return _clock.Before.TryGet<Carrier>(entity, out var before)
            ? (Metres(_clock.Before.Get<Position>(entity)).Lerp(wheels, _clock.Blend), Metres(before.Poles).Lerp(poles, _clock.Blend))
            : (wheels, poles);
    }

    private void Fade(float delta)
    {
        if (GetViewport()?.GetCamera3D() is not { } camera)
        {
            return;
        }
        var eye = camera.GlobalPosition;
        var shown = _near.Follow(eye.Y - _land.HeightAt(eye.X, eye.Z), delta);
        if (shown == _shown)
        {
            return;
        }
        _shown = shown;
        Visible = shown > 0;
        foreach (var cart in _carts.Values)
        {
            Paint(cart);
        }
    }

    private void Paint(Cart cart)
    {
        var shown = Mathf.Min(_shown, cart.Shown);
        cart.Node.Visible = shown > 0;
        foreach (var part in cart.Node.GetChildren().OfType<GeometryInstance3D>())
        {
            part.MaterialOverride = shown < 1 ? _paints.Fading : _paints.Solid;
            part.SetInstanceShaderParameter("shown", shown);
        }
    }

    private static Vector2 Metres(Position at) => new(at.X / 1000f, at.Z / 1000f);

    private sealed class Cart
    {
        private readonly MeshInstance3D _left;
        private readonly MeshInstance3D _right;
        private readonly MultiMeshInstance3D _goods = new();
        private readonly float[] _turns = new float[2];
        private (Good, int) _load;
        private bool _isPlaced;

        public Cart(Mesh body, Mesh wheel)
        {
            (_left, _right) = (new() { Mesh = wheel }, new() { Mesh = wheel });
            Node.AddChild(new MeshInstance3D { Mesh = body });
            Node.AddChild(_left);
            Node.AddChild(_right);
            Node.AddChild(_goods);
        }

        public Node3D Node { get; } = new();

        public Transform3D Place { get; private set; }

        /// <summary>How much the city sees of it, from 0 to 1.</summary>
        public float Shown { get; set; }

        public void Move(Transform3D place)
        {
            for (var i = 0; i < 2; i++)
            {
                var side = i == 0 ? 1 : -1;
                _turns[i] = _isPlaced ? Mathf.PosMod(_turns[i] + (CartPose.Rolled(Place, place, side) / CartMesh.Radius), Mathf.Tau) : 0;
                (i == 0 ? _left : _right).Transform = new(new Basis(Vector3.Right, _turns[i]), new(side * CartPose.Track, CartMesh.Radius, 0));
            }
            (_isPlaced, Place, Node.Transform) = (true, place, place);
        }

        /// <summary>It is true when the load is another one than in the last picture.</summary>
        public bool Load(Carrier carrier, int seed, Civilization people)
        {
            if (_load == (carrier.Load, carrier.Amount))
            {
                return false;
            }
            _load = (carrier.Load, carrier.Amount);
            if (carrier.Load == Good.None)
            {
                _goods.Multimesh = null;
                return true;
            }
            var look = GoodLooks.Of(carrier.Load, people);
            var places = CartLoad.Places(look, carrier.Amount, seed, carrier.Kind.Capacity(carrier.Load));
            var many = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = look.Mesh, InstanceCount = places.Length };
            for (var i = 0; i < places.Length; i++)
            {
                many.SetInstanceTransform(i, places[i]);
            }
            _goods.Multimesh = many;
            return true;
        }
    }
}
