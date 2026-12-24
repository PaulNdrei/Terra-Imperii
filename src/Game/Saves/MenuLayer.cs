using System.Globalization;
using Godot;
using Terra.Game.Interface;
using Terra.Game.Net;
using Terra.Game.Shell;
using Terra.Play.Keys;
using Terra.Play.Saves;
using Terra.Play.Words;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;

namespace Terra.Game.Saves;

/// <summary>
/// A menu over the city, as one plate with pages. The start menu and the menu of the play share the list of saves, the
/// new game and the options.
/// </summary>
internal abstract partial class MenuLayer : CanvasLayer
{
    protected const string RobotKey = "robot";
    protected const float PageWidth = 380;
    private const float PageBorder = 12;
    private const int PageMargin = 32;
    private const float ListWidth = 720;
    private const float ListHeight = 440;

    private readonly Control _all = new();
    private readonly CenterContainer _middle = new();
    private readonly WordStrip _message = new(18, true);
    private Action _page = () => { };
    private string? _title;

    protected static Texts Texts => Language.Texts;

    /// <summary>The first page.</summary>
    protected abstract void ShowFirst();

    /// <summary>The game of this scene, for a new scene in another language. Null is the start menu.</summary>
    protected abstract Start? Current();

    /// <summary>Another city comes. The one of this moment can save itself, or ask the player, before it goes on.</summary>
    protected virtual void BeforeLeaving(Action leave) => leave();

    public override void _Ready()
    {
        Layer = 20;
        _all.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _all.MouseFilter = Control.MouseFilterEnum.Stop;
        AddChild(_all);
        AddBehind();
        _middle.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _all.AddChild(Style.Quiet(_middle));
        _all.Resized += Fit;
        _middle.MinimumSizeChanged += Fit;
        var place = Style.Quiet(new CenterContainer());
        place.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        (place.OffsetTop, place.OffsetBottom) = (-106, -66);
        place.AddChild(_message);
        _all.AddChild(place);
        _all.AddChild(new TipLayer());
    }

