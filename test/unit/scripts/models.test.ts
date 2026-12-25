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
// `graves.test.ts` looks at the graves.
const names = all.filter(
  (name) => !roads.includes(name) && !name.endsWith("bridge") && !name.endsWith("grave"),
);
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
  ...["aksum/hut", "aksum/town-house", "aksum/tusk-camp"],
];
const roomless = [
  ...["well", "egypt/well", "celts/well", "kush/hafir", "china/well", "india/ring-well"],
  ...["aksum/reservoir", "maya/reservoir"],
];
const withRooms = names.filter((name) => !roomless.includes(name));
// Each home has a fire, and it can go out.
const homes = [
  ...["hut", "brick-house", "egypt/house", "egypt/villa"],
  ...["carthage/house", "carthage/mansion", "greece/house", "greece/porch-house"],
  ...["celts/house", "celts/hall"],
  ...["kush/hut", "kush/house"],
  ...["persia/house", "persia/mansion"],
  ...["china/farm-home", "china/courtyard-house"],
  ...["india/village-home", "india/rich-home"],
  ...["aksum/hut", "aksum/town-house"],
  ...["maya/house", "maya/palace"],
];
const markersOf = (name: string): Model["markers"] =>
  readModel(readFileSync(join(models, `${name}.glb`))).markers;
const withFire = names.filter((name) => /Fire1/.test(Object.keys(markersOf(name)).join()));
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
  ...{ "aksum/hut": 2, "aksum/town-house": 2 },
  ...{ "maya/house": 2, "maya/palace": 3 },
};

// A building that is a tower, with the height of its top and of its highest floor. The pyramids of the Maya stood over the
// trees of the forest, and their rooms are on the top. No other building may be so high, else it hides its neighbors.
const towers: Record<string, { top: number; floor: number }> = { "maya/temple": { top: 12.5, floor: 6.3 } };

// The rules that come need these numbers. The people who work there come first, then the guests or the pupils.
const people: Record<string, number> = {
  school: 9,
  baths: 13,
  theater: 44,
  "training-ground": 12,
  // Four sellers and eight guests, and nine people who pray. `PastimeKinds` in the rules has the same numbers.
  ...{ "market-stalls": 12, "egypt/market": 12, temple: 9, "egypt/temple": 9 },
};

// A good in the building or beside its site, with the form of the stack. art/buildings/AGENTS.md explains it.
const stock = /^(Stock|Site)[A-Z][A-Za-z]+(_\d+x\d+x\d+(_posts)?(_(apart|each|bend|blocks)\d+)*)?$/;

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

