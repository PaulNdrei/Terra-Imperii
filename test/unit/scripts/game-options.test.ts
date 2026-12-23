import { expect, test } from "bun:test";
import { resolve } from "node:path";
import { gameOptions } from "../../../scripts/lib/game-options.ts";

test("the game gets the whole path of a save, and all other options as they are", () => {
  expect(gameOptions(["a.png", "--save=city.terra", "--seed=2"])).toEqual([
    `--save=${resolve("city.terra")}`,
    "--seed=2",
  ]);
});
