using Godot;
using Terra.Game.Audio;
using Terra.Game.Buildings;
using Terra.Game.Play;
using Terra.Game.Shell;
using Terra.Play.Diplomacy;

namespace Terra.Game.Interface;

/// <summary>All panels over the world. It reads the world some times in a second, and it never changes it.</summary>
internal sealed partial class PlayInterface : CanvasLayer
{
    private const double SecondsBetweenLooks = 0.1;
    private const float LeastScale = 1;

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private readonly TopBar _top;
    private readonly SelectionPanel _selection;
    private readonly CommandCard _commands;
    private readonly SideNotes _notes;
    private readonly PointerWords _words;
    private readonly HandPrompt _hand;
    private readonly RelationPage _relation;
    private int _visitor;
    private bool _wasRelationOpen;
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
    }

    public PlayInterface()
        : this(null!, null!, null!, null!, null!, _ => 0)
    {
    }

    public override void _Ready()
    {
        Visible = Arguments.HasPanels;
        AddChild(_studio);
        GetWindow().SizeChanged += Fit;
        Fit();
        foreach (var part in (Control[])[_top, _notes, _selection, _commands, _words, _hand, _relation, new TipLayer()])
        {
            AddChild(part);
        }
    }

    // The screen parts shrink with the window. Below this height, the small letters would be too small to read.
    private void Fit()
    {
        var window = GetWindow();
        var scale = Mathf.Min((float)window.Size.X / window.ContentScaleSize.X, (float)window.Size.Y / window.ContentScaleSize.Y);
        window.ContentScaleFactor = scale is > 0 and < LeastScale ? LeastScale / scale : 1;
    }

    // One soft horn when a messenger arrives. The notice stays, so the player can finish the work first.
    private void Greet()
    {
        var now = MessengerWords.Waiting(_play.World) ?? 0;
        if (now != 0 && now != _visitor)
        {
            Sounds.Play(Sound.HornGoodNews);
        }
        _visitor = now;
    }

    public override void _ExitTree() => GetWindow().SizeChanged -= Fit;

    public override void _Process(double delta)
    {
        // A click shows its panel at once. The numbers can wait a little.
        _sinceLook += delta;
        if (_sinceLook < SecondsBetweenLooks && _play.Selection.Version == _seenSelection && _play.Mode == _seenMode && _play.IsRelationOpen == _wasRelationOpen)
        {
            return;
        }
        (_sinceLook, _seenSelection, _seenMode) = (0, _play.Selection.Version, _play.Mode);
        _top.Refresh();
        _top.FitIn(_top.GetViewportRect().Size.X);
        _selection.Refresh();
        _commands.Refresh();
        _notes.Refresh();
        _relation.Refresh();
        _wasRelationOpen = _play.IsRelationOpen;
        Greet();

        // One of the people sees the city, not its panels.
        var isLeading = _play.Mode == Mode.Leading;
        (_selection.Visible, _commands.Visible) = (_selection.Visible && !isLeading && !_play.IsRelationOpen, !isLeading);
    }
}