    // The keys of the city must not work behind a menu. The key of the sound and the one that saves still do.
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (!IsOpen || @event is not InputEventKey key || Keyboard.Is(key, KeyActions.Music) || Keyboard.Is(key, KeyActions.Save))
        {
            return;
        }
        if (key is { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            Back();
        }
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Esc: one page back.</summary>
    protected virtual void Back() => Go(ShowFirst);

    protected Control Root => _all;

    /// <summary>A large page needs the whole height of a small screen, so the title over it goes away.</summary>
    public virtual void ShowTitle(bool isShown)
    {
    }

    /// <summary>The words of the page of a new game: its title, and the button that starts it.</summary>
    protected virtual (string Title, string Begin) NewWords => ("menu.new", "menu.begin");

    /// <summary>The page of a new game calls it. The menu of a shared city also opens the city to the other players.</summary>
    protected virtual void Begin(GameChoices choices) => Leave(() => Session.New(choices));

    /// <summary>Keeps the plate below a title.</summary>
    protected void LeaveTop(float height)
    {
        _middle.OffsetTop = height;
        Fit();
    }

    // Large letters in a small window can make a page higher than the window. Then the page becomes smaller, because a
    // button outside of the screen helps nobody.
    private void Fit()
    {
        var room = _all.Size - new Vector2(0, _middle.OffsetTop);
        var page = _middle.GetCombinedMinimumSize() + new Vector2(PageBorder, PageBorder);
        var scale = Mathf.Min(1, Mathf.Min(room.X / page.X, room.Y / page.Y));
        if (scale > 0)
        {
            _middle.Scale = Vector2.One * scale;
            (_middle.OffsetRight, _middle.OffsetBottom) = (room.X * ((1 / scale) - 1), room.Y * ((1 / scale) - 1));
        }
    }

    protected void Say(string text) => _message.Text = text;

    protected void Go(Action page)
    {
        _page = page;
        _waiting = _asked = null;
        Say("");
        page();
    }

    /// <summary>Shows a page also while the menu says "Loading".</summary>
    protected void Interrupt(Action page)
    {
        _middle.Visible = true;
        Go(page);
    }

    /// <summary>The other menu has a way back, and this one waits behind it.</summary>
    protected void Lend(MenuLayer other)
    {
        _middle.Visible = false;
        Say("");
        other.Closed += () =>
        {
            other.QueueFree();
            Interrupt(ShowFirst);
        };
        AddChild(other);
    }

    /// <summary>The player goes back to the menu that opened this one.</summary>
    protected event Action? Closed;

    protected void Return() => Closed?.Invoke();

    /// <summary>Shows a column of controls on a plate.</summary>
    protected void Page(string title, params Control[] parts)
    {
        Style.Clear(_middle);
        var plate = new MarblePlate(PageMargin) { IsPage = true };
        var column = Style.Column(10);
        if (title.Length > 0)
        {
            column.AddChild(Style.Row(Style.Apart, Style.Text(title, Style.Page, Style.TerracottaDark, true), new Ornament()));
        }
        foreach (var part in parts)
        {
            column.AddChild(part);
        }
        column.CustomMinimumSize = new(PageWidth, 0);
        plate.AddChild(column);
        _middle.AddChild(plate);
        if (_title is not null && _title != title)
        {
            // Another page. The same page with a new choice stays as it is, because it would blink.
            column.Modulate = Colors.Transparent;
            column.CreateTween().TweenProperty(column, "modulate", Colors.White, OpenSeconds);
        }
        _title = title;

        // A keyboard starts at the first part that it can use.
        column.FindChildren("*", owned: false).OfType<Control>().FirstOrDefault(part => part is StoneSlider or StoneButton { Disabled: false })?.CallDeferred(Control.MethodName.GrabFocus);
    }

    /// <summary>The page is new, and the keyboard must stay where it was.</summary>
    private void Stay(string key) =>
        _middle.FindChildren("*", owned: false).OfType<Button>().LastOrDefault(button => RobotName(button) == key)?.CallDeferred(Control.MethodName.GrabFocus);

    /// <summary>The name of a part of a menu for a robot, or null.</summary>
    public static string? RobotName(Node part) => part switch
    {
        StoneButton button => button.Key,
        KeyRow row => row.Key,
        StoneSlider slider => slider.Key,
        WebLink link => link.Key,
        LineEdit field when field.HasMeta(RobotKey) => field.GetMeta(RobotKey).AsString(),
        _ => null,
    };

    private static StoneButton Wide(StoneButton button)
    {
        button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return button;
    }

    protected static StoneButton Choice(string key, Action press, int size = 19, bool isMain = false) => new(key, Texts[key], press, size, isMain);

    protected void ShowLoad()
    {
        var saves = Session.Folder.List();
        var rows = Style.Column(8);
        foreach (var save in saves)
        {
            rows.AddChild(new SaveRow(save, () => Open(save.Path), () => AskExport(target => Export(save.Path, target)), () => Go(() => AskDelete(save))));
        }
        var list = new ScrollContainer
        {
            CustomMinimumSize = new(ListWidth, Mathf.Min(ListHeight, saves.Count * (SaveRow.Height + 8))),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        // The bar of the list needs its own place.
        var inner = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        inner.AddThemeConstantOverride("margin_right", 14);
        inner.AddChild(rows);
        list.AddChild(inner);
        Page(
            Texts["menu.load"],
            saves.Count > 0 ? list : Centered(Style.Text(Texts["saves.none"], Style.Lead, Style.SoftInk)),
            Choice("saves.import", AskImport),
            Choice("menu.back", () => Go(ShowFirst)));
    }

    private void AskDelete(SavedGame save)
    {
        List<Control> parts =
        [
            Centered(Style.Text(save.Header is { } header ? $"{SaveWords.When(header)} · {SaveWords.About(Texts, header)}" : Path.GetFileName(save.Path), Style.Lead)),
            Centered(Style.Paragraph(Texts["menu.delete.help"], PageWidth, Style.Body, Style.SoftInk)),

            // The first button has the focus, so Enter by mistake keeps the save.
            Choice("menu.keep", () => Go(ShowLoad), Style.Part),
            Choice("menu.delete-now", () =>
            {
                var isGone = Session.Delete(save.Path);
                Go(ShowLoad);
                Say(isGone ? "" : Texts["saves.delete-failed"]);
            }, Style.Part, true),
        ];
        if (save.Picture.Count > 0)
        {
            var picture = SaveRow.Picture(save.Picture, new(320, 180));
            picture.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
            parts.Insert(0, picture);
        }
        Page(Texts["menu.delete.ask"], [.. parts]);
    }

    protected void ShowOptions()
    {
        Page(
            Texts["menu.options"],
            new StoneButton("menu.language", Texts["menu.language", Texts["menu.language.name"]], () =>
            {
                if (Together.IsOn)
                {
                    // Another language needs a new scene, and the other players do not wait for it.
                    Say(Texts["together.no-language"]);
                    return;
                }
                Language.Turn();
                var current = Current();
                Leave(() => current, false);
            }),
            Choice("menu.picture", () => Go(ShowPicture)),
            Choice("menu.sounds", () => Go(ShowSound)),
            Choice("menu.keys", () => Go(() => ShowKeys())),
            Choice("menu.letters", () => Go(ShowLetters)),
            Choice("menu.back", () => Go(ShowFirst)));
    }

    protected void Open(string file) => Leave(() => Session.Open(file));

    /// <summary>Shows "Loading", and then the other city. A bad file gives only a message.</summary>
    protected async void Leave(Func<Start?> next, bool isAnother = true)
    {
        _middle.Visible = false;
        Say(Texts["menu.loading"]);

        // The words need one picture before the work begins.
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        try
        {
            var start = next();
            void Change()
            {
                if (start is { IsTrip: true } && Current() is { } city)
                {
                    // The city is on the disk now. After the test, it goes on at this moment.
                    Session.Waiting = city;
                }
                Session.Go(GetTree(), start);
            }
            if (isAnother)
            {
                BeforeLeaving(Change);
            }
            else
            {
                Change();
            }
        }
        catch (Exception error) when (error is SaveException or MenuException)
        {
            GD.PushWarning($"The city did not open: {error}");
            _middle.Visible = true;
            _page();
            Say(error is SaveException save ? SaveWords.Problem(Texts, save.Problem) : error.Message);
        }
    }

    /// <summary>The window of the system asks for a place.</summary>
    protected void AskExport(Action<string> chosen) =>
        Ask(FileDialog.FileModeEnum.SaveFile, SaveFolder.Extension, file => chosen(file.EndsWith(SaveFolder.Extension, StringComparison.OrdinalIgnoreCase) ? file : file + SaveFolder.Extension));

    private void AskImport() => Ask(FileDialog.FileModeEnum.OpenFile, SaveFolder.Extension, file =>
    {
        try
        {
            Session.Folder.Import(file);
            Go(ShowLoad);
        }
        catch (SaveException error)
        {
            Say(SaveWords.Problem(Texts, error.Problem));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"The import failed: {error}");
            Say(Texts["saves.failed"]);
        }
    });

    private void Export(string save, string target)
    {
        try
        {
            SaveFolder.Export(save, target);
            Say(Texts["saves.exported"]);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"The export failed: {error}");
            Say(Texts["saves.export-failed"]);
        }
    }

