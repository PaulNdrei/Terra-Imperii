using Godot;
using Terra.Game.Audio;
using Terra.Game.Buildings;
using Terra.Game.Camera;
using Terra.Play.Build;
using Terra.Play.Orders;
using Terra.Play.Selections;
using Terra.Play.Time;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Work;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>What the next click does.</summary>
internal enum Mode
{
    Normal,

    /// <summary>The menu of buildings is open, and its letters choose a building.</summary>
    Menu,

    /// <summary>The pointer holds a building.</summary>
    Placing,

    /// <summary>The pointer looks for a work for the selected people.</summary>
    GivingWork,
}

/// <summary>
/// What the player does now, for the keys, the mouse and the panels. Each button and each key call the same method
/// here, so both always do the same.
/// </summary>
internal sealed class PlayState(SimWorld world, GameClock clock, CityView city, StrategyCamera camera, Texts texts)
{
    private int _lastIdle;

    public SimWorld World => world;

    public GameClock Clock => clock;

    public CityView City => city;

    public StrategyCamera Camera => camera;

    public Texts Texts => texts;

    public Selection Selection { get; } = new();

    public Hints Hints { get; } = new();

    public SmartClick SmartClick { get; } = new(world);

    public Mode Mode { get; private set; }

    /// <summary>The building at the pointer in the mode <see cref="Mode.Placing"/>.</summary>
    public BuildingType Type { get; private set; }

    /// <summary>A short answer at a place of the world.</summary>
    public event Action<Answer, string, Vector2>? Answered;

    /// <summary>A short text for the whole screen, such as "Group 1 saved".</summary>
    public event Action<string>? Said;

    /// <summary>The key of a button was pressed.</summary>
    public event Action<char>? KeyUsed;

    public void Say(string text) => Said?.Invoke(text);

    public void Use(char key) => KeyUsed?.Invoke(key);

    public void SetMode(Mode mode)
    {
        Mode = mode;

        // Only the menu takes the letters away from the camera.
        camera.HasLetters = mode != Mode.Menu;
    }

    public void ToggleMenu() => SetMode(Mode is Mode.Menu ? Mode.Normal : Mode.Menu);

    public void Hold(BuildingType type)
    {
        Type = type;
        SetMode(Mode.Placing);
    }

    /// <summary>Gives orders to the rules. The answer on the ground comes at once, before the rules do it.</summary>
    public void Give(IReadOnlyList<Order> orders)
    {
        foreach (var order in orders)
        {
            clock.Give(order);
            Hints.Gave(world, order);
        }
    }

    public void Answer(Response response, Vector2 place)
    {
        Give(response.Orders);
        Answered?.Invoke(response.Answer, response.Text, place);
    }

    /// <summary>Builds what the pointer holds.</summary>
    public void Build(Draft draft, Vector2 place)
    {
        if (!draft.Fits)
        {
            Answered?.Invoke(Terra.Play.Orders.Answer.No, Response.KeyOf(draft.Reason), place);
            return;
        }
        Give([draft.Order]);
        Sounds.PlayAt(Sound.BuildingPlaced, new(place.X, 0, place.Y));
        Answered?.Invoke(Terra.Play.Orders.Answer.Build, "order.placed", place);
    }

    public void TogglePause() => clock.IsPaused = !clock.IsPaused;

    public void SetSpeed(int speed) => (clock.Speed, clock.IsPaused) = (speed, false);

    /// <summary>One speed up or down. Down from the slowest speed is a pause.</summary>
    public void ChangeSpeed(int step)
    {
        var at = clock.IsPaused ? -1 : GameClock.Speeds.ToList().IndexOf(clock.Speed);
        var next = Math.Clamp(at + step, -1, GameClock.Speeds.Count - 1);
        if (next < 0)
        {
            clock.IsPaused = true;
            return;
        }
        SetSpeed(GameClock.Speeds[next]);
    }

    /// <summary>Selects the next person with nothing to do, and goes there.</summary>
    public void NextIdle()
    {
        var idle = CityWords.Idle(world);
        if (idle.Count == 0)
        {
            Say(texts["idle.none"]);
            return;
        }
        _lastIdle = idle.FirstOrDefault(id => id > _lastIdle, idle[0]);
        Selection.Set([_lastIdle]);
        GoTo([_lastIdle]);
    }

    public void GoTo(IReadOnlyList<int> things)
    {
        var places = things.Where(id => world.Has<Position>(new(id))).Select(id => world.Get<Position>(new(id))).ToArray();
        if (places.Length > 0)
        {
            camera.GoTo(new((float)places.Average(at => at.X) / 1000, (float)places.Average(at => at.Z) / 1000));
        }
    }

    /// <summary>The first store is the heart of the city.</summary>
    public void GoHome()
    {
        if (world.All<Building>().FirstOrDefault(item => item.Component.Type == BuildingType.Store) is { Component: not null } store)
        {
            GoTo([store.Entity.Id]);
        }
    }

    /// <summary>Does a button of the panel of the selection.</summary>
    public void Do(Command command)
    {
        var selected = Selection.Active(world);
        if (!Commands.Shared(world, selected).Contains(command))
        {
            return;
        }
        switch (command)
        {
            case Command.GiveWork:
                SetMode(Mode.GivingWork);
                break;
            case Command.Center:
                GoTo(selected);
                break;
            case Command.ShowWorkers:
                Selection.Set([.. selected.SelectMany(id => HireSystem.Workers(world, new(id))).Select(worker => worker.Id)]);
                break;
            case Command.BuildAnother:
                Hold(world.Get<Building>(new(selected[0])).Type);
                break;
            default:
                Give(CommandOrders.Of(world, command, selected));
                break;
        }
    }
}
