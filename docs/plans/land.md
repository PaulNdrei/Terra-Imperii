# Plan for issue 3 (design only: no code was run, constants are first values to tune by capture)

## Data model: `src/Sim/Terrain`, namespace `Terra.Sim.Terrain`

The map is 768 x 768 m: 384 x 384 cells of 2 m, 385 x 385 corners. This divides into 128 m chunks at each level of detail. Origin is the north-west corner. Units: mm. Sea level is 0.

```csharp
public enum Ground : byte { Sea, River, Sand, Grass, Stone }
public sealed record Land {               // immutable; arrays are private
  public const int CellSize = 2000;
  public int Columns, Rows;               // cells, not constants
  public Position Start;                  // flat, near fresh water
  public int CornerHeight(int c, int r);
  public int CornerWater(int c, int r);   // surface height, or NoWater
  public int HeightAt(int x, int z);      // same triangles as the full-detail mesh
  public Ground GroundAt(int x, int z);
  public int FertilityAt(int x, int z);   // 0-100
  public int FreshWaterDistance(int x, int z);
  public int StepCost(int c, int r);      // 0 = blocked, 10 = normal
  public (int Low, int High) HeightRange(int x, int z, int width, int depth);
  public override string ToString();      // cached FNV-1a digest of all arrays
}
public sealed record Tree(TreeKind Kind, int SizePermille, int Turn);
public sealed record StoneOutcrop(int SizePermille, int Turn);
public static class NewGame { public static World Create(ulong seed, IReadOnlyList<ISystem> systems); }
```

- `Land` is a component on one entity. Its digest keeps `StateHash` correct and cheap.
- Each tree and outcrop is an entity with `Position`. `world.Destroy(tree)` removes it.
- Add `long World.Revision<T>()`. It rises on `Set` and `Destroy`. The screen reads `All<Tree>()` only when it changes. It stays out of the hash.
- Trees do not block paths. Issue 4 adds roads and buildings as a separate cost layer.
- Buildings use `HeightRange` and a foundation. `Land` never changes.

## Integer algorithms

**Noise.** Q12 numbers (4096 = 1). Gradient noise with 8 directions, quintic fade and `long` products. The lattice hash is SplitMix64 of `(seed, layer, x, z)`. It has no state, so generation does not move `world.Random` and the present fixed hash stays valid. State this exception in `src/Sim/AGENTS.md`.

**Height.**

1. Shore line: `x = 150 m + 60 m * noise(256 m) + 15 m * noise(64 m)`, by z. `d` is the distance inland.
2. Base: sea `max(-12 m, d/12)`; beach `d/20` to 30 m; then `1.5 m + (d - 30 m)/60`.
3. Hills: `H = smooth(noise 256 m, -0.1 to 0.6)`, in Q12. Add `H * (30 m + 8 m * noise 96 m) + 0.6 m * noise 32 m`. Fade in from d = 40 to 220 m.

**River.**

1. Run Dijkstra on an 8 m grid from the east edge to the sea. Step cost: 10 or 14, times `1 + height in m / 4 + noise 64 m`. The queue priority is `(cost << 32) | index`, so ties never depend on .NET.
2. Smooth the line with three Chaikin passes.
3. Water level: running minimum of `terrain - 1 m`, going downstream, clamped to 0 or more, and 0 at the mouth.
4. Half width: 4 m to 8 m. Depth: 1.5 m, parabolic.
5. Blend the bank over `30 m + 3 * cut`. Raise low banks to level + 0.4 m.
6. Make two fords, at 1/3 and 2/3 of the length: 12 m long, 0.3 m deep. Without them, the river cuts the map for walkers.

**Stone.** Score 16 m blocks: height 10-30 m, slope 15-35%, at least 100 m from the river. Highest score wins, then lowest index. Radius 45 m, plus or minus 12 m of noise. Blend 60% toward 3 m terraces. Place 16 outcrops.

**Start.** The flattest 40 m square, 40-120 m from the river. No trees within 40 m.

**Forest.** One candidate per 4 m slot, moved up to 1.5 m. Chance: `smooth(noise 96 m + noise 32 m / 2, 0 to 0.35) * 85%`, plus 1% lone trees. Refuse: height under 2 m, slope over 45%, water within 4 m, stone. Pines above 18 m, broadleaf below. Expect 5000-8000.

**Fields.** Fresh water distance: two-pass 5/7 chamfer. Fertility: `100 - distance / 3 m - 2 * slope%`, clamped; 0 on sand, stone and water. Blocked: water deeper than 0.4 m, or slope over 60%.

Real maps later replace only the height stage.

## Godot side: `src/Game/Land`

**Terrain.** 6 x 6 chunks of 128 m, built with indexed packed arrays. Three meshes per chunk, with steps of 2, 4 and 8 m, use `VisibilityRange` 0-200, 200-450 and 450+ m, with 10 m margins. Skirts of 3 m hide cracks. Normals come from the global grid, so borders match. A ring of 384 m at 16 m steps repeats the edge heights, so the map does not end in a cliff.

