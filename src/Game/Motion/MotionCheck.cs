using Godot;
using Terra.Game.Camera;
using Terra.Game.Land;
using Terra.Game.Life;
using Terra.Game.Play;
using Terra.Game.Shell;
using Terra.Play.Motion;

namespace Terra.Game.Motion;

/// <summary>
/// Travels with the camera through a world that stands still, and looks at every picture for things that flicker or jump:
/// `--motion=wheel-town --motion-folder=...`. Start Godot with `--fixed-fps 30`, so that a slow computer sees the same.
/// </summary>
internal sealed partial class MotionCheck : Node3D
{
    // The change is between the fifth picture and the sixth one of a strip.
    private const int PicturesAfter = Strips.Pictures / 2;

    private readonly Camera3D _camera = new() { Near = 0.2f, Far = 9000 };
    private readonly LandView _land;
    private readonly StrategyCamera _city;
    private readonly GameView _game;
    private readonly string _trip;
    private readonly Findings _findings;
    private readonly JumpFinder _jumps = new();

    // The last pictures of the way, with the place of the camera. The answer of the search comes some pictures later.
    private readonly List<(int Number, Transform3D Eye, Image Picture)> _way = [];
    private readonly List<(int Number, Transform3D Eye, Image Picture, Frame Frame)> _hold = [];
    private readonly Dictionary<int, IReadOnlyList<Patch>> _answers = [];
    private readonly IEnumerator<Shot> _shots;
    private Shot? _drawn;
    private int _number;

    public MotionCheck()
        : this(null!, null!, null!, default, "", "")
    {
    }

    public MotionCheck(LandView land, StrategyCamera city, GameView game, Vector2 village, string trip, string folder)
    {
        (_land, _city, _game, _trip) = (land, city, game, trip);
        _findings = new(folder);
        _shots = new Trips(land, village, game?.Buildings ?? []).Of(trip, Arguments.Value("building")).GetEnumerator();

        // It goes before all other nodes, so that each one sees the camera of its own picture.
        ProcessPriority = -1000;
    }

    /// <summary>Stops what moves with no rules. `Session` already started the city with its rules paused. Only the camera and the fades go on.</summary>
    public static void StandStill(Node root, WildLife life)
    {
        // The clock of all shaders goes back to 0 after this time, so wind, water and flames stand still.
        ProjectSettings.SetSetting("rendering/limits/time/time_rollover_secs", 0.0001);
        life.Visible = false;
        life.ProcessMode = ProcessModeEnum.Disabled;
        foreach (var layer in root.FindChildren("*", nameof(CanvasLayer), true, false).OfType<CanvasLayer>())
        {
            layer.Visible = false;
        }
    }

    public override void _Ready()
    {
        Capture.SetSize();
        AddChild(_camera);
        _camera.MakeCurrent();
    }

    public override void _Process(double delta)
    {
        // The screen still has the picture of the frame before.
        if (_drawn is { } shot)
        {
            Read(shot);
        }
        if (!_shots.MoveNext())
        {
            if (_hold.Count > 0)
            {
                SearchFlicker();
            }
            _findings.Report(_trip, _number);
            GetTree().Quit();
            SetProcess(false);
            return;
        }
        Place(_shots.Current);
        _drawn = _shots.Current;
    }

    private void Place(Shot shot)
    {
        var view = shot.View;
        _game.CloseRoofs(shot.IsClosed);

        // While the camera holds, a fade must wait too. If not, it would jump for the pictures of the way.
        Engine.TimeScale = shot.Look == Look.Hold ? 0 : 1;
        if (view.Zoom > 0)
        {
            _city.ShowAtOnce(view);
            (_camera.GlobalTransform, _camera.Fov) = (_city.Eye.GlobalTransform, Trips.CityLens);
        }
        else
        {
            _camera.GlobalTransform = new(
                Basis.FromEuler(new(-view.Tilt, view.Turn, 0)), new(view.X, _land.SurfaceAt(view.X, view.Z) + 1.6f, view.Z));
            _camera.Fov = Trips.EyeLens;
        }

        // At the eyes, the things that matter are some metres away.
        var metres = shot.Aside * Mathf.Max(view.Zoom, 6) / Trips.Focal(_camera.Fov);
        _camera.GlobalPosition += _camera.GlobalBasis.X * metres;
    }

