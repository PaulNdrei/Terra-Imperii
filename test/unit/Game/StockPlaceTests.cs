using Godot;
using Terra.Game.Buildings;
using Terra.Game.Goods;
using Terra.Game.Land;
using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Xunit;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Tests;

/// <summary>In each building, each good has its own free place with room for all that the building takes.</summary>
public sealed class StockPlaceTests
{
    // Things can touch, and the ground is not exactly flat.
    private const float Touch = 0.02f;
    private const float Skin = 0.025f;
    private const float Uneven = 0.05f;

    public static TheoryData<BuildingType> AllBuildings => [.. Enum.GetValues<BuildingType>().Where(type => type != BuildingType.Road)];

    [Theory]
    [MemberData(nameof(AllBuildings))]
    public void Each_place_has_room_for_all_that_the_building_takes(BuildingType type)
    {
        var rooms = Read(type).Rooms;
        foreach (var isSite in (bool[])[false, true])
        {
            foreach (var (good, most) in Limits(type, isSite))
            {
                Assert.True(StockPlaces.Of(rooms, good, isSite).Most(good) >= most, $"{most} {good} do not fit. Site: {isSite}.");
            }
        }
    }

    [Theory]
    [MemberData(nameof(AllBuildings))]
    public void No_good_crosses_the_model_or_another_good(BuildingType type)
    {
        var (model, rooms) = Read(type);
        Check(rooms, false, [.. ((string[])["Body", "Roof", "Interior"]).SelectMany(part => Placed(model, rooms, part))]);
    }

    [Theory]
    [MemberData(nameof(AllBuildings))]
    public void No_good_of_a_site_crosses_the_work_or_the_rope(BuildingType type)
    {
        var (model, rooms) = Read(type);
        var stakes = Stakes.Draw(rooms.Ground);
        var rope = stakes.Faces.Chunk(3).Select(face => face.Select(corner => stakes.Points[corner]).ToArray());
        Check(rooms, true, [.. ((string[])["Stage1", "Stage2", "Stage3"]).SelectMany(part => Placed(model, rooms, part)), .. rope]);
    }

    [Theory]
    [MemberData(nameof(AllBuildings))]
    public void The_goods_stay_on_the_own_ground(BuildingType type)
    {
        var (half, rooms) = (new Vector2(BuildingKinds.Of(type).Width, BuildingKinds.Of(type).Depth), Read(type).Rooms);
        foreach (var (_, box) in Limits(type, false).SelectMany(item => Boxes(rooms, item.Good, item.Most, false)))
        {
            Assert.InRange(Math.Abs(box.Middle.X), 0, half.X + 0.1f);
            Assert.InRange(Math.Abs(box.Middle.Z), 0, half.Y + 0.1f);
        }
    }

    [Fact]
    public void The_check_sees_a_sack_in_a_wall()
    {
        var box = new Box(new(new Basis(Vector3.Up, 0.5f), new(1, 0.5f, 1)), new(0.3f, 0.5f, 0.2f));
        Assert.True(box.Crosses([new(1, -4, -5), new(1, 5, -5), new(1, 0, 9)]));
        Assert.False(box.Crosses([new(1.5f, -4, -5), new(1.5f, 5, -5), new(1.5f, 0, 9)]));
        Assert.True(box.Crosses(new Box(new(Basis.Identity, new(1.4f, 0.5f, 1)), Vector3.One * 0.25f)));
        Assert.False(box.Crosses(new Box(new(Basis.Identity, new(1.7f, 0.5f, 1)), Vector3.One * 0.25f)));
    }

    private static void Check(Rooms rooms, bool isSite, List<Vector3[]> things)
    {
        List<string> found = [];
        var all = Limits(rooms.Type, isSite).SelectMany(item => Boxes(rooms, item.Good, item.Most, isSite)).ToList();
        foreach (var (good, box) in all)
        {
            var reach = box.Half.Length();
            found.AddRange(things
                .Where(thing => Enumerable.Range(0, 3).All(axis =>
                    thing.Min(point => point[axis]) < box.Middle[axis] + reach && thing.Max(point => point[axis]) > box.Middle[axis] - reach))
                .Where(box.Crosses).Take(1).Select(thing => $"{good} at {box.Middle:0.00} crosses the model at {(thing[0] + thing[1] + thing[2]) / 3:0.00}"));
            found.AddRange(all.Where(other => other.Good > good && box.Crosses(other.Box)).Take(1).Select(other => $"{good} at {box.Middle:0.00} crosses {other.Good}"));
        }
        Assert.True(found.Count == 0, string.Join("\n", found));
    }

