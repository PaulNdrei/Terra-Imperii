using Godot;
using Terra.Game.Buildings;
using Terra.Sim.Buildings;
using Terra.Sim.Goods;
using Terra.Sim.Homes;

namespace Terra.Game.Goods;

/// <summary>A place for a good at a building, in the space of the site.</summary>
/// <param name="Place">The middle of the stack.</param>
/// <param name="Wide">The units side by side, or 0 for the usual number.</param>
/// <param name="Most">More units have no room, so the picture leaves them out.</param>
/// <param name="OnGround">Outside, the stack stands on the land and not on the floor.</param>
internal readonly record struct Shelf(Transform3D Place, int Wide, int Most, bool OnGround);

/// <summary>Where each building keeps its goods, so that the player sees how full it is.</summary>
internal static class StockPlaces
{
    public static Shelf Of(BuildingView view, Good good, bool isSite)
    {
        var ground = view.Model.Ground;
        var number = (int)good - 1;
        if (isSite)
        {
            // Beside the front, where the carriers come from.
            return new(At(ground.End.X - 1.3f - (number * 1.9f), 0, ground.End.Y + 0.1f, 0.1f * number), 0, 40, true);
        }
        if (view.Building.Type == BuildingType.Store)
        {
            return Store(ground, good);
        }
        if (good == Good.Wood && HomeKinds.Of(view.Building.Type) is not null)
        {
            // Behind the house, under the edge of the roof: inside, the logs would lie on the beds.
            return new(At(0, 0, ground.Position.Y + 0.35f, 0), 5, 30, true);
        }
        var store = view.Model.Marker("Store").Origin;
        if (HomeKinds.Of(view.Building.Type) is not null)
        {
            // Between the fire and the shelf there is room for one row: the bread at the left and the grain at the right.
            var back = view.Building.Type == BuildingType.BrickHouse ? new Vector2(-0.2f, 0.3f) : Vector2.Zero;
            return new(At(store.X + back.X + (good == Good.Bread ? -0.4f : 0.68f), store.Y, store.Z + back.Y, Mathf.Pi / 2), 1, 4 * GoodMeshes.Units(good), false);
        }
        return new(At(store.X, store.Y, store.Z, number), 3, 24, false);
    }

    private static Shelf Store(Rect2 ground, Good good)
    {
        var (left, right) = (ground.Position.X - 0.6f, ground.End.X + 0.6f);
        return good switch
        {
            Good.Wood => new(At(right, 0, -1.6f, Mathf.Pi / 2), 6, 80, true),
            Good.Stone => new(At(right, 0, 2.2f, 0.05f), 2, 80, true),
            Good.Grain => new(At(left, 0, -3.4f, Mathf.Pi / 2), 4, 80, true),
            Good.Flour => new(At(left, 0, -0.6f, Mathf.Pi / 2), 3, 80, true),
            Good.Bread => new(At(left, 0, 1.8f, 0), 3, 80, true),
            _ => new(At(left, 0, 3.4f, 0), 3, 40, true),
        };
    }

    private static Transform3D At(float x, float y, float z, float turn) => new(new Basis(Vector3.Up, turn), new(x, y, z));
}
