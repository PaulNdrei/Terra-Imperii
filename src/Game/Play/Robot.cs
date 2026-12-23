using System.Globalization;
using Godot;
using Terra.Game.Camera;
using Terra.Game.Interface;
using Terra.Game.Land;
using Terra.Game.Shell;
using Terra.Play.Build;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Families;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using SimLand = Terra.Sim.Terrain.Land;
using Tree = Terra.Sim.Terrain.Tree;

namespace Terra.Game.Play;

/// <summary>
/// Plays the game with real mouse and key events, for a test or a picture: `--robot=script.txt`. Each line is one
/// step, such as `click person`, `drag 300,200 900,700`, `key Ctrl+1`, `wait 2`, `tell`, `view family 9 40 50`, `shot name.png` or `until ready:WoodCamp 200`.
/// A step that fails closes the game with an error.
/// </summary>
internal sealed partial class Robot(string file, PlayState play, LandView land, Pointer pointer, DirectControl direct, Func<int, Vector3?> shown) : Node
{
    private readonly Queue<string> _steps = new(File.ReadAllLines(file).Select(line => line.Split('#')[0].Trim()).Where(line => line.Length > 0));
    private Vector2 _mouse;
    private string _answer = "";

    public Robot()
        : this("", null!, null!, null!, null!, _ => null)
    {
    }

