import { describe, expect, test } from "bun:test";
import { readFileSync } from "node:fs";
import { join } from "node:path";
import { artProblems, withArt } from "../../../scripts/lib/installer-art.ts";

const root = join(import.meta.dirname, "..", "..", "..");
const read = (...path: string[]): string =>
  readFileSync(join(root, ...path), "utf8").replaceAll("\r\n", "\n");
const art = read("art", "installer", "frieze.txt");

describe("the art of the installers", () => {
  test("has no hole and no sprite that jumps into the picture", () => {
    expect(artProblems(art)).toEqual([]);
  });

  test("a wrong color, a wrong name and a line with another width are faults", () => {
    const wrong = "color a ffffff 231 1\nrows aa\nsprite hut 0\naa\nab.\nplace hat 1 200 0 0";
    expect(artProblems(wrong)).toEqual([
      "hut: the color b is missing.",
      "hut: a line has 3 pixels, not 2.",
      "place hat 1 200 0 0: there is no sprite with this name.",
    ]);
  });

  test("a sprite that is too wide and a loop that is too short are faults", () => {
    const wide = "a".repeat(61);
    const wrong = `color a ffffff 231 1\nsprite wall 0\n${wide}\nsprite hut 0\naa\nplace wall 1 200 0 0\nplace hut 1 90 0 0`;
    expect(artProblems(wrong)).toEqual([
      "wall: 61 pixels. More than 60 would appear in one jump.",
      "place hut 1 90 0 0: under 180 pixels it disappears before the right side of a wide window.",
    ]);
  });

  for (const name of ["install.ps1", "install.sh"] as const) {
    const script = read("install", name);

    test(`${name} holds the newest art (bun run installer-art)`, () => {
      expect(withArt(name, script, art)).toBe(script);
    });

    // Windows PowerShell can read a downloaded script with the wrong letters.
    test(`${name} is plain ASCII`, () => {
      expect([...script].filter((letter) => letter > "~")).toEqual([]);
    });
  }
});