    private void Ask(FileDialog.FileModeEnum mode, string extension, Action<string> chosen, string words = "saves.file", string name = "terra-imperii")
    {
        var dialog = new FileDialog
        {
            Access = FileDialog.AccessEnum.Filesystem,
            FileMode = mode,

            // A robot cannot reach a window of the system.
            UseNativeDialog = Arguments.Value("robot") is null,
            Filters = [$"*{extension};{Texts[words]}"],
            CurrentDir = OS.GetSystemDir(OS.SystemDir.Documents),
            CurrentFile = mode == FileDialog.FileModeEnum.SaveFile ? $"{name}-{DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}{extension}" : "",
        };
        dialog.FileSelected += file =>
        {
            dialog.QueueFree();
            chosen(file);
        };
        dialog.Canceled += dialog.QueueFree;
        AddChild(dialog);
        dialog.PopupCentered(new(900, 600));
    }

    protected static Label Centered(Label label)
    {
        label.HorizontalAlignment = HorizontalAlignment.Center;
        return label;
    }

    // Never the same land again.
    private static ulong Other(ulong now = 0)
    {
        var other = (ulong)Random.Shared.Next(1, 10_000);
        return other == now ? other + 1 : other;
    }
}

/// <summary>Another city cannot come. The message is for the player.</summary>
internal sealed class MenuException(string words) : Exception(words);