    private static IEnumerable<(Good Good, Box Box)> Boxes(Rooms rooms, Good good, int amount, bool isSite)
    {
        var shelf = StockPlaces.Of(rooms, good, isSite);
        var stack = shelf.OnGround ? shelf.Place.Translated(new(0, Skin, 0)) : shelf.Place;
        foreach (var unit in Stacks.Of(good, amount, 5, shelf.Form))
        {
            var place = stack * unit.Place;

            // A basket and a jar are round, so a box goes a little into them.
            var body = (good switch { Good.Bread => new(0.5f, 0.43f, 0.5f), Good.Water => new(0.29f, 0.6f, 0.29f), _ => StackTests.Body(good) }) * unit.Place.Basis.Scale;
            var foot = good == Good.Wood ? stack * (unit.Place * new Vector3(0, GoodMeshes.LogRadius, 0)) - new Vector3(0, body.Y / 2, 0) : place.Origin;

            // A log turns around its own axis, but its box does not.
            var turn = good == Good.Wood ? stack.Basis : place.Basis.Orthonormalized();
            yield return (good, new(new(turn, foot + new Vector3(0, (body.Y + Uneven) / 2, 0)), (body - new Vector3(Touch, Uneven, Touch)) / 2));
        }
        if (good == Good.Wood)
        {
            foreach (var (post, _) in Stacks.Posts(amount, shelf.Form))
            {
                yield return (good, new(new(stack.Basis, stack * new Vector3(post.X, (post.Y + Uneven) / 2, post.Z)), new(0.02f, (post.Y - Uneven) / 2, 0.02f)));
            }
        }
    }

    private static IEnumerable<Vector3[]> Placed(Glb model, Rooms rooms, string part) =>
        model.Triangles(part).Select(triangle => triangle.Select(point => rooms.Fit * point).ToArray());

    private static (Glb Model, Rooms Rooms) Read(BuildingType type)
    {
        var model = new Glb(ModelNames.Of(type));
        var (body, roof) = (model.Box("Body"), model.Box("Roof"));
        var fit = BuildingModel.Fitted(type, body, roof);
        var ground = fit * body;
        return (model, new(type, fit, new(ground.Position.X, ground.Position.Z, ground.Size.X, ground.Size.Z), fit * model.Marker("Store")));
    }

    // The rules say it, so a new limit in the rules needs a new place here.
    private static IEnumerable<(Good Good, int Most)> Limits(BuildingType type, bool isSite)
    {
        var world = new SimWorld(1, []);
        var entity = world.Create();
        world.Set(entity, new Building(type, 0, 0, 0));
        if (isSite)
        {
            world.Set(entity, new Site(0));
        }
        else if (HomeKinds.Of(type) is { } home)
        {
            world.Set(entity, new Household(home.Beds, true, 0, false, false));
        }
        foreach (var good in GoodKinds.All)
        {
            // A home takes wood only from autumn on.
            var most = good == Good.Wood && HomeKinds.Of(type) is not null && !isSite ? Pantry.WinterLogs : Storage.Limit(world, entity, good);
            if (most > 0)
            {
                yield return (good, most);
            }
        }
    }

    /// <summary>A box with any turn.</summary>
    /// <param name="Place">Its middle and its turn.</param>
    /// <param name="Half">Half of its sides.</param>
    private sealed record Box(Transform3D Place, Vector3 Half)
    {
        public Vector3 Middle => Place.Origin;

        private Vector3[] Ways { get; } = [Place.Basis.X, Place.Basis.Y, Place.Basis.Z];

        public bool Crosses(Vector3[] triangle)
        {
            Vector3[] sides = [triangle[1] - triangle[0], triangle[2] - triangle[1], triangle[0] - triangle[2]];
            return !Ways.Append(sides[0].Cross(sides[1])).Concat(sides.SelectMany(side => Ways.Select(side.Cross)))
                .Any(way => IsApart(way, triangle.Min(point => point.Dot(way)), triangle.Max(point => point.Dot(way))));
        }

        public bool Crosses(Box other) =>
            !Ways.Concat(other.Ways).Concat(Ways.SelectMany(way => other.Ways.Select(way.Cross)))
                .Any(way => IsApart(way, other.Middle.Dot(way) - other.Shadow(way), other.Middle.Dot(way) + other.Shadow(way)));

        private float Shadow(Vector3 way) => Ways.Select((side, axis) => Math.Abs(side.Dot(way)) * Half[axis]).Sum();

        private bool IsApart(Vector3 way, float low, float high) =>
            way.LengthSquared() > 1e-8f && (low > Middle.Dot(way) + Shadow(way) || high < Middle.Dot(way) - Shadow(way));
    }
}
