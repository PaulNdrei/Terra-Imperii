import { expect, test } from "bun:test";
import { existsSync, readFileSync } from "node:fs";
import { join } from "node:path";

const site = join(import.meta.dirname, "..", "..", "..", "site");
const read = (name: string) => readFileSync(join(site, name), "utf8");
const page = read("index.html");

test("each text of the page has a Spanish one, and no Spanish text is lost", () => {
  const holder: { spanish: Record<string, string> } = { spanish: {} };
  new Function("window", read("spanish.js"))(holder);
  const used = [...page.matchAll(/data-(?:t|alt|label)="([^"]+)"/g)].map((match) => match[1] ?? "");
  const ofScript = ["page.title", "page.about", "soon", "play", "copied", "not-copied"];
  expect(Object.keys(holder.spanish).sort()).toEqual([...new Set([...used, ...ofScript])].sort());
});

test("the page loads only its own files, and they exist", () => {
  const loaded = [...page.matchAll(/(?:src|poster)="([^"]+)"|<link[^>]*href="([^"]+)"/g)].map(
    (match) => match[1] ?? match[2] ?? "",
  );
  expect(loaded.length).toBeGreaterThan(8);
  expect(loaded.filter((file) => !existsSync(join(site, file)))).toEqual([]);
});
