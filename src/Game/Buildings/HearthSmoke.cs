using Godot;
using Terra.Sim.Buildings;
using Terra.Sim.Homes;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Buildings;

/// <summary>
/// Smoke over each roof with a burning fire. Every puff is one copy of one square, and the shader moves it, so the smoke
/// of a whole city is one draw call.
/// </summary>
internal sealed partial class HearthSmoke : MultiMeshInstance3D
{
    private const int Puffs = 9;
    private const int TicksBetweenLooks = 10;

    private readonly SimWorld _world;
    private readonly CityView _city;
    private int[] _homes = [];
    private long _lookedAt = -TicksBetweenLooks;

    public HearthSmoke()
        : this(null!, null!)
    {
    }

    public HearthSmoke(SimWorld world, CityView city)
    {
        (_world, _city) = (world, city);
        Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true,
            Mesh = new QuadMesh { Size = Vector2.One },
        };
        MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://Buildings/smoke.gdshader") };
        CastShadow = ShadowCastingSetting.Off;
        CustomAabb = new Aabb(Vector3.One * -5000, Vector3.One * 10000);
    }

    public void Follow()
    {
        if (_world.Now - _lookedAt < TicksBetweenLooks)
        {
            return;
        }
        _lookedAt = _world.Now;
        int[] homes = [.. _world.All<Hearth>().Select(item => item.Entity).Where(home => Hearth.IsLit(_world, home) && _city.Views.ContainsKey(home.Id)).Select(home => home.Id).Order()];
        if (homes.SequenceEqual(_homes))
        {
            return;
        }
        _homes = homes;
        Multimesh.InstanceCount = homes.Length * Puffs;
        for (var i = 0; i < homes.Length * Puffs; i++)
        {
            var home = homes[i / Puffs];
            Multimesh.SetInstanceTransform(i, new(Basis.Identity, Top(_city.Views[home])));
            Multimesh.SetInstanceCustomData(i, new((i % Puffs) / (float)Puffs, home * 0.37f % 1, 0, 0));
        }
    }

    // The smoke of a hut goes through the straw at the top. A brick house has its fire at one side of the kitchen.
    private static Vector3 Top(BuildingView view) => view.Building.Type == BuildingType.BrickHouse
        ? view.Transform * (view.Model.Fit * new Vector3(-2.35f, 3.5f, -1.7f))
        : view.Transform * new Vector3(0, view.Model.Height - 0.15f, 0);
}
