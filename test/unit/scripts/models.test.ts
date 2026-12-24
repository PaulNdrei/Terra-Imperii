import { expect, test } from "bun:test";
import { readdirSync, readFileSync } from "node:fs";
import { join } from "node:path";
import { allModels, buildScript, sourceFiles } from "../../../scripts/lib/model-sets.ts";
import {
  modelNames,
  pickModels,
  readModel,
  sourcesMark,
  trianglesOf,
  type Model,
} from "../../../scripts/lib/models.ts";
import { Walk } from "../../../scripts/lib/walk.ts";

const root = join(import.meta.dirname, "..", "..", "..");
const models = join(root, "src", "Game", "Buildings", "Models");
const art = join(root, "art", "buildings");
const all = allModels(art);
const roads = all.filter((name) => name.startsWith("road-"));
const names = all.filter((name) => !roads.includes(name));
const small = [
  ...["brick-house", "hut", "market-stalls", "well", "wood-camp"],
  ...["egypt/house", "egypt/market", "egypt/well"],
  ...["celts/house", "celts/well"],
  ...["carthage/house", "carthage/market"],
  ...["greece/house", "greece/stoa"],
  ...["kush/hut", "kush/house"],
  ...["persia/house"],
  ...["china/farm-home", "china/well"],
  ...["india/village-home", "india/ring-well", "india/shop-street"],
  ...["maya/house", "maya/market"],
];
const roomless = [
  ...["well", "egypt/well", "celts/well", "kush/hafir", "china/well", "india/ring-well"],
  "maya/reservoir",
];
const withRooms = names.filter((name) => !roomless.includes(name));
// The fire of a home can go out, so its flames are a part of their own.
const withFlame = [
  ...["hut", "brick-house", "egypt/house", "egypt/villa"],
  ...["carthage/house", "carthage/mansion", "greece/house", "greece/porch-house"],
  ...["celts/house", "celts/hall"],
  ...["kush/hut", "kush/house"],
  ...["persia/house", "persia/mansion"],
  ...["china/farm-home", "china/courtyard-house"],
  ...["india/village-home", "india/rich-home"],
  ...["maya/house", "maya/palace"],
];
const sleepers: Record<string, number> = {
  ...{ hut: 2, "brick-house": 2, domus: 3, "farm-house": 2 },
  ...{ "egypt/house": 2, "egypt/villa": 3 },
  ...{ "carthage/house": 2, "carthage/mansion": 3 },
  ...{ "greece/house": 2, "greece/porch-house": 3 },
  ...{ "celts/house": 2, "celts/hall": 3 },
  ...{ "kush/hut": 2, "kush/house": 2 },
  // The riders of the post station sleep there.
  ...{ "persia/house": 2, "persia/mansion": 3, "persia/post-station": 3 },
  ...{ "china/farm-home": 2, "china/courtyard-house": 3 },
  ...{ "india/village-home": 2, "india/rich-home": 3 },
  ...{ "maya/house": 2, "maya/palace": 3 },
};

// A building that is a tower, with the height of its top and of its highest floor. The pyramids of the Maya stood over the
// trees of the forest, and their rooms are on the top. No other building may be so high, else it hides its neighbors.
const towers: Record<string, { top: number; floor: number }> = { "maya/temple": { top: 12.5, floor: 6.3 } };

// The rules that come need these numbers. The people who work there come first, then the guests or the pupils.
const people: Record<string, number> = { school: 9, baths: 13, theater: 44, "training-ground": 12 };

// These places lie in a pool. A walk ends at the height of its water, over the feet of the guest.
const pools: Record<string, { water: number; places: string[] }> = {
  baths: { water: 0.64, places: ["Work6", "Work7", "Work8", "Work11", "Work12", "Work13"] },
};

test("each script is a model, but the shared tools are not", () => {
  expect(modelNames(["well.py", "build.py", "kit", "hut.py", "preview.py", "scenery.py"])).toEqual([
    "hut",
    "well",
  ]);
});

test("a civilization has a folder, and its name is a part of the name of each model", () => {
  expect(modelNames(["well.py", "build.py", "shared"], "egypt/")).toEqual(["egypt/well"]);
  expect(all).toContain("well");
  expect(all).toContain("egypt/well");
  expect(buildScript("well")).toBe("build.py");
  expect(buildScript("egypt/well")).toBe("egypt/build.py");
});

