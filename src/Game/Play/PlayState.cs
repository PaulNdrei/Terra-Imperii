using Godot;
using Terra.Game.Audio;
using Terra.Game.Buildings;
using Terra.Game.Camera;
using Terra.Play.Build;
using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Orders;
using Terra.Play.Selections;
using Terra.Play.Time;
using Terra.Play.Words;
using Terra.Sim.Actions;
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

    /// <summary>The menu chooses the new type of the selected buildings.</summary>
    Replacing,

    /// <summary>The player is one of the people. See <see cref="DirectControl"/>.</summary>
    Leading,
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

    public QuarryGround Stone { get; } = new(world);

    public SmartClick SmartClick { get; } = new(world);

    public Mode Mode { get; private set; }

    /// <summary>The building at the pointer in the mode <see cref="Mode.Placing"/>.</summary>
    public BuildingType Type { get; private set; }

    /// <summary>The open page of the menu of buildings.</summary>
    public int Page { get; private set; }

    /// <summary>A short answer at a place of the world.</summary>
    public event Action<Answer, string, Vector2>? Answered;

    /// <summary>A short text for the whole screen, such as "Group 1 saved".</summary>
    public event Action<string>? Said;

    /// <summary>The key of a button was pressed.</summary>
    public event Action<char>? KeyUsed;

    /// <summary>The building at the pointer should have this turn.</summary>
    public event Action<int>? Turned;

    /// <summary>The player wants to be this person.</summary>
    public event Action<int>? Led;

    /// <summary>The other city of the map, or null.</summary>
    public int? Neighbor { get; } = RelationWords.Neighbor(world);

    /// <summary>The page about the neighbor is on the screen.</summary>
    public bool IsRelationOpen { get; set; }

    public void ToggleRelation() => IsRelationOpen = !IsRelationOpen && Neighbor is not null;

    /// <summary>Goes to the messenger who waits. The panel of the selection shows the words and the answers.</summary>
    public void Talk()
    {
        if (MessengerWords.Waiting(world) is { } person)
        {
            IsRelationOpen = false;
            Selection.Set([person]);
            GoTo([person]);
        }
    }

    /// <summary>Tells the messenger the answer. The own city of the messenger hears it only later.</summary>
    public void Reply(int person, Terra.Sim.Diplomacy.Choice choice)
    {
        Give([MessengerWords.Answer(person, choice)]);
        Say(texts["said.answer"]);
        Selection.Click(0, false);
    }

    /// <summary>Moves the camera to the other city.</summary>
    public void VisitNeighbor()
    {
        if (Neighbor is { } city)
        {
            LookAt(Terra.Sim.Cities.Ownership.Middle(world, city));
        }
    }

    public void LookAt(Position at) => camera.GoTo(new(at.X / 1000f, at.Z / 1000f));

    /// <summary>The words of a serious problem, or null. They stay on the screen.</summary>
    public string? Problem { get; private set; }

    public void Break(string file) => Problem = texts["error.rules", file];

    /// <summary>The player does not want the goals.</summary>
    public bool HasGoals { get; set; } = true;

    public void Say(string text) => Said?.Invoke(text);

    public void Use(char key) => KeyUsed?.Invoke(key);

    public void SetMode(Mode mode)
    {
        Mode = mode;

        // Only the menu takes the letters away from the camera.
        camera.HasLetters = mode is not (Mode.Menu or Mode.Replacing);
    }

    // During a pause, the rules do nothing yet. So the answer comes from here, and the same order never waits two times.
    private void Finish(Command command, IReadOnlyList<int> selected)
    {
        var waiting = world.All<PendingOrder>().Select(item => item.Component.Order).ToHashSet();
        Order[] orders = [.. CommandOrders.Of(world, command, selected).Where(order => !waiting.Contains(order))];
        Give(orders);
        if (selected.FirstOrDefault(id => world.Has<Position>(new(id))) is var first and not 0)
        {
            Tell(Terra.Play.Orders.Answer.Build, orders.Length > 0 ? $"done.{command}" : "done.already", PlaceOf(first));
        }
    }

    /// <summary>What a type of building would do with the selection.</summary>
    public Replacing Change(BuildingType type) => Replacing.Of(world, Selection.Active(world), type);

    /// <summary>A building of the menu, for a new place or in the place of the selected ones.</summary>
    public void Choose(BuildingType type)
    {
        if (Mode != Mode.Replacing)
        {
            Hold(type);
            return;
        }
        if (!Replacing.CanBecome(type))
        {
            return;
        }
        var change = Change(type);
        Give(change.Response.Orders);
        foreach (var (building, reason) in change.Refused.DistinctBy(item => item.Reason))
        {
            Tell(Terra.Play.Orders.Answer.No, Response.KeyOf(reason), PlaceOf(building));
        }
        if (change.Fits.Count > 0)
        {
            Tell(change.Response.Answer, change.Response.Text, PlaceOf(change.Fits[0]));
        }
        SetMode(Mode.Normal);
    }

    /// <summary>Things that are gone leave the selection. A menu for them closes.</summary>
    public void AfterTick()
    {
        Selection.DropGone(world);
        var needs = Mode switch { Mode.Replacing => Command.Replace, Mode.GivingWork => Command.GiveWork, _ => (Command?)null };
        if (needs is { } command && !Commands.Shared(world, Selection.Active(world)).Contains(command))
        {
            SetMode(Mode.Normal);
        }
    }

    /// <summary>The rules changed their mind after the click, such as for two buildings on one place.</summary>
    public void Refused(RefusedOrder refused)
    {
        if (refused.Order is Perform perform && (perform.Act.Deed == Deed.Stride || !world.Has<Position>(new(perform.Person))))
        {
            // A step of a body that the player just left.
            return;
        }
        var key = Response.KeyOf(refused.Reason);
        Vector2? place = refused.Order switch
        {
            PlaceBuilding order => new(order.Column * 2, order.Row * 2),
            PlaceFarm order => new(order.Column * 2, order.Row * 2),
            PlaceRoad { Cells.Count: > 0 } order => new(order.Cells[0].C * 2, order.Cells[0].R * 2),
            Replace order when world.Has<Position>(new(order.Building)) => PlaceOf(order.Building),
            _ => null,
        };
        if (place is { } at)
        {
            Tell(Terra.Play.Orders.Answer.No, key, at);
            return;
        }
        Say(texts[key]);
    }

    private Vector2 PlaceOf(int id) => world.Get<Position>(new(id)) is var at ? new(at.X / 1000f, at.Z / 1000f) : default;

    public void ToggleMenu()
    {
        Page = 0;
        SetMode(Mode is Mode.Menu or Mode.Replacing ? Mode.Normal : Mode.Menu);
    }

    /// <summary>Opens a page of the menu. The page after the last one is the first one.</summary>
    public void Turn(int page) => Page = page % BuildMenu.Pages.Count;

    public void Hold(BuildingType type)
    {
        Type = type;
        Page = Math.Max(0, BuildMenu.Pages.ToList().FindIndex(page => page.Entries.Any(entry => entry.Type == type)));
        SetMode(Mode.Placing);
        if (type == BuildingType.Quarry)
        {
            Stone.Look(Home is { } home ? world.Get<Position>(home) : world.All<Terra.Sim.Terrain.Land>()[0].Component.Start);
        }
    }

    /// <summary>Moves the camera to the nearest place for a quarry.</summary>
    public void GoToStone()
    {
        if (Stone.Nearest is { } place)
        {
            camera.GoTo(new(place.Middle.X / 1000f, place.Middle.Z / 1000f));
            Turned?.Invoke(place.Turn);
        }
    }

    /// <summary>A click on a notice: it goes to the place, and starts the building that would help.</summary>
    public async void Help(Notice notice)
    {
        Selection.Set(world.Has<Position>(new(notice.Target)) ? [notice.Target] : []);
        if (Selection.Items.Count > 0)
        {
            GoTo(Selection.Items);
        }
        else if (notice.At is { } at)
        {
            camera.GoTo(new(at.X / 1000f, at.Z / 1000f));
        }
        if (notice.Build is not { } type)
        {
            return;
        }
        Hold(type);
        if (type == BuildingType.Quarry)
        {
            await Stone.Look(world.Get<Position>(Home ?? new(notice.Target)));
            GoToStone();
        }
    }

    /// <summary>Gives orders to the rules. The answer on the ground comes at once, before the rules do it.</summary>
    // After an error the rules take no orders, so an answer would be false.
    private void Tell(Answer answer, string text, Vector2 place)
    {
        if (Problem is null)
        {
            Answered?.Invoke(answer, text, place);
        }
    }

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
        foreach (var order in response.Orders)
        {
            clock.Give(order);
        }
        Hints.Gave(world, response);
        Tell(response.Answer, response.Text, place);
    }

    /// <summary>Builds what the pointer holds.</summary>
    public void Build(Draft draft, Vector2 place)
    {
        if (!draft.Fits)
        {
            Tell(Terra.Play.Orders.Answer.No, Response.KeyOf(draft.Reason), place);
            return;
        }
        Give([draft.Order]);
        Sounds.PlayAt(Sound.BuildingPlaced, new(place.X, 0, place.Y));
        Tell(Terra.Play.Orders.Answer.Build, "order.placed", place);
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
        if (Home is { } home)
        {
            GoTo([home.Id]);
        }
    }

    private Entity? Home => world.Ours<Building>().Where(item => item.Component.Type == BuildingType.Store)
        .Select(item => (Entity?)item.Entity).FirstOrDefault();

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
            case Command.Replace:
                Page = 0;
                SetMode(Mode.Replacing);
                break;
            case Command.Center:
                GoTo(selected);
                break;
            case Command.ShowWorkers:
                Selection.Set([.. selected.SelectMany(id => HireSystem.Workers(world, new(id))).Select(worker => worker.Id)]);
                break;
            case Command.TakeControl:
                Led?.Invoke(selected[0]);
                break;
            case Command.BuildAnother:
                Hold(world.Get<Building>(new(selected[0])).Type);
                break;
            default:
                Finish(command, selected);
                break;
        }
    }
}
