import { expect, test } from "bun:test";
import { playTestOf } from "../../../scripts/lib/play-games.ts";

test("a line `restart` begins another game", () => {
  const { games } = playTestOf("key B\nrestart\nkey H\nrestart # no step\n");
  expect(games).toEqual(["key B\n", "\nkey H\nrestart # no step\n"]);
  expect(playTestOf("key B").games).toEqual(["key B"]);
});

test("a script can have options of the game", () => {
  expect(playTestOf("# A test.\n# options: --save-every=600 --size=1280x720\nkey B").options).toEqual([
    "--save-every=600",
    "--size=1280x720",
  ]);
  expect(playTestOf("key B").options).toEqual([]);
});
