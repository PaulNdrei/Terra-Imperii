import { afterEach, expect, test } from "bun:test";
import { mkdtempSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { fileMatches, parseToolNames, toolFolder, toolNames } from "../../../scripts/lib/tools.ts";

const folders: string[] = [];
afterEach(() => folders.splice(0).forEach((folder) => rmSync(folder, { recursive: true, force: true })));

test("no names means every tool", () => {
  expect(parseToolNames([])).toEqual([...toolNames]);
});

test("the names pick the tools, in install order and once", () => {
  expect(parseToolNames(["godot", "dotnet", "godot"])).toEqual(["dotnet", "godot"]);
});

test("templates bring Godot with them, because they live inside its folder", () => {
  expect(parseToolNames(["templates"])).toEqual(["godot", "templates"]);
});

test("an unknown name is an error that lists the valid names", () => {
  expect(() => parseToolNames(["unity"])).toThrow(/unity.*dotnet, godot, templates, blender/);
});

test("the folder of a tool names its version, so a new version never reuses an old install", () => {
  expect(toolFolder("/tools", "blender")).toMatch(/blender-\d+\.\d+\.\d+$/);
});

test("a download is accepted only when its hash matches", async () => {
  const folder = mkdtempSync(join(tmpdir(), "terra-tools-"));
  folders.push(folder);
  const file = join(folder, "a.txt");
  writeFileSync(file, "abc");
  const sha256 = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
  expect(await fileMatches(file, { sha256 })).toBe(true);
  expect(await fileMatches(file, { sha256: sha256.replace("b", "c") })).toBe(false);
  expect(await fileMatches(file, {})).toBe(false);
});
