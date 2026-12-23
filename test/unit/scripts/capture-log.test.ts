import { expect, test } from "bun:test";
import { hasError, leaksOf, secondsText } from "../../../scripts/lib/capture-log.ts";

const start = "START engine=0.51 rules=0.12 land=1.90 city=0.60 first-picture=3.00";

test("the log shows the seconds of each step and of each part of the start", () => {
  const text = secondsText({ build: 11.52, import: 20 }, `${start}\nPICTURE seconds=8.00\n`, 9.5);
  expect(text).toBe(
    "Seconds: build 11.5, import 20.0, start 6.1 (engine 0.5, rules 0.1, land 1.9, city 0.6, first-picture 3.0), picture 1.9, close 1.5.",
  );
});

test("a game that hangs still shows the parts that it reached", () => {
  expect(secondsText({ build: 1 }, start, 150)).toContain("start 6.1");
  expect(secondsText({ build: 1 }, "", 150)).toBe("Seconds: build 1.0, game 150.0.");
});

test("a thing that stays in the memory at the end is a mistake", () => {
  const warning = "WARNING: 1 ObjectDB instance was leaked at exit (run with `--verbose` for details).";
  expect(leaksOf(`${start}\n${warning}\n`)).toBe(warning);
  expect(leaksOf(start)).toBe("");
});

test("an error of the engine or of a script is an error", () => {
  expect(hasError("a\nERROR: no")).toBe(true);
  expect(hasError("SCRIPT ERROR: no")).toBe(true);
  expect(hasError(start)).toBe(false);
});
