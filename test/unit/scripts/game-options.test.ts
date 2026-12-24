import { expect, test } from "bun:test";
import { resolve } from "node:path";
import { gameOptions, motionScene } from "../../../scripts/lib/game-options.ts";

test("the game gets the whole path of a save, and all other options as they are", () => {
  expect(gameOptions(["--", "--save=city.terra", "--seed=2"])).toEqual([
    "--",
    `--save=${resolve("city.terra")}`,
    "--seed=2",
  ]);
});

test("the check of the motion builds no town in a save", () => {
  expect(motionScene([])).toContain("--scene=town");
  expect(motionScene(["--save=city.terra"])).toEqual(["--time=15", "--season=0.1"]);
});
