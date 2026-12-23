using Godot;
using Terra.Game.Camera;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Game.Play;

/// <summary>How the robot moves a body that the player leads.</summary>
internal sealed partial class Robot
{
    private readonly List<double> _frames = [];
    private ulong _lastFrame;

    public override void _Process(double delta)
    {
        var now = Time.GetTicksUsec();
        _frames.Add((now - _lastFrame) / 1000.0);
        _lastFrame = now;
    }

    // The slowest pictures since the last time, in milliseconds, with the number of each picture.
    private void PrintFrames()
    {
        var slow = _frames.Select((time, i) => (time, i)).OrderByDescending(item => item.time).Take(6);
        GD.Print($"FRAMES {_frames.Count}, {_frames.Average():F1} ms each, slowest {string.Join(", ", slow.Select(item => $"{item.time:F0} ms at {item.i}"))}");
        _frames.Clear();
    }

    // The mouse turns the head of the body that the player leads: X to the right and Y down, in pixels.
    private async Task Turn(Vector2 pixels)
    {
        const int parts = 4;
        for (var i = 0; i < parts; i++)
        {
            Input.ParseInputEvent(new InputEventMouseMotion { Position = _mouse, GlobalPosition = _mouse, Relative = pixels / parts, ScreenRelative = pixels / parts });
            await Frames(1);
        }
    }

    // Turns to a thing.
    private async Task Aim(Vector2 to)
    {
        for (var i = 0; i < 2; i++)
        {
            var way = to - direct.Place;
            var off = Mathf.Wrap(way.AngleTo(direct.Front), -Mathf.Pi, Mathf.Pi);
            await Turn(new(-off / BodyCamera.Sensitivity, 0));
        }
    }

    // Walks to a thing with the key W, until it is this near. The rules know the way around the houses.
    private async Task Walk(string to, float near)
    {
        var goal = Ground(to);
        var ways = new Ways();
        var last = Time.GetTicksMsec() + 60_000;
        while (direct.Place.DistanceTo(goal) > near && Time.GetTicksMsec() < last)
        {
            if (!Input.IsPhysicalKeyPressed(Key.W))
            {
                // The engine lets go of all keys when another window comes to the front.
                Input.ParseInputEvent(new InputEventKey { Keycode = Key.W, PhysicalKeycode = Key.W, Pressed = true });
            }
            var here = CellOf(direct.Place);
            var next = ways.CanReach(play.World, here, CellOf(goal)) ? ways.Next(play.World, here, CellOf(goal)) : here;
            await Aim(next == here || next == CellOf(goal) ? goal : new(next.Center.X / 1000f, next.Center.Z / 1000f));
        }
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.W, PhysicalKeycode = Key.W });
        await Frames(4);
        if (direct.Place.DistanceTo(goal) > near)
        {
            throw new InvalidOperationException($"The body did not come to \"{to}\". It is at {direct.Place}, and the place is {goal}.");
        }
    }

    private static Cell CellOf(Vector2 at) => new((int)(at.X / 2), (int)(at.Y / 2));
}
