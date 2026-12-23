import { expect, test } from "bun:test";
import { progressName } from "../../../scripts/lib/progress.ts";

const when = new Date(2026, 11, 3, 4, 5, 6);

test("the names sort by time and say what the file shows", () => {
  expect(progressName("captures/game.PNG", "First Roman houses, at sunset!", when)).toBe(
    "2026-12-03 04-05-06 first-roman-houses-at-sunset.png",
  );
});

test("a file with no description is an error", () => {
  expect(() => progressName("song.ogg", " ! ", when)).toThrow(/description/);
});
