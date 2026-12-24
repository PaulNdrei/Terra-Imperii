using System.Collections.Concurrent;
using System.Globalization;
using Godot;

namespace Terra.Game.Shell;

/// <summary>
/// Writes the true time of each picture that the screen shows, also from one city to another: `--film=folder`. With
/// `--film-pictures=yes` it keeps the pictures too, for a film that stands still where the game stands still. A film of
/// Godot has a fixed time for each picture, so it hides each stop.
/// </summary>
internal sealed partial class Film(string folder, bool hasPictures) : Node
{
    // A slow disk must not fill the memory.
    private const int MostWaiting = 40;

    private static Film? _current;
    private readonly List<string> _lines = ["picture,milliseconds,mark"];
    private readonly ConcurrentQueue<string> _marks = new();
    private readonly List<Task> _writes = [];
    private int _count;

    public Film()
        : this(".", false)
    {
    }

    /// <summary>Begins at the first scene, and lives until the program ends.</summary>
    public static void Begin(SceneTree tree)
    {
        if (_current is null && Arguments.Value("film") is { } folder)
        {
            Directory.CreateDirectory(folder);
            _current = new Film(folder, Arguments.Value("film-pictures") == "yes") { Name = "Film", ProcessMode = ProcessModeEnum.Always };
            tree.Root.CallDeferred(Node.MethodName.AddChild, _current);
        }
    }

    /// <summary>Writes a word beside the next picture.</summary>
    public static void Mark(string what) => _current?._marks.Enqueue(what);

    public override void _Ready() => RenderingServer.FramePostDraw += Take;

    public override void _ExitTree()
    {
        RenderingServer.FramePostDraw -= Take;
        Task.WaitAll([.. _writes]);
        File.WriteAllLines(Path.Combine(folder, "pictures.csv"), _lines);
    }

    private void Take()
    {
        var number = _count++;
        _lines.Add(string.Create(CultureInfo.InvariantCulture, $"{number},{Time.GetTicksUsec() / 1000.0:F1},{string.Join(' ', _marks)}"));
        _marks.Clear();
        _writes.RemoveAll(write => write.IsCompleted);
        if (!hasPictures || _writes.Count >= MostWaiting)
        {
            return;
        }

        // The card sends the picture some frames later, so the game does not wait for it.
        var view = GetViewport().GetTexture();
        var (wide, high) = (view.GetWidth(), view.GetHeight());
        var done = new TaskCompletionSource<byte[]>();
        _writes.Add(done.Task.ContinueWith(
            taken =>
            {
                using var image = Image.CreateFromData(wide, high, false, Image.Format.Rgba8, taken.Result);
                image.SaveJpg(Path.Combine(folder, $"{number:D5}.jpg"), 0.92f);
            },
            TaskScheduler.Default));
        RenderingServer.GetRenderingDevice().TextureGetDataAsync(RenderingServer.TextureGetRdTexture(view.GetRid()), 0, Callable.From((byte[] pixels) => done.SetResult(pixels)));
    }
}