**Color.** One RGBA8 texture, one texel per corner: sand, stone, forest density, fertility. Shader:

```glsl
vec2 p = world.xz + (texture(noise, world.xz / 24.0).rg - 0.5) * 5.0;
vec4 m = texture(land_map, p / map_size);
vec3 c = mix(dry, grass, smoothstep(.25, .65, m.a));
c = mix(c, forest_floor, smoothstep(.2, .6, m.b));
c = mix(c, sand, smoothstep(.4, .6, m.r));
c = mix(c, rock, max(smoothstep(.4, .6, m.g), smoothstep(.35, .5, slope)));
c *= mix(.93, 1.07, brush_noise);
```

Mix in 35% flat normal from screen derivatives, faded out by 150 m. `light()` uses half-Lambert with a soft two-tone step. Colors are `source_color`.

**Water.** One mesh. Fully wet sea blocks of 16 m become quads; shores and river use 2 m cells. The river uses its own level. Vertex color holds flow direction and depth, so the shader reads no screen or depth texture. It gives turquoise to deep blue, moving foam bands under 0.35 m, two scrolling normals and alpha to 0.9.

**Trees.** `MultiMesh` per 64 m tile, kind and level: about 120 triangles to 140 m, about 16 beyond. Only near trees cast shadows. Wind moves the vertex shader. Instance color varies the tint. On a new revision, rebuild only tiles whose entity list changed.

**Budget.** 700,000 triangles and 400 draw calls, against the present capture limits of 1,500,000 and 1500.

## Files

Sim, `Terrain/`:

- `Land.cs`, `LandQueries.cs` (partial), `Tree.cs`, `StoneOutcrop.cs`
- `Generation/`: `FixedNoise.cs`, `WholeMath.cs` (integer root, smooth), `HeightStage.cs`, `RiverRoute.cs`, `RiverCarver.cs`, `StoneStage.cs`, `FieldStage.cs`, `StartSite.cs`, `ForestStage.cs`, `LandGenerator.cs`
- `NewGame.cs` in `src/Sim`; change `Core/World.cs`

Game, `Land/`:

- `LandView.cs`, `TerrainMesh.cs`, `LandTexture.cs`, `WaterMesh.cs`, `ForestView.cs`, `TreeMeshes.cs`, `OutcropView.cs`, `terrain.gdshader`, `water.gdshader`, `foliage.gdshader`
- Delete `World/Landscape.cs` and its `.uid`.
- `Main.cs`: create the world; accept `--seed` and `--remove-trees=<count>`.
- `StrategyCamera.cs`: begin at `Start`, follow the ground, stay inside the map.

In `Terra.Game.*`, `World` means the namespace `Terra.Game.World`. Use an alias: `using SimWorld = Terra.Sim.Core.World;`.

## Tests to write first: `test/unit/Sim/Terrain`

1. The same seed gives the same hash; another seed differs; one fixed hash holds on every system.
2. For 20 seeds: coast, river, hill over 20 m, stone and 3000+ trees exist.
3. The river reaches the sea and its level never rises downstream.
4. River banks are never below the water.
5. `HeightAt` equals the corners and is continuous across cell edges.
6. No tree stands in water, on stone or in the start area.
7. A walker can reach stone, forest and a ford from the start.
8. Fertility falls with distance from fresh water; sea water does not count.
9. Destroying one tree changes the revision and the hash, and leaves the others.
10. Generation leaves `world.Random` unchanged.

Then compare captures: coast, river mouth, stone, far view, and before/after `--remove-trees=200`.

## Main risks

- **Bad seeds.** Dijkstra can cut a gorge, or no stone site can fit. Test 2 catches this. Relax the stone limits in fixed steps; never retry at random.
- **Overflow.** Use `long` for each product; test the far corner.
- **Intel Arc.** MSAA, SSAO and shadows can cost more than triangles. Measure on the laptop. First lever: 3D render scale 0.75.
- **State hash time.** About 7000 trees make many strings. Hash at intervals, not each tick.
- **Detail changes can pop.** Tune ranges in motion; a still capture cannot show it.
- **Large maps.** 8 km means 16 million cells, so later maps need chunked storage. Private arrays keep that change inside `Land`.

### Critical Files for Implementation

- C:\Users\guill\Documents\GitHub\Terra-Imperii\src\Sim\Core\World.cs
- C:\Users\guill\Documents\GitHub\Terra-Imperii\src\Sim\Terrain\Land.cs (new)
- C:\Users\guill\Documents\GitHub\Terra-Imperii\src\Sim\Terrain\Generation\LandGenerator.cs (new)
- C:\Users\guill\Documents\GitHub\Terra-Imperii\src\Game\Land\LandView.cs (new)
- C:\Users\guill\Documents\GitHub\Terra-Imperii\src\Game\Land\terrain.gdshader (new)
