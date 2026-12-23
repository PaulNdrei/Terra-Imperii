import { expect, test } from "bun:test";
import { existsSync, readFileSync, statSync } from "node:fs";
import { join } from "node:path";

const site = join(import.meta.dirname, "..", "..", "..", "site");
const read = (name: string) => readFileSync(join(site, name), "utf8");
const page = read("index.html");

test("each text of the page has a Spanish one, and no Spanish text is lost", () => {
  const holder: { spanish: Record<string, string> } = { spanish: {} };
  new Function("window", read("spanish.js"))(holder);
  const used = [...page.matchAll(/data-(?:t|alt|label)="([^"]+)"/g)].map((match) => match[1] ?? "");
  const ofScript = ["page.title", "page.about", "soon", "play", "loop.stop", "loop.move", "copied", "not-copied"];
  expect(Object.keys(holder.spanish).sort()).toEqual([...new Set([...used, ...ofScript])].sort());
});

test("the page loads only its own files, and they exist", () => {
  const loaded = [...page.matchAll(/(?:src|poster|data-loop)="([^"]+)"|<link[^>]*href="([^"]+)"/g)].map(
    (match) => match[1] ?? match[2] ?? "",
  );
  expect(loaded.length).toBeGreaterThan(8);
  expect(loaded.filter((file) => !existsSync(join(site, file)))).toEqual([]);
});

test("each feature of the showcase has a picture or a light loop, a title and a text", () => {
  const features = page.match(/<article class="feature">.*?<\/article>/gs) ?? [];
  expect(features.length).toBeGreaterThan(0);
  for (const feature of features) {
    const loop = /data-loop="(media\/[^"]+)\.mp4"/.exec(feature)?.[1];
    expect(feature).toMatch(/<h3 data-t=/);
    expect(feature).toMatch(/<p data-t=/);
    if (loop === undefined) {
      expect(feature).toMatch(/<img[^>]*loading="lazy"/);
    } else {
      expect(feature).toContain(`poster="${loop}.webp"`);
      expect(statSync(join(site, `${loop}.mp4`)).size).toBeLessThan(1_500_000);
    }
  }
});