test("the mark of a model covers the tools of its own set and the kit, and nothing of another set", () => {
  const roman = sourceFiles(art, "well");
  const egyptian = sourceFiles(art, "egypt/well");
  expect(roman).toContain("kit/mesh.py");
  expect(roman.filter((file) => file.startsWith("egypt/"))).toEqual([]);
  expect(egyptian).toEqual(expect.arrayContaining(["egypt/well.py", "egypt/build.py", "kit/mesh.py"]));
  expect(egyptian).toContain("egypt/shared/palette.py");
  expect(egyptian).not.toContain("build.py");
});

test("the first Greek set has its eight buildings", () => {
  expect(all.filter((name) => name.startsWith("greece/")).sort()).toEqual(
    ["bakery", "house", "oil-press", "porch-house", "pottery", "stoa", "store", "temple"].map(
      (name) => `greece/${name}`,
    ),
  );
});

test("the first Persian set has its eight buildings", () => {
  expect(all.filter((name) => name.startsWith("persia/")).sort()).toEqual(
    ["altar-hall", "bakery", "garden", "granary", "house", "mansion", "post-station", "treasury"].map(
      (name) => `persia/${name}`,
    ),
  );
});

test("the first Chinese set has its eight buildings", () => {
  const names = ["courtyard-house", "farm-home", "granary", "mountain-shrine", "paper-workshop"];
  expect(all.filter((name) => name.startsWith("china/")).sort()).toEqual(
    [...names, "silkworm-house", "steam-kitchen", "well"].map((name) => `china/${name}`),
  );
});

test("the first Indian set has its eight buildings", () => {
  const names = ["rich-home", "ring-well", "shop-street", "shrine", "storehouse", "sugar-house"];
  expect(all.filter((name) => name.startsWith("india/")).sort()).toEqual(
    [...names, "village-home", "weaving-house"].map((name) => `india/${name}`),
  );
});

test("the first Maya set has its eight buildings", () => {
  const names = ["cookhouse", "house", "lime-kiln", "market", "palace", "reservoir", "round-store", "temple"];
  expect(all.filter((name) => name.startsWith("maya/")).sort()).toEqual(names.map((name) => `maya/${name}`));
});

test("no name builds every model, and an unknown name is an error", () => {
  expect(pickModels(["hut", "well"], [])).toEqual(["hut", "well"]);
  expect(pickModels(["hut", "well"], ["well"])).toEqual(["well"]);
  expect(() => pickModels(["hut", "well"], ["castle"])).toThrow(/castle.*hut, well/);
});

test("each building has its file, and each file has its script", () => {
  const files = readdirSync(models, { recursive: true, encoding: "utf8" });
  const found = files.filter((file) => file.endsWith(".glb")).map((file) => file.replaceAll("\\", "/"));
  expect(found.sort()).toEqual(all.map((name) => `${name}.glb`).sort());
});

test.each(names)("%s fits the game", (name) => {
  const bytes = readFileSync(join(models, `${name}.glb`));
  const model = readModel(bytes);
  expectParts(model, name);
  expectMarkers(model, name);
  expectSize(model, name);
  expectStages(model);
  // A wrong mark means: run `bun run models` and commit the result.
  expect(model.sources).toBe(sourcesMark(sourcesOf(name)));
});

test.each(names)("a person can walk to each place of work of %s", (name) => {
  const bytes = readFileSync(join(models, `${name}.glb`));
  const { markers } = readModel(bytes);
  const walk = new Walk(
    trianglesOf(bytes, ["Body", "Roof", "Interior"]),
    name in towers ? towers[name]!.floor + 3.6 : undefined,
  );
  const places = Object.entries(markers).filter(([place]) => !/^(Bed|Window)/.test(place));
  const pool = pools[name];
  const goals = places.map(([place, [x, y, z]]) => {
    if (!pool?.places.includes(place)) return [place, [x, y, z]];
    expect(y).toBeLessThan(pool.water);
    return [place, [x, pool.water, z]];
  });
  expect(walk.unreachable(markers["Door"]!, Object.fromEntries(goals))).toEqual([]);
});