    public override void _Ready()
    {
        play.Answered += (answer, text, _) =>
        {
            _answer = text;
            GD.Print($"ROBOT   answer {answer}: {text}");
        };
        play.Said += text => GD.Print($"ROBOT   said: {text}");
        Capture.SetSize();

        // The hand of a real person must not disturb the test.
        DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.MousePassthrough, true);
        _ = Run();
    }

    private async Task Run()
    {
        try
        {
            await Frames(20);
            _mouse = GetViewport().GetVisibleRect().GetCenter();
            while (_steps.TryDequeue(out var step))
            {
                GD.Print($"ROBOT {step}");
                await Do(step.Split(' ', StringSplitOptions.RemoveEmptyEntries));
            }
            GD.Print("ROBOT done");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PrintErr($"ROBOT failed: {error.Message}");
            GetTree().Quit(1);
        }
    }

    private async Task Do(string[] words)
    {
        switch (words[0])
        {
            case "wait":
                await Seconds(Number(words[1]));
                break;
            case "move":
                await Move(Place(words[1]));
                break;
            case "click" or "double" or "right" or "shift-click":
                await Click(words[0], Place(words[1]));
                break;
            case "drag" or "shift-drag":
                await Drag(Place(words[1]), Place(words[2]), words[0] == "shift-drag", words.ElementAtOrDefault(3));
                break;
            case "wheel":
                await Wheel((int)Number(words[1]));
                break;
            case "key":
                await Press(words[1], 2);
                break;
            case "hold":
                await Press(words[1], 2, Number(words[2]));
                break;
            case "frames":
                // Only for a person who looks for a stall. A test must not depend on it.
                PrintFrames();
                break;
            case "aim":
                await Aim(Ground(words[1]));
                break;
            case "turn":
                await Turn(Pair(words[1]));
                break;
            case "walk":
                await Walk(words[1], Number(words[2]));
                break;
            case "choose":
                await Choose(words[1]);
                break;
            case "look":
                play.Camera.GoTo(Ground(words[1]));
                await Seconds(0.8f);
                break;
            case "view":
                // `view family 9 40 50`: a thing, then the zoom, the turn and the tilt of `--view=`.
                var middle = Ground(words[1]);
                play.Camera.Show(CameraView.Parse(string.Create(CultureInfo.InvariantCulture, $"{middle.X},{middle.Y},{words[2]},{words[3]},{words[4]}")));
                await Seconds(0.8f);
                break;
            case "speed":
                // Only the robot is so fast. It saves time in a test.
                play.Clock.Speed = (int)Number(words[1]);
                break;
            case "tell":
                Tell();
                break;
            case "shot":
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                GetViewport().GetTexture().GetImage().SavePng(words[1]);
                break;
            case "expect":
                await Frames(8);
                Check(words[1]);
                break;
            case "until":
                await Until(words[1], Number(words[2]));
                break;
            default:
                throw new FormatException($"The robot does not know \"{words[0]}\".");
        }
    }

    private async Task Until(string what, float seconds)
    {
        var last = _passed + seconds;
        while (!IsTrue(what))
        {
            if (_passed > last)
            {
                Check(what);
            }
            await Frames(5);
        }
    }

    // What a script can ask: `selected:3`, `mode:Menu`, `site:WoodCamp`, `ready:WoodCamp`, `stored:Wood:45`, `workers:WoodCamp:2`,
    // `notice:NoHome`, `part:Home` or `part:Home:0`.
    private bool IsTrue(string what)
    {
        var parts = what.Split(':');
        var world = play.World;
        var number = parts[^1] is var last && int.TryParse(last, CultureInfo.InvariantCulture, out var value) ? value : 1;
        BuildingType Type() => Enum.Parse<BuildingType>(parts[1]);
        int Count(Func<Entity, bool> isWanted) => world.All<Building>().Count(item => item.Component.Type == Type() && isWanted(item.Entity));
        return parts[0] switch
        {
            "selected" => play.Selection.Items.Count == number,
            "some" => play.Selection.Items.Count >= number,
            "active" => play.Selection.Active(world).Count == number,
            "leading" => number == 0 ? direct.Person == 0 : direct.Person > 0,
            "first-person" => direct.IsFirstPerson,
            "hands" => world.TryGet<Hands>(new(direct.Person), out var hands) && hands.Holds(Enum.Parse<Good>(parts[1])) is var held && (number == 0 ? held == 0 : held >= number),
            "offer" => direct.Pick >= 0 && direct.Hand.Choices[direct.Pick].Act is var act && (act is { Deed: Deed.Put, Target: 0 } ? "Drop" : $"{act.Deed}") == parts[1],
            "busy" => direct.Progress is not null == (number != 0),
            "answer" => _answer == parts[1],
            "box" => GetParent().GetChildren().OfType<Controls>().Single().Box is not null == (number != 0),
            "mode" => play.Mode == Enum.Parse<Mode>(parts[1]),
            "paused" => play.Clock.IsPaused,
            "speed" => play.Clock.Speed == number && !play.Clock.IsPaused,
            "page" => play.Page == number,

            "is" => play.Selection.Items is [var only] && Kind.Of(world, only).Thing == Enum.Parse<Thing>(parts[1]),
            "part" => (Part(parts[1]) is not null) == (number != 0),
            "doing" => At(parts[1]).Any(),
            "parent" => Parents().Any(),
            "idle" => CityWords.Idle(world).Count >= number,
            "home" => world.All<Resident>().Count >= number,

            // The first plate shows this problem.
            "notice" => CityWords.Notices(world, play.Texts) is [var first, ..] && first.Key == $"notice.{parts[1]}",

            // So many people of one family are at home now.
            "together" => Together().Max(home => home.Count) >= number,
            "born" => CityLog.Of(world).Born >= number,
            "left" => CityLog.Of(world).Left >= number,
            "near" => play.Camera.Target.DistanceTo(Ground(parts[1])) < number,
            "hint" => play.Hints.Current == number,
            "site" => Count(world.Has<Site>) >= number,
            "down" => Count(world.Has<Demolition>) is var down && (number == 0 ? down == 0 : down >= number),
            "ready" => Count(entity => !world.Has<Site>(entity)) >= number,
            "stored" => world.All<Stock>().Where(item => Storage.IsStore(world, item.Entity)).Sum(item => item.Component.Held[Enum.Parse<Good>(parts[1])]) >= number,
            "workers" => world.All<Job>().Count(job => world.TryGet<Building>(new(job.Component.Workplace), out var place) && place.Type == Type() && job.Component.ByOrder) >= number,
            _ => throw new FormatException($"The robot cannot ask \"{what}\"."),
        };
    }

    /// <summary>
    /// A place on the screen: `800,450` in pixels, `button:Q`, `part:Notice0`, or a thing of the world such as `person`, `person:3`,
    /// `tree`, `Store` or `ground:10,-5` in metres from the first village.
    /// </summary>
    private Vector2 Place(string text)
    {
        if (char.IsDigit(text[0]))
        {
            return Pair(text);
        }
        if (text.StartsWith("button:", StringComparison.Ordinal))
        {
            var key = text[7..];
            return GetParent().FindChildren("*", owned: false).OfType<SlotButton>().FirstOrDefault(button => button.KeyName == key && button.IsVisibleInTree())?.GetGlobalRect().GetCenter()
                ?? throw new InvalidOperationException($"No button has the key {key}.");
        }
        if (text.StartsWith("part:", StringComparison.Ordinal))
        {
            return Part(text[5..])?.GetGlobalRect().GetCenter() ?? throw new InvalidOperationException($"No part of a panel has the name {text[5..]}.");
        }
        var at = Ground(text);
        var high = Kinds(text) is Thing.Adult ? 0.9f : Kinds(text) is Thing.Tree ? 1.5f : text.StartsWith("ground", StringComparison.Ordinal) ? 0 : 1.2f;
        var pixel = GetViewport().GetCamera3D().UnprojectPosition(new(at.X, land.SurfaceAt(at.X, at.Y) + high, at.Y));
        return GetViewport().GetVisibleRect().HasPoint(pixel) ? pixel : throw new InvalidOperationException($"\"{text}\" is not on the screen.");
    }

    // A part of a panel by its name, such as `Notice0`, `Relative0`, `Home`, `Resident0` or `Page1`.
    private Control? Part(string name) =>
        GetParent().FindChildren(name, owned: false).OfType<Control>().FirstOrDefault(part => part.IsVisibleInTree());

    // The people who do this now, such as `doing:Drink`.
    private IEnumerable<Entity> At(string deed) =>
        play.World.All<Doing>().Where(item => item.Component.Act.Deed == Enum.Parse<Deed>(deed)).Select(item => item.Entity);

    // Each home, with the number of its people who are inside.
    private IEnumerable<(Entity Home, int Count)> Together() => play.World.All<Resident>()
        .GroupBy(item => item.Component.Home)
        .Select(home => (new Entity(home.Key), home.Count(item => play.World.Get<Building>(new(home.Key)).Covers(Cell.Of(play.World.Get<Position>(item.Entity))))));

    private IEnumerable<Entity> Parents() => play.World.All<Citizen>().Select(item => item.Entity)
        .Where(entity => FamilyWords.Of(play.World, entity.Id).Any(relative => relative.Kin is "Son" or "Daughter") && CanClick(entity));

    private bool CanClick(Entity person)
    {
        if (shown(person.Id) is not { } feet)
        {
            return false;
        }
        var camera = GetViewport().GetCamera3D();
        var pixel = camera.UnprojectPosition(feet with { Y = land.SurfaceAt(feet.X, feet.Z) + 0.9f });
        return GetViewport().GetVisibleRect().HasPoint(pixel) && pointer.At(camera, pixel).Target == person.Id;
    }

    private Vector2 Ground(string text)
    {
        var world = play.World;
        var start = world.All<SimLand>()[0].Component.Start;
        var middle = new Vector2(start.X / 1000f, start.Z / 1000f);
        var parts = text.Split(':');
        var number = parts.Length > 1 && int.TryParse(parts[1], CultureInfo.InvariantCulture, out var value) ? value : 0;
        Vector2 Of(Entity entity) => shown(entity.Id) is { } drawn ? new(drawn.X, drawn.Z) : world.Get<Position>(entity) is var at ? new(at.X / 1000f, at.Z / 1000f) : default;
        switch (parts[0])
        {
            case "ground":
                return middle + Pair(parts[1]);
            case "person":
                // Only the ones whom a click finds: another person or a house can be before them.
                return Of(world.All<Citizen>().Where(item => Body.IsAdult(item.Component, world.Now)).Select(item => item.Entity).Where(CanClick).ElementAt(number));
            case "free-hands":
                return Of(world.All<Citizen>().Where(item => Body.IsAdult(item.Component, world.Now) && world.Get<Hands>(item.Entity) == Hands.Empty).Select(item => item.Entity).First(CanClick));
            case "family":
                var home = world.Get<Building>(Together().MaxBy(item => item.Count).Home).Middle;
                return new(home.X / 1000f, home.Z / 1000f);
            case "doing":
                return Of(At(parts[1]).First());
            case "parent":
                return Of(Parents().ElementAt(number));
            case "selected":
                return Of(new(play.Selection.Items[0]));
            case "tree":
                return world.All<Tree>().Select(item => Of(item.Entity)).OrderBy(at => at.DistanceTo(middle)).ElementAt(number);
            case "waiting":
                var plan = Waiting.Drafts(world)[0].Building.Middle;
                return new(plan.X / 1000f, plan.Z / 1000f);
            case "pile":
                return world.All<Pile>().Select(item => Of(item.Entity)).OrderBy(at => at.DistanceTo(direct.Place)).ElementAt(number);
            case "my-home":
                return Door(world.Get<Building>(new(world.Get<Resident>(new(direct.Person)).Home)));
            case "my-tree":
                return world.All<Tree>().Select(item => Of(item.Entity)).OrderBy(at => at.DistanceTo(direct.Place)).ElementAt(number);
            case "door":
                return Door(world.All<Building>().Where(item => item.Component.Type == Enum.Parse<BuildingType>(parts[1])).ElementAt(parts.Length > 2 ? int.Parse(parts[2], CultureInfo.InvariantCulture) : 0).Component);
            case "quarry":
                return play.Stone.Nearest is { } stone ? new(stone.Middle.X / 1000f, stone.Middle.Z / 1000f) : throw new InvalidOperationException("No stone.");
            case "place":
                // The nearest place where a building fits, such as `place:WoodCamp:-20,14`.
                var wish = Pair(parts[2]);
                var draft = Demo.Near(world, Enum.Parse<BuildingType>(parts[1]), (int)wish.X, (int)wish.Y, 0) ?? throw new InvalidOperationException("Nothing fits.");
                return new(draft.Building.Middle.X / 1000f, draft.Building.Middle.Z / 1000f);
            default:
                var type = Enum.Parse<BuildingType>(parts[0]);
                return Of(world.All<Building>().Where(item => item.Component.Type == type).ElementAt(number).Entity);
        }
    }

    private async Task Move(Vector2 to, bool isDown = false)
    {
        var from = _mouse;
        for (var i = 1; i <= 6; i++)
        {
            var next = from.Lerp(to, i / 6f);
            Send(new InputEventMouseMotion { Relative = next - _mouse, ButtonMask = isDown ? MouseButtonMask.Left : 0 }, next);
            await Frames(1);
        }
    }

    private async Task Click(string kind, Vector2 at)
    {
        await Move(at);
        var button = kind == "right" ? MouseButton.Right : MouseButton.Left;
        var isShift = kind == "shift-click";
        void Button(bool pressed, bool isDouble = false) =>
            Send(new InputEventMouseButton { ButtonIndex = button, Pressed = pressed, DoubleClick = isDouble, ShiftPressed = isShift }, at);
        Button(true);
        await Frames(2);
        Button(false);
        if (kind == "double")
        {
            await Frames(2);
            Button(true, true);
            await Frames(2);
            Button(false);
        }
        await Frames(3);
    }

    private async Task Wheel(int steps)
    {
        for (var i = 0; i < Math.Abs(steps); i++)
        {
            Send(new InputEventMouseButton { ButtonIndex = steps > 0 ? MouseButton.WheelUp : MouseButton.WheelDown, Pressed = true }, _mouse);
            await Frames(2);
        }
        await Seconds(0.5f);
    }

    private async Task Press(string text, int frames, float seconds = 0)
    {
        var parts = text.Split('+');
        var key = parts[^1] switch
        {
            "." => Key.Period,
            "Esc" => Key.Escape,
            var digit when digit.Length == 1 && char.IsDigit(digit[0]) => Key.Key0 + (digit[0] - '0'),
            var name => Enum.Parse<Key>(name),
        };
        InputEventKey Event(bool pressed) => new()
        {
            Keycode = key,
            PhysicalKeycode = key,
            Pressed = pressed,
            CtrlPressed = parts.Contains("Ctrl"),
            ShiftPressed = parts.Contains("Shift"),
        };
        Input.ParseInputEvent(Event(true));
        await Frames(frames);
        if (seconds > 0)
        {
            await Seconds(seconds);
        }
        Input.ParseInputEvent(Event(false));
        await Frames(4);
    }

    // The system gives pixels of the window, and the game counts in its own units.
    private void Send(InputEventMouse move, Vector2 at)
    {
        _mouse = at;
        var pixel = GetViewport().GetScreenTransform() * at;
        (move.Position, move.GlobalPosition) = (pixel, pixel);
        Input.ParseInputEvent(move);
    }

    private async Task Frames(int count)
    {
        for (var i = 0; i < count; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private async Task Seconds(float seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
}
