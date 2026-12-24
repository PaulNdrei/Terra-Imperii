import { expect, test } from "bun:test";
import { relative, resolve } from "node:path";
import { gameOptions, motionScene } from "../../../scripts/lib/game-options.ts";

test("the game gets the whole path of a save, and all other options as they are", () => {
  const save = relative(process.cwd(), import.meta.path);
  expect(gameOptions(["--", `--save=${save}`, "--seed=2"])).toEqual([
    "--",
    `--save=${resolve(import.meta.path)}`,
    "--seed=2",
  ]);
});

test("a save that is not there stops the script before the game waits for it", () => {
  expect(() => gameOptions(["--save=no-such-city.terra"])).toThrow("There is no save");
  expect(() => gameOptions(["--save="])).toThrow("There is no save");
});

test("the check of the motion builds no town in a save", () => {
  expect(motionScene([])).toContain("--scene=town");
  expect(motionScene(["--save=city.terra"])).toEqual(["--time=15", "--season=0.1"]);
});