// The middle of each door in a wall of poles, clay or stone: x, floor and z. The walk test does not see a thin pole in one.
const doors: Record<string, (readonly [x: number, floor: number, z: number])[]> = {
  "maya/house": [
    [0, 0.3, 0.8],
    [0, 0.3, -3.5],
  ],
  "maya/palace": [
    [0, 0.99, 0.85],
    [4.75, 0.99, 0.85],
    [-4.75, 0.99, 0.85],
  ],
  "maya/round-store": [[0, 0.6, 1.85]],
  "maya/temple": [[0, 6.2, -0.5]],
};

test.each(Object.keys(doors))("nothing stands in a door of %s, also while people build it", (name) => {
  const bytes = readFileSync(join(models, `${name}.glb`));
  for (const piece of ["Body", "Stage2", "Stage3"]) {
    const values = trianglesOf(bytes, [piece]);
    for (const [x, floor, z] of doors[name]!) {
      const [low, high] = [
        [x - 0.42, floor + 0.1, z - 0.15],
        [x + 0.42, floor + 1.6, z + 0.15],
      ];
      let inside = 0;
      for (let i = 0; i < values.length; i += 9) {
        const over = [0, 1, 2].every((axis) => {
          const at = [0, 3, 6].map((corner) => values[i + corner + axis]!);
          return Math.max(...at) > low[axis]! && Math.min(...at) < high[axis]!;
        });
        if (over) inside++;
      }
      expect([piece, x, z, inside]).toEqual([piece, x, z, 0]);
    }
  }
});

test("a person walks around a wall and up a step, but not through a gap that is too narrow", () => {
  const wall = (from: number, to: number): number[] => [
    from,
    0,
    0,
    to,
    0,
    0,
    to,
    2,
    0,
    from,
    0,
    0,
    to,
    2,
    0,
    from,
    2,
    0,
  ];
  const floor = (y: number): number[] => [-1, y, -2, 1, y, -2, 1, y, -1, -1, y, -2, 1, y, -1, -1, y, -1];
  const goal = (y: number) => ({ Work1: [0, y, -1.5] as const });
  const inside = [-2, 0, -2, -2, 0, 2, -2, 2, 2]; // it only makes the ground larger
  expect(new Walk([...wall(-1, 1), ...inside]).unreachable([0, 0, 1], goal(0))).toEqual([]);
  expect(new Walk([...wall(-1, 1), ...floor(0.3)]).unreachable([0, 0, 1], goal(0.3))).toEqual([]);
  expect(new Walk([...wall(-1, 1), ...floor(0.9)]).unreachable([0, 0, 1], goal(0.9))).toEqual(["Work1"]);
  const long = [...wall(-9, -0.15), ...wall(0.15, 9)];
  const box = [-9, 0, -9, -9, 0, 9, -9, 2, 9, -9, 0, -9, -9, 2, 9, -9, 2, -9];
  const other = box.map((v, i) => (i % 3 === 0 ? -v : v));
  const back = box.map((_, i) => box[i % 3 === 0 ? i + 2 : i % 3 === 2 ? i - 2 : i]!);
  expect(new Walk([...long, ...box, ...other, ...back]).unreachable([0, 0, 1], goal(0))).toEqual(["Work1"]);
});

test.each(roads)("the pieces of %s fit after each other in any order", (name) => {
  const bytes = readFileSync(join(models, `${name}.glb`));
  const { pieces, sources } = readModel(bytes);
  expect(sources).toBe(sourcesMark(sourcesOf(name)));
  expect(Object.keys(pieces).sort()).toEqual(["End", "Far", "Near1", "Near2", "Near3"]);
  expect(pieces["Far"]!.triangles).toBeLessThan(130);
  const edges = ["Near1", "Near2", "Near3"].flatMap((piece) => {
    expect(pieces[piece]!.triangles).toBeLessThan(1200);
    const values = trianglesOf(bytes, [piece]);
    return [0, 4].map((end) => {
      const points = new Set<string>();
      for (let i = 0; i < values.length; i += 3)
        if (Math.abs(values[i + 2]! - end) < 1e-4)
          points.add(`${values[i]!.toFixed(3)} ${values[i + 1]!.toFixed(3)}`);
      return [...points].sort();
    });
  });
  expect(edges[0]!.length).toBeGreaterThan(5);
  for (const edge of edges) expect(edge).toEqual(edges[0]!);
});

