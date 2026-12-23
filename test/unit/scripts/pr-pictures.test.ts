import { expect, test } from "bun:test";
import { galleryOf, withGallery, withPicture } from "../../../scripts/lib/pr-pictures.ts";

const url = (file: string): string => `https://x/${file}`;

test("a change shows before and after side by side, and a new thing has the whole width", () => {
  const gallery = galleryOf(
    [
      { caption: "The door", now: "door.webp", before: "door-before.webp" },
      { caption: "A new oven", now: "oven.webp" },
    ],
    url,
  );
  expect(gallery).toContain(
    "**The door**\n\n| Before | After |\n| --- | --- |\n| ![The door, before](https://x/door-before.webp) | ![The door, after](https://x/door.webp) |",
  );
  expect(gallery).toContain("**A new oven**\n\n![A new oven](https://x/oven.webp)");
});

test("signs of Markdown in a caption cannot break the table", () => {
  expect(galleryOf([{ caption: "a | b [c]\nd", now: "a.webp" }], url)).toContain(
    "![a b c d](https://x/a.webp)",
  );
});

test("the gallery goes before the last line, and a second time it replaces the first one", () => {
  const body = "Closes #7\n\nText.\n\n🤖 Generated with X";
  const once = withGallery(body, "ONE");
  expect(once.indexOf("ONE")).toBeGreaterThan(once.indexOf("Text."));
  expect(once.indexOf("ONE")).toBeLessThan(once.indexOf("🤖"));
  const twice = withGallery(once, "TWO $& $1");
  expect(twice).toBe(once.replace("ONE", () => "TWO $& $1"));
});

test("a description with no last line gets the gallery at its end", () => {
  expect(withGallery("Text.", "ONE")).toStartWith("Text.\n\n");
  expect(withGallery("", "ONE")).toContain("ONE");
});

test("the same caption replaces its picture and keeps its place", () => {
  const list = [
    { caption: "A", now: "a.webp" },
    { caption: "B", now: "b.webp" },
  ];
  expect(withPicture(list, { caption: "A", now: "new.webp" }).map((item) => item.now)).toEqual([
    "new.webp",
    "b.webp",
  ]);
  expect(withPicture(list, { caption: "C", now: "c.webp" })).toHaveLength(3);
});
