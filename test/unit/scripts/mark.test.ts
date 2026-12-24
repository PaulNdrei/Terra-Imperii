import { expect, test } from "bun:test";
import { existsSync, readFileSync } from "node:fs";
import { join } from "node:path";
import { markFiles } from "../../../scripts/lib/mark/files.ts";
import { pixelsOf } from "../../../scripts/lib/mark/png.ts";
import { smallPixels } from "../../../scripts/lib/mark/small.ts";
import { picturesOf } from "../../../scripts/lib/program-face.ts";

const root = join(import.meta.dirname, "..", "..", "..");

/** The colors of all pictures in a file. The packing of a PNG may differ on another computer, the colors may not. */
function colors(path: string, bytes: Buffer): Uint8Array[] {
  if (path.endsWith(".svg")) return [bytes];
  if (path.endsWith(".png")) return [pixelsOf(bytes)];
  return picturesOf(bytes).map((picture) =>
    picture.size === 256 ? pixelsOf(Buffer.from(picture.bytes)) : picture.bytes,
  );
}

function largestDifference(one: Uint8Array, other: Uint8Array): number {
  if (one.length !== other.length) return Infinity;
  return one.reduce((most, value, index) => Math.max(most, Math.abs(value - other[index]!)), 0);
}

test("each file with the mark is as `bun run icon` makes it", () => {
  for (const { path, bytes } of markFiles()) {
    const kept = colors(path, readFileSync(join(root, path)));
    const fresh = colors(path, bytes);
    expect(kept.length, path).toBe(fresh.length);
    // The last digit of a sine can differ on another system, so a color may be one or two steps away.
    const allowed = path.endsWith(".svg") ? 0 : 2;
    fresh.forEach((picture, index) =>
      expect(largestDifference(picture, kept[index]!), path).toBeLessThanOrEqual(allowed),
    );
  }
});

test("the small mark shows three separate columns, each as wide as the others", () => {
  for (const size of [16, 24, 32, 48]) {
    const pixels = smallPixels(size);
    const row = Math.floor(size * 0.6);
    const isLight = Array.from({ length: size }, (_, x) => pixels[(row * size + x) * 4 + 1]! > 170);
    // The edge of the coin is light too, so the look begins inside it.
    const inside = isLight.slice(Math.ceil(size / 8), size - Math.ceil(size / 8));
    const widths = inside
      .map((light) => (light ? "#" : " "))
      .join("")
      .split(/ +/)
      .filter(Boolean)
      .map((column) => column.length);
    expect(widths, `${size} pixels`).toHaveLength(3);
    expect(new Set(widths).size, `${size} pixels`).toBe(1);
  }
});

test("the page and the README show the mark from files that exist", () => {
  const page = readFileSync(join(root, "site", "index.html"), "utf8");
  const icons = [...page.matchAll(/<link rel="(?:icon|apple-touch-icon)" href="([^"]+)"/g)].map(
    (link) => link[1]!,
  );
  expect(icons.map((icon) => icon.split(".").at(-1))).toEqual(["ico", "svg", "png"]);
  for (const icon of icons) expect(existsSync(join(root, "site", icon)), icon).toBe(true);
  expect(readFileSync(join(root, "README.md"), "utf8")).toContain('src="site/media/mark.png"');
});
