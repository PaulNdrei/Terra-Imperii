using Godot;
using SimLand = Terra.Sim.Terrain.Land;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Land;

/// <summary>Draws the land of the world: the ground, the water, the trees and the small plants.</summary>
public sealed partial class LandView : Node3D
{
    private readonly SimWorld _world;
    private readonly Relief _relief;
    private readonly List<PlantedTree> _trees;

    public LandView(SimWorld world)
    {
        _world = world;
        _relief = new Relief(world.All<SimLand>()[0].Component);
        _trees = PlantedTrees.OfWorld(world);
    }

    /// <summary>The length of each side of the map, in metres.</summary>
    public float MapSize => _relief.MapSize;

    /// <summary>The height of the ground, also outside the map.</summary>
    public float HeightAt(float x, float z) => _relief.HeightAt(x, z);

    /// <summary>The height of the ground, or of the water over it.</summary>
    public float SurfaceAt(float x, float z) => _relief.HeightAt(x, z) + Mathf.Max(_relief.DepthAt(x, z), 0);

    /// <summary>The number of trees in a circle.</summary>
    public int TreesNear(float x, float z, float radius) =>
        _trees.Count(tree => new Vector2(tree.X - x, tree.Z - z).LengthSquared() < radius * radius);

    public override void _Ready()
    {
        var country = PlantedTrees.OfCountry(_relief);
        var textures = new LandTextures(_relief, [.. _trees, .. country]);
        ShaderMaterial Material(string name)
        {
            var material = new ShaderMaterial { Shader = GD.Load<Shader>($"res://Land/{name}.gdshader") };
            textures.Give(material);
            return material;
        }
        TerrainMesh.Build(this, _relief, Material("terrain"));
        WaterMesh.Build(this, _relief, Material("water"));
        var (foliage, stone) = (Material("foliage"), Material("stone"));
        AddChild(new ForestView(_world, _relief, foliage, country));
        Undergrowth.Build(this, _relief, textures, foliage, stone);
        Undergrowth.BuildOutcrops(this, _world, _relief, stone);
        AddChild(new GrassCarpet(_relief, Material("grass")));
    }
}