function sourcesOf(name: string): Record<string, string> {
  return Object.fromEntries(
    sourceFiles(art, name).map((file) => [file, readFileSync(join(art, file), "utf8")]),
  );
}

/** The site of a building stands where the building will stand, and never higher than it. */
function expectStages({ pieces }: Model): void {
  const [body, top] = [pieces["Body"]!, Math.max(pieces["Body"]!.high[1], pieces["Roof"]!.high[1])];
  for (const stage of ["Stage1", "Stage2", "Stage3"]) expect(pieces[stage]!.high[1]).toBeLessThan(top + 0.05);
  const last = pieces["Stage3"]!;
  for (const side of [0, 2] as const) {
    expect(last.high[side] - last.low[side]).toBeGreaterThan((body.high[side] - body.low[side]) * 0.65);
    expect(Math.abs(last.high[side] + last.low[side] - body.high[side] - body.low[side])).toBeLessThan(4);
  }
}

function expectParts(model: Model, name: string): void {
  const { pieces } = model;
  const rooms = withRooms.includes(name) ? ["Interior"] : [];
  const flame = withFlame.includes(name) ? ["Flame"] : [];
  expect(Object.keys(pieces).sort()).toEqual([
    "Body",
    ...flame,
    ...rooms,
    "Roof",
    "Stage1",
    "Stage2",
    "Stage3",
  ]);
  expect(pieces["Body"]!.triangles + pieces["Roof"]!.triangles).toBeLessThan(
    small.includes(name) ? 5000 : 12_000,
  );
  for (const part of ["Interior", "Stage1", "Stage2", "Stage3"])
    expect(pieces[part]?.triangles ?? 0).toBeLessThan(5000);
  expect(Object.values(pieces).every((piece) => piece.painted)).toBe(true);
  expect([model.materials, model.images]).toEqual([1, 0]);
}

function expectMarkers({ markers, pieces }: Model, name: string): void {
  const windows = Object.keys(markers).filter((marker) => marker.startsWith("Window"));
  expect(windows).toEqual(windows.map((_, i) => `Window${i + 1}`));
  const found = Object.keys(markers).filter((marker) => !windows.includes(marker));
  const works = found.filter((marker) => marker.startsWith("Work"));
  const beds = found.filter((marker) => marker.startsWith("Bed"));
  expect(works).toEqual(works.map((_, i) => `Work${i + 1}`));
  expect(works.length).toBeGreaterThan(0);
  if (name in people) expect(works.length).toBe(people[name]!);
  expect(beds.length).toBe(sleepers[name] ?? 0);
  expect(found.sort()).toEqual([...beds, "Door", "Store", ...works].sort());
  // The front looks to +Z, so people come from there.
  expect(markers["Door"]![2]).toBeGreaterThan(0);
  const { low, high } = pieces["Body"]!;
  for (const [marker, [x, y, z]] of Object.entries(markers)) {
    expect(x).toBeWithin(low[0] - 1, high[0] + 1);
    expect(z).toBeWithin(low[2] - 1, high[2] + 2);
    expect(y).toBeWithin(0, marker.startsWith("Window") ? 3 : (towers[name]?.floor ?? 2));
  }
}

function expectSize({ pieces }: Model, name: string): void {
  const { low, high } = pieces["Body"]!;
  // The ground is at zero. Stones can sink a little.
  expect(low[1]).toBeWithin(-0.1, 0.05);
  // People are 1.7 m tall: a roof is over their heads, and only a building of the list is a tower.
  const top = pieces["Roof"]!.high[1];
  expect(top).toBeWithin(2.5, towers[name]?.top ?? 10);
  for (const side of [0, 2] as const) {
    const [from, to] = [low[side], high[side]];
    expect(to - from).toBeWithin(3, 22);
    // The origin is in the middle, so the game can turn a building on its site.
    expect(Math.abs(from + to)).toBeLessThan(name === "temple" ? 3.5 : 3);
  }
}
