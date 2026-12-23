import { expect, test } from "bun:test";
import { readFileSync } from "node:fs";
import { join } from "node:path";

const people = join(import.meta.dirname, "..", "..", "..", "src", "Game", "People");

interface Gltf {
  readonly nodes: { name: string; mesh?: number; extras?: { clips?: string; options?: string } }[];
  readonly meshes: { primitives: { indices: number }[] }[];
  readonly accessors: { count: number }[];
  readonly animations?: { name: string }[];
}

function readGltf(name: string): Gltf {
  const file = readFileSync(join(people, "Models", name));
  return JSON.parse(file.subarray(20, 20 + file.readUInt32LE(12)).toString("utf8")) as Gltf;
}

function namesOf(file: string, list: string): string[] {
  const code = readFileSync(join(people, file), "utf8");
  const body = new RegExp(`enum ${list}\\b[^{]*{([^}]*)}`).exec(code)![1]!;
  return [...body.matchAll(/^\s*([A-Z]\w*)/gm)].map((match) => match[1]!);
}

const body = readGltf("people.glb");
const facts = body.nodes.find((node) => node.extras?.clips !== undefined)!.extras!;
const options = JSON.parse(facts.options!) as Record<string, string[]>;

test("each move of the game has its animation", () => {
  const clips = body.animations!.map((animation) => animation.name);
  const chosen = ["IdleTool", "WalkTool", "HoldArms", "HoldShoulder", "CarryArms", "CarryShoulder"];
  expect(clips.sort()).toEqual([...namesOf("PersonView.cs", "Move"), ...chosen].sort());
  expect(Object.keys(JSON.parse(facts.clips!) as object).sort()).toEqual(clips);
});

// The build measures the hit on the poses. The effects of the game wait for a whole number of `Progress`.
test("a tool hits at the start of its animation", () => {
  const clips = JSON.parse(facts.clips!) as Record<string, { hit?: number }>;
  for (const name of ["Chop", "DigStone", "Hammer", "Hoe"]) {
    const { hit } = clips[name]!;
    expect(hit).toBeDefined();
    expect(Math.min(hit!, 1 - hit!)).toBeLessThan(0.035);
  }
});

test("each tool and each load has its model", () => {
  const models = readGltf("tools.glb").nodes.map((node) => node.name);
  const wanted = [...namesOf("PersonView.cs", "Tool"), ...namesOf("PersonView.cs", "Load")];
  expect(models.sort()).toEqual(wanted.filter((name) => name !== "None").sort());
});

test("the game knows each figure and each option of the models", () => {
  expect(Object.keys(options)).toEqual(namesOf("Look.cs", "Figure"));
  const wear = namesOf("Look.cs", "Wear");
  for (const option of Object.values(options).flat()) expect(wear).toContain(option);
});

// All the options count, because the graphics card reads the hidden ones too.
test.each([3700, 1700, 700, 230, 120])("level %# of each figure has less than %d triangles", (limit) => {
  const level = [3700, 1700, 700, 230, 120].indexOf(limit);
  for (const figure of Object.keys(options)) {
    const node = body.nodes.find(({ name }) => name === `${figure}${level}`)!;
    const triangles = body.meshes[node.mesh!]!.primitives.reduce(
      (sum, part) => sum + body.accessors[part.indices]!.count / 3,
      0,
    );
    expect(triangles).toBeLessThan(limit);
  }
});
