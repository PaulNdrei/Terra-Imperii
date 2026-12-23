using Godot;
using Terra.Play.Pictures;

namespace Terra.Game.Shell;

/// <summary>The size of the letters and of the whole interface. `--letters=VeryLarge` chooses it for a picture or a test.</summary>
public sealed partial class Letters : Node
{
    private const string Section = "letters";
    private static Letters? _current;

    /// <summary>The wish of the player. A small window can show less.</summary>
    public static LetterSize Choice { get; private set; } = LetterSizes.Read(Arguments.Value("letters") ?? Settings.Text(Section, "size"));

    /// <summary>Shows the size at once, and keeps it for the next start.</summary>
    public static void Change(LetterSize size)
    {
        Choice = size;
        Settings.Set(Section, "size", size.ToString());
        _current?.Fit();
    }

    /// <summary>The size of this moment.</summary>
    public static LetterSize Shown => _current?.GetWindow().Size is { } window ? LetterSizes.Shown(Choice, window.X, window.Y) : Choice;

    /// <summary>This window has the room for the size.</summary>
    public static bool HasRoom(LetterSize size) => _current?.GetWindow().Size is { } window && LetterSizes.Fits(size, window.X, window.Y);

    public override void _Ready()
    {
        _current = this;
        GetWindow().SizeChanged += Fit;
        Fit();
    }

    public override void _ExitTree()
    {
        GetWindow().SizeChanged -= Fit;
        _current = _current == this ? null : _current;
    }

    private void Fit()
    {
        var window = GetWindow();
        var scale = Mathf.Min((float)window.Size.X / window.ContentScaleSize.X, (float)window.Size.Y / window.ContentScaleSize.Y);
        if (scale > 0)
        {
            // The engine makes the interface larger with the window. This is only the rest.
            window.ContentScaleFactor = LetterSizes.Pixels(Choice, window.Size.X, window.Size.Y) / scale;
        }
    }
}
