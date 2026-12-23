import { expect, test } from "bun:test";
import { readdirSync, readFileSync } from "node:fs";
import { join } from "node:path";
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
const all = modelNames(readdirSync(art));
const roads = all.filter((name) => name.startsWith("road-"));
const names = all.filter((name) => !roads.includes(name));
const small = ["brick-house", "hut", "market-stalls", "well", "wood-camp"];
const withRooms = names.filter((name) => name !== "well");
const sleepers: Record<string, number> = { hut: 2, "brick-house": 2, domus: 3, "farm-house": 2 };

test("each script is a model, but the shared tools are not", () => {
  expect(modelNames(["well.py", "build.py", "kit", "hut.py", "preview.py", "scenery.py"])).toEqual([
    "hut",
    "well",
  ]);
});

test("no name builds every model, and an unknown name is an error", () => {
  expect(pickModels(["hut", "well"], [])).toEqual(["hut", "well"]);
  expect(pickModels(["hut", "well"], ["well"])).toEqual(["well"]);
  expect(() => pickModels(["hut", "well"], ["castle"])).toThrow(/castle.*hut, well/);
});

test("each building has its file, and each file has its script", () => {
  const files = readdirSync(models).filter((file) => file.endsWith(".glb"));
  expect(files.sort()).toEqual(all.map((name) => `${name}.glb`));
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
  const walk = new Walk(trianglesOf(bytes, ["Body", "Roof", "Interior"]));
  const places = Object.entries(markers).filter(([place]) => !/^(Bed|Window)/.test(place));
  expect(walk.unreachable(markers["Door"]!, Object.fromEntries(places))).toEqual([]);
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
  const files = [
    `${name}.py`,
    "build.py",
    ...readdirSync(join(art, "kit"))
      .filter((file) => file.endsWith(".py"))
      .map((file) => `kit/${file}`),
  ];
  return Object.fromEntries(files.map((file) => [file, readFileSync(join(art, file), "utf8")]));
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
  // The fire of a home can go out, so its flames are a part of their own.
  const flame = ["hut", "brick-house"].includes(name) ? ["Flame"] : [];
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
  expect(beds.length).toBe(sleepers[name] ?? 0);
  expect(found.sort()).toEqual([...beds, "Door", "Store", ...works].sort());
  // The front looks to +Z, so people come from there.
  expect(markers["Door"]![2]).toBeGreaterThan(0);
  const { low, high } = pieces["Body"]!;
  for (const [marker, [x, y, z]] of Object.entries(markers)) {
    expect(x).toBeWithin(low[0] - 1, high[0] + 1);
    expect(z).toBeWithin(low[2] - 1, high[2] + 2);
    expect(y).toBeWithin(0, marker.startsWith("Window") ? 3 : 2);
  }
}

function expectSize({ pieces }: Model, name: string): void {
  const { low, high } = pieces["Body"]!;
  // The ground is at zero. Stones can sink a little.
  expect(low[1]).toBeWithin(-0.1, 0.05);
  // People are 1.7 m tall: a roof is over their heads, and no building of this set is a tower.
  const top = pieces["Roof"]!.high[1];
  expect(top).toBeWithin(2.5, 10);
  for (const side of [0, 2] as const) {
    const [from, to] = [low[side], high[side]];
    expect(to - from).toBeWithin(3, 22);
    // The origin is in the middle, so the game can turn a building on its site.
    expect(Math.abs(from + to)).toBeLessThan(name === "temple" ? 3.5 : 3);
  }
}
