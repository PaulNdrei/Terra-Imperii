using Godot;
using Terra.Game.Audio;
using Terra.Game.Buildings;
using Terra.Game.History;
using Terra.Game.Play;
using Terra.Game.Shell;
using Terra.Play.Diplomacy;

namespace Terra.Game.Interface;

/// <summary>All panels over the world. It reads the world some times in a second, and it never changes it.</summary>
internal sealed partial class PlayInterface : CanvasLayer
{
    private const double SecondsBetweenLooks = 0.1;
    private const float HalfMessage = 220;

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private readonly TopBar _top;
    private readonly SelectionPanel _selection;
    private readonly CommandCard _commands;
    private readonly SideNotes _notes;
    private readonly PointerWords _words;
    private readonly HandPrompt _hand;
    private readonly RelationPage _relation;
    private readonly DealPage _deals;
    private readonly LifePanel _life;
    private int _visitor;
    private bool _wasPageOpen;
    private double _sinceLook = 1;
    private int _seenSelection = -1;
    private Mode _seenMode;

    public PlayInterface(PlayState play, Controls controls, Placer placer, DirectControl direct, Paints paints, Func<Vector2, float> height)
    {
        _play = play;
        _studio = new IconStudio(paints);
        _top = new TopBar(play, _studio);
        _selection = new SelectionPanel(play, _studio);
        _commands = new CommandCard(play, _studio);
        _notes = new SideNotes(play);
        _words = new PointerWords(play, controls, placer, height);
        _hand = new HandPrompt(play, direct);
        _relation = new RelationPage(play, _studio);
        _deals = new DealPage(play, _studio);
        _life = new LifePanel(play);
    }

    public PlayInterface()
        : this(null!, null!, null!, null!, null!, _ => 0)
    {
    }

    public override void _Ready()
    {
        Visible = Arguments.HasPanels;
        AddChild(_studio);
        foreach (var part in (Control[])[_top, _notes, _selection, _commands, _words, _hand, _relation, _deals, _life])
        {
            AddChild(part);
        }

        // Above the card of an achievement, which comes at any moment, also while the player reads a tip.
        var tips = new CanvasLayer { Layer = 3 };
        tips.AddChild(new TipLayer());
        AddChild(tips);
    }

    // One soft horn when a messenger arrives. The notice stays, so the player can finish the work first.
    private void Greet()
    {
        var now = MessengerWords.Waiting(_play.World) ?? 0;
        if (now != 0 && now != _visitor)
        {
            Sounds.Play(CityLook.GoodNews);
        }
        _visitor = now;
    }

    public override void _Process(double delta)
    {
        // A click shows its panel at once. The numbers can wait a little.
        _sinceLook += delta;
        if (_sinceLook < SecondsBetweenLooks && _play.Selection.Version == _seenSelection && _play.Mode == _seenMode && _play.IsPageOpen == _wasPageOpen)
        {
            return;
        }
        (_sinceLook, _seenSelection, _seenMode) = (0, _play.Selection.Version, _play.Mode);
        _top.Refresh();
        var width = _top.GetViewportRect().Size.X;
        _top.FitIn(width);
        _selection.Refresh();
        _relation.Refresh();
        _deals.Refresh();
        _life.Refresh();
        MarblePlate? page = _relation.Visible ? _relation : _deals.Visible ? _deals : _life.Visible ? _life : null;
        _commands.Room = width - (page is not null ? page.Position.X + (page.Size.X * page.Scale.X) : _selection.Visible ? _selection.Position.X + _selection.Size.X : 0);
        _commands.Refresh();
        _notes.Refresh();
        _wasPageOpen = _play.IsPageOpen;
        Greet();

        // One of the people sees the city, not its panels.
        var isLeading = _play.Mode == Mode.Leading;
        (_selection.Visible, _commands.Visible) = (_selection.Visible && !isLeading && !_play.IsPageOpen, !isLeading);
        Hud.Below = Math.Max(
            _selection.Visible && _selection.Position.X + _selection.Size.X > (width / 2) - HalfMessage ? _selection.Size.Y : 0,
            _commands.Visible && _commands.Position.X < (width / 2) + HalfMessage ? _commands.Size.Y : 0);
    }

    public override void _ExitTree() => Hud.Below = 0;
}