test("the first Aksumite set has its eight buildings", () => {
  const names = ["bread-kitchen", "holy-place", "hut", "ivory-workshop", "jar-cellar", "reservoir"];
  expect(all.filter((name) => name.startsWith("aksum/")).sort()).toEqual(
    [...names, "town-house", "tusk-camp"].map((name) => `aksum/${name}`),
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

// It does not know which thing is the hearth, so it does not see a fire on a table.
test.each(homes)("the fire of %s lies on something, and no floor is over it", (name) => {
  const bytes = readFileSync(join(models, `${name}.glb`));
  const flame = trianglesOf(bytes, ["Flame"]);
  const [body, things] = [trianglesOf(bytes, ["Body"]), trianglesOf(bytes, ["Body", "Interior"])];
  expect(fireFaults(flame, body, things)).toEqual([]);
  // The same fire at two heights over its place: at most one of them can find a new support, such as a pot.
  const moved = (up: number) => flame.map((v, i) => (i % 3 === 1 ? v + up : v));
  const faults = [0.3, 0.7].flatMap((up) => fireFaults(moved(up), body, things));
  expect(faults).toContain("in the air");
});

test("each home has a fire", () => {
  expect(homes.filter((name) => !withFire.includes(name))).toEqual([]);
});

test.each(names)("each lamp of %s stands or hangs on something", (name) => {
  const bytes = readFileSync(join(models, `${name}.glb`));
  const places = trianglesOf(bytes, ["Body", "Interior"]);
  const markers = Object.entries(markersOf(name));
  for (const [lamp, [x, y, z]] of markers.filter(([marker]) => /^(Room)?Lamp/.test(marker)))
    expect([lamp, y - topBelow(places, x, z, y + 0.03) < 0.08]).toEqual([lamp, true]);

  // A house with windows is lit in the evening, so somebody needs a lamp to find its door.
  if (markers.some(([marker]) => marker === "Window1") || name in sleepers) {
    const [door, lamp] = [markersOf(name)["Door"]!, markersOf(name)["Lamp1"]];
    expect(lamp).toBeDefined();
    expect(Math.hypot(lamp![0] - door[0], lamp![2] - door[2])).toBeLessThan(4.5);
  }
  if (name in sleepers) expect(markersOf(name)["RoomLamp1"]).toBeDefined();
});

test.each(names)("a person can walk to each place of work of %s", (name) => {
  const bytes = readFileSync(join(models, `${name}.glb`));
  const { markers } = readModel(bytes);
  const walk = new Walk(
    trianglesOf(bytes, ["Body", "Roof", "Interior"]),
    name in towers ? towers[name]!.floor + 3.6 : undefined,
  );
  const places = Object.entries(markers).filter(([place]) => /^(Door|Store|Work\d+)$/.test(place));
  const pool = pools[name];
  const goals = places.map(([place, [x, y, z]]) => {
    if (!pool?.places.includes(place)) return [place, [x, y, z]];
    expect(y).toBeLessThan(pool.water);
    return [place, [x, pool.water, z]];
  });
  expect(walk.unreachable(markers["Door"]!, Object.fromEntries(goals))).toEqual([]);
});

test.each(names.filter((name) => name in sleepers))("who sleeps in %s lies on the bed", (name) => {
  const bytes = readFileSync(join(models, `${name}.glb`));
  const places = trianglesOf(bytes, ["Body", "Interior"]);
  for (const [marker, place] of Object.entries(readModel(bytes).markers)) {
    if (!marker.startsWith("Bed")) continue;
    // A body sinks a little into the blanket.
    const top = topBelow(places, place[0], place[2], place[1] + 0.4);
    expect(top - place[1]).toBeWithin(-0.03, 0.17);
  }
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

/** The highest face at a place that is lower than a height. */
function topBelow(places: Float32Array, x: number, z: number, most: number): number {
  let top = -Infinity;
  for (let i = 0; i < places.length; i += 9) {
    const [ax, ay, az, bx, by, bz, cx, cy, cz] = places.subarray(i, i + 9) as unknown as number[] & {
      length: 9;
    };
    const area = (bz! - cz!) * (ax! - cx!) + (cx! - bx!) * (az! - cz!);
    if (Math.abs(area) < 1e-9) continue;
    const u = ((bz! - cz!) * (x - cx!) + (cx! - bx!) * (z - cz!)) / area;
    const v = ((cz! - az!) * (x - cx!) + (ax! - cx!) * (z - cz!)) / area;
    const y = u * ay! + v * by! + (1 - u - v) * cy!;
    if (u >= 0 && v >= 0 && u + v <= 1 && y < most) top = Math.max(top, y);
  }
  return top;
}

/** What is wrong with a fire. Each of its flames is a few triangles, and the lowest point of a triangle can be high. */
function fireFaults(flame: ArrayLike<number>, body: ArrayLike<number>, things: ArrayLike<number>): string[] {
  const faults = new Set<string>();
  const points = Array.from({ length: flame.length / 3 }, (_, i) => [0, 1, 2].map((k) => flame[i * 3 + k]!));
  for (const [x, y, z] of points as [number, number, number][]) {
    // A floor has large faces. The lid of an oven is small.
    if (facesAt(body, x, z, 0.3).some((height) => height > y && height < y + 0.5))
      faults.add("under a floor");
    const lowest = Math.min(
      ...points.filter((p) => Math.hypot(p[0]! - x, p[2]! - z) < 0.5).map((p) => p[1]!),
    );
    if (y > lowest + 0.01) continue;
    const under = facesAt(things, x, z, 0).filter((height) => height < y + 0.05);
    if (y - Math.max(0, ...under) > 0.12) faults.add("in the air");
  }
  return [...faults];
}

/** The heights of the faces over and under a point that look up and have at least this area, in square metres. */
function facesAt(triangles: ArrayLike<number>, x: number, z: number, area: number): number[] {
  const found: number[] = [];
  for (let i = 0; i < triangles.length; i += 9) {
    const [ax, ay, az, bx, by, bz, cx, cy, cz] = Array.from({ length: 9 }, (_, k) => triangles[i + k]!);
    const double = (bz! - az!) * (cx! - ax!) - (bx! - ax!) * (cz! - az!);
    if (double < Math.max(1e-6, area * 2)) continue; // it is small, or it looks down or to a side
    const u = ((bz! - az!) * (x - ax!) - (bx! - ax!) * (z - az!)) / double;
    const v = ((z - az!) * (cx! - ax!) - (x - ax!) * (cz! - az!)) / double;
    if (u >= 0 && v >= 0 && u + v <= 1) found.push(ay! + (cy! - ay!) * u + (by! - ay!) * v);
  }
  return found;
}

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
  const flame = withFire.includes(name) ? ["Flame"] : [];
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
  const goods = found.filter((marker) => stock.test(marker));
  const numbered = ["Mat", "Seat", "Corner", "Fire", "YardFire", "Lamp", "RoomLamp"].flatMap((kind) => {
    const some = found.filter((marker) => marker.startsWith(kind));
    expect(some).toEqual(some.map((_, i) => `${kind}${i + 1}`));
    return some;
  });
  expect([0, 2]).toContain(numbered.filter((marker) => marker.startsWith("Corner")).length);
  // Each good has one place, so the game never chooses between two.
  expect(new Set(goods.map((marker) => marker.split("_")[0])).size).toBe(goods.length);
  expect(works).toEqual(works.map((_, i) => `Work${i + 1}`));
  expect(works.length).toBeGreaterThan(0);
  if (name in people) expect(works.length).toBe(people[name]!);
  expect(beds.length).toBe(sleepers[name] ?? 0);
  const smoke = found.filter((marker) => marker === "Smoke");
  expect(found.sort()).toEqual([...beds, "Door", ...goods, ...numbered, ...smoke, "Store", ...works].sort());
  // The front looks to +Z, so people come from there.
  expect(markers["Door"]![2]).toBeGreaterThan(0);
  const { low, high } = pieces["Body"]!;
  for (const [marker, [x, y, z]] of Object.entries(markers)) {
    // The corners are the site and not a place in the model. The goods stay on the own ground, as `StockPlaceTests` says.
    if (/^(Corner|Smoke|Stock|Site|Fire|YardFire|Lamp|RoomLamp)/.test(marker)) continue;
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
