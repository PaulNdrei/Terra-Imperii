import { afterEach, expect, test } from "bun:test";
import { mkdirSync, mkdtempSync, readdirSync, renameSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { linkFolder } from "../../../scripts/lib/link-folder.ts";

const folders: string[] = [];
afterEach(() => folders.splice(0).forEach((folder) => rmSync(folder, { recursive: true, force: true })));

function setUp(): { source: string; target: string } {
  const folder = mkdtempSync(join(tmpdir(), "terra-link-"));
  folders.push(folder);
  const source = join(folder, "source");
  mkdirSync(source);
  writeFileSync(join(source, "a.txt"), "a");
  return { source, target: join(folder, "deep", "target") };
}

test("the link shows the files of the source, also when it is made twice", () => {
  const { source, target } = setUp();
  linkFolder(source, target);
  linkFolder(source, target);
  expect(readdirSync(target)).toEqual(["a.txt"]);
});

test("a link to nothing is made again", () => {
  const { source, target } = setUp();
  linkFolder(source, target);
  renameSync(source, `${source}-moved`);
  mkdirSync(source);
  rmSync(source, { recursive: true });
  linkFolder(`${source}-moved`, target);
  expect(readdirSync(target)).toEqual(["a.txt"]);
});

test("a real folder stays as it is", () => {
  const { source, target } = setUp();
  mkdirSync(target, { recursive: true });
  writeFileSync(join(target, "mine.txt"), "mine");
  linkFolder(source, target);
  expect(readdirSync(target)).toEqual(["mine.txt"]);
});