    private void Read(Shot shot)
    {
        _number++;
        if (shot.Look != Look.Hold && _hold.Count > 0)
        {
            SearchFlicker();
        }
        if (shot.Look == Look.Wait)
        {
            _jumps.Restart();
            Forget(_way.Count);
            return;
        }
        var picture = GetViewport().GetTexture().GetImage();
        if (picture.GetFormat() != Image.Format.Rgba8)
        {
            picture.Convert(Image.Format.Rgba8);
        }
        var frame = Frame.Of(picture.GetWidth(), picture.GetHeight(), picture.GetData());
        if (shot.Look == Look.Hold)
        {
            _hold.Add((_number, _camera.GlobalTransform, picture, frame));
            return;
        }
        _way.Add((_number, _camera.GlobalTransform, picture));
        SearchJumps(_jumps.Add(frame));
    }

    private void SearchJumps(IReadOnlyList<Patch> patches)
    {
        if (patches.Count > 0)
        {
            _answers[_way[^(JumpFinder.Later + 1)].Number] = patches;
        }
        if (_way.Count < Strips.Pictures)
        {
            return;
        }
        var (number, eye, _) = _way[^PicturesAfter];
        if (_answers.Remove(number, out var found))
        {
            var pictures = _way.TakeLast(Strips.Pictures).Select(item => item.Picture).ToList();
            var isEverywhere = Patch.AreEverywhere(found, pictures[0].GetWidth(), pictures[0].GetHeight());
            foreach (var patch in isEverywhere ? [found.MaxBy(patch => patch.Strength)] : found)
            {
                Add("jump", patch, isEverywhere, eye, number, () => Strips.Make(pictures, patch, Strips.Pictures - PicturesAfter));
            }
        }
        Forget(_way.Count - Strips.Pictures + 1);
    }

    private void SearchFlicker()
    {
        var pictures = _hold.Select(item => item.Picture).ToList();
        foreach (var patch in FlickerFinder.Find([.. _hold.Select(item => item.Frame)]))
        {
            Add("flicker", patch, false, _hold[0].Eye, _hold[0].Number, () => Strips.Make(pictures, patch, null));
        }
        pictures.ForEach(picture => picture.Dispose());
        _hold.Clear();
    }

    private void Add(string kind, Patch patch, bool isEverywhere, Transform3D eye, int number, Func<Image> strip)
    {
        // The search is late, so the camera goes back for a moment to ask what was there.
        var now = _camera.GlobalTransform;
        _camera.GlobalTransform = eye;
        var (thing, place) = _game.WhatIsAt(_camera, new(patch.Worst.X, patch.Worst.Y));
        var isTooNear = kind == "jump" && _camera.Fov == Trips.EyeLens && Around(patch).Any(pixel =>
            eye.Origin.DistanceTo(_game.WhatIsAt(_camera, pixel).Place) < Trips.NearestAtEyes);
        _camera.GlobalTransform = now;
        if (isTooNear)
        {
            return;
        }

        _findings.Add(new(kind, isEverywhere ? "whole-picture" : thing, place, eye.Origin.DistanceTo(place), number, patch), strip);
    }

    // The place of the change and both sides of it, because the edge of a near trunk can be the cause.
    private static IEnumerable<Vector2> Around(Patch patch)
    {
        const int aside = 3 * JumpFinder.Tile;
        return new[] { 0, -aside, aside }.Select(x => new Vector2(patch.Worst.X + x, patch.Worst.Y));
    }

    private void Forget(int count)
    {
        for (var i = 0; i < count; i++)
        {
            _way[i].Picture.Dispose();
        }
        _way.RemoveRange(0, count);
    }
}
