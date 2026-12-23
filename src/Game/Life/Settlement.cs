using Godot;
using Terra.Game.People;

namespace Terra.Game.Life;

/// <summary>The places that the animals leave to the people: the ground of buildings, roads and fields, and the people themselves.</summary>
internal sealed class Settlement
{
    private const float Cell = 6;
    private readonly HashSet<(int, int)> _taken = [];

    /// <summary>The people of this picture.</summary>
    public IReadOnlyList<PersonView> People { get; set; } = [];

    /// <summary>Marks the ground inside an outline. It is true when a part of it was free before.</summary>
    public bool Take(Vector2[] outline)
    {
        var (low, high) = (outline.Aggregate((a, b) => a.Min(b)), outline.Aggregate((a, b) => a.Max(b)));
        var isNew = false;
        for (var row = At(low.Y); row <= At(high.Y); row++)
        {
            for (var column = At(low.X); column <= At(high.X); column++)
            {
                isNew |= _taken.Add((column, row));
            }
        }
        return isNew;
    }

    /// <summary>The settlement covers this place.</summary>
    public bool Covers(Vector2 at) => _taken.Contains((At(at.X), At(at.Y)));

    /// <summary>No building and no person is within `room` metres.</summary>
    public bool IsFree(Vector2 at, float room)
    {
        for (var row = At(at.Y - room); row <= At(at.Y + room); row++)
        {
            for (var column = At(at.X - room); column <= At(at.X + room); column++)
            {
                if (_taken.Contains((column, row)))
                {
                    return false;
                }
            }
        }
        return PersonNear(at, room) is null;
    }

    /// <summary>A person within `room` metres, or null.</summary>
    public Vector2? PersonNear(Vector2 at, float room)
    {
        for (var i = 0; i < People.Count; i++)
        {
            var place = Surroundings.Flat(People[i].Place);
            if (place.DistanceSquaredTo(at) < room * room)
            {
                return place;
            }
        }
        return null;
    }

    private static int At(float length) => Mathf.FloorToInt(length / Cell);
}
