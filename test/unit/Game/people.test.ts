import { expect, test } from "bun:test";
import { readFileSync } from "node:fs";
import { join } from "node:path";

const people = join(import.meta.dirname, "..", "..", "..", "src", "Game", "People");

interface Gltf {
  readonly nodes: {
    name: string;
    mesh?: number;
    extras?: { clips?: string; options?: string; armor?: string };
  }[];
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
const optionsOf = (file: Gltf): Record<string, string[]> =>
  JSON.parse(file.nodes.find((node) => node.extras?.options !== undefined)!.extras!.options!) as Record<
    string,
    string[]
  >;
const armor = JSON.parse(facts.armor!) as Record<string, string[]>;
// The Romans and the other peoples. Each file has the same six figures.
const peoples = ["people", "egypt", "greece", "carthage"].map((name) => ({
  name,
  file: name === "people" ? body : readGltf(`${name}.glb`),
}));

function trianglesOf(name: string, file = body): number {
  const node = file.nodes.find((one) => one.name === name)!;
  return file.meshes[node.mesh!]!.primitives.reduce(
    (sum, part) => sum + file.accessors[part.indices]!.count / 3,
    0,
  );
}

test("each move of the game has its animation", () => {
  const clips = body.animations!.map((animation) => animation.name);
  const chosen = ["IdleTool", "WalkTool", "HoldArms", "HoldShoulder", "CarryArms", "CarryShoulder"];
  // A spear or a bow has its own arms in some moves of combat. The crowd finds them by the end of the name.
  const moves = namesOf("PersonView.cs", "Move");
  const armed = clips.filter((name) => !moves.includes(name) && /(Spear|Bow)$/.test(name));
  for (const name of armed) expect(moves).toContain(name.replace(/(Spear|Bow)$/, ""));
  expect(clips.sort()).toEqual([...moves, ...chosen, ...armed].sort());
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

test("the rules and the animations have the same times for each attack", () => {
  const code = readFileSync(join(people, "..", "..", "Sim", "Combat", "AttackTimes.cs"), "utf8");
  const table: Record<string, number[]> = {};
  for (const [, attacks, times] of code.matchAll(
    /^\s*(Attack\.\w+(?: or Attack\.\w+)*) => new\(([\d, ]+)\)/gm,
  )) {
    for (const attack of attacks!.split(" or ")) table[attack.slice(7)] = times!.split(",").map(Number);
  }
  const clips = JSON.parse(facts.clips!) as Record<
    string,
    { times?: number[]; stride: number; milliseconds?: number }
  >;
  const drawn = Object.entries(clips).flatMap(([name, { times }]) => (times ? [[name, times]] : []));
  expect(drawn.length).toBe(9);
  expect(Object.fromEntries(drawn)).toEqual(table);
  const dodge = Number(/DodgeMillimetres = (\d+)/.exec(code)![1]);
  const seconds = Number(/DodgeMilliseconds = (\d+)/.exec(code)![1]);
  for (const end of ["Front", "Back", "Left", "Right"]) {
    expect(clips[`Dodge${end}`]!.stride * 1000).toBe(dodge);
    expect(clips[`Dodge${end}`]!.milliseconds).toBe(seconds);
  }
});

test("the bow bends in the game as in the art scripts", () => {
  const art = readFileSync(join(people, "..", "..", "..", "art", "people", "bodies", "weapons.py"), "utf8");
  const game = readFileSync(join(people, "Gear.cs"), "utf8");
  const [, brace] = /^BOW, BRACE = [\d.]+, ([\d.]+)/m.exec(art)!;
  const [, tip] = /^TIP = ([\d.]+)/m.exec(art)!;
  const [, pull, deeper, lower] = /^FULL_PULL, DEEPER, LOWER = ([\d.]+), ([\d.]+), ([\d.]+)/m.exec(art)!;
  const wanted = { Brace: brace, BowTip: tip, FullPull: pull, Deeper: deeper, Lower: lower };
  for (const [name, value] of Object.entries(wanted))
    expect(Number(new RegExp(`float ${name} = ([\\d.]+)f`).exec(game)![1])).toBe(Number(value));
});

test("each tool and each load has its model", () => {
  const models = readGltf("tools.glb").nodes.map((node) => node.name);
  const wanted = [
    ...namesOf("PersonView.cs", "Tool"),
    ...namesOf("PersonView.cs", "Load"),
    ...namesOf("PersonView.cs", "LeftHand"),
    "String",
  ];
  expect(models.sort()).toEqual(wanted.filter((name) => name !== "None").sort());
});

test("the game knows each figure and each option of the models", () => {
  const wear = namesOf("Look.cs", "Wear");
  for (const { file } of peoples) {
    const options = optionsOf(file);
    expect(Object.keys(options)).toEqual(namesOf("Look.cs", "Figure"));
    for (const option of Object.values(options).flat()) expect(wear).toContain(option);
  }
  for (const piece of Object.values(armor).flat()) expect(wear).toContain(piece);
});

// All the options count, because the graphics card reads the hidden ones too.
test.each([3700, 1700, 700, 250, 120])("level %# of each figure has less than %d triangles", (limit) => {
  const level = [3700, 1700, 700, 250, 120].indexOf(limit);
  for (const { file } of peoples) {
    for (const figure of Object.keys(optionsOf(file))) {
      expect(trianglesOf(`${figure}${level}`, file)).toBeLessThan(limit);
    }
  }
});

test.each([2000, 1050, 420, 200])("level %# of the armor has less than %d triangles", (limit) => {
  const level = [2000, 1050, 420, 200].indexOf(limit);
  expect(Object.keys(armor)).toEqual(["Man", "Woman", "OldMan", "OldWoman"]);
  for (const figure of Object.keys(armor)) expect(trianglesOf(`${figure}Armor${level}`)).toBeLessThan(limit);
});
