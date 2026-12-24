using Godot;
using Terra.Game.Farms;
using Terra.Game.Land;
using Terra.Play.Details;
using Terra.Play.Cities;
using Terra.Sim.Buildings;

namespace Terra.Game.Buildings;

/// <summary>One building on the screen, from the first stakes to the ready house.</summary>
internal sealed partial class BuildingView : Node3D
{
    private const float FadeSeconds = 0.35f;

    // Farther than this, nobody can see a pot on a shelf.
    private const float InteriorRange = 95;
    private const float SmallRange = 260;

    // On flat ground, a house needs no base: the feet of its walls go into the earth.
    private const float LeastBase = 0.3f;

    private readonly Paints _paints;
    private readonly MeshInstance3D _body = new();
    private readonly MeshInstance3D _roof = new();
    private readonly MeshInstance3D _interior = new();
    private readonly MeshInstance3D _flame = new() { Visible = false };
    private readonly MeshInstance3D _stage = new();
    private readonly MeshInstance3D _stakes = new();
    private readonly MeshInstance3D _base = new();
    private readonly Appearance _inside = new(InteriorRange);
    private readonly Appearance _small = new(SmallRange);
    private bool _hasStakes = true;
    private int _stageShown = -1;
    private float _roofShown = 1;
    private float _rise = 1;
    private float _glow;
    private bool _isFirst = true;

    public BuildingView(LandView land, Paints paints, Building building, CityFlag? flag = null)
    {
        (_paints, Building) = (paints, building);
        Model = BuildingModel.Of(building.Type, building.Builders);
        var middle = building.Middle;
        var turned = new Transform3D(new Basis(Vector3.Up, BuildingModel.Angle(building.Turn)), new(middle.X / 1000f, 0, middle.Z / 1000f));
        Transform = turned with { Origin = turned.Origin + (Vector3.Up * Masonry.Floor(land, turned, Model.Ground)) };
        var walls = Model.Ground.Grow(-0.35f);
        if (Masonry.Drop(land, Transform, walls) > LeastBase)
        {
            _base.Mesh = Masonry.Base(land, Transform, walls, Model.Marker("Door").Origin);
        }
        AddChild(Yard(land, paints, building));
        _stakes.Mesh = Stakes.Around(Model.Ground);
        (_body.Mesh, _roof.Mesh, _interior.Mesh) = (Model.Part("Body"), Model.Part("Roof"), Model.Part("Interior"));
        _flame.Mesh = Model.Part("Flame");
        foreach (var part in (MeshInstance3D[])[_body, _roof, _interior, _flame, _stage, _stakes, _base])
        {
            part.MaterialOverride = paints.Solid;
            AddChild(part);
        }
        foreach (var part in (MeshInstance3D[])[_body, _roof, _interior, _flame, _stage])
        {
            part.Transform = Model.Fit;
        }
        if (flag is not null)
        {
            AddChild(new MeshInstance3D { Mesh = Pennant.At(flag, Model.Ground, Model.Height), MaterialOverride = paints.Solid });
        }
        _interior.CastShadow = _flame.CastShadow = _stakes.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }

    public Building Building { get; }

    public BuildingModel Model { get; }

    /// <summary>True shows the inside.</summary>
    public bool IsOpen { get; set; }

    public bool IsHovered { get; set; }

    /// <summary>The fire of the home burns.</summary>
    public bool IsLit { get; set; }

    public bool IsReady => _stageShown == 4;

    /// <summary>How much of it stands, from 0 to 4.</summary>
    public int Stage => _stageShown;

    /// <summary>People take it down.</summary>
    public bool IsDown { get; private set; }

    /// <summary>Shows the building at a part of its work, from 0 to 1000. A demolition goes the other way.</summary>
    public void Show(int progress, bool isDown = false)
    {
        // The stakes around it show the order before the first tile falls.
        IsDown = isDown;
        _hasStakes = isDown || _stageShown == 0;
        var stage = progress switch
        {
            <= 0 => 0,
            < 340 => 1,
            < 700 => 2,
            < 1000 => 3,
            _ => 4,
        };
        if (stage == _stageShown)
        {
            return;
        }

        // A new part grows out of the ground. A building that was there at the start of the game does not.
        _rise = _stageShown < 0 || isDown ? 1 : 0;
        _stageShown = stage;
        _hasStakes = isDown || stage == 0;
        _stage.Visible = stage is 1 or 2 or 3;
        _stage.Mesh = _stage.Visible ? Model.Part($"Stage{stage}") : null;
        _body.Visible = _roof.Visible = stage == 4;
        SetRoof(_roofShown);
    }

    /// <summary>Shows the ready building as a see-through shape in the color of an answer.</summary>
    public void BecomeGhost(Color answer)
    {
        Show(1000);
        foreach (var part in GetChildren().OfType<MeshInstance3D>())
        {
            part.Visible = part == _body || part == _roof || part == _base;
            part.MaterialOverride = _paints.Ghost;
            part.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            part.SetInstanceShaderParameter("answer", answer);
        }
        SetProcess(false);
    }

    public override void _Process(double delta)
    {
        var step = (float)delta / FadeSeconds;
        if (_rise < 1)
        {
            _rise = Mathf.Min(1, _rise + (step * 0.6f));
            var grown = 1 - Mathf.Pow(1 - _rise, 3);
            var shape = Model.Fit.ScaledLocal(new Vector3(1, Mathf.Lerp(0.72f, 1, grown), 1));
            _stage.Transform = _body.Transform = _roof.Transform = _interior.Transform = shape;
        }
        var far = GetViewport().GetCamera3D() is { } camera ? camera.GlobalPosition.DistanceTo(GlobalPosition) : 0;
        var inside = _inside.Follow(far, (float)delta);
        SetPart(_interior, IsReady, inside);
        SetPart(_flame, IsLit && IsReady, inside);
        SetPart(_stakes, _hasStakes, _small.Follow(far, (float)delta));
        var roof = IsOpen && IsReady ? 0f : 1f;
        if (_roofShown != roof)
        {
            SetRoof(_isFirst ? roof : Mathf.MoveToward(_roofShown, roof, step));
        }
        _isFirst = false;
        var glow = IsHovered ? 1f : 0f;
        if (_glow != glow)
        {
            _glow = Mathf.MoveToward(_glow, glow, step * 2.5f);
            foreach (var part in (MeshInstance3D[])[_body, _roof, _stage, _stakes, _base])
            {
                part.SetInstanceShaderParameter("glow", _glow);
            }
        }
    }

    // The feet of the people keep the ground around a house bare. The floors of the models begin 46 mm over the land, so
    // this ground stays well below them.
    private static MeshInstance3D Yard(LandView land, Paints paints, Building building) => new()
    {
        Mesh = Patch.Over(land, [.. building.Cells()], 3, 1.12f, 0.025f),
        MaterialOverride = paints.Yard,
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        TopLevel = true,
    };

    private void SetRoof(float shown)
    {
        _roofShown = shown;
        SetPart(_roof, IsReady, shown);
    }

    private void SetPart(MeshInstance3D part, bool isThere, float shown)
    {
        part.Visible = isThere && shown > 0;
        var paint = shown < 1 ? _paints.Fading : _paints.Solid;
        if (part.Visible && (shown < 1 || part.MaterialOverride != paint))
        {
            part.MaterialOverride = paint;
            part.SetInstanceShaderParameter("shown", shown);
        }
    }
}
