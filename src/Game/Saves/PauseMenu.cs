using Godot;
using Terra.Game.Interface;
using Terra.Game.Net;
using Terra.Game.Play;
using Terra.Game.Shell;
using Terra.Sim.Achievements;

namespace Terra.Game.Saves;

/// <summary>The menu of the play: Esc opens it when nothing is selected. The time stops while it is open.</summary>
internal sealed partial class PauseMenu(PlayState play, SaveKeeper keeper) : MenuLayer
{
    public PauseMenu()
        : this(null!, null!)
    {
    }

    public override void _Ready()
    {
        base._Ready();
        (IsOpen, Visible) = (false, false);
        var shade = new ColorRect { Color = new Color(0.1f, 0.06f, 0.03f, 0.35f) };
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        Root.AddChild(Style.Quiet(shade));
        Root.MoveChild(shade, 0);
        play.MenuAsked += Open;
        play.Said += text =>
        {
            if (IsOpen)
            {
                Say(text);
            }
        };
    }

    protected override Start? Current() => keeper.Now();

    protected override void BeforeLeaving(Action leave) => Finish(leave);

    /// <summary>The player closes the window. The menu opens only when the city cannot go to the disk.</summary>
    public void Quit() => Finish(() =>
    {
        // The other players hear why the city closes.
        Together.KeepOnly(null);
        Closing.Quit(GetTree());
    });

    protected override void Back()
    {
        if (_isFirst)
        {
            Close();
            return;
        }
        base.Back();
    }

    protected override void ShowFirst()
    {
        _isFirst = true;
        void To(Action page) => Go(() =>
        {
            _isFirst = false;
            page();
        });
        if (Together.IsOn)
        {
            // Another city would leave the other players alone, so it needs the start menu.
            Page(
                Texts["menu.title"],
                [
                    Style.Paragraph(Texts["together.goes-on"], PageWidth, 15, Style.SoftInk),
                    Choice("menu.go-on", Close, 24, true),
                    .. Together.IsGuest ? (Control[])[] : [Choice("menu.save", keeper.Save), Choice("menu.export", () => AskExport(keeper.Export))],
                    Choice("menu.achievements", () => To(() => ShowAchievements(play.World))),
                    Choice("menu.options", () => To(ShowOptions)),
                    Choice(Together.IsGuest ? "together.leave" : "together.close", () => Leave(() => null)),
                    Style.Paragraph(Texts[Together.IsGuest ? "together.leave.help" : "together.close.help"], PageWidth, 14, Style.SoftInk),
                    .. Together.IsGuest || Together.Address.Length == 0 ? (Control[])[] : [Style.Paragraph(Texts["together.invite", Together.Address], PageWidth, 14)],
                    Centered(Style.Text(Hud.NameWithVersion, 13, Style.SoftInk)),
                ]);
            return;
        }
        Page(
            Texts["menu.title"],
            Choice("menu.go-on", Close, 24, true),
            Choice("menu.save", keeper.Save),
            Choice("menu.load", () => To(ShowLoad)),
            Choice("menu.export", () => AskExport(keeper.Export)),
            Choice("menu.achievements", () => To(() => ShowAchievements(play.World))),
            Choice("menu.options", () => To(ShowOptions)),
            Choice("menu.to-start", () => Leave(() => null)),
            Choice("menu.save-quit", Quit),
            Centered(Style.Text(Hud.NameWithVersion, 13, Style.SoftInk)));
    }

    // The page of a win opens by itself. A key or a click that was meant for the city must not close it before the player
    // reads it.
    public override void _Input(InputEvent @event)
    {
        if (IsOpen && _deaf > 0 && @event is (InputEventKey { Pressed: true } or InputEventMouseButton { Pressed: true }))
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        base._Input(@event);
    }

    public override void _Process(double delta) => _deaf -= delta;

    private const double Reflex = 1;
    private double _deaf;
    private bool _isFirst = true;

    /// <summary>Stops the time and shows a win. It is false when the menu is already open.</summary>
    public bool ShowWin(IReadOnlyList<Branch> branches, string city)
    {
        if (IsOpen)
        {
            return false;
        }
        _isFirst = true;
        _deaf = Reflex;
        Open(() => WinPage(branches, city, Close, () => Go(() =>
        {
            _isFirst = false;
            ShowAchievements(play.World);
        })));
        return true;
    }

    private void Open() => Open(ShowFirst);

    private void Open(Action page)
    {
        if (IsOpen)
        {
            return;
        }
        keeper.TakePicture();
        keeper.HeldSpeed = play.Clock.IsPaused ? 0 : play.Clock.Speed;
        play.Clock.IsPaused = true;
        play.Camera.SetProcess(false);
        IsOpen = play.IsMenuOpen = true;
        Go(page);
    }

    private void Close()
    {
        IsOpen = play.IsMenuOpen = false;
        play.Clock.IsPaused = keeper.HeldSpeed == 0;
        keeper.HeldSpeed = null;
        keeper.ForgetPicture();
        play.Camera.SetProcess(true);
    }

    private void Finish(Action leave)
    {
        if (keeper.Finish())
        {
            leave();
            return;
        }
        Open();
        Interrupt(() => AskLoss(leave));
    }

    private void AskLoss(Action leave)
    {
        _isFirst = false;
        Page(
            Texts["saves.lost.ask"],
            Style.Paragraph(Texts["saves.lost.help"], PageWidth, 16),
            Choice("menu.try-again", () => Finish(leave), 24, true),
            Choice("menu.export", () => AskExport(keeper.Export)),
            Choice("menu.leave-lost", leave),
            Choice("menu.back", () => Go(ShowFirst)));
    }
}
