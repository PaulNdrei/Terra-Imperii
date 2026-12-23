import { expect, test } from "bun:test";
import { readdirSync, readFileSync } from "node:fs";
import { join } from "node:path";
import { modelNames, pickModels, readModel, type Model } from "../../../scripts/lib/models.ts";

const root = join(import.meta.dirname, "..", "..", "..");
const models = join(root, "src", "Game", "Buildings", "Models");
const names = modelNames(readdirSync(join(root, "art", "buildings")));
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
  expect(files.sort()).toEqual(names.map((name) => `${name}.glb`));
});

test.each(names)("%s fits the game", (name) => {
  const model = readModel(readFileSync(join(models, `${name}.glb`)));
  expectParts(model, name);
  expectMarkers(model, name);
  expectSize(model, name);
});

function expectParts(model: Model, name: string): void {
  const { pieces } = model;
  const rooms = withRooms.includes(name) ? ["Interior"] : [];
  expect(Object.keys(pieces).sort()).toEqual(["Body", ...rooms, "Roof", "Stage1", "Stage2", "Stage3"]);
  expect(pieces["Body"]!.triangles + pieces["Roof"]!.triangles).toBeLessThan(
    small.includes(name) ? 5000 : 12_000,
  );
  for (const part of ["Interior", "Stage1", "Stage2", "Stage3"])
    expect(pieces[part]?.triangles ?? 0).toBeLessThan(5000);
  expect(Object.values(pieces).every((piece) => piece.painted)).toBe(true);
  expect([model.materials, model.images]).toEqual([1, 0]);
}

function expectMarkers({ markers, pieces }: Model, name: string): void {
  const found = Object.keys(markers);
  const works = found.filter((marker) => marker.startsWith("Work"));
  const beds = found.filter((marker) => marker.startsWith("Bed"));
  expect(works).toEqual(works.map((_, i) => `Work${i + 1}`));
  expect(works.length).toBeGreaterThan(0);
  expect(beds.length).toBe(sleepers[name] ?? 0);
  expect(found.sort()).toEqual([...beds, "Door", "Store", ...works].sort());
  // The front looks to +Z, so people come from there.
  expect(markers["Door"]![2]).toBeGreaterThan(0);
  const { low, high } = pieces["Body"]!;
  for (const [x, y, z] of Object.values(markers)) {
    expect(x).toBeWithin(low[0] - 1, high[0] + 1);
    expect(z).toBeWithin(low[2] - 1, high[2] + 2);
    expect(y).toBeWithin(0, 2);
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
